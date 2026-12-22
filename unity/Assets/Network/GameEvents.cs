using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

public static class GameEvents
{
    public static event Action<string> PhaseChanged;
    public static event Action MatchStarted;
    public static event Action NewMatch;
    public static event Action<string, bool> AttackLanded;
    public static event Action<string, int?> AttackBlocked;
    public static event Action<string, int?> DefenceApplied;
    public static event Action<string> DeviceRevealed;
    public static event Action<string> MatchOver;
    public static event Action<string, string, string, int> AttackLaunched;
    public static event Action<string> AttackEnded;
    public static event Action<string> DeviceOnline;
    public static event Action<string, int?, string, bool> FixVerified;

    private static string lastPhase;
    private static readonly HashSet<string> pendingAttacks = new HashSet<string>();

    public static void Attach(NetworkClient client)
    {
        lastPhase = null;
        client.StateReceived += OnState;
        client.EffectReceived += effect => OnEffect(client, effect);
        client.Disconnected += OnDisconnected;
    }

    private static void OnDisconnected(int code)
    {
        lastPhase = null;
        pendingAttacks.Clear();
    }

    private static void OnState(JObject state)
    {
        string phase = (string)state["phase"];
        if (phase != lastPhase)
        {
            lastPhase = phase;
            Safe(() => PhaseChanged?.Invoke(phase));
        }
        TrackAttacks(state);
    }

    private static void TrackAttacks(JObject state)
    {
        HashSet<string> current = new HashSet<string>();
        if (state["attacks"] is JArray attacks)
        {
            foreach (JToken attack in attacks)
            {
                if ((string)attack["status"] != "pending")
                {
                    continue;
                }
                string id = (string)attack["id"];
                current.Add(id);
                if (!pendingAttacks.Contains(id))
                {
                    string card = (string)attack["card"];
                    string deviceId = (string)attack["device_id"];
                    int port = (int)attack["port"];
                    Safe(() => AttackLaunched?.Invoke(id, card, deviceId, port));
                }
            }
        }
        foreach (string id in pendingAttacks)
        {
            if (!current.Contains(id))
            {
                Safe(() => AttackEnded?.Invoke(id));
            }
        }
        pendingAttacks.Clear();
        pendingAttacks.UnionWith(current);
    }

    private static void OnEffect(NetworkClient client, JObject effect)
    {
        string deviceId = (string)effect["device_id"];
        int? port = GameActions.IsNull(effect["port"]) ? (int?)null : (int)effect["port"];
        switch ((string)effect["effect"])
        {
            case "match_started":
                Safe(() => MatchStarted?.Invoke());
                break;
            case "new_match":
                Safe(() => NewMatch?.Invoke());
                break;
            case "attack_landed":
                bool captured = IsCapturedIn(client.State, deviceId);
                Safe(() => AttackLanded?.Invoke(deviceId, captured));
                break;
            case "attack_blocked":
                Safe(() => AttackBlocked?.Invoke(deviceId, port));
                break;
            case "fix_confirmed":
                Safe(() => DefenceApplied?.Invoke(deviceId, port));
                break;
            case "device_revealed":
                Safe(() => DeviceRevealed?.Invoke(deviceId));
                break;
            case "device_online":
                Safe(() => DeviceOnline?.Invoke(deviceId));
                break;
            case "fix_verified":
                string check = (string)effect["check"];
                bool verified = effect["verified"]?.Type == JTokenType.Boolean && (bool)effect["verified"];
                Safe(() => FixVerified?.Invoke(deviceId, port, check, verified));
                break;
            case "match_over":
                string winner = (string)effect["winner"];
                Safe(() => MatchOver?.Invoke(winner));
                break;
        }
    }

    private static bool IsCapturedIn(JObject state, string deviceId)
    {
        if (state == null || !(state["devices"] is JArray devices))
        {
            return false;
        }
        foreach (JToken dev in devices)
        {
            if ((string)dev["id"] == deviceId)
            {
                return (string)dev["owner"] == "red";
            }
        }
        return false;
    }

    private static void Safe(Action call)
    {
        try
        {
            call();
        }
        catch (Exception error)
        {
            Debug.LogWarning("[GameEvents] A listener failed: " + error);
        }
    }
}