"""IoT Siege lab controller (contract v1.2, section 7).

Pilots the real device containers through the Docker socket. It works with
device ids (router, camera, plug, speaker), never runs scans, and is never
attached to the iot_lab network (contract section 9).
"""
import hmac
import json
import os
import secrets
import threading
from typing import Annotated, Literal, Optional

import docker
from docker.errors import NotFound
from fastapi import Depends, FastAPI, Header, Request
from fastapi.exceptions import RequestValidationError
from fastapi.responses import JSONResponse
from pydantic import BaseModel, ConfigDict, Field

KEY = os.environ.get("LAB_INTERNAL_KEY", "")
NET = os.environ.get("LAB_NETWORK", "iot_lab")
PREFIX = os.environ.get("LAB_SUBNET_PREFIX", "172.28.56")
# Old and new firmware image tags. Same tag until members 1 and 2 pick the real
# vulnerable versions (open point of the contract).
FW_OLD = os.environ.get("FW_OLD_TAG", "0.1")
FW_NEW = os.environ.get("FW_NEW_TAG", "0.1")
FW_STATE = os.environ.get("FW_STATE", "/data/firewall.json")
_fw_lock = threading.Lock()

DeviceId = Literal["router", "camera", "plug", "speaker"]

DEVICES = {
    "router": {"name": "HQ", "container": "hq-router", "ip": f"{PREFIX}.1", "ports": {23, 53, 80}},
    "camera": {"name": "Watchtower", "container": "watchtower-camera", "ip": f"{PREFIX}.12", "ports": {23, 80, 554}},
    "plug": {"name": "Power station", "container": "powerstation-plug", "ip": f"{PREFIX}.13", "ports": {23, 80}},
    "speaker": {"name": "Radio tower", "container": "radiotower-speaker", "ip": f"{PREFIX}.14", "ports": {22, 80}},
}
FIXES = ("password_changed", "telnet_off", "firmware_updated", "stream_auth")


class LabError(Exception):
    def __init__(self, status: int, code: str):
        self.status, self.code = status, code


class Protections(BaseModel):
    model_config = ConfigDict(extra="forbid")
    password_changed: bool = False
    telnet_off: bool = False
    firmware_updated: bool = False
    stream_auth: bool = False


class StartBody(BaseModel):
    model_config = ConfigDict(extra="forbid")
    type: DeviceId
    protections: Protections = Protections()


class ApplyBody(BaseModel):
    model_config = ConfigDict(extra="forbid")
    fix: Literal["password_changed", "telnet_off", "firmware_updated", "stream_auth", "close_port"]
    port: Optional[int] = None


class FirewallBody(BaseModel):
    model_config = ConfigDict(extra="forbid")
    between: Annotated[list[DeviceId], Field(min_length=2, max_length=2)]


class RebuildBody(BaseModel):
    model_config = ConfigDict(extra="forbid")
    protections: Protections = Protections()
    closed_ports: list[int] = []


app = FastAPI(docs_url=None, redoc_url=None, openapi_url=None)


@app.exception_handler(LabError)
async def lab_error(_: Request, exc: LabError):
    return JSONResponse({"error": exc.code}, status_code=exc.status)


@app.exception_handler(RequestValidationError)
async def bad_request(_: Request, __):
    return JSONResponse({"error": "bad_request"}, status_code=400)


def auth(x_internal_key: str = Header(default="")):
    if not KEY or not hmac.compare_digest(x_internal_key.encode(), KEY.encode()):
        raise LabError(401, "unauthorized")


def dk():
    return docker.from_env()


def ensure_network(c):
    try:
        return c.networks.get(NET)
    except NotFound:
        pool = docker.types.IPAMPool(subnet=f"{PREFIX}.0/24", gateway=f"{PREFIX}.254")
        return c.networks.create(NET, driver="bridge", internal=True,
                                 ipam=docker.types.IPAMConfig(pool_configs=[pool]))


