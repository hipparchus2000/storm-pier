# Stormpier — Steam release plan

## Product shape
- Single-player + bots first (Waves, Deathmatch vs bots, Free Roam).
  Multiplayer is a separate decision (see below) — do not promise it on
  the store page until netcode exists.
- Windows 64 first (Jeff's laptop is the reference machine), Linux/macOS
  depots later from the same project.
- Price point and launch discount: Jeff's call; comparable indie FPS
  pricing and Steam's current terms to be checked at submission time.

## Steamworks setup (Jeff, one-time)
1. Steamworks partner account + app credit (check current fee/terms on
   partner.steamgames.com — they change).
2. Create the app, get the **AppId**. Store page: capsule art (library,
   header, small, hero, logo — current sizes in Steamworks docs),
   screenshots from the Unity build (F12), a 30–60 s trailer, short/long
   description, tags (FPS, Arena Shooter, Singleplayer, Bots).
3. Achievements to create (IDs already emitted by the game):
   `FIRST_BLOOD`, `HEAVY_DOWN`, `PIER_HELD`, `DM_WINNER`.
   Leaderboard: `SCORE` (waves score).
4. Steam Cloud: save settings + best scores (PlayerPrefs keys are listed
   in MainMenu; move to a JSON save file before enabling cloud).
5. Controller support: add gamepad mapping (Input System) and declare
   partial/full support honestly on the store page.

## SDK integration
- Add Steamworks.NET (or Facepunch.Steamworks) to `Assets/Plugins`,
  define `STEAMWORKS` in Player Settings, fill the three marked calls in
  `Assets/Scripts/Steam/SteamManager.cs` (Init, achievements, leaderboard).
- `steam_appid.txt` beside the exe for local testing only — never ship it
  in the depot (already in .gitignore).

## Build & depot pipeline
1. **Stormpier ▸ Build Windows 64** → `Build/Windows64/`.
2. SteamPipe: `app_build_<appid>.vdf` + `depot_build_<depotid>.vdf`
   pointing at that folder; upload with `steamcmd +login ... +run_app_build`.
3. Branches: `default` (public), `beta` (password) for testers,
   `internal` for Jeff. Set build live on beta first, smoke-test the
   Steam download on the laptop, then promote.
4. Keep every uploaded build; Steam can roll back to any previous build.

## Quality / performance gates (modest laptop)
- 60 fps at 1080p on Medium on Jeff's laptop; Low must hold 60 at 720p
  on integrated graphics. Quality menu already scales shadows/particles.
- Before release: occlusion culling bake, texture atlasing if modelled
  assets replace procedural ones, IL2CPP build, crash reporting decision.

## Content roadmap to "proper shooter"
1. Skinned soldier + Animator (idle/run/aim/fire/reload/death/ragdoll),
   replacing procedural gait; same EnemyAI contract.
2. Modelled weapons + hands, reload/ADS animations, recorded audio.
3. Two more maps (depot at dusk, castle night) reusing MapBuilder parts;
   map select in menu.
4. Campaign-lite: objective chain across the harbour (clear pier → hold
   yard → lighthouse finale) using Waves machinery.
5. Progression: unlocks + persistent stats; Steam achievements per mode.

## Multiplayer decision point
Options when Jeff wants it: (a) Steam P2P + Mirror/FishNet (listen-server
deathmatch, no server costs, host advantage), (b) dedicated servers
(cost + ops), (c) stay bots-only and say so proudly. Recommendation:
ship bots first, add listen-server deathmatch as the first big update if
the game finds an audience.
