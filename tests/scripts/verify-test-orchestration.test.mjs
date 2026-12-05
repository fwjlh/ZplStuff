import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import test from "node:test";

const repositoryRoot = join(fileURLToPath(new URL(".", import.meta.url)), "..", "..");
const verificationScript = join(repositoryRoot, "scripts", "verify.ps1");

test("verification runs both test projects and collects coverage after failures", () => {
    const source = readFileSync(verificationScript, "utf8");

    assert.match(source, /ZplStuff\.Core\.Tests\.csproj/);
    assert.match(source, /ZplStuff\.Web\.Tests\.csproj/);
    assert.match(source, /foreach \(\$testProject in \$testProjects\)/);
    assert.match(source, /CONTINUING: \$\(\$testProject\.Name\) failed/);
    assert.match(source, /function Invoke-DotNetProcess/);
    assert.match(source, /Invoke-DotNetProcess -Arguments/);
    assert.equal(source.includes("CONTINUING: $($testProject.Name) could not complete"), true);
    assert.match(source, /report-coverage\.mjs/);
    assert.match(source, /All test projects and coverage reporting have been attempted/);
    assert.doesNotMatch(source, /& dotnet test \$solution/);
});
