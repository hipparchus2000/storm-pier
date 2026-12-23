# Stormpier

**[LenaOS Team showcase — everything playable in the browser](https://hipparchus2000.github.io/)**

**Support LenaOS Team:** [Ko-fi — one-off £1](https://ko-fi.com/lenaosteam) · [Patreon — £5, £15 or £100 a month](https://www.patreon.com/c/LenaOSTeam)

Free-roaming FPS — pier, harbour town and castle headland.

## Play now (WebGL)

GAMES - click Link to open

[stormpier3](https://raw.githack.com/hipparchus2000/storm-pier/main/playable/stormpier3.html), [stormpier2](https://raw.githack.com/hipparchus2000/storm-pier/main/playable/stormpier2.html), [stormpier1](https://raw.githack.com/hipparchus2000/storm-pier/main/playable/stormpier1.html)

Or open `playable/stormpier3.html` in a browser — single file, no install. Pointer lock: click to play, WASD move, mouse look, Shift sprint, Space jump, right-mouse aim (tap toggles, hold works), C crouch (toggle), Esc pause.

Stormpier 3 adds an efficiency pass over stormpier2 (capped device-pixel ratio, lazy shader noise, cheaper hash, no MSAA double-pay, detail-gated effects, throttled minimap) plus vehicles on every map: press **V** to enter/exit the car, tank (mouse turret, click/hold cannon) and helicopter (hold click for the pod minigun, Space up, C down — land on the ground or a flat roof, yellow **H** pad, before exiting). Each map has a 4-station subway: **walk down the station stairs** to the platform, press **1/2/3** (numpad works) for one of the other three places, ride, then walk up the stairs at the far end. Buildings with a green **ENTER** sign are enterable: walk in the framed open door, two-lane switchback stairs with solid steps and balustrades go up/down every floor to the roof (v0.2.4: sloped stair soffits — headroom at least 1.86m on every flight, verified by simulated walk; v0.2.3 final flight/wider lanes/sub-stepped movement). Subway entrances are open stair pits under a sign arch; at the bottom is a platform with track and a train with open doors — press **1/2/3**, walk through the doors as they close, ride, then alight onto the destination platform. Marksman scope reticle is a ring with a clear centre. Title screen with intro music on load/first click or key (autoplay-safe), Enter or Deploy to play. Three respawns before game over (HUD pips; deathmatch unlimited). Helicopter occupied view is a HUD frame/ring (own glass hidden), tank cannon is a bigger-than-grenade blast, subway riders are protected in the tube, stairs work down from the roof as well as up. Procedural WebAudio (no files): intro fanfare, start sting on Deploy, loud death cries for enemies and player; **M** or the Sound mute checkbox silences everything.

`playable/stormpier2.html` is the Gemini rounded-assets version: amazing graphics, lower FPS but still playable. `playable/stormpier1.html` is the original, unchanged and faster.

Playtest/soak notes and improvement list awaiting Jeff's go: `PLAYTEST-2026-12-20.md`.

## Godot and Unity versions (PC mainly, Android secondary, no iOS)

Started 20 Dec 2026 at Jeff's go, parity with stormpier3, new assets only
(no HTML assets copied, no duplicated binaries between engines).

Windows install scripts (run yourself in PowerShell from repo root,
idempotent, prompts before installing):

```powershell
powershell -ExecutionPolicy Bypass -File tools\install-godot.ps1
powershell -ExecutionPolicy Bypass -File tools\install-unity.ps1
```

Godot script: winget Godot 4.3 + matching export templates.
Unity script: winget Unity Hub, then Hub CLI editor 2022.3.62f1 +
Windows IL2CPP + Android modules (Hub sign-in/licence stays manual).

- `godot/` — Godot 4.x project, verified headless (Godot 4.3 smoke test).
  See `godot/README.md` for install/open/run/export Windows + Android.
- Unity 2022.3.62f1 project at repo root (`Assets/`, `Packages/`,
  `ProjectSettings/`; `unity/README.md` explains why it stays at root).
  See `UNITY-README.md`. Not yet compiled in Unity — first open on Jeff's
  PC may surface API nits; use Stormpier menu Build Everything.
- `shared-new-assets/` — single source of new assets for all environments:
  `design.json` palette/balance + `generate_assets.py` (stdlib) generating
  OBJ models, PNG textures, WAV sounds into gitignored `generated/`.
  Import/link scripts per engine; generated binaries are never duplicated
  in the repo.
