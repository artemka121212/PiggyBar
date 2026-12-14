@echo off
cd /d "%~dp0"
if not exist "%~dp0PiggyBar.exe" (
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build-PiggyBar.ps1"
)
start "" "%~dp0PiggyBar.exe"
