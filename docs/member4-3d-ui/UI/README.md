# IoT Siege — UI look (Member 4)

These are editable SVG artboards for Figma import. They define the visual layer only; Member 5 owns game state, controls, timers, cards and server connectivity.

## Artboards

- **Build** — [01_build.svg](./01_build.svg): Deploy the four device types. One shared-room anchor, clear placement affordance, credits and build timer.
- **Hide** — [02_hide.svg](./02_hide.svg): Show the clock and potted plant hiding spots with AI recognition confidence.
- **Device inspector** — [03_device_inspector.svg](./03_device_inspector.svg): Show port, service, version/CVE fields and risk state when a gate is tapped.
- **Recon** — [04_recon.svg](./04_recon.svg): Ghost marker, radar rings and scout-drone status; the AI reveal is a visual state.
- **Battle / attack cards** — [05_attack_cards.svg](./05_attack_cards.svg): Card costs and conditions are explicit; unavailable Sapper is visually locked.
- **Battle / defenses** — [06_defenses.svg](./06_defenses.svg): Firewall blocks only the depicted path; repair options show credit costs.
- **Match report** — [07_match_report.svg](./07_match_report.svg): Timeline, device count and re-scan outcome.
- **Victory** — [08_victory.svg](./08_victory.svg): Blue held HQ, results and report affordance.
- **Defeat** — [09_defeat.svg](./09_defeat.svg): Red captured HQ, results and report affordance.

- **Visual system** — [00_visual_system.svg](./00_visual_system.svg)
- **Gallery** — [preview.html](./preview.html)
- **Screen-to-state handoff** — [screen_contract.json](./screen_contract.json)

## Visual rules

- Dark navy game chrome over a warm, legible AR room; blue is Defender, red is Attacker.
- Risk always combines color and a written state: exposed (red), review (amber), safe (green), ghost (cyan).
- Headings: Space Grotesk; interface: Inter; ports/IPs/timers: IBM Plex Mono. Use Segoe UI and Consolas fallbacks.
- Keep controls at least 44 px high, use 12 px minimum for primary labels, reserve monospace for measured data.
- Attack illustrations are presentation only. The security engine and re-scan provide actual results.

## Figma

Import each SVG as a separate frame. Typography uses local font stacks; replace with the same named fonts if the Figma file renders a fallback. All screen assets use a 430 × 932 mobile artboard.
