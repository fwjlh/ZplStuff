import assert from "node:assert/strict";
import { execFileSync } from "node:child_process";
import { mkdtempSync, mkdirSync, rmSync, writeFileSync } from "node:fs";
import os from "node:os";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import test from "node:test";

const repositoryRoot = join(fileURLToPath(new URL(".", import.meta.url)), "..", "..");
const coverageReporter = join(repositoryRoot, "scripts", "report-coverage.mjs");

test("coverage reporter reads the run-specific committed results directory", () => {
    const temporaryRoot = mkdtempSync(join(os.tmpdir(), "zplstuff-coverage-"));
    const reportDirectory = join(temporaryRoot, "coverage", "run-1");
    mkdirSync(reportDirectory, { recursive: true });
    const coverageXml = [
        '<?xml version="1.0" encoding="utf-8"?>',
        '<coverage lines-covered="1" lines-valid="2" branches-covered="1" branches-valid="2">',
        '<packages><package><classes><class name="Sample" filename="Sample.cs">',
        '<lines><line number="10" hits="1"/><line number="11" hits="0" branch="true" condition-coverage="50% (1/2)"/></lines>',
        '</class></classes></package></packages></coverage>'
    ].join("");
    writeFileSync(join(reportDirectory, "coverage.cobertura.xml"), coverageXml);
    const duplicateDirectory = join(temporaryRoot, "coverage", "run-1-mirror");
    mkdirSync(duplicateDirectory, { recursive: true });
    writeFileSync(join(duplicateDirectory, "coverage.cobertura.xml"), coverageXml);

    try {
        const output = execFileSync(process.execPath, [coverageReporter], {
            encoding: "utf8",
            env: { ...process.env, ZPLSTUFF_TEST_RESULTS_DIR: temporaryRoot }
        });
        assert.match(output, /Coverage reports: 1/);
        assert.match(output, /Line coverage: 1\/2 \(50\.00%\)/);
        assert.match(output, /Branch coverage: 1\/2 \(50\.00%\)/);
        assert.match(output, /Sample\.cs:11/);
    } finally {
        rmSync(temporaryRoot, { recursive: true, force: true });
    }
});
