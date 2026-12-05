import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { randomUUID } from "node:crypto";
import { fileURLToPath } from "node:url";
import { isApprovedSpdxExpression } from "./spdx-license-expression.mjs";
import {
    findRedistributableLicenceFiles,
    readRegularFile,
    readNuGetPackageContentHash,
    resolveNuGetPackageDirectory
} from "./nuget-package-paths.mjs";

const root = path.resolve(process.argv[2] ?? path.join(path.dirname(fileURLToPath(import.meta.url)), ".."));
const projectDirectory = path.join(root, "src", "ZplStuff.Web");
const lockFile = path.join(projectDirectory, "packages.lock.json");
const packagesRoot = process.env.NUGET_PACKAGES ?? path.join(os.homedir(), ".nuget", "packages");
const outputDirectory = path.join(projectDirectory, "third-party-licenses");
const manualReviewFile = path.join(path.dirname(fileURLToPath(import.meta.url)), "licence-manual-reviews.json");
const maximumLockFileBytes = 20 * 1024 * 1024;
const maximumNuspecBytes = 2 * 1024 * 1024;
const maximumNoticeBytes = 5 * 1024 * 1024;
const licenceTextDirectory = path.join(path.dirname(fileURLToPath(import.meta.url)), "licences");

function main() {
    const stagingDirectory = fs.mkdtempSync(path.join(projectDirectory, ".third-party-licenses-"));
    try {
        collectIntoStagingDirectory(stagingDirectory);
    } finally {
        fs.rmSync(stagingDirectory, { recursive: true, force: true });
    }
}

function collectIntoStagingDirectory(stagingDirectory) {
    const lock = JSON.parse(readRegularFile(lockFile, maximumLockFileBytes, "packages.lock.json").toString("utf8"));
    const packages = collectResolvedPackages(lock);
    const manualReviews = loadManualReviews();
    const failures = [];
    const manifest = createManifestHeader();

    for (const { id, version, contentHash } of [...packages.values()].sort((a, b) => a.id.localeCompare(b.id))) {
        collectPackageNotice({ id, version, contentHash, stagingDirectory, packagesRoot, failures, manifest, manualReviews });
    }

    if (failures.length > 0) {
        reportFailures(failures);
        process.exitCode = 1;
        return;
    }

    manifest.push("", "This manifest is generated during verification. It is not a substitute for checking package EULAs, patent grants, asset-specific terms or notices outside the package cache.");
    fs.writeFileSync(path.join(stagingDirectory, "README.md"), manifest.join("\n") + "\n", "utf8");
    replacePublishedDirectory(stagingDirectory);
    console.log(`Collected package notices and generated SPDX licence texts for ${packages.size} runtime package/version pairs.`);
}

function collectResolvedPackages(lock) {
    if (!lock || typeof lock !== "object" || !lock.dependencies || typeof lock.dependencies !== "object" || Array.isArray(lock.dependencies)) {
        throw new Error("packages.lock.json has an invalid dependencies object.");
    }

    const packages = new Map();
    for (const target of Object.values(lock.dependencies)) {
        if (!target || typeof target !== "object" || Array.isArray(target)) {
            throw new Error("packages.lock.json contains an invalid target package map.");
        }
        for (const [id, details] of Object.entries(target)) {
            if (!details || typeof details !== "object" || Array.isArray(details)) {
                throw new Error("packages.lock.json contains invalid package metadata.");
            }
            if (details.resolved === undefined || details.resolved === null || details.resolved === "") continue;
            if (typeof details.resolved !== "string") throw new Error("Resolved package versions must be strings.");
            const key = id.toLowerCase() + "/" + details.resolved;
            const existing = packages.get(key);
            if (existing && existing.contentHash !== details.contentHash) {
                throw new Error("packages.lock.json contains conflicting content hashes for " + id + " " + details.resolved + ".");
            }
            packages.set(key, { id, version: details.resolved, contentHash: details.contentHash ?? null });
        }
    }
    return packages;
}

