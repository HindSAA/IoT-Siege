import asyncio
import json
import os

import websockets


async def main():
    async with websockets.connect("ws://127.0.0.1:18080/ws") as ws:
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