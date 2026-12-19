# Architecture notes

- **Bootstrap builds everything.** One scene, one component. Map, player,
  HUD, menu, sky are procedural, so diffs stay textual and the project
  opens without binary assets.
- **Contracts over assets.** EnemyAI needs limbs + gunTip; WeaponSystem
  needs view-models from ViewModelBuilder. Replace art freely.
- **Modes share one loop.** Waves/Deathmatch/FreeRoam differ only in
  spawn policy and win condition (GameManager).
- **Quality scaling is runtime.** Menu switches Unity quality levels;
  particle counts and lamp lights read the level. Laptop-first defaults.
- **Steam is optional at runtime.** SteamManager no-ops without the SDK,
  so direct/itch builds behave identically.
