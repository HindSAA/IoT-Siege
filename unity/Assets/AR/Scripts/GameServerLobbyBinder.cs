using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Connects the Member 4 lobby controls to the game server and exposes its filtered state.</summary>
public sealed class GameServerLobbyBinder : MonoBehaviour
{
    [SerializeField] private TMP_InputField serverAddressInput;
    [SerializeField] private TMP_InputField matchCodeInput;
    [SerializeField] private Button connectButton;
    [SerializeField] private TMP_Text connectButtonLabel;
    [SerializeField] private TMP_Text connectStatusText;
    [SerializeField] private TMP_Text lobbyStatusText;
    [SerializeField] private TMP_Text opponentStatusText;
    [SerializeField] private Button readyButton;
    [SerializeField] private TMP_Text readyButtonLabel;

    private GameServerClient server;
    public GameServerClient Client => server;

    private void Awake()
    {
        serverAddressInput = FindNamed<TMP_InputField>("ServerAddressInput");
        matchCodeInput = FindNamed<TMP_InputField>("MatchCodeInput");
        connectButton = FindNamed<Button>("ConnectButton");
        connectButtonLabel = FindNamed<TMP_Text>("ConnectButtonLabel");
        connectStatusText = FindNamed<TMP_Text>("ConnectStatusText");
        lobbyStatusText = FindNamed<TMP_Text>("LobbyStatusText");
        opponentStatusText = FindNamed<TMP_Text>("OpponentStatusText");
        readyButton = FindNamed<Button>("ReadyButton");
        readyButtonLabel = FindNamed<TMP_Text>("ReadyButtonLabel");

        server = GameServerClient.GetOrCreate();
        server.Connected += OnConnected;
        server.Disconnected += OnDisconnected;
        server.StateReceived += OnStateReceived;
        server.ErrorReceived += OnServerError;
        if (connectButton != null) connectButton.onClick.AddListener(ConnectClicked);
        if (readyButton != null) readyButton.onClick.AddListener(ReadyClicked);
        SetStatus(server.IsConnected ? "CONNECTED AS " + server.Role.ToUpperInvariant() : "NOT CONNECTED");
    }

    private void OnDestroy()
    {
        if (connectButton != null) connectButton.onClick.RemoveListener(ConnectClicked);
        if (readyButton != null) readyButton.onClick.RemoveListener(ReadyClicked);
        if (server == null) return;
        server.Connected -= OnConnected;
        server.Disconnected -= OnDisconnected;
        server.StateReceived -= OnStateReceived;
        server.ErrorReceived -= OnServerError;
    }

    private async void ConnectClicked()
    {
        if (serverAddressInput == null || matchCodeInput == null)
        {
            SetStatus("CONNECTION FIELDS NOT FOUND");
            return;
        }

        if (connectButton != null) connectButton.interactable = false;
        SetStatus("CONNECTING…");
        try
        {
            await server.ConnectAsync(serverAddressInput.text, matchCodeInput.text);
        }
        catch (Exception error)
        {
            SetStatus(error.Message.ToUpperInvariant());
        }
        finally
        {
            if (connectButton != null) connectButton.interactable = true;
            if (connectButtonLabel != null) connectButtonLabel.text = server.IsConnected ? "RECONNECT" : "CONNECT";
        }
    }

    private async void ReadyClicked()
    {
        if (server == null || !server.IsConnected)
        {
            SetStatus("CONNECT TO THE MATCH FIRST");
            return;
        }

        try
        {
            if (readyButton != null) readyButton.interactable = false;
            if (readyButtonLabel != null) readyButtonLabel.text = "WAITING…";
            await server.SendActionAsync("ready", new JObject());
        }
        catch (Exception error)
        {
            SetStatus(error.Message.ToUpperInvariant());
            if (readyButton != null) readyButton.interactable = true;
            if (readyButtonLabel != null) readyButtonLabel.text = "READY";
        }
    }

    private void OnConnected(string role)
    {
        SetStatus("CONNECTED AS " + role.ToUpperInvariant());
        if (connectButtonLabel != null) connectButtonLabel.text = "RECONNECT";
    }

    private void OnDisconnected()
    {
        SetStatus("DISCONNECTED");
        if (connectButtonLabel != null) connectButtonLabel.text = "CONNECT";
        if (readyButton != null) readyButton.interactable = true;
        if (readyButtonLabel != null) readyButtonLabel.text = "READY";
    }

    private void OnServerError(JObject error)
    {
        var message = (string)error?["message"] ?? (string)error?["code"] ?? "Game server error";
        SetStatus(message.ToUpperInvariant());
    }

