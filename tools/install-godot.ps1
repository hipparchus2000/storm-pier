<#
.SYNOPSIS
  Install Godot for Stormpier on Windows (PC primary, Android secondary).

.DESCRIPTION
  Idempotent: safe to re-run. Installs the pinned Godot version (default
  4.3, the version the Stormpier Godot slice was smoke-tested with) via
  winget at user scope where possible (no admin), then downloads the
  matching official export templates (.tpz) into
  %APPDATA%\Godot\export_templates\<version>.stable so Windows/Android
  export works. Templates must match the editor version exactly.

  Run from the repo root in PowerShell:
    powershell -ExecutionPolicy Bypass -File tools\install-godot.ps1

.PARAMETER Version
  Godot version to install (default 4.3). Templates are fetched for the
  same version. A newer 4.x will probably work but is untested here.

.PARAMETER SkipTemplates
  Skip the export-template download (playing in the editor needs none;
  exporting a Windows .exe or Android APK does).

.PARAMETER Yes
  Do not prompt for confirmation.

.PARAMETER Launch
  Open the Stormpier Godot project in the editor when finished.
#>
[CmdletBinding()]
param(
    [string]$Version = '4.3',
    [switch]$SkipTemplates,
    [switch]$Yes,
    [switch]$Launch
)

$ErrorActionPreference = 'Stop'
$PackageId = 'GodotEngine.GodotEngine'
$RepoRoot = Split-Path -Parent $PSScriptRoot
$ProjectFile = Join-Path $RepoRoot 'godot\project.godot'

function Confirm-Step([string]$Question) {
    if ($Yes) { return $true }
    $answer = Read-Host "$Question [y/N]"
    return ($answer -match '^(y|yes)$')
}

Write-Host ''
Write-Host 'Stormpier - Godot installer' -ForegroundColor Cyan
Write-Host "  Godot version : $Version (standard build, not .NET)"
Write-Host '  Method        : winget, user scope if possible (no admin)'
Write-Host "  Templates     : $(if ($SkipTemplates) { 'skipped' } else { 'matching official export templates' })"
Write-Host ''

# --- winget present? -------------------------------------------------------
$winget = Get-Command winget -ErrorAction SilentlyContinue
if (-not $winget) {
    Write-Host 'winget was not found. It ships with Windows 10 (recent) and Windows 11' -ForegroundColor Yellow
    Write-Host 'via the Microsoft Store "App Installer" package. Install/update that,'
    Write-Host "or download Godot $Version manually from https://godotengine.org/download"
    Write-Host 'then re-run this script for the export templates.'
    exit 1
}

# --- already installed? ----------------------------------------------------
$installed = & winget list --exact --id $PackageId --accept-source-agreements 2>$null | Out-String
$alreadyThere = ($installed -match [regex]::Escape($PackageId))

if ($alreadyThere -and $installed -match [regex]::Escape($Version)) {
    Write-Host "Godot $Version already installed - skipping editor install."
} elseif ($alreadyThere) {
    Write-Host 'A different Godot version is already installed:' -ForegroundColor Yellow
    Write-Host ($installed.Trim())
    if (Confirm-Step "Install pinned Godot $Version alongside/replacing it via winget?") {
        & winget install --exact --id $PackageId --version $Version --scope user `
            --accept-package-agreements --accept-source-agreements
        if ($LASTEXITCODE -ne 0) {
            Write-Host 'User-scope install failed; retrying without scope (may prompt for admin)...' -ForegroundColor Yellow
            & winget install --exact --id $PackageId --version $Version `
                --accept-package-agreements --accept-source-agreements
            if ($LASTEXITCODE -ne 0) { throw "winget install failed with exit code $LASTEXITCODE" }
        }
    } else {
        Write-Host 'Keeping existing Godot. Note: templates below are for ' -NoNewline
        Write-Host "$Version - they only work with a $Version editor."
    }
} else {
    if (-not (Confirm-Step "Install Godot $Version via winget now?")) {
        Write-Host 'Nothing installed. Re-run when ready.'
        exit 0
    }
    & winget install --exact --id $PackageId --version $Version --scope user `
        --accept-package-agreements --accept-source-agreements
    if ($LASTEXITCODE -ne 0) {
        Write-Host 'User-scope install failed; retrying without scope (may prompt for admin)...' -ForegroundColor Yellow
        & winget install --exact --id $PackageId --version $Version `
            --accept-package-agreements --accept-source-agreements
        if ($LASTEXITCODE -ne 0) { throw "winget install failed with exit code $LASTEXITCODE" }
    }
}

