import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import { spawnSync } from "node:child_process";
import { after, test } from "node:test";
import { fileURLToPath } from "node:url";

const repositoryScripts = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "../../scripts");
const fixtureRoots = [];
const packageVersions = {
    "Microsoft.Data.SqlClient": "8.0.0",
    "Microsoft.Data.SqlClient.Extensions.Abstractions": "8.0.0",
    "Azure.Identity": "1.21.0"
};

function createFixture(overrides = {}, forbidden = [], omittedLockPath = null) {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), "zpl-sql-locks-"));
    fixtureRoots.push(root);
    const scriptsDirectory = path.join(root, "scripts");
    fs.mkdirSync(scriptsDirectory, { recursive: true });
    fs.copyFileSync(
        path.join(repositoryScripts, "verify-sqlclient-locks.mjs"),
        path.join(scriptsDirectory, "verify-sqlclient-locks.mjs"));
    fs.copyFileSync(
        path.join(repositoryScripts, "nuget-package-paths.mjs"),
        path.join(scriptsDirectory, "nuget-package-paths.mjs"));

    const packageXml = Object.entries(packageVersions)
        .map(([id, version]) => '<PackageVersion Include="' + id + '" Version="' + version + '" />')
        .join("\n");
    fs.writeFileSync(path.join(root, "Directory.Packages.props"),
        "<Project><ItemGroup>" + packageXml + "</ItemGroup></Project>");

    for (const relativePath of [
        "src/ZplStuff.Web/packages.lock.json",
        "tests/ZplStuff.Web.Tests/packages.lock.json"
    ]) {
        if (relativePath === omittedLockPath) continue;
        const packages = {};
        for (const [id, version] of Object.entries(packageVersions)) {
            packages[id] = { type: "Direct", resolved: overrides[id] ?? version };
        }
        for (const id of forbidden) packages[id] = { type: "Transitive", resolved: "1.0.0" };
        const lockPath = path.join(root, relativePath);
        fs.mkdirSync(path.dirname(lockPath), { recursive: true });
        fs.writeFileSync(lockPath, JSON.stringify({ dependencies: { "net10.0": packages } }));
    }

    return {
        run() {
            return spawnSync(process.execPath, [
                path.join(scriptsDirectory, "verify-sqlclient-locks.mjs"),
                root
            ], { encoding: "utf8" });
        }
    };
}

after(() => {
    for (const root of fixtureRoots) fs.rmSync(root, { recursive: true, force: true });
});

test("matching central SQL Server pins and clean lock graphs pass", () => {
    const result = createFixture().run();
    assert.equal(result.status, 0, result.stderr + result.stdout);
    assert.match(result.stdout, /match both resolved lock graphs/);
});

test("stale SqlClient lock versions fail against the central package pin", () => {
    const result = createFixture({
        "Microsoft.Data.SqlClient": "7.1.2"
    }).run();
    assert.notEqual(result.status, 0);
    assert.match(result.stderr, /resolves to 7\.1\.2, but Directory\.Packages\.props pins 8\.0\.0/);
});

test("broker and NativeInterop packages are rejected in either lock graph", () => {
    const result = createFixture({}, [
        "Microsoft.Identity.Client.Broker",
        "Microsoft.Identity.Client.NativeInterop",
        "Microsoft.Data.SqlClient.Extensions.Azure"
    ]).run();
    assert.notEqual(result.status, 0);
    assert.match(result.stderr, /Microsoft\.Identity\.Client\.Broker is present/);
    assert.match(result.stderr, /Microsoft\.Identity\.Client\.NativeInterop is present/);
    assert.match(result.stderr, /Microsoft\.Data\.SqlClient\.Extensions\.Azure is present/);
});

test("missing required lock files fail closed", () => {
    const fixture = createFixture({}, [], "tests/ZplStuff.Web.Tests/packages.lock.json");
    const result = fixture.run();
    assert.notEqual(result.status, 0);
    assert.match(result.stderr, /required lock file is missing/);
});
