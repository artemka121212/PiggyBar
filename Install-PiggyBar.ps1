<#
.SYNOPSIS
    Install, register HKCU autostart (with pre-change backup), and launch PiggyBar.
#>
[CmdletBinding()]
param(
    [switch]$NoAutostart,
    [switch]$Rebuild
)

$ErrorActionPreference = 'Stop'

$exePath = Join-Path $PSScriptRoot "PiggyBar.exe"
$parentDir = Split-Path $PSScriptRoot -Parent
$ts = Get-Date -Format "yyyyMMdd_HHmmss"
if ((Split-Path $parentDir -Leaf) -eq "tools") {
    $repoRoot = Split-Path $parentDir -Parent
    if ((Split-Path $repoRoot -Leaf) -eq "scripts") {
        $repoRoot = Split-Path $repoRoot -Parent
    }
    $backupDir = Join-Path $repoRoot ("backups\PiggyBar_" + $ts)
    $logDir = Join-Path $repoRoot "logs"
} else {
    $backupDir = Join-Path $PSScriptRoot ("backups\PiggyBar_" + $ts)
    $logDir = Join-Path $PSScriptRoot "logs"
}
$logPath = Join-Path $logDir ("piggybar_install_" + $ts + ".log")

if (-not (Test-Path $logDir)) { New-Item -ItemType Directory -Path $logDir -Force | Out-Null }

function Write-Log {
    param([string]$Msg)
    $line = "[{0}] {1}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"), $Msg
    Add-Content -Path $logPath -Value $line -Encoding ASCII
    Write-Host $Msg
}

if ($Rebuild -or -not (Test-Path $exePath)) {
    Write-Log "Building PiggyBar.exe..."
    & (Join-Path $PSScriptRoot "Build-PiggyBar.ps1")
}

if (-not (Test-Path $exePath)) {
    throw "PiggyBar.exe not found at $exePath"
}

# 1. Stop any running instance cleanly
Write-Log "Stopping any existing PiggyBar instance..."
& $exePath --quit 2>$null
Start-Sleep -Milliseconds 350
Get-Process -Name "PiggyBar" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 200

# 2. Pre-change registry backup
if (-not (Test-Path $backupDir)) { New-Item -ItemType Directory -Path $backupDir -Force | Out-Null }
$runBackup = Join-Path $backupDir "HKCU_Run_before_PiggyBar.reg"
& reg.exe export "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" $runBackup /y | Out-Null
if (Test-Path "HKCU:\Software\PiggyBar") {
    $cfgBackup = Join-Path $backupDir "HKCU_PiggyBar_settings.reg"
    & reg.exe export "HKCU\Software\PiggyBar" $cfgBackup /y | Out-Null
}
Write-Log ("Registry backup saved to: " + $backupDir)

# 3. Register HKCU Run autostart unless -NoAutostart
$runRegPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
if (-not $NoAutostart) {
    Set-ItemProperty -Path $runRegPath -Name "PiggyBar" -Value ("`"" + $exePath + "`"") -Type String
    Write-Log "Autostart registered under HKCU\Software\Microsoft\Windows\CurrentVersion\Run\PiggyBar"
}

# 4. Launch detached via explorer.exe so it runs on interactive desktop and outlives the shell
Start-Process -FilePath "explorer.exe" -ArgumentList ("`"" + $exePath + "`"")

Start-Sleep -Milliseconds 1800
$proc = Get-Process -Name "PiggyBar" -ErrorAction SilentlyContinue | Select-Object -First 1
if ($proc) {
    $memMB = [math]::Round($proc.WorkingSet64 / 1MB, 1)
    Write-Log ("[+] PiggyBar running (PID={0}, RAM={1} MB)" -f $proc.Id, $memMB)
} else {
    throw "PiggyBar process did not start."
}
