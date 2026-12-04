import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { findRedistributableLicenceFiles, resolveNuGetPackageDirectory } from "./nuget-package-paths.mjs";

const root = path.resolve(process.argv[2] ?? path.join(path.dirname(fileURLToPath(import.meta.url)), ".."));
const projectDirectory = path.join(root, "src", "ZplStuff.Web");
const lockFile = path.join(projectDirectory, "packages.lock.json");
const packagesRoot = process.env.NUGET_PACKAGES ?? path.join(os.homedir(), ".nuget", "packages");
const outputDirectory = path.join(projectDirectory, "third-party-licenses");
const failures = [];

if (!fs.existsSync(lockFile)) {
  console.error("Third-party licence collection blocked: restore the Web project to generate packages.lock.json.");
  process.exit(1);
}
const lockMetadata = fs.lstatSync(lockFile);
if (lockMetadata.isSymbolicLink() || !lockMetadata.isFile()) {
  console.error("Third-party licence collection blocked: packages.lock.json must be a regular file.");
  process.exit(1);
}

const lock = JSON.parse(fs.readFileSync(lockFile, "utf8"));
const packages = new Map();
for (const target of Object.values(lock.dependencies ?? {})) {
  for (const [id, details] of Object.entries(target)) {
    if (details.resolved) packages.set(id.toLowerCase() + "/" + details.resolved, { id, version: details.resolved });
  }
}

fs.rmSync(outputDirectory, { recursive: true, force: true });
fs.mkdirSync(outputDirectory, { recursive: true });
const manifest = [
  "# Runtime third-party licence files",
  "",
  "Generated from src/ZplStuff.Web/packages.lock.json. Each package's upstream licence/notice files are copied into its package subdirectory.",
  "",
  "| Package | Version | Declared licence | Upstream project | Included files |",
  "|---|---:|---|---|---|"
];

for (const { id, version } of [...packages.values()].sort((a, b) => a.id.localeCompare(b.id))) {
  let packageDirectory;
  let files;
  try {
    packageDirectory = resolveNuGetPackageDirectory(packagesRoot, id, version);
    if (fs.existsSync(packageDirectory)) files = findRedistributableLicenceFiles(packageDirectory);
  } catch (error) {
    failures.push(`${id} ${version}: ${error.message}`);
    continue;
  }
  if (!fs.existsSync(packageDirectory)) {
    failures.push(`${id} ${version}: missing from NuGet cache.`);
    continue;
  }
  const nuspecFiles = fs.readdirSync(packageDirectory).filter(file => file.toLowerCase().endsWith(".nuspec"));
  if (nuspecFiles.length !== 1) {
    failures.push(`${id} ${version}: expected one nuspec, found ${nuspecFiles.length}.`);
    continue;
  }
  const nuspec = fs.readFileSync(path.join(packageDirectory, nuspecFiles[0]), "utf8");
  const getTag = name => nuspec.match(new RegExp("<" + name + "[^>]*>([\\s\\S]*?)</" + name + ">", "i"))?.[1]?.trim().replace(/&amp;/g, "&") ?? "";
  let licence = nuspec.match(/<license\s+[^>]*type=["']expression["'][^>]*>([\s\S]*?)<\/license>/i)?.[1]?.trim() ?? "";
  if (id === "SixLabors.ImageSharp" && version === "3.2.1") licence = "Six Labors Split License (Apache-2.0 grant for transitive use)";
  const projectUrl = getTag("projectUrl") || getTag("repositoryUrl");
  const authors = getTag("authors");
  if (files.length === 0) {
    failures.push(`${id} ${version}: no upstream LICENSE/NOTICE/COPYING file to redistribute.`);
    continue;
  }
  const destination = path.join(outputDirectory, id + "-" + version);
  fs.mkdirSync(destination, { recursive: true });
  const names = [];
  for (const file of files) {
    const relative = path.relative(packageDirectory, file);
    const target = path.join(destination, relative);
    fs.mkdirSync(path.dirname(target), { recursive: true });
    fs.copyFileSync(file, target);
    names.push(relative.replaceAll(path.sep, "/"));
  }
  manifest.push(`| ${id} | ${version} | ${licence || "Manual review required"} | ${projectUrl || authors || "Not declared"} | ${names.join(", ")} |`);
}

if (failures.length) {
  console.error("Third-party licence collection blocked:");
  for (const failure of failures) console.error(" - " + failure);
  process.exit(1);
}

manifest.push("", "This manifest is generated during verification. It is not a substitute for checking package EULAs, patent grants, asset-specific terms or notices outside the package cache.");
fs.writeFileSync(path.join(outputDirectory, "README.md"), manifest.join("\n") + "\n", "utf8");
console.log(`Collected upstream licence/notice files for ${packages.size} runtime package/version pairs.`);
