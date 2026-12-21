using UnityEngine;

public class ThemedHud : MonoBehaviour
{
    [SerializeField] bool showTopBar = true;   // untick if GamePanel already draws its own header

    static readonly Color Bg = Hex("08111F"), Panel = Hex("101D2D"), TextCol = Hex("ECF3FB"),
                          Muted = Hex("91A5BC"), Blue = Hex("39A7FF"), Red = Hex("FF6576"), Green = Hex("4ED597");

    Texture2D white;
    GUIStyle label, center, big, small;
    bool dismissed;
    string lastWinner;

    static Color Hex(string h)
    {
        ColorUtility.TryParseHtmlString("#" + h, out var c);
        return c;
    }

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

    void EnsureStyles()
    {
        if (label != null) return;
        label = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        label.normal.textColor = TextCol;
        center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
        big = new GUIStyle(label) { fontSize = 72, alignment = TextAnchor.MiddleCenter };
        small = new GUIStyle(label) { fontSize = 24, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        small.normal.textColor = Muted;
    }

    void OnGUI()
    {
        if (!GameActions.InGame) return;
        EnsureStyles();

        bool blue = GameActions.IsBlue;
        Color team = blue ? Blue : Red;

        if (showTopBar)
        {
            Fill(new Rect(0, 0, Screen.width, 64), Panel);
            Fill(new Rect(0, 62, Screen.width, 2), team);

            string phase = (GameActions.Phase ?? "-").ToUpper();
            long? left = GameActions.PhaseSecondsLeft;
            string timer = left.HasValue ? (left.Value / 60) + ":" + (left.Value % 60).ToString("00") : "--:--";

            GUI.Label(new Rect(16, 0, 320, 64), (blue ? "BLUE  " : "RED  ") + phase, label);
            GUI.Label(new Rect(Screen.width / 2f - 70, 0, 140, 64), timer, center);

            int cur = GameActions.MyResource;
            int max = Mathf.Max(1, GameActions.MyResourceMax);
            float w = 220f;
            GUI.Label(new Rect(Screen.width - w - 16, 2, w, 34), GameActions.ResourceName.ToUpper() + " " + cur + "/" + max, label);
            var meter = new Rect(Screen.width - w - 16, 40, w, 12);
            Fill(meter, Bg);
            Fill(new Rect(meter.x, meter.y, w * Mathf.Clamp01(cur / (float)max), meter.height), team);
        }

        string winner = GameActions.Winner;
        if (winner != lastWinner) { lastWinner = winner; dismissed = false; }
        if (string.IsNullOrEmpty(winner) || dismissed) return;

        bool won = winner == GameActions.Role;
        Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(Bg.r, Bg.g, Bg.b, 0.9f));
        big.normal.textColor = won ? Green : Red;
        float y = Screen.height * 0.30f;
        GUI.Label(new Rect(0, y, Screen.width, 120), won ? "VICTORY" : "DEFEAT", big);
        GUI.Label(new Rect(40, y + 130, Screen.width - 80, 80),
                  winner == "blue" ? "Blue held HQ until the end." : "Red captured HQ.", small);
        GUI.skin.button.fontSize = 26;
        if (GUI.Button(new Rect(Screen.width / 2f - 160, y + 240, 320, 80), "Close")) dismissed = true;
    }
}