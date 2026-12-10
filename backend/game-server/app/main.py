import asyncio
import hmac
import json
import os
import time

from fastapi import FastAPI, WebSocket, WebSocketDisconnect, status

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
                await send_to(player, "error", {"code": "bad_request", "message": "Messages must be text"})
                continue
            print(f"{player.role} sent: {for_log(text)}")
            await send_to(player, "ack", {})
    except WebSocketDisconnect:
        print(f"{player.role or 'unknown player'} disconnected")