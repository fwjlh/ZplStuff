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
