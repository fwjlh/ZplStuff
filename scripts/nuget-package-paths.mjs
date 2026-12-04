import fs from "node:fs";
import path from "node:path";

const packageIdPattern = /^[A-Za-z0-9][A-Za-z0-9._-]{0,99}$/;
const packageVersionPattern = /^\d+\.\d+\.\d+(?:\.\d+)?(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?(?:\+[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?$/;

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

function visitDirectory(directory, files) {
    const metadata = fs.lstatSync(directory);
    if (metadata.isSymbolicLink() || !metadata.isDirectory()) {
        throw new Error("Package licence traversal refuses symbolic links and non-directory roots.");
    }

    for (const entry of fs.readdirSync(directory, { withFileTypes: true })) {
        const fullPath = path.join(directory, entry.name);
        const entryMetadata = fs.lstatSync(fullPath);
        if (entryMetadata.isSymbolicLink()) {
            throw new Error("Package licence traversal refuses symbolic links: " + entry.name);
        }
        if (entryMetadata.isDirectory()) {
            visitDirectory(fullPath, files);
            continue;
        }
        if (!entryMetadata.isFile()) {
            throw new Error("Package licence traversal refuses special filesystem entries: " + entry.name);
        }
        if (isLicenceNoticeFile(entry.name) || isLicenceDirectoryPath(fullPath)) {
            files.push(fullPath);
        }
    }
}

function isLicenceNoticeFile(name) {
    return /^(license|notice|copying|copyright|third.party)/i.test(name);
}

function isLicenceDirectoryPath(filePath) {
    return /(^|[\\/])(licenses?|notices?)([\\/]|$)/i.test(filePath);
}
