param(
    [ValidateSet("win-x64", "linux-x64", "osx-arm64")]
    [string]$Runtime = "win-x64",
    [ValidateSet("Release", "Debug")]
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$repositoryRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repositoryRoot "src/ZplStuff.Web/ZplStuff.Web.csproj"
$output = Join-Path $repositoryRoot "artifacts/publish/$Runtime"

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw ".NET 10 SDK is required to publish ZplStuff."
}
if (-not (Get-Command node -ErrorAction SilentlyContinue)) {
    throw "Node.js is required by the publish-time third-party licence collector."
}
if (-not (Test-Path $project -PathType Leaf)) {
    throw "The ZplStuff Web project was not found at $project."
}

$sdkVersion = (& dotnet --version).Trim()
if ($LASTEXITCODE -ne 0) {
    throw "Unable to determine the installed .NET SDK version."
}
$sdkMajor = 0
if (-not [int]::TryParse($sdkVersion.Split(".")[0], [ref]$sdkMajor) -or $sdkMajor -lt 10) {
    throw "ZplStuff requires the .NET 10 SDK. Found $sdkVersion."
}

Write-Host "Publishing ZplStuff for $Runtime..."
$publishArguments = @(
    "publish", $project,
    "--configuration", $Configuration,
    "--runtime", $Runtime,
    "--self-contained", "true",
    "--output", $output,
    "-p:UseAppHost=true"
)
& dotnet @publishArguments
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

Copy-Item (Join-Path $PSScriptRoot "Start-ZplStuff.ps1") $output -Force
Copy-Item (Join-Path $PSScriptRoot "Start-ZplStuff.sh") $output -Force
if ($Runtime -eq "win-x64") {
    Copy-Item (Join-Path $PSScriptRoot "Start-ZplStuff.cmd") $output -Force
}

Write-Host "Publish output: $output"
Write-Host "Run Start-ZplStuff.cmd on Windows, or Start-ZplStuff.ps1 from PowerShell."
