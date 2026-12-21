# IoT Siege: game server

The game server is the referee of IoT Siege. It holds the only copy of the game state, checks every action against the rules, runs the game clock, and pushes the result to both phones in real time over WebSockets. Phones only show the game and send actions; they never decide anything.

Built with FastAPI, Uvicorn and Pydantic v2, running in Docker.

## Run it (development)

1. Create `backend/game-server/.env` (never commit it):
   ```
   BLUE_TOKEN=<random, at least 32 characters>
   RED_TOKEN=<random, at least 32 characters, different from BLUE_TOKEN>
   LAB_INTERNAL_KEY=<same value as docker-lab/.env>
   ```
   Generate a token with `python3 -c "import secrets; print(secrets.token_urlsafe(32))"`.
2. Start the lab controller first (it creates the `backend` network):
   ```
   cd docker-lab
   docker compose -f docker-compose.controller.yml up -d --build
   ```
3. Start the game server:
   ```
   cd backend/game-server
   docker compose -f compose.dev.yml up
   ```
4. Check it: `curl http://localhost:18080/health` returns `{"status":"ok"}`.
5. Phones connect to `ws://<laptop IP>:18080/ws`.

Code changes in `app/` reload automatically in development.

## Settings

| Variable | Where | Default in code | Dev value | Meaning |
|---|---|---|---|---|
| `BLUE_TOKEN`, `RED_TOKEN` | `.env` | none (required) | | Team tokens, at least 32 characters, different |
| `LAB_INTERNAL_KEY` | `.env` | empty | | Key for the lab controller; empty = no real lab |
| `LAB_URL` | compose | empty | `http://lab:18081` | Lab controller address; empty = no real lab |
| `RECON_SECONDS` | compose | 60 | 90 | Length of the recon phase |
| `BATTLE_SECONDS` | compose | 300 | 600 | Length of the battle; Blue wins when it ends |
| `ATTACK_DELAY_SECONDS` | compose | 15 | 45 | Time between launching an attack and its landing |
| `QUARANTINE_SECONDS` | compose | 20 | 20 | How long a quarantined device stays offline |
| `HELLO_TIMEOUT_SECONDS` | compose | 5 | 120 | Time a new connection has to send its hello |
| `RATE_PER_SECOND` | compose | 10 | 10 | Messages a phone may send per second, on average |
| `RATE_BURST` | compose | 20 | 20 | Messages a phone may send at once before the limit applies |

## How a match flows

```
lobby -> build -> hide -> recon -> battle -> report -> (play again) -> lobby
```

- **Lobby**: both teams send `ready`. When both are ready, the match starts and the real lab is reset.
- **Build** (Blue): place the 4 devices, buy protections with 10 credits, then `end_phase`.
- **Hide** (Blue): hide devices in a clock, a potted plant or a book (never the HQ), then `end_phase`.
- **Recon** (Red, timed): only `scout_drone` and reveals are allowed; attacks unlock in battle.
- **Battle** (both, timed): Red plays attack cards, Blue defends. Credits and energy refill over time.
- **Report**: Red wins by capturing the HQ (router); Blue wins if the HQ survives the battle timer. Either team can then send `new_match`.

## Messages

Every message from the server is an envelope:
```json
{"type": "state | effect | ack | error", "seq": 12, "server_time": 1797000000000, "data": {}}
```

1. The phone opens the WebSocket and sends `{"type": "hello", "token": "..."}`.
2. The server answers `ack` with `{"role": "blue"}` or `{"role": "red"}`, then sends the state.
3. Each action is `{"type": "action", "request_id": "abc-1", "action": "...", "data": {}}`, answered by `ack` or `error`.

| Action | Who | When | Data |
|---|---|---|---|
| `ready` | both | lobby | none |
| `new_match` | both | report | none |
| `place_device` | Blue | build | `device_id`, `position {x, y, z, rot_y}` |
| `buy_protection` | Blue | build | `device_id`, `protection` |
| `confirm_device` | Blue | build | `device_id` |
| `hide_device` | Blue | hide | `device_id`, `hidden_in` |
| `end_phase` | Blue | build, hide | none |
| `play_card` | Red | recon (scout only), battle | `card`, `device_id`, `port` |
| `reveal_device` | Red | recon, battle | `ghost_id`, then `label` + `confidence` (AI), or nothing (tap reveal, 3 energy) |
| `apply_defence` | Blue | battle | `defence`, `device_id`, `port` (lock gate), `between` (firewall) |
| `request_state` | both | any | none |

Effects pushed to the phones: `match_started`, `new_match`, `attack_landed`, `attack_blocked`, `fix_confirmed`, `device_revealed`, `device_online`, `match_over`.

Error codes: `bad_request`, `bad_token`, `wrong_role`, `wrong_phase`, `invalid_target`, `not_enough_credits`, `not_enough_energy`, `weakness_missing`, `device_unavailable`, `rate_limited`.

Every state carries a `rules` block with all prices and card needs, so clients never keep their own copy.

## Real lab (member 1)

When `LAB_URL` and `LAB_INTERNAL_KEY` are set, the server mirrors the game in the real containers:

| In the game | In the lab |
|---|---|
| Match starts | reset, then start the 4 devices |
| Protections bought, change guards, rebuild walls, stream password | the matching fix |
| Lock gate | close that port |
| Quarantine | disconnect the device from the lab network |
| Rebuild, end of quarantine | rebuild, then re-close every port the game shows as closed |

The game never waits for the lab: phones get their answer at once, and lab jobs run one at a time in the background. If the lab is down, the game keeps running on its own.

## Security

- **Tokens**: one per team, at least 32 characters, compared in constant time (`hmac.compare_digest`) to block timing attacks.
- **Hello window**: a connection that does not identify itself in time is closed.
- **Message limits**: 64 KB maximum per message, text only (binary frames refused), at most 8 open connections.
- **Strict validation**: every action is checked by Pydantic in strict mode with unknown fields refused, then against role, phase and game rules.
- **Rate limiting**: each phone may send 10 messages per second on average, with bursts of 20. Extra messages are dropped before they are read or logged, with one warning per second at most, so a flood cannot make the server work harder or fill the logs. A phone that keeps flooding is disconnected.
- **Replay protection**: a `request_id` can only be used once per connection.
- **Red's filtered view**: Red never sees Blue's protections, hidden devices (only ghosts with random ids), or firewall rules, attacks and fixes on devices it has not found.
- **Safe errors and logs**: errors never reveal internals; client text is logged with `repr` so it cannot fake log lines.
- **Small surface**: API docs disabled, no server header, runs as a non-root user in production.
- **Internal key**: the lab controller only accepts requests carrying `X-Internal-Key`; the server reaches it on the private `backend` network only.
- **One phone per team**: a new login for a team replaces the old connection.

## Test client

From the Kali VM, while the server runs:
```
docker exec -it game-server-dev python /srv/tools/client.py blue
docker exec -it game-server-dev python /srv/tools/client.py red
```
It logs in with the team token from `.env` and lets you type actions as JSON lines.