# --- locate the editor exe -------------------------------------------------
function Find-GodotExe {
    $cmd = Get-Command Godot -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $candidates = @(
        (Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Links\Godot.exe'),
        (Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Links\godot.exe')
    )
    foreach ($c in $candidates) { if (Test-Path $c) { return $c } }
    $pkgRoot = Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Packages'
    if (Test-Path $pkgRoot) {
        $hit = Get-ChildItem $pkgRoot -Recurse -Filter 'Godot*.exe' -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -notmatch 'console' } | Select-Object -First 1
        if ($hit) { return $hit.FullName }
    }
    return $null
}

$godotExe = Find-GodotExe
if ($godotExe) {
    Write-Host "Godot editor: $godotExe"
    try { & $godotExe --version } catch { Write-Host '(version check failed; editor may still be fine)' }
} else {
    Write-Host 'Could not locate Godot.exe automatically - check the Start menu for "Godot".' -ForegroundColor Yellow
}

# --- export templates ------------------------------------------------------
if (-not $SkipTemplates) {
    $templateDir = Join-Path $env:APPDATA "Godot\export_templates\$Version.stable"
    $versionFile = Join-Path $templateDir 'version.txt'
    if (Test-Path $versionFile) {
        Write-Host "Export templates $Version.stable already installed - skipping download."
    } elseif (Confirm-Step "Download official Godot $Version export templates (needed only to export .exe/APK)?") {
        $tpzName = "Godot_v$Version-stable_export_templates.tpz"
        $url = "https://github.com/godotengine/godot/releases/download/$Version-stable/$tpzName"
        $tmp = Join-Path $env:TEMP "stormpier-godot-$Version"
        New-Item -ItemType Directory -Force -Path $tmp | Out-Null
        $tpz = Join-Path $tmp $tpzName
        if ((Test-Path $tpz) -and ((Get-Item $tpz).Length -gt 0)) {
            Write-Host "Reusing already-downloaded $tpzName (idempotent resume)."
        } else {
            Write-Host "Downloading $url"
            [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
            Invoke-WebRequest -Uri $url -OutFile $tpz -UseBasicParsing
        }
        $extract = Join-Path $tmp 'extracted'
        if (Test-Path $extract) { Remove-Item $extract -Recurse -Force }
        # .tpz is a zip containing a templates\ folder, but Expand-Archive
        # only accepts the .zip extension, so copy it to a .zip name first.
        $zip = [IO.Path]::ChangeExtension($tpz, '.zip')
        Copy-Item $tpz $zip -Force
        Expand-Archive -Path $zip -DestinationPath $extract -Force
        $src = Join-Path $extract 'templates'
        if (-not (Test-Path $src)) { $src = $extract }
        New-Item -ItemType Directory -Force -Path $templateDir | Out-Null
        Copy-Item (Join-Path $src '*') $templateDir -Recurse -Force
        Write-Host "Export templates installed to $templateDir"
    } else {
        Write-Host 'Templates skipped. Later: Godot editor -> Editor -> Manage Export Templates -> Download and Install.'
    }
}

Write-Host ''
Write-Host 'Done. Next steps:' -ForegroundColor Green
Write-Host "  1. Open Godot, Import/Open: $ProjectFile"
Write-Host '  2. Press Play (F5), click DEPLOY. WASD/mouse, Esc releases mouse.'
Write-Host '  3. Windows export: Project -> Export -> Windows Desktop preset.'
Write-Host '     (If Godot asks for rcedit for the .exe icon, set it in'
Write-Host '      Editor Settings -> Export -> Windows, or ignore for a plain exe.)'
Write-Host '  4. Android export (secondary): also needs the Android SDK + a debug'
Write-Host '     keystore set in Editor Settings -> Export -> Android, then use the'
Write-Host '     Android preset. See godot\README.md.'

if ($Launch -and $godotExe -and (Test-Path $ProjectFile)) {
    Write-Host 'Launching Stormpier Godot project...'
    Start-Process $godotExe -ArgumentList @('--path', (Join-Path $RepoRoot 'godot'))
}
