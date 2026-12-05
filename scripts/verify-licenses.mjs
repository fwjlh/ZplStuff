import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { fileURLToPath } from "node:url";
import {
  findRedistributableLicenceFiles,
  readRegularFile,
  resolveNuGetPackageDirectory
} from "./nuget-package-paths.mjs";
import { isApprovedSpdxExpression } from "./spdx-license-expression.mjs";

const scriptDirectory = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(process.argv[2] ?? path.join(scriptDirectory, ".."));
const packagesRoot = process.env.NUGET_PACKAGES ?? path.join(os.homedir(), ".nuget", "packages");
const reviewFile = path.join(scriptDirectory, "licence-manual-reviews.json");
const failures = [];
const packages = new Map();
const maximumRepositoryEntries = 100_000;
const maximumRepositoryDepth = 64;
const maximumLockFileBytes = 20 * 1024 * 1024;
const maximumReviewFileBytes = 128 * 1024;
const nonRedistributablePackages = new Map([
  ["microsoft.identity.client.nativeinterop", "Microsoft Software License Terms prohibit sharing, publishing or distributing this software."]
]);

function walk(rootDirectory, predicate) {
  const pendingDirectories = [{ path: rootDirectory, depth: 0 }];
  const matches = [];
  let visitedEntries = 0;

  while (pendingDirectories.length > 0) {
    const current = pendingDirectories.pop();
    const directoryMetadata = fs.lstatSync(current.path);
    if (directoryMetadata.isSymbolicLink() || !directoryMetadata.isDirectory()) {
      throw new Error("Repository licence audit refuses linked or non-directory paths.");
    }

    const directory = fs.opendirSync(current.path);
    try {
      let entry;
      while ((entry = directory.readSync()) !== null) {
        visitedEntries++;
        if (visitedEntries > maximumRepositoryEntries) {
          throw new Error("Repository licence audit exceeds the 100,000-entry limit.");
        }

        const fullPath = path.join(current.path, entry.name);
        const metadata = fs.lstatSync(fullPath);
        if (metadata.isSymbolicLink()) continue;
        if (metadata.isDirectory()) {
          if (current.depth >= maximumRepositoryDepth) {
            throw new Error("Repository licence audit exceeds the 64-directory depth limit.");
          }
          pendingDirectories.push({ path: fullPath, depth: current.depth + 1 });
          continue;
        }
        if (metadata.isFile() && predicate(fullPath)) matches.push(fullPath);
      }
    } finally {
      directory.closeSync();
    }
  }
  return matches;
}

function loadManualReviews() {
  const document = JSON.parse(readRegularFile(reviewFile, maximumReviewFileBytes, "licence manual-review register").toString("utf8"));
  if (!document || document.schemaVersion !== 1 || !Array.isArray(document.reviews) || document.reviews.length > 100) {
    throw new Error("Licence manual-review register has an unsupported schema or too many entries.");
  }

  const reviews = new Map();
  for (const review of document.reviews) {
    if (!review || typeof review !== "object" || Array.isArray(review)
      || typeof review.packageId !== "string" || typeof review.version !== "string"
      || typeof review.licence !== "string" || review.licence.trim() === ""
      || typeof review.sourceUrl !== "string" || !review.sourceUrl.startsWith("https://")
      || typeof review.termsSummary !== "string" || review.termsSummary.trim() === ""
      || review.approvedForDistribution !== true
      || !["microsoft", "third-party"].includes(review.kind)) {
      throw new Error("Licence manual-review register contains an invalid review entry.");
    }

    if (review.kind === "microsoft" && (review.publisher !== "Microsoft" || !review.packageId.startsWith("Microsoft."))) {
      throw new Error("Microsoft manual reviews must identify Microsoft as the publisher.");
    }
    if (review.kind === "third-party" && !isSha512Base64(review.contentHash)) {
      throw new Error("Third-party manual reviews must pin a NuGet SHA-512 content hash.");
    }

    const key = packageKey(review.packageId, review.version);
    if (reviews.has(key)) throw new Error("Licence manual-review register contains a duplicate package/version.");
    reviews.set(key, review);
  }
  return reviews;
}

function isSha512Base64(value) {
  return typeof value === "string" && /^[A-Za-z0-9+/]{86}==$/.test(value);
}

function packageKey(id, version) {
  return id.toLowerCase() + "/" + version;
}

function collectResolvedPackages(lockFiles) {
  for (const lockFile of lockFiles) {
    const lock = JSON.parse(readRegularFile(lockFile, maximumLockFileBytes, "packages.lock.json").toString("utf8"));
    if (!lock.dependencies || typeof lock.dependencies !== "object" || Array.isArray(lock.dependencies)) {
      failures.push(lockFile + ": invalid dependencies object.");
      continue;
    }

    for (const target of Object.values(lock.dependencies)) {
      if (!target || typeof target !== "object" || Array.isArray(target)) {
        failures.push(lockFile + ": invalid target package map.");
        continue;
      }
      for (const [id, details] of Object.entries(target)) {
        if (!details || typeof details !== "object" || Array.isArray(details)) {
          failures.push(lockFile + ": invalid package metadata for " + id + ".");
          continue;
        }
        if (details.resolved === undefined || details.resolved === null || details.resolved === "") continue;
        if (typeof details.resolved !== "string") {
          failures.push(lockFile + ": resolved version for " + id + " is not a string.");
          continue;
        }

        const key = packageKey(id, details.resolved);
        const existing = packages.get(key);
        if (existing && existing.contentHash !== details.contentHash) {
          failures.push(lockFile + ": conflicting content hashes for " + id + " " + details.resolved + ".");
          continue;
        }
        packages.set(key, { id, version: details.resolved, contentHash: details.contentHash ?? null });
      }
    }
  }
}

