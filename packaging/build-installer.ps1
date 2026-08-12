#Requires -Version 7.0
<#
Builds the EmoticonBinder installer end to end:
  1. dotnet publish (self-contained, single-file, win-x64) into packaging\publish
  2. ISCC.exe (Inno Setup Compiler) packages that folder into packaging\output\EmoticonBinder-Setup-<version>.exe

Version is read from EmoticonBinder.App.csproj's <Version> so the csproj stays
the single source of truth — nothing to keep in sync by hand.
#>

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$packagingDir = $PSScriptRoot
$csprojPath = Join-Path $repoRoot 'src\EmoticonBinder.App\EmoticonBinder.App.csproj'
$publishDir = Join-Path $packagingDir 'publish'
$issPath = Join-Path $packagingDir 'EmoticonBinder.iss'

if (-not (Test-Path $csprojPath)) {
    throw "Could not find $csprojPath"
}

[xml]$csproj = Get-Content $csprojPath
$version = $csproj.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
if (-not $version) {
    throw "No <Version> found in $csprojPath"
}
Write-Host "Building EmoticonBinder $version..." -ForegroundColor Cyan

if (Test-Path $publishDir) {
    Remove-Item $publishDir -Recurse -Force
}

dotnet publish $csprojPath -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o $publishDir
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

$isccCommand = Get-Command 'ISCC.exe' -ErrorAction SilentlyContinue
if ($isccCommand) {
    $isccPath = $isccCommand.Source
}
else {
    $candidates = @(
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 7\ISCC.exe",
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
    )
    $isccPath = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $isccPath) {
        throw "ISCC.exe (Inno Setup Compiler) not found on PATH or in common install locations. Install Inno Setup from https://jrsoftware.org/isinfo.php."
    }
}

Write-Host "Using $isccPath" -ForegroundColor DarkGray

& $isccPath "/DMyAppVersion=$version" $issPath
if ($LASTEXITCODE -ne 0) {
    throw "ISCC.exe failed with exit code $LASTEXITCODE"
}

$outputExe = Join-Path $packagingDir "output\EmoticonBinder-Setup-$version.exe"
Write-Host "Installer built: $outputExe" -ForegroundColor Green
