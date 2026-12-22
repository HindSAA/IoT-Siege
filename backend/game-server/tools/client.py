import asyncio
import json
import os
import sys

try:
    import readline
except ImportError:
    readline = None

import websockets

URL = os.environ.get("SERVER_URL", "ws://localhost:18080/ws")


def show(raw):
    try:
        print(json.dumps(json.loads(raw), indent=2))
    except json.JSONDecodeError:
        print(raw)


async def listen(ws):
    try:
        async for raw in ws:
            print("\n<<< from server")
            show(raw)
            print("> ", end="", flush=True)
    except websockets.ConnectionClosed:
        pass
    print(f"\n*** connection closed by server (code {ws.close_code}) - press Enter to quit")


async def main():
    role = sys.argv[1] if len(sys.argv) > 1 else None
    async with websockets.connect(URL) as ws:
        print(f"connected to {URL}")
        listener = asyncio.create_task(listen(ws))
        if role in ("blue", "red"):
            token = os.environ[f"{role.upper()}_TOKEN"]
            await ws.send(json.dumps({"type": "hello", "token": token}))
            print(f">>> hello sent as {role}")
        while not listener.done():
            try:
                line = await asyncio.to_thread(input, "> ")
            except EOFError:
                break
            if listener.done():
                break
            if line.strip():
                await ws.send(line)


try:
    asyncio.run(main())
except KeyboardInterrupt:
    print("\nbye")