def get_container(c, did):
    try:
        return c.containers.get(DEVICES[did]["container"])
    except NotFound:
        return None


def on_network(cont):
    return NET in cont.attrs.get("NetworkSettings", {}).get("Networks", {})


def read_state(cont):
    labels = cont.labels or {}
    prot = Protections(**json.loads(labels.get("iotsiege.protections", "{}"))).model_dump()
    closed = set(json.loads(labels.get("iotsiege.closed", "[]")))
    return prot, closed


def build_env(did, prot, closed):
    ports = DEVICES[did]["ports"]

    def on(port, off=False):
        return "1" if port in ports and port not in closed and not off else "0"

    return {
        "DEVICE_NAME": DEVICES[did]["name"],
        "ADMIN_PASS": secrets.token_urlsafe(9) if prot["password_changed"] else "admin",
        "TELNET_ON": on(23, prot["telnet_off"]),
        "HTTP_ON": on(80),
        "SSH_ON": on(22),
        "DNS_ON": on(53),
        "RTSP_ON": on(554),
        "RTSP_AUTH": "1" if prot["stream_auth"] else "0",
    }


def check_protections(did, prot):
    if prot["telnet_off"] and 23 not in DEVICES[did]["ports"]:
        raise LabError(400, "invalid_target")
    if prot["stream_auth"] and did != "camera":
        raise LabError(400, "invalid_target")


def load_rules():
    try:
        with open(FW_STATE) as f:
            return json.load(f)
    except (FileNotFoundError, ValueError):
        return []


def save_rules(rules):
    os.makedirs(os.path.dirname(FW_STATE) or ".", exist_ok=True)
    tmp = FW_STATE + ".tmp"
    with open(tmp, "w") as f:
        json.dump(rules, f)
    os.replace(tmp, FW_STATE)


def fw_exec(c, did, peer, op, strict=True):
    """Add (-I) or remove (-D) the DROP rules between did and peer, inside did."""
    cont = get_container(c, did)
    if cont is None or cont.status != "running":
        return
    ip = DEVICES[peer]["ip"]
    for chain, flag in (("INPUT", "-s"), ("OUTPUT", "-d")):
        code, _ = cont.exec_run(["iptables", op, chain, flag, ip, "-j", "DROP"])
        if code != 0 and strict:
            raise LabError(500, "firewall_failed")


def reapply_firewall(c, did):
    for rule in load_rules():
        if did in rule["between"]:
            peer = rule["between"][1 - rule["between"].index(did)]
            fw_exec(c, did, peer, "-I")


def recreate(c, did, prot, closed):
    ensure_network(c)
    old = get_container(c, did)
    if old is not None:
        old.remove(force=True)  # SIGKILL: no 10 s wait for the old container
    d = DEVICES[did]
    tag = FW_NEW if prot["firmware_updated"] else FW_OLD
    cid = c.api.create_container(
        image=f"iot-siege/{did}:{tag}",
        name=d["container"],
        environment=build_env(did, prot, closed),
        labels={"iotsiege.protections": json.dumps(prot), "iotsiege.closed": json.dumps(sorted(closed))},
        host_config=c.api.create_host_config(mem_limit="128m", pids_limit=128, cap_add=["NET_ADMIN"]),
        networking_config=c.api.create_networking_config(
            {NET: c.api.create_endpoint_config(ipv4_address=d["ip"])}),
    )["Id"]
    c.api.start(cid)
    reapply_firewall(c, did)
    return {"id": did, "ip": d["ip"], "status": "running"}


@app.get("/health")
def health():
    return {"ok": True}


@app.post("/devices/{did}/start", dependencies=[Depends(auth)])
def start(did: DeviceId, body: StartBody):
    if body.type != did:
        raise LabError(400, "invalid_target")
    prot = body.protections.model_dump()
    check_protections(did, prot)
    return recreate(dk(), did, prot, set())


