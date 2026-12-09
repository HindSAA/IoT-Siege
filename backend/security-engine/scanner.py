
import subprocess
from network_security import validate_target


def scan_targets(targets, output_file="scans/service_versions.xml"):

    # Validate every target BEFORE running Nmap
    for ip in targets:
        result = validate_target(ip)

        if not result["allowed"]:
            raise ValueError(
                f"Target {ip} rejected: {result['reason']}"
            )

    # All targets are inside the authorized lab subnet
    command = [
        "sudo", "nmap",
        "-sS", "-sV",
        "-p", "22,23,53,80,554",
        "-oX", output_file
    ] + targets

    subprocess.run(command, check=True)

    return output_file


if __name__ == "__main__":

    devices = [
        "172.28.56.1",
        "172.28.56.12",
        "172.28.56.13",
        "172.28.56.14"
    ]

    try:
        result = scan_targets(devices)
        print("Scan completed:", result)

    except (ValueError, subprocess.CalledProcessError) as error:
        print("Scan failed:", error)
