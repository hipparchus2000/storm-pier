<#
.SYNOPSIS
  Install Unity for Stormpier on Windows (PC primary, Android secondary).

.DESCRIPTION
  Idempotent: safe to re-run. Installs Unity Hub via winget (user scope
  where possible; Hub may still ask for admin), then uses the Hub CLI
  headless mode to install the exact editor the project pins
  (2022.3.62f1) with Windows Build Support (IL2CPP) and Android Build
  Support including its SDK/NDK/OpenJDK child modules. No iOS module.

  If the Hub CLI path fails (newer Hub versions, sign-in needed), the
  script opens Unity Hub and prints the exact manual ticks instead.

  You will need a free Unity account sign-in and licence activation in
  Hub - that part cannot be scripted.

  Run from the repo root in PowerShell:
    powershell -ExecutionPolicy Bypass -File tools\install-unity.ps1

.PARAMETER EditorVersion
  Unity editor version (default 2022.3.62f1, pinned by the project).

.PARAMETER Changeset
  Changeset hash for that editor (default d91830b65d9b), needed because
  2022.3.62f1 is an archive release, not in Hub's current list.

.PARAMETER SkipAndroid
  Install only Windows IL2CPP support (skip Android SDK/NDK/OpenJDK).

.PARAMETER Yes
  Do not prompt for confirmation.

.PARAMETER LaunchHub
  Open Unity Hub when finished.
#>
[CmdletBinding()]
param(
    [string]$EditorVersion = '2022.3.62f1',
    [string]$Changeset = 'd91830b65d9b',
    [switch]$SkipAndroid,
    [switch]$Yes,
    [switch]$LaunchHub
)

$ErrorActionPreference = 'Stop'
$PackageId = 'Unity.UnityHub'
$RepoRoot = Split-Path -Parent $PSScriptRoot

$modules = @('windows-il2cpp')
if (-not $SkipAndroid) { $modules += 'android' }

function Confirm-Step([string]$Question) {
    if ($Yes) { return $true }
    $answer = Read-Host "$Question [y/N]"
    return ($answer -match '^(y|yes)$')
}

function Find-UnityHub {
    $candidates = @(
        (Join-Path $env:ProgramFiles 'Unity Hub\Unity Hub.exe'),
        (Join-Path ${env:ProgramFiles(x86)} 'Unity Hub\Unity Hub.exe'),
        (Join-Path $env:LOCALAPPDATA 'Programs\Unity Hub\Unity Hub.exe')
    )
    foreach ($c in $candidates) { if ($c -and (Test-Path $c)) { return $c } }
    $cmd = Get-Command 'Unity Hub' -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    return $null
}

function Find-EditorExe {
    $candidates = @(
        (Join-Path $env:ProgramFiles "Unity\Hub\Editor\$EditorVersion\Editor\Unity.exe"),
        (Join-Path $env:LOCALAPPDATA "Unity\Hub\Editor\$EditorVersion\Editor\Unity.exe"),
        (Join-Path $env:USERPROFILE "Unity\Hub\Editor\$EditorVersion\Editor\Unity.exe")
    )
    foreach ($c in $candidates) { if (Test-Path $c) { return $c } }
    return $null
}

function Show-ManualSteps([string]$HubExe) {
    Write-Host ''
    Write-Host 'Manual finish in Unity Hub:' -ForegroundColor Yellow
    Write-Host '  1. Sign in (free Unity account) and activate a Personal licence'
    Write-Host '     if Hub asks (Settings -> Licenses).'
    Write-Host "  2. Installs -> Install Editor -> Archive -> $EditorVersion"
    Write-Host '     (or open this link in a browser, it hands off to Hub:'
    Write-Host "      unityhub://$EditorVersion/$Changeset )"
    Write-Host '  3. Tick modules:'
    Write-Host '       [x] Windows Build Support (IL2CPP)   <- PC, primary'
    if (-not $SkipAndroid) {
        Write-Host '       [x] Android Build Support            <- secondary'
        Write-Host '           [x] Android SDK & NDK Tools'
        Write-Host '           [x] OpenJDK'
    }
    Write-Host '     No iOS module - iOS is not a target.'
    if ($HubExe) {
        if (Confirm-Step 'Open Unity Hub now?') { Start-Process $HubExe }
    }
}

Write-Host ''
Write-Host 'Stormpier - Unity installer' -ForegroundColor Cyan
Write-Host "  Editor  : $EditorVersion (changeset $Changeset)"
Write-Host "  Modules : $($modules -join ', ')$(if (-not $SkipAndroid) { ' + Android child modules (SDK/NDK/OpenJDK)' })"
Write-Host '  Method  : winget for Hub, then Hub CLI headless for editor+modules'
Write-Host '  Note    : editor + modules are a large download (tens of GB with'
Write-Host '            Android). Hub sign-in/licence is manual.'
Write-Host ''

