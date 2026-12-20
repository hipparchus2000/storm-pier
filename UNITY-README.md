# Stormpier — Unity build (PC primary, Android secondary, no iOS)

Original free-roam FPS: a harbour town (~170 m) with pier, container yard,
crane, lighthouse, castle headland, streets of houses, an enterable
building, a 4-station subway, and drivable car/tank/helicopter. Parity
target is the WebGL build (`playable/stormpier3.html`). Built for a modest
Windows laptop first; Android is a secondary export from the same project.

**Not LenaOS.** The Unity project lives at the **repo root**
(`Assets/`, `Packages/`, `ProjectSettings/`) — do not move it into a
subfolder. See `unity/README.md` for why, and for the shared-assets import.

## Install (exact)

Scripted: `powershell -ExecutionPolicy Bypass -File tools\install-unity.ps1`
from the repo root (winget Hub + Hub CLI editor/modules below;
sign-in/licence manual). Or manually:

1. Install **Unity Hub** from unity.com.
2. In Hub → Installs → Install Editor → **2022.3.62f1** (the exact version
   in `ProjectSettings/ProjectVersion.txt`; any 2022.3 LTS will open it,
   but 62f1 avoids an upgrade prompt). Tick modules:
   - **Windows Build Support (IL2CPP)** — PC build (primary).
   - **Android Build Support** + its **Android SDK & NDK Tools** and
     **OpenJDK** sub-ticks — only needed for the Android APK (secondary).
   - No iOS module: iOS is not a target.
3. Clone/pull this repo. Optional shared assets: run the import script
   (below) — the game runs fully procedurally without them.

## Open and run in the editor
1. Unity Hub → Projects → **Add** → select the **repo root folder** (the
   one containing `Assets/`). Open it with 2022.3.62f1. First import takes
   a few minutes; let it finish.
2. Menu **Stormpier ▸ Build Everything (scene + prefabs + materials)**.
   This generates `Assets/Scenes/Main.unity` (one `Bootstrap` object; the
   map, player, vehicles, subway, HUD and menu are built at runtime),
   prefabs and materials, and sets Main as the only build scene.
3. Open `Assets/Scenes/Main.unity`, press **Play**. Title screen: intro
   music starts on first click/key; **Enter** or a mode button deploys
   (Waves / Deathmatch / Free Roam), with a start sting.
4. If the Console shows compile errors on first open, they are the known
   risk (see Honest state) — fix/report them; nothing here has been
   compiled in a real Unity editor yet.

## Build for Windows PC (primary)
1. **Stormpier ▸ Build Windows 64 (Steam depot)** — applies player
   settings from code (1920×1080 fullscreen window, product/company
   "Stormpier", version 0.2.4), rebuilds the scene, and builds to
   `Build/Windows64/Stormpier.exe`.
2. Run `Build/Windows64/Stormpier.exe`. Quality defaults to Medium;
   Low is the modest-laptop setting (menu → QUALITY button cycles
   Low/Medium/High/Ultra, persisted).
3. Manual alternative: File → Build Settings → Windows, Mac, Linux →
   Target Platform **Windows**, Architecture **x86_64** → Build.

## Build for Android (secondary)
1. Requires the Android module + SDK/NDK/OpenJDK from the install step.
2. **Stormpier ▸ Build Android APK (secondary target)** → builds
   `Build/Android/Stormpier.apk` with settings applied from code:
   application id `com.stormpier.game`, min SDK 24 (Android 7.0),
   target SDK 33, ARM64 + IL2CPP, landscape. Quality defaults to Low
   on Android and the HUD scales with screen size (CanvasScaler).
