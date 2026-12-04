# docker-lab

The virtual IoT lab of **IoT Siege**. Every virtual IoT device in the game is backed by a real Docker container on an isolated network, so that Red's scans and Blue's fixes are **real** (real `nmap` scans, real services opened or closed). Only the attacks themselves are animations: no exploit code lives here.

Owner: member 1 (Docker lab + AI detector).

## What is in this folder

```
docker-lab/
├── docker-compose.yml     # the network, the IPs and the devices
├── env.example            # the "security switches" (copy to .env)
└── lab/
    ├── common/
    │   └── entrypoint.sh  # start-up script shared by all devices
    ├── router/Dockerfile  # HQ router image
    └── camera/Dockerfile  # watchtower camera image
```

## Devices (current)

| Device | Container name | IP | Image | Default state |
|---|---|---|---|---|
| HQ router | `hq-router` | `172.28.56.1` | `iot-siege/router:0.1` | Telnet off, web admin on |
| Watchtower camera | `watchtower-camera` | `172.28.56.23` | `iot-siege/camera:0.1` | Telnet **on**, web admin on, factory password `admin` |

More devices (plug, speaker, ...) will be added once the card rules are fixed (JSON contract, Dec 5).

## Network

- One user-defined bridge network called `lab`, subnet `172.28.56.0/24`.
- Fixed IPs for every device (`ipv4_address`). The gateway is moved to `.254` so that `.1` is free for the HQ router.
- `internal: true`: containers cannot reach the Internet. The lab is isolated from the outside world on purpose.
- The subnet is set by `LAB_NET` in `.env`. Change it if it overlaps with another network on your machine (for example an older Docker network, or the VirtualBox host-only range `192.168.56.0/24`).

## Security switches

Each container reads environment variables at start-up (see `lab/common/entrypoint.sh`). These variables are the "switches" that Blue changes to secure a device:

| Variable | Effect |
|---|---|
| `TELNET_ON` | `1` = telnet (port 23) open, `0` = closed |
| `HTTP_ON` | `1` = web admin (port 80) open, `0` = closed |
| `ADMIN_PASS` | Password of the `admin` account (factory value: `admin`) |
| `DEVICE_NAME` | Name displayed on the web admin page |

Docker Compose recreates a container when its environment changes. That is the "rebuild with the fix" action: the new container starts with the new setting, and a re-scan confirms the result.

## Quick start

Prerequisites: Docker and Docker Compose, and permission to use Docker (`sudo`, or your user in the `docker` group).

```bash
cd docker-lab
cp env.example .env
docker compose config        # checks the file, starts nothing
docker compose up -d --build
docker ps                    # hq-router and watchtower-camera should be "Up"
```

Stop and remove everything:

```bash
docker compose down
```

## Demo: scan, fix, re-scan

1. **Scan** (what Red does):
   ```bash
   nmap -sV 172.28.56.1 172.28.56.23
   ```
   Expected: router has port 80 open. Camera has ports 23 (telnet) and 80 open.

2. **Fix** (what Blue does): close telnet on the camera.
   ```bash
   CAMERA_TELNET_ON=0 docker compose up -d camera
   ```

3. **Re-scan** (confirmation):
   ```bash
   nmap -p 23,80 172.28.56.23
   ```
   Expected: port 23 closed, port 80 open.

## How defenses map to real mechanisms

| Game action | Real mechanism |
|---|---|
| Change password | `ADMIN_PASS` environment variable |
| Disable a service | `TELNET_ON=0` / `HTTP_ON=0` |
| Update firmware | Run a different image version (visible in the service banner with `nmap -sV`) |
| Rebuild | Recreate the container with `docker compose up -d <service>` |
| Quarantine | Disconnect the container from the `lab` network |
| Firewall rule | `iptables` between containers (planned) |

## Version rules (same environment for everyone)

- No `latest` tag: base images and packages are pinned (`alpine:3.20`, images tagged `0.1`).
- Dockerfiles and compose files live in this repository, never only on one machine.
- Any change to the lab goes through a branch and a Pull Request into `develop`.

## Troubleshooting

| Message | Cause and fix |
|---|---|
| `permission denied ... docker.sock` | Your user is not allowed to use Docker. Use `sudo`, or `sudo usermod -aG docker $USER` then log in again. |
| `Pool overlaps` | Another network already uses the subnet. Change `LAB_NET` in `.env` (for example `172.28.57`). |
| `additional properties ... not allowed` | Indentation error in `docker-compose.yml`. Run `docker compose config` to find it. |
| `i/o timeout` while pulling `alpine:3.20` | Docker Hub is not reachable from your network. Retry later, or use another network or a mirror. |

## Roadmap

- [ ] Add plug and speaker devices (after the card rules, Dec 5)
- [ ] Vulnerable and patched firmware versions with distinct banners (for the Sapper / CVE card)
- [ ] Lab actions callable by the backend: change setting, rebuild, isolate (Dec 12)
- [ ] Command access inside containers for the worm scan (Dec 17)
- [ ] Single lab start script (Dec 19)
