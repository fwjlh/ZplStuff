import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { spawnSync } from "node:child_process";
import { after, test } from "node:test";
import { fileURLToPath } from "node:url";

const repositoryScripts = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../../scripts");
const fixtures = [];
const packageHash = "A".repeat(86) + "==";

function createFixture(cacheHash = packageHash, existingNotice = false, reviews = [], includeNotice = true, expression = "MIT", packageId = "Sample.Package", version = "1.0.0") {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-notice-collection-"));
    fixtures.push(root);
    const project = path.join(root, "src", "ZplStuff.Web");
    const scripts = path.join(root, "scripts");
    const packageDirectory = path.join(root, "nuget", packageId.toLowerCase(), version);
    fs.mkdirSync(project, { recursive: true });
    fs.mkdirSync(scripts, { recursive: true });
    fs.cpSync(path.join(repositoryScripts, "licences"), path.join(scripts, "licences"), { recursive: true });
    fs.mkdirSync(packageDirectory, { recursive: true });
    fs.copyFileSync(
        path.join(repositoryScripts, "collect-licenses.mjs"),
        path.join(scripts, "collect-licenses.mjs"));
    fs.copyFileSync(
        path.join(repositoryScripts, "nuget-package-paths.mjs"),
        path.join(scripts, "nuget-package-paths.mjs"));
    fs.copyFileSync(
        path.join(repositoryScripts, "spdx-license-expression.mjs"),
        path.join(scripts, "spdx-license-expression.mjs"));
    fs.writeFileSync(path.join(scripts, "licence-manual-reviews.json"),
        JSON.stringify({ schemaVersion: 1, reviews }));
    fs.writeFileSync(path.join(project, "packages.lock.json"), JSON.stringify({
        dependencies: {
            "net10.0": {
                [packageId]: {
                    type: "Direct",
                    resolved: version,
                    contentHash: packageHash
                }
            }
        }
    }));
    fs.writeFileSync(path.join(packageDirectory, packageId.toLowerCase() + "." + version + ".nuspec"),
        '<package><metadata><id>' + packageId + '</id><version>' + version + '</version><authors>Sample Authors</authors><copyright>Copyright 2026 Sample Authors</copyright><license type="expression">' + expression + '</license></metadata></package>');
    if (includeNotice) {
        fs.writeFileSync(path.join(packageDirectory, "LICENSE.txt"), "Sample upstream licence");
    }
    fs.writeFileSync(path.join(packageDirectory, "sample.package.1.0.0.nupkg.sha512"), "B".repeat(86) + "==");
    fs.writeFileSync(path.join(packageDirectory, ".nupkg.metadata"), JSON.stringify({
        version: 2,
        contentHash: cacheHash
    }));
    const outputDirectory = path.join(project, "third-party-licenses");
    if (existingNotice) {
        fs.mkdirSync(outputDirectory, { recursive: true });
        fs.writeFileSync(path.join(outputDirectory, "previous.txt"), "preserve previous bundle");
    }

    return {
        root,
        project,
        outputDirectory,
        run() {
            return spawnSync(process.execPath, [
                path.join(scripts, "collect-licenses.mjs"),
                root
            ], {
                encoding: "utf8",
                env: { ...process.env, NUGET_PACKAGES: path.join(root, "nuget") }
            });
        }
    };
}

after(() => {
    for (const root of fixtures) fs.rmSync(root, { recursive: true, force: true });
});

test("notice collection publishes files only when lock and package metadata hashes match", () => {
    const fixture = createFixture();
    const result = fixture.run();

    assert.equal(result.status, 0, result.stderr + result.stdout);
    assert.equal(
        fs.readFileSync(path.join(fixture.outputDirectory, "Sample.Package-1.0.0", "LICENSE.txt"), "utf8"),
        "Sample upstream licence");
    assert.match(
        fs.readFileSync(path.join(fixture.outputDirectory, "README.md"), "utf8"),
        /Sample\.Package \| 1\.0\.0 \| MIT/);
});

