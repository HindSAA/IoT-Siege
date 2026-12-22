using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public abstract class ScreenView
{
    private static readonly string[] Phases = { "BUILD", "HIDE", "RECON", "BATTLE", "REPORT" };

    private readonly Dictionary<string, GameObject> objects = new Dictionary<string, GameObject>();

    public GameObject Root { get; private set; }

    protected ScreenFlow Flow { get; private set; }

    protected abstract string[] ExpectedNames { get; }

    public void Attach(GameObject root, ScreenFlow flow, bool arMode)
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
        if (arMode)
        {
            foreach (KeyValuePair<string, GameObject> entry in objects)
            {
                if (entry.Key == "ScreenBackdrop")
                {
                    Image backdrop = entry.Value.GetComponent<Image>();
                    if (backdrop != null)
                    {
                        backdrop.enabled = false;
                    }
                }
                else if (entry.Key == "BackgroundGridTint" || entry.Key.Contains("RoomPreview") || entry.Key.StartsWith("GridLine_"))
                {
                    entry.Value.SetActive(false);
                }
            }
        }
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text.overflowMode == TextOverflowModes.Ellipsis)
            {
                text.overflowMode = TextOverflowModes.Truncate;
            }
            if (text.gameObject.name.StartsWith("BottomNavIcon_"))
            {
                text.text = "";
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
        SetText("ActiveTeamText", !inGame ? "NOT CONNECTED" : GameActions.IsBlue ? "BLUE  /  DEFENDER" : "RED  /  ATTACKER");
        long? left = inGame ? GameActions.PhaseSecondsLeft : null;
        SetText("PhaseTimeRemainingText", left == null ? "--:--" : Clock(left.Value));
        SetText("CreditsText", !inGame ? "" : (GameActions.IsBlue ? "CREDITS   " : "ENERGY   ") + GameActions.MyResource);
        string current = (GameActions.Phase ?? "").ToUpperInvariant();
        int currentIndex = Array.IndexOf(Phases, current);
        for (int i = 0; i < Phases.Length; i++)
        {
            string phase = Phases[i];
            bool active = i == currentIndex;
            SetTextColour("PhaseLabel_" + phase, active ? HeaderActive : Muted);
            SetTextColour("BottomNavLabel_" + phase, active ? Accent : Muted);
            SetTextColour("BottomNavIcon_" + phase, active ? Accent : Muted);
            SetImageColour("PhaseProgress_" + phase, i <= currentIndex ? Accent : ProgressOff);
        }
    }

    private static readonly Color HeaderActive = new Color(0.918f, 0.949f, 0.984f, 1f);
    private static readonly Color Muted = new Color(0.569f, 0.647f, 0.737f, 1f);
    private static readonly Color Accent = new Color(0.224f, 0.655f, 1f, 1f);
    private static readonly Color ProgressOff = new Color(0.149f, 0.220f, 0.298f, 1f);

    private void SetTextColour(string name, Color colour)
    {
        TMP_Text text = Find(name)?.GetComponent<TMP_Text>();
        if (text != null)
        {
            text.color = colour;
        }
    }

    private void SetImageColour(string name, Color colour)
    {
        Image image = Find(name)?.GetComponent<Image>();
        if (image != null)
        {
            image.color = colour;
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
        return Upper(GameActions.DeviceName(deviceId));
    }

    protected static string CardName(string card)
    {
        switch (card)
        {
            case "drone_swarm": return "DRONE SWARM";
            case "sapper": return "SAPPER BOT";
            case "spy": return "SPY";
            case "artillery": return "ARTILLERY";
            case "scout_drone": return "SCOUT DRONE";
            default: return Upper(card);
        }
    }

    protected static string WeaknessName(string weakness)
    {
        switch (weakness)
        {
            case "factory_login": return "FACTORY LOGIN";
            case "plain_http": return "PLAIN HTTP";
            case "old_version": return "OLD VERSION";
            case "no_auth": return "NO AUTH";
            default: return Upper(weakness).Replace("_", " ");
        }
    }
}