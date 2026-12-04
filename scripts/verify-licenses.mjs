import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { findRedistributableLicenceFiles, readRegularFile, resolveNuGetPackageDirectory } from "./nuget-package-paths.mjs";

const root = path.resolve(process.argv[2] ?? path.join(path.dirname(fileURLToPath(import.meta.url)), ".."));
const packagesRoot = process.env.NUGET_PACKAGES ?? path.join(os.homedir(), ".nuget", "packages");
const allowed = new Set(["MIT", "Apache-2.0", "BSD-2-Clause", "BSD-3-Clause", "ISC", "0BSD", "CC0-1.0", "Unlicense", "Zlib"]);
const failures = [];
const packages = new Map();
const direct = new Set();

function walk(directory, predicate) {
  const matches = [];
  for (const entry of fs.readdirSync(directory, { withFileTypes: true })) {
    const full = path.join(directory, entry.name);
    if (entry.isSymbolicLink()) continue;
    if (entry.isDirectory()) matches.push(...walk(full, predicate));
    else if (predicate(full)) matches.push(full);
  }
  return matches;
}

const lockFiles = walk(root, file => path.basename(file) === "packages.lock.json");
if (lockFiles.length === 0) {
  console.error("Licence audit blocked: no packages.lock.json files. Run dotnet restore first.");
  process.exit(1);
}

for (const projectFile of walk(root, file => file.endsWith(".csproj"))) {
  const source = fs.readFileSync(projectFile, "utf8");
  for (const match of source.matchAll(/<PackageReference\s+Include=["']([^"']+)["']/g)) direct.add(match[1]);
}

for (const lockFile of lockFiles) {
  const lock = JSON.parse(fs.readFileSync(lockFile, "utf8"));
  for (const target of Object.values(lock.dependencies ?? {})) {
    for (const [id, details] of Object.entries(target)) {
      if (details.resolved) packages.set(id.toLowerCase() + "/" + details.resolved, { id, version: details.resolved });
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
  const nuspec = readRegularFile(path.join(packageDirectory, nuspecs[0]), 2 * 1024 * 1024, "NuGet package nuspec").toString("utf8");
  if (id === "SixLabors.ImageSharp" && version === "3.2.1" && !direct.has(id)) {
    console.log("PASS SixLabors.ImageSharp 3.2.1 [Split License: Apache-2.0 grant for transitive dependency]");
    continue;
  }
  const match = nuspec.match(/<license\s+[^>]*type=["']expression["'][^>]*>([\s\S]*?)<\/license>/i);
  if (!match) {
    failures.push(`${id} ${version}: no SPDX licence expression in nuspec; manual review required.`);
    continue;
  }
  const expression = match[1].trim().replaceAll("&amp;", "&");
  const ids = expression.match(/[A-Za-z0-9.+-]+/g) ?? [];
  const unknown = ids.filter(token => !["AND", "OR", "WITH"].includes(token) && !allowed.has(token));
  if (unknown.length) failures.push(`${id} ${version}: non-approved licence expression '${expression}'.`);
  else console.log(`PASS ${id} ${version} [${expression}]`);
}

if (failures.length) {
  console.error("Licence audit blocked:");
  for (const failure of failures) console.error(" - " + failure);
  process.exit(1);
}
console.log(`Licence metadata allowlist passed for ${packages.size} resolved package/version pairs.`);
console.log("Manual review of EULAs, notices, bundled assets, fonts, patents, trademarks and upstream usage restrictions is still required.");
