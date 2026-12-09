
import xml.etree.ElementTree as ET
import json
import time

from security_rules import analyze_port


DEVICE_PORTS = {
    "172.28.56.1": {
        23: "telnet",
        53: "dns",
        80: "http"
    },
    "172.28.56.12": {
        23: "telnet",
        80: "http",
        554: "rtsp"
    },
    "172.28.56.13": {
        23: "telnet",
        80: "http"
    },
    "172.28.56.14": {
        22: "ssh",
        80: "http"
    }
}


def parse_nmap_xml(filename):
    tree = ET.parse(filename)
    root = tree.getroot()

    results = []

    for host in root.findall("host"):

        # Get the IPv4 address
        ip = None

        for address in host.findall("address"):
            if address.get("addrtype") == "ipv4":
                ip = address.get("addr")
                break

        if ip not in DEVICE_PORTS:
            continue

        # Index scanned ports by port number and protocol
        scanned_ports = {}

        for port in host.findall(".//port"):
            key = (
                int(port.get("portid")),
                port.get("protocol")
            )
            scanned_ports[key] = port

        ports = []

        # Keep only ports assigned to this device
        for port_number, service_name in DEVICE_PORTS[ip].items():

            if port_number == 53 and ip == "172.28.56.1":
                # DNS is scanned using TCP and UDP
                candidates = [
                    scanned_ports.get((53, "tcp")),
                    scanned_ports.get((53, "udp"))
                ]
            else:
                candidates = [
                    scanned_ports.get((port_number, "tcp"))
                ]

            candidates = [p for p in candidates if p is not None]

            # Prefer a confirmed open result
            open_ports = [
                p for p in candidates
                if p.find("state") is not None
                and p.find("state").get("state") == "open"
            ]

            selected = open_ports[0] if open_ports else (
                candidates[0] if candidates else None
            )

            state = "open" if open_ports else "closed"
            version = None

            if selected is not None and state == "open":
                service = selected.find("service")

                if service is not None:
                    product = service.get("product")
                    detected_version = service.get("version")

                    if product and detected_version:
                        version = product + " " + detected_version
                    elif product:
                        version = product
                    elif detected_version:
                        version = detected_version

            # Build the basic port information
            port_info = {
                "port": port_number,
                "service": service_name,
                "version": version,
                "state": state
            }

            # Analyze the port and add its security information
            analyzed_port = analyze_port(port_info)

            ports.append(analyzed_port)

        results.append({
            "ip": ip,
            "ports": ports,
            "scanned_at": int(time.time() * 1000)
        })

    return results


if __name__ == "__main__":
    filename = "scans/service_versions.xml"
    data = parse_nmap_xml(filename)
    print(json.dumps(data, indent=4))

