<#
.SYNOPSIS
    Starts the API and the web client for local development.

.DESCRIPTION
    Checks the prerequisites, installs frontend dependencies on first run, starts
    both servers, waits until the API answers, and opens the browser. Ctrl+C stops
    both. Requires a reachable PostgreSQL; use `docker compose up -d postgres_db`
    or a local install.

.EXAMPLE
    .\start.ps1
    .\start.ps1 -ApiPort 8081 -WebPort 5174
    .\start.ps1 -NoBrowser
#>
[CmdletBinding()]
param(
    [int]$ApiPort = 8080,
    [int]$WebPort = 5173,
    [string]$DbHost = 'localhost',
    [int]$DbPort = 5432,
    [ValidateSet('Development', 'Production')]
    [string]$Environment = 'Development',
    [switch]$NoBrowser
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$processes = @()

function Write-Step($message) { Write-Host "==> $message" -ForegroundColor Cyan }
function Write-Warn($message) { Write-Host "  ! $message" -ForegroundColor Yellow }
function Write-Fail($message) { Write-Host "  x $message" -ForegroundColor Red }

function Test-Command($name) {
    return $null -ne (Get-Command $name -ErrorAction SilentlyContinue)
}

function Test-Port($portNumber) {
    $listener = Get-NetTCPConnection -State Listen -LocalPort $portNumber -ErrorAction SilentlyContinue
    return $null -ne $listener
}

function Test-Database {
    $client = New-Object System.Net.Sockets.TcpClient
    try {
        $connect = $client.BeginConnect($DbHost, $DbPort, $null, $null)
        if (-not $connect.AsyncWaitHandle.WaitOne(2000, $false)) { return $false }
        $client.EndConnect($connect)
        return $true
    } catch {
        return $false
    } finally {
        $client.Close()
    }
}

# Killing the launcher is not enough: `dotnet run` and `npm run dev` both spawn the
# real server as a child, which would keep holding the port. /T takes the tree.
function Stop-Tree($process) {
    if ($null -eq $process -or $process.HasExited) { return }
    & taskkill.exe /PID $process.Id /T /F 2>&1 | Out-Null
}

try {
    Write-Step 'Checking prerequisites'

    $missing = @()
    foreach ($tool in 'dotnet', 'node', 'npm') {
        if (-not (Test-Command $tool)) { $missing += $tool }
    }

    if ($missing.Count -gt 0) {
        Write-Fail "Not found on PATH: $($missing -join ', ')"
        Write-Host '    Install .NET SDK 8 (https://dot.net) and Node.js 18+ (https://nodejs.org).'
        exit 1
    }

    foreach ($busy in @(@{ Port = $ApiPort; Name = 'API' }, @{ Port = $WebPort; Name = 'web client' })) {
        if (Test-Port $busy.Port) {
            Write-Fail "Port $($busy.Port) is already in use, so the $($busy.Name) cannot start."
            Write-Host "    Stop whatever is listening, or pass a different port: .\start.ps1 -ApiPort 8081 -WebPort 5174"
            exit 1
        }
    }

    if (-not (Test-Database)) {
        Write-Fail "No PostgreSQL answering on ${DbHost}:${DbPort}."
        Write-Host '    Start one with:  docker compose up -d postgres_db'
        Write-Host '    Or point the script at another host:  .\start.ps1 -DbHost 192.168.1.10'
        exit 1
    }

    Write-Host "    dotnet $(dotnet --version), node $(node --version), PostgreSQL reachable"

    if (-not (Test-Path (Join-Path $root 'frontend\node_modules'))) {
        Write-Step 'Installing frontend dependencies (first run only)'
        Push-Location (Join-Path $root 'frontend')
        try { & npm install } finally { Pop-Location }
        if ($LASTEXITCODE -ne 0) { Write-Fail 'npm install failed.'; exit 1 }
    }

    Write-Step "Starting API on http://localhost:$ApiPort"
    $api = Start-Process -FilePath 'dotnet' -PassThru -NoNewWindow -WorkingDirectory $root -ArgumentList @(
        'run', '--project', 'backend/TaskPlanner.Api', '--',
        '--urls', "http://localhost:$ApiPort",
        '--environment', $Environment
    )
    $processes += $api

    # First run compiles, so allow a generous window before giving up.
    $ready = $false
    foreach ($attempt in 1..60) {
        if ($api.HasExited) { break }
        try {
            Invoke-RestMethod -Uri "http://localhost:$ApiPort/health" -TimeoutSec 2 | Out-Null
            $ready = $true
            break
        } catch {
            Start-Sleep -Seconds 1
        }
    }

    if (-not $ready) {
        Write-Fail 'The API did not become healthy. Its output is above.'
        exit 1
    }

    Write-Host "    API healthy, migrations applied"

    Write-Step "Starting web client on http://localhost:$WebPort"
    # Tells the Vite proxy where the API actually is when a custom port was chosen.
    $env:VITE_API_PROXY_TARGET = "http://localhost:$ApiPort"
    $web = Start-Process -FilePath 'npm.cmd' -PassThru -NoNewWindow -WorkingDirectory (Join-Path $root 'frontend') -ArgumentList @(
        'run', 'dev', '--', '--port', "$WebPort", '--strictPort'
    )
    $processes += $web

    Write-Host ''
    Write-Host "  App       http://localhost:$WebPort" -ForegroundColor Green
    Write-Host "  API       http://localhost:$ApiPort/api"
    if ($Environment -eq 'Development') {
        Write-Host "  Swagger   http://localhost:$ApiPort/swagger"
    }
    Write-Host ''
    Write-Host '  Press Ctrl+C to stop both.' -ForegroundColor DarkGray
    Write-Host ''

    if (-not $NoBrowser) {
        Start-Process "http://localhost:$WebPort" | Out-Null
    }

    # Return as soon as either side dies, so one crash does not leave a half-running stack.
    while ($true) {
        if ($api.HasExited) { Write-Warn 'The API exited.'; break }
        if ($web.HasExited) { Write-Warn 'The web client exited.'; break }
        Start-Sleep -Milliseconds 500
    }
} finally {
    Write-Host ''
    Write-Step 'Stopping'
    foreach ($process in $processes) { Stop-Tree $process }
}