function verifyPackageContentHash(packageDirectory, contentHash, id, version) {
  if (!isSha512Base64(contentHash)) {
    failures.push(id + " " + version + ": packages.lock.json has no valid NuGet SHA-512 content hash.");
    return false;
  }

  const hashFile = path.join(packageDirectory, id.toLowerCase() + "." + version + ".nupkg.sha512");
  try {
    const cachedHash = readRegularFile(hashFile, 256, "NuGet package SHA-512 file").toString("utf8").trim();
    if (cachedHash !== contentHash) {
      failures.push(id + " " + version + ": NuGet cache SHA-512 does not match packages.lock.json.");
      return false;
    }
  } catch (error) {
    failures.push(id + " " + version + ": " + error.message);
    return false;
  }
  return true;
}

function verifyThirdPartyReview(review, contentHash, id, version) {
  if (review.contentHash !== contentHash) {
    failures.push(id + " " + version + ": manual-review content hash does not match packages.lock.json.");
    return false;
  }
  return true;
}

function auditPackage(id, version, contentHash, reviews) {
  const blockedReason = nonRedistributablePackages.get(id.toLowerCase());
  if (blockedReason) {
    failures.push(id + " " + version + ": " + blockedReason);
    return;
  }

  let packageDirectory;
  try {
    packageDirectory = resolveNuGetPackageDirectory(packagesRoot, id, version);
  } catch (error) {
    failures.push(id + " " + version + ": " + error.message);
    return;
  }
  if (!fs.existsSync(packageDirectory)) {
    failures.push(id + " " + version + ": missing from NuGet cache; restore again.");
    return;
  }

  if (!verifyPackageContentHash(packageDirectory, contentHash, id, version)) return;

  try {
    findRedistributableLicenceFiles(packageDirectory);
  } catch (error) {
    failures.push(id + " " + version + ": " + error.message);
    return;
  }

  const nuspecs = fs.readdirSync(packageDirectory).filter(file => file.toLowerCase().endsWith(".nuspec"));
  if (nuspecs.length !== 1) {
    failures.push(id + " " + version + ": expected one nuspec, found " + nuspecs.length + "; manual review required.");
    return;
  }

  let nuspec;
  try {
    nuspec = readRegularFile(path.join(packageDirectory, nuspecs[0]), 2 * 1024 * 1024, "NuGet package nuspec").toString("utf8");
  } catch (error) {
    failures.push(id + " " + version + ": " + error.message);
    return;
  }

  const match = nuspec.match(/<license\s+[^>]*type=["']expression["'][^>]*>([\s\S]*?)<\/license>/i);
  const expression = match?.[1]?.trim().replaceAll("&amp;", "&") ?? "";
  const review = reviews.get(packageKey(id, version));
  if (review?.kind === "microsoft") {
    console.log("REVIEWED " + id + " " + version + " [" + review.licence + "; Microsoft terms]");
    return;
  }
  if (expression && isApprovedSpdxExpression(expression)) {
    console.log("PASS " + id + " " + version + " [" + expression + "]");
    return;
  }

  if (!review) {
    const reason = expression
      ? "non-approved SPDX licence expression '" + expression + "'"
      : "no SPDX licence expression in nuspec";
    failures.push(id + " " + version + ": " + reason + "; exact manual review required.");
    return;
  }
  if (review.kind === "third-party") {
    if (expression) {
      failures.push(id + " " + version + ": third-party manual review cannot override a declared non-approved SPDX expression.");
      return;
    }
    if (!verifyThirdPartyReview(review, contentHash, id, version)) return;
  }

  const basis = review.kind === "microsoft" ? "Microsoft terms" : "version-and-hash-pinned third-party review";
  console.log("REVIEWED " + id + " " + version + " [" + review.licence + "; " + basis + "]");
}

function main() {
  const lockFiles = walk(root, file => path.basename(file) === "packages.lock.json");
  if (lockFiles.length === 0) {
    console.error("Licence audit blocked: no packages.lock.json files. Run dotnet restore first.");
    process.exit(1);
  }

  let reviews;
  try {
    reviews = loadManualReviews();
  } catch (error) {
    console.error("Licence audit blocked: " + error.message);
    process.exit(1);
  }

  collectResolvedPackages(lockFiles);
  for (const { id, version, contentHash } of [...packages.values()].sort((a, b) => a.id.localeCompare(b.id))) {
    auditPackage(id, version, contentHash, reviews);
  }

  if (failures.length) {
    console.error("Licence audit blocked:");
    for (const failure of failures) console.error(" - " + failure);
    process.exit(1);
  }
  console.log("Licence metadata and exact manual-review checks passed for " + packages.size + " resolved package/version pairs.");
  console.log("Manual review of EULAs, notices, bundled assets, fonts, patents, trademarks and upstream usage restrictions remains required.");
}

main();
