import hmac
import json
import os
import time

from fastapi import FastAPI, WebSocket, WebSocketDisconnect, status

app = FastAPI(docs_url=None, redoc_url=None, openapi_url=None)

TOKENS = {
    "blue": os.environ["BLUE_TOKEN"],
    "red": os.environ["RED_TOKEN"],
}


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


async def reject(websocket, seq, code, message):
    await websocket.send_text(envelope("error", seq, {"code": code, "message": message}))
    await websocket.close(code=status.WS_1008_POLICY_VIOLATION)


@app.websocket("/ws")
async def ws_endpoint(websocket: WebSocket):
    await websocket.accept()
    seq = 0
    role = None
    try:
        text = await websocket.receive_text()
        seq += 1
        try:
            message = json.loads(text)
        except json.JSONDecodeError:
            await reject(websocket, seq, "bad_request", "Not valid JSON")
            return
        if not isinstance(message, dict) or message.get("type") != "hello" or not isinstance(message.get("token"), str):
            await reject(websocket, seq, "bad_request", "First message must be hello with a token")
            return
        role = find_role(message["token"])
        if role is None:
            await reject(websocket, seq, "bad_token", "Unknown token")
            return
        print(f"{role} connected")
        await websocket.send_text(envelope("ack", seq, {"role": role}))
        while True:
            text = await websocket.receive_text()
            seq += 1
            print(f"{role} sent: {text}")
            await websocket.send_text(envelope("ack", seq, {}))
    except WebSocketDisconnect:
        print(f"{role or 'unknown player'} disconnected")
        