@app.post("/devices/{did}/apply", dependencies=[Depends(auth)])
def apply(did: DeviceId, body: ApplyBody):
    c = dk()
    cont = get_container(c, did)
    if cont is None:
        raise LabError(409, "not_started")
    if not on_network(cont):
        raise LabError(409, "quarantined")
    prot, closed = read_state(cont)
    if body.fix == "close_port":
        if body.port not in DEVICES[did]["ports"]:
            raise LabError(400, "invalid_target")
        closed.add(body.port)
    else:
        prot[body.fix] = True
        check_protections(did, prot)
    recreate(c, did, prot, closed)
    return {"ok": True}


@app.post("/devices/{did}/rebuild", dependencies=[Depends(auth)])
def rebuild(did: DeviceId, body: RebuildBody):
    prot = body.protections.model_dump()
    check_protections(did, prot)
    closed = set(body.closed_ports)
    if not closed <= DEVICES[did]["ports"]:
        raise LabError(400, "invalid_target")
    return recreate(dk(), did, prot, closed)


@app.post("/devices/{did}/quarantine", dependencies=[Depends(auth)])
def quarantine(did: DeviceId):
    c = dk()
    cont = get_container(c, did)
    if cont is None:
        raise LabError(409, "not_started")
    if on_network(cont):
        c.networks.get(NET).disconnect(cont, force=True)
    return {"ok": True}


@app.post("/devices/{did}/unquarantine", dependencies=[Depends(auth)])
def unquarantine(did: DeviceId):
    c = dk()
    cont = get_container(c, did)
    if cont is None:
        raise LabError(409, "not_started")
    if not on_network(cont):
        # Same fixed IP, no recreation: protections and closed ports are kept.
        c.networks.get(NET).connect(cont, ipv4_address=DEVICES[did]["ip"])
    return {"ok": True}


@app.post("/firewall", dependencies=[Depends(auth)])
def firewall_add(body: FirewallBody):
    a, b = body.between
    if a == b:
        raise LabError(400, "invalid_target")
    c = dk()
    with _fw_lock:
        rules = load_rules()
        for r in rules:
            if set(r["between"]) == {a, b}:
                return {"id": r["id"]}
        for did in (a, b):
            cont = get_container(c, did)
            if cont is None or cont.status != "running" or not on_network(cont):
                raise LabError(409, "not_started")
        fw_exec(c, a, b, "-I")
        fw_exec(c, b, a, "-I")
        rule = {"id": "fw-" + secrets.token_hex(3), "between": [a, b]}
        save_rules(rules + [rule])
    return {"id": rule["id"]}


@app.delete("/firewall/{fw_id}", dependencies=[Depends(auth)])
def firewall_del(fw_id: str):
    c = dk()
    with _fw_lock:
        rules = load_rules()
        rule = next((r for r in rules if r["id"] == fw_id), None)
        if rule is None:
            raise LabError(404, "unknown_firewall")
        a, b = rule["between"]
        fw_exec(c, a, b, "-D", strict=False)
        fw_exec(c, b, a, "-D", strict=False)
        save_rules([r for r in rules if r["id"] != fw_id])
    return {"ok": True}


@app.get("/devices", dependencies=[Depends(auth)])
def devices():
    c, out = dk(), []
    for did, d in DEVICES.items():
        cont = get_container(c, did)
        if cont is None or cont.status != "running":
            out.append({"id": did, "ip": None, "status": "stopped"})
        elif not on_network(cont):
            out.append({"id": did, "ip": d["ip"], "status": "quarantined"})
        else:
            out.append({"id": did, "ip": d["ip"], "status": "running"})
    return out


@app.post("/reset", dependencies=[Depends(auth)])
def reset():
    c = dk()
    with _fw_lock:
        save_rules([])
    for did in DEVICES:
        cont = get_container(c, did)
        if cont is not None:
            cont.remove(force=True)
    return {"ok": True}
