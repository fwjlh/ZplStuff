$ErrorActionPreference = "Stop"
$solution = Join-Path (Split-Path -Parent $PSScriptRoot) "ZplStuff.sln"
$defaultResultsDirectory = Join-Path (Split-Path -Parent $PSScriptRoot) "TestResults"
$resultsDirectory = if ([string]::IsNullOrWhiteSpace($env:ZPLSTUFF_TEST_RESULTS_DIR)) { $defaultResultsDirectory } else { [System.IO.Path]::GetFullPath($env:ZPLSTUFF_TEST_RESULTS_DIR) }
New-Item -ItemType Directory -Path $resultsDirectory -Force | Out-Null

function Invoke-DotNetProcess {
    param([string[]]$Arguments)

    $dotnetPath = (Get-Command dotnet -ErrorAction Stop).Source
    $startInfo = [System.Diagnostics.ProcessStartInfo]::new()
    $startInfo.FileName = $dotnetPath
    $startInfo.UseShellExecute = $false
    $startInfo.RedirectStandardOutput = $true
    $startInfo.RedirectStandardError = $true
    $startInfo.Arguments = (($Arguments | ForEach-Object {
        '"' + $_.Replace('"', '\\"') + '"'
    }) -join ' ')

    $process = [System.Diagnostics.Process]::new()
    $process.StartInfo = $startInfo
    try {
        if (-not $process.Start()) {
            throw "The .NET CLI process could not be started."
        }

        $stdoutTask = $process.StandardOutput.ReadToEndAsync()
        $stderrTask = $process.StandardError.ReadToEndAsync()
        $process.WaitForExit()
        $stdout = $stdoutTask.GetAwaiter().GetResult()
        $stderr = $stderrTask.GetAwaiter().GetResult()

        foreach ($line in ($stdout -split '\r?\n')) {
            if (-not [string]::IsNullOrWhiteSpace($line)) { Write-Host $line }
        }
        foreach ($line in ($stderr -split '\r?\n')) {
            if (-not [string]::IsNullOrWhiteSpace($line)) { Write-Host $line }
        }

        return [int]$process.ExitCode
    }
    finally {
        $process.Dispose()
    }
}

function Invoke-NodeScript {
    param(
        [string[]]$Arguments,
        [string]$FailureMessage
    )

    $nodePath = (Get-Command node -ErrorAction Stop).Source
    $startInfo = [System.Diagnostics.ProcessStartInfo]::new()
    $startInfo.FileName = $nodePath
    $startInfo.UseShellExecute = $false
    $startInfo.RedirectStandardOutput = $true
    $startInfo.RedirectStandardError = $true
    # ArgumentList is unavailable in Windows PowerShell 5.1 (.NET Framework).
    # The verifier only passes script paths and fixed switches, so quote each argument
    # for ProcessStartInfo.Arguments to support both Windows PowerShell and PowerShell 7.
    $startInfo.Arguments = (($Arguments | ForEach-Object {
        '"' + $_.Replace('"', '\"') + '"'
    }) -join ' ')

    $process = [System.Diagnostics.Process]::new()
    $process.StartInfo = $startInfo
    try {
        if (-not $process.Start()) {
            throw "$FailureMessage Node.js could not be started."
        }

        $stdoutTask = $process.StandardOutput.ReadToEndAsync()
        $stderrTask = $process.StandardError.ReadToEndAsync()
        $process.WaitForExit()
        $stdout = $stdoutTask.GetAwaiter().GetResult()
        $stderr = $stderrTask.GetAwaiter().GetResult()

        foreach ($line in ($stdout -split '\r?\n')) {
            if (-not [string]::IsNullOrWhiteSpace($line)) { Write-Host $line }
        }
        foreach ($line in ($stderr -split '\r?\n')) {
            if (-not [string]::IsNullOrWhiteSpace($line)) { Write-Host $line }
        }

        if ($process.ExitCode -ne 0) {
            $details = (@($stderr, $stdout) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }) -join [Environment]::NewLine
            throw ("$FailureMessage Node.js exit code: $($process.ExitCode)." + [Environment]::NewLine + $details)
        }
    }
    finally {
        $process.Dispose()
    }
}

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
Invoke-NodeScript -Arguments @((Join-Path $PSScriptRoot "verify-browser.mjs")) -FailureMessage "Browser source verification failed."
Invoke-NodeScript -Arguments @((Join-Path $PSScriptRoot "verify-launchers.mjs")) -FailureMessage "Launcher source verification failed."
Invoke-NodeScript -Arguments @("--test", (Join-Path (Split-Path -Parent $PSScriptRoot) "tests/scripts/nuget-package-paths.test.mjs")) -FailureMessage "NuGet package path security tests failed."
Invoke-NodeScript -Arguments @("--test", (Join-Path (Split-Path -Parent $PSScriptRoot) "tests/scripts/verify-licenses.test.mjs")) -FailureMessage "Licence audit regression tests failed."
Invoke-NodeScript -Arguments @("--test", (Join-Path (Split-Path -Parent $PSScriptRoot) "tests/scripts/collect-licenses.test.mjs")) -FailureMessage "Licence notice collection regression tests failed."
Invoke-NodeScript -Arguments @("--test", (Join-Path (Split-Path -Parent $PSScriptRoot) "tests/scripts/verify-sqlclient-locks.test.mjs")) -FailureMessage "SQL Server lock verifier regression tests failed."
Invoke-NodeScript -Arguments @("--test", (Join-Path (Split-Path -Parent $PSScriptRoot) "tests/scripts/report-coverage.test.mjs")) -FailureMessage "Coverage result-directory regression tests failed."
Invoke-NodeScript -Arguments @("--test", (Join-Path (Split-Path -Parent $PSScriptRoot) "tests/scripts/verify-test-orchestration.test.mjs")) -FailureMessage "Test orchestration regression tests failed."
& dotnet restore $solution
if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed." }
Invoke-NodeScript -Arguments @((Join-Path $PSScriptRoot "verify-sqlclient-locks.mjs")) -FailureMessage "SQL Server dependency lock verification failed."
Invoke-NodeScript -Arguments @((Join-Path $PSScriptRoot "verify-licenses.mjs")) -FailureMessage "Third-party licence audit failed."
Invoke-NodeScript -Arguments @((Join-Path $PSScriptRoot "collect-licenses.mjs")) -FailureMessage "Third-party licence collection failed."

