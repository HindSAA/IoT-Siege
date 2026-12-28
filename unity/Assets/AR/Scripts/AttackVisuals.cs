using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class AttackVisuals : MonoBehaviour
{
    public static string LastVisual = "none";

    [SerializeField] PlacementManager placement;
    [SerializeField] Transform root;                 // MarkerRoot
    [SerializeField] GameObject droneSwarmPrefab;
    [SerializeField] GameObject sapperPrefab;
    [SerializeField] GameObject scoutDronePrefab;
    [SerializeField] GameObject revealPrefab;        // Ghost model, shown when a hidden device is found
    [SerializeField] GameObject spyPrefab;           // optional: a coloured ball is drawn if empty
    [SerializeField] GameObject artilleryPrefab;     // optional

    [Header("Largest dimension, metres")]
    [SerializeField] float droneSwarmSize = 0.35f;
    [SerializeField] float sapperSize = 0.18f;
    [SerializeField] float scoutSize = 0.15f;
    [SerializeField] float revealSize = 0.25f;
    [SerializeField] float spySize = 0.12f;
    [SerializeField] float artillerySize = 0.12f;

    [Header("Approach path")]
    [SerializeField] float startDistance = 1.2f;     // metres away from the target, horizontally
    [SerializeField] float startHeight = 0.6f;       // metres above the target for flying cards

    class Active { public GameObject go; }
    class Timed { public GameObject go; public float t0, duration, radius, height; public Vector3 center; }

    readonly Dictionary<string, Active> active = new();
    readonly List<Timed> timed = new();
    NetworkClient net;
    long lastScan = -1;

    void Start()
    {
        net = NetworkClient.Instance;
        if (net != null) net.EffectReceived += OnEffect;
    }

    void OnDestroy()
    {
        if (net != null) net.EffectReceived -= OnEffect;
    }

    void Update()
    {
        if (net == null || !GameActions.InGame) { ClearAll(); lastScan = -1; return; }
        UpdateAttacks();
        CheckScout();
        UpdateTimed();
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    GameObject Spawn(GameObject prefab, float size, Color fallbackColor)
    {
        GameObject go = null;
        if (prefab != null)
        {
            go = Instantiate(prefab, root);
            if (!FitSize.ToLargestDimension(go, size))
            {
                Debug.LogWarning("[Visuals] " + prefab.name + " has no model: a ball is drawn instead");
                Destroy(go);
                go = null;
            }
        }
        return go != null ? go : FitSize.Fallback(root, fallbackColor, size);
    }

    GameObject MakeForCard(string card)
    {
        switch (card)
        {
            case "drone_swarm": return Spawn(droneSwarmPrefab, droneSwarmSize, new Color(1f, 0.4f, 0.46f, 0.9f));
            case "sapper": return Spawn(sapperPrefab, sapperSize, new Color(1f, 0.75f, 0.2f, 0.9f));
            case "spy": return Spawn(spyPrefab, spySize, new Color(0.85f, 0.5f, 1f, 0.9f));
            case "artillery": return Spawn(artilleryPrefab, artillerySize, new Color(1f, 0.3f, 0.2f, 0.9f));
            default: return Spawn(scoutDronePrefab, scoutSize, new Color(0.3f, 0.8f, 1f, 0.9f));
        }
    }

    static double Progress(JObject atk, long now)
    {
        long started = atk.Value<long?>("started_at") ?? 0;
        long lands = atk.Value<long?>("lands_at") ?? 0;
        if (lands <= 0) return 0.5;
        double total = (started > 0 && lands > started) ? lands - started : 45000.0;
        return 1.0 - (lands - now) / total;
    }

    // attacks come from the state: on both phones, until they land or are blocked
    void UpdateAttacks()
    {
        long now = net.ServerNowMs();
        var seen = new HashSet<string>();

        foreach (var atk in GameActions.PendingAttacks)
        {
            string id = (string)atk["id"];
            string card = (string)atk["card"];
            string deviceId = (string)atk["device_id"];
            if (id == null || deviceId == null) continue;
            var target = placement.GetDevice(deviceId);
            if (target == null) continue;   // this phone doesn't have that device yet
            seen.Add(id);

            if (!active.TryGetValue(id, out var a) || a.go == null)
            {
                a = new Active { go = MakeForCard(card) };
                active[id] = a;
                LastVisual = card + " -> " + deviceId;
            }

            bool ground = card == "sapper";
            Vector3 end = target.position + Vector3.up * (ground ? 0f : 0.15f);
            Vector3 start;
            if (card == "artillery") start = target.position + Vector3.up * 1.2f;
            else
            {
                Vector3 dir = Flat(target.position - root.position);
                if (dir.sqrMagnitude < 0.01f && Camera.main != null) dir = Flat(Camera.main.transform.right);
                if (dir.sqrMagnitude < 0.0001f) dir = Vector3.right;
                start = target.position + dir.normalized * startDistance + Vector3.up * (ground ? 0f : startHeight);
            }

            float p = Mathf.Clamp01((float)Progress(atk, now));
            Vector3 pos = Vector3.Lerp(start, end, p);
            if (!ground && card != "artillery") pos += Vector3.up * (Mathf.Sin(Time.time * 6f) * 0.02f);

            Vector3 look = Flat(target.position - pos);
            if (look.sqrMagnitude > 0.0001f) a.go.transform.rotation = Quaternion.LookRotation(look.normalized);
            FitSize.StandOn(a.go, pos);
        }

        var gone = new List<string>();
        foreach (var kv in active) if (!seen.Contains(kv.Key)) gone.Add(kv.Key);
        foreach (var k in gone)
        {
            if (active[k].go != null) Destroy(active[k].go);
            active.Remove(k);
        }
    }

    // Red: a scan finished when a device's last_scan_at increases
    void CheckScout()
    {
        if (GameActions.IsBlue) return;
        long max = 0;
        foreach (var d in GameActions.Devices)
        {
            long v = d.Value<long?>("last_scan_at") ?? 0;
            if (v > max) max = v;
        }
        if (lastScan < 0) { lastScan = max; return; }   // first look: no flight on connect
        if (max <= lastScan) return;
        lastScan = max;

        Vector3 center = Vector3.zero;
        int n = 0;
        foreach (string id in GameActions.DeviceIds)
        {
            var t = placement.GetDevice(id);
            if (t != null) { center += t.position; n++; }
        }
        if (n > 0) center /= n;
        else if (Camera.main != null)
            center = Camera.main.transform.position + Flat(Camera.main.transform.forward).normalized * 1.5f;

        var go = Spawn(scoutDronePrefab, scoutSize, new Color(0.3f, 0.8f, 1f, 0.9f));
        timed.Add(new Timed { go = go, t0 = Time.time, duration = 4f, radius = 0.8f, height = 0.5f, center = center });
        LastVisual = "scout flight";
    }

    // a hidden device was found: show the ghost model at its place for a moment
    void OnEffect(JObject data)
    {
        if ((string)data["effect"] != "device_revealed") return;
        string id = (string)data["device_id"];
        var t = string.IsNullOrEmpty(id) ? null : placement.GetDevice(id);
        if (t == null) return;
        var go = Spawn(revealPrefab, revealSize, new Color(0.4f, 0.9f, 1f, 0.5f));
        timed.Add(new Timed { go = go, t0 = Time.time, duration = 2.5f, radius = 0f, height = 0.05f, center = t.position });
        LastVisual = "reveal " + id;
    }

    void UpdateTimed()
    {
        for (int i = timed.Count - 1; i >= 0; i--)
        {
            var t = timed[i];
            float p = (Time.time - t.t0) / t.duration;
            if (t.go == null || p >= 1f)
            {
                if (t.go != null) Destroy(t.go);
                timed.RemoveAt(i);
                continue;
            }
            if (t.radius > 0f)
            {
                float ang = p * Mathf.PI * 3f;
                Vector3 pos = t.center + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * t.radius + Vector3.up * t.height;
                t.go.transform.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(ang), 0f, Mathf.Cos(ang)));
                FitSize.StandOn(t.go, pos);
            }
            else FitSize.StandOn(t.go, t.center + Vector3.up * t.height);
        }
    }

    void ClearAll()
    {
        foreach (var a in active.Values) if (a.go != null) Destroy(a.go);
        active.Clear();
        foreach (var t in timed) if (t.go != null) Destroy(t.go);
        timed.Clear();
    }
}