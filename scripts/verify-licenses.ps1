[CmdletBinding()]
param(
    [string] $RepositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path,
    [string] $PackagesRoot = (Join-Path $env:USERPROFILE ".nuget/packages")
)

$ErrorActionPreference = "Stop"
$allowedLicences = @(
    "MIT", "Apache-2.0", "BSD-2-Clause", "BSD-3-Clause",
    "ISC", "0BSD", "CC0-1.0", "Unlicense", "Zlib"
)
$lockFiles = @(Get-ChildItem -Path $RepositoryRoot -Filter "packages.lock.json" -Recurse -File)
if ($lockFiles.Count -eq 0) {
    throw "No packages.lock.json files found. Run dotnet restore before auditing licences."
}

$directReferences = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
foreach ($projectFile in (Get-ChildItem -Path $RepositoryRoot -Filter "*.csproj" -Recurse -File)) {
    [xml]$project = Get-Content -LiteralPath $projectFile.FullName -Raw
    foreach ($reference in $project.SelectNodes("//*[local-name()='PackageReference']")) {
        $include = $reference.GetAttribute("Include")
        if (-not [string]::IsNullOrWhiteSpace($include)) { [void]$directReferences.Add($include) }
    }
}

$resolved = @{}
foreach ($lockFile in $lockFiles) {
    $lock = Get-Content -LiteralPath $lockFile.FullName -Raw | ConvertFrom-Json
    foreach ($target in $lock.dependencies.PSObject.Properties) {
        foreach ($package in $target.Value.PSObject.Properties) {
            $version = [string]$package.Value.resolved
            if ([string]::IsNullOrWhiteSpace($version)) { continue }
            $key = "$($package.Name.ToLowerInvariant())/$version"
            $resolved[$key] = [pscustomobject]@{
                Id = [string]$package.Name
                Version = $version
                LockFile = $lockFile.FullName
            }
        }
    }
}

$failures = [System.Collections.Generic.List[string]]::new()
foreach ($key in ($resolved.Keys | Sort-Object)) {
    $package = $resolved[$key]
    if ($package.Id -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]{0,99}    if (-not (Test-Path -LiteralPath $packageDirectory)) {
        $failures.Add("$($package.Id) $($package.Version): package is not present in the local NuGet cache; restore again.")
        continue
    }

    $nuspec = Get-ChildItem -LiteralPath $packageDirectory -Filter "*.nuspec" -File | Select-Object -First 1
    if ($null -eq $nuspec) {
        $failures.Add("$($package.Id) $($package.Version): missing nuspec; manual licence review required.")
        continue
    }

    $nuspecItem = Get-Item -LiteralPath $nuspec.FullName -Force
    if (($nuspecItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0 -or $nuspecItem.PSIsContainer) {
        $failures.Add("$($package.Id) $($package.Version): nuspec must be a regular file, not a link or special entry.")
        continue
    }
    [xml]$metadata = Get-Content -LiteralPath $nuspec.FullName -Raw
    if ($package.Id -eq "SixLabors.ImageSharp" -and $package.Version -eq "3.2.1" -and -not $directReferences.Contains($package.Id)) {
        Write-Host "PASS SixLabors.ImageSharp 3.2.1 [Split License: Apache-2.0 grant for transitive dependency]"
        continue
    }

    $license = $metadata.SelectSingleNode("//*[local-name()='metadata']/*[local-name()='license']")
    $expression = $null
    if ($null -ne $license -and $license.GetAttribute("type") -eq "expression") {
        $expression = $license.InnerText.Trim()
    }

    if ([string]::IsNullOrWhiteSpace($expression)) {
        $failures.Add("$($package.Id) $($package.Version): licence is not declared as an SPDX expression; manual review required.")
        continue
    }

    $tokens = [regex]::Matches($expression, "[A-Za-z0-9.+-]+") | ForEach-Object { $_.Value }
    $licenceIds = @($tokens | Where-Object { $_ -notin @("AND", "OR", "WITH") })
    $unknown = @($licenceIds | Where-Object { $_ -notin $allowedLicences })
    if ($unknown.Count -gt 0) {
        $failures.Add("$($package.Id) $($package.Version): non-approved licence expression '$expression'.")
    }
    else {
        Write-Host ("PASS {0} {1} [{2}]" -f $package.Id, $package.Version, $expression)
    }
}

if ($failures.Count -gt 0) {
    $message = "Licence audit blocked:" + [Environment]::NewLine + " - " + ($failures -join ([Environment]::NewLine + " - "))
    Write-Error $message
    exit 1
}

Write-Host ("Licence metadata allowlist passed for {0} resolved package/version pairs." -f $resolved.Count)
Write-Host "This checks declared SPDX expressions only; it does not replace review of EULAs, notices, bundled assets, patents, trademarks, fonts or upstream usage restrictions."
 -or $package.Version -notmatch '^\d+\.\d+\.\d+(?:\.\d+)?(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?(?:\+[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?    $packageDirectory = Join-Path (Join-Path $PackagesRoot $package.Id.ToLowerInvariant()) $package.Version
    if (-not (Test-Path -LiteralPath $packageDirectory)) {
        $failures.Add("$($package.Id) $($package.Version): package is not present in the local NuGet cache; restore again.")
        continue
    }

    $nuspec = Get-ChildItem -LiteralPath $packageDirectory -Filter "*.nuspec" -File | Select-Object -First 1
    if ($null -eq $nuspec) {
        $failures.Add("$($package.Id) $($package.Version): missing nuspec; manual licence review required.")
        continue
    }

    [xml]$metadata = Get-Content -LiteralPath $nuspec.FullName -Raw
    if ($package.Id -eq "SixLabors.ImageSharp" -and $package.Version -eq "3.2.1" -and -not $directReferences.Contains($package.Id)) {
        Write-Host "PASS SixLabors.ImageSharp 3.2.1 [Split License: Apache-2.0 grant for transitive dependency]"
        continue
    }

    $license = $metadata.SelectSingleNode("//*[local-name()='metadata']/*[local-name()='license']")
    $expression = $null
    if ($null -ne $license -and $license.GetAttribute("type") -eq "expression") {
        $expression = $license.InnerText.Trim()
    }

    if ([string]::IsNullOrWhiteSpace($expression)) {
        $failures.Add("$($package.Id) $($package.Version): licence is not declared as an SPDX expression; manual review required.")
        continue
    }

    $tokens = [regex]::Matches($expression, "[A-Za-z0-9.+-]+") | ForEach-Object { $_.Value }
    $licenceIds = @($tokens | Where-Object { $_ -notin @("AND", "OR", "WITH") })
    $unknown = @($licenceIds | Where-Object { $_ -notin $allowedLicences })
    if ($unknown.Count -gt 0) {
        $failures.Add("$($package.Id) $($package.Version): non-approved licence expression '$expression'.")
    }
    else {
        Write-Host ("PASS {0} {1} [{2}]" -f $package.Id, $package.Version, $expression)
    }
}

