
import os
import hmac

from fastapi import FastAPI, HTTPException, Header, Depends
from pydantic import BaseModel, Field

from scanner import scan_targets, scan_single_port
from parser import parse_nmap_xml
from security_rules import analyze_port, check_card, check_fix
from credential_checker import verify_default_credentials


app = FastAPI(
    title="IoT-Siege Security Engine",
    docs_url=None,
    redoc_url=None,
    openapi_url=None
)


# --------------------------------------------------
# 1. INTERNAL AUTHENTICATION
# --------------------------------------------------

def verify_internal_key(
    x_internal_key: str | None = Header(
        default=None,
        alias="X-Internal-Key"
    )
):
    expected_key = os.getenv("INTERNAL_KEY")

    if not expected_key:
        raise HTTPException(
            status_code=503,
            detail={"error": "internal_key_not_configured"}
        )

    if not x_internal_key or not hmac.compare_digest(
        x_internal_key, expected_key
    ):
        raise HTTPException(
            status_code=401,
            detail={"error": "unauthorized"}
        )


# --------------------------------------------------
# 2. REQUEST MODELS
# --------------------------------------------------

class ScanRequest(BaseModel):
    targets: list[str]


class CardRequest(BaseModel):
    card: str
    ip: str
    port: int = Field(ge=1, le=65535)


class FixRequest(BaseModel):
    fix: str
    ip: str
    port: int = Field(ge=1, le=65535)


# --------------------------------------------------
# 3. PORT ANALYSIS WITH CREDENTIAL VERIFICATION
# --------------------------------------------------

def analyze_scanned_port(raw_port, ip, port):

    protections = {}

    if (
        raw_port["state"] == "open"
        and raw_port["service"] in ("telnet", "ssh")
    ):
        protections["factory_login_verified"] = (
            verify_default_credentials(
                ip,
                raw_port["service"],
                port
            )
        )

    return analyze_port(raw_port, protections)


# --------------------------------------------------
# 4. ERROR HANDLING
# --------------------------------------------------

def handle_value_error(error):

    if "out_of_scope" in str(error):
        raise HTTPException(
            status_code=403,
            detail={"error": "out_of_scope"}
        )

    raise HTTPException(
        status_code=400,
        detail={"error": "invalid_request"}
    )


# --------------------------------------------------
# 5. NETWORK SCAN
# --------------------------------------------------

@app.post(
    "/scan",
    dependencies=[Depends(verify_internal_key)]
)
def scan(request: ScanRequest):

    try:
        xml_file = scan_targets(request.targets)
        return parse_nmap_xml(xml_file)

    except ValueError as error:
        handle_value_error(error)

    except Exception:
        raise HTTPException(
            status_code=500,
            detail={"error": "scan_failed"}
        )


# --------------------------------------------------
# 6. ATTACK CARD VALIDATION
# --------------------------------------------------

@app.post(
    "/check/card",
    dependencies=[Depends(verify_internal_key)]
)
def card_check(request: CardRequest):

    try:
        raw_port = scan_single_port(
            request.ip,
            request.port
        )

        analyzed_port = analyze_scanned_port(
            raw_port,
            request.ip,
            request.port
        )

        return check_card(
            request.card,
            analyzed_port
        )

    except ValueError as error:
        handle_value_error(error)

    except Exception:
        raise HTTPException(
            status_code=500,
            detail={"error": "card_check_failed"}
        )


# --------------------------------------------------
# 7. DEFENCE VERIFICATION
# --------------------------------------------------

@app.post(
    "/check/fix",
    dependencies=[Depends(verify_internal_key)]
)
def fix_check(request: FixRequest):

    try:
        # Re-scan the port after the Lab applies the fix.
        raw_port = scan_single_port(
            request.ip,
            request.port
        )

        analyzed_port = analyze_scanned_port(
            raw_port,
            request.ip,
            request.port
        )

        result = check_fix(
            request.fix,
            analyzed_port
        )

        return {
            "confirmed": result["confirmed"],
            "port": analyzed_port
        }

    except ValueError as error:
        handle_value_error(error)

    except Exception:
        raise HTTPException(
            status_code=500,
            detail={"error": "fix_check_failed"}
        )
