import time

from app.actions import public_rules

WEAK = {"password_changed": False, "telnet_off": False, "firmware_updated": False, "stream_auth": False}


def port(number, service, version, risk, weaknesses, cves=None):
    return {
        "port": number,
        "service": service,
        "version": version,
        "state": "open",
        "risk": risk,
        "weaknesses": weaknesses,
        "cves": cves or [],
    }


def device(device_id, name, ip, ports):
    return {
        "id": device_id,
        "type": device_id,
        "name": name,
        "ip": ip,
        "owner": "blue",
        "status": "online",
        "status_until": None,
        "health": 100,
        "max_health": 100,
        "position": None,
        "hidden_in": None,
        "revealed": False,
        "discovered": False,
        "protections": dict(WEAK),
        "ports": ports,
        "last_scan_at": None,
    }


def build_fake_state():
    return {
        "match_id": f"fake-{int(time.time())}",
        "phase": "lobby",
        "phase_ends_at": None,
        "players": {
            "blue": {"connected": False, "ready": False, "credits": 10, "credits_max": 10},
            "red": {"connected": False, "ready": False, "energy": 10, "energy_max": 10},
        },
        "devices": [
            device("router", "HQ", "172.28.56.1", [
                port(23, "telnet", "BusyBox telnetd", "red", ["factory_login"]),
                port(53, "dns", "dnsmasq 2.90", "green", []),
                port(80, "http", None, "amber", ["plain_http"]),
            ]),
            device("camera", "Watchtower", "172.28.56.12", [
                port(23, "telnet", "BusyBox telnetd", "red", ["factory_login"]),
                port(80, "http", None, "amber", ["plain_http"]),
                port(554, "rtsp", "live555 2018.08.28", "amber", ["no_auth", "old_version"], [{"id": "CVE-XXXX-XXXXX", "cvss": 9.8}]),
            ]),
            device("plug", "Power station", "172.28.56.13", [
                port(23, "telnet", "BusyBox telnetd", "red", ["factory_login"]),
                port(80, "http", None, "amber", ["plain_http"]),
            ]),
            device("speaker", "Radio tower", "172.28.56.14", [
                port(22, "ssh", "OpenSSH 9.7", "red", ["factory_login"]),
                port(80, "http", None, "amber", ["plain_http"]),
            ]),
        ],
        "firewall": [],
        "attacks": [],
        "fixes": [],
        "winner": None,
        "rules": public_rules(),
    }