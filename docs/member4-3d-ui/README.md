# IoT Siege — Member 4 3D + UI visual handoff

This is the Member 4 visual contribution for IoT Siege. It includes Blender sources, 15 individual GLB models, a combined pack, animation and visual-effect assets, an asset manifest, rendered 3D previews, and nine Figma-ready mobile SVG artboards.

## Realistic game-scene refresh

The refreshed Member 4 set adds 15 detailed hard-surface models for IoT devices, drones, defenses, recon tools, hiding props, and the captured flag. They use layered metallic and ceramic materials, vents, fasteners, sensors, lights, and mechanical details, arranged in a night-operations arena with a game HUD. In Play mode, the IP camera sweeps, drones hover and spin their propellers, the sapper bot patrols, and the shield, reveal props, and flag move. The scene also places all seven reusable VFX prefabs on matching objects.

![Realistic Member 4 3D asset sheet](Previews/member4_realistic_asset_sheet.png)

- [Editable realistic Blender source](Models/IoTSiege_Member4_Realistic_Master.blend)
- [All 15 Unity-ready GLB models](../../unity/Assets/Models/Member4_Realistic/)
- [Blender model generator](../../scripts/build_member4_realistic_models.py)
- [Unity scene builder](../../unity/Assets/Editor/Member4GameExperienceBuilder.cs)
- [Unity scene file](../../unity/Assets/Scenes/Member4_Realistic_Game_Experience.unity)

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

All 15 individual models are copied into Unity: the four IoT devices and port house fortress are in `unity/Assets/Models/Member4_AR/`, and the ten recon, defense, hiding-spot, drone, sapper, and status-effect visuals are in `unity/Assets/Models/Member4_Visuals/`.

## Unity scenes

- **Realistic game experience:** open `unity/Assets/Scenes/Member4_Realistic_Game_Experience.unity`, or choose **IoT Siege > Build Member 4 Game Experience** in the Unity Editor. Press Play to see the refreshed 15-model set animate and the VFX fire in a night-operations arena with cinematic lights and the matching screen-space HUD.
- **Asset gallery:** choose **IoT Siege > Build Member 4 Visual Showcase** for the original isolated 15-model gallery.

The HUD is a visual mockup: its timer, credits, scan status, and service values are sample display states. Member 5 owns connecting those screens to game state and behavior. Member 3 owns AR anchors and placement. Attack assets remain visual effects only, consistent with the cahier des charges. The refreshed 3D models are new variants; the earlier models and AR prefabs are preserved for the team's existing integrations.
