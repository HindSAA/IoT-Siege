
import ipaddress

LAB_NETWORK = ipaddress.ip_network("172.28.56.0/24")


def validate_target(ip):
    try:
        target = ipaddress.ip_address(ip)

        if target not in LAB_NETWORK:
            return {
                "allowed": False,
                "reason": "out_of_scope"
            }

        return {
            "allowed": True,
            "reason": "Target is inside the lab network"
        }

    except ValueError:
        return {
            "allowed": False,
            "reason": "Invalid IP address"
        }
