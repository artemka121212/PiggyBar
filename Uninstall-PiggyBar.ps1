<#
.SYNOPSIS
    Stops PiggyBar and removes its HKCU Run autostart entry (100% reversible).
#>
[CmdletBinding()]
param(
    [switch]$RemoveSettings
)

$ErrorActionPreference = 'Stop'
$exePath = Join-Path $PSScriptRoot "PiggyBar.exe"
$ts = Get-Date -Format "yyyyMMdd_HHmmss"
$backupDir = Join-Path $PSScriptRoot ("backups\Uninstall_" + $ts)
New-Item -ItemType Directory -Path $backupDir -Force | Out-Null

& reg.exe export "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" (Join-Path $backupDir "HKCU_Run_before_uninstall.reg") /y | Out-Null

Write-Host "[-] Stopping PiggyBar..." -ForegroundColor Cyan
if (Test-Path $exePath) {
    & $exePath --quit 2>$null
    Start-Sleep -Milliseconds 350
}
Get-Process -Name "PiggyBar" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue

$runPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
if ($null -ne (Get-ItemProperty -Path $runPath -Name "PiggyBar" -ErrorAction SilentlyContinue)) {
    Remove-ItemProperty -Path $runPath -Name "PiggyBar" -Force
    Write-Host "[+] Removed HKCU autostart entry." -ForegroundColor Green
}

if ($RemoveSettings -and (Test-Path "HKCU:\Software\PiggyBar")) {
    & reg.exe export "HKCU\Software\PiggyBar" (Join-Path $backupDir "HKCU_PiggyBar_settings.reg") /y | Out-Null
    Remove-Item -Path "HKCU:\Software\PiggyBar" -Recurse -Force
    Write-Host "[+] Removed HKCU\Software\PiggyBar settings." -ForegroundColor Green
}

Write-Host ("[+] Uninstall complete. Backup saved to: " + $backupDir) -ForegroundColor Green
