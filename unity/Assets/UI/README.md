
# Member 4 UI visual handoff

The source contains nine 430 × 932 SVG artboards in `docs/member4-3d-ui/UI/`, plus the visual-system sheet and a browser gallery. The Unity handoff also includes a tenth Lobby screen. Start with `preview.html`; use `screen_contract.json` as the screen-to-game-state handoff.

## Generate the Unity Canvas prefabs

1. Open the Unity project and let Unity finish importing and compiling.
2. Choose **IoT Siege → Build Member 4 UI Screen Prefabs**.
3. Find the ten visual-only prefabs in `Assets/Prefabs/Member4_UI/`, including `10_LobbyScreen`.

The Lobby prefab contains TMP input fields for the server address and match code, plus named Connect and Ready controls. The attack, hide, build and defense prefabs include the Spy and Artillery cards, book spot, device protection controls, incoming attack panel and Lock Gate action. These prefabs provide named text and button objects for Member 5 to connect. They contain sample display values and no game-state bindings or button callbacks. Keep the SVGs as the visual reference and use `screen_contract.json` for the intended data and states.

## Screens

1. Build / place device
2. Hide / choose object
3. Device inspector
4. Recon / ghost reveal
5. Battle / attack cards
6. Battle / defenses
7. Match report
8. Victory
9. Defeat
10. Lobby / connect and ready

The artboards define appearance and example content. Member 5 owns Canvas input, card availability, timers, health, credits, navigation, server events and real match values. Bind every displayed risk/CVE/re-scan/result to the actual game or security-engine response; do not use sample labels as scan results. The illustrated attacks are visual effects only.

Visual system: Defender blue `#39A7FF`, Attacker red `#FF6576`, cyan ghost/recon `#73E2FF`, dark navy panels, Space Grotesk headings, Inter body text and IBM Plex Mono for measured values. Keep interactive controls at least 44 px high and preserve the color-plus-text risk labels.
