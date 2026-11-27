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
if (Get-Command node -ErrorAction SilentlyContinue) {
    & node (Join-Path $PSScriptRoot "verify-browser.mjs")
    if ($LASTEXITCODE -ne 0) { throw "Browser source verification failed." }
}
else {
    Write-Host "Node.js is not installed; browser source checks skipped."
}
& dotnet restore $solution
if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed." }

& dotnet build $solution --no-restore
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed." }

& dotnet test $solution --no-build --no-restore --collect:"XPlat Code Coverage" --logger "console;verbosity=normal"
if ($LASTEXITCODE -ne 0) { throw "dotnet test failed." }

Write-Host "Build and tests completed. Coverage files are under each test project's TestResults directory."