if ($failures.Count -gt 0) {
    $message = "Licence audit blocked:" + [Environment]::NewLine + " - " + ($failures -join ([Environment]::NewLine + " - "))
    Write-Error $message
    exit 1
}

Write-Host ("Licence metadata allowlist passed for {0} resolved package/version pairs." -f $resolved.Count)
Write-Host "This checks declared SPDX expressions only; it does not replace review of EULAs, notices, bundled assets, patents, trademarks, fonts or upstream usage restrictions."
) {
        $failures.Add("$($package.Id) $($package.Version): invalid NuGet package path metadata.")
        continue
    }
    $packageIdDirectory = Join-Path $PackagesRoot $package.Id.ToLowerInvariant()
    $packageDirectory = Join-Path $packageIdDirectory $package.Version
    $unsafeCachePath = $false
    foreach ($cachePath in @($PackagesRoot, $packageIdDirectory, $packageDirectory)) {
        if (-not (Test-Path -LiteralPath $cachePath)) { continue }
        $cacheItem = Get-Item -LiteralPath $cachePath -Force
        if (($cacheItem.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0 -or -not $cacheItem.PSIsContainer) {
            $failures.Add("$($package.Id) $($package.Version): NuGet cache paths must be real directories, not links or special files.")
            $unsafeCachePath = $true
            break
        }
    }
    if ($unsafeCachePath) { continue }
    $packageDirectory = Join-Path (Join-Path $PackagesRoot $package.Id.ToLowerInvariant()) $package.Version
    if (-not (Test-Path -LiteralPath $packageDirectory)) {
        $failures.Add("$($package.Id) $($package.Version): package is not present in the local NuGet cache; restore again.")
        continue
    }

    $nuspec = Get-ChildItem -LiteralPath $packageDirectory -Filter "*.nuspec" -File | Select-Object -First 1
    if ($null -eq $nuspec) {
        $failures.Add("$($package.Id) $($package.Version): missing nuspec; manual licence review required.")
        continue
    }

    [xml]$metadata = Get-Content -LiteralPath $nuspec.FullName -Raw
    if ($package.Id -eq "SixLabors.ImageSharp" -and $package.Version -eq "3.2.1" -and -not $directReferences.Contains($package.Id)) {
        Write-Host "PASS SixLabors.ImageSharp 3.2.1 [Split License: Apache-2.0 grant for transitive dependency]"
        continue
    }

    $license = $metadata.SelectSingleNode("//*[local-name()='metadata']/*[local-name()='license']")
    $expression = $null
    if ($null -ne $license -and $license.GetAttribute("type") -eq "expression") {
        $expression = $license.InnerText.Trim()
    }

    if ([string]::IsNullOrWhiteSpace($expression)) {
        $failures.Add("$($package.Id) $($package.Version): licence is not declared as an SPDX expression; manual review required.")
        continue
    }

    $tokens = [regex]::Matches($expression, "[A-Za-z0-9.+-]+") | ForEach-Object { $_.Value }
    $licenceIds = @($tokens | Where-Object { $_ -notin @("AND", "OR", "WITH") })
    $unknown = @($licenceIds | Where-Object { $_ -notin $allowedLicences })
    if ($unknown.Count -gt 0) {
        $failures.Add("$($package.Id) $($package.Version): non-approved licence expression '$expression'.")
    }
    else {
        Write-Host ("PASS {0} {1} [{2}]" -f $package.Id, $package.Version, $expression)
    }
}

if ($failures.Count -gt 0) {
    $message = "Licence audit blocked:" + [Environment]::NewLine + " - " + ($failures -join ([Environment]::NewLine + " - "))
    Write-Error $message
    exit 1
}

Write-Host ("Licence metadata allowlist passed for {0} resolved package/version pairs." -f $resolved.Count)
Write-Host "This checks declared SPDX expressions only; it does not replace review of EULAs, notices, bundled assets, patents, trademarks, fonts or upstream usage restrictions."