3. Install on a phone/tablet with USB debugging:
   `adb install -r Build/Android/Stormpier.apk`, or copy the APK over
   and allow install-from-unknown-sources. For Play Store later, switch
   Build Settings → Android → Build App Bundle (AAB) and sign with a
   keystore (not set up yet — Jeff's call).
4. Android controls (secondary to PC): left-half drag = move stick,
   right-half drag = look, on-screen FIRE / JUMP / USE buttons.
   Vehicle/subway keys (V, 1/2/3) have no touch equivalent yet except
   USE for vehicles; subway destination choice is keyboard-only for now.

## Shared assets (optional)
Generated shared assets live outside the Unity project in
`shared-new-assets/` (generator + `design.json` are committed there;
generated binaries are gitignored). To bring them into Unity locally:

- Windows: `powershell -ExecutionPolicy Bypass -File unity\import-shared-assets.ps1`
  (add `-Link` to symlink instead of copy; needs Developer Mode/admin,
  falls back to copying).
- Linux/macOS: `sh unity/import-shared-assets.sh` (add `--link` to symlink).

Both copy/link `../shared-new-assets` (relative to `unity/`) into
`Assets/SharedNewAssets/`, which is gitignored — never commit the import.
Then let Unity import; assets appear under `Assets/SharedNewAssets/` in
the Project window. The procedural game does not depend on them yet.

## Controls (PC)
WASD move · Mouse look · LMB fire · RMB aim (tap toggles, hold aims) ·
Shift sprint · C crouch (toggle; Ctrl also crouches) · Space jump ·
Q/E lean · R reload · 1–4 weapons · G grenade · Esc pause · **M mute**.
Settings in menu: quality, sensitivity, FOV, volume.

Parity systems:
- **Vehicles — V** near one to enter/exit. Car (on the east–west road):
  WASD drive. Tank (north–south road): WASD hull, mouse turret,
  click/hold LMB cannon — blast is bigger than a grenade. Helicopter
  (yellow **H** pad, east side): mouse yaw/pitch, WASD move, **Space**
  up, **C** down, Shift boost, hold LMB pod minigun; occupied view is a
  HUD frame with altitude/speed/heading and its own glass hidden; land
  on the ground or a flat roof before V will let you out.
- **Subway** — four stations (Pier, Castle, High Street, Market) under
  sign arches: walk down the open stair pit to the platform, press
  **1/2/3** (numpad works) for one of the other three places, doors
  close, ride protected in the tube, alight and walk up the stairs.
  On the platform, 1/2/3 choose the destination instead of weapons.
- **Enterable building** — green **ENTER** sign (near the south houses):
  walk in the framed open door; two-lane switchback stairs with solid
  steps and balustrades climb every floor to the roof (armour pickup up
  there) and back down.
- **Respawns** — three respawns before game over, shown as HUD pips
  (●●● → ○○○); Deathmatch respawns are unlimited.
- **Audio** — all procedural: intro music on the title screen, start
  sting on Deploy, loud enemy death cries and player death cry,
  cannon/minigun/subway rumble; **M** silences everything (persisted).

## What's in here
- `Assets/Scripts/Player` — controller (sprint/crouch/lean/bob/ADS/stamina, touch)
- `Assets/Scripts/Weapons` — 4 weapons, view-models, tracers, FX, grenades, explosive barrels, big tank explosion
- `Assets/Scripts/Vehicles` — car/tank/helicopter enter/drive/fly/shoot + heli HUD data
- `Assets/Scripts/AI` — NavMesh soldiers (Rifleman/Rusher/Heavy/Marksman), burst fire, lead, strafe, gait, death cry
- `Assets/Scripts/World` — procedural textures, map builder (town slab segmented around subway pits), `ParityWorld` (enterable building + subway stations), `SubwaySystem` (protected ride)
- `Assets/Scripts/Game` — modes, waves, deathmatch frags, 3-respawn rule, pickups, bootstrap
- `Assets/Scripts/UI` — HUD (minimap/compass/killfeed/hitmarker/respawn pips/prompt/vehicle frame/touch buttons) + title/pause/results menu
- `Assets/Scripts/Audio` — procedural synth: shots, intro music, sting, cries, mute
- `Assets/Scripts/Steam` — Steamworks integration point (safe no-op until SDK added)
- `Assets/Editor` — Build Everything + Windows/Android builds + player-settings from code
- `unity/` — why the project is at the root + shared-assets import scripts
- `Docs/STEAM-PLAN.md` — Steam release plan, depot, achievements, art specs

## Honest state
Written without a Unity install available: **uncompiled**. Static checks
only (brace balance, API review against 2022.3). First open in Unity may
surface small API nits. Soldiers/view-models/vehicles are procedural
placeholders for modelled art. Vehicle movement is kinematic (ground
raycast + obstruction stop), not rigidbody physics; stair headroom,
subway clearances and heli roof-landing are by construction, not yet
walk-tested. Multiplayer is not included (bots fill deathmatch); see the
Steam plan for the netcode decision point.
