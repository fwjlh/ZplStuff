[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
$repositoryRoot = (git rev-parse --show-toplevel)
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($repositoryRoot)) {
    throw "Run this script from inside the ZplStuff Git working tree."
}
$repositoryRoot = [System.IO.Path]::GetFullPath($repositoryRoot)
Push-Location $repositoryRoot

function Get-GitText {
    param([string[]]$GitArguments)
    $value = & git @GitArguments
    if ($LASTEXITCODE -ne 0) {
        throw "Git command failed: git $($GitArguments -join ' ')"
    }
    return ($value -join [Environment]::NewLine).Trim()
}

function Invoke-Git {
    param([string[]]$GitArguments)
    & git @GitArguments
    if ($LASTEXITCODE -ne 0) {
        throw "Git command failed: git $($GitArguments -join ' ')"
    }
}

function Protect-RunOutput {
    param([string]$Content, [string]$Root)
    $protected = $Content.Replace($Root, "[REPOSITORY]")
    if (-not [string]::IsNullOrWhiteSpace($env:USERPROFILE)) {
        $protected = $protected.Replace($env:USERPROFILE, "[USERPROFILE]")
    }
    $redacted = [System.Text.RegularExpressions.Regex]::Replace(
        $protected,
        '(?i)(["'']?)(password|pwd|clientsecret|api[_-]?key|access[_-]?token|authorization)\1(\s*[=:]\s*)("[^"]*"|''[^'']*''|[^;\s,}]+)',
        '$1$2$1$3[REDACTED]'
    )
    return [System.Text.RegularExpressions.Regex]::Replace(
        $redacted,
        '(?i)file:///([a-z]:/)[^\s)]+',
        '[LOCAL-FILE]'
    )
}

