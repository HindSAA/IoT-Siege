# Member 4 game screens

Ten portrait phone screens in `Assets/Prefabs/Member4_UI/`. They are already linked in `Assets/AR/Scenes/AR_Dev.unity`.
Open that scene and press Play to see them. There is nothing to generate in Unity.

## How they work

- Each screen has a small header (`Top`) and controls at the bottom (`Dock`). The middle stays empty so the camera view is visible.
- `Assets/Network/Screens` finds elements by name and fills in live game data. **Keep the names** when you edit a prefab.
- `CutPanel` draws every panel without textures. Panels with **Team Colour** ticked turn blue or red for the player's team.
- `PipMeter` draws the credits or energy bar.
- `ScreenFont` applies Barlow Condensed (`Member4/Fonts`, SIL Open Font License) when the game runs. In the prefab editor you see the default TextMesh Pro font.
- All card pictures share one texture, `Member4/card_atlas.png`, rendered from the Member 4 models.

## Changing the design

Edit a prefab in Unity as usual, or change `scripts/build_member4_ui_prefabs.py` and run it with Python 3.
The script rewrites all ten prefabs, so anything edited by hand in Unity is lost when it runs.

The SVG artboards in `docs/member4-3d-ui/UI/` show the previous design.
