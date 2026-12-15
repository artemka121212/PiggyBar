<#
.SYNOPSIS
    Stops PiggyBar and removes its HKCU Run autostart entry (full rollback).
#>
[CmdletBinding()]
param(
    [switch]$RemoveSettings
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
    $backupDir = Join-Path $repoRoot ("backups\PiggyBar_Uninstall_" + $ts)
} else {
    $backupDir = Join-Path $PSScriptRoot ("backups\PiggyBar_Uninstall_" + $ts)
}

if (-not (Test-Path $backupDir)) { New-Item -ItemType Directory -Path $backupDir -Force | Out-Null }
& reg.exe export "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" (Join-Path $backupDir "HKCU_Run_before_uninstall.reg") /y | Out-Null

Write-Host "[-] Stopping PiggyBar..." -ForegroundColor Cyan
if (Test-Path $exePath) {
    & $exePath --quit 2>$null
    Start-Sleep -Milliseconds 350
}
Get-Process -Name "PiggyBar" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue

$runRegPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
if ($null -ne (Get-ItemProperty -Path $runRegPath -Name "PiggyBar" -ErrorAction SilentlyContinue)) {
    Remove-ItemProperty -Path $runRegPath -Name "PiggyBar" -Force
    Write-Host "[+] Removed HKCU\...\Run\PiggyBar autostart entry." -ForegroundColor Green
}

if ($RemoveSettings -and (Test-Path "HKCU:\Software\PiggyBar")) {
    & reg.exe export "HKCU\Software\PiggyBar" (Join-Path $backupDir "HKCU_PiggyBar_settings.reg") /y | Out-Null
    Remove-Item -Path "HKCU:\Software\PiggyBar" -Recurse -Force
    Write-Host "[+] Removed HKCU\Software\PiggyBar settings." -ForegroundColor Green
}

Write-Host ("[+] PiggyBar rollback complete. Backup: " + $backupDir) -ForegroundColor Green
