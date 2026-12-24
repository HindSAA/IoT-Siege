using UnityEngine;

public class DeviceTags : MonoBehaviour
{
    [SerializeField] PlacementManager placement;
    [SerializeField] float heightAboveDevice = 0.3f;

    Texture2D white;
    GUIStyle nameStyle, smallStyle;

    static readonly Color PanelCol = new Color(0.063f, 0.114f, 0.176f, 0.92f);   // 101D2D
    static readonly Color BlueCol = new Color(0.224f, 0.655f, 1f);               // 39A7FF
    static readonly Color RedCol = new Color(1f, 0.396f, 0.463f);                // FF6576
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

        foreach (var dev in GameActions.Devices)
        {
            string id = (string)dev["id"];
            Transform t = placement.GetDevice(id);
            if (t == null) continue;

            Vector3 sp = cam.WorldToScreenPoint(t.position + Vector3.up * heightAboveDevice);
            if (sp.z <= 0f) continue;

            float w = 170f, h = 56f;
            var box = new Rect(sp.x - w / 2f, Screen.height - sp.y - h, w, h);
            bool captured = GameActions.IsCaptured(dev);

            Fill(box, PanelCol);
            Fill(new Rect(box.x, box.y, 6f, box.height), captured ? RedCol : BlueCol);
            GUI.Label(new Rect(box.x + 12f, box.y + 2f, w - 16f, 28f),
                      GameActions.DeviceName(id) + (captured ? "  CAPTURED" : ""), nameStyle);

            int hp = dev.Value<int?>("health") ?? 100;
            int max = Mathf.Max(1, dev.Value<int?>("max_health") ?? 100);
            var bar = new Rect(box.x + 12f, box.y + 34f, w - 24f, 10f);
            Fill(bar, new Color(0.03f, 0.07f, 0.12f));
            Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(hp / (float)max), bar.height),
                 hp * 3 < max ? RedCol : GreenCol);

            string line = "";
            string status = (string)dev["status"];
            if (!string.IsNullOrEmpty(status) && status != "online") line = status.ToUpper();
            foreach (var atk in GameActions.PendingAttacks)
                if ((string)atk["device_id"] == id)
                    line = "ATTACK " + GameActions.AttackSecondsLeft(atk) + "s";
            if (line.Length > 0)
                GUI.Label(new Rect(box.x + 12f, box.y + 46f, w - 16f, 24f), line, smallStyle);
        }
    }
}