# docker-lab

The virtual IoT lab of **IoT Siege**. Every virtual IoT device in the game is backed by a real Docker container on an isolated network, so that Red's scans and Blue's fixes are **real** (real `nmap` scans, real services opened or closed). Only the attacks themselves are animations: no exploit code lives here.

Owner: member 1 (Docker lab + AI detector). Follows the **JSON contract v1.2** (sections 2, 7 and 9).

## What is in this folder

```
docker-lab/
├── docker-compose.yml     # the network, the IPs and the four devices
├── env.example            # the "security switches" (copy to .env)
└── lab/
    ├── common/
    │   └── entrypoint.sh  # start-up script shared by all devices
    ├── router/Dockerfile  # HQ router (telnet, dns, http)
    ├── camera/Dockerfile  # Watchtower camera
    ├── plug/Dockerfile    # Power station smart plug
    └── speaker/Dockerfile # Radio tower speaker (ssh, no telnet)
```

## Devices

All devices start **weak**, the router included: factory login `admin` / `admin`, until Blue applies a fix.

| Device id | Name | Container | IP | Open ports at start |
|---|---|---|---|---|
| `router` | HQ | `hq-router` | `172.28.56.1` | 23 telnet, 53 dns (TCP + UDP), 80 http |
| `camera` | Watchtower | `watchtower-camera` | `172.28.56.12` | 23 telnet, 80 http (554 rtsp planned) |
| `plug` | Power station | `powerstation-plug` | `172.28.56.13` | 23 telnet, 80 http |
| `speaker` | Radio tower | `radiotower-speaker` | `172.28.56.14` | 22 ssh, 80 http (no telnet) |

The IP of a device never changes during a match (rebuild and firmware update keep it).

## Network

- Docker network named `iot_lab` (`name:` in the compose file), subnet `172.28.56.0/24`.
- Fixed IPs (`ipv4_address`). The gateway is moved to `.254` so that `.1` is free for the HQ router.
- `internal: true`: containers cannot reach the Internet and are not reachable from outside.
- The device containers never share a network with the lab controller (contract section 9).
- The subnet prefix is set by `LAB_NET` in `.env`. Change it only if it overlaps with another network on your machine, and tell the team: the contract fixes `172.28.56.0/24`.

## Security switches

Each container reads environment variables at start-up (see `lab/common/entrypoint.sh`). They are the "switches" that map to the contract's fixes:

| Variable | Effect |
|---|---|
| `ADMIN_PASS` | Password of the `admin` account (factory value `admin`) |
| `TELNET_ON` | `1` = telnet (23) open, `0` = closed |
| `HTTP_ON` | `1` = web admin (80) open, `0` = closed |
| `SSH_ON` | `1` = ssh (22) open (speaker) |
| `DNS_ON` | `1` = dnsmasq on port 53, TCP and UDP (router) |
| `DEVICE_NAME` | Name shown on the web admin page |

Per-device values live in `.env` (`ROUTER_TELNET_ON`, `CAMERA_ADMIN_PASS`, `PLUG_TELNET_ON`, `SPEAKER_SSH_ON`, ...).

## Fixes and real mechanisms

| Contract fix | Real mechanism |
|---|---|
| `password_changed` | `ADMIN_PASS` |
| `telnet_off` | `TELNET_ON=0` (port 23 closed) |
| `close_port` + `port` | stop the service on that port |
| `firmware_updated` | run a different image version (planned, needs a real CVE, see roadmap) |
| `stream_auth` | RTSP authentication on the camera only (planned) |
| `rebuild` | recreate the container, fix applied |
| `quarantine` | disconnect the container from `iot_lab` |
| `firewall` | block traffic between two devices (planned) |

`telnet_off` is refused on the speaker and `stream_auth` on anything but the camera (`invalid_target`). Whether a fix worked is decided by the engine's re-scan, not by the lab.

Docker Compose recreates a container when its environment changes: the new container starts with the new setting and keeps its IP.

## Quick start

Prerequisites: Docker and Docker Compose, and permission to use Docker (`sudo`, or your user in the `docker` group).

```bash
cd docker-lab
cp env.example .env
docker compose config        # checks the file, starts nothing
docker compose up -d --build
docker ps                    # the four devices should be "Up"
```

Stop and remove everything:

```bash
docker compose down
```

## Demo: scan, fix, re-scan

1. **Scan** (what Red does):
   ```bash
   sudo nmap -sS -sU -p T:22,23,53,80,U:53 172.28.56.1 172.28.56.12 172.28.56.13 172.28.56.14
   ```
   Expected: the ports listed in the device table above.

2. **Fix** (what Blue does): close telnet on the camera.
   ```bash
   CAMERA_TELNET_ON=0 docker compose up -d camera
   ```

3. **Re-scan** (confirmation):
   ```bash
   nmap -p 23,80 172.28.56.12
   ```
   Expected: port 23 closed, port 80 open. Only the camera container is recreated.

## Automatic test (CI)

The workflow `.github/workflows/docker-lab.yml` runs on every Pull Request that changes `docker-lab/**`: it builds the lab, scans the camera (23 open), applies the fix (`CAMERA_TELNET_ON=0`) and checks 23 is closed.

## Version rules (same environment for everyone)

- No `latest` tag: base images and packages are pinned (`alpine:3.20`, images tagged `0.1`).
- Dockerfiles and compose files live in the repository, never only on one machine.
- Any change goes through a branch and a Pull Request.
- No secret in the repository: `.env` is ignored, only `env.example` is committed (it holds fake factory passwords).

## Troubleshooting

| Message | Cause and fix |
|---|---|
| `permission denied ... docker.sock` | Your user is not in the `docker` group: `sudo usermod -aG docker $USER`, then `newgrp docker` or log in again. |
| `Pool overlaps` | Another network uses the subnet. Remove the old network or change `LAB_NET`. |
| `additional properties ... not allowed` | Indentation error in `docker-compose.yml`. Run `docker compose config` to find it. |
| `i/o timeout` while pulling `alpine:3.20` | Docker Hub is not reachable from your network. Retry later or use another network. |
| Container restarts, `bad interpreter` | `entrypoint.sh` has Windows line endings or a stray first line (paste artefact). The first line must be exactly `#!/bin/sh`. |
| Host seems down for an IP | Check the IP table above; the compose file is the source of truth. |

## Roadmap

- [x] Network `iot_lab`, four devices with fixed IPs and weak defaults (contract v1.2)
- [ ] RTSP on the camera (554) with the `stream_auth` switch
- [ ] Old vulnerable version of each device with a real CVE, chosen with member 2 (firmware update by image swap)
- [ ] Lab controller: HTTP API on `:18081` with `X-Internal-Key` (start, apply, rebuild, quarantine, firewall, devices, reset), Dec 12
- [ ] Lab safety check with member 2 (scanner scope), command access inside containers for the worm scan (Dec 17)
- [ ] Single lab start script (Dec 19)

