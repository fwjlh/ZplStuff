function decodeXmlPackageValue(value) {
    if (/[$@%]\(/.test(value)) return null;

    const decoded = value.replace(/&(?:#x[0-9a-fA-F]+|#\d+|amp|quot|apos|lt|gt);/g, entity => {
        if (entity === "&amp;") return "&";
        if (entity === "&quot;") return '"';
        if (entity === "&apos;") return "'";
        if (entity === "&lt;") return "<";
        if (entity === "&gt;") return ">";
        const hexadecimal = entity.startsWith("&#x");
        const digits = entity.slice(hexadecimal ? 3 : 2, -1);
        const codePoint = Number.parseInt(digits, hexadecimal ? 16 : 10);
        if (!Number.isSafeInteger(codePoint) || !isXmlCharacter(codePoint)) return "\u0000";
        return String.fromCodePoint(codePoint);
    });

    if (decoded.includes("\u0000") || /&[^;\s]*;/.test(decoded)) return null;
    const unescaped = decodeMsBuildEscapes(decoded);
    if (/[$@%]\(/.test(unescaped)) return null;
    return unescaped;
}

function decodeMsBuildEscapes(value) {
    return value.replace(/%([0-9a-fA-F]{2})/g, (_, hexadecimal) =>
        String.fromCharCode(Number.parseInt(hexadecimal, 16)));
}

function isXmlCharacter(codePoint) {
    return codePoint === 0x09 || codePoint === 0x0a || codePoint === 0x0d
        || (codePoint >= 0x20 && codePoint <= 0xd7ff)
        || (codePoint >= 0xe000 && codePoint <= 0xfffd)
        || (codePoint >= 0x10000 && codePoint <= 0x10ffff);
}

export function inspectDirectPackageReferences(projectSource) {
    const packageIds = new Set();
    let hasUnresolvedReferences = false;

    for (const match of projectSource.matchAll(/<PackageReference\b((?:"[^"]*"|'[^']*'|[^'">])*)>/g)) {
        const include = match[1].match(/\bInclude\s*=\s*(["'])(.*?)\1/);
        if (!include) continue;
        const decodedInclude = decodeXmlPackageValue(include[2]);
        if (decodedInclude === null) {
            hasUnresolvedReferences = true;
            continue;
        }
        for (const packageId of decodedInclude.split(";")) {
            const normalizedId = packageId.trim().toLowerCase();
            if (normalizedId) packageIds.add(normalizedId);
        }
    }
    return { packageIds, hasUnresolvedReferences };
}

export function findDirectPackageReferences(projectSource) {
    return inspectDirectPackageReferences(projectSource).packageIds;
}

const msBuildProjectFilePattern = /\.(?:csproj|fsproj|vbproj|proj|props|targets)$/i;

export function isMSBuildPackageReferenceFile(filePath) {
    return msBuildProjectFilePattern.test(filePath);
}
