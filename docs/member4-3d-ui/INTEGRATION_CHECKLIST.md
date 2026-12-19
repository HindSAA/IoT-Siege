# Member 4 integration checklist

## Ready for the team

- Five AR placement models, the manifest and five generated drag-and-drop prefabs are in the shared `develop` branch.
- Ten visual-effect and gameplay-support models are in `unity/Assets/Models/Member4_Visuals/`.
- Seven reusable Unity `ParticleSystem` prefabs are in `unity/Assets/Prefabs/Member4_VFX/`: smoke, sparks, swarm pulse, shield pulse, ghost reveal, firewall activation and captured-flag burst.
- The six one-shot effects destroy themselves after playback; stop the looping swarm effect when its gameplay event ends. They share the URP particle material in `unity/Assets/Materials/Member4_VFX/`.
- The 15-model showcase was generated in Unity and displays all 15 imported models.
- The realistic game-experience scene displays the separate 15-model hard-surface set. In Play mode, the IP camera sweeps, drones hover and spin their propellers, the sapper patrols, the shield and reveal props pulse, and the captured flag moves subtly.
- The seven reusable VFX prefabs are placed on their matching preview models in that scene. Six one-shots demonstrate shield, reveal, firewall, smoke, sparks and captured-flag events; `Swarm_Pulse` loops with the drone swarm.
- Nine mobile UI artboards, a visual-system sheet and a gallery are in `docs/member4-3d-ui/UI/`.
- `UI/screen_contract.json` maps each artboard to the game data it should display and the states the UI needs.
- `Assets/Editor/Member4ARPrefabBuilder.cs` creates five reusable Unity prefabs for Member 3.

## Member 3: AR placement handoff

1. Run **IoT Siege → Build Member 4 AR Prefabs** after Unity imports the GLBs.
2. Add the five prefabs under the shared-room anchor and check their position and facing.
3. Calibrate one parent scale against the play surface; manifest bounds are authoring dimensions, not measurements of real products.
4. Confirm both phones resolve the same anchor and show each placed model in the same location.
5. Send Member 4 the agreed anchor scale/placement so the visuals can be tuned against the real scene.

## Member 5: UI implementation handoff

1. Open `UI/preview.html` and `UI/screen_contract.json`.
2. Rebuild the artboards as Unity Canvas screens or use the SVGs as Figma references.
3. Bind timers, credits, health, card costs, scan/CVE values, reports and results to the actual game/server state.
4. Keep unavailable/locked states explicit and preserve the shared visual system.
5. Run the screens through the phases on a phone and send any clipping or contrast issues to Member 4.
6. Instantiate the Member 4 VFX prefabs on the matching authoritative game events; stop `Swarm_Pulse` when that event ends.

## Demo capture plan

Record after the shared anchor, phase logic and two-device synchronization work on both phones. Capture short portrait clips of: (1) placing the four IoT devices, (2) choosing the clock or plant hiding spot, (3) recon/ghost reveal and drone, (4) battle effects plus firewall/shield defense, and (5) the match report and authoritative victory/defeat screen. Keep the same table and shared anchor visible during the two-phone synchronization shot. Use actual scan and match results; the artboards and effects are visual assets, not evidence of a live scan or a completed match.

## Current boundary

Member 4's source assets and visual handoff are complete. The new arena's idle motion and VFX demonstrate presentation only; they do not change game state. Anchor calibration depends on Member 3's integrated AR scene; interactive screen logic depends on Member 5's game state and server events. The two-phone demo cannot be recorded truthfully until both are integrated and two devices are available.
