$ErrorActionPreference = "Stop"
$baseAddress = "http://127.0.0.1:5080"
$application = Join-Path $PSScriptRoot "ZplStuff.Web.exe"

if (-not (Test-Path $application)) {
    throw "ZplStuff.Web.exe was not found beside this launcher. Run publish.ps1 first."
}

$previousUrls = $env:ASPNETCORE_URLS
$env:ASPNETCORE_URLS = $baseAddress
$process = $null

try {
    $process = Start-Process -FilePath $application -WorkingDirectory $PSScriptRoot -PassThru
    $ready = $false

    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        if ($process.HasExited) {
            throw "ZplStuff stopped before its local web server became ready."
        }

        try {
            $response = Invoke-WebRequest -Uri "$baseAddress/health" -TimeoutSec 1 -UseBasicParsing
            if ($response.StatusCode -eq 200) {
                $ready = $true
                break
            }
        }
        catch {
            Start-Sleep -Seconds 1
        }
    }

    if (-not $ready) {
        throw "ZplStuff did not become ready within 30 seconds."
    }

    Start-Process $baseAddress
    Write-Host "ZplStuff is running at $baseAddress. Close this window to stop waiting; close the app process to stop the server."
    Wait-Process -Id $process.Id
}
finally {
    if ($null -ne $process -and -not $process.HasExited) {
        Stop-Process -Id $process.Id -ErrorAction SilentlyContinue
    }

    $env:ASPNETCORE_URLS = $previousUrls
}