function loadManualReviews() {
    const document = JSON.parse(readRegularFile(manualReviewFile, 128 * 1024, "licence manual-review register").toString("utf8"));
    if (!document || document.schemaVersion !== 1 || !Array.isArray(document.reviews) || document.reviews.length > 100) {
        throw new Error("Licence manual-review register has an unsupported schema.");
    }
    const reviews = new Map();
    for (const review of document.reviews) {
        if (!review || typeof review !== "object" || Array.isArray(review)
            || typeof review.packageId !== "string" || review.packageId.trim() === ""
            || typeof review.version !== "string" || review.version.trim() === ""
            || typeof review.licence !== "string" || review.licence.trim() === ""
            || typeof review.sourceUrl !== "string" || !review.sourceUrl.startsWith("https://")
            || typeof review.termsSummary !== "string" || review.termsSummary.trim() === ""
            || review.approvedForDistribution !== true
            || !["microsoft", "third-party"].includes(review.kind)) {
            throw new Error("Licence manual-review register contains an invalid entry.");
        }
        if (review.kind === "microsoft"
            && (review.publisher !== "Microsoft" || !review.packageId.startsWith("Microsoft."))) {
            throw new Error("Microsoft manual reviews must identify Microsoft as the publisher.");
        }
        if (review.kind === "third-party" && !/^[A-Za-z0-9+/]{86}==$/.test(review.contentHash)) {
            throw new Error("Third-party manual reviews must pin a NuGet SHA-512 content hash.");
        }
        const key = review.packageId.toLowerCase() + "/" + review.version;
        if (reviews.has(key)) throw new Error("Licence manual-review register contains duplicate package/version entries.");
        reviews.set(key, review);
    }
    return reviews;
}

function collectPackageNotice(options) {
    const { id, version, contentHash, stagingDirectory, packagesRoot, failures, manifest, manualReviews } = options;
    if (id.toLowerCase() === "microsoft.identity.client.nativeinterop") {
        failures.push(`${id} ${version}: Microsoft Software License Terms prohibit redistribution.`);
        return;
    }
    let packageDirectory;
    let files;
    try {
        packageDirectory = resolveNuGetPackageDirectory(packagesRoot, id, version);
        if (!isExistingDirectory(packageDirectory)) {
            failures.push(`${id} ${version}: missing from NuGet cache.`);
            return;
        }
        verifyPackageContentHash(packageDirectory, contentHash, id, version);
        files = findRedistributableLicenceFiles(packageDirectory);
    } catch (error) {
        failures.push(`${id} ${version}: ${error.message}`);
        return;
    }

    const nuspecFiles = fs.readdirSync(packageDirectory).filter(file => file.toLowerCase().endsWith(".nuspec"));
    if (nuspecFiles.length !== 1) {
        failures.push(`${id} ${version}: expected one nuspec, found ${nuspecFiles.length}.`);
        return;
    }

    let nuspec;
    try {
        nuspec = readRegularFile(path.join(packageDirectory, nuspecFiles[0]), maximumNuspecBytes, "NuGet package nuspec").toString("utf8");
    } catch (error) {
        failures.push(`${id} ${version}: ${error.message}`);
        return;
    }

    const manualReview = manualReviews.get(id.toLowerCase() + "/" + version);
    if (manualReview?.kind === "third-party" && manualReview.contentHash !== contentHash) {
        failures.push(id + " " + version + ": manual-review content hash does not match packages.lock.json.");
        return;
    }
    if (manualReview?.kind === "microsoft"
        && (id !== "Microsoft.Data.SqlClient.SNI.runtime" || version !== "8.0.0"
            || manualReview.publisher !== "Microsoft"
            || manualReview.sourceUrl !== "https://github.com/dotnet/SqlClient/blob/main/NOTICE.txt")) {
        failures.push(id + " " + version + ": Microsoft manual review does not match the approved package, version, publisher and notice source.");
        return;
    }
    const metadata = readPackageMetadata(nuspec, manualReview);
    let sourceFiles;
    try {
        sourceFiles = files.map(file => ({
            relativePath: path.relative(packageDirectory, file),
            contents: readRegularFile(file, maximumNoticeBytes, "Package licence/notice file")
        }));
    } catch (error) {
        failures.push(id + " " + version + ": " + error.message);
        return;
    }
    if (sourceFiles.length === 0) {
        try {
            sourceFiles = createFallbackLicenceFiles(metadata, id, version, manualReview, contentHash);
        } catch (error) {
            failures.push(id + " " + version + ": " + error.message);
            return;
        }
    }
    if (sourceFiles.length === 0) {
        failures.push(id + " " + version + ": no package notice or supported SPDX licence text is available.");
        return;
    }

    const destination = path.join(stagingDirectory, id + "-" + version);
    const names = [];
    try {
        for (const file of sourceFiles) {
            const target = path.join(destination, file.relativePath);
            fs.mkdirSync(path.dirname(target), { recursive: true });
            fs.writeFileSync(target, file.contents, { flag: "wx" });
            names.push(file.relativePath.replaceAll(path.sep, "/"));
        }
    } catch (error) {
        failures.push(id + " " + version + ": " + error.message);
        fs.rmSync(destination, { recursive: true, force: true });
        return;
    }

    manifest.push("| " + [
        id,
        version,
        metadata.licence || "Manual review required",
        metadata.project || "Not declared",
        names.join(", ")
    ].map(escapeMarkdownCell).join(" | ") + " |");
}

