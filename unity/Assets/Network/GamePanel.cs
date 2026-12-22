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

    private static readonly Dictionary<string, string> ProtectionLabels = new Dictionary<string, string>
    {
        { "password_changed", "Password" },
        { "telnet_off", "Telnet off" },
        { "firmware_updated", "Firmware" },
        { "stream_auth", "Stream pw" },
    };

    private static readonly Dictionary<string, string> CardLabels = new Dictionary<string, string>
    {
        { "drone_swarm", "Drone swarm" },
        { "spy", "Spy" },
        { "sapper", "Sapper" },
        { "artillery", "Artillery" },
    };

    private static readonly Dictionary<string, string> DefenceLabels = new Dictionary<string, string>
    {
        { "lock_gate", "Lock gate" },
        { "change_guards", "Change guards" },
        { "rebuild_walls", "Rebuild walls" },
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
    private bool collapsed;

    [SerializeField] private float panelHeightShare = 0.45f;

    public static Rect PanelRect { get; private set; }

    public static bool Compact { get; set; }

    public static bool DrawerOpen { get; private set; }

    private bool wasCompact;

    public static bool IsPointerOverPanel(Vector2 screenPosition)
    {
        return PanelRect.Contains(new Vector2(screenPosition.x, Screen.height - screenPosition.y));
    }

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
        GameEvents.MatchStarted += OnMatchStarted;
        GameEvents.NewMatch += OnNewMatch;
        GameEvents.AttackLanded += OnAttackLanded;
        GameEvents.AttackBlocked += OnAttackBlocked;
        GameEvents.DefenceApplied += OnDefenceApplied;
        GameEvents.DeviceRevealed += OnDeviceRevealed;
        GameEvents.MatchOver += OnMatchOver;
        GameEvents.FixVerified += OnFixVerified;
    }

    private void OnDestroy()
    {
        GameEvents.MatchStarted -= OnMatchStarted;
        GameEvents.NewMatch -= OnNewMatch;
        GameEvents.AttackLanded -= OnAttackLanded;
        GameEvents.AttackBlocked -= OnAttackBlocked;
        GameEvents.DefenceApplied -= OnDefenceApplied;
        GameEvents.DeviceRevealed -= OnDeviceRevealed;
        GameEvents.MatchOver -= OnMatchOver;
        GameEvents.FixVerified -= OnFixVerified;
        if (Client == null)
        {
            return;
        }
        Client.Connected -= OnConnected;
        Client.Disconnected -= OnDisconnected;
        Client.ErrorReceived -= OnError;
    }

    private void OnDisable()
    {
        PanelRect = Rect.zero;
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        UnityEngine.InputSystem.Touchscreen screen = UnityEngine.InputSystem.Touchscreen.current;
        if (screen != null && screen.primaryTouch.press.isPressed)
        {
            Vector2 position = screen.primaryTouch.position.ReadValue();
            Vector2 delta = screen.primaryTouch.delta.ReadValue();
            if (IsPointerOverPanel(position))
            {
                scroll.y += delta.y / scale;
            }
        }
#else
        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Moved && IsPointerOverPanel(touch.position))
            {
                scroll.y += touch.deltaPosition.y / scale;
            }
        }
