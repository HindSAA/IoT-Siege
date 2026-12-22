using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public class StateRenderer : MonoBehaviour
{
    [SerializeField] PlacementManager placement;
    [SerializeField] Transform root;          // MarkerRoot
    [SerializeField] GameObject ghostPrefab;  // optional: a sphere is used if empty

    readonly Dictionary<string, GameObject> ghosts = new();
    readonly Dictionary<string, Collider> ghostColliders = new();
    NetworkClient net;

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
    }

    static Vector3 ReadPosition(JToken p)
    {
        return new Vector3(
            p.Value<float?>("x") ?? 0f,
            p.Value<float?>("y") ?? 0f,
            p.Value<float?>("z") ?? 0f);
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
        }
        placement.RemoveExcept(keep);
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
        float baseScale = ghostPrefab == null ? 0.2f : 1f;
        float pulse = baseScale * (1f + 0.08f * Mathf.Sin(Time.time * 3f));
        foreach (var go in ghosts.Values)
            if (go != null) go.transform.localScale = Vector3.one * pulse;

        if (ghosts.Count == 0 || GameActions.Role != "red") return;
        if (!TryGetTap(out var pos)) return;
        if (float.IsInfinity(pos.x) || float.IsInfinity(pos.y)) return;
        if (UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) return;
        if (ConnectForm.IsBlocked(pos)) return;
        if (GamePanel.IsPointerOverPanel(pos)) return;

        var ray = Camera.main.ScreenPointToRay(pos);
        foreach (var hit in Physics.RaycastAll(ray, 20f))
            foreach (var kv in ghostColliders)
                if (kv.Value == hit.collider)
                {
                    GameActions.TapReveal(kv.Key);   // costs Red energy (see rules in the state)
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