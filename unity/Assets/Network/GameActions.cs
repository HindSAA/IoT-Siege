using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

public static class GameActions
{
    public static readonly string[] DeviceIds = { "router", "camera", "plug", "speaker" };
    public static readonly string[] HidingSpots = { "clock", "potted plant", "book" };
    public static readonly string[] Protections = { "password_changed", "telnet_off", "firmware_updated", "stream_auth" };
    public static readonly string[] AttackCards = { "drone_swarm", "spy", "sapper", "artillery" };

    private static NetworkClient Client => NetworkClient.Instance;

    public static JObject State => Client == null ? null : Client.State;
    public static string Role => Client == null ? null : Client.Role;
    public static bool InGame => Client != null && Client.IsConnected && Client.Role != null && Client.State != null;
    public static string Phase => State == null ? null : (string)State["phase"];
    public static bool IsBlue => Role == "blue";
    public static string OtherRole => IsBlue ? "red" : "blue";
    public static string Winner => State == null ? null : (string)State["winner"];

    public static string ResourceName => IsBlue ? "credits" : "energy";
    public static int MyResource => Player(Role)?.Value<int?>(ResourceName) ?? 0;
    public static int MyResourceMax => Player(Role)?.Value<int?>(ResourceName + "_max") ?? 0;

    public static JToken Player(string role)
    {
        return role == null || State == null ? null : State["players"]?[role];
    }

    public static bool IsConnected(string role)
    {
        return Player(role)?.Value<bool?>("connected") ?? false;
    }

    public static bool IsReady(string role)
    {
        return Player(role)?.Value<bool?>("ready") ?? false;
    }

    public static int CardCost(string card)
    {
        return RuleCost("card_cost", card);
    }

    public static int ProtectionCost(string protection)
    {
        return RuleCost("protection_cost", protection);
    }

    public static int DefenceCost(string defence)
    {
        return RuleCost("defence_cost", defence);
    }

    public static int TapRevealCost => State?["rules"]?.Value<int?>("tap_reveal_cost") ?? 0;

    public static bool CanAfford(int cost)
    {
        return MyResource >= cost;
    }

    public static IEnumerable<JObject> Devices => ArrayOf("devices");
    public static IEnumerable<JObject> Ghosts => ArrayOf("ghosts");
    public static IEnumerable<JObject> PendingAttacks => ArrayOf("attacks").Where(attack => (string)attack["status"] == "pending");

    public static JObject FindDevice(string id)
    {
        return Devices.FirstOrDefault(dev => (string)dev["id"] == id);
    }

    public static string DeviceName(string id)
    {
        JObject dev = FindDevice(id);
        return dev == null ? id : (string)dev["name"];
    }

    public static bool IsPlaced(JObject dev)
    {
        return !IsNull(dev["position"]);
    }

    public static bool IsCaptured(JObject dev)
    {
        return (string)dev["owner"] == "red";
    }

    public static bool IsOnline(JObject dev)
    {
        return (string)dev["status"] == "online";
    }

    public static string HiddenIn(JObject dev)
    {
        return IsNull(dev["hidden_in"]) ? null : (string)dev["hidden_in"];
    }

    public static IEnumerable<JObject> Ports(JObject dev)
    {
        return (dev["ports"] as JArray)?.OfType<JObject>() ?? Enumerable.Empty<JObject>();
    }

    public static IEnumerable<JObject> OpenPorts(JObject dev)
    {
        return Ports(dev).Where(IsOpen);
    }

    public static bool IsOpen(JObject port)
    {
        return (string)port["state"] == "open";
    }

    public static IEnumerable<string> Weaknesses(JObject port)
    {
        return (port["weaknesses"] as JArray)?.Select(weakness => (string)weakness) ?? Enumerable.Empty<string>();
    }

    public static bool CanBuy(JObject dev, string protection)
    {
        if (dev["protections"]?.Value<bool?>(protection) != false)
        {
            return false;
        }
        if (protection == "telnet_off")
        {
            return Ports(dev).Any(port => (int)port["port"] == 23);
        }
        if (protection == "stream_auth")
        {
            return (string)dev["id"] == "camera";
        }
        return true;
    }

    public static IEnumerable<string> UsableCards(JObject port)
    {
        if (!IsOpen(port))
        {
            yield break;
        }
        JToken needs = State?["rules"]?["card_needs"];
        List<string> weaknesses = Weaknesses(port).ToList();
        foreach (string card in AttackCards)
        {
            string needed = needs?.Value<string>(card);
            if (needed == null || weaknesses.Contains(needed))
            {
                yield return card;
            }
        }
    }

    public static IEnumerable<string> DefencesAgainst(string card)
    {
        yield return "lock_gate";
        if (card == "drone_swarm")
        {
            yield return "change_guards";
        }
        if (card == "sapper")
        {
            yield return "rebuild_walls";
        }
    }

    public static long SecondsLeft(long endsAtMs)
    {
        return Client == null ? 0 : Math.Max(0, (endsAtMs - Client.ServerNowMs() + 999) / 1000);
    }

    public static long? PhaseSecondsLeft => State == null || IsNull(State["phase_ends_at"]) ? (long?)null : SecondsLeft((long)State["phase_ends_at"]);

    public static long AttackSecondsLeft(JObject attack)
    {
        return SecondsLeft((long)attack["lands_at"]);
    }

    public static string Ready()
    {
        return Send("ready", null);
    }

    public static string NewMatch()
    {
        return Send("new_match", null);
    }

    public static string EndPhase()
    {
        return Send("end_phase", null);
    }

    public static string Place(string id, float x, float y, float z, float rotY)
    {
        return Send("place_device", new { device_id = id, position = new { x, y, z, rot_y = NormaliseAngle(rotY) } });
    }

    public static string Place(string id, Vector3 position, float rotY)
    {
        return Place(id, position.x, position.y, position.z, rotY);
    }

    public static string Confirm(string id)
    {
        return Send("confirm_device", new { device_id = id });
    }

    public static string Buy(string id, string protection)
    {
        return Send("buy_protection", new { device_id = id, protection });
    }

    public static string Hide(string id, string spot)
    {
        return Send("hide_device", new { device_id = id, hidden_in = spot });
    }

    public static string Scout()
    {
        return Send("play_card", new { card = "scout_drone" });
    }

    public static string Attack(string card, string id, int port)
    {
        return Send("play_card", new { card, device_id = id, port });
    }

    public static string Reveal(string ghostId, string label, float confidence)
    {
        return Send("reveal_device", new { ghost_id = ghostId, label, confidence });
    }

    public static string TapReveal(string ghostId)
    {
        return Send("reveal_device", new { ghost_id = ghostId });
    }

    public static string Defend(string defence, string id)
    {
        return Send("apply_defence", new { defence, device_id = id });
    }

    public static string Defend(string defence, string id, int port)
    {
        return Send("apply_defence", new { defence, device_id = id, port });
    }

    public static bool IsNull(JToken token)
    {
        return token == null || token.Type == JTokenType.Null;
    }

    private static int RuleCost(string group, string name)
    {
        return State?["rules"]?[group]?.Value<int?>(name) ?? 0;
    }

    private static IEnumerable<JObject> ArrayOf(string key)
    {
        return (State?[key] as JArray)?.OfType<JObject>() ?? Enumerable.Empty<JObject>();
    }

    private static float NormaliseAngle(float degrees)
    {
        float angle = degrees % 360f;
        if (angle < 0f)
        {
            angle += 360f;
        }
        return angle >= 360f ? 0f : angle;
    }

    private static string Send(string action, object data)
    {
        return Client == null ? null : Client.Send(action, data);
    }
}