# --- winget present? -------------------------------------------------------
if (-not (Get-Command winget -ErrorAction SilentlyContinue)) {
    Write-Host 'winget was not found. Install/update "App Installer" from the' -ForegroundColor Yellow
    Write-Host 'Microsoft Store, or download Unity Hub from https://unity.com/download'
    Write-Host 'then re-run this script.'
    exit 1
}

# --- Unity Hub -------------------------------------------------------------
$hubExe = Find-UnityHub
if ($hubExe) {
    Write-Host "Unity Hub already installed: $hubExe"
} else {
    if (-not (Confirm-Step 'Install Unity Hub via winget now?')) {
        Write-Host 'Nothing installed. Re-run when ready.'
        exit 0
    }
    & winget install --exact --id $PackageId --scope user `
        --accept-package-agreements --accept-source-agreements
    if ($LASTEXITCODE -ne 0) {
        Write-Host 'User-scope install failed; retrying without scope (may prompt for admin)...' -ForegroundColor Yellow
        & winget install --exact --id $PackageId `
            --accept-package-agreements --accept-source-agreements
        if ($LASTEXITCODE -ne 0) { throw "winget install failed with exit code $LASTEXITCODE" }
    }
    $hubExe = Find-UnityHub
    if (-not $hubExe) {
        Write-Host 'Hub installed but Unity Hub.exe not found in the usual places.' -ForegroundColor Yellow
        Write-Host 'Open Unity Hub from the Start menu once, then re-run this script.'
        exit 1
    }
    Write-Host "Unity Hub: $hubExe"
}

# --- editor + modules via Hub CLI ------------------------------------------
$editorExe = Find-EditorExe
$moduleArgs = @()
foreach ($m in $modules) { $moduleArgs += @('-m', $m) }
if (-not $SkipAndroid) { $moduleArgs += '--cm' }  # child modules: SDK/NDK/OpenJDK

$cliWorked = $false
if ($editorExe) {
    Write-Host "Unity editor $EditorVersion already installed: $editorExe"
    if (Confirm-Step 'Add/verify modules (Windows IL2CPP + Android) via Hub CLI?') {
        Write-Host 'Running Hub CLI install-modules (this can take a while)...'
        & $hubExe -- --headless install-modules --version $EditorVersion @moduleArgs
        $cliWorked = ($LASTEXITCODE -eq 0)
        if (-not $cliWorked) {
            Write-Host "Hub CLI install-modules exited $LASTEXITCODE." -ForegroundColor Yellow
        }
    } else {
        $cliWorked = $true  # user chose to skip; editor is present
    }
} else {
    if (-not (Confirm-Step "Install Unity editor $EditorVersion + modules via Hub CLI now?")) {
        Show-ManualSteps $hubExe
        exit 0
    }
    Write-Host 'Running Hub CLI install (large download, this can take a long while)...'
    & $hubExe -- --headless install --version $EditorVersion --changeset $Changeset @moduleArgs
    $cliWorked = ($LASTEXITCODE -eq 0)
    if (-not $cliWorked) {
        Write-Host "Hub CLI install exited $LASTEXITCODE." -ForegroundColor Yellow
        Write-Host 'Common causes: Hub not signed in / no licence yet, or a newer'
        Write-Host 'Hub version without the headless CLI.'
    }
    $editorExe = Find-EditorExe
}

if (-not $cliWorked -or -not $editorExe) {
    Show-ManualSteps $hubExe
    Write-Host ''
    Write-Host 'Re-run this script afterwards - it is idempotent and will verify.'
    exit 1
}

Write-Host ''
Write-Host 'Done. Next steps:' -ForegroundColor Green
Write-Host "  1. Unity Hub -> Projects -> Add -> select the repo root: $RepoRoot"
Write-Host "     (the folder containing Assets\). Open with $EditorVersion."
Write-Host '     First import takes a few minutes; sign in / licence if asked.'
Write-Host '  2. Menu: Stormpier -> Build Everything (scene + prefabs + materials)'
Write-Host '  3. Open Assets\Scenes\Main.unity, press Play. Enter or a mode'
Write-Host '     button deploys. M mutes.'
Write-Host '  4. Windows build: Stormpier -> Build Windows 64 (Steam depot)'
Write-Host '     -> Build\Windows64\Stormpier.exe'
if (-not $SkipAndroid) {
    Write-Host '  5. Android build (secondary): Stormpier -> Build Android APK'
    Write-Host '     -> Build\Android\Stormpier.apk'
}
Write-Host '  Honest state: this Unity project has not been compiled in a real'
Write-Host '  editor yet - first open may surface small API nits in the Console.'

if ($LaunchHub) { Start-Process $hubExe }
