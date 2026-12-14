
# Member 4 UI visual handoff

The source contains nine 430 × 932 SVG artboards in `docs/member4-3d-ui/UI/`, plus the visual-system sheet and a browser gallery. Start with `preview.html`; use `screen_contract.json` as the screen-to-game-state handoff.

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

The artboards define appearance and example content. Member 5 owns Canvas implementation, input, card availability, timers, health, credits, navigation, server events and real match values. Bind every displayed risk/CVE/re-scan/result to the actual game or security-engine response; do not use sample labels as scan results. The illustrated attacks are visual effects only.

Visual system: Defender blue `#39A7FF`, Attacker red `#FF6576`, cyan ghost/recon `#73E2FF`, dark navy panels, Space Grotesk headings, Inter body text and IBM Plex Mono for measured values. Keep interactive controls at least 44 px high and preserve the color-plus-text risk labels.
