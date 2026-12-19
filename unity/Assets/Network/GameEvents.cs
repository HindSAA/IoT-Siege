using System;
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

    private static string lastPhase;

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
    }

    private static void OnState(JObject state)
    {
        string phase = (string)state["phase"];
        if (phase == lastPhase)
        {
            return;
        }
        lastPhase = phase;
        Safe(() => PhaseChanged?.Invoke(phase));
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