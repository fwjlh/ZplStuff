import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import test from "node:test";
import { isApprovedSpdxExpression } from "../../scripts/spdx-license-expression.mjs";
import { findDirectPackageReferences, inspectDirectPackageReferences, isMSBuildPackageReferenceFile } from "../../scripts/package-references.mjs";
import { fileURLToPath } from "node:url";
import {
    findRedistributableLicenceFiles,
    readRegularFile,
    resolveNuGetPackageDirectory
} from "../../scripts/nuget-package-paths.mjs";

test("package paths accept ordinary NuGet IDs and normalized versions", () => {
    const root = path.join(os.tmpdir(), "zpl-nuget-cache");
    assert.equal(resolveNuGetPackageDirectory(root, "BinaryKits.Zpl.Viewer", "1.3.1"),
        path.join(root, "binarykits.zpl.viewer", "1.3.1"));
});

test("package IDs cannot escape the package cache", () => {
    const root = path.join(os.tmpdir(), "zpl-nuget-cache");
    for (const id of ["../outside", "a/b", "C:\\outside", "", ".hidden"]) {
        assert.throws(() => resolveNuGetPackageDirectory(root, id, "1.2.3"));
    }
});

test("package versions cannot introduce path segments", () => {
    const root = path.join(os.tmpdir(), "zpl-nuget-cache");
    for (const version of ["../outside", "1.2.3/../../x", "1.2", "latest", ""]) {
        assert.throws(() => resolveNuGetPackageDirectory(root, "Safe.Package", version));
    }
});


test("package versions above the filesystem segment limit are rejected before path resolution", () => {
    const root = path.join(os.tmpdir(), "zpl-nuget-cache");
    const oversizedVersion = "1".repeat(241) + ".2.3";
    assert.throws(
        () => resolveNuGetPackageDirectory(root, "Safe.Package", oversizedVersion),
        /240-character path-segment limit/
    );
});

test("package cache symlink components are rejected", t => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-nuget-link-"));
    const outside = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-nuget-outside-"));
    try {
        fs.symlinkSync(outside, path.join(root, "safe.package"), "dir");
    } catch (error) {
        if (["EPERM", "EACCES", "ENOTSUP"].includes(error.code)) {
            t.skip("The current host does not permit creating directory symlinks.");
            return;
        }
        throw error;
    }
    assert.throws(() => resolveNuGetPackageDirectory(root, "Safe.Package", "1.2.3"), /real directories/);
});

test("licence traversal refuses a symbolic link instead of copying its target", t => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-licence-links-"));
    const outside = path.join(root, "outside.txt");
    const packageDirectory = path.join(root, "package");
    fs.mkdirSync(packageDirectory);
    fs.writeFileSync(outside, "private");
    try {
        fs.symlinkSync(outside, path.join(packageDirectory, "LICENSE"));
    } catch (error) {
        if (["EPERM", "EACCES", "ENOTSUP"].includes(error.code)) {
            t.skip("The current host does not permit creating file symlinks.");
            return;
        }
        throw error;
    }
    assert.throws(() => findRedistributableLicenceFiles(packageDirectory), /symbolic links/);
});

test("licence traversal returns regular upstream notice files", () => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-licence-files-"));
    const nested = path.join(root, "licenses");
    fs.mkdirSync(nested);
    const licence = path.join(nested, "LICENSE.txt");
    fs.writeFileSync(licence, "MIT");
    assert.deepEqual(findRedistributableLicenceFiles(root), [licence]);
});


test("publish-time licence collection refuses a symlinked lock file", t => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-lock-link-"));
    const webDirectory = path.join(root, "src", "ZplStuff.Web");
    fs.mkdirSync(webDirectory, { recursive: true });
    const externalLock = path.join(root, "external-lock.json");
    fs.writeFileSync(externalLock, JSON.stringify({ dependencies: {} }));
    try {
        fs.symlinkSync(externalLock, path.join(webDirectory, "packages.lock.json"));
    } catch (error) {
        if (["EPERM", "EACCES", "ENOTSUP"].includes(error.code)) {
            t.skip("The current host does not permit creating file symlinks.");
            return;
        }
        throw error;
    }
    const script = fileURLToPath(new URL("../../scripts/collect-licenses.mjs", import.meta.url));
    const result = spawnSync(process.execPath, [script, root], { encoding: "utf8" });
    assert.notEqual(result.status, 0);
    assert.match(result.stderr, /must be a regular file/);
});

test("publish-time licence collection rejects traversal in lock package IDs", () => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-lock-traversal-"));
    const webDirectory = path.join(root, "src", "ZplStuff.Web");
    fs.mkdirSync(webDirectory, { recursive: true });
    fs.writeFileSync(path.join(webDirectory, "packages.lock.json"), JSON.stringify({
        dependencies: { "net10.0": { "../../outside": { type: "Transitive", resolved: "1.2.3" } } }
    }));
    const script = fileURLToPath(new URL("../../scripts/collect-licenses.mjs", import.meta.url));
    const result = spawnSync(process.execPath, [script, root], {
        encoding: "utf8",
        env: { ...process.env, NUGET_PACKAGES: path.join(root, "packages") }
    });
    assert.notEqual(result.status, 0);
    assert.match(result.stderr, /invalid path characters/);
});


test("licence traversal rejects package trees deeper than the configured bound", () => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-licence-depth-"));
    let current = root;
    for (let depth = 0; depth < 66; depth++) {
        current = path.join(current, "d");
        fs.mkdirSync(current);
    }
    assert.throws(() => findRedistributableLicenceFiles(root), /64-directory depth limit/);
});

test("licence traversal rejects an oversized individual notice file", () => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-licence-file-size-"));
    const licence = path.join(root, "LICENSE");
    fs.writeFileSync(licence, "x");
    fs.truncateSync(licence, 5 * 1024 * 1024 + 1);
    assert.throws(() => findRedistributableLicenceFiles(root), /5 MB per-file limit/);
});

test("licence traversal rejects aggregate notice data above its bound", () => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-licence-total-size-"));
    for (let index = 0; index < 10; index++) {
        const licence = path.join(root, "LICENSE-" + index);
        fs.writeFileSync(licence, "x");
        fs.truncateSync(licence, 5 * 1024 * 1024);
    }
    const extra = path.join(root, "LICENSE-extra");
    fs.writeFileSync(extra, "x");
    assert.throws(() => findRedistributableLicenceFiles(root), /50 MB aggregate limit/);
});


test("bounded file reads reject symbolic links", t => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-regular-file-link-"));
    const target = path.join(root, "target.txt");
    const link = path.join(root, "LICENSE");
    fs.writeFileSync(target, "outside");
    try {
        fs.symlinkSync(target, link);
    } catch (error) {
        if (["EPERM", "EACCES", "ENOTSUP"].includes(error.code)) {
            t.skip("The current host does not permit creating file symlinks.");
            return;
        }
        throw error;
    }
    assert.throws(() => readRegularFile(link, 100, "notice"), /regular file/);
});

test("bounded file reads reject oversized metadata before allocation", () => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-regular-file-size-"));
    const file = path.join(root, "packages.lock.json");
    fs.writeFileSync(file, "x");
    fs.truncateSync(file, 1024 * 1024 + 1);
    assert.throws(() => readRegularFile(file, 1024 * 1024, "lock file"), /size limit/);
});

test("bounded file reads return the exact regular-file contents", () => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-regular-file-read-"));
    const file = path.join(root, "LICENSE");
    fs.writeFileSync(file, "Apache-2.0");
    assert.equal(readRegularFile(file, 100, "notice").toString("utf8"), "Apache-2.0");
});

test("failed licence collection preserves the previous published notice bundle", () => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-licence-preserve-"));
    const webDirectory = path.join(root, "src", "ZplStuff.Web");
    const outputDirectory = path.join(webDirectory, "third-party-licenses");
    fs.mkdirSync(outputDirectory, { recursive: true });
    fs.writeFileSync(path.join(outputDirectory, "previous.txt"), "previous-complete-bundle");
    fs.writeFileSync(path.join(webDirectory, "packages.lock.json"), JSON.stringify({
        dependencies: { "net10.0": { "../../outside": { type: "Transitive", resolved: "1.2.3" } } }
    }));
    const script = fileURLToPath(new URL("../../scripts/collect-licenses.mjs", import.meta.url));
    const result = spawnSync(process.execPath, [script, root], {
        encoding: "utf8",
        env: { ...process.env, NUGET_PACKAGES: path.join(root, "packages") }
    });
    assert.notEqual(result.status, 0);
    assert.equal(fs.readFileSync(path.join(outputDirectory, "previous.txt"), "utf8"), "previous-complete-bundle");
});

test("licence manifest metadata cannot inject additional Markdown table rows", () => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-licence-manifest-"));
    const webDirectory = path.join(root, "src", "ZplStuff.Web");
    const packagesRoot = path.join(root, "packages");
    const packageDirectory = path.join(packagesRoot, "safe.package", "1.2.3");
    fs.mkdirSync(packageDirectory, { recursive: true });
    fs.mkdirSync(webDirectory, { recursive: true });
    fs.writeFileSync(path.join(packageDirectory, "safe.package.nuspec"),
        '<package><metadata><license type="expression">MIT | injected</license><projectUrl>https://example.test/|Injected</projectUrl></metadata></package>');
    fs.writeFileSync(path.join(packageDirectory, "LICENSE"), "MIT");
    const contentHash = Buffer.alloc(64, 7).toString("base64");
    fs.writeFileSync(path.join(packageDirectory, ".nupkg.metadata"), JSON.stringify({
        version: 2,
        contentHash
    }));
    fs.writeFileSync(path.join(webDirectory, "packages.lock.json"), JSON.stringify({
        dependencies: { "net10.0": { "Safe.Package": { type: "Direct", resolved: "1.2.3", contentHash } } }
    }));
    const script = fileURLToPath(new URL("../../scripts/collect-licenses.mjs", import.meta.url));
    const result = spawnSync(process.execPath, [script, root], {
        encoding: "utf8",
        env: { ...process.env, NUGET_PACKAGES: packagesRoot }
    });
    assert.equal(result.status, 0, result.stderr);
    const manifest = fs.readFileSync(path.join(webDirectory, "third-party-licenses", "README.md"), "utf8");
    assert.equal(manifest.split("\n").filter(line => line.startsWith("| Safe.Package ")).length, 1);
    assert.ok(manifest.includes("MIT \\| injected"));
});


test("Node licence auditor rejects repository trees deeper than its traversal bound", () => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-audit-depth-"));
    let current = root;
    for (let depth = 0; depth < 66; depth++) {
        current = path.join(current, "d");
        fs.mkdirSync(current);
    }
    const script = fileURLToPath(new URL("../../scripts/verify-licenses.mjs", import.meta.url));
    const result = spawnSync(process.execPath, [script, root], { encoding: "utf8" });
    assert.notEqual(result.status, 0);
    assert.match(result.stderr, /64-directory depth limit/);
});

test("Node licence auditor does not follow linked repository directories", t => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-audit-link-root-"));
    const outside = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-audit-link-outside-"));
    fs.writeFileSync(path.join(outside, "packages.lock.json"), JSON.stringify({ dependencies: {} }));
    try {
        fs.symlinkSync(outside, path.join(root, "linked"), "dir");
    } catch (error) {
        if (["EPERM", "EACCES", "ENOTSUP"].includes(error.code)) {
            t.skip("The current host does not permit creating directory symlinks.");
            return;
        }
        throw error;
    }
    const script = fileURLToPath(new URL("../../scripts/verify-licenses.mjs", import.meta.url));
    const result = spawnSync(process.execPath, [script, root], { encoding: "utf8" });
    assert.notEqual(result.status, 0);
    assert.match(result.stderr, /no packages.lock.json files/);
});

test("licence directory matching is scoped to the package, not its parent directories", () => {
    const parent = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-parent-licence-path-"));
    const packageDirectory = path.join(parent, "licenses", "safe.package", "1.2.3");
    fs.mkdirSync(packageDirectory, { recursive: true });
    const unrelatedPackageFile = path.join(packageDirectory, "payload.dll");
    const licenceFile = path.join(packageDirectory, "LICENSE.txt");
    fs.writeFileSync(unrelatedPackageFile, "package binary");
    fs.writeFileSync(licenceFile, "MIT");

    assert.deepEqual(findRedistributableLicenceFiles(packageDirectory), [licenceFile]);
});

test("package cache ancestors are checked for symbolic links", t => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-nuget-ancestor-link-"));
    const realParent = path.join(root, "real-parent");
    const linkedParent = path.join(root, "linked-parent");
    fs.mkdirSync(realParent);
    try {
        fs.symlinkSync(realParent, linkedParent, "dir");
    } catch (error) {
        if (["EPERM", "EACCES", "ENOTSUP"].includes(error.code)) {
            t.skip("The current host does not permit creating directory symlinks.");
            return;
        }
        throw error;
    }
    assert.throws(
        () => resolveNuGetPackageDirectory(path.join(linkedParent, "packages"), "Safe.Package", "1.2.3"),
        /real directories/
    );
});

test("SPDX licence expressions accept only approved identifiers and valid operator grammar", () => {
    for (const expression of [
        "MIT",
        "Apache-2.0 AND MIT",
        "(MIT OR Apache-2.0) AND BSD-3-Clause",
        "MIT OR (Apache-2.0 AND BSD-2-Clause)"
    ]) {
        assert.equal(isApprovedSpdxExpression(expression), true, expression);
    }

    for (const expression of [
        "",
        "MIT OR",
        "MIT Apache-2.0",
        "MIT || Apache-2.0",
        "(MIT",
        "MIT)",
        "MIT OR OR Apache-2.0",
        "MIT or Apache-2.0",
        "MIT WITH Classpath-exception-2.0",
        "GPL-3.0-only",
        "MIT; Apache-2.0",
        "(".repeat(17) + "MIT" + ")".repeat(17),
        "M".repeat(513)
    ]) {
        assert.equal(isApprovedSpdxExpression(expression), false, expression);
    }
});


test("direct NuGet references are detected regardless of attribute order and package ID casing", () => {
    const projectSource = [
        '<PackageReference Version="3.2.1" Include="SixLabors.ImageSharp" />',
        '<PackageReference Include="MICROSOFT.DATA.SQLCLIENT" Version="6.1.8" />',
        '<PackageReference Version="1.0.0" Include="Example.One; Example.Two" />'
    ].join("\n");

    assert.deepEqual(
        [...findDirectPackageReferences(projectSource)].sort(),
        ["example.one", "example.two", "microsoft.data.sqlclient", "sixlabors.imagesharp"]
    );
});

test("direct NuGet reference detection ignores package references without Include attributes", () => {
    assert.deepEqual(
        [...findDirectPackageReferences('<PackageReference Update="SixLabors.ImageSharp" />')],
        []
    );
});


test("licence audit scans imported MSBuild props and targets as well as project files", () => {
    for (const filePath of [
        "ZplStuff.csproj",
        "Directory.Build.props",
        "Directory.Build.targets",
        "Shared.Packages.props",
        "Shared.Packages.targets",
        "Legacy.fsproj",
        "Legacy.vbproj",
        "Build.proj"
    ]) {
        assert.equal(isMSBuildPackageReferenceFile(filePath), true, filePath);
    }
    assert.equal(isMSBuildPackageReferenceFile("notes.xml"), false);
});


test("direct package references decode XML numeric entities before licence classification", () => {
    const result = inspectDirectPackageReferences(
        '<PackageReference Include="SixLabors&#x2E;ImageSharp" />'
    );
    assert.deepEqual([...result.packageIds], ["sixlabors.imagesharp"]);
    assert.equal(result.hasUnresolvedReferences, false);
});

test("unresolved MSBuild package properties disable transitive-only licence exceptions", () => {
    const result = inspectDirectPackageReferences(
        '<PackageReference Include="$(RendererPackage)" />'
    );
    assert.deepEqual([...result.packageIds], []);
    assert.equal(result.hasUnresolvedReferences, true);

    const encodedProperty = inspectDirectPackageReferences(
        '<PackageReference Include="&#x24;(RendererPackage)" />'
    );
    assert.deepEqual([...encodedProperty.packageIds], []);
    assert.equal(encodedProperty.hasUnresolvedReferences, true);
});

test("unknown or invalid XML entities fail closed during package reference inspection", () => {
    for (const include of ["SixLabors&custom;ImageSharp", "SixLabors&#x110000;ImageSharp"]) {
        const result = inspectDirectPackageReferences(
            '<PackageReference Include="' + include + '" />'
        );
        assert.equal(result.hasUnresolvedReferences, true, include);
    }
});


test("direct package references are detected when earlier quoted conditions contain greater-than operators", () => {
    const result = inspectDirectPackageReferences(
        '<PackageReference Condition="' + "'$(MSBuildVersion)' >= '17.0'" + '" Include="SixLabors.ImageSharp" />'
    );
    assert.deepEqual([...result.packageIds], ["sixlabors.imagesharp"]);
    assert.equal(result.hasUnresolvedReferences, false);
});

test("MSBuild percent-escaped package IDs and expressions are decoded before classification", () => {
    const encodedPackageId = inspectDirectPackageReferences(
        '<PackageReference Include="SixLabors%2EImageSharp" />'
    );
    assert.deepEqual([...encodedPackageId.packageIds], ["sixlabors.imagesharp"]);
    assert.equal(encodedPackageId.hasUnresolvedReferences, false);

    for (const include of [
        "%24%28RendererPackage%29",
        "%40%28RendererPackages%29",
        "%25%28RendererPackage.Identity%29",
        "&#x25;24%28RendererPackage%29"
    ]) {
        const result = inspectDirectPackageReferences(
            '<PackageReference Include="' + include + '" />'
        );
        assert.deepEqual([...result.packageIds], [], include);
        assert.equal(result.hasUnresolvedReferences, true, include);
    }
});
