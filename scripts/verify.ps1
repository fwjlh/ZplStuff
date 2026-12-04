$ErrorActionPreference = "Stop"
$solution = Join-Path (Split-Path -Parent $PSScriptRoot) "ZplStuff.sln"

$sdkVersion = (& dotnet --version).Trim()
if ($LASTEXITCODE -ne 0) {
    throw "The .NET SDK is unavailable. Install the .NET 10 SDK and retry."
}

$sdkMajor = [int]($sdkVersion.Split(".")[0])
if ($sdkMajor -lt 10) {
    throw "ZplStuff requires the .NET 10 SDK. Found $sdkVersion."
}

Write-Host "Using .NET SDK $sdkVersion"
if (-not (Get-Command node -ErrorAction SilentlyContinue)) {
    throw "Node.js is required to run the browser source checks."
}
& node (Join-Path $PSScriptRoot "verify-browser.mjs")
if ($LASTEXITCODE -ne 0) { throw "Browser source verification failed." }
& node (Join-Path $PSScriptRoot "verify-launchers.mjs")
if ($LASTEXITCODE -ne 0) { throw "Launcher source verification failed." }
& node --test (Join-Path (Split-Path -Parent $PSScriptRoot) "tests/scripts/nuget-package-paths.test.mjs")
if ($LASTEXITCODE -ne 0) { throw "NuGet package path security tests failed." }
if ($LASTEXITCODE -ne 0) { throw "Launcher source verification failed." }
& dotnet restore $solution
if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed." }
& node (Join-Path $PSScriptRoot "verify-licenses.mjs")
if ($LASTEXITCODE -ne 0) { throw "Third-party licence audit failed." }
& node (Join-Path $PSScriptRoot "collect-licenses.mjs")
if ($LASTEXITCODE -ne 0) { throw "Third-party licence collection failed." }

& dotnet build $solution --no-restore
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed." }

& dotnet test $solution --no-build --no-restore --collect:"XPlat Code Coverage" --results-directory (Join-Path (Split-Path -Parent $PSScriptRoot) "TestResults") --logger "console;verbosity=normal"
if ($LASTEXITCODE -ne 0) { throw "dotnet test failed." }
& node (Join-Path $PSScriptRoot "report-coverage.mjs")
if ($LASTEXITCODE -ne 0) { throw "Coverage report generation failed." }

Write-Host "Build, tests and coverage reporting completed."
