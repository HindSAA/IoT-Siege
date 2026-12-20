using Newtonsoft.Json.Linq;
using UnityEngine;

public class ConnectForm : MonoBehaviour
{
    static Rect panelScreen, toggleScreen;   // screen rects (origin bottom-left), used to block taps

    string url, token, lastEvent = "nothing yet";
    bool open = true, subscribed;

    public static bool IsBlocked(Vector2 screenPos)
    {
        return panelScreen.Contains(screenPos) || toggleScreen.Contains(screenPos);
    }

    static Rect ToScreen(Rect gui) =>
        new Rect(gui.x, Screen.height - gui.yMax, gui.width, gui.height);

    void Start()
    {
        url = PlayerPrefs.GetString("srv", "ws://192.168.1.10:18080/ws");
        token = PlayerPrefs.GetString("tok", "");
    }

    void Subscribe(NetworkClient c)
    {
        subscribed = true;
        c.Connected += r => lastEvent = "Connected as " + r;
        c.AckReceived += (id, d) => lastEvent = "Ack " + id;
        c.ErrorReceived += (id, code, msg) => lastEvent = "Error " + code;
        c.EffectReceived += e => lastEvent = "Effect: " + e["effect"];
        c.Disconnected += code => lastEvent = "Disconnected (" + code + ")";
    }

    static string Phase(NetworkClient c)
    {
        var p = c.State != null ? c.State["phase"] : null;
        return p != null ? p.ToString() : "-";
    }

    void OnGUI()
    {
        var c = NetworkClient.Instance;
        if (c == null) { panelScreen = default; toggleScreen = default; return; }
        if (!subscribed) Subscribe(c);

        GUI.skin.label.fontSize = 24;
        GUI.skin.button.fontSize = 24;
        GUI.skin.textField.fontSize = 24;

        var toggleGui = new Rect(Screen.width - 160, 20, 140, 60);
        toggleScreen = ToScreen(toggleGui);
        if (GUI.Button(toggleGui, open ? "Hide" : "Net")) open = !open;

        if (!open) { panelScreen = default; return; }

        var panelGui = new Rect(20, 20, Mathf.Min(760f, Screen.width - 200f), 480);
        panelScreen = ToScreen(panelGui);
        GUILayout.BeginArea(panelGui, GUI.skin.box);

        if (c.IsConnected)
        {
            GUILayout.Label("Role: " + (c.Role ?? "logging in...") + "    Phase: " + Phase(c));
            GUILayout.Label("Last: " + lastEvent);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("End phase", GUILayout.Height(70))) c.Send("end_phase", null);
            if (GUILayout.Button("Refresh", GUILayout.Height(70))) c.Send("request_state", null);
            if (GUILayout.Button("Disconnect", GUILayout.Height(70))) c.Disconnect();
            GUILayout.EndHorizontal();
        }
        else
        {
            GUILayout.Label("Server address");
            url = GUILayout.TextField(url);
            GUILayout.Label("Token");
            token = GUILayout.PasswordField(token, '*');
            if (GUILayout.Button("Connect", GUILayout.Height(70)))
            {
                PlayerPrefs.SetString("srv", url);
                PlayerPrefs.SetString("tok", token);
                lastEvent = "Connecting...";
                _ = c.Connect(url.Trim(), token.Trim());
            }
            GUILayout.Label("Last: " + lastEvent);
        }
        GUILayout.EndArea();
    }
}