import fs from "node:fs";
import path from "node:path";

const packageIdPattern = /^[A-Za-z0-9][A-Za-z0-9._-]{0,99}$/;
const packageVersionPattern = /^\d+\.\d+\.\d+(?:\.\d+)?(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?(?:\+[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?$/;
const maximumPackageVersionLength = 240;
const maximumPackageEntries = 50_000;
const maximumDirectoryDepth = 64;
const maximumLicenceFileBytes = 5n * 1024n * 1024n;
const maximumTotalLicenceBytes = 50n * 1024n * 1024n;

export function resolveNuGetPackageDirectory(packagesRoot, packageId, version) {
    if (typeof packageId !== "string" || !packageIdPattern.test(packageId)) {
        throw new Error("Package ID contains invalid path characters or exceeds the NuGet ID limit.");
    }
    if (typeof version !== "string" || version.length > maximumPackageVersionLength) {
        throw new Error("Package version exceeds the 240-character path-segment limit.");
    }
    if (!packageVersionPattern.test(version)) {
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

export function readNuGetPackageContentHash(packageDirectory) {
    const metadataPath = path.join(packageDirectory, ".nupkg.metadata");
    const metadata = JSON.parse(readRegularFile(
        metadataPath,
        16 * 1024,
        "NuGet package metadata"
    ).toString("utf8"));

    if (!metadata || typeof metadata !== "object" || Array.isArray(metadata)
        || metadata.version !== 2
        || typeof metadata.contentHash !== "string"
        || !/^[A-Za-z0-9+/]{86}==$/.test(metadata.contentHash)) {
        throw new Error("NuGet package metadata has no valid content hash.");
    }
    return metadata.contentHash;
}

export function readRegularFile(filePath, maximumBytes, description) {
    if (!Number.isSafeInteger(maximumBytes) || maximumBytes < 0) {
        throw new Error("File size limit must be a non-negative safe integer.");
    }

    const maximum = BigInt(maximumBytes);
    const initial = fs.lstatSync(filePath, { bigint: true });
    assertRegularFile(initial, maximum, description);

    const flags = fs.constants.O_RDONLY |
        (fs.constants.O_NONBLOCK ?? 0) |
        0;
    const descriptor = fs.openSync(filePath, flags);
    try {
        const opened = fs.fstatSync(descriptor, { bigint: true });
        const currentPath = fs.lstatSync(filePath, { bigint: true });
        if (currentPath.isSymbolicLink() || !sameFileIdentity(opened, currentPath)) {
            throw new Error(description + " changed identity while it was opened.");
        }
        assertRegularFile(opened, maximum, description);

        const contents = Buffer.alloc(Number(opened.size));
        readExactFileContents(descriptor, contents, description);
        const afterRead = fs.fstatSync(descriptor, { bigint: true });
        if (!sameFileSnapshot(opened, afterRead)) {
            throw new Error(description + " changed while it was being read.");
        }
        return contents;
    } finally {
        fs.closeSync(descriptor);
    }
}

function assertRegularFile(metadata, maximumBytes, description) {
    if (!metadata.isFile() || metadata.isSymbolicLink()) {
        throw new Error(description + " must be a regular file.");
    }
    if (metadata.size > maximumBytes) {
        throw new Error(description + " exceeds its configured size limit.");
    }
}

function readExactFileContents(descriptor, contents, description) {
    let offset = 0;
    while (offset < contents.length) {
        const bytesRead = fs.readSync(descriptor, contents, offset, contents.length - offset, offset);
        if (bytesRead === 0) throw new Error(description + " was truncated while being read.");
        offset += bytesRead;
    }

    const extraByte = Buffer.alloc(1);
    if (fs.readSync(descriptor, extraByte, 0, 1, contents.length) !== 0) {
        throw new Error(description + " grew while it was being read.");
    }
}

function sameFileIdentity(left, right) {
    return left.isFile() && right.isFile() && left.dev === right.dev && left.ino === right.ino;
}

function sameFileSnapshot(left, right) {
    return sameFileIdentity(left, right) &&
        left.size === right.size &&
        left.mtimeNs === right.mtimeNs &&
        left.ctimeNs === right.ctimeNs;
}

export function findRedistributableLicenceFiles(packageDirectory) {
    const files = [];
    visitDirectory(packageDirectory, files);
    return files;
}

function assertExistingDirectoriesAreNotLinks(directories) {
    const checkedDirectories = new Set();
    for (const directory of directories) {
        const resolvedDirectory = path.resolve(directory);
        const root = path.parse(resolvedDirectory).root;
        let currentDirectory = root;
        for (const segment of resolvedDirectory.slice(root.length).split(path.sep).filter(Boolean)) {
            currentDirectory = path.join(currentDirectory, segment);
            if (checkedDirectories.has(currentDirectory)) continue;
            let metadata;
            try {
                metadata = fs.lstatSync(currentDirectory);
            } catch (error) {
                if (error.code === "ENOENT") break;
                throw error;
            }
            if (metadata.isSymbolicLink() || !metadata.isDirectory()) {
                throw new Error("NuGet package cache paths must be real directories, not links or special files.");
            }
            checkedDirectories.add(currentDirectory);
        }
    }
}

function visitDirectory(rootDirectory, files) {
    const pendingDirectories = [{ path: rootDirectory, relativePath: "", depth: 0 }];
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
                const relativePath = path.join(current.relativePath, entry.name);
                const entryMetadata = fs.lstatSync(fullPath, { bigint: true });
                if (entryMetadata.isSymbolicLink()) {
                    throw new Error("Package licence traversal refuses symbolic links: " + entry.name);
                }
                if (entryMetadata.isDirectory()) {
                    if (current.depth >= maximumDirectoryDepth) {
                        throw new Error("Package licence traversal exceeds the 64-directory depth limit.");
                    }
                    pendingDirectories.push({ path: fullPath, relativePath, depth: current.depth + 1 });
                    continue;
                }
                if (!entryMetadata.isFile()) {
                    throw new Error("Package licence traversal refuses special filesystem entries: " + entry.name);
                }
                if (!isLicenceNoticeFile(entry.name) && !isLicenceDirectoryPath(relativePath)) continue;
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

function isLicenceDirectoryPath(relativePath) {
    return /(^|[\\/])(licenses?|notices?)([\\/]|$)/i.test(relativePath);
}
