using UnityEngine;

public class DeviceTags : MonoBehaviour
{
    [SerializeField] PlacementManager placement;
    [SerializeField] float heightAboveDevice = 0.3f;

    Texture2D white;
    GUIStyle nameStyle, smallStyle;

    static readonly Color PanelCol = new Color(0.047f, 0.055f, 0.071f, 0.88f);   // 0C0E12
    static readonly Color BlueCol = new Color(0.141f, 0.408f, 1f);               // 2468FF
    static readonly Color RedCol = new Color(0.949f, 0.227f, 0.184f);           // F23A2F
    static readonly Color GreenCol = new Color(0.306f, 0.835f, 0.592f);          // 4ED597

    void Awake()
    {
        white = new Texture2D(1, 1);
        white.SetPixel(0, 0, Color.white);
        white.Apply();
    }

    void Fill(Rect r, Color c)
    {
        var old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, white);
        GUI.color = old;
    }

    void OnGUI()
    {
        var cam = Camera.main;
        if (cam == null || !GameActions.InGame) return;

        if (nameStyle == null)
        {
            nameStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            nameStyle.normal.textColor = new Color(0.93f, 0.95f, 0.98f);
            smallStyle = new GUIStyle(nameStyle) { fontSize = 18 };
            smallStyle.normal.textColor = new Color(1f, 0.75f, 0.2f);
        }

        // same scale as the screens, so the tags stay readable on dense phone displays
        float s = Mathf.Max(0.5f, Mathf.Min(Screen.width / 430f, Screen.height / 860f));
        nameStyle.fontSize = Mathf.RoundToInt(14f * s);
        smallStyle.fontSize = Mathf.RoundToInt(13f * s);

        foreach (var dev in GameActions.Devices)
        {
            string id = (string)dev["id"];
            Transform t = placement.GetDevice(id);
            if (t == null) continue;

            Vector3 sp = cam.WorldToScreenPoint(t.position + Vector3.up * heightAboveDevice);
            if (sp.z <= 0f) continue;

            string line = "";
            string status = (string)dev["status"];
            if (!string.IsNullOrEmpty(status) && status != "online") line = status;
            foreach (var atk in GameActions.PendingAttacks)
                if ((string)atk["device_id"] == id)
                    line = "Attack in " + GameActions.AttackSecondsLeft(atk) + "s";

            float w = 118f * s, h = (line.Length > 0 ? 50f : 32f) * s;
            var box = new Rect(sp.x - w / 2f, Screen.height - sp.y - h, w, h);
            bool captured = GameActions.IsCaptured(dev);

            Fill(box, PanelCol);
            Fill(new Rect(box.x, box.y, 4f * s, box.height), captured ? RedCol : BlueCol);
            GUI.Label(new Rect(box.x + 10f * s, box.y + 2f * s, w - 12f * s, 20f * s),
                      GameActions.DeviceName(id) + (captured ? " (captured)" : ""), nameStyle);

            int hp = dev.Value<int?>("health") ?? 100;
            int max = Mathf.Max(1, dev.Value<int?>("max_health") ?? 100);
            var bar = new Rect(box.x + 10f * s, box.y + 23f * s, w - 20f * s, 4f * s);
            Fill(bar, new Color(0.03f, 0.07f, 0.12f));
            Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(hp / (float)max), bar.height),
                 hp * 3 < max ? RedCol : GreenCol);

            if (line.Length > 0)
                GUI.Label(new Rect(box.x + 10f * s, box.y + 28f * s, w - 12f * s, 20f * s), line, smallStyle);
        }
    }
}