# Builds dist\AppLinker.exe with the C# compiler that ships with Windows (.NET Framework 4.x).
# No Visual Studio or .NET SDK needed.
#   powershell -NoProfile -ExecutionPolicy Bypass -File build.ps1 [-OutDir <folder>]
# ASCII-only on purpose (PowerShell 5.1 -File encoding).

param([string]$OutDir = '')

$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $MyInvocation.MyCommand.Path

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'csc.exe (.NET Framework 4.x) not found.' }

$ico = Join-Path $Root 'assets\app.ico'
if (-not (Test-Path $ico)) { & (Join-Path $Root 'tools\make-icon.ps1') -OutFile $ico }
$manifest = Join-Path $Root 'assets\app.manifest'

$dist = if ($OutDir) { $OutDir } else { Join-Path $Root 'dist' }
New-Item -ItemType Directory -Force $dist | Out-Null
$out = Join-Path $dist 'AppLinker.exe'

$sources = Get-ChildItem (Join-Path $Root 'src') -Filter *.cs | Sort-Object Name | ForEach-Object { $_.FullName }

$cscArgs = @(
    '/nologo', '/target:winexe', '/platform:anycpu', '/optimize+', '/codepage:65001',
    '/warn:4', '/warnaserror+',
    "/win32icon:$ico", "/win32manifest:$manifest", "/resource:$ico,AppLinker.app.ico",
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll', '/r:System.Web.Extensions.dll',
    "/out:$out"
) + $sources

& $csc @cscArgs
if ($LASTEXITCODE -ne 0) { throw "build failed (exit $LASTEXITCODE)" }
Write-Host "built: $out ($([Math]::Round((Get-Item $out).Length / 1KB)) KB)"
