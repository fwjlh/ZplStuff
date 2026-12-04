$ErrorActionPreference = "Stop"
$baseAddress = "http://127.0.0.1:5080"
$application = Join-Path $PSScriptRoot "ZplStuff.Web.exe"

if (-not (Test-Path $application)) {
    throw "ZplStuff.Web.exe was not found beside this launcher. Run publish.ps1 first."
}

$portProbe = [System.Net.Sockets.TcpClient]::new()
try {
    $portProbe.Connect("127.0.0.1", 5080)
    throw "Port 5080 is already in use. Stop the existing service before starting another ZplStuff instance."
}
catch [System.Net.Sockets.SocketException] {
    # A refused connection confirms that the local port is available.
}
finally {
    $portProbe.Dispose()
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
            $response = Invoke-RestMethod -Uri "$baseAddress/health" -TimeoutSec 1
            if ($response.application -eq "ZplStuff" -and $response.status -eq "ok") {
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