& dotnet build $solution --no-restore
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed." }

$testProjects = @(
    @{
        Name = "ZplStuff.Core.Tests"
        Path = (Join-Path (Split-Path -Parent $PSScriptRoot) "tests/ZplStuff.Core.Tests/ZplStuff.Core.Tests.csproj")
    },
    @{
        Name = "ZplStuff.Web.Tests"
        Path = (Join-Path (Split-Path -Parent $PSScriptRoot) "tests/ZplStuff.Web.Tests/ZplStuff.Web.Tests.csproj")
    }
)
$testFailures = [System.Collections.Generic.List[string]]::new()

foreach ($testProject in $testProjects) {
    $projectResultsDirectory = Join-Path $resultsDirectory $testProject.Name
    New-Item -ItemType Directory -Path $projectResultsDirectory -Force | Out-Null
    Write-Host ""
    Write-Host "Running complete test project: $($testProject.Name)"

    try {
        $projectExitCode = Invoke-DotNetProcess -Arguments @(
            "test",
            $testProject.Path,
            "--no-build",
            "--no-restore",
            "--collect:XPlat Code Coverage",
            "--results-directory",
            $projectResultsDirectory,
            "--logger",
            "console;verbosity=normal",
            "--logger",
            "trx;LogFileName=$($testProject.Name).trx"
        )
    }
    catch {
        $testFailures.Add("$($testProject.Name) could not complete: $($_.Exception.Message)")
        Write-Host "CONTINUING: $($testProject.Name) could not complete; the remaining test projects will still run."
        continue
    }

    if ($projectExitCode -ne 0) {
        $testFailures.Add("$($testProject.Name) exited with code $projectExitCode.")
        Write-Host "CONTINUING: $($testProject.Name) failed; the remaining test projects will still run."
    }
    else {
        Write-Host "PASSED: $($testProject.Name)"
    }
}

try {
    Invoke-NodeScript -Arguments @((Join-Path $PSScriptRoot "report-coverage.mjs")) -FailureMessage "Coverage report generation failed."
}
catch {
    $testFailures.Add("Coverage reporting failed: $($_.Exception.Message)")
}

if ($testFailures.Count -gt 0) {
    throw ("All test projects and coverage reporting have been attempted." + [Environment]::NewLine + " - " + ($testFailures -join ([Environment]::NewLine + " - ")))
}

Write-Host "Build, all test projects and coverage reporting completed successfully."
