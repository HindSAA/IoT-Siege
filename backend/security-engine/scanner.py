
import os
import subprocess
import xml.etree.ElementTree as ET

from network_security import validate_target


BASE_DIR = os.path.dirname(os.path.abspath(__file__))
SCAN_DIR = os.path.join(BASE_DIR, "scans")


def validate_ip(ip):
    result = validate_target(ip)

    if not result["allowed"]:
        raise ValueError(f"Target rejected: {result['reason']}")


def validate_targets(targets):
    if not isinstance(targets, list) or not targets:
        raise ValueError("Targets must be a non-empty list")

    for ip in targets:
        validate_ip(ip)


def scan_targets(targets):
    validate_targets(targets)

    os.makedirs(SCAN_DIR, exist_ok=True)

    output_file = os.path.join(SCAN_DIR, "service_versions.xml")

    command = [
        "sudo",
        "nmap",
        "-sS",
        "-sV",
        "-p-",
        "-oX",
        output_file
    ] + targets

    try:
        subprocess.run(
            command,
            capture_output=True,
            text=True,
            check=True
        )
    except subprocess.CalledProcessError as error:
        raise RuntimeError(
            f"Nmap scan failed: {error.stderr}"
        )
    except FileNotFoundError:
        raise RuntimeError("Nmap is not installed")

    if not os.path.exists(output_file):
        raise RuntimeError("Nmap XML output was not created")

    return output_file


def scan_single_port(ip, port):
    validate_ip(ip)

    if not isinstance(port, int) or not 1 <= port <= 65535:
        raise ValueError("Invalid port number")

    command = [
        "sudo",
        "nmap",
        "-sS",
        "-sV",
        "-p",
        str(port),
        "-oX",
        "-",
        ip
    ]

    try:
        output = subprocess.run(
            command,
            capture_output=True,
            text=True,
            check=True
        )
    except subprocess.CalledProcessError as error:
        raise RuntimeError(
            f"Nmap single-port scan failed: {error.stderr}"
        )
    except FileNotFoundError:
        raise RuntimeError("Nmap is not installed")

    try:
        root = ET.fromstring(output.stdout)
    except ET.ParseError:
        raise RuntimeError("Invalid Nmap XML output")

    scanned_port = root.find(".//port")

    if scanned_port is None:
        state = "closed"
        service = None
        version = None

    else:
        state_element = scanned_port.find("state")

        state = (
            state_element.get("state")
            if state_element is not None
            else "unknown"
        )

        service_element = scanned_port.find("service")

        service = (
            service_element.get("name")
            if service_element is not None
            else None
        )

        # Normalize Nmap's DNS service name.
        if service == "domain":
            service = "dns"

        version = None

        if service_element is not None:
            product = service_element.get("product")
            detected_version = service_element.get("version")

            if product and detected_version:
                version = f"{product} {detected_version}"
            elif product:
                version = product
            elif detected_version:
                version = detected_version

    return {
        "port": port,
        "service": service,
        "version": version,
        "state": state
    }


if __name__ == "__main__":
    devices = [
        "172.28.56.1",
        "172.28.56.12",
        "172.28.56.13",
        "172.28.56.14"
    ]

    try:
        result = scan_targets(devices)
        print(f"Scan completed. XML saved to: {result}")
    except (ValueError, RuntimeError) as error:
        print(f"Scan error: {error}")
