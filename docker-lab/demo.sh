#!/usr/bin/env bash
# IoT Siege - live demo: real scan -> real fix -> real re-scan -> restart.
# Never prints the internal key.
set -uo pipefail
cd "$(dirname "$0")"
KEY=$(grep '^LAB_INTERNAL_KEY=' .env | cut -d= -f2)
api() { curl -s -X POST -H "X-Internal-Key: ${KEY}" -H "Content-Type: application/json" "$@"; echo; }
step() { echo; echo "=== $1 ==="; read -r -p "[Enter] " _; }
B=localhost:18081/devices

step "1. Reset the lab, start the camera (weak defaults)"
api "localhost:18081/reset" >/dev/null
api -d '{"type":"camera"}' $B/camera/start

step "2. RED scans the camera (real nmap): Telnet 23 is open"
nmap -p 23,80 172.28.56.12 | grep -E '^(PORT|23|80)'

step "3. BLUE applies lock_gate: close Telnet 23"
api -d '{"fix":"close_port","port":23}' $B/camera/apply

step "4. Re-scan: 23 is closed"
nmap -p 23,80 172.28.56.12 | grep -E '^(PORT|23|80)'

step "5. The container restarts: the fix is persistent"
docker restart watchtower-camera >/dev/null; sleep 3
nmap -p 23,80 172.28.56.12 | grep -E '^(PORT|23|80)'

step "6. Router: default login admin/admin works"
api -d '{"type":"router"}' $B/router/start
sleep 1
(sleep 1; echo admin; sleep 1; echo admin; sleep 2) | nc -w 6 172.28.56.1 23 | strings | tail -3

step "7. BLUE applies change_guards: default credentials changed"
api -d '{"fix":"password_changed"}' $B/router/apply
sleep 2
(sleep 1; echo admin; sleep 1; echo admin; sleep 2) | nc -w 6 172.28.56.1 23 | strings | tail -3
echo; echo "Demo finished."