test("package content hash mismatch blocks notice publication and preserves the previous bundle", () => {
    const fixture = createFixture("B".repeat(86) + "==", true);
    const result = fixture.run();

    assert.notEqual(result.status, 0);
    assert.match(result.stderr, /NuGet package content hash does not match packages.lock.json/);
    assert.equal(
        fs.readFileSync(path.join(fixture.outputDirectory, "previous.txt"), "utf8"),
        "preserve previous bundle");
    assert.equal(fs.existsSync(path.join(fixture.outputDirectory, "Sample.Package-1.0.0")), false);
});


test("publish collection rejects a Microsoft review with an unverified publisher", () => {
    const fixture = createFixture(packageHash, false, [{
        packageId: "Microsoft.Fake.Package",
        version: "1.0.0",
        kind: "microsoft",
        publisher: "Unknown publisher",
        licence: "MIT",
        sourceUrl: "https://example.invalid/licence",
        termsSummary: "Not a valid publisher review.",
        approvedForDistribution: true
    }]);
    const result = fixture.run();

    assert.notEqual(result.status, 0);
    assert.match(result.stderr, /Microsoft manual reviews must identify Microsoft as the publisher/);
});


test("notice collection generates canonical MIT text when a package has only SPDX metadata", () => {
    const fixture = createFixture(packageHash, false, [], false);
    const result = fixture.run();

    assert.equal(result.status, 0, result.stderr + result.stdout);
    const directory = path.join(fixture.outputDirectory, "Sample.Package-1.0.0");
    const mitLicence = fs.readFileSync(path.join(directory, "LICENSE-MIT.txt"), "utf8");
    assert.match(mitLicence, /Permission is hereby granted/);
    assert.match(mitLicence, /Copyright 2026 Sample Authors/);
    assert.match(fs.readFileSync(path.join(directory, "PACKAGE-ATTRIBUTION.txt"), "utf8"), /Sample Authors/);
    assert.match(fs.readFileSync(path.join(fixture.outputDirectory, "README.md"), "utf8"), /LICENSE-MIT.txt/);
});

test("notice collection generates every licence named by an approved SPDX expression", () => {
    const fixture = createFixture(packageHash, false, [], false, "Apache-2.0 AND MIT");
    const result = fixture.run();

    assert.equal(result.status, 0, result.stderr + result.stdout);
    const directory = path.join(fixture.outputDirectory, "Sample.Package-1.0.0");
    assert.match(fs.readFileSync(path.join(directory, "LICENSE-Apache-2.0.txt"), "utf8"), /Apache License/);
    assert.match(fs.readFileSync(path.join(directory, "LICENSE-MIT.txt"), "utf8"), /MIT License/);
});

test("notice collection includes the vendored Microsoft SNI notice for the exact reviewed package", () => {
    const fixture = createFixture(packageHash, false, [{
        packageId: "Microsoft.Data.SqlClient.SNI.runtime",
        version: "8.0.0",
        kind: "microsoft",
        publisher: "Microsoft",
        licence: "Microsoft .NET Library License",
        sourceUrl: "https://github.com/dotnet/SqlClient/blob/main/NOTICE.txt",
        termsSummary: "Object-code application redistribution only.",
        approvedForDistribution: true
    }], false, "", "Microsoft.Data.SqlClient.SNI.runtime", "8.0.0");
    const result = fixture.run();

    assert.equal(result.status, 0, result.stderr + result.stdout);
    assert.match(
        fs.readFileSync(path.join(fixture.outputDirectory, "Microsoft.Data.SqlClient.SNI.runtime-8.0.0", "Microsoft.Data.SqlClient.NOTICE.txt"), "utf8"),
        /MICROSOFT SOFTWARE LICENSE TERMS/);
});


test("notice collection checks third-party manual-review hashes even when package notices exist", () => {
    const fixture = createFixture(packageHash, false, [{
        packageId: "xunit.abstractions",
        version: "2.0.3",
        kind: "third-party",
        contentHash: "B".repeat(86) + "==",
        licence: "Apache-2.0 AND MIT",
        sourceUrl: "https://github.com/xunit/xunit/blob/main/license.txt",
        termsSummary: "Exact package review with an intentionally mismatched hash.",
        approvedForDistribution: true
    }], true, "", "xunit.abstractions", "2.0.3");
    const result = fixture.run();

    assert.notEqual(result.status, 0);
    assert.match(result.stderr, /manual-review content hash does not match packages.lock.json/);
});
