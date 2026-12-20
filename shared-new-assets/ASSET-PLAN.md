# Stormpier asset quality plan (CC0 / make-better)

Rule: CC0 only for imported assets, licence recorded per asset before use.
No duplicated binaries: one shared source in `shared-new-assets/`,
linked (junction/symlink) into Unity `Assets/StormpierShared` and Godot
`godot/assets/generated`, both gitignored. Generated assets stay
regenerable from `generate_assets.py` + `design.json`.

## Now (implemented)
- Shared generator: heli/enemy detail (stripes, windows, intake, visor,
  backpack, marker), textures 512x512 (was 256).
- Unity procedural textures: brick/concrete/wood/metal 512, aniso 8.
- Unity procedural models: heli stripe/intake/tail rotor, bot markers,
  district pylons, street furniture. Zero binary assets, zero licence risk.

## Next CC0 candidates (verify licence on the asset page, record URL+date)
- Kenney (kenney.nl) — CC0: city/vehicle/weapon kits, low-poly style match.
- Quaternius (quaternius.com) — CC0: animated soldiers/vehicles (FBX/glTF).
- Poly Haven (polyhaven.com) — CC0: PBR textures/HDRI for brick, asphalt,
  metal, wood; use 1K/2K for laptop budget.
- OpenGameArt — mixed licences: only items explicitly marked CC0.

## Import checklist per asset
1. Record source URL, licence (CC0), date, author in this file.
2. Place once under shared-new-assets/cc0/<name>/ with licence text.
3. Link into engines; never copy into Assets/ or godot/ in git.
4. Scale to metres, Y-up, front -Z shared convention; Unity prefab yaw 180.
5. LOD/texture cap for Iris Plus laptop: 1K textures, <20k tris hero models.
