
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

Member 4's visual showcase is a separate editor gallery. The ten drone, recon, defense, hiding-spot and status-effect models are in `Assets/Models/Member4_Visuals/` and are not part of the five-device AR placement set.
