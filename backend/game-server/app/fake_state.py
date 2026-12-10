import time

GHOST_IDS = {"camera": "ghost-1", "speaker": "ghost-2"}


def port(number, service, version, state, risk, weaknesses, cves=None):
    return {
        "port": number,
        "service": service,
        "version": version,
        "state": state,
        "risk": risk,
        "weaknesses": weaknesses,
        "cves": cves or [],
    }


def device(device_id, name, ip, owner, position, hidden_in, discovered, protections, ports, last_scan_at, status="online", status_until=None, health=100):
    return {
        "id": device_id,
        "type": device_id,
        "name": name,
        "ip": ip,
        "owner": owner,
        "status": status,
        "status_until": status_until,
        "health": health,
        "max_health": 100,
        "position": position,
        "hidden_in": hidden_in,
        "revealed": False,
        "discovered": discovered,
        "protections": protections,
        "ports": ports,
        "last_scan_at": last_scan_at,
    }


def build_fake_state():
    now = int(time.time() * 1000)
    scanned = now - 60000
    return {
        "match_id": "fake-001",
        "phase": "battle",
        "phase_ends_at": now + 300000,
        "players": {
            "blue": {"connected": False, "credits": 4, "credits_max": 10},
            "red": {"connected": False, "energy": 7, "energy_max": 10},
        },
        "devices": [
            device(
                "router", "HQ", "172.28.56.1", "blue",
                {"x": 0.0, "y": 0.0, "z": -1.0, "rot_y": 0},
                None, True,
                {"password_changed": True, "telnet_off": False, "firmware_updated": False, "stream_auth": False},
                [
                    port(23, "telnet", "BusyBox telnetd 1.36", "open", "amber", []),
                    port(53, "dns", "dnsmasq 2.90", "open", "green", []),
                    port(80, "http", "lighttpd 1.4.76", "open", "amber", ["plain_http"]),
                ],
                scanned,
            ),
            device(
                "camera", "Watchtower", "172.28.56.23", "blue",
                {"x": 0.6, "y": 0.0, "z": -1.2, "rot_y": 90},
                "clock", True,
                {"password_changed": False, "telnet_off": False, "firmware_updated": False, "stream_auth": False},
                [
                    port(23, "telnet", "BusyBox telnetd 1.30", "open", "red", ["factory_login"]),
                    port(80, "http", "lighttpd 1.4.45", "open", "amber", ["plain_http"]),
                    port(554, "rtsp", "live555 2018.08.28", "open", "red", ["no_auth", "old_version"], [{"id": "CVE-XXXX-XXXXX", "cvss": 9.8}]),
                ],
                scanned,
            ),
            device(
                "plug", "Power station", "172.28.56.30", "red",
                {"x": -0.5, "y": 0.0, "z": -0.8, "rot_y": 0},
                None, True,
                {"password_changed": False, "telnet_off": False, "firmware_updated": False, "stream_auth": False},
                [
                    port(23, "telnet", "BusyBox telnetd 1.30", "open", "red", ["factory_login"]),
                    port(80, "http", "lighttpd 1.4.45", "open", "amber", ["plain_http"]),
                ],
                scanned,
                health=40,
            ),
            device(
                "speaker", "Radio tower", "172.28.56.40", "blue",
                {"x": -0.9, "y": 0.4, "z": -1.5, "rot_y": 180},
                "potted plant", False,
                {"password_changed": False, "telnet_off": False, "firmware_updated": False, "stream_auth": False},
                [
                    port(22, "ssh", "Dropbear sshd 2019.78", "open", "red", ["factory_login"]),
                    port(80, "http", None, "closed", "green", []),
                ],
                None,
                status="quarantined",
                status_until=now + 20000,
            ),
        ],
        "firewall": [{"id": "fw-1", "between": ["plug", "speaker"]}],
        "attacks": [
            {
                "id": "atk-1",
                "card": "spy",
                "device_id": "router",
                "port": 80,
                "started_at": now,
                "lands_at": now + 15000,
                "status": "pending",
            }
        ],
        "fixes": [],
        "winner": None,
    }