#endif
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

    private void OnMatchStarted()
    {
        Show(GameActions.IsBlue ? "Match started! Build and protect your network" : "Match started! Blue is building, get ready", true);
    }

    private void OnNewMatch()
    {
        AddLog("New match: press Ready when your team is set");
    }

    private void OnAttackLanded(string deviceId, bool captured)
    {
        Show("Attack landed: " + GameActions.DeviceName(deviceId) + (captured ? " captured!" : " damaged!"), !GameActions.IsBlue);
    }

    private void OnAttackBlocked(string deviceId, int? port)
    {
        Show("Attack blocked on " + GameActions.DeviceName(deviceId) + PortText(port), GameActions.IsBlue);
    }

    private void OnDefenceApplied(string deviceId, int? port)
    {
        Show("Defence applied on " + GameActions.DeviceName(deviceId) + PortText(port), GameActions.IsBlue);
    }

    private void OnFixVerified(string deviceId, int? port, string check, bool verified)
    {
        string what = check == "lock_gate" ? "port " + port + " closed" : "factory password gone";
        AddLog("Real scan: " + GameActions.DeviceName(deviceId) + " " + what + (verified ? ", verified" : ", NOT verified"));
    }

    private void OnDeviceRevealed(string deviceId)
    {
        Show("Hidden device found: " + GameActions.DeviceName(deviceId), !GameActions.IsBlue);
    }

    private void OnMatchOver(string winner)
    {
        bool won = winner == GameActions.Role;
        Show((won ? "You win! " : "You lose. ") + Capitalise(winner) + " team wins", won);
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
        if (Compact != wasCompact)
        {
            collapsed = Compact;
            wasCompact = Compact;
        }
        DrawerOpen = Compact && !collapsed;
        if (Compact && collapsed)
        {
            Rect handle = new Rect(width - 130, height * 0.5f, 120, 48);
            PanelRect = new Rect(handle.x * scale, handle.y * scale, handle.width * scale, handle.height * scale);
            if (GUI.Button(handle, "ACTIONS"))
            {
                collapsed = false;
            }
            DrawBanner(width);
            return;
        }
        float panelHeight = collapsed ? 64f : Mathf.Max(200f, height * panelHeightShare);
        Rect area = new Rect(10, height - panelHeight - 10, width - 20, panelHeight);
        PanelRect = new Rect(area.x * scale, area.y * scale, area.width * scale, area.height * scale);
        GUI.Box(area, "", GUI.skin.box);
        GUILayout.BeginArea(area);
        if (Button(Compact ? "Close actions" : collapsed ? "Show panel" : "Hide panel"))
        {
            collapsed = !collapsed;
        }
        if (!collapsed)
        {
            scroll = GUILayout.BeginScrollView(scroll);
            if (GameActions.InGame)
            {
                DrawGame();
            }
            else
            {
                DrawConnect();
            }
            DrawLog();
            GUILayout.EndScrollView();
        }
        GUILayout.EndArea();
        DrawBanner(width);
    }

    private void DrawBanner(float width)
    {
        if (banner != null && Time.realtimeSinceStartup < bannerUntil)
        {
            bannerStyle.normal.textColor = bannerColour;
            GUI.Box(new Rect(10, 20, width - 20, 110), banner, bannerStyle);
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
        string phase = GameActions.Phase;
        long? left = GameActions.PhaseSecondsLeft;
        string timer = left == null ? "" : "  " + left / 60 + ":" + (left % 60).Value.ToString("00");
        GUILayout.Label((GameActions.IsBlue ? "BLUE TEAM" : "RED TEAM") + "  |  " + PhaseName(phase) + timer, titleStyle);
        GUILayout.Label(Capitalise(GameActions.ResourceName) + ": " + GameActions.MyResource + "/" + GameActions.MyResourceMax);
        if (phase == "lobby")
        {
            DrawLobby();
        }
        else if (phase == "report")
        {
            DrawReport();
        }
        else if (GameActions.IsBlue)
        {
            DrawBlue(phase);
        }
        else
        {
            DrawRed(phase);
        }
        GUILayout.Space(10);
        if (Button("Leave"))
        {
            Client.Disconnect();
        }
    }

    private void DrawLobby()
    {
        string other = GameActions.OtherRole;
        string status = !GameActions.IsConnected(other) ? "not connected" : GameActions.IsReady(other) ? "ready" : "connected, not ready";
        GUILayout.Label("Lobby: the match starts when both teams are ready.");
        GUILayout.Label(Capitalise(other) + " team: " + status);
        if (GameActions.IsReady(GameActions.Role))
        {
            GUILayout.Label("You are ready. Waiting for the " + other + " team...");
        }
        else if (Button("Ready"))
        {
            GameActions.Ready();
        }
    }

    private void DrawReport()
    {
        GUILayout.Label("Match over: " + Capitalise(GameActions.Winner) + " team wins", titleStyle);
        if (Button("Play again"))
        {
            GameActions.NewMatch();
        }
    }

    private void DrawBlue(string phase)
    {
        if (phase == "build")
        {
            GUILayout.Label("Place every device, buy protections (cost in credits), then end the build.");
            foreach (JObject dev in GameActions.Devices)
            {
                string id = (string)dev["id"];
                bool placed = GameActions.IsPlaced(dev);
                GUILayout.Label(DeviceTitle(dev) + " " + (placed ? "placed" : "not placed") + "\n" + PortsText(dev));
                if (Button((placed ? "Move " : "Place ") + id))
                {
                    float[] spot = StandInSpots[id];
                    GameActions.Place(id, spot[0], spot[1], spot[2], 0f);
                }
                GUILayout.BeginHorizontal();
                foreach (string protection in GameActions.Protections)
                {
                    if (GameActions.CanBuy(dev, protection) && Button(ProtectionLabels[protection] + " " + GameActions.ProtectionCost(protection)))
                    {
                        GameActions.Buy(id, protection);
                    }
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(8);
            }
            if (Button("End build"))
            {
                GameActions.EndPhase();
            }
        }
        else if (phase == "hide")
        {
            GUILayout.Label("Hide devices inside real objects so Red has to find them. HQ stays visible.");
            foreach (JObject dev in GameActions.Devices)
            {
                string id = (string)dev["id"];
                if (id == "router")
                {
                    continue;
                }
                string hidden = GameActions.HiddenIn(dev);
                GUILayout.Label(DeviceTitle(dev) + " " + (hidden == null ? "visible" : "hidden in the " + hidden));
                GUILayout.BeginHorizontal();
                foreach (string spot in GameActions.HidingSpots)
                {
                    if (Button(spot))
                    {
                        GameActions.Hide(id, spot);
                    }
                }
                GUILayout.EndHorizontal();
            }
            if (Button("Start the match"))
            {
                GameActions.EndPhase();
            }
        }
        else
        {
            bool battle = phase == "battle";
            DrawIncoming(battle);
            foreach (JObject dev in GameActions.Devices)
            {
                DrawBlueDevice(dev, battle);
            }
        }
    }

    private void DrawIncoming(bool battle)
    {
        bool any = false;
        foreach (JObject attack in GameActions.PendingAttacks)
        {
            any = true;
            string id = (string)attack["device_id"];
            int port = (int)attack["port"];
            string card = (string)attack["card"];
            GUILayout.Label("<color=#ff5555><b>INCOMING</b></color> " + card + " on " + GameActions.DeviceName(id) + " port " + port + ", lands in " + GameActions.AttackSecondsLeft(attack) + " s");
            if (!battle)
            {
                continue;
            }
            GUILayout.BeginHorizontal();
            foreach (string defence in GameActions.DefencesAgainst(card))
            {
                if (Button(DefenceLabels[defence] + " " + GameActions.DefenceCost(defence)))
                {
                    if (defence == "lock_gate")
                    {
                        GameActions.Defend(defence, id, port);
                    }
                    else
                    {
                        GameActions.Defend(defence, id);
                    }
                }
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
        bool captured = GameActions.IsCaptured(dev);
        string owner = captured ? " <color=#ff5555><b>CAPTURED</b></color>" : "";
        string status = GameActions.IsOnline(dev) ? "" : " (" + dev["status"] + ")";
        string health = (int)dev["health"] < (int)dev["max_health"] ? " health " + dev["health"] : "";
        GUILayout.Label(DeviceTitle(dev) + owner + status + health + "\n" + PortsText(dev));
        if (!battle)
        {
            return;
        }
        GUILayout.BeginHorizontal();
        if (captured && Button("Rebuild " + GameActions.DefenceCost("rebuild")))
        {
            GameActions.Defend("rebuild", id);
        }
        if (GameActions.IsOnline(dev) && Button("Quarantine " + GameActions.DefenceCost("quarantine")))
        {
            GameActions.Defend("quarantine", id);
        }
        foreach (JObject port in GameActions.OpenPorts(dev))
        {
            int number = (int)port["port"];
            if (Button("Lock " + number))
            {
                GameActions.Defend("lock_gate", id, number);
            }
        }
        GUILayout.EndHorizontal();
    }

    private void DrawRed(string phase)
    {
        if (phase != "recon" && phase != "battle")
        {
            GUILayout.Label("Blue is building and hiding their network. Get ready.");
            return;
        }
        bool battle = phase == "battle";
        GUILayout.Label(battle ? "Attack: pick a weakness and launch a card (cost in energy)." : "Recon: scout the network and find hidden devices. Attacks unlock in battle.");
        if (Button("Scout drone " + GameActions.CardCost("scout_drone") + ": scan the network"))
        {
            GameActions.Scout();
        }
        foreach (JObject ghost in GameActions.Ghosts)
        {
            string ghostId = (string)ghost["ghost_id"];
            GUILayout.Label("Something is hidden in an object. What is it? (stand-in for the AI camera)");
            GUILayout.BeginHorizontal();
            foreach (string spot in GameActions.HidingSpots)
            {
                if (Button(spot))
                {
                    GameActions.Reveal(ghostId, spot, 0.9f);
                }
            }
            if (Button("Tap reveal " + GameActions.TapRevealCost))
            {
                GameActions.TapReveal(ghostId);
            }
            GUILayout.EndHorizontal();
        }
        if (!GameActions.Devices.Any())
        {
            GUILayout.Label("No devices found yet. Use the scout drone.");
        }
        foreach (JObject dev in GameActions.Devices)
        {
            DrawRedDevice(dev, battle);
        }
        foreach (JObject attack in GameActions.PendingAttacks)
        {
            GUILayout.Label("Your " + attack["card"] + " on " + GameActions.DeviceName((string)attack["device_id"]) + " port " + attack["port"] + " lands in " + GameActions.AttackSecondsLeft(attack) + " s");
        }
    }

    private void DrawRedDevice(JObject dev, bool battle)
    {
        string id = (string)dev["id"];
        bool mine = GameActions.IsCaptured(dev);
        string owner = mine ? " <color=#55dd55><b>CAPTURED</b></color>" : "";
        string status = GameActions.IsOnline(dev) ? "" : " (" + dev["status"] + ")";
        GUILayout.Label(DeviceTitle(dev) + " " + dev["ip"] + owner + status + "\n" + PortsText(dev));
        if (!battle || mine)
        {
            return;
        }
        foreach (JObject port in GameActions.OpenPorts(dev))
        {
            int number = (int)port["port"];
            GUILayout.BeginHorizontal();
            GUILayout.Label("Port " + number, GUILayout.Width(80));
            foreach (string card in GameActions.UsableCards(port))
            {
                if (Button(CardLabels[card] + " " + GameActions.CardCost(card)))
                {
                    GameActions.Attack(card, id, number);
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

    private static string DeviceTitle(JObject dev)
    {
        return "<b>" + dev["name"] + "</b> (" + dev["id"] + ")";
    }

    private static string PortsText(JObject dev)
    {
        List<string> lines = new List<string>();
        foreach (JObject port in GameActions.Ports(dev))
        {
            string head = port["port"] + " " + port["service"] + (GameActions.IsNull(port["version"]) ? "" : " " + port["version"]);
            if (!GameActions.IsOpen(port))
            {
                lines.Add("<color=#888888>" + head + " closed</color>");
                continue;
            }
            string colour = RiskColours.TryGetValue((string)port["risk"], out string found) ? found : "#ffffff";
            List<string> weaknesses = GameActions.Weaknesses(port).Select(weakness => weakness.Replace("_", " ")).ToList();
            lines.Add("<color=" + colour + ">" + head + "</color>" + (weaknesses.Count > 0 ? "  [" + string.Join(", ", weaknesses) + "]" : ""));
        }
        return string.Join("\n", lines);
    }

    private static string PortText(int? port)
    {
        return port == null ? "" : " port " + port;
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
}