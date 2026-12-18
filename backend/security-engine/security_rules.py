
from functools import lru_cache

from cve_matcher import search_cves_by_cpe


# --------------------------------------------------
# 1. CVE MATCHING USING NVD
# --------------------------------------------------

@lru_cache(maxsize=100)
def get_cves_for_version(service, version):
    """Retrieve CVEs for supported, identified software versions."""

    if not version:
        return []

    if service == "dns" and "dnsmasq 2.90" in version.lower():

        cpe = (
            "cpe:2.3:a:thekelleys:dnsmasq:2.90:"
            "*:*:*:*:*:*:*"
        )

        try:
            return search_cves_by_cpe(cpe)

        except RuntimeError as error:
            print(f"NVD lookup failed: {error}")
            return []

    return []


# --------------------------------------------------
# 2. PORT ANALYSIS
# --------------------------------------------------

def analyze_port(port, protections=None):

    if protections is None:
        protections = {}

    weaknesses = []

    state = port["state"]
    service = port["service"]
    version = port["version"]

    if state == "open":

        # Factory credentials must be explicitly verified.
        if service in ("telnet", "ssh"):
            if protections.get("factory_login_verified", False):
                weaknesses.append("factory_login")

        # HTTP does not provide transport encryption.
        if service == "http":
            weaknesses.append("plain_http")

        # RTSP authentication must be verified separately.
        if service == "rtsp":
            if not protections.get("stream_auth", False):
                weaknesses.append("no_auth")

    # Retrieve CVE candidates for supported versions.
    cves = get_cves_for_version(service, version)

    if cves:
        weaknesses.append("old_version")

    # Risk classification.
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


# --------------------------------------------------
# 3. ATTACK CARD VALIDATION
# --------------------------------------------------

def check_card(card, port):

    weaknesses = port.get("weaknesses", [])
    state = port.get("state")

    requirements = {
        "drone_swarm": "factory_login",
        "sapper": "old_version",
        "spy": "plain_http"
    }

    # Artillery requires any open port.
    if card == "artillery":

        allowed = state == "open"

        return {
            "allowed": allowed,
            "weakness": None,
            "reason": (
                "Open port available for damage"
                if allowed else "Port is closed"
            )
        }

    # Reject unknown cards.
    if card not in requirements:

        return {
            "allowed": False,
            "weakness": None,
            "reason": "Unknown attack card"
        }

    # Check the required weakness.
    required_weakness = requirements[card]

    allowed = (
        state == "open"
        and required_weakness in weaknesses
    )

    return {
        "allowed": allowed,
        "weakness": required_weakness,
        "reason": (
            "Required weakness found"
            if allowed else "Required weakness not found"
        )
    }


# --------------------------------------------------
# 4. DEFENCE / FIX VERIFICATION
# --------------------------------------------------

def check_fix(fix, port):

    weaknesses = port.get("weaknesses", [])
    state = port.get("state")

    requirements = {
        "change_guards": "factory_login",
        "rebuild_walls": "old_version",
        "stream_password": "no_auth"
    }

    # Lock Gate: the port must be closed.
    if fix == "lock_gate":

        confirmed = state == "closed"

    # Other fixes: the corresponding weakness must disappear.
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
        "reason": (
            "Fix verified"
            if confirmed else "Fix not verified"
        )
    }

