import asyncio
import hmac
import json
import os
import time
from contextlib import asynccontextmanager

from fastapi import FastAPI, WebSocket, WebSocketDisconnect, status
from pydantic import ValidationError

from app.actions import RULES, ActionMessage
from app.fake_state import build_fake_state
from app.game import EFFECTS, now_ms, tick, view_for
from app.lab import start_lab, tell_lab, tell_lab_clock

HELLO_TIMEOUT_SECONDS = float(os.environ.get("HELLO_TIMEOUT_SECONDS", "5"))
MIN_TOKEN_LENGTH = 32
MAX_CONNECTIONS = 8
RATE_PER_SECOND = float(os.environ.get("RATE_PER_SECOND", "10"))
RATE_BURST = float(os.environ.get("RATE_BURST", "20"))
MAX_DROPPED = 50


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
CONNECTED = {}
open_connections = 0
TICK_SECONDS = 0.5


async def game_clock():
    while True:
        await asyncio.sleep(TICK_SECONDS)
        try:
            effects = []
            if tick(STATE, now_ms(), effects):
                await broadcast_state()
            tell_lab_clock(STATE, effects)
            for effect in effects:
                await broadcast_effect(effect)
        except Exception as error:
            print(f"game clock error: {error!r}")


@asynccontextmanager
async def lifespan(app):
    start_lab()
    clock = asyncio.create_task(game_clock())
    yield
    clock.cancel()


app = FastAPI(lifespan=lifespan, docs_url=None, redoc_url=None, openapi_url=None)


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


class Player:
    def __init__(self, websocket):
        self.websocket = websocket
        self.seq = 0
        self.role = None
        self.seen_requests = set()
        self.lock = asyncio.Lock()
        self.allowance = RATE_BURST
        self.last_check = time.monotonic()
        self.dropped = 0
        self.warned_at = 0.0


def within_rate(player):
    now = time.monotonic()
    player.allowance = min(RATE_BURST, player.allowance + (now - player.last_check) * RATE_PER_SECOND)
    player.last_check = now
    if player.allowance >= 1:
        player.allowance -= 1
        player.dropped = 0
        return True
    player.dropped += 1
    return False


async def send_to(player, msg_type, data):
    async with player.lock:
        player.seq += 1
        await player.websocket.send_text(envelope(msg_type, player.seq, data))


async def broadcast_state():
    for player in list(CONNECTED.values()):
        try:
            await send_to(player, "state", view_for(player.role, STATE))
        except (WebSocketDisconnect, RuntimeError):
            pass


def can_see(role, effect):
    if role == "blue" or "device_id" not in effect:
        return True
    visible = {dev["id"] for dev in view_for("red", STATE)["devices"]}
    return effect["device_id"] in visible


async def broadcast_effect(effect):
    for player in list(CONNECTED.values()):
        if not can_see(player.role, effect):
            continue
        try:
            await send_to(player, "effect", effect)
        except (WebSocketDisconnect, RuntimeError):
            pass


async def join(player):
    old = CONNECTED.get(player.role)
    CONNECTED[player.role] = player
    if old is not None:
        print(f"{player.role} reconnected, closing the old connection")
        try:
            await old.websocket.close(code=status.WS_1008_POLICY_VIOLATION, reason="Replaced by a new connection")
        except RuntimeError:
            pass
    STATE["players"][player.role]["connected"] = True
    await broadcast_state()


async def leave(player):
    if player.role is None or CONNECTED.get(player.role) is not player:
        return
    del CONNECTED[player.role]
    STATE["players"][player.role]["connected"] = False
    if STATE["phase"] == "lobby":
        STATE["players"][player.role]["ready"] = False
    await broadcast_state()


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


def describe(error, prefix=None):
    first = error.errors()[0]
    parts = [prefix] if prefix else []
    parts += [str(part) for part in first["loc"]]
    field = ".".join(parts) or "message"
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
    roles, phases, data_model = RULES[msg.action]
    if player.role not in roles:
        await fail(player, msg.request_id, "wrong_role", f"{player.role} cannot do {msg.action}")
        return
    if phases is not None and STATE["phase"] not in phases:
        await fail(player, msg.request_id, "wrong_phase", f"{msg.action} is not allowed during {STATE['phase']}")
        return
    try:
        data = data_model.model_validate(msg.data)
    except ValidationError as error:
        await fail(player, msg.request_id, "bad_request", describe(error, "data"))
        return
    action_effect = EFFECTS.get(msg.action)
    effects = []
    if action_effect is not None:
        problem = action_effect(STATE, player.role, data, effects)
        if problem is not None:
            code, text = problem
            await fail(player, msg.request_id, code, text)
            return
        tell_lab(STATE, msg.action, data, effects)
    await send_to(player, "ack", {"request_id": msg.request_id})
    if action_effect is not None:
        await broadcast_state()
        for effect in effects:
            await broadcast_effect(effect)
    elif msg.action == "request_state":
        await send_to(player, "state", view_for(player.role, STATE))


@app.websocket("/ws")
async def ws_endpoint(websocket: WebSocket):
    global open_connections
    if open_connections >= MAX_CONNECTIONS:
        await websocket.close(code=status.WS_1013_TRY_AGAIN_LATER)
        return
    open_connections += 1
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
        await join(player)
        while True:
            text = await receive_from(player)
            if not within_rate(player):
                if player.dropped > MAX_DROPPED:
                    print(f"{player.role} kept flooding, closing the connection")
                    await reject(player, "rate_limited", "Too many messages")
                    return
                if time.monotonic() - player.warned_at >= 1:
                    player.warned_at = time.monotonic()
                    print(f"{player.role} is sending too fast, messages dropped")
                    await fail(player, None, "rate_limited", "Too many messages, slow down")
                continue
            if text is None:
                await fail(player, None, "bad_request", "Messages must be text")
                continue
            print(f"{player.role} sent: {for_log(text)}")
            await handle_action(player, text)
    except WebSocketDisconnect:
        print(f"{player.role or 'unknown player'} disconnected")
    finally:
        open_connections -= 1
        await leave(player)