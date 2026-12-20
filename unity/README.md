# Unity project location — read this first

The Unity project is at the **repo root**, not in this folder:

```
<repo root>/            <- open THIS folder in Unity Hub
  Assets/               <- Unity assets and C# scripts
  Packages/             <- Unity package manifest
  ProjectSettings/      <- Unity 2022.3.62f1 project settings
  UNITY-README.md       <- install / open / run / build instructions
  unity/                <- this folder: notes + import scripts only
  shared-new-assets/    <- shared asset generator + design.json (sibling work)
  playable/             <- WebGL single-file builds (reference)
  godot/                <- Godot build (sibling work, if present)
```

## Why it stays at the root
- The project was created at the root and Jeff's PC already opens it from
  there; moving it would break that path and his Unity Hub entry.
- Our snapshot push cannot delete old paths, so a move would leave a stale
  duplicate project behind and split the history.
- So: **do not move `Assets/`, `Packages/` or `ProjectSettings/` into
  `unity/`** (or anywhere else). This folder only holds documentation and
  the shared-assets import scripts.

## Targets
- **Windows PC — primary.** Performance and mouse/keyboard controls are
  tuned for a modest laptop first.
- **Android — secondary.** Touch input, HUD scaling and export settings
  are in place; the APK build is `Stormpier ▸ Build Android APK`.
- **iOS — not a target.** No iOS module, settings or testing.

## Shared assets import
Generated shared assets live in `../shared-new-assets` (relative to this
folder): the generator and `design.json` are committed there, generated
binaries are gitignored. To use them in Unity, copy or link them into
`Assets/SharedNewAssets/` (also gitignored — never commit the import):

- Windows: `powershell -ExecutionPolicy Bypass -File unity\import-shared-assets.ps1`
  (`-Link` symlinks instead of copying; needs Developer Mode or admin,
  falls back to copying automatically.)
- Linux/macOS: `sh unity/import-shared-assets.sh` (`--link` to symlink).

Full install/open/run/build steps: see `../UNITY-README.md`.
