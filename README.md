# Stormpier

Free-roaming FPS — pier, harbour town and castle headland.

## Play now (WebGL)

Open `playable/stormpier3.html` in a browser — single file, no install. Pointer lock: click to play, WASD move, mouse look, Shift sprint, Space jump, right-mouse aim (tap toggles, hold works), C crouch (toggle), Esc pause.

Stormpier 3 adds an efficiency pass over stormpier2 (capped device-pixel ratio, lazy shader noise, cheaper hash, no MSAA double-pay, detail-gated effects, throttled minimap) plus vehicles on every map: press **V** to enter/exit the car, tank (mouse turret, click cannon) and helicopter (Space up, C down — land on the ground or a flat roof, yellow **H** pad, before exiting). Each map has a 4-station subway: **walk down the station stairs** to the platform, press **1/2/3** (numpad works) for one of the other three places, ride, then walk up the stairs at the far end. Buildings with a green **ENTER** sign are enterable: walk in the framed open door, two-lane switchback stairs with solid steps and balustrades go up/down every floor to the roof (v0.2.3: final flight to roof fixed, wider lanes, sub-stepped movement so low FPS cannot wedge you on rails). Subway entrances are open stair pits under a sign arch; at the bottom is a platform with track and a train with open doors — press **1/2/3**, walk through the doors as they close, ride, then alight onto the destination platform. Marksman scope reticle is a ring with a clear centre.

`playable/stormpier2.html` is the Gemini rounded-assets version: amazing graphics, lower FPS but still playable. `playable/stormpier1.html` is the original, unchanged and faster.

Playtest/soak notes and improvement list awaiting Jeff's go: `PLAYTEST-2026-12-20.md`.

## Unity project (PC / Steam)

Unity 2022.3 LTS project in `Assets/`, `Packages/`, `ProjectSettings/`. See `UNITY-README.md` and `Docs/STEAM-PLAN.md`. Not yet compiled in Unity — first open may surface API nits; use Stormpier menu Build Everything.
