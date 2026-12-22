import os
import secrets
import time

from app.actions import CARD_COST, CARD_WEAKNESS, DEFENCE_COST, PROTECTION_COST, TAP_REVEAL_COST
from app.fake_state import build_fake_state

ATTACK_DELAY_MS = int(float(os.environ.get("ATTACK_DELAY_SECONDS", "15")) * 1000)
RECON_MS = int(float(os.environ.get("RECON_SECONDS", "60")) * 1000)
BATTLE_MS = int(float(os.environ.get("BATTLE_SECONDS", "300")) * 1000)
QUARANTINE_MS = int(float(os.environ.get("QUARANTINE_SECONDS", "20")) * 1000)
ARTILLERY_DAMAGE = 30
REVEAL_MIN_CONFIDENCE = 0.6
REFILL_EVERY_MS = {"red": 3000, "blue": 5000}
RESOURCE = {"red": "energy", "blue": "credits"}

next_refill = {}
ghost_ids = {}


def now_ms():
    return int(time.time() * 1000)


def find_device(state, device_id):
    for dev in state["devices"]:
        if dev["id"] == device_id:
            return dev
    return None


def find_port(dev, number):
    for port in dev["ports"]:
        if port["port"] == number:
            return port
    return None


def refresh_risk(port):
    if port["state"] != "open":
        port["risk"] = "green"
    elif "factory_login" in port["weaknesses"]:
        port["risk"] = "red"
    elif port["weaknesses"]:
        port["risk"] = "amber"
    else:
        port["risk"] = "green"


def remove_weakness(dev, weakness):
    for port in dev["ports"]:
        if weakness in port["weaknesses"]:
            port["weaknesses"].remove(weakness)
            if weakness == "old_version":
                port["cves"] = []
            refresh_risk(port)


def close_port(port):
    port["state"] = "closed"
    port["weaknesses"] = []
    port["cves"] = []
    refresh_risk(port)


def view_for(role, state):
    if role == "blue":
        return state
    devices = []
    ghosts = []
    for dev in state["devices"]:
        if not dev["discovered"]:
            continue
        if dev["hidden_in"] is not None and not dev["revealed"]:
            ghosts.append({"ghost_id": ghost_ids[dev["id"]], "position": dev["position"]})
            continue
        devices.append({key: value for key, value in dev.items() if key != "protections"})
    visible = {dev["id"] for dev in devices}
    red_view = dict(state)
    red_view["devices"] = devices
    red_view["ghosts"] = ghosts
    red_view["firewall"] = [rule for rule in state["firewall"] if set(rule["between"]) <= visible]
    red_view["attacks"] = [attack for attack in state["attacks"] if attack["device_id"] in visible]
    red_view["fixes"] = [fix for fix in state["fixes"] if fix["device_id"] in visible]
    return red_view


def ready(state, role, data, effects):
    state["players"][role]["ready"] = True
    if all(player["ready"] for player in state["players"].values()):
        state["phase"] = "build"
        effects.append({"effect": "match_started"})
    return None


def new_match(state, role, data, effects):
    connected = {name: player["connected"] for name, player in state["players"].items()}
    fresh = build_fake_state()
    for name, is_connected in connected.items():
        fresh["players"][name]["connected"] = is_connected
    state.clear()
    state.update(fresh)
    ghost_ids.clear()
    next_refill.clear()
    effects.append({"effect": "new_match"})
    return None


def place_device(state, role, data, effects):
    dev = find_device(state, data.device_id)
    dev["position"] = data.position.model_dump()
    return None


def buy_protection(state, role, data, effects):
    blue = state["players"]["blue"]
    dev = find_device(state, data.device_id)
    cost = PROTECTION_COST[data.protection]
    if dev["protections"][data.protection]:
        return ("invalid_target", f"{data.protection} is already bought for {data.device_id}")
    if data.protection == "telnet_off" and find_port(dev, 23) is None:
        return ("invalid_target", f"{data.device_id} has no telnet")
    if data.protection == "stream_auth" and data.device_id != "camera":
        return ("invalid_target", "stream_auth only works on the camera")
    if blue["credits"] < cost:
        return ("not_enough_credits", f"{data.protection} costs {cost}, you have {blue['credits']}")
    blue["credits"] -= cost
    dev["protections"][data.protection] = True
    if data.protection == "password_changed":
        remove_weakness(dev, "factory_login")
    elif data.protection == "telnet_off":
        close_port(find_port(dev, 23))
    elif data.protection == "firmware_updated":
        remove_weakness(dev, "old_version")
    elif data.protection == "stream_auth":
        remove_weakness(dev, "no_auth")
    return None


