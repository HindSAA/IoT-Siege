#!/usr/bin/env bash
# IoT Siege - start the whole lab with one command.
# Builds the 4 device images, starts the lab controller (API on 127.0.0.1:18081).
set -euo pipefail
cd "$(dirname "$0")"

if [ ! -f .env ]; then
  cp env.example .env
  KEY=$(openssl rand -hex 16)
  sed -i "s/^LAB_INTERNAL_KEY=.*/LAB_INTERNAL_KEY=${KEY}/" .env
  echo "[lab] .env created with a fresh internal key (not shown)."
fi

LAB_NET=$(grep '^LAB_NET=' .env | cut -d= -f2); LAB_NET=${LAB_NET:-172.28.56}
if ! docker network inspect iot_lab >/dev/null 2>&1; then
  echo "[lab] creating the isolated network iot_lab..."
  docker network create --internal --subnet "${LAB_NET}.0/24" --gateway "${LAB_NET}.254" iot_lab >/dev/null
fi

echo "[lab] building the 4 device images..."
docker compose build

echo "[lab] starting the controller..."
docker compose -f docker-compose.controller.yml up -d --build

KEY=$(grep '^LAB_INTERNAL_KEY=' .env | cut -d= -f2)
for i in $(seq 1 20); do
  if curl -fs localhost:18081/health >/dev/null 2>&1; then
    echo "[lab] controller is up."
    echo "[lab] devices:"
    curl -s -H "X-Internal-Key: ${KEY}" localhost:18081/devices; echo
    echo "[lab] ready. Start a device with POST /devices/<id>/start, or run ./demo.sh"
    exit 0
  fi
  sleep 1
done
echo "[lab] controller did not answer on :18081 - check: docker logs lab-controller" >&2
exit 1
