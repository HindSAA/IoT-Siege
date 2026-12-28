using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public abstract class ScreenView
{
    private static readonly Color Blue = new Color(0.141f, 0.408f, 1f, 1f);
    private static readonly Color Red = new Color(0.949f, 0.227f, 0.184f, 1f);

    private readonly Dictionary<string, GameObject> objects = new Dictionary<string, GameObject>();
    private readonly List<CutPanel> teamPanels = new List<CutPanel>();
    private PipMeter meter;

    public GameObject Root { get; private set; }

    protected ScreenFlow Flow { get; private set; }

    protected abstract string[] ExpectedNames { get; }

    public void Attach(GameObject root, ScreenFlow flow)
    {
        Root = root;
        Flow = flow;
        objects.Clear();
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (!objects.ContainsKey(child.gameObject.name))
            {
                objects[child.gameObject.name] = child.gameObject;
            }
        }
        List<string> missing = new List<string>();
        foreach (string name in ExpectedNames)
        {
            if (!objects.ContainsKey(name))
            {
                missing.Add(name);
            }
        }
        if (missing.Count > 0)
        {
            Debug.LogWarning("[Screens] " + root.name + " is missing: " + string.Join(", ", missing));
        }
        teamPanels.Clear();
        foreach (CutPanel panel in root.GetComponentsInChildren<CutPanel>(true))
        {
            if (panel.TeamColour)
            {
                teamPanels.Add(panel);
            }
        }
        meter = Find("ResourceMeter")?.GetComponent<PipMeter>();
        OnAttach();
    }

    protected virtual void OnAttach()
    {
    }

    public void Refresh()
    {
        RefreshHeader();
        OnRefresh();
    }

    protected abstract void OnRefresh();

    private void RefreshHeader()
    {
        bool inGame = GameActions.InGame;
        bool red = inGame && !GameActions.IsBlue;
        SetText("ActiveTeamText", red ? "Red" : "Blue");
        long? left = inGame ? GameActions.PhaseSecondsLeft : null;
        SetText("PhaseTimeRemainingText", left == null ? "" : Clock(left.Value));
        SetText("CreditsText", inGame ? GameActions.MyResource + (red ? " energy" : " credits") : "");
        if (meter != null && inGame)
        {
            meter.Set(GameActions.MyResource, GameActions.MyResourceMax);
        }
        Color team = red ? Red : Blue;
        foreach (CutPanel panel in teamPanels)
        {
            if (panel.color != team)
            {
                panel.color = team;
            }
        }
    }

    protected GameObject Find(string name)
    {
        return objects.TryGetValue(name, out GameObject found) ? found : null;
    }

    protected void SetText(string name, string value)
    {
        TMP_Text text = Find(name)?.GetComponent<TMP_Text>();
        if (text != null && text.text != value)
        {
            text.text = value;
        }
    }

    protected void SetAlpha(string name, float alpha)
    {
        TMP_Text text = Find(name)?.GetComponent<TMP_Text>();
        if (text != null && Math.Abs(text.color.a - alpha) > 0.01f)
        {
            Color colour = text.color;
            colour.a = alpha;
            text.color = colour;
        }
    }

    protected void SetActive(string name, bool active)
    {
        GameObject target = Find(name);
        if (target != null && target.activeSelf != active)
        {
            target.SetActive(active);
        }
    }

    protected void OnClick(string name, Action action)
    {
        GameObject target = Find(name);
        if (target == null)
        {
            return;
        }
        Button button = target.GetComponent<Button>();
        if (button == null)
        {
            button = target.AddComponent<Button>();
        }
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => action());
    }

    protected void SetInteractable(string name, bool interactable)
    {
        Button button = Find(name)?.GetComponent<Button>();
        if (button != null && button.interactable != interactable)
        {
            button.interactable = interactable;
        }
    }

    protected static string Count(int number, string thing)
    {
        return number + " " + thing + (number == 1 ? "" : "s");
    }

    protected static string PositionOf(JObject item)
    {
        JObject position = item?["position"] as JObject;
        if (position == null)
        {
            return "Position unknown";
        }
        return string.Format(CultureInfo.InvariantCulture, "Position {0:0.00}, {1:0.00}, {2:0.00} m",
            position.Value<float?>("x") ?? 0f, position.Value<float?>("y") ?? 0f, position.Value<float?>("z") ?? 0f);
    }

    protected static string Clock(long seconds)
    {
        return seconds / 60 + ":" + (seconds % 60).ToString("00");
    }

    protected static string Upper(string text)
    {
        return (text ?? "").ToUpperInvariant();
    }

    protected static string NameOf(string deviceId)
    {
        return GameActions.DeviceName(deviceId);
    }

    protected static string CardName(string card)
    {
        switch (card)
        {
            case "drone_swarm": return "Drone swarm";
            case "sapper": return "Sapper bot";
            case "spy": return "Spy";
            case "artillery": return "Artillery";
            case "scout_drone": return "Scout drone";
            default: return Upper(card);
        }
    }

    protected static string WeaknessName(string weakness)
    {
        switch (weakness)
        {
            case "factory_login": return "a factory login";
            case "plain_http": return "plain HTTP";
            case "old_version": return "an old version";
            case "no_auth": return "no login";
            default: return (weakness ?? "").Replace("_", " ");
        }
    }
}