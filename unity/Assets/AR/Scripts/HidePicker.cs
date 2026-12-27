using UnityEngine;

public class HidePicker : MonoBehaviour
{
    string selected;
    GUIStyle label;

    static string Pretty(string spot)
    {
        switch (spot)
        {
            case "clock": return "Clock";
            case "potted plant": return "Plant";
            case "book": return "Book";
            default: return spot;
        }
    }

    static string SpotOf(string id)
    {
        var dev = GameActions.FindDevice(id);
        return dev == null ? null : GameActions.HiddenIn(dev);
    }

    static string HolderOf(string spot)
    {
        foreach (var d in GameActions.Devices)
            if (GameActions.HiddenIn(d) == spot) return (string)d["id"];
        return null;
    }

    void OnGUI()
    {
        if (!GameActions.InGame || !GameActions.IsBlue || GameActions.Phase != "hide") return;
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
            label.normal.textColor = new Color(1f, 0.8f, 0.2f);
        }
        GUI.skin.button.fontSize = 20;

        float w = Screen.width - 40f;
        float x = 20f, y = Screen.height * 0.18f;
        GUI.Box(new Rect(x - 6, y - 4, w + 12, 190f), GUIContent.none);
        GUI.Label(new Rect(x, y, w, 30f), "HIDE TOOL: 1) pick a device  2) pick an object", label);

        var ids = new System.Collections.Generic.List<string>();
        foreach (string id in GameActions.DeviceIds) if (id != "router") ids.Add(id);   // HQ can never be hidden

        float bw = (w - 10f * (ids.Count - 1)) / ids.Count;
        var old = GUI.backgroundColor;
        for (int i = 0; i < ids.Count; i++)
        {
            string spot = SpotOf(ids[i]);
            string text = GameActions.DeviceName(ids[i]) + (spot == null ? "" : "\n(" + Pretty(spot) + ")");
            GUI.backgroundColor = selected == ids[i] ? new Color(1f, 0.8f, 0.2f) : old;
            if (GUI.Button(new Rect(x + i * (bw + 10f), y + 36f, bw, 66f), text)) selected = ids[i];
        }

        var spots = GameActions.HidingSpots;
        float sw = (w - 10f * (spots.Length - 1)) / spots.Length;
        for (int i = 0; i < spots.Length; i++)
        {
            string holder = HolderOf(spots[i]);
            string text = Pretty(spots[i]) + (holder == null ? "" : "\n(" + GameActions.DeviceName(holder) + ")");
            GUI.backgroundColor = old;
            if (GUI.Button(new Rect(x + i * (sw + 10f), y + 110f, sw, 66f), text) && selected != null)
                GameActions.Hide(selected, spots[i]);
        }
        GUI.backgroundColor = old;
    }
}