import asyncio
import json
import os
import ssl

import websockets

URL = os.environ.get("GAME_URL", "ws://127.0.0.1:18080/ws")
CERT = "/srv/certs/server.crt"


def tls_context():
    if not URL.startswith("wss://"):
        return None
    context = ssl.create_default_context(cafile=CERT)
    context.check_hostname = False
    return context


async def main():
    async with websockets.connect(URL, ssl=tls_context()) as ws:
        await ws.send(json.dumps({"type": "hello", "token": os.environ["RED_TOKEN"]}))
        for number in range(30):
            await ws.send(json.dumps({"type": "action", "request_id": f"flood-{number}", "action": "request_state", "data": {}}))
        answered = refused = 0
        try:
            while True:
                message = json.loads(await asyncio.wait_for(ws.recv(), 1))
                if message["type"] == "ack" and "request_id" in message["data"]:
                    answered += 1
                if message["type"] == "error":
                    refused += 1
                    print("server said:", message["data"]["message"])
        except asyncio.TimeoutError:
            pass
        print(f"sent 30 at once, answered {answered}, warnings {refused}")


asyncio.run(main())