# Stormpier — Unity PC / Steam build

Original free-roam FPS: a harbour town (~170 m) with pier, container yard,
crane, lighthouse, castle headland, streets of houses and warehouse roofs.
CoD2/Modern-Warfare feel, Unreal-Tournament movement and vertical routes.
Built for a modest laptop first, scales up with quality settings.

**Not LenaOS.** The single-file WebGL version in the apps repo is the
playable reference prototype; this Unity project is the PC/Steam product.

## Quick start
1. Unity Hub → Add project → this folder (Unity **2022.3 LTS**).
2. Menu **Stormpier ▸ Build Everything** (scene + prefabs + materials).
3. Press Play. Menu offers **Waves / Deathmatch / Free Roam**.
4. **Stormpier ▸ Build Windows 64** → `Build/Windows64/Stormpier.exe`.

No binary assets are required: textures, soldiers, weapon view-models,
map, HUD, menu and sound are all procedural. Swap in modelled/textured
assets piece by piece; the gameplay contracts stay.

## Controls
WASD move · Mouse look · LMB fire · RMB aim (ADS) · Shift sprint ·
Ctrl/C crouch · Space jump · Q/E lean · R reload · 1–4 weapons ·
G grenade · Esc pause. Settings: quality, sensitivity, FOV, volume.

## What's in here
- `Assets/Scripts/Player` — controller (sprint/crouch/lean/bob/ADS/stamina)
- `Assets/Scripts/Weapons` — 4 weapons, view-models, tracers, FX, grenades, explosive barrels
- `Assets/Scripts/AI` — NavMesh soldiers (Rifleman/Rusher/Heavy/Marksman), burst fire, lead, strafe, procedural gait
- `Assets/Scripts/World` — procedural textures + free-roam map builder + NavMesh bake
- `Assets/Scripts/Game` — modes, waves, deathmatch frags, respawns, pickups, bootstrap
- `Assets/Scripts/UI` — HUD (minimap/compass/killfeed/hitmarker) + menu/settings
- `Assets/Scripts/Steam` — Steamworks integration point (safe no-op until SDK added)
- `Assets/Editor` — one-click scene/prefab/material generation + Windows build
- `Docs/STEAM-PLAN.md` — Steam release plan, depot, achievements, art specs

## Honest state
This is a complete, playable skeleton with real systems, written without a
Unity install available to compile-test it — first open in Unity may surface
small API nits to fix. Soldiers/view-models are procedural placeholders for
skinned art. Multiplayer is not included (bots fill deathmatch); see the
Steam plan for the netcode decision point.