try {
    $remoteUrl = Get-GitText -GitArguments @("remote", "get-url", "origin")
    $normalizedRemote = $remoteUrl -replace '^git@github\.com:', 'https://github.com/'
    $normalizedRemote = $normalizedRemote -replace '\.git$', ''
    if ($normalizedRemote.TrimEnd('/') -ne "https://github.com/fwjlh/ZplStuff") {
        throw "The origin remote is not fwjlh/ZplStuff. No files or commits were changed."
    }

    $branch = Get-GitText -GitArguments @("branch", "--show-current")
    if ($branch -ne "main") {
        throw "Switch to main before running verification. Current branch: $branch"
    }

    $initialChanges = Get-GitText -GitArguments @("status", "--porcelain", "--untracked-files=all")
    $pendingRunDirectories = @()
    if (-not [string]::IsNullOrWhiteSpace($initialChanges)) {
        $changeLines = @($initialChanges -split '\r?\n' | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
        foreach ($changeLine in $changeLines) {
            if ($changeLine -match '^\?\? (activity/test-runs/\d{8}-\d{6}-\d{3})/') {
                $pendingRunDirectories += $Matches[1]
                continue
            }
            throw "Working tree contains changes outside an uncommitted verification evidence folder. Preserve or commit those changes before running verification. First unexpected entry: $changeLine"
        }
        $pendingRunDirectories = @($pendingRunDirectories | Sort-Object -Unique)
    }

    Invoke-Git -GitArguments @("fetch", "origin")
    $divergence = (Get-GitText -GitArguments @("rev-list", "--left-right", "--count", "HEAD...origin/main")) -split '\s+'
    if ($divergence.Count -ne 2) {
        throw "Could not determine local/remote main divergence."
    }
    $ahead = [int]$divergence[0]
    $behind = [int]$divergence[1]
    if ($ahead -gt 0) {
        $localOnlyCommitText = Get-GitText -GitArguments @("rev-list", "origin/main..HEAD")
        $localOnlyCommits = @($localOnlyCommitText -split '\r?\n' | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
        foreach ($localCommit in $localOnlyCommits) {
            $changedPathText = Get-GitText -GitArguments @("diff-tree", "--root", "--no-commit-id", "--name-only", "-r", $localCommit)
            $changedPaths = @($changedPathText -split '\r?\n' | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
            $unexpectedPaths = @($changedPaths | Where-Object {
                $_ -notlike "activity/test-runs/*" -and $_ -notmatch '(^|/)packages\.lock\.json$'
            })
            if ($changedPaths.Count -eq 0 -or $unexpectedPaths.Count -gt 0) {
                throw "Local main contains an unpushed commit with changes outside verification evidence and regenerated NuGet lock files. No commit was pushed or rewritten. Reconcile that user commit manually."
            }
        }
        Write-Host "Found $ahead unpushed verification-evidence commit(s); these are safe to rebase and publish."
    }
    if ($ahead -gt 0 -and $behind -gt 0) {
        Invoke-Git -GitArguments @("rebase", "origin/main")
    }
    elseif ($behind -gt 0) {
        Invoke-Git -GitArguments @("merge", "--ff-only", "origin/main")
    }

    $runId = [DateTime]::UtcNow.ToString("yyyyMMdd-HHmmss-fff")
    $runRelativePath = "activity/test-runs/$runId"
    $runDirectory = Join-Path $repositoryRoot $runRelativePath
    $resultsDirectory = Join-Path $runDirectory "TestEvidence"
    New-Item -ItemType Directory -Path $resultsDirectory -Force | Out-Null
    $outputPath = Join-Path $runDirectory "verify-output.txt"
    $summaryPath = Join-Path $runDirectory "summary.md"

    $startingCommit = Get-GitText -GitArguments @("rev-parse", "HEAD")
    $sdkVersion = "Unavailable"
    if (Get-Command dotnet -ErrorAction SilentlyContinue) {
        $sdkVersion = (& dotnet --version 2>&1 | Out-String).Trim()
        if ($LASTEXITCODE -ne 0) { $sdkVersion = "Unavailable" }
    }
    $nodeVersion = "Unavailable"
    if (Get-Command node -ErrorAction SilentlyContinue) {
        $nodeVersion = (& node --version 2>&1 | Out-String).Trim()
        if ($LASTEXITCODE -ne 0) { $nodeVersion = "Unavailable" }
    }

    $previousResultsDirectory = $env:ZPLSTUFF_TEST_RESULTS_DIR
    $env:ZPLSTUFF_TEST_RESULTS_DIR = $resultsDirectory
    $outputLines = New-Object 'System.Collections.Generic.List[string]'
    $verificationPassed = $false
    $failureMessage = ""

    try {
        $verificationScript = Join-Path $repositoryRoot "scripts/verify.ps1"
        & $verificationScript *>&1 | ForEach-Object {
            [void]$outputLines.Add($_.ToString())
        }
        if ($LASTEXITCODE -ne 0) {
            throw "The verification script returned a non-zero native exit code: $LASTEXITCODE"
        }
        $verificationPassed = $true
    }
    catch {
        $failureMessage = $_.Exception.Message
        [void]$outputLines.Add("VERIFICATION FAILED: $failureMessage")
    }
    finally {
        if ($null -eq $previousResultsDirectory) {
            Remove-Item Env:ZPLSTUFF_TEST_RESULTS_DIR -ErrorAction SilentlyContinue
        }
        else {
            $env:ZPLSTUFF_TEST_RESULTS_DIR = $previousResultsDirectory
        }
    }

    $failureMessage = Protect-RunOutput -Content $failureMessage -Root $repositoryRoot
    $protectedOutput = Protect-RunOutput -Content ($outputLines -join [Environment]::NewLine) -Root $repositoryRoot
    Set-Content -Path $outputPath -Value $protectedOutput -Encoding UTF8

    $trxFiles = @(Get-ChildItem -Path $resultsDirectory -Filter "*.trx" -File -Recurse -ErrorAction SilentlyContinue)
    foreach ($trxFile in $trxFiles) {
        $trxContent = Get-Content -Path $trxFile.FullName -Raw
        $safeTrxContent = Protect-RunOutput -Content $trxContent -Root $repositoryRoot
        Set-Content -Path $trxFile.FullName -Value $safeTrxContent -Encoding UTF8
    }
    $trxCount = $trxFiles.Count
    $coverageCount = @(Get-ChildItem -Path $resultsDirectory -Filter "coverage.cobertura.xml" -File -Recurse -ErrorAction SilentlyContinue).Count
    $finishedAt = [DateTime]::UtcNow.ToString("o")
    $resultText = if ($verificationPassed) { "PASSED" } else { "FAILED" }
    $summary = @(
        "# ZplStuff verification run",
        "",
        "- Result: **$resultText**",
        "- Started (UTC): $runId",
        "- Finished (UTC): $finishedAt",
        "- Commit tested: $startingCommit",
        "- Branch: main",
        "- .NET SDK: $sdkVersion",
        "- Node.js: $nodeVersion",
        "- Test result files (.trx): $trxCount",
        "- Coverage reports (Cobertura): $coverageCount",
        "- Command: scripts/verify.ps1 (restore, licence audit, build, tests and coverage)",
        "- Full console output: verify-output.txt",
        "- Raw test and coverage results: TestEvidence/",
        ""
    )
    if (-not $verificationPassed) {
        $summary += @("## Failure", "", $failureMessage, "")
    }
    if ($trxCount -eq 0) {
        $summary += @("## Warning", "", "No TRX result file was produced. Check the console output for the stage that stopped.", "")
    }
    if ($coverageCount -eq 0) {
        $summary += @("## Warning", "", "No Cobertura coverage report was produced. Coverage was not verified.", "")
    }
    $summaryText = ($summary -join [Environment]::NewLine)
    $summaryText = [System.Text.RegularExpressions.Regex]::Replace($summaryText, '(?m)[ \t]+$', '')
    $summaryText = $summaryText.TrimEnd() + [Environment]::NewLine
    [System.IO.File]::WriteAllText($summaryPath, $summaryText, (New-Object System.Text.UTF8Encoding($false)))

    # Recover evidence left uncommitted by an earlier wrapper failure, but never stage unrelated work.
    foreach ($pendingRunDirectory in $pendingRunDirectories) {
        $pendingSummaryPath = Join-Path $repositoryRoot (Join-Path $pendingRunDirectory "summary.md")
        if (Test-Path -LiteralPath $pendingSummaryPath -PathType Leaf) {
            $pendingSummary = [System.IO.File]::ReadAllText($pendingSummaryPath)
            $pendingSummary = [System.Text.RegularExpressions.Regex]::Replace($pendingSummary, '(?m)[ \t]+$', '')
            $pendingSummary = $pendingSummary.TrimEnd() + [Environment]::NewLine
            [System.IO.File]::WriteAllText($pendingSummaryPath, $pendingSummary, (New-Object System.Text.UTF8Encoding($false)))
        }
        Invoke-Git -GitArguments @("add", "--", $pendingRunDirectory)
    }
    Invoke-Git -GitArguments @("add", "--", $runRelativePath)
    Invoke-Git -GitArguments @("add", "-u", "--", ":(glob)**/packages.lock.json")
    foreach ($pendingRunDirectory in $pendingRunDirectories) {
        $pendingSummaryRelativePath = "$pendingRunDirectory/summary.md"
        if (Test-Path -LiteralPath (Join-Path $repositoryRoot $pendingSummaryRelativePath) -PathType Leaf) {
            Invoke-Git -GitArguments @("diff", "--cached", "--check", "--", $pendingSummaryRelativePath)
        }
    }
    Invoke-Git -GitArguments @("diff", "--cached", "--check")
    $stagedFiles = Get-GitText -GitArguments @("diff", "--cached", "--name-only")
    $unexpectedStagedFiles = @($stagedFiles -split '\r?\n' | Where-Object {
        -not [string]::IsNullOrWhiteSpace($_) -and $_ -notlike "activity/test-runs/*" -and $_ -notmatch '(^|/)packages\.lock\.json$'
    })
    if ([string]::IsNullOrWhiteSpace($stagedFiles) -or $unexpectedStagedFiles.Count -gt 0) {
        throw "Safety check failed: only verification-run evidence and regenerated NuGet lock files may be staged."
    }
    Invoke-Git -GitArguments @("commit", "-m", "test: record local verification run $runId")
    $resultCommit = Get-GitText -GitArguments @("rev-parse", "HEAD")
    Invoke-Git -GitArguments @("push", "origin", "main")
    Invoke-Git -GitArguments @("fetch", "origin")
    $remoteHead = Get-GitText -GitArguments @("rev-parse", "origin/main")
    if ($remoteHead -ne $resultCommit) {
        throw "Push verification failed: origin/main does not point to the recorded test-results commit."
    }
    $remainingChanges = Get-GitText -GitArguments @("status", "--porcelain", "--untracked-files=all")
    if (-not [string]::IsNullOrWhiteSpace($remainingChanges)) {
        Write-Warning "Other generated or modified files remain in the working tree; they were not staged or pushed."
    }

    Write-Host ""
    Write-Host "Verification: $resultText"
    Write-Host "Results committed and pushed: $resultCommit"
    Write-Host "Results directory: $runRelativePath"
    Write-Host "Console output: $runRelativePath/verify-output.txt"
    Write-Host "TRX files: $trxCount; Cobertura files: $coverageCount"

    if (-not $verificationPassed) {
        exit 1
    }
}
finally {
    Pop-Location
}

    })
    if ([string]::IsNullOrWhiteSpace($stagedFiles) -or $unexpectedStagedFiles.Count -gt 0) {
        throw "Safety check failed: only verification-run evidence and regenerated NuGet lock files may be staged."
    }

    Invoke-Git -GitArguments @("commit", "-m", "test: record local verification run $runId")
    $resultCommit = Get-GitText -GitArguments @("rev-parse", "HEAD")
    Invoke-Git -GitArguments @("push", "origin", "main")
    Invoke-Git -GitArguments @("fetch", "origin")
    $remoteHead = Get-GitText -GitArguments @("rev-parse", "origin/main")
    if ($remoteHead -ne $resultCommit) {
        throw "Push verification failed: origin/main does not point to the recorded test-results commit."
    }
    $remainingChanges = Get-GitText -GitArguments @("status", "--porcelain", "--untracked-files=all")
    if (-not [string]::IsNullOrWhiteSpace($remainingChanges)) {
        Write-Warning "Other generated or modified files remain in the working tree; they were not staged or pushed."
    }

    Write-Host ""
    Write-Host "Verification: $resultText"
    Write-Host "Results committed and pushed: $resultCommit"
    Write-Host "Results directory: $runRelativePath"
    Write-Host "Console output: $runRelativePath/verify-output.txt"
    Write-Host "TRX files: $trxCount; Cobertura files: $coverageCount"

    if (-not $verificationPassed) {
        exit 1
    }
}
finally {
    Pop-Location
}

            })
            if ($changedPaths.Count -eq 0 -or $unexpectedPaths.Count -gt 0) {
                throw "Local main contains an unpushed commit with changes outside verification evidence and regenerated NuGet lock files. No commit was pushed or rewritten. Reconcile that user commit manually."
            }
        }
        Write-Host "Found $ahead unpushed verification-evidence commit(s); these are safe to rebase and publish."
    }
    if ($ahead -gt 0 -and $behind -gt 0) {
        Invoke-Git -GitArguments @("rebase", "origin/main")
    }
    elseif ($behind -gt 0) {
        Invoke-Git -GitArguments @("merge", "--ff-only", "origin/main")
    }

    $runId = [DateTime]::UtcNow.ToString("yyyyMMdd-HHmmss-fff")
    $runRelativePath = "activity/test-runs/$runId"
    $runDirectory = Join-Path $repositoryRoot $runRelativePath
    $resultsDirectory = Join-Path $runDirectory "TestEvidence"
    New-Item -ItemType Directory -Path $resultsDirectory -Force | Out-Null
    $outputPath = Join-Path $runDirectory "verify-output.txt"
    $summaryPath = Join-Path $runDirectory "summary.md"

    $startingCommit = Get-GitText -GitArguments @("rev-parse", "HEAD")
    $sdkVersion = "Unavailable"
    if (Get-Command dotnet -ErrorAction SilentlyContinue) {
        $sdkVersion = (& dotnet --version 2>&1 | Out-String).Trim()
        if ($LASTEXITCODE -ne 0) { $sdkVersion = "Unavailable" }
    }
    $nodeVersion = "Unavailable"
    if (Get-Command node -ErrorAction SilentlyContinue) {
        $nodeVersion = (& node --version 2>&1 | Out-String).Trim()
        if ($LASTEXITCODE -ne 0) { $nodeVersion = "Unavailable" }
    }

    $previousResultsDirectory = $env:ZPLSTUFF_TEST_RESULTS_DIR
    $env:ZPLSTUFF_TEST_RESULTS_DIR = $resultsDirectory
    $outputLines = New-Object 'System.Collections.Generic.List[string]'
    $verificationPassed = $false
    $failureMessage = ""

    try {
        $verificationScript = Join-Path $repositoryRoot "scripts/verify.ps1"
        & $verificationScript *>&1 | ForEach-Object {
            [void]$outputLines.Add($_.ToString())
        }
        if ($LASTEXITCODE -ne 0) {
            throw "The verification script returned a non-zero native exit code: $LASTEXITCODE"
        }
        $verificationPassed = $true
    }
    catch {
        $failureMessage = $_.Exception.Message
        [void]$outputLines.Add("VERIFICATION FAILED: $failureMessage")
    }
    finally {
        if ($null -eq $previousResultsDirectory) {
            Remove-Item Env:ZPLSTUFF_TEST_RESULTS_DIR -ErrorAction SilentlyContinue
        }
        else {
            $env:ZPLSTUFF_TEST_RESULTS_DIR = $previousResultsDirectory
        }
    }

    $failureMessage = Protect-RunOutput -Content $failureMessage -Root $repositoryRoot
    $protectedOutput = Protect-RunOutput -Content ($outputLines -join [Environment]::NewLine) -Root $repositoryRoot
    Set-Content -Path $outputPath -Value $protectedOutput -Encoding UTF8

    $trxFiles = @(Get-ChildItem -Path $resultsDirectory -Filter "*.trx" -File -Recurse -ErrorAction SilentlyContinue)
    foreach ($trxFile in $trxFiles) {
        $trxContent = Get-Content -Path $trxFile.FullName -Raw
        $safeTrxContent = Protect-RunOutput -Content $trxContent -Root $repositoryRoot
        Set-Content -Path $trxFile.FullName -Value $safeTrxContent -Encoding UTF8
    }
    $trxCount = $trxFiles.Count
    $coverageCount = @(Get-ChildItem -Path $resultsDirectory -Filter "coverage.cobertura.xml" -File -Recurse -ErrorAction SilentlyContinue).Count
    $finishedAt = [DateTime]::UtcNow.ToString("o")
    $resultText = if ($verificationPassed) { "PASSED" } else { "FAILED" }
    $summary = @(
        "# ZplStuff verification run",
        "",
        "- Result: **$resultText**",
        "- Started (UTC): $runId",
        "- Finished (UTC): $finishedAt",
        "- Commit tested: $startingCommit",
        "- Branch: main",
        "- .NET SDK: $sdkVersion",
        "- Node.js: $nodeVersion",
        "- Test result files (.trx): $trxCount",
        "- Coverage reports (Cobertura): $coverageCount",
        "- Command: scripts/verify.ps1 (restore, licence audit, build, tests and coverage)",
        "- Full console output: verify-output.txt",
        "- Raw test and coverage results: TestEvidence/",
        ""
    )
    if (-not $verificationPassed) {
        $summary += @("## Failure", "", $failureMessage, "")
    }
    if ($trxCount -eq 0) {
        $summary += @("## Warning", "", "No TRX result file was produced. Check the console output for the stage that stopped.", "")
    }
    if ($coverageCount -eq 0) {
        $summary += @("## Warning", "", "No Cobertura coverage report was produced. Coverage was not verified.", "")
    }
    $summaryText = ($summary -join [Environment]::NewLine)
    $summaryText = [System.Text.RegularExpressions.Regex]::Replace($summaryText, '(?m)[ \t]+$', '')
    $summaryText = $summaryText.TrimEnd() + [Environment]::NewLine
    [System.IO.File]::WriteAllText($summaryPath, $summaryText, (New-Object System.Text.UTF8Encoding($false)))

    # Recover evidence left uncommitted by an earlier wrapper failure, but never stage unrelated work.
    foreach ($pendingRunDirectory in $pendingRunDirectories) {
        $pendingSummaryPath = Join-Path $repositoryRoot (Join-Path $pendingRunDirectory "summary.md")
        if (Test-Path -LiteralPath $pendingSummaryPath -PathType Leaf) {
            $pendingSummary = [System.IO.File]::ReadAllText($pendingSummaryPath)
            $pendingSummary = [System.Text.RegularExpressions.Regex]::Replace($pendingSummary, '(?m)[ \t]+$', '')
            $pendingSummary = $pendingSummary.TrimEnd() + [Environment]::NewLine
            [System.IO.File]::WriteAllText($pendingSummaryPath, $pendingSummary, (New-Object System.Text.UTF8Encoding($false)))
        }
        Invoke-Git -GitArguments @("add", "--", $pendingRunDirectory)
    }
    Invoke-Git -GitArguments @("add", "--", $runRelativePath)
    Invoke-Git -GitArguments @("add", "-u", "--", ":(glob)**/packages.lock.json")
    foreach ($pendingRunDirectory in $pendingRunDirectories) {
        $pendingSummaryRelativePath = "$pendingRunDirectory/summary.md"
        if (Test-Path -LiteralPath (Join-Path $repositoryRoot $pendingSummaryRelativePath) -PathType Leaf) {
            Invoke-Git -GitArguments @("diff", "--cached", "--check", "--", $pendingSummaryRelativePath)
        }
    }
    Invoke-Git -GitArguments @("diff", "--cached", "--check")
    $stagedFiles = Get-GitText -GitArguments @("diff", "--cached", "--name-only")
    $unexpectedStagedFiles = @($stagedFiles -split '\r?\n' | Where-Object {
        -not [string]::IsNullOrWhiteSpace($_) -and $_ -notlike "activity/test-runs/*" -and $_ -notmatch '(^|/)packages\.lock\.json

    Invoke-Git -GitArguments @("commit", "-m", "test: record local verification run $runId")
    $resultCommit = Get-GitText -GitArguments @("rev-parse", "HEAD")
    Invoke-Git -GitArguments @("push", "origin", "main")
    Invoke-Git -GitArguments @("fetch", "origin")
    $remoteHead = Get-GitText -GitArguments @("rev-parse", "origin/main")
    if ($remoteHead -ne $resultCommit) {
        throw "Push verification failed: origin/main does not point to the recorded test-results commit."
    }
    $remainingChanges = Get-GitText -GitArguments @("status", "--porcelain", "--untracked-files=all")
    if (-not [string]::IsNullOrWhiteSpace($remainingChanges)) {
        Write-Warning "Other generated or modified files remain in the working tree; they were not staged or pushed."
    }

    Write-Host ""
    Write-Host "Verification: $resultText"
    Write-Host "Results committed and pushed: $resultCommit"
    Write-Host "Results directory: $runRelativePath"
    Write-Host "Console output: $runRelativePath/verify-output.txt"
    Write-Host "TRX files: $trxCount; Cobertura files: $coverageCount"

    if (-not $verificationPassed) {
        exit 1
    }
}
finally {
    Pop-Location
}

    })
    if ([string]::IsNullOrWhiteSpace($stagedFiles) -or $unexpectedStagedFiles.Count -gt 0) {
        throw "Safety check failed: only verification-run evidence and regenerated NuGet lock files may be staged."
    }

    Invoke-Git -GitArguments @("commit", "-m", "test: record local verification run $runId")
    $resultCommit = Get-GitText -GitArguments @("rev-parse", "HEAD")
    Invoke-Git -GitArguments @("push", "origin", "main")
    Invoke-Git -GitArguments @("fetch", "origin")
    $remoteHead = Get-GitText -GitArguments @("rev-parse", "origin/main")
    if ($remoteHead -ne $resultCommit) {
        throw "Push verification failed: origin/main does not point to the recorded test-results commit."
    }
    $remainingChanges = Get-GitText -GitArguments @("status", "--porcelain", "--untracked-files=all")
    if (-not [string]::IsNullOrWhiteSpace($remainingChanges)) {
        Write-Warning "Other generated or modified files remain in the working tree; they were not staged or pushed."
    }

    Write-Host ""
    Write-Host "Verification: $resultText"
    Write-Host "Results committed and pushed: $resultCommit"
    Write-Host "Results directory: $runRelativePath"
    Write-Host "Console output: $runRelativePath/verify-output.txt"
    Write-Host "TRX files: $trxCount; Cobertura files: $coverageCount"

    if (-not $verificationPassed) {
        exit 1
    }
}
finally {
    Pop-Location
}
