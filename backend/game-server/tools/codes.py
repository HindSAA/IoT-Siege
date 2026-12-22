import json
import os
import sys

path = os.environ.get("CODES_FILE", "/tmp/iot-siege-codes.json")
with open(path) as file:
    codes = json.load(file)
if len(sys.argv) > 1:
    print(codes[sys.argv[1]])
else:
    print(f"Blue: {codes['blue']}")
    print(f"Red:  {codes['red']}")