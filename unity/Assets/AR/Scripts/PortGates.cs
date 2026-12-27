using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class PortGates : MonoBehaviour
{
    [SerializeField] PlacementManager placement;
    [SerializeField] Transform root;              // MarkerRoot
    [SerializeField] float height = 0.34f;        // gate row above the device base, metres
    [SerializeField] float spacing = 0.075f;

    class Gate { public GameObject go; public Material mat; public string label; }

    readonly Dictionary<string, Gate> gates = new();
    readonly Dictionary<string, Transform> holders = new();
    Shader shader;
    GUIStyle style;
    float next;

    static readonly Color RedC = new Color(1f, 0.40f, 0.46f);
    static readonly Color AmberC = new Color(1f, 0.75f, 0.20f);
    static readonly Color GreenC = new Color(0.31f, 0.84f, 0.59f);
    static readonly Color WallC = new Color(0.40f, 0.46f, 0.55f);

    static Color RiskColor(string risk)
    {
        switch (risk)
        {
            case "red": return RedC;
            case "amber": return AmberC;
            default: return GreenC;
        }
    }

    Transform GetHolder(string id)
    {
        if (!holders.TryGetValue(id, out var h) || h == null)
        {
            h = new GameObject("gates-" + id).transform;
            if (root != null) h.SetParent(root, false);
            holders[id] = h;
        }
        return h;
    }

    void Update()
    {
        if (Time.time < next) return;
        next = Time.time + 0.3f;
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) return;

        var keepGates = new HashSet<string>();
        var keepHolders = new HashSet<string>();

        if (GameActions.InGame)
        {
            foreach (var dev in GameActions.Devices)
            {
                string id = (string)dev["id"];
                var t = placement.GetDevice(id);
                if (t == null || !t.gameObject.activeSelf) continue;

                var ports = new List<JObject>(GameActions.Ports(dev));
                if (ports.Count == 0) continue;   // Red: no scan result for this device yet

                var holder = GetHolder(id);
                holder.position = t.position + Vector3.up * height;
                holder.rotation = t.rotation;
                keepHolders.Add(id);

                for (int i = 0; i < ports.Count; i++)
                {
                    var p = ports[i];
                    int number = (int)p["port"];
                    bool open = GameActions.IsOpen(p);
                    string key = id + ":" + number;
                    keepGates.Add(key);

                    if (!gates.TryGetValue(key, out var g) || g.go == null)
                    {
                        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        Destroy(go.GetComponent<Collider>());
                        go.transform.SetParent(holder, false);
                        var mat = new Material(shader);
                        go.GetComponent<Renderer>().material = mat;
                        g = new Gate { go = go, mat = mat };
                        gates[key] = g;
                    }
                    g.go.transform.localPosition = new Vector3((i - (ports.Count - 1) / 2f) * spacing, 0f, 0f);
                    g.go.transform.localScale = open ? new Vector3(0.035f, 0.065f, 0.012f)
                                                     : new Vector3(0.062f, 0.036f, 0.016f);
                    g.mat.color = open ? RiskColor((string)p["risk"]) : WallC;
                    g.label = number + (open ? " " + (string)p["service"] : " closed");
                }
            }
        }

        var staleGates = new List<string>();
        foreach (var kv in gates) if (!keepGates.Contains(kv.Key)) staleGates.Add(kv.Key);
        foreach (var k in staleGates)
        {
            if (gates[k].go != null) Destroy(gates[k].go);
            gates.Remove(k);
        }

        var staleHolders = new List<string>();
        foreach (var kv in holders) if (!keepHolders.Contains(kv.Key)) staleHolders.Add(kv.Key);
        foreach (var k in staleHolders)
        {
            if (holders[k] != null) Destroy(holders[k].gameObject);
            holders.Remove(k);
        }
    }

    void OnGUI()
    {
        var cam = Camera.main;
        if (cam == null || gates.Count == 0) return;
        if (style == null)
            style = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };

        foreach (var g in gates.Values)
        {
            if (g.go == null) continue;
            Vector3 sp = cam.WorldToScreenPoint(g.go.transform.position + Vector3.up * 0.05f);
            if (sp.z <= 0f) continue;
            style.normal.textColor = g.mat.color;
            GUI.Label(new Rect(sp.x - 60f, Screen.height - sp.y - 12f, 120f, 24f), g.label, style);
        }
    }
}