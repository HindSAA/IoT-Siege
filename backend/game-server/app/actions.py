from typing import Annotated, Literal, Optional

from pydantic import BaseModel, ConfigDict, Field

DeviceId = Literal["router", "camera", "plug", "speaker"]
Protection = Literal["password_changed", "telnet_off", "firmware_updated", "stream_auth"]
HidingSpot = Literal["clock", "potted plant", "book"]
Card = Literal["scout_drone", "drone_swarm", "sapper", "spy", "artillery"]
Defence = Literal["change_guards", "lock_gate", "rebuild_walls", "stream_password", "firewall", "rebuild", "quarantine"]
Port = Annotated[int, Field(ge=1, le=65535)]
Coordinate = Annotated[float, Field(ge=-20, le=20)]


class Strict(BaseModel):
    model_config = ConfigDict(extra="forbid", strict=True, allow_inf_nan=False)


class NoData(Strict):
    pass


class Position(Strict):
    x: Coordinate
    y: Coordinate
    z: Coordinate
    rot_y: Annotated[float, Field(ge=0, lt=360)]


class DeviceOnly(Strict):
    device_id: DeviceId


class PlaceDevice(Strict):
    device_id: DeviceId
    position: Position


class BuyProtection(Strict):
    device_id: DeviceId
    protection: Protection


class HideDevice(Strict):
    device_id: DeviceId
    hidden_in: HidingSpot


class PlayCard(Strict):
    card: Card
    device_id: Optional[DeviceId] = None
    port: Optional[Port] = None


class RevealDevice(Strict):
    ghost_id: str = Field(pattern=r"^ghost-[0-9a-f]{6}$")
    label: Optional[HidingSpot] = None
    confidence: Optional[Annotated[float, Field(ge=0, le=1)]] = None


class ApplyDefence(Strict):
    defence: Defence
    device_id: DeviceId
    port: Optional[Port] = None
    between: Optional[list[DeviceId]] = Field(default=None, min_length=2, max_length=2)


BOTH = {"blue", "red"}

RULES = {
    "ready": (BOTH, {"lobby"}, NoData),
    "place_device": ({"blue"}, {"build"}, PlaceDevice),
    "buy_protection": ({"blue"}, {"build"}, BuyProtection),
    "confirm_device": ({"blue"}, {"build"}, DeviceOnly),
    "hide_device": ({"blue"}, {"hide"}, HideDevice),
    "end_phase": ({"blue"}, {"build", "hide"}, NoData),
    "play_card": ({"red"}, {"recon", "battle"}, PlayCard),
    "reveal_device": ({"red"}, {"recon", "battle"}, RevealDevice),
    "apply_defence": ({"blue"}, {"battle"}, ApplyDefence),
    "new_match": (BOTH, {"report"}, NoData),
    "request_state": (BOTH, None, NoData),
}

CARD_COST = {"scout_drone": 2, "drone_swarm": 4, "sapper": 5, "spy": 3, "artillery": 6}

CARD_WEAKNESS = {"drone_swarm": "factory_login", "sapper": "old_version", "spy": "plain_http"}

PROTECTION_COST = {"password_changed": 2, "telnet_off": 3, "firmware_updated": 3, "stream_auth": 2}

TAP_REVEAL_COST = 3

DEFENCE_COST = {
    "change_guards": 2,
    "lock_gate": 3,
    "rebuild_walls": 3,
    "stream_password": 2,
    "firewall": 2,
    "rebuild": 3,
    "quarantine": 1,
}


def public_rules():
    return {
        "card_cost": dict(CARD_COST),
        "card_needs": dict(CARD_WEAKNESS),
        "protection_cost": dict(PROTECTION_COST),
        "defence_cost": dict(DEFENCE_COST),
        "tap_reveal_cost": TAP_REVEAL_COST,
    }


class ActionMessage(BaseModel):
    model_config = ConfigDict(extra="forbid")

    type: Literal["action"]
    request_id: str = Field(min_length=1, max_length=64, pattern=r"^[A-Za-z0-9_-]+$")
    action: Literal[tuple(RULES)]
    data: dict