[CmdletBinding()]
param(
    [string] $RepositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
)

$ErrorActionPreference = "Stop"
$node = Get-Command node -ErrorAction Stop
$auditor = Join-Path $PSScriptRoot "verify-licenses.mjs"
& $node.Source $auditor $RepositoryRoot
if ($LASTEXITCODE -ne 0) {
    throw "Third-party licence audit failed with Node.js exit code $LASTEXITCODE."
}
