using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ArInteraction : MonoBehaviour
{
    [SerializeField] ARRaycastManager raycastManager;
    [SerializeField] PlacementManager placement;
    [SerializeField] ImageMarkerOrigin marker;          // optional: no placing before the marker is found
    [SerializeField] float yawOffset = 180f;            // 180: the device faces the player who placed it
    [SerializeField] bool requireMarker = true;         // untick to test without the printed marker

    static readonly System.Collections.Generic.List<ARRaycastHit> hits = new();
    GameObject reticle, selection;
    string selectedId, lastTapId;
    float lastTapTime;
    GUIStyle hint;

    void OnEnable() { ScreenFlow.PlaceRequested += OnPlaceRequested; }
    void OnDisable() { ScreenFlow.PlaceRequested -= OnPlaceRequested; }

    bool Building => GameActions.InGame && GameActions.IsBlue && GameActions.Phase == "build";
    bool Aligned => !requireMarker || marker == null || marker.IsAligned;
    GameObject MakeDisc(Color c, float diameter)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(go.GetComponent<Collider>());
        go.transform.localScale = new Vector3(diameter, 0.003f, diameter);
        go.GetComponent<Renderer>().material.color = c;
        go.SetActive(false);
        return go;
    }

    void Start()
    {
        reticle = MakeDisc(new Color(0.22f, 0.65f, 1f), 0.12f);
        selection = MakeDisc(new Color(1f, 0.8f, 0.2f), 0.22f);
    }

    // only detected planes: a device is never placed in mid-air
    bool TryHit(Vector2 screen, out Vector3 pos)
    {
        if (raycastManager.Raycast(screen, hits, TrackableType.PlaneWithinPolygon))
        { pos = hits[0].pose.position; return true; }
        pos = default;
        return false;
    }

    float Yaw => Camera.main.transform.eulerAngles.y + yawOffset;

    void OnPlaceRequested(string deviceId)
    {
        if (!Aligned) { Debug.Log("[Place] scan the marker first"); return; }
        var center = new Vector2(Screen.width / 2f, Screen.height / 2f);
        if (!TryHit(center, out var p)) { Debug.Log("[Place] aim at a detected surface"); return; }
        selectedId = deviceId;
        placement.PlaceWorld(deviceId, p, Yaw);
    }

    void Update()
    {
        bool building = Building;
        var center = new Vector2(Screen.width / 2f, Screen.height / 2f);
        if (building && Aligned && TryHit(center, out var rp))
        {
            reticle.SetActive(true);
            reticle.transform.position = rp + Vector3.up * 0.002f;
        }
        else reticle.SetActive(false);

        var sel = building && selectedId != null ? placement.GetDevice(selectedId) : null;
        if (sel != null)
        {
            selection.SetActive(true);
            selection.transform.position = sel.position + Vector3.up * 0.003f;
        }
        else { selection.SetActive(false); if (!building) selectedId = null; }

        if (!GameActions.InGame || !TryGetTap(out var pos)) return;
        if (float.IsInfinity(pos.x) || float.IsInfinity(pos.y)) return;
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es != null && es.IsPointerOverGameObject()) return;
        if (GamePanel.IsPointerOverPanel(pos)) return;

        string id = DeviceAt(pos);
        if (id != null) { OnDeviceTap(id); return; }

        // free surface: move the selected device there
        if (building && Aligned && selectedId != null && TryHit(pos, out var tp))
            placement.PlaceWorld(selectedId, tp, Yaw);
    }

    void OnDeviceTap(string id)
    {
        var flow = ScreenFlow.Instance;
        if (flow == null) return;

        if (GameActions.IsBlue)
        {
            if (GameActions.Phase == "build")
            {
                bool dbl = id == lastTapId && Time.unscaledTime - lastTapTime < 0.6f;
                lastTapId = id;
                lastTapTime = Time.unscaledTime;
                if (dbl) flow.OpenInspector(id);   // two quick taps: details
                else selectedId = id;              // one tap: select, then tap a surface to move it
            }
            else if (GameActions.Phase != "hide") flow.OpenInspector(id);
        }
        else if (GameActions.Phase == "battle")
        {
            int port = PickPort(GameActions.FindDevice(id));
            if (port > 0) flow.SelectTarget(id, port);
        }
    }

    string DeviceAt(Vector2 pos)
    {
        var ray = Camera.main.ScreenPointToRay(pos);
        string best = null;
        float bestDist = float.MaxValue;
        foreach (string id in GameActions.DeviceIds)
        {
            var t = placement.GetDevice(id);
            if (t == null || !t.gameObject.activeInHierarchy) continue;
            var renderers = t.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) continue;
            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            b.Expand(0.15f);
            if (b.IntersectRay(ray, out float d) && d < bestDist) { bestDist = d; best = id; }
        }
        return best;
    }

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

    void OnGUI()
    {
        if (!Building) return;
        if (hint == null)
        {
            hint = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
            hint.normal.textColor = new Color(1f, 0.8f, 0.2f);
        }
        string text = !Aligned ? "Look at the printed marker to start"
                    : selectedId != null ? "Tap a surface to move: " + selectedId
                    : "Aim the blue disc at a surface, press PLACE";
        GUI.Label(new Rect(20, 280, Screen.width - 40, 40), text, hint);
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