def confirm_device(state, role, data, effects):
    if find_device(state, data.device_id)["position"] is None:
        return ("bad_request", f"Place {data.device_id} first")
    return None


def hide_device(state, role, data, effects):
    if data.device_id == "router":
        return ("invalid_target", "HQ cannot be hidden")
    dev = find_device(state, data.device_id)
    if dev["position"] is None:
        return ("bad_request", f"Place {data.device_id} first")
    for other in state["devices"]:
        if other["id"] != dev["id"] and other["hidden_in"] == data.hidden_in:
            return ("invalid_target", f"Something is already hidden in the {data.hidden_in}")
    dev["hidden_in"] = data.hidden_in
    if dev["id"] not in ghost_ids:
        ghost_ids[dev["id"]] = f"ghost-{secrets.token_hex(3)}"
    return None


def end_phase(state, role, data, effects):
    if state["phase"] == "build":
        missing = [dev["id"] for dev in state["devices"] if dev["position"] is None]
        if missing:
            return ("bad_request", f"Place every device first: {', '.join(missing)}")
        state["phase"] = "hide"
        state["phase_ends_at"] = None
    elif state["phase"] == "hide":
        state["phase"] = "recon"
        state["phase_ends_at"] = now_ms() + RECON_MS
    return None


def reveal_device(state, role, data, effects):
    target = None
    for dev in state["devices"]:
        if ghost_ids.get(dev["id"]) == data.ghost_id and dev["discovered"] and dev["hidden_in"] is not None and not dev["revealed"]:
            target = dev
    if target is None:
        return ("invalid_target", "Unknown ghost")
    if data.label is None:
        red = state["players"]["red"]
        if red["energy"] < TAP_REVEAL_COST:
            return ("not_enough_energy", f"A tap reveal costs {TAP_REVEAL_COST}, you have {red['energy']}")
        red["energy"] -= TAP_REVEAL_COST
    elif data.confidence is None or data.label != target["hidden_in"] or data.confidence < REVEAL_MIN_CONFIDENCE:
        return ("invalid_target", "Nothing found there")
    target["revealed"] = True
    effects.append({"effect": "device_revealed", "ghost_id": data.ghost_id, "device_id": target["id"]})
    return None


def play_card(state, role, data, effects):
    red = state["players"]["red"]
    cost = CARD_COST[data.card]
    if state["phase"] == "recon" and data.card != "scout_drone":
        return ("wrong_phase", "Attacks start in battle, only scout_drone during recon")
    if data.card == "scout_drone":
        if red["energy"] < cost:
            return ("not_enough_energy", f"scout_drone costs {cost}, you have {red['energy']}")
        red["energy"] -= cost
        for dev in state["devices"]:
            dev["discovered"] = True
            dev["last_scan_at"] = now_ms()
        return None
    if data.device_id is None or data.port is None:
        return ("bad_request", f"{data.card} needs device_id and port")
    visible = {dev["id"] for dev in view_for("red", state)["devices"]}
    if data.device_id not in visible:
        return ("invalid_target", "Unknown device")
    dev = find_device(state, data.device_id)
    if dev["status"] != "online":
        return ("device_unavailable", f"{data.device_id} is {dev['status']}")
    port = find_port(dev, data.port)
    if port is None or port["state"] != "open":
        return ("invalid_target", f"No open port {data.port} on {data.device_id}")
    needed = CARD_WEAKNESS.get(data.card)
    if needed is not None and needed not in port["weaknesses"]:
        return ("weakness_missing", f"{data.card} needs {needed} on that port")
    if red["energy"] < cost:
        return ("not_enough_energy", f"{data.card} costs {cost}, you have {red['energy']}")
    red["energy"] -= cost
    started = now_ms()
    state["attacks"].append({
        "id": f"atk-{len(state['attacks']) + 1}",
        "card": data.card,
        "device_id": data.device_id,
        "port": data.port,
        "started_at": started,
        "lands_at": started + ATTACK_DELAY_MS,
        "status": "pending",
    })
    return None


