import assert from "node:assert/strict";
import { execFileSync } from "node:child_process";
import { mkdtempSync, mkdirSync, rmSync, writeFileSync } from "node:fs";
import os from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import test from "node:test";

const repositoryRoot = join(fileURLToPath(new URL(".", import.meta.url)), "..", "..");
const coverageReporter = join(repositoryRoot, "scripts", "report-coverage.mjs");

test("coverage reporter merges source lines and branches across test projects without counting mirrored reports twice", () => {
    const temporaryRoot = mkdtempSync(join(os.tmpdir(), "zplstuff-coverage-"));
    const firstDirectory = join(temporaryRoot, "coverage", "run-1");
    const secondDirectory = join(temporaryRoot, "coverage", "run-2");
    const mirrorDirectory = join(temporaryRoot, "coverage", "run-1-mirror");
    for (const directory of [firstDirectory, secondDirectory, mirrorDirectory])
        mkdirSync(directory, { recursive: true });

    const firstReport = [
        '<coverage><packages><package><classes><class name="Sample" filename="Sample.cs">',
        '<lines><line number="10" hits="1"/><line number="11" hits="0" branch="true" condition-coverage="50% (1/2)"><conditions>',
        '<condition number="78" type="jump" coverage="100%"/><condition number="44" type="jump" coverage="0%"/>',
        '</conditions></line></lines></class></classes></package></packages></coverage>'
    ].join("");
    const secondReport = [
        '<coverage><packages><package><classes><class name="Sample" filename="Sample.cs">',
        '<lines><line number="10" hits="0"/><line number="11" hits="1" branch="true" condition-coverage="50% (1/2)"><conditions>',
        '<condition number="78" type="jump" coverage="0%"/><condition number="44" type="jump" coverage="100%"/>',
        '</conditions></line><line number="12" hits="1"/></lines></class></classes></package></packages></coverage>'
    ].join("");

    writeFileSync(join(firstDirectory, "coverage.cobertura.xml"), firstReport);
    writeFileSync(join(mirrorDirectory, "coverage.cobertura.xml"), firstReport);
    writeFileSync(join(secondDirectory, "coverage.cobertura.xml"), secondReport);

    try {
        const output = execFileSync(process.execPath, [coverageReporter], {
            encoding: "utf8",
            env: { ...process.env, ZPLSTUFF_TEST_RESULTS_DIR: temporaryRoot }
        });
        assert.match(output, /Coverage reports: 2/);
        assert.match(output, /Line coverage: 3\/3 \(100\.00%\)/);
        assert.match(output, /Branch coverage: 2\/2 \(100\.00%\)/);
        assert.match(output, /Uncovered source lines: 0/);
        assert.match(output, /Partially covered branch lines: 0/);
    } finally {
        rmSync(temporaryRoot, { recursive: true, force: true });
    }
});
