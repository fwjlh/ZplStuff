import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import { readRegularFile } from "./nuget-package-paths.mjs";

const root = path.resolve(process.argv[2] ?? path.join(path.dirname(fileURLToPath(import.meta.url)), ".."));
const centralPackagesPath = path.join(root, "Directory.Packages.props");
const lockFilePaths = [
    path.join(root, "src", "ZplStuff.Web", "packages.lock.json"),
    path.join(root, "tests", "ZplStuff.Web.Tests", "packages.lock.json")
];
const requiredPackages = [
    "Microsoft.Data.SqlClient",
    "Microsoft.Data.SqlClient.Extensions.Abstractions",
    "Azure.Identity"
];
const forbiddenPackages = new Map([
    ["microsoft.identity.client.broker", "the optional interactive authentication broker is not part of the supported callback path"],
    ["microsoft.identity.client.nativeinterop", "Microsoft Software License Terms prohibit redistribution"],
    ["microsoft.data.sqlclient.extensions.azure", "the optional Azure extension reintroduces the broker dependency"]
]);
const failures = [];

function readCentralPackageVersions() {
    const xml = readRegularFile(centralPackagesPath, 1024 * 1024, "Directory.Packages.props").toString("utf8");
    const versions = new Map();
    for (const match of xml.matchAll(/<PackageVersion\\b([^>]*)\\/?\\s*>/gi)) {
        const attributes = match[1];
        const id = attributes.match(/\\bInclude\\s*=\\s*["']([^"']+)["']/i)?.[1];
        const version = attributes.match(/\\bVersion\\s*=\\s*["']([^"']+)["']/i)?.[1];
        if (id && version) versions.set(id.toLowerCase(), version);
    }

    for (const packageId of requiredPackages) {
        if (!versions.has(packageId.toLowerCase())) {
            failures.push("Directory.Packages.props has no central version for " + packageId + ".");
        }
    }
    return versions;
}

function readLockFile(lockPath, centralVersions) {
    let lock;
    try {
        lock = JSON.parse(readRegularFile(lockPath, 20 * 1024 * 1024, "NuGet lock file").toString("utf8"));
    } catch (error) {
        failures.push(path.relative(root, lockPath) + ": " + error.message);
        return;
    }

    if (!lock.dependencies || typeof lock.dependencies !== "object" || Array.isArray(lock.dependencies)) {
        failures.push(path.relative(root, lockPath) + ": invalid dependencies object.");
        return;
    }

    const resolved = new Map();
    for (const target of Object.values(lock.dependencies)) {
        if (!target || typeof target !== "object" || Array.isArray(target)) {
            failures.push(path.relative(root, lockPath) + ": invalid target package map.");
            continue;
        }
        for (const [id, details] of Object.entries(target)) {
            if (!details || typeof details !== "object" || Array.isArray(details)) {
                failures.push(path.relative(root, lockPath) + ": invalid package details for " + id + ".");
                continue;
            }
            const normalizedId = id.toLowerCase();
            const blockedReason = forbiddenPackages.get(normalizedId);
            if (blockedReason) {
                failures.push(path.relative(root, lockPath) + ": " + id + " is present; " + blockedReason + ".");
            }
            if (details.resolved === undefined || details.resolved === null || details.resolved === "") continue;
            if (typeof details.resolved !== "string") {
                failures.push(path.relative(root, lockPath) + ": resolved version for " + id + " is not a string.");
                continue;
            }
            const existing = resolved.get(normalizedId);
            if (existing && existing !== details.resolved) {
                failures.push(path.relative(root, lockPath) + ": conflicting resolved versions for " + id + ".");
                continue;
            }
            resolved.set(normalizedId, details.resolved);
        }
    }

    for (const packageId of requiredPackages) {
        const key = packageId.toLowerCase();
        const expected = centralVersions.get(key);
        const actual = resolved.get(key);
        if (!actual) {
            failures.push(path.relative(root, lockPath) + ": " + packageId + " is missing from the resolved graph.");
        } else if (expected && actual !== expected) {
            failures.push(path.relative(root, lockPath) + ": " + packageId + " resolves to " + actual + ", but Directory.Packages.props pins " + expected + ".");
        }
    }
}

function main() {
    let centralVersions;
    try {
        centralVersions = readCentralPackageVersions();
    } catch (error) {
        console.error("SQL Server dependency lock verification failed: " + error.message);
        process.exit(1);
    }

    for (const lockPath of lockFilePaths) {
        if (!fs.existsSync(lockPath)) {
            failures.push(path.relative(root, lockPath) + ": required lock file is missing; run dotnet restore.");
            continue;
        }
        readLockFile(lockPath, centralVersions);
    }

    if (failures.length > 0) {
        console.error("SQL Server dependency lock verification failed:");
        for (const failure of failures) console.error(" - " + failure);
        process.exit(1);
    }

    console.log("SQL Server package pins match both resolved lock graphs; optional broker packages are absent.");
}

main();
