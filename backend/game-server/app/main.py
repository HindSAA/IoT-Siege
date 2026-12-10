import asyncio
import hmac
import json
import os
import time
from typing import Literal

from fastapi import FastAPI, WebSocket, WebSocketDisconnect, status
from pydantic import BaseModel, ConfigDict, Field, ValidationError

from app.fake_state import GHOST_IDS, build_fake_state

app = FastAPI(docs_url=None, redoc_url=None, openapi_url=None)

HELLO_TIMEOUT_SECONDS = float(os.environ.get("HELLO_TIMEOUT_SECONDS", "5"))
MIN_TOKEN_LENGTH = 32


def load_token(name):
    token = os.environ.get(name, "")
    if len(token) < MIN_TOKEN_LENGTH:
        raise RuntimeError(f"{name} must be set and at least {MIN_TOKEN_LENGTH} characters long")
    return token


TOKENS = {
    "blue": load_token("BLUE_TOKEN"),
    "red": load_token("RED_TOKEN"),
}
if TOKENS["blue"] == TOKENS["red"]:
    raise RuntimeError("BLUE_TOKEN and RED_TOKEN must be different")

STATE = build_fake_state()

BOTH = {"blue", "red"}

RULES = {
    "ready": (BOTH, {"lobby"}),
    "place_device": ({"blue"}, {"build"}),
    "buy_protection": ({"blue"}, {"build"}),
    "confirm_device": ({"blue"}, {"build"}),
    "hide_device": ({"blue"}, {"hide"}),
    "end_phase": ({"blue"}, {"build", "hide"}),
    "play_card": ({"red"}, {"recon", "battle"}),
    "reveal_device": ({"red"}, {"recon", "battle"}),
    "apply_defence": ({"blue"}, {"battle"}),
    "request_state": (BOTH, None),
}


class ActionMessage(BaseModel):
    model_config = ConfigDict(extra="forbid")

    type: Literal["action"]
    request_id: str = Field(min_length=1, max_length=64, pattern=r"^[A-Za-z0-9_-]+$")
    action: Literal[tuple(RULES)]
    data: dict


@app.get("/health")
async def health():
    return {"status": "ok"}


def envelope(msg_type, seq, data):
    return json.dumps({
        "type": msg_type,
        "seq": seq,
        "server_time": int(time.time() * 1000),
        "data": data,
    })


def find_role(token):
    for role, expected in TOKENS.items():
        if hmac.compare_digest(token.encode(), expected.encode()):
            return role
    return None


def view_for(role, state):
    if role == "blue":
        return state
    devices = []
    ghosts = []
    for dev in state["devices"]:
        if not dev["discovered"]:
            continue
        if dev["hidden_in"] is not None and not dev["revealed"]:
            ghosts.append({"ghost_id": GHOST_IDS[dev["id"]], "position": dev["position"]})
            continue
        devices.append({key: value for key, value in dev.items() if key != "protections"})
    visible = {dev["id"] for dev in devices}
    red_view = dict(state)
    red_view["devices"] = devices
    red_view["ghosts"] = ghosts
    red_view["firewall"] = [rule for rule in state["firewall"] if set(rule["between"]) <= visible]
    red_view["attacks"] = [attack for attack in state["attacks"] if attack["device_id"] in visible]
    red_view["fixes"] = [fix for fix in state["fixes"] if fix["device_id"] in visible]
    return red_view


class Player:
    def __init__(self, websocket):
        self.websocket = websocket
        self.seq = 0
        self.role = None
        self.seen_requests = set()


async def send_to(player, msg_type, data):
    player.seq += 1
    await player.websocket.send_text(envelope(msg_type, player.seq, data))


async def reject(player, code, message):
    await send_to(player, "error", {"code": code, "message": message})
    await player.websocket.close(code=status.WS_1008_POLICY_VIOLATION)


async def receive_from(player):
    message = await player.websocket.receive()
    if message["type"] == "websocket.disconnect":
        raise WebSocketDisconnect(message.get("code", 1000))
    return message.get("text")


def for_log(text):
    return repr(text[:200])


def describe(error):
    first = error.errors()[0]
    field = ".".join(str(part) for part in first["loc"]) or "message"
    return f"Invalid {field}: {first['msg']}"[:120]


async def fail(player, request_id, code, message):
    await send_to(player, "error", {"request_id": request_id, "code": code, "message": message})


async def handle_action(player, text):
    try:
        msg = ActionMessage.model_validate_json(text)
    except ValidationError as error:
        await fail(player, None, "bad_request", describe(error))
        return
    if msg.request_id in player.seen_requests:
        await fail(player, msg.request_id, "bad_request", "request_id already used")
        return
    player.seen_requests.add(msg.request_id)
    roles, phases = RULES[msg.action]
    if player.role not in roles:
        await fail(player, msg.request_id, "wrong_role", f"{player.role} cannot do {msg.action}")
        return
    if phases is not None and STATE["phase"] not in phases:
        await fail(player, msg.request_id, "wrong_phase", f"{msg.action} is not allowed during {STATE['phase']}")
        return
    await send_to(player, "ack", {"request_id": msg.request_id})
    if msg.action == "request_state":
        await send_to(player, "state", view_for(player.role, STATE))


@app.websocket("/ws")
async def ws_endpoint(websocket: WebSocket):
    await websocket.accept()
    player = Player(websocket)
    try:
        try:
            text = await asyncio.wait_for(receive_from(player), timeout=HELLO_TIMEOUT_SECONDS)
        except TimeoutError:
            await reject(player, "bad_request", "No hello received in time")
            return
        if text is None:
            await reject(player, "bad_request", "Messages must be text")
            return
        try:
            message = json.loads(text)
        except json.JSONDecodeError:
            await reject(player, "bad_request", "Not valid JSON")
            return
        if not isinstance(message, dict) or message.get("type") != "hello" or not isinstance(message.get("token"), str):
            await reject(player, "bad_request", "First message must be hello with a token")
            return
        player.role = find_role(message["token"])
        if player.role is None:
            await reject(player, "bad_token", "Unknown token")
            return
        print(f"{player.role} connected")
        await send_to(player, "ack", {"role": player.role})
        await send_to(player, "state", view_for(player.role, STATE))
        while True:
            text = await receive_from(player)
            if text is None:
                await fail(player, None, "bad_request", "Messages must be text")
                continue
            print(f"{player.role} sent: {for_log(text)}")
            await handle_action(player, text)
    except WebSocketDisconnect:
        print(f"{player.role or 'unknown player'} disconnected")