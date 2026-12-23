import asyncio
import os

import httpx

from app.engine import engine_enabled, verify_fix

LAB_URL = os.environ.get("LAB_URL", "")
LAB_KEY = os.environ.get("LAB_INTERNAL_KEY", "")
LAB_TIMEOUT_SECONDS = 30
DEVICE_IDS = ("router", "camera", "plug", "speaker")
LOGIN_PORTS = {"speaker": 22}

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


def device_snapshot(state, device_id):
    for dev in state["devices"]:
        if dev["id"] == device_id:
            protections = dict(dev["protections"])
            closed = [port["port"] for port in dev["ports"] if port["state"] != "open"]
            if protections.get("telnet_off"):
                closed = [port for port in closed if port != 23]
            return protections, closed
    return None


async def restore_device(device_id, protections, closed_ports):
    async with lab_lock:
        if not await post_to_lab(f"/devices/{device_id}/rebuild", {"protections": protections}):
            return
        for port in closed_ports:
            await post_to_lab(f"/devices/{device_id}/apply", {"fix": "close_port", "port": port})


def restore_later(state, device_id):
    snapshot = device_snapshot(state, device_id)
    if snapshot is not None:
        in_background(restore_device(device_id, *snapshot))


def device_ip(state, device_id):
    for dev in state["devices"]:
        if dev["id"] == device_id:
            return dev["ip"]
    return None


def check_for(device_id, fix):
    if fix["fix"] == "close_port":
        return ("lock_gate", fix["port"])
    if fix["fix"] == "telnet_off":
        return ("lock_gate", 23)
    if fix["fix"] == "password_changed":
        return ("change_guards", LOGIN_PORTS.get(device_id, 23))
    return None


async def apply_then_verify(device_id, ip, fix):
    applied = await call_lab(f"/devices/{device_id}/apply", fix)
    check = check_for(device_id, fix)
    if applied and check is not None and ip is not None and engine_enabled():
        await verify_fix(check[0], device_id, ip, check[1])


def tell_lab(state, action, data, effects):
    if not lab_enabled():
        return
    if any(effect["effect"] == "match_started" for effect in effects):
        in_background(fresh_lab())
        return
    fix = None
    if action == "buy_protection":
        fix = {"fix": data.protection}
    elif action == "apply_defence":
        if data.defence == "change_guards":
            fix = {"fix": "password_changed"}
        elif data.defence == "rebuild_walls":
            fix = {"fix": "firmware_updated"}
        elif data.defence == "stream_password":
            fix = {"fix": "stream_auth"}
        elif data.defence == "lock_gate":
            fix = {"fix": "close_port", "port": data.port}
        elif data.defence == "rebuild":
            restore_later(state, data.device_id)
        elif data.defence == "quarantine":
            in_background(call_lab(f"/devices/{data.device_id}/quarantine"))
    if fix is not None:
        in_background(apply_then_verify(data.device_id, device_ip(state, data.device_id), fix))


def tell_lab_clock(state, effects):
    if not lab_enabled():
        return
    for effect in effects:
        if effect["effect"] == "device_online":
            restore_later(state, effect["device_id"])