    private void OnStateReceived(JObject state)
    {
        var phase = ((string)state["phase"] ?? "lobby").Replace('_', ' ').ToUpperInvariant();
        var players = state["players"] as JObject;
        var opponentRole = server.Role == "blue" ? "red" : "blue";
        var opponent = players?[opponentRole] as JObject;
        var connected = opponent?["connected"]?.Value<bool>() ?? false;
        var ready = opponent?["ready"]?.Value<bool>() ?? false;

        if (lobbyStatusText != null)
            lobbyStatusText.text = phase == "LOBBY" ? "WAITING FOR BOTH TEAMS" : "MATCH PHASE  /  " + phase;
        if (opponentStatusText != null)
            opponentStatusText.text = opponentRole.ToUpperInvariant() + " TEAM  /  " +
                (connected ? "CONNECTED" : "OFFLINE") + (connected ? (ready ? ", READY" : ", NOT READY") : "");
        if (readyButton != null) readyButton.interactable = phase == "LOBBY" && server.IsConnected;
        if (readyButtonLabel != null && phase != "LOBBY") readyButtonLabel.text = "MATCH STARTED";
    }

    private void SetStatus(string value)
    {
        if (connectStatusText != null) connectStatusText.text = value;
    }

    private T FindNamed<T>(string objectName) where T : Component
    {
        var components = GetComponentsInChildren<T>(true);
        foreach (var component in components)
            if (component.name == objectName) return component;
        return null;
    }
}

/// <summary>Displays only coordinates included in the connected player's server-filtered state.</summary>
public sealed class GameServerCoordinateView : MonoBehaviour
{
    private GameServerClient server;
    private readonly Dictionary<string, TMP_Text> labels = new Dictionary<string, TMP_Text>();

    private void Awake()
    {
        foreach (var label in GetComponentsInChildren<TMP_Text>(true))
            labels[label.name] = label;
    }

    private void OnEnable()
    {
        GameServerClient.InstanceChanged += OnInstanceChanged;
        Attach(GameServerClient.Instance);
    }

    private void OnDisable()
    {
        GameServerClient.InstanceChanged -= OnInstanceChanged;
        Attach(null);
    }

    private void OnInstanceChanged(GameServerClient value) => Attach(value);

    private void Attach(GameServerClient value)
    {
        if (server == value) return;
        if (server != null) server.StateReceived -= OnStateReceived;
        server = value;
        if (server != null)
        {
            server.StateReceived += OnStateReceived;
            if (server.IsConnected) SetFromState(null);
        }
    }

    private void OnStateReceived(JObject state) => SetFromState(state);

    private void SetFromState(JObject state)
    {
        if (server == null) return;
        state = state ?? new JObject();
        var devices = state["devices"] as JArray;
        var coordinates = new List<string>();
        string firstTarget = null;
        if (devices != null)
        {
            foreach (var entry in devices)
            {
                var device = entry as JObject;
                var position = device?["position"] as JObject;
                if (position == null) continue;
                var id = (string)device["id"] ?? "DEVICE";
                var value = PositionText(position);
                coordinates.Add(DeviceLabel(id) + ":" + value);
                if (firstTarget == null) firstTarget = value;
            }
        }

        var ghosts = state["ghosts"] as JArray;
        if (ghosts != null)
        {
            var ghostNumber = 0;
            foreach (var entry in ghosts)
            {
                var position = (entry as JObject)?["position"] as JObject;
                if (position == null) continue;
                ghostNumber++;
                var value = PositionText(position);
                coordinates.Add("G" + ghostNumber.ToString(CultureInfo.InvariantCulture) + ":" + value);
                if (firstTarget == null) firstTarget = value;
            }
        }

        var allCoordinates = coordinates.Count == 0
            ? (server.Role == "red" ? "NO TARGET COORDINATES  /  SCOUT FIRST" : "NO DEVICES PLACED")
            : string.Join("  ", coordinates);
        SetLabel("DeviceWorldPositionText", allCoordinates);
        SetLabel("SelectedTargetCoordinatesText", allCoordinates);
        SetLabel("RevealedTargetCoordinatesText", firstTarget ??
            (server.Role == "red" ? "NO TARGET COORDINATES  /  SCOUT FIRST" : "NO DEVICES PLACED"));
    }

    private string PositionText(JObject position)
    {
        return Coordinate(position["x"]) + "," + Coordinate(position["y"]) + "," + Coordinate(position["z"]);
    }

    private static string DeviceLabel(string id)
    {
        switch (id.ToLowerInvariant())
        {
            case "router": return "HQ";
            case "camera": return "CAM";
            case "plug": return "PLUG";
            case "speaker": return "SPKR";
            default: return id.ToUpperInvariant();
        }
    }

    private static string Coordinate(JToken value)
    {
        return value == null ? "--" : value.Value<float>().ToString("0.00", CultureInfo.InvariantCulture);
    }

    private void SetLabel(string name, string value)
    {
        if (labels.TryGetValue(name, out var label)) label.text = value;
    }
}
