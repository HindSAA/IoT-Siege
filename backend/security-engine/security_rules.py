def analyze_port(port, protections=None):
    if protections is None:
        protections = {}

    weaknesses = []
    cves = []

    state = port["state"]
    service = port["service"]
    version = port["version"]

    if state == "open":

        if service in ("telnet", "ssh"):
            if not protections.get("password_changed", False):
                weaknesses.append("factory_login")

        if service == "http":
            weaknesses.append("plain_http")

        if service == "rtsp":
            if not protections.get("stream_auth", False):
                weaknesses.append("no_auth")

    if "factory_login" in weaknesses:
        risk = "red"
    elif weaknesses:
        risk = "amber"
    else:
        risk = "green"

    return {
        "port": port["port"],
        "service": service,
        "version": version,
        "state": state,
        "risk": risk,
        "weaknesses": weaknesses,
        "cves": cves
    }

def check_card(card, port):
    weaknesses = port.get("weaknesses", [])
    state = port.get("state")

    requirements = {
        "drone_swarm": "factory_login",
        "sapper": "old_version",
        "spy": "plain_http"
    }

    if card == "artillery":
        allowed = state == "open"
        return {
            "allowed": allowed,
            "weakness": None,
            "reason": "Open port available for damage" if allowed
                      else "Port is closed"
        }

    if card not in requirements:
        return {
            "allowed": False,
            "weakness": None,
            "reason": "Unknown attack card"
        }

    required_weakness = requirements[card]
    allowed = state == "open" and required_weakness in weaknesses

    return {
        "allowed": allowed,
        "weakness": required_weakness,
        "reason": "Required weakness found" if allowed
                  else "Required weakness not found"
    }

def check_fix(fix, port):
    weaknesses = port.get("weaknesses", [])
    state = port.get("state")

    requirements = {
        "change_guards": "factory_login",
        "rebuild_walls": "old_version",
        "stream_password": "no_auth"
    }

    if fix == "lock_gate":
        confirmed = state == "closed"

    elif fix in requirements:
        required_weakness = requirements[fix]
        confirmed = required_weakness not in weaknesses

    else:
        return {
            "confirmed": False,
            "reason": "Unknown fix"
        }

    return {
        "confirmed": confirmed,
        "port": port,
        "reason": "Fix verified" if confirmed
                  else "Fix not verified"
    }
