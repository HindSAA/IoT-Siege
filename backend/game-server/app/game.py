import time

from app.actions import CARD_COST, CARD_WEAKNESS, DEFENCE_COST
from app.fake_state import GHOST_IDS

ATTACK_DELAY_MS = 15000
QUARANTINE_MS = 20000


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


def view_for(role, state):
    if role == "blue":
        return state
    devices = []
    ghosts = []
    for dev in state["devices"]:
        if not dev["discovered"]:
            continue
        if dev["hidden_in"] is not None and not dev["revealed"]:
            ghosts.append({"ghost_id": GHOST_IDS[dev["id"]], "position": dev["position"]})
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


def play_card(state, data):
    red = state["players"]["red"]
    cost = CARD_COST[data.card]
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


def remove_weakness(dev, weakness):
    for port in dev["ports"]:
        if weakness in port["weaknesses"]:
            port["weaknesses"].remove(weakness)
            if weakness == "old_version":
                port["cves"] = []


def apply_defence(state, data):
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
        port["state"] = "closed"
        port["risk"] = "green"
        port["weaknesses"] = []
        port["cves"] = []
        for attack in state["attacks"]:
            if attack["device_id"] == dev["id"] and attack["port"] == port["port"] and attack["status"] == "pending":
                attack["status"] = "blocked"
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
    state["fixes"].append({
        "id": f"fix-{len(state['fixes']) + 1}",
        "defence": data.defence,
        "device_id": data.device_id,
        "port": data.port,
        "started_at": now_ms(),
        "status": "confirmed",
    })
    return None


EFFECTS = {
    "play_card": play_card,
    "apply_defence": apply_defence,
}