import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { spawnSync } from "node:child_process";
import { after, test } from "node:test";
import { fileURLToPath } from "node:url";

const sourceDirectory = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../../scripts");
const fixtureRoots = [];

function createAuditFixture(packages, reviews) {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-licence-audit-"));
    fixtureRoots.push(root);
    const scriptsDirectory = path.join(root, "scripts");
    const packagesRoot = path.join(root, "nuget");
    const projectDirectory = path.join(root, "src", "Fixture");
    fs.mkdirSync(scriptsDirectory, { recursive: true });
    fs.mkdirSync(projectDirectory, { recursive: true });
    for (const name of ["verify-licenses.mjs", "nuget-package-paths.mjs", "spdx-license-expression.mjs"]) {
        fs.copyFileSync(path.join(sourceDirectory, name), path.join(scriptsDirectory, name));
    }
    fs.writeFileSync(path.join(scriptsDirectory, "licence-manual-reviews.json"), JSON.stringify({
        schemaVersion: 1,
        reviews
    }));
    const lockPackages = {};
    for (const item of packages) {
        const packageDirectory = path.join(packagesRoot, item.id.toLowerCase(), item.version);
        fs.mkdirSync(packageDirectory, { recursive: true });
        fs.writeFileSync(path.join(packageDirectory, item.id.toLowerCase() + "." + item.version + ".nuspec"),
            item.nuspec ?? "<package><metadata><id>" + item.id + "</id><version>" + item.version + "</version></metadata></package>");
        fs.writeFileSync(path.join(packageDirectory, "LICENSE.txt"), "Reviewed upstream licence notice");
        const contentHash = item.hash ?? ("A".repeat(86) + "==");
        fs.writeFileSync(path.join(packageDirectory, item.id.toLowerCase() + "." + item.version + ".nupkg.sha512"),
            item.archiveHash ?? ("B".repeat(86) + "=="));
        fs.writeFileSync(path.join(packageDirectory, ".nupkg.metadata"), JSON.stringify({
            version: 2,
            contentHash: item.cacheHash ?? contentHash
        }));
        lockPackages[item.id] = {
            type: "Transitive",
            resolved: item.version,
            contentHash
        };
    }
    fs.writeFileSync(path.join(projectDirectory, "packages.lock.json"), JSON.stringify({
        dependencies: { "net10.0": lockPackages }
    }));
    return {
        root,
        packagesRoot,
        run() {
            return spawnSync(process.execPath, [
                path.join(scriptsDirectory, "verify-licenses.mjs"),
                root
            ], {
                encoding: "utf8",
                env: { ...process.env, NUGET_PACKAGES: packagesRoot }
            });
        }
    };
}

const xunitHash = "pot1I4YOxlWjIb5jmwvvQNbTrZ3lJQ+jUGkGjWE3hEFM0l5gOnBWS+H3qsex68s5cO52g+44vpGzhAt+42vwKg==";

after(() => {
    for (const root of fixtureRoots) {
        fs.rmSync(root, { recursive: true, force: true });
    }
});

const xunitReview = {
    packageId: "xunit.abstractions",
    version: "2.0.3",
    kind: "third-party",
    contentHash: xunitHash,
    licence: "Apache-2.0 AND MIT",
    sourceUrl: "https://raw.githubusercontent.com/xunit/xunit/master/license.txt",
    termsSummary: "Apache-2.0 project code with separately identified MIT imported code.",
    approvedForDistribution: true
};
const sniReview = {
    packageId: "Microsoft.Data.SqlClient.SNI.runtime",
    version: "8.0.0",
    kind: "microsoft",
    publisher: "Microsoft",
    licence: "Microsoft .NET Library License",
    sourceUrl: "https://github.com/dotnet/SqlClient/blob/main/NOTICE.txt",
    termsSummary: "Application object-code redistribution with Microsoft's required downstream terms and indemnity.",
    approvedForDistribution: true
};

test("manual review accepts the exact Microsoft SNI terms and hash-pinned xUnit package", () => {
    const fixture = createAuditFixture([
        { id: "Microsoft.Data.SqlClient.SNI.runtime", version: "8.0.0", nuspec: '<package><metadata><license type="expression">MIT</license></metadata></package>' },
        { id: "xunit.abstractions", version: "2.0.3", hash: xunitHash, cacheHash: xunitHash }
    ], [sniReview, xunitReview]);
    const result = fixture.run();
    assert.equal(result.status, 0, result.stderr + result.stdout);
    assert.match(result.stdout, /Microsoft \.NET Library License/);
    assert.match(result.stdout, /version-and-hash-pinned third-party review/);
});

test("third-party manual review rejects a different lock-file content hash", () => {
    const fixture = createAuditFixture([
        { id: "xunit.abstractions", version: "2.0.3", hash: ("A".repeat(86) + "=="), cacheHash: ("A".repeat(86) + "==") }
    ], [xunitReview]);
    const result = fixture.run();
    assert.notEqual(result.status, 0);
    assert.match(result.stderr, /manual-review content hash does not match/);
});

test("third-party manual review rejects a mismatched NuGet package content hash", () => {
    const fixture = createAuditFixture([
        { id: "xunit.abstractions", version: "2.0.3", hash: xunitHash, cacheHash: ("A".repeat(86) + "==") }
    ], [xunitReview]);
    const result = fixture.run();
    assert.notEqual(result.status, 0);
    assert.match(result.stderr, /NuGet package content hash does not match/);
});

test("Microsoft NativeInterop is rejected because its package terms prohibit redistribution", () => {
    const fixture = createAuditFixture([
        { id: "Microsoft.Identity.Client.NativeInterop", version: "0.20.6" }
    ], []);
    const result = fixture.run();
    assert.notEqual(result.status, 0);
    assert.match(result.stderr, /prohibit sharing, publishing or distributing/);
});

test("unreviewed packages without SPDX metadata remain blocked", () => {
    const fixture = createAuditFixture([
        { id: "Unreviewed.Package", version: "1.2.3" }
    ], []);
    const result = fixture.run();
    assert.notEqual(result.status, 0);
    assert.match(result.stderr, /exact manual review required/);
});


test("all resolved packages require NuGet package metadata to match the lock file", () => {
    const fixture = createAuditFixture([
        {
            id: "Permissive.Package",
            version: "1.2.3",
            nuspec: '<package><metadata><license type="expression">MIT</license></metadata></package>',
            hash: "A".repeat(86) + "==",
            cacheHash: "B".repeat(86) + "=="
        }
    ], []);
    const result = fixture.run();
    assert.notEqual(result.status, 0);
    assert.match(result.stderr, /NuGet package content hash does not match packages\.lock\.json/);
});

test("all resolved packages require a lock-file content hash", () => {
    const fixture = createAuditFixture([
        {
            id: "Permissive.Package",
            version: "1.2.3",
            nuspec: '<package><metadata><license type="expression">MIT</license></metadata></package>',
            hash: ""
        }
    ], []);
    const result = fixture.run();
    assert.notEqual(result.status, 0);
    assert.match(result.stderr, /no valid NuGet SHA-512 content hash/);
});
