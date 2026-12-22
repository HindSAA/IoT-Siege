using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public class DeviceTapper : MonoBehaviour
{
    [SerializeField] PlacementManager placement;

    void Update()
    {
        if (!GameActions.InGame) return;
        if (!TryGetTap(out var pos)) return;
        if (float.IsInfinity(pos.x) || float.IsInfinity(pos.y)) return;
        if (UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) return;
        if (GamePanel.IsPointerOverPanel(pos)) return;

        var ray = Camera.main.ScreenPointToRay(pos);
        string bestId = null;
        float bestDist = float.MaxValue;
        foreach (string id in GameActions.DeviceIds)
        {
            var t = placement.GetDevice(id);
            if (t == null) continue;
            var b = BoundsOf(t);
            b.Expand(0.08f);   // easier to hit
            if (b.IntersectRay(ray, out float d) && d < bestDist) { bestDist = d; bestId = id; }
        }
        if (bestId == null) return;

        var flow = ScreenFlow.Instance;
        if (flow == null) return;

        if (GameActions.IsBlue)
        {
            flow.OpenInspector(bestId);
        }
        else if (GameActions.Phase == "battle")
        {
            int port = PickPort(GameActions.FindDevice(bestId));
            if (port > 0) flow.SelectTarget(bestId, port);
        }
    }

    static Bounds BoundsOf(Transform t)
    {
        var renderers = t.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(t.position, Vector3.one * 0.2f);
        var b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }

    // first open port that has a known weakness, else the first open port
    static int PickPort(JObject dev)
    {
        if (dev == null) return -1;
        JObject best = null;
        foreach (var p in GameActions.OpenPorts(dev))
        {
            if (best == null) best = p;
            if (GameActions.Weaknesses(p).Any()) { best = p; break; }
        }
        return best == null ? -1 : (int)best["port"];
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