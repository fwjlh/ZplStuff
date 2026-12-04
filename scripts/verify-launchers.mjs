import { readFileSync, statSync } from "node:fs";
import { join } from "node:path";
import { fileURLToPath } from "node:url";

const root = join(fileURLToPath(new URL(".", import.meta.url)), "..");
const checks = [
    ["scripts/publish.ps1", "Get-Command dotnet", "Windows publish checks for the .NET CLI"],
    ["scripts/publish.ps1", "Get-Command node", "Windows publish checks for the licence collector runtime"],
    ["scripts/publish.ps1", "requires the .NET 10 SDK", "Windows publish rejects older SDKs"],
    ["scripts/publish.sh", "command -v dotnet", "Unix publish checks for the .NET CLI"],
    ["scripts/publish.sh", "command -v node", "Unix publish checks for the licence collector runtime"],
    ["scripts/publish.sh", "sdk_major < 10", "Unix publish rejects older SDKs"],
    ["scripts/Start-ZplStuff.ps1", "TcpClient", "Windows launcher checks port ownership before starting"],
    ["scripts/Start-ZplStuff.ps1", "$response.application -eq \"ZplStuff\"", "Windows launcher verifies application identity"],
    ["scripts/Start-ZplStuff.sh", "command -v curl", "Unix launcher checks its readiness dependency"],
    ["scripts/Start-ZplStuff.sh", "A ZplStuff server is already responding", "Unix launcher refuses duplicate instances"],
    ["scripts/Start-ZplStuff.sh", '"application":"ZplStuff"', "Unix launcher verifies application identity"]
];

const errors = [];
for (const [path, expected, description] of checks) {
    const absolutePath = join(root, path);
    const source = readFileSync(absolutePath, "utf8");
    if (!source.includes(expected)) errors.push(description);
    if (statSync(absolutePath).size > 25_000) errors.push(path + " exceeds the 25 KB source limit");
}

if (errors.length) {
    for (const error of errors) process.stderr.write("FAIL: " + error + "\n");
    process.exitCode = 1;
} else {
    process.stdout.write("Launcher checks passed: " + checks.length + " prerequisite, port and readiness assertions.\n");
}
