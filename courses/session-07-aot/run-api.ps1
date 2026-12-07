[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateSet('Jit', 'Aot')]
    [string] $Mode,
    [Parameter(Mandatory)]
    [ValidateSet('win-x64', 'win-arm64')]
    [string] $Runtime,
    [Parameter(Mandatory)]
    [ValidateRange(1024, 65535)]
    [int] $Port
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$listener = [System.Net.Sockets.TcpListener]::new(
    [System.Net.IPAddress]::Loopback, $Port)
try {
    $listener.Start()
}
catch [System.Net.Sockets.SocketException] {
    throw "Port $Port is unavailable. Stop the other listener or choose -Port."
}
finally {
    $listener.Stop()
}

$project = Join-Path $PSScriptRoot 'AotBenchmark\AotBenchmark.csproj'
$runId = '{0}-{1}' -f (Get-Date -Format 'yyyyMMdd-HHmmss'), [guid]::NewGuid().ToString('N').Substring(0, 8)
$runDir = Join-Path $PSScriptRoot "AotBenchmark\bin\benchmark\$runId"
$publishDir = Join-Path $runDir $Mode
$publishAot = if ($Mode -eq 'Aot') { 'true' } else { 'false' }
$url = "http://127.0.0.1:$Port/todos"

Write-Host "Publishing $Mode for $Runtime..."
& dotnet publish $project -c Release -r $Runtime --self-contained true `
    "-p:PublishAot=$publishAot" -o $publishDir
if ($LASTEXITCODE -ne 0) {
    throw "$Mode publish failed. Check the SDK and native compiler prerequisites."
}

$bytes = (Get-ChildItem -LiteralPath $publishDir -File -Recurse |
    Measure-Object -Property Length -Sum).Sum
Write-Host ("Published directory: {0:N2} MiB ({1})" -f ($bytes / 1MB), $publishDir)

$stdout = Join-Path $runDir 'server-stdout.log'
$stderr = Join-Path $runDir 'server-stderr.log'
$executable = Join-Path $publishDir 'AotBenchmark.exe'
$handler = [System.Net.Http.HttpClientHandler]::new()
$handler.UseProxy = $false
$client = [System.Net.Http.HttpClient]::new($handler)
$client.Timeout = [TimeSpan]::FromSeconds(2)
$client.DefaultRequestHeaders.ConnectionClose = $true
$process = $null
try {
    $timer = [System.Diagnostics.Stopwatch]::StartNew()
    $process = Start-Process -FilePath $executable `
        -ArgumentList @('--urls', "http://127.0.0.1:$Port") `
        -RedirectStandardOutput $stdout -RedirectStandardError $stderr -PassThru
    $ready = $false
    $lastError = ''
    while ($timer.Elapsed.TotalSeconds -lt 15 -and -not $process.HasExited) {
        try {
            $httpResponse = $client.GetAsync($url).GetAwaiter().GetResult()
        }
        catch {
            $failure = $_.Exception.GetBaseException()
            if ($failure -isnot [System.Net.Http.HttpRequestException] -and
                $failure -isnot [System.OperationCanceledException]) {
                throw
            }
            $lastError = $failure.Message
            Start-Sleep -Milliseconds 20
            continue
        }

        $elapsedMs = $timer.Elapsed.TotalMilliseconds
        $timer.Stop()
        try {
            $httpResponse.EnsureSuccessStatusCode() | Out-Null
            $body = $httpResponse.Content.ReadAsStringAsync().GetAwaiter().GetResult()
            $response = ConvertFrom-Json -InputObject $body
            if (@($response).Count -ne 3 -or $response[0].title -ne 'Prepare the demo') {
                throw "Unexpected API response from $url."
            }
        }
        finally {
            $httpResponse.Dispose()
        }
        $ready = $true
        break
    }

    if (-not $ready) {
        throw "$Mode did not become ready at $url. Last error: $lastError. See $stdout and $stderr."
    }

    Write-Host ("{0} startup: {1:N2} ms (process launch to first HTTP response)" -f $Mode, $elapsedMs)
    Write-Host "Ready: $url"
    Write-Host 'Run Bombardier in another terminal. Press Ctrl+C here to stop the server.'
    $process.WaitForExit()
    throw "$Mode server exited unexpectedly with code $($process.ExitCode). See $stdout and $stderr."
}
finally {
    $client.Dispose()
    if ($null -ne $process -and -not $process.HasExited) {
        Stop-Process -Id $process.Id
        $process.WaitForExit()
    }
    if ($null -ne $process) { $process.Dispose() }
}
