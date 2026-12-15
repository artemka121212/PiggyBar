<#
.SYNOPSIS
    Builds PiggyBar.exe using the built-in .NET Framework C# compiler (no SDK required).
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc"
}

$srcDir = Join-Path $PSScriptRoot "src"
$outExe = Join-Path $PSScriptRoot "PiggyBar.exe"
$sources = Get-ChildItem -Path $srcDir -Filter "*.cs" | Sort-Object Name | ForEach-Object { $_.FullName }

if (-not $sources -or $sources.Count -eq 0) {
    throw "No .cs files found in $srcDir"
}

# Stop running PiggyBar before overwriting executable
if (Test-Path $outExe) {
    & $outExe --quit 2>$null
    Start-Sleep -Milliseconds 350
}
Get-Process -Name "PiggyBar" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 200

$manifest = Join-Path $PSScriptRoot "res\app.manifest"
$argsList = @(
    "/nologo",
    "/codepage:65001",
    "/target:winexe",
    "/optimize+",
    "/platform:x64",
    "/win32manifest:$manifest",
    "/out:$outExe",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.IO.Compression.FileSystem.dll",
    "/r:System.Management.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Web.Extensions.dll"
) + $sources

Write-Host "[*] Compiling PiggyBar.exe..." -ForegroundColor Cyan
& $csc $argsList
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

$fi = Get-Item $outExe
Write-Host ("[+] Built {0} ({1} KB)" -f $fi.FullName, [math]::Round($fi.Length / 1KB, 1)) -ForegroundColor Green
