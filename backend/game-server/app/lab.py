import asyncio
import os

import httpx

LAB_URL = os.environ.get("LAB_URL", "")
LAB_KEY = os.environ.get("LAB_INTERNAL_KEY", "")
LAB_TIMEOUT_SECONDS = 30
DEVICE_IDS = ("router", "camera", "plug", "speaker")

lab_lock = asyncio.Lock()
running = set()


def lab_enabled():
    return bool(LAB_URL and LAB_KEY)


async def post_to_lab(path, body=None):
    try:
        async with httpx.AsyncClient(base_url=LAB_URL, timeout=LAB_TIMEOUT_SECONDS) as client:
            response = await client.post(path, json=body or {}, headers={"X-Internal-Key": LAB_KEY})
    except httpx.HTTPError as error:
        print(f"lab {path}: unreachable ({type(error).__name__}), the game keeps running without it")
        return False
    print(f"lab {path}: {response.status_code} {response.text[:200]!r}")
    return response.status_code == 200


async def call_lab(path, body=None):
    async with lab_lock:
        return await post_to_lab(path, body)


def in_background(job):
    task = asyncio.create_task(job)
    running.add(task)
    task.add_done_callback(running.discard)


async def fresh_lab():
    async with lab_lock:
        if not await post_to_lab("/reset"):
            return
        for device_id in DEVICE_IDS:
            await post_to_lab(f"/devices/{device_id}/start", {"type": device_id})


def start_lab():
    if lab_enabled():
        print("lab: connected, the devices are reset when a match starts")
    else:
        print("lab: LAB_URL or LAB_INTERNAL_KEY not set, playing without the real lab")


def tell_lab(action, data, effects):
    if not lab_enabled():
        return
    if any(effect["effect"] == "match_started" for effect in effects):
        in_background(fresh_lab())
        return
    fix = None
    if action == "buy_protection" and data.protection in ("telnet_off", "password_changed"):
        fix = {"fix": data.protection}
    elif action == "apply_defence" and data.defence == "change_guards":
        fix = {"fix": "password_changed"}
    elif action == "apply_defence" and data.defence == "lock_gate":
        fix = {"fix": "close_port", "port": data.port}
    if fix is not None:
        in_background(call_lab(f"/devices/{data.device_id}/apply", fix))