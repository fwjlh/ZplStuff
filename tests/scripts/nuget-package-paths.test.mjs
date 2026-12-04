import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import test from "node:test";
import { fileURLToPath } from "node:url";
import {
    findRedistributableLicenceFiles,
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
