<#
.SYNOPSIS
    Builds (if needed), backs up HKCU Run, registers autostart, and launches PiggyBar.
#>
[CmdletBinding()]
param(
    [switch]$NoAutostart,
    [switch]$Rebuild,
    [switch]$NoLaunch
)

$ErrorActionPreference = 'Stop'
$exePath = Join-Path $PSScriptRoot "PiggyBar.exe"
$ts = Get-Date -Format "yyyyMMdd_HHmmss"
$backupDir = Join-Path $PSScriptRoot ("backups\Install_" + $ts)

if ($Rebuild -or -not (Test-Path $exePath)) {
    Write-Host "[*] Building PiggyBar.exe using built-in Windows .NET compiler..." -ForegroundColor Cyan
    & (Join-Path $PSScriptRoot "Build-PiggyBar.ps1")
}

if (-not (Test-Path $exePath)) {
    throw "PiggyBar.exe not found at $exePath"
}

Write-Host "[*] Stopping any running PiggyBar instance..." -ForegroundColor Cyan
& $exePath --quit 2>$null
Start-Sleep -Milliseconds 350
Get-Process -Name "PiggyBar" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 200

New-Item -ItemType Directory -Path $backupDir -Force | Out-Null
& reg.exe export "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" (Join-Path $backupDir "HKCU_Run_backup.reg") /y | Out-Null
if (Test-Path "HKCU:\Software\PiggyBar") {
    & reg.exe export "HKCU\Software\PiggyBar" (Join-Path $backupDir "HKCU_PiggyBar_backup.reg") /y | Out-Null
}
Write-Host ("[+] Registry backup saved to: " + $backupDir) -ForegroundColor Green

if (-not $NoAutostart) {
    Set-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run" -Name "PiggyBar" -Value ("`"" + $exePath + "`"") -Type String
    Write-Host "[+] Registered HKCU autostart." -ForegroundColor Green
}

if (-not $NoLaunch) {
    Start-Process -FilePath $exePath -WorkingDirectory $PSScriptRoot
    Start-Sleep -Milliseconds 1200
    $proc = Get-Process -Name "PiggyBar" -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($proc) {
        Write-Host ("[+] PiggyBar is running (PID={0}, RAM={1} MB)." -f $proc.Id, [math]::Round($proc.WorkingSet64 / 1MB, 1)) -ForegroundColor Green
    }
}
