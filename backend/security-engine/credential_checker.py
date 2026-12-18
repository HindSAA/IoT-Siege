
import os
import pexpect
import ipaddress


# Only allow checks against the four IoT-Siege lab devices.
LAB_NETWORK = ipaddress.ip_network("172.28.56.0/24")

LAB_DEVICES = {
    "172.28.56.1": ("telnet", 23),
    "172.28.56.12": ("telnet", 23),
    "172.28.56.13": ("telnet", 23),
    "172.28.56.14": ("ssh", 22),
}


def verify_default_credentials(ip, service, port):
    """Check lab default credentials on an approved lab service."""

    try:
        address = ipaddress.ip_address(ip)

        if address not in LAB_NETWORK:
            return False

        if ip not in LAB_DEVICES:
            return False

        expected_service, expected_port = LAB_DEVICES[ip]

        if (service, port) != (expected_service, expected_port):
            return False

        username = os.getenv("LAB_DEFAULT_USER")
        password = os.getenv("LAB_DEFAULT_PASS")

        if not username or not password:
            return False

        if service == "telnet":
            child = pexpect.spawn(
                "telnet",
                [ip, str(port)],
                encoding="utf-8",
                timeout=5
            )

        elif service == "ssh":
            child = pexpect.spawn(
                "ssh",
                [
                    "-o", "StrictHostKeyChecking=no",
                    "-o", "UserKnownHostsFile=/dev/null",
                    "-o", "ConnectTimeout=5",
                    f"{username}@{ip}"
                ],
                encoding="utf-8",
                timeout=7
            )

        else:
            return False

        try:
            child.expect(
                r"(?i)(login:|username:|password:)"
            )

            if service == "telnet":
                if "password:" not in child.after.lower():
                    child.sendline(username)
                    child.expect(r"(?i)password:")

            child.sendline(password)

            result = child.expect(
                [
                    r"(?i)(login incorrect|authentication failed|permission denied|access denied)",
                    r"(?m)[#$>]\s*$",
                    r"(?i)welcome to alpine"
                ],
                timeout=7
            )

            return result in (1, 2)

        except (pexpect.TIMEOUT, pexpect.EOF):
            return False

        finally:
            child.close(force=True)

    except (ValueError, OSError, pexpect.ExceptionPexpect):
        return False