def apply_defence(state, role, data, effects):
    blue = state["players"]["blue"]
    cost = DEFENCE_COST[data.defence]
    dev = find_device(state, data.device_id)
    port = None
    if data.defence == "lock_gate":
        if data.port is None:
            return ("bad_request", "lock_gate needs a port")
        port = find_port(dev, data.port)
        if port is None or port["state"] != "open":
            return ("invalid_target", f"No open port {data.port} on {data.device_id}")
    if data.defence == "stream_password" and data.device_id != "camera":
        return ("invalid_target", "stream_password only works on the camera")
    if data.defence == "firewall":
        if data.between is None or data.between[0] == data.between[1]:
            return ("bad_request", "firewall needs two different devices in between")
        if any(set(rule["between"]) == set(data.between) for rule in state["firewall"]):
            return ("invalid_target", "That firewall rule already exists")
    if blue["credits"] < cost:
        return ("not_enough_credits", f"{data.defence} costs {cost}, you have {blue['credits']}")
    blue["credits"] -= cost
    if data.defence == "lock_gate":
        close_port(port)
        for attack in state["attacks"]:
            if attack["device_id"] == dev["id"] and attack["port"] == port["port"] and attack["status"] == "pending":
                attack["status"] = "blocked"
                effects.append({"effect": "attack_blocked", "attack_id": attack["id"], "device_id": dev["id"], "port": port["port"]})
    elif data.defence == "change_guards":
        dev["protections"]["password_changed"] = True
        remove_weakness(dev, "factory_login")
    elif data.defence == "rebuild_walls":
        dev["protections"]["firmware_updated"] = True
        remove_weakness(dev, "old_version")
    elif data.defence == "stream_password":
        dev["protections"]["stream_auth"] = True
        remove_weakness(dev, "no_auth")
    elif data.defence == "firewall":
        state["firewall"].append({"id": f"fw-{len(state['firewall']) + 1}", "between": list(data.between)})
    elif data.defence == "rebuild":
        dev["owner"] = "blue"
        dev["health"] = dev["max_health"]
    elif data.defence == "quarantine":
        dev["status"] = "quarantined"
        dev["status_until"] = now_ms() + QUARANTINE_MS
    fix_id = f"fix-{len(state['fixes']) + 1}"
    state["fixes"].append({
        "id": fix_id,
        "defence": data.defence,
        "device_id": data.device_id,
        "port": data.port,
        "started_at": now_ms(),
        "status": "confirmed",
    })
    effects.append({"effect": "fix_confirmed", "fix_id": fix_id, "device_id": data.device_id, "port": data.port})
    return None


def end_match(state, winner, effects):
    state["winner"] = winner
    state["phase"] = "report"
    state["phase_ends_at"] = None
    effects.append({"effect": "match_over", "winner": winner})


def land_attack(state, attack, effects):
    attack["status"] = "landed"
    dev = find_device(state, attack["device_id"])
    if attack["card"] == "artillery":
        dev["health"] = max(0, dev["health"] - ARTILLERY_DAMAGE)
    else:
        dev["owner"] = "red"
    effects.append({"effect": "attack_landed", "attack_id": attack["id"], "device_id": dev["id"]})
    if dev["id"] == "router" and dev["owner"] == "red" and state["winner"] is None:
        end_match(state, "red", effects)


def refill(state, now):
    changed = False
    for role, every in REFILL_EVERY_MS.items():
        if role not in next_refill:
            next_refill[role] = now + every
        if now < next_refill[role]:
            continue
        next_refill[role] = now + every
        player = state["players"][role]
        key = RESOURCE[role]
        if player[key] < player[f"{key}_max"]:
            player[key] += 1
            changed = True
    return changed


def tick(state, now, effects):
    if state["winner"] is not None:
        return False
    changed = False
    for attack in state["attacks"]:
        if attack["status"] == "pending" and attack["lands_at"] <= now:
            land_attack(state, attack, effects)
            changed = True
    if state["winner"] is not None:
        return True
    for dev in state["devices"]:
        if dev["status_until"] is not None and dev["status_until"] <= now:
            dev["status"] = "online"
            dev["status_until"] = None
            effects.append({"effect": "device_online", "device_id": dev["id"]})
            changed = True
    ends_at = state["phase_ends_at"]
    if ends_at is not None and now >= ends_at:
        if state["phase"] == "recon":
            state["phase"] = "battle"
            state["phase_ends_at"] = now + BATTLE_MS
        elif state["phase"] == "battle":
            end_match(state, "blue", effects)
        changed = True
    if state["phase"] == "battle" and refill(state, now):
        changed = True
    return changed


EFFECTS = {
    "ready": ready,
    "new_match": new_match,
    "place_device": place_device,
    "buy_protection": buy_protection,
    "confirm_device": confirm_device,
    "hide_device": hide_device,
    "end_phase": end_phase,
    "reveal_device": reveal_device,
    "play_card": play_card,
    "apply_defence": apply_defence,
}