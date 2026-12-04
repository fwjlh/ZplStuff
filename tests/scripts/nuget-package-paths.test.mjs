import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import test from "node:test";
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
