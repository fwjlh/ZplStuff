import fs from "node:fs";
import path from "node:path";

const packageIdPattern = /^[A-Za-z0-9][A-Za-z0-9._-]{0,99}$/;
const packageVersionPattern = /^\d+\.\d+\.\d+(?:\.\d+)?(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?(?:\+[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?$/;
const maximumPackageEntries = 50_000;
const maximumDirectoryDepth = 64;
const maximumLicenceFileBytes = 5n * 1024n * 1024n;
const maximumTotalLicenceBytes = 50n * 1024n * 1024n;

export function resolveNuGetPackageDirectory(packagesRoot, packageId, version) {
    if (typeof packageId !== "string" || !packageIdPattern.test(packageId)) {
        throw new Error("Package ID contains invalid path characters or exceeds the NuGet ID limit.");
    }
    if (typeof version !== "string" || !packageVersionPattern.test(version)) {
        throw new Error("Package version is not a safe normalized NuGet version.");
    }

    const root = path.resolve(packagesRoot);
    const packageDirectory = path.resolve(root, packageId.toLowerCase(), version);
    const relative = path.relative(root, packageDirectory);
    if (relative === "" || relative === ".." || relative.startsWith(".." + path.sep) || path.isAbsolute(relative)) {
        throw new Error("Resolved package path escapes the NuGet package cache.");
    }

    assertExistingDirectoriesAreNotLinks([
        root,
        path.join(root, packageId.toLowerCase()),
        packageDirectory
    ]);
    return packageDirectory;
}

export function findRedistributableLicenceFiles(packageDirectory) {
    const files = [];
    visitDirectory(packageDirectory, files);
    return files;
}

function assertExistingDirectoriesAreNotLinks(directories) {
    for (const directory of directories) {
        let metadata;
        try {
            metadata = fs.lstatSync(directory);
        } catch (error) {
            if (error.code === "ENOENT") return;
            throw error;
        }
        if (metadata.isSymbolicLink() || !metadata.isDirectory()) {
            throw new Error("NuGet package cache paths must be real directories, not links or special files.");
        }
    }
}

function visitDirectory(rootDirectory, files) {
    const pendingDirectories = [{ path: rootDirectory, depth: 0 }];
    let visitedEntries = 0;
    let totalLicenceBytes = 0n;

    while (pendingDirectories.length > 0) {
        const current = pendingDirectories.pop();
        const directoryMetadata = fs.lstatSync(current.path);
        if (directoryMetadata.isSymbolicLink() || !directoryMetadata.isDirectory()) {
            throw new Error("Package licence traversal refuses symbolic links and non-directory roots.");
        }

        const directory = fs.opendirSync(current.path);
        try {
            let entry;
            while ((entry = directory.readSync()) !== null) {
                visitedEntries++;
                if (visitedEntries > maximumPackageEntries) {
                    throw new Error("Package licence traversal exceeds the 50,000-entry limit.");
                }

                const fullPath = path.join(current.path, entry.name);
                const entryMetadata = fs.lstatSync(fullPath, { bigint: true });
                if (entryMetadata.isSymbolicLink()) {
                    throw new Error("Package licence traversal refuses symbolic links: " + entry.name);
                }
                if (entryMetadata.isDirectory()) {
                    if (current.depth >= maximumDirectoryDepth) {
                        throw new Error("Package licence traversal exceeds the 64-directory depth limit.");
                    }
                    pendingDirectories.push({ path: fullPath, depth: current.depth + 1 });
                    continue;
                }
                if (!entryMetadata.isFile()) {
                    throw new Error("Package licence traversal refuses special filesystem entries: " + entry.name);
                }
                if (!isLicenceNoticeFile(entry.name) && !isLicenceDirectoryPath(fullPath)) continue;
                if (entryMetadata.size > maximumLicenceFileBytes) {
                    throw new Error("A package licence/notice file exceeds the 5 MB per-file limit: " + entry.name);
                }
                if (totalLicenceBytes > maximumTotalLicenceBytes - entryMetadata.size) {
                    throw new Error("Package licence/notice files exceed the 50 MB aggregate limit.");
                }
                totalLicenceBytes += entryMetadata.size;
                files.push(fullPath);
            }
        } finally {
            directory.closeSync();
        }
    }
}
function isLicenceNoticeFile(name) {
    return /^(license|notice|copying|copyright|third.party)/i.test(name);
}

function isLicenceDirectoryPath(filePath) {
    return /(^|[\\/])(licenses?|notices?)([\\/]|$)/i.test(filePath);
}
