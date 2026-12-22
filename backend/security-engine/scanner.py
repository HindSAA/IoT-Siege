
import os
import tempfile
import subprocess
import xml.etree.ElementTree as ET

from network_security import validate_target

BASE_DIR = os.path.dirname(os.path.abspath(__file__))
SCAN_DIR = os.path.join(BASE_DIR, "scans")

# Ports used by the IoT-Siege devices.
LAB_PORTS = "22,23,53,80,554"


def validate_ip(ip):
    result = validate_target(ip)

    if not result["allowed"]:
        raise ValueError(f"Target rejected: {result['reason']}")


def validate_targets(targets):
    if not isinstance(targets, list) or not targets:
        raise ValueError("Targets must be a non-empty list")

    for ip in targets:
        validate_ip(ip)


def run_nmap(command, timeout=55):
    try:
        return subprocess.run(
            command,
            capture_output=True,
            text=True,
            check=True,
            timeout=timeout
        )
    except subprocess.CalledProcessError as error:
        raise RuntimeError(f"Nmap failed: {error.stderr}")
    except subprocess.TimeoutExpired:
        raise RuntimeError("Nmap scan timed out")
    except FileNotFoundError:
        raise RuntimeError("Nmap is not installed")


def scan_targets(targets):
    validate_targets(targets)
    os.makedirs(SCAN_DIR, exist_ok=True)

    fd, output_file = tempfile.mkstemp(
        prefix="scan_",
        suffix=".xml",
        dir=SCAN_DIR
    )
    os.close(fd)

    command = [
        "nmap",
        "-n",
        "-sT",
        "-sV",
        "--version-light",
        "-T4",
        "--max-retries", "1",
        "-p", LAB_PORTS,
        "-oX", output_file
    ] + targets

    try:
        run_nmap(command, timeout=55)
        return output_file
    except Exception:
        if os.path.exists(output_file):
            os.remove(output_file)
        raise


def scan_single_port(ip, port):
    validate_ip(ip)

    if not isinstance(port, int) or not 1 <= port <= 65535:
        raise ValueError("Invalid port number")

    command = [
        "nmap",
        "-n",
        "-sT",
        "-sV",
        "--version-light",
        "-T4",
        "--max-retries", "1",
        "-p", str(port),
        "-oX", "-",
        ip
    ]

    output = run_nmap(command, timeout=20)

    try:
        root = ET.fromstring(output.stdout)
    except ET.ParseError:
        raise RuntimeError("Invalid Nmap XML output")

    scanned_port = root.find(".//port")

    if scanned_port is None:
        return {
            "port": port,
            "service": None,
            "version": None,
            "state": "closed"
        }

    state_element = scanned_port.find("state")
    state = (
        state_element.get("state")
        if state_element is not None else "unknown"
    )

    service_element = scanned_port.find("service")
    service = (
        service_element.get("name")
        if service_element is not None else None
    )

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
