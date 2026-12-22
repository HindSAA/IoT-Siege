
# Member 4 AR handoff

Member 4 supplies five placement models for Member 3:

- `Router_Device.glb`
- `IP_Camera.glb`
- `Smart_Plug.glb`
- `Smart_Speaker.glb`
- `Port_House_Fortress.glb`

The models are in `Assets/Models/Member4_AR/`. Their dimensions and source axes are recorded in `Assets/Models/Member4_AR/Member3_AR_Assets_Manifest.json`. Unity imports these GLBs through glTFast.

## Create placement prefabs

After Unity finishes importing the GLBs, use **IoT Siege → Build Member 4 AR Prefabs**. This creates five drag-and-drop prefabs in `Assets/Prefabs/Member4_AR/` while leaving the active scene unchanged. Prefabs preserve the source model scale; attach them beneath Member 3's shared-room anchor and calibrate the parent transform against that anchor and the real play surface.

The dimensions are the asset authoring bounds, not measured dimensions of real products. Member 3 owns anchors, placement, shared-marker alignment and final scale. Check that the same device lands in the same location on both phones before the demo.

Member 4's current 3D presentation is `Assets/Scenes/Member4_Realistic_Game_Experience.unity`. The AR placement set above remains a separate five-prefab handoff for Member 3; use the realistic game-experience scene for the Member 4 showcase.
