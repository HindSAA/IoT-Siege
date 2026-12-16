# Game server (member 5)

The IoT Siege game server: the referee of the match. Both phones connect to it over a WebSocket. It holds the game state, checks every action against the rules, runs the timers, and sends each player their own view of the game.

**Current status: fake API.** The match starts directly in the `battle` phase with a fake scenario (4 devices, no real lab or scans yet). Cards, defences, countdowns, captures and the win all work, so the app can be built and tested against it. The real phases, lab and engine come next.

The message format follows the team's JSON contract (`docs/`).

## Run it (Kali)

Requirements: Docker with Compose v2.20 or newer, and your user in the `docker` group.

**1. Create the tokens file (once).** In `backend/game-server/`, create a file named `.env`:

```text
BLUE_TOKEN=<token 1>
RED_TOKEN=<token 2>
```

Generate each token with:

```bash
python3 -c "import secrets; print(secrets.token_urlsafe(32))"
```

Tokens must be at least 32 characters long and different from each other, otherwise the server refuses to start. `.env` is ignored by Git: **never commit it, and never paste tokens in the team chat in clear**.

**2. Start the server:**

```bash
cd backend/game-server
docker compose -f compose.dev.yml up
```

Use `up --build` after changing the `Dockerfile` or `requirements.txt`. The dev setup reloads automatically when a Python file changes.

**3. Check it:**

```bash
curl http://localhost:18080/health
```

Expected answer: `{"status":"ok"}`

## Reach it from phones

The VM's network adapter must be in **Bridged** mode (VirtualBox: Devices > Network > Network Settings > Attached to: Bridged Adapter, on the Wi-Fi card), so the VM gets its own address on the Wi-Fi.

- Find the server's address with `ip -4 addr show`: it is the `inet 192.168.x.y` line.
- Phones must be on the **same Wi-Fi**. School or public Wi-Fi often blocks devices from seeing each other: use the team's router or a personal hotspot.
- Check from the phone's browser: `http://<server IP>:18080/health`
- **After changing the VM's network or restarting networking in Kali, restart Docker**, or the container becomes unreachable:

```bash
sudo systemctl restart docker
```

- The address can change from one network to another: check it before each session.

## Connect (for the Unity app)

WebSocket URL: `ws://<server IP>:18080/ws`

1. Open the connection.
2. Send this as the **first** message (within 5 seconds in the real setup):

```json
{"type": "hello", "token": "<Blue or Red token>"}
```

3. The server answers with an `ack` containing your role, then a full `state`.

The token decides the role. A wrong or missing token gets an `error`, then the connection is closed (code 1008).

### Every message from the server

```json
{"type": "state", "seq": 2, "server_time": 1765012345000, "data": {}}
```

| `type` | Meaning |
| --- | --- |
| `ack` | Your action was accepted. `data.request_id` says which one (`data.role` after `hello`) |
| `error` | Your action was refused. `data.code` says why, `data.request_id` says which one (`null` if the message could not be read) |
| `state` | The whole game as **you** may see it. Redraw everything from it |
| `effect` | Something just happened: play its animation. It always comes **after** the matching `state` |

- `seq` goes up by 1 per message. A gap means you missed one: send `request_state`.
- Times are milliseconds since 1970 on the **server's** clock. For countdowns: `offset = server_time - phone clock`, then `remaining = lands_at - (phone clock + offset)`.
- Red's state hides what Red has not found: hidden devices appear only as `ghosts`, and Red never gets `protections`.

### Sending an action

```json
{"type": "action", "request_id": "r-1", "action": "play_card", "data": {"card": "spy", "device_id": "router", "port": 80}}
```

`request_id` must be unique per phone, 1 to 64 characters, using only letters, digits, `-` and `_`. Reusing one is refused.

| `action` | Who | `data` |
| --- | --- | --- |
| `play_card` | Red | `card`, plus `device_id` and `port` (except for `scout_drone`) |
| `apply_defence` | Blue | `defence` and `device_id`, plus `port` (for `lock_gate`) or `between` (for `firewall`) |
| `request_state` | Both | `{}` |
| `ready`, `place_device`, `buy_protection`, `confirm_device`, `hide_device`, `end_phase`, `reveal_device` | | Accepted by the format check, but the fake match is in `battle`, so they get `wrong_phase` for now |

**Cards (energy):** `scout_drone` 2 (scans everything), `drone_swarm` 4 (needs `factory_login`), `sapper` 5 (needs `old_version`), `spy` 3 (needs `plain_http`), `artillery` 6 (any open port, damages health).

**Defences (credits):** `change_guards` 2, `lock_gate` 3, `rebuild_walls` 3, `stream_password` 2 (camera only), `firewall` 2, `rebuild` 3, `quarantine` 1.

Example defence:

```json
{"type": "action", "request_id": "b-1", "action": "apply_defence", "data": {"defence": "lock_gate", "device_id": "router", "port": 80}}
```

### Error codes

`bad_request`, `bad_token`, `wrong_role`, `wrong_phase`, `invalid_target`, `weakness_missing`, `not_enough_energy`, `not_enough_credits`, `device_unavailable`

### Effects

| `effect` | When |
| --- | --- |
| `attack_landed` | An attack's countdown ended: the device is captured (Artillery: damaged) |
| `attack_blocked` | Blue locked the gate in time |
| `fix_confirmed` | A Blue defence worked |
| `match_over` | HQ was captured: `winner` is `red` |

### Unity notes

- Parse JSON with **Newtonsoft** (`com.unity.nuget.newtonsoft-json`): Unity's `JsonUtility` cannot read `null` or dictionaries.
- One connection per role: connecting again with the same token closes the old connection.
- Energy and credits refill on their own, so a `state` can arrive at any time.

## Test without a phone

A test client runs inside the container. Each command is one "phone"; open one terminal per player:

```bash
docker exec -it game-server-dev python /srv/tools/client.py blue
docker exec -it game-server-dev python /srv/tools/client.py red
docker exec -it game-server-dev python /srv/tools/client.py
```

The first two send `hello` automatically. The last one sends nothing, to test logins by hand. Type or paste one JSON message per line.

## Dev settings (`compose.dev.yml`)

| Variable | Real game | Dev | Meaning |
| --- | --- | --- | --- |
| `HELLO_TIMEOUT_SECONDS` | 5 | 120 | Time allowed to send `hello` after connecting |
| `ATTACK_DELAY_SECONDS` | 15 | 60 | Time before an attack lands |

## Security in place

- Tokens checked in constant time, never logged, never in Git or in the image
- Every message validated against the contract: unknown fields, wrong types and oversized messages (over 64 KB) are refused
- Replay protection on `request_id`; roles and phases checked on the server only
- Red's view filtered, including effects and side channels (firewall rules, attacks, fixes)
- At most 8 open connections; connections without `hello` closed after the timeout
- Logs escaped against log injection; `/docs` and the `server` header disabled; runs as a non-root user in the image

## Known limits (fake API)

- The match starts in `battle`: no lobby, build, hide or recon phases yet
- Fixes are confirmed instantly (no real lab or re-scan yet)
- The battle timer does not end the match yet
- The fake match resets whenever the server restarts or reloads
- Plain `ws://`: use it only on a private Wi-Fi