# Scenes

`Main.unity` is generated: open the project in Unity 2022.3 LTS and run
**Stormpier ▸ Build Everything**. The scene contains one `Bootstrap`
object; map, player, weapons, HUD and menu are built procedurally at
runtime, so the scene file stays tiny and merge-friendly.

For a hand-authored level later: build the map in the editor, delete the
`MapBuilder.Build()` call in `Bootstrap`, and keep the spawn lists.
