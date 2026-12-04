import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { findRedistributableLicenceFiles, readRegularFile, resolveNuGetPackageDirectory } from "./nuget-package-paths.mjs";
import { isApprovedSpdxExpression } from "./spdx-license-expression.mjs";
import { inspectDirectPackageReferences, isMSBuildPackageReferenceFile } from "./package-references.mjs";

const root = path.resolve(process.argv[2] ?? path.join(path.dirname(fileURLToPath(import.meta.url)), ".."));
const packagesRoot = process.env.NUGET_PACKAGES ?? path.join(os.homedir(), ".nuget", "packages");
const failures = [];
const packages = new Map();
const direct = new Set();
let hasUnresolvedDirectReferences = false;
const maximumRepositoryEntries = 100_000;
const maximumRepositoryDepth = 64;
const maximumProjectFileBytes = 2 * 1024 * 1024;
const maximumLockFileBytes = 20 * 1024 * 1024;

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

const lockFiles = walk(root, file => path.basename(file) === "packages.lock.json");
if (lockFiles.length === 0) {
  console.error("Licence audit blocked: no packages.lock.json files. Run dotnet restore first.");
  process.exit(1);
}

for (const projectFile of walk(root, isMSBuildPackageReferenceFile)) {
  const source = readRegularFile(projectFile, maximumProjectFileBytes, "project file").toString("utf8");
  const references = inspectDirectPackageReferences(source);
  for (const packageId of references.packageIds) direct.add(packageId);
  hasUnresolvedDirectReferences ||= references.hasUnresolvedReferences;
}

for (const lockFile of lockFiles) {
  const lock = JSON.parse(readRegularFile(lockFile, maximumLockFileBytes, "packages.lock.json").toString("utf8"));
  if (!lock.dependencies || typeof lock.dependencies !== "object" || Array.isArray(lock.dependencies)) {
    failures.push(`${lockFile}: invalid dependencies object.`);
    continue;
  }
  for (const target of Object.values(lock.dependencies)) {
    if (!target || typeof target !== "object" || Array.isArray(target)) {
      failures.push(`${lockFile}: invalid target package map.`);
      continue;
    }
    for (const [id, details] of Object.entries(target)) {
      if (!details || typeof details !== "object" || Array.isArray(details)) {
        failures.push(`${lockFile}: invalid package metadata for ${id}.`);
        continue;
      }
      if (details.resolved === undefined || details.resolved === null || details.resolved === "") continue;
      if (typeof details.resolved !== "string") {
        failures.push(`${lockFile}: resolved version for ${id} is not a string.`);
        continue;
      }
      packages.set(id.toLowerCase() + "/" + details.resolved, { id, version: details.resolved });
    }
  }
}

for (const { id, version } of [...packages.values()].sort((a, b) => a.id.localeCompare(b.id))) {
  let packageDirectory;
  try {
    packageDirectory = resolveNuGetPackageDirectory(packagesRoot, id, version);
  } catch (error) {
    failures.push(`${id} ${version}: ${error.message}`);
    continue;
  }
  if (!fs.existsSync(packageDirectory)) {
    failures.push(`${id} ${version}: missing from NuGet cache; restore again.`);
    continue;
  }
  try {
    findRedistributableLicenceFiles(packageDirectory);
  } catch (error) {
    failures.push(`${id} ${version}: ${error.message}`);
    continue;
  }
  const nuspecs = fs.readdirSync(packageDirectory).filter(file => file.toLowerCase().endsWith(".nuspec"));
  if (nuspecs.length !== 1) {
    failures.push(`${id} ${version}: expected one nuspec, found ${nuspecs.length}; manual review required.`);
    continue;
  }
  let nuspec;
  try {
    nuspec = readRegularFile(path.join(packageDirectory, nuspecs[0]), 2 * 1024 * 1024, "NuGet package nuspec").toString("utf8");
  } catch (error) {
    failures.push(`${id} ${version}: ${error.message}`);
    continue;
  }
  if (id.toLowerCase() === "sixlabors.imagesharp" && version === "3.2.1"
      && !direct.has(id.toLowerCase()) && !hasUnresolvedDirectReferences) {
    console.log("PASS SixLabors.ImageSharp 3.2.1 [Split License: Apache-2.0 grant for transitive dependency]");
    continue;
  }
  const match = nuspec.match(/<license\s+[^>]*type=["']expression["'][^>]*>([\s\S]*?)<\/license>/i);
  if (!match) {
    failures.push(`${id} ${version}: no SPDX licence expression in nuspec; manual review required.`);
    continue;
  }
  const expression = match[1].trim().replaceAll("&amp;", "&");
  if (!isApprovedSpdxExpression(expression)) {
    failures.push(`${id} ${version}: malformed or non-approved SPDX licence expression '${expression}'.`);
  } else {
    console.log(`PASS ${id} ${version} [${expression}]`);
  }
}

if (failures.length) {
  console.error("Licence audit blocked:");
  for (const failure of failures) console.error(" - " + failure);
  process.exit(1);
}
console.log(`Licence metadata allowlist passed for ${packages.size} resolved package/version pairs.`);
console.log("Manual review of EULAs, notices, bundled assets, fonts, patents, trademarks and upstream usage restrictions is still required.");
