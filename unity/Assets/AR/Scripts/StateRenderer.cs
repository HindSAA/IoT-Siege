using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public class StateRenderer : MonoBehaviour
{
    [SerializeField] PlacementManager placement;
    [SerializeField] Transform root;           // MarkerRoot
    [SerializeField] GameObject ghostPrefab;
    [SerializeField] GameObject hiddenClockPrefab;
    [SerializeField] GameObject hiddenPlantPrefab;
    [SerializeField] GameObject hiddenBookPrefab;

    [Header("Camouflage size, largest dimension in metres")]
    [SerializeField] float clockSize = 0.16f;
    [SerializeField] float plantSize = 0.26f;
    [SerializeField] float bookSize = 0.20f;
    [SerializeField] Vector3 camouflageOffset = Vector3.zero;
    [SerializeField] float camouflageYaw = 180f;
    [SerializeField] bool keepDeviceVisible = false;

    readonly Dictionary<string, GameObject> ghosts = new();
    readonly Dictionary<string, Collider> ghostColliders = new();
    readonly Dictionary<string, GameObject> camo = new();
    readonly Dictionary<string, string> camoSpot = new();
    NetworkClient net;
    int lastD = -1, lastP = -1, lastG = -1;

    void Start()
    {
        net = NetworkClient.Instance;
        if (net != null) net.StateReceived += OnState;
    }

    void OnDestroy()
    {
        if (net != null) net.StateReceived -= OnState;
    }

    void OnState(JObject state)
    {
        ApplyDevices();
        ApplyGhosts();

        int d = 0, p = 0, g = 0;
        foreach (var dev in GameActions.Devices) { d++; if (GameActions.IsPlaced(dev)) p++; }
        foreach (var gh in GameActions.Ghosts) g++;
        if (d != lastD || p != lastP || g != lastG)
        {
            lastD = d; lastP = p; lastG = g;
            Debug.Log("[State] role=" + GameActions.Role + " phase=" + GameActions.Phase +
                      " devices=" + d + " placed=" + p + " ghosts=" + g);
        }
    }

    static Vector3 ReadPosition(JToken p)
    {
        return new Vector3(
            p.Value<float?>("x") ?? 0f,
            p.Value<float?>("y") ?? 0f,
            p.Value<float?>("z") ?? 0f);
    }

    GameObject PrefabForSpot(string spot)
    {
        switch (spot)
        {
            case "clock": return hiddenClockPrefab;
            case "potted plant": return hiddenPlantPrefab;
            case "book": return hiddenBookPrefab;
            default: return null;
        }
    }

    float SizeForSpot(string spot)
    {
        switch (spot)
        {
            case "clock": return clockSize;
            case "potted plant": return plantSize;
            case "book": return bookSize;
            default: return 0.2f;
        }
    }

    void RemoveCamo(string id)
    {
        if (camo.TryGetValue(id, out var go) && go != null) Destroy(go);
        camo.Remove(id);
        camoSpot.Remove(id);
    }

    // Blue sees a camouflage object (clock, plant, book) instead of a hidden device
    void ApplyCamouflage(string id, JObject dev)
    {
        var deviceT = placement.GetDevice(id);
        if (deviceT == null) { RemoveCamo(id); return; }

        string spot = GameActions.HiddenIn(dev);
        bool revealed = dev.Value<bool?>("revealed") ?? false;
        bool wantCamo = GameActions.IsBlue && spot != null && !revealed;

        if (!wantCamo)
        {
            deviceT.gameObject.SetActive(true);
            RemoveCamo(id);
            return;
        }

        if (camo.ContainsKey(id) && camoSpot[id] != spot) RemoveCamo(id);

        if (!camo.TryGetValue(id, out var go) || go == null)
        {
            var prefab = PrefabForSpot(spot);
            if (prefab == null) { deviceT.gameObject.SetActive(true); return; }

            go = Instantiate(prefab, root);
            go.transform.localPosition = deviceT.localPosition + camouflageOffset;
            go.transform.localRotation = deviceT.localRotation * Quaternion.Euler(0f, camouflageYaw, 0f);
            if (!FitSize.ToLargestDimension(go, SizeForSpot(spot)))
            {
                Debug.LogWarning("[Camo] " + prefab.name + " has no mesh: the device stays visible");
                Destroy(go);
                deviceT.gameObject.SetActive(true);
                return;
            }
            camo[id] = go;
            camoSpot[id] = spot;
        }

        go.transform.localPosition = deviceT.localPosition + camouflageOffset;
        go.transform.localRotation = deviceT.localRotation * Quaternion.Euler(0f, camouflageYaw, 0f);
        deviceT.gameObject.SetActive(keepDeviceVisible);
    }

    void ApplyDevices()
    {
        var keep = new HashSet<string>();
        foreach (var dev in GameActions.Devices)
        {
            if (!GameActions.IsPlaced(dev)) continue;
            string id = (string)dev["id"];
            var p = dev["position"];
            placement.ApplyRemote(id, ReadPosition(p), p.Value<float?>("rot_y") ?? 0f);
            keep.Add(id);
            ApplyCamouflage(id, dev);
        }
        placement.RemoveExcept(keep);

        var stale = new List<string>();
        foreach (var kv in camo) if (!keep.Contains(kv.Key)) stale.Add(kv.Key);
        foreach (var id in stale) RemoveCamo(id);
    }

    void ApplyGhosts()
    {
        var keep = new HashSet<string>();
        foreach (var g in GameActions.Ghosts)
        {
            string gid = (string)g["ghost_id"];
            var p = g["position"];
            if (gid == null || p == null) continue;
            keep.Add(gid);

            if (!ghosts.TryGetValue(gid, out var go) || go == null)
            {
                go = ghostPrefab != null
                    ? Instantiate(ghostPrefab)
                    : GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.transform.SetParent(root, false);

                var col = go.GetComponentInChildren<Collider>();
                if (col == null)
                {
                    var sc = go.AddComponent<SphereCollider>();
                    sc.radius = 0.15f;
                    sc.center = new Vector3(0f, 0.12f, 0f);
                    col = sc;
                }
                ghosts[gid] = go;
                ghostColliders[gid] = col;
            }
            go.transform.localPosition = ReadPosition(p);
        }

        var gone = new List<string>();
        foreach (var kv in ghosts)
            if (!keep.Contains(kv.Key)) gone.Add(kv.Key);
        foreach (var gid in gone)
        {
            if (ghosts[gid] != null) Destroy(ghosts[gid]);
            ghosts.Remove(gid);
            ghostColliders.Remove(gid);
        }
    }

    void Update()
    {
        float baseScale = ghostPrefab == null ? 0.2f : 0.5f;
        float pulse = baseScale * (1f + 0.08f * Mathf.Sin(Time.time * 3f));
        foreach (var go in ghosts.Values)
            if (go != null) go.transform.localScale = Vector3.one * pulse;

        if (ghosts.Count == 0 || GameActions.Role != "red") return;
        if (!TryGetTap(out var pos)) return;
        if (float.IsInfinity(pos.x) || float.IsInfinity(pos.y)) return;
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es != null && es.IsPointerOverGameObject()) return;
        if (GamePanel.IsPointerOverPanel(pos)) return;

        var ray = Camera.main.ScreenPointToRay(pos);
        foreach (var hit in Physics.RaycastAll(ray, 20f))
            foreach (var kv in ghostColliders)
                if (kv.Value == hit.collider)
                {
                    GameActions.TapReveal(kv.Key);   // costs Red energy
                    return;
                }
    }

    bool TryGetTap(out Vector2 pos)
    {
        pos = default;
        var ts = Touchscreen.current;
        if (ts != null && ts.primaryTouch.press.wasPressedThisFrame)
        { pos = ts.primaryTouch.position.ReadValue(); return true; }
        var m = Mouse.current;
        if (m != null && m.leftButton.wasPressedThisFrame)
        { pos = m.position.ReadValue(); return true; }
        return false;
    }
}