function verifyPackageContentHash(packageDirectory, contentHash, id, version) {
    if (typeof contentHash !== "string" || !/^[A-Za-z0-9+/]{86}==$/.test(contentHash)) {
        throw new Error("packages.lock.json has no valid NuGet SHA-512 content hash.");
    }

    const cachedHash = readNuGetPackageContentHash(packageDirectory);
    if (cachedHash !== contentHash) {
        throw new Error("NuGet package content hash does not match packages.lock.json.");
    }
}

function isExistingDirectory(directory) {
    try {
        return fs.lstatSync(directory).isDirectory();
    } catch (error) {
        if (error.code === "ENOENT") return false;
        throw error;
    }
}

function readPackageMetadata(nuspec, manualReview) {
    const getTag = name => nuspec.match(new RegExp("<" + name + "[^>]*>([\\s\\S]*?)</" + name + ">", "i"))?.[1]?.trim().replace(/&amp;/g, "&") ?? "";
    const licence = nuspec.match(/<license\s+[^>]*type=["']expression["'][^>]*>([\s\S]*?)<\/license>/i)?.[1]?.trim() ?? "";
    const project = safeProjectReference(getTag("projectUrl") || getTag("repositoryUrl"));
    return {
        licence: manualReview?.licence || licence,
        expression: licence,
        project,
        authors: getTag("authors"),
        copyright: getTag("copyright")
    };
}

function createFallbackLicenceFiles(metadata, id, version, manualReview, contentHash) {
    if (manualReview?.kind === "microsoft") {
        if (id !== "Microsoft.Data.SqlClient.SNI.runtime" || version !== "8.0.0"
            || manualReview.publisher !== "Microsoft"
            || manualReview.sourceUrl !== "https://github.com/dotnet/SqlClient/blob/main/NOTICE.txt") {
            throw new Error("Microsoft manual review has no matching vendored upstream notice.");
        }
        return [{
            relativePath: "Microsoft.Data.SqlClient.NOTICE.txt",
            contents: readRegularFile(
                path.join(licenceTextDirectory, "Microsoft.Data.SqlClient.NOTICE.txt"),
                maximumNoticeBytes,
                "Vendored Microsoft SqlClient notice")
        }];
    }

    if (manualReview?.kind === "third-party" && manualReview.contentHash !== contentHash) {
        throw new Error("Third-party manual-review content hash does not match packages.lock.json.");
    }
    const expression = metadata.expression || (manualReview?.kind === "third-party" ? manualReview.licence : "");
    if (!expression || !isApprovedSpdxExpression(expression)) {
        throw new Error("No upstream notice file or approved SPDX licence expression is available.");
    }

    const identifiers = expression.match(/[A-Za-z0-9.+-]+/g) ?? [];
    const operators = identifiers.filter(value => value === "AND" || value === "OR");
    const licenceIds = [...new Set(identifiers.filter(value => value !== "AND" && value !== "OR"))];
    if (identifiers.join(" ") !== expression || licenceIds.some(value => !["MIT", "Apache-2.0"].includes(value))
        || operators.length !== identifiers.length - licenceIds.length) {
        throw new Error("Approved SPDX expression has no complete vendored licence-text mapping.");
    }

    const files = licenceIds.map(licenceId => {
        let contents = readRegularFile(
            path.join(licenceTextDirectory, licenceId + ".txt"),
            maximumNoticeBytes,
            "Vendored SPDX " + licenceId + " text");
        if (licenceId === "MIT" && metadata.copyright) {
            contents = Buffer.from(
                contents.toString("utf8").replace(
                    "Copyright (c) <year> <copyright holders>",
                    metadata.copyright),
                "utf8");
        }
        return { relativePath: "LICENSE-" + licenceId + ".txt", contents };
    });
    const attribution = [
        "Package: " + id + " " + version,
        "Declared/reviewed licence: " + expression,
        "NuGet authors: " + (metadata.authors || "Not declared"),
        "NuGet copyright: " + (metadata.copyright || "Not declared"),
        "Upstream project: " + (metadata.project || "Not declared"),
        "",
        "The package did not contain a redistributable LICENSE/NOTICE/COPYING file. The canonical SPDX licence text is included above; this metadata records the package attribution supplied by its nuspec."
    ].join("\n") + "\n";
    files.push({ relativePath: "PACKAGE-ATTRIBUTION.txt", contents: Buffer.from(attribution, "utf8") });
    return files;
}
function safeProjectReference(value) {
    try {
        const url = new URL(value);
        if (!["http:", "https:"].includes(url.protocol) || url.username || url.password) return "";
        return url.toString();
    } catch {
        return "";
    }
}

function escapeMarkdownCell(value) {
    return String(value)
        .replaceAll("&", "&amp;")
        .replaceAll("\\", "\\\\")
        .replaceAll("|", "\\|")
        .replace(/[\r\n\t]/g, " ")
        .replaceAll("<", "&lt;")
        .replaceAll(">", "&gt;")
        .replaceAll("`", "&#96;");
}

function createManifestHeader() {
    return [
        "# Runtime third-party licence files",
        "",
        "Generated from src/ZplStuff.Web/packages.lock.json. Package-supplied notices are preserved; when absent, approved SPDX text and NuGet attribution metadata are included.",
        "",
        "| Package | Version | Declared or reviewed licence | Upstream project | Included files |",
        "|---|---:|---|---|---|"
    ];
}

function reportFailures(failures) {
    console.error("Third-party licence collection blocked:");
    for (const failure of failures) console.error(" - " + failure);
}

function replacePublishedDirectory(stagingDirectory) {
    const backupDirectory = outputDirectory + ".backup-" + randomUUID();
    let previousDirectoryMoved = false;
    try {
        fs.renameSync(outputDirectory, backupDirectory);
        previousDirectoryMoved = true;
    } catch (error) {
        if (error.code !== "ENOENT") throw error;
    }

    try {
        fs.renameSync(stagingDirectory, outputDirectory);
    } catch (error) {
        if (previousDirectoryMoved) fs.renameSync(backupDirectory, outputDirectory);
        throw error;
    }

    if (previousDirectoryMoved) fs.rmSync(backupDirectory, { recursive: true, force: true });
}

main();
