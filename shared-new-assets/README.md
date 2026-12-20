# Stormpier shared new assets (Godot + Unity)

One source of truth, no duplicated binaries in the repo. Everything here is
**new**: generated from scratch by `generate_assets.py` (Python 3 standard
library only, deterministic). Nothing is copied from the HTML builds.

| File | What it is |
|---|---|
| `design.json` | Palette + balance (player, weapons, enemy, waves, vehicles, subway). **Edit balance/colours here only.** |
| `generate_assets.py` | Generates all models/textures/sounds into `generated/` (gitignored). |
| `generated/models/*.obj/.mtl` | car, tank, heli, train, crate, lighthouse, enemy |
| `generated/textures/*.png` | concrete, pier_wood, brick, metal, water, hazard (256×256) |
| `generated/audio/*.wav` | fanfare, sting, shot, explosion, death_cry (22.05 kHz mono) |
| `generated/manifest.json` | File sizes, sha256, triangle counts |

## Generate

```sh
python3 shared-new-assets/generate_assets.py          # from repo root
python3 shared-new-assets/generate_assets.py --check  # same + verify set
```

Conventions: metres, Y-up, pivot at ground centre, model front faces **−Z**
(Godot forward). Unity forward is +Z, so rotate imported models 180° about Y
(or bake it into the prefab). Textures are sRGB colour maps; tile them.

## Godot (../godot)

The Godot slice is fully playable **without** these files — it builds its
world procedurally from the same palette/balance values and synthesises
fallback audio. To use the shared files in Godot, link (don't copy) them in:

```sh
# Linux/macOS, from repo root:
ln -s ../../shared-new-assets/generated godot/assets/generated
ln -s ../shared-new-assets/design.json godot/design.json
```

```powershell
# Windows (Developer Mode or admin), from repo root:
New-Item -ItemType Junction -Path godot\assets\generated -Target shared-new-assets\generated
New-Item -ItemType SymbolicLink -Path godot\design.json -Target ..\shared-new-assets\design.json
```

`godot/.gitignore` already ignores `assets/generated/` and `design.json`, so
the link never becomes a second committed copy. Godot imports the OBJ/PNG/WAV
on first editor open; the game also reads `../shared-new-assets/design.json`
directly when run from the repo, so balance edits apply without relinking.
For an exported build, keep the junction in place while exporting so the
files are packed into the `.pck`/APK.

## Unity (../Assets)

Link the same generated folder into the Unity project instead of copying:

```powershell
# Windows, from repo root:
New-Item -ItemType Junction -Path Assets\StormpierShared -Target shared-new-assets\generated
```

```sh
# Linux/macOS, from repo root:
ln -s ../shared-new-assets/generated Assets/StormpierShared
```

Add `Assets/StormpierShared` (and its `.meta`) to `.gitignore` when the Unity
slice adopts it. Unity imports OBJ with its MTL colours; assign the PNGs as
sRGB albedo textures and the WAVs as AudioClips. Parse `design.json` with
`JsonUtility`/Newtonsoft into the same balance structs — do not fork the
numbers into C# constants.

## Changing things

1. Edit `design.json` (palette/balance) or `generate_assets.py` (shapes,
   patterns, sounds).
2. Re-run the generator.
3. Commit only `design.json` / `generate_assets.py` / this README.
   `generated/` stays gitignored; both engines regenerate/link from source.
