# Import generated shared assets into the Unity project (Windows).
# Source: ..\shared-new-assets  (generator + design.json committed there,
# generated binaries gitignored). Destination: ..\Assets\SharedNewAssets
# (gitignored - never commit the import). The game runs without this step;
# it only makes the shared assets visible in Unity's Project window.
#
# Usage:  powershell -ExecutionPolicy Bypass -File unity\import-shared-assets.ps1 [-Link]
#   -Link  create a directory symlink instead of copying (needs Developer
#          Mode or an elevated shell; falls back to copying if it fails).
param([switch]$Link)

$ErrorActionPreference = 'Stop'
$unityDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Split-Path -Parent $unityDir
$source   = Join-Path $repoRoot 'shared-new-assets'
$dest     = Join-Path $repoRoot 'Assets\SharedNewAssets'

if (-not (Test-Path $source)) {
    Write-Host "shared-new-assets not found at $source"
    Write-Host "Pull the latest repo (the generator + design.json live there),"
    Write-Host "run its generator if the binaries are missing, then re-run this."
    exit 1
}

if ($Link) {
    if (Test-Path $dest) { Remove-Item $dest -Recurse -Force }
    try {
        New-Item -ItemType SymbolicLink -Path $dest -Target $source | Out-Null
        Write-Host "Linked $dest -> $source"
        Write-Host "Open Unity and let it import Assets/SharedNewAssets."
        exit 0
    } catch {
        Write-Host "Symlink failed ($($_.Exception.Message)); copying instead."
    }
}

New-Item -ItemType Directory -Force -Path $dest | Out-Null
# Copy everything except VCS metadata; /MIR keeps the import in sync.
robocopy $source $dest /MIR /XD .git /NFL /NDL /NJH /NJS | Out-Null
if ($LASTEXITCODE -ge 8) { Write-Host "robocopy failed ($LASTEXITCODE)"; exit 1 }
Write-Host "Copied $source -> $dest"
Write-Host "Open Unity and let it import Assets/SharedNewAssets."
exit 0
