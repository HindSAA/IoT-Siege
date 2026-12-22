import asyncio
import os

import httpx

ENGINE_URL = os.environ.get("ENGINE_URL", "")
ENGINE_KEY = os.environ.get("ENGINE_KEY", "")
ENGINE_TIMEOUT_SECONDS = 30
VERIFY_DELAY_SECONDS = float(os.environ.get("VERIFY_DELAY_SECONDS", "1.5"))

reporter = None


def engine_enabled():
    return bool(ENGINE_URL and ENGINE_KEY)


def set_reporter(callback):
    global reporter
    reporter = callback


def start_engine():
    if engine_enabled():
        print("engine: connected, real lab fixes are double-checked by a real scan")
    else:
        print("engine: ENGINE_URL or ENGINE_KEY not set, fixes are not double-checked")


async def verify_fix(check, device_id, ip, port):
    await asyncio.sleep(VERIFY_DELAY_SECONDS)
    try:
        async with httpx.AsyncClient(base_url=ENGINE_URL, timeout=ENGINE_TIMEOUT_SECONDS) as client:
            response = await client.post(
                "/check/fix",
                json={"fix": check, "ip": ip, "port": port},
                headers={"X-Internal-Key": ENGINE_KEY},
            )
    except httpx.HTTPError as error:
        print(f"engine /check/fix: unreachable ({type(error).__name__}), the game keeps running without it")
        return
    if response.status_code != 200:
        print(f"engine /check/fix: {response.status_code} {response.text[:200]!r}")
        return
    try:
        answer = response.json()
    except ValueError:
        print("engine /check/fix: the answer is not JSON")
        return
    if not isinstance(answer, dict):
        print("engine /check/fix: unexpected answer")
        return
    verified = answer.get("confirmed") is True
    print(f"engine /check/fix {check} on {device_id} port {port}: {'verified' if verified else 'NOT verified'}")
    if reporter is not None:
        await reporter({"effect": "fix_verified", "device_id": device_id, "port": port, "check": check, "verified": verified})