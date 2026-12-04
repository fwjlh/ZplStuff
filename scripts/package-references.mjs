export function findDirectPackageReferences(projectSource) {
    const packageIds = new Set();
    for (const match of projectSource.matchAll(/<PackageReference\b([^>]*)>/g)) {
        const include = match[1].match(/\bInclude\s*=\s*(["'])(.*?)\1/);
        if (!include) continue;
        for (const packageId of include[2].split(";")) {
            const normalizedId = packageId.trim().toLowerCase();
            if (normalizedId) packageIds.add(normalizedId);
        }
    }
    return packageIds;
}

const msBuildProjectFilePattern = /\\.(?:csproj|fsproj|vbproj|proj|props|targets)$/i;

export function isMSBuildPackageReferenceFile(filePath) {
    return msBuildProjectFilePattern.test(filePath);
}
