# IoT Siege — Member 4 3D + UI visual handoff

This is the Member 4 visual contribution for IoT Siege. It includes the Blender source, 15 individual GLB models plus a combined pack, animation and visual-effect assets, an asset manifest, a rendered 3D preview, and nine Figma-ready mobile SVG artboards.

![Member 4 asset sheet](Previews/member4_3d_asset_sheet.png)

## Start here

- [3D model catalog](Models/asset_manifest.json)
- [UI screen gallery](UI/preview.html)
- [Visual system](UI/00_visual_system.svg)
- [Project overview page](Project_Overview.html)
- [Editable Blender master](Models/IoTSiege_Member4_Master.blend)
- [Unity AR models for Member 3](../../unity/Assets/Models/Member4_AR/README.md)
- [Member 4 integration checklist](INTEGRATION_CHECKLIST.md)
- [UI screen-to-state contract](UI/screen_contract.json)
- [Unity AR prefab guide](../../unity/Assets/AR/README.md)

All 15 individual models are copied into Unity: the four IoT devices and port house fortress are in `unity/Assets/Models/Member4_AR/`, and the ten recon, defense, hiding-spot, drone, sapper, and status-effect visuals are in `unity/Assets/Models/Member4_Visuals/`. Use **IoT Siege > Build Member 4 Visual Showcase** in the Unity Editor to open the separate 15-asset gallery. The SVG artboards describe the screen look; Member 5 owns UI behavior and game state. Member 3 owns AR anchors and placement. Attack assets are visual effects only, consistent with the cahier des charges.
