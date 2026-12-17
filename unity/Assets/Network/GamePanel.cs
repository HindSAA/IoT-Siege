using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class GamePanel : MonoBehaviour
{
    private const string UrlKey = "iot_siege_server_url";
    private const string TokenKey = "iot_siege_token";
    private const float ShortSide = 500f;
    private const float BannerSeconds = 4f;
    private const int LogLines = 6;

    private static readonly string[] HidingSpots = { "clock", "potted plant", "book" };
    private static readonly string[] Protections = { "password_changed", "telnet_off", "firmware_updated", "stream_auth" };

    private static readonly Dictionary<string, string> ProtectionLabels = new Dictionary<string, string>
    {
        { "password_changed", "Password 2" },
        { "telnet_off", "Telnet off 3" },
        { "firmware_updated", "Firmware 3" },
        { "stream_auth", "Stream pw 2" },
    };

    private static readonly Dictionary<string, float[]> StandInSpots = new Dictionary<string, float[]>
    {
        { "router", new[] { 0f, 0f, -1f } },
        { "camera", new[] { 0.6f, 0f, -1.2f } },
        { "plug", new[] { -0.6f, 0f, -1.2f } },
        { "speaker", new[] { 0f, 0f, -1.8f } },
    };

    private static readonly Dictionary<string, string> RiskColours = new Dictionary<string, string>
    {
        { "red", "#ff5555" },
        { "amber", "#ffb000" },
        { "green", "#55dd55" },
    };

    private static readonly Dictionary<string, string> CardLabels = new Dictionary<string, string>
    {
        { "drone_swarm", "Drone swarm 4" },
        { "spy", "Spy 3" },
        { "sapper", "Sapper 5" },
        { "artillery", "Artillery 6" },
    };

    private static readonly Dictionary<string, string> CardWeakness = new Dictionary<string, string>
    {
        { "drone_swarm", "factory_login" },
        { "spy", "plain_http" },
        { "sapper", "old_version" },
    };

    private string serverUrl;
    private string token;
    private bool connecting;
    private Vector2 scroll;
    private float scale = 1f;
    private readonly List<string> log = new List<string>();
    private string banner;
    private Color bannerColour;
    private float bannerUntil;
    private GUIStyle titleStyle;
    private GUIStyle bannerStyle;

    private NetworkClient Client => NetworkClient.Instance;

    private void Start()
    {
        serverUrl = PlayerPrefs.GetString(UrlKey, "ws://192.168.1.10:18080/ws");
        token = PlayerPrefs.GetString(TokenKey, "");
        if (Client == null)
        {
            Debug.LogWarning("[Game] No NetworkClient in the scene");
            return;
        }
        Client.Connected += OnConnected;
        Client.Disconnected += OnDisconnected;
        Client.ErrorReceived += OnError;
        Client.EffectReceived += OnEffect;
    }

    private void OnDestroy()
    {
        if (Client == null)
        {
            return;
        }
        Client.Connected -= OnConnected;
        Client.Disconnected -= OnDisconnected;
        Client.ErrorReceived -= OnError;
        Client.EffectReceived -= OnEffect;
    }

    private void Update()
    {
        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Moved)
            {
                scroll.y += touch.deltaPosition.y / scale;
            }
        }
    }

    private void OnConnected(string role)
    {
        connecting = false;
        AddLog("Logged in as " + role);
    }

    private void OnDisconnected(int code)
    {
        connecting = false;
        if (code == 1008)
        {
            AddLog("Refused: wrong token, or this team logged in from another phone");
        }
        else
        {
            AddLog("Connection lost or server unreachable (code " + code + ")");
        }
    }

    private void OnError(string requestId, string code, string message)
    {
        AddLog("Refused: " + message);
    }

    private void OnEffect(JObject effect)
    {
        string kind = (string)effect["effect"];
        string deviceId = (string)effect["device_id"];
        string device = DeviceName(deviceId);
        string port = IsNull(effect["port"]) ? "" : " port " + effect["port"];
        bool blue = Client.Role == "blue";
        switch (kind)
        {
            case "attack_landed":
                bool captured = DeviceOwner(deviceId) == "red";
                Show("Attack landed: " + device + (captured ? " captured!" : " damaged!"), !blue);
                break;
            case "attack_blocked":
                Show("Attack blocked on " + device + port, blue);
                break;
            case "fix_confirmed":
                Show("Defence applied on " + device + port, blue);
                break;
            case "device_revealed":
                Show("Hidden device found: " + device, !blue);
                break;
            case "match_over":
                string winner = (string)effect["winner"];
                Show((winner == Client.Role ? "You win! " : "You lose. ") + Capitalise(winner) + " team wins", winner == Client.Role);
                break;
            default:
                AddLog("Event: " + kind);
                break;
        }
    }

    private void Show(string text, bool good)
    {
        banner = text;
        bannerColour = good ? new Color(0.35f, 1f, 0.45f) : new Color(1f, 0.35f, 0.35f);
        bannerUntil = Time.realtimeSinceStartup + BannerSeconds;
        AddLog(text);
    }

    private void AddLog(string line)
    {
        log.Insert(0, line);
        if (log.Count > LogLines)
        {
            log.RemoveAt(log.Count - 1);
        }
    }

    private void OnGUI()
    {
        if (Client == null)
        {
            return;
        }
        SetUpStyles();
        scale = Mathf.Max(0.5f, Mathf.Min(Screen.width, Screen.height) / ShortSide);
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        GUILayout.BeginArea(new Rect(10, 10, width - 20, height - 20));
        scroll = GUILayout.BeginScrollView(scroll);
        if (!Client.IsConnected || Client.Role == null || Client.State == null)
        {
            DrawConnect();
        }
        else
        {
            DrawGame();
        }
        DrawLog();
        GUILayout.EndScrollView();
        GUILayout.EndArea();
        if (banner != null && Time.realtimeSinceStartup < bannerUntil)
        {
            bannerStyle.normal.textColor = bannerColour;
            GUI.Box(new Rect(10, height * 0.4f, width - 20, 110), banner, bannerStyle);
        }
    }

    private void SetUpStyles()
    {
        if (titleStyle != null)
        {
            return;
        }
        GUI.skin.label.fontSize = 18;
        GUI.skin.label.wordWrap = true;
        GUI.skin.label.richText = true;
        GUI.skin.button.fontSize = 18;
        GUI.skin.textField.fontSize = 18;
        GUI.skin.verticalScrollbar.fixedWidth = 24;
        GUI.skin.verticalScrollbarThumb.fixedWidth = 24;
        titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
        bannerStyle = new GUIStyle(GUI.skin.box) { fontSize = 28, fontStyle = FontStyle.Bold, wordWrap = true, alignment = TextAnchor.MiddleCenter };
    }

    private bool Button(string text)
    {
        return GUILayout.Button(text, GUILayout.MinHeight(44));
    }

    private void DrawConnect()
    {
        GUILayout.Label("IoT Siege", titleStyle);
        GUILayout.Label("Server address");
        serverUrl = GUILayout.TextField(serverUrl, 200, GUILayout.MinHeight(40));
        GUILayout.Label("Team token");
        token = GUILayout.PasswordField(token, '*', 200, GUILayout.MinHeight(40));
        if (connecting)
        {
            GUILayout.Label("Connecting...");
            return;
        }
        if (Button("Connect"))
        {
            Connect();
        }
        if (token.Length > 0 && Button("Forget token"))
        {
            token = "";
            PlayerPrefs.DeleteKey(TokenKey);
            PlayerPrefs.Save();
        }
    }

    private void Connect()
    {
        serverUrl = serverUrl.Trim();
        token = token.Trim();
        PlayerPrefs.SetString(UrlKey, serverUrl);
        PlayerPrefs.SetString(TokenKey, token);
        PlayerPrefs.Save();
        connecting = true;
        AddLog("Connecting to " + serverUrl);
        _ = Client.Connect(serverUrl, token);
    }

    private void DrawGame()
    {
        JObject state = Client.State;
        string role = Client.Role;
        string phase = (string)state["phase"];
        GUILayout.Label((role == "blue" ? "BLUE TEAM" : "RED TEAM") + "  |  " + PhaseName(phase) + TimerText(state), titleStyle);
        JToken me = state["players"][role];
        if (role == "blue")
        {
            GUILayout.Label("Credits: " + me["credits"] + "/" + me["credits_max"]);
        }
        else
        {
            GUILayout.Label("Energy: " + me["energy"] + "/" + me["energy_max"]);
        }
        if (phase == "report")
        {
            DrawReport(state);
        }
        else if (role == "blue")
        {
            DrawBlue(state, phase);
        }
        else
        {
            DrawRed(state, phase);
        }
        GUILayout.Space(10);
        if (Button("Leave"))
        {
            Client.Disconnect();
        }
    }

    private void DrawReport(JObject state)
    {
        string winner = (string)state["winner"];
        GUILayout.Label("Match over: " + Capitalise(winner) + " team wins", titleStyle);
        GUILayout.Label("Restart the server to play a new match.");
    }

    private void DrawBlue(JObject state, string phase)
    {
        JArray devices = (JArray)state["devices"];
        if (phase == "build")
        {
            GUILayout.Label("Place every device, buy protections (cost in credits), then end the build.");
            foreach (JObject dev in devices)
            {
                string id = (string)dev["id"];
                bool placed = !IsNull(dev["position"]);
                GUILayout.Label("<b>" + dev["name"] + "</b> (" + id + ") " + (placed ? "placed" : "not placed") + "\n" + PortsText(dev));
                if (Button((placed ? "Move " : "Place ") + id))
                {
                    Place(id);
                }
                GUILayout.BeginHorizontal();
                foreach (string protection in Protections)
                {
                    if (CanBuy(dev, protection) && Button(ProtectionLabels[protection]))
                    {
                        Buy(id, protection);
                    }
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(8);
            }
            if (Button("End build"))
            {
                EndPhase();
            }
        }
        else if (phase == "hide")
        {
            GUILayout.Label("Hide devices inside real objects so Red has to find them. HQ stays visible.");
            foreach (JObject dev in devices)
            {
                string id = (string)dev["id"];
                if (id == "router")
                {
                    continue;
                }
                string hidden = IsNull(dev["hidden_in"]) ? "visible" : "hidden in the " + dev["hidden_in"];
                GUILayout.Label("<b>" + dev["name"] + "</b> (" + id + ") " + hidden);
                GUILayout.BeginHorizontal();
                foreach (string spot in HidingSpots)
                {
                    if (Button(spot))
                    {
                        Hide(id, spot);
                    }
                }
                GUILayout.EndHorizontal();
            }
            if (Button("Start the match"))
            {
                EndPhase();
            }
        }
        else
        {
            DrawIncoming(state, phase == "battle");
            foreach (JObject dev in devices)
            {
                DrawBlueDevice(dev, phase == "battle");
            }
        }
    }

    private void DrawIncoming(JObject state, bool battle)
    {
        bool any = false;
        foreach (JObject attack in (JArray)state["attacks"])
        {
            if ((string)attack["status"] != "pending")
            {
                continue;
            }
            any = true;
            string id = (string)attack["device_id"];
            int port = (int)attack["port"];
            string card = (string)attack["card"];
            GUILayout.Label("<color=#ff5555><b>INCOMING</b></color> " + card + " on " + DeviceName(id) + " port " + port + ", lands in " + SecondsLeft((long)attack["lands_at"]) + " s");
            if (!battle)
            {
                continue;
            }
            GUILayout.BeginHorizontal();
            if (Button("Lock gate 3"))
            {
                Defend("lock_gate", id, port);
            }
            if (card == "drone_swarm" && Button("Change guards 2"))
            {
                Defend("change_guards", id, null);
            }
            if (card == "sapper" && Button("Rebuild walls 3"))
            {
                Defend("rebuild_walls", id, null);
            }
            GUILayout.EndHorizontal();
        }
        if (!any)
        {
            GUILayout.Label(battle ? "No incoming attacks right now." : "Red is scouting your network. Defences unlock when the battle starts.");
        }
    }

    private void DrawBlueDevice(JObject dev, bool battle)
    {
        string id = (string)dev["id"];
        string owner = (string)dev["owner"] == "red" ? " <color=#ff5555><b>CAPTURED</b></color>" : "";
        string status = (string)dev["status"] == "online" ? "" : " (" + dev["status"] + ")";
        string health = (int)dev["health"] < (int)dev["max_health"] ? " health " + dev["health"] : "";
        GUILayout.Label("<b>" + dev["name"] + "</b> (" + id + ")" + owner + status + health + "\n" + PortsText(dev));
        if (!battle)
        {
            return;
        }
        GUILayout.BeginHorizontal();
        if ((string)dev["owner"] == "red" && Button("Rebuild 3"))
        {
            Defend("rebuild", id, null);
        }
        foreach (JObject port in (JArray)dev["ports"])
        {
            int number = (int)port["port"];
            if ((string)port["state"] == "open" && Button("Lock " + number))
            {
                Defend("lock_gate", id, number);
            }
        }
        GUILayout.EndHorizontal();
    }

    private void DrawRed(JObject state, string phase)
    {
        if (phase != "recon" && phase != "battle")
        {
            GUILayout.Label("Blue is building and hiding their network. Get ready.");
            return;
        }
        bool battle = phase == "battle";
        GUILayout.Label(battle ? "Attack: pick a weakness and launch a card (cost in energy)." : "Recon: scout the network and find hidden devices. Attacks unlock in battle.");
        if (Button("Scout drone 2: scan the network"))
        {
            Play("scout_drone", null, null);
        }
        JArray ghosts = state["ghosts"] as JArray ?? new JArray();
        foreach (JObject ghost in ghosts)
        {
            GUILayout.Label("Something is hidden in an object. What is it? (stand-in for the AI camera)");
            GUILayout.BeginHorizontal();
            foreach (string spot in HidingSpots)
            {
                if (Button(spot))
                {
                    Reveal((string)ghost["ghost_id"], spot);
                }
            }
            GUILayout.EndHorizontal();
        }
        JArray devices = (JArray)state["devices"];
        if (devices.Count == 0)
        {
            GUILayout.Label("No devices found yet. Use the scout drone.");
        }
        foreach (JObject dev in devices)
        {
            DrawRedDevice(dev, battle);
        }
        foreach (JObject attack in (JArray)state["attacks"])
        {
            if ((string)attack["status"] == "pending")
            {
                GUILayout.Label("Your " + attack["card"] + " on " + DeviceName((string)attack["device_id"]) + " port " + attack["port"] + " lands in " + SecondsLeft((long)attack["lands_at"]) + " s");
            }
        }
    }

    private void DrawRedDevice(JObject dev, bool battle)
    {
        string id = (string)dev["id"];
        bool mine = (string)dev["owner"] == "red";
        string owner = mine ? " <color=#55dd55><b>CAPTURED</b></color>" : "";
        string status = (string)dev["status"] == "online" ? "" : " (" + dev["status"] + ")";
        GUILayout.Label("<b>" + dev["name"] + "</b> (" + id + ") " + dev["ip"] + owner + status + "\n" + PortsText(dev));
        if (!battle || mine)
        {
            return;
        }
        foreach (JObject port in (JArray)dev["ports"])
        {
            if ((string)port["state"] != "open")
            {
                continue;
            }
            int number = (int)port["port"];
            JArray weaknesses = (JArray)port["weaknesses"];
            GUILayout.BeginHorizontal();
            GUILayout.Label("Port " + number, GUILayout.Width(80));
            foreach (KeyValuePair<string, string> card in CardLabels)
            {
                bool usable = !CardWeakness.TryGetValue(card.Key, out string needed) || weaknesses.Any(w => (string)w == needed);
                if (usable && Button(card.Value))
                {
                    Play(card.Key, id, number);
                }
            }
            GUILayout.EndHorizontal();
        }
    }

    private void DrawLog()
    {
        if (log.Count == 0)
        {
            return;
        }
        GUILayout.Space(10);
        GUILayout.Label("<b>Events</b>");
        foreach (string line in log)
        {
            GUILayout.Label(line);
        }
    }

    private void Place(string id)
    {
        float[] spot = StandInSpots[id];
        Client.Send("place_device", new { device_id = id, position = new { x = spot[0], y = spot[1], z = spot[2], rot_y = 0f } });
    }

    private void Buy(string id, string protection)
    {
        Client.Send("buy_protection", new { device_id = id, protection = protection });
    }

    private void Hide(string id, string spot)
    {
        Client.Send("hide_device", new { device_id = id, hidden_in = spot });
    }

    private void EndPhase()
    {
        Client.Send("end_phase", null);
    }

    private void Play(string card, string id, int? port)
    {
        if (id == null)
        {
            Client.Send("play_card", new { card = card });
        }
        else
        {
            Client.Send("play_card", new { card = card, device_id = id, port = port });
        }
    }

    private void Reveal(string ghostId, string spot)
    {
        Client.Send("reveal_device", new { ghost_id = ghostId, label = spot, confidence = 0.9 });
    }

    private void Defend(string defence, string id, int? port)
    {
        if (port == null)
        {
            Client.Send("apply_defence", new { defence = defence, device_id = id });
        }
        else
        {
            Client.Send("apply_defence", new { defence = defence, device_id = id, port = port });
        }
    }

    private static bool CanBuy(JObject dev, string protection)
    {
        if ((bool)dev["protections"][protection])
        {
            return false;
        }
        if (protection == "telnet_off")
        {
            return ((JArray)dev["ports"]).Any(p => (int)p["port"] == 23);
        }
        if (protection == "stream_auth")
        {
            return (string)dev["id"] == "camera";
        }
        return true;
    }

    private static string PortsText(JObject dev)
    {
        List<string> lines = new List<string>();
        foreach (JObject port in (JArray)dev["ports"])
        {
            string head = port["port"] + " " + port["service"] + (IsNull(port["version"]) ? "" : " " + port["version"]);
            if ((string)port["state"] != "open")
            {
                lines.Add("<color=#888888>" + head + " closed</color>");
                continue;
            }
            string colour = RiskColours.TryGetValue((string)port["risk"], out string found) ? found : "#ffffff";
            List<string> weaknesses = new List<string>();
            foreach (JToken weakness in (JArray)port["weaknesses"])
            {
                weaknesses.Add(((string)weakness).Replace("_", " "));
            }
            lines.Add("<color=" + colour + ">" + head + "</color>" + (weaknesses.Count > 0 ? "  [" + string.Join(", ", weaknesses) + "]" : ""));
        }
        return string.Join("\n", lines);
    }

    private JObject FindDevice(string id)
    {
        if (id == null || Client.State == null)
        {
            return null;
        }
        foreach (JObject dev in (JArray)Client.State["devices"])
        {
            if ((string)dev["id"] == id)
            {
                return dev;
            }
        }
        return null;
    }

    private string DeviceName(string id)
    {
        JObject dev = FindDevice(id);
        return dev == null ? id : (string)dev["name"];
    }

    private string DeviceOwner(string id)
    {
        JObject dev = FindDevice(id);
        return dev == null ? null : (string)dev["owner"];
    }

    private string TimerText(JObject state)
    {
        if (IsNull(state["phase_ends_at"]))
        {
            return "";
        }
        long seconds = SecondsLeft((long)state["phase_ends_at"]);
        return "  " + seconds / 60 + ":" + (seconds % 60).ToString("00");
    }

    private long SecondsLeft(long endsAtMs)
    {
        return Math.Max(0, (endsAtMs - Client.ServerNowMs() + 999) / 1000);
    }

    private static string PhaseName(string phase)
    {
        switch (phase)
        {
            case "lobby": return "Lobby";
            case "build": return "Build";
            case "hide": return "Hide";
            case "recon": return "Recon";
            case "battle": return "Battle";
            case "report": return "Match over";
            default: return phase;
        }
    }

    private static string Capitalise(string text)
    {
        return string.IsNullOrEmpty(text) ? "" : char.ToUpper(text[0]) + text.Substring(1);
    }

    private static bool IsNull(JToken token)
    {
        return token == null || token.Type == JTokenType.Null;
    }
}