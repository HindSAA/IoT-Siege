using System.Collections.Generic;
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
    [SerializeField] ImageMarkerOrigin marker;        // MarkerAlign
    [SerializeField] Transform markerRoot;            // MarkerRoot
    [SerializeField] bool requireMarker = false;      // tick for the demo with the printed marker
    [SerializeField] bool useMarkerPlane = true;      // aligned marker: its table plane works even if ARCore found no plane
    [SerializeField] bool allowFeaturePoints = true;  // last resort: approximate surface from feature points
    [SerializeField] float yawOffset = 180f;          // the device faces the player who placed it

    static readonly List<ARRaycastHit> hits = new();
    GameObject reticle, selection;
    string selectedId, lastTapId, lastHow = "none";
    bool hitNow;
    float lastTapTime;
    GUIStyle hint;

    void OnEnable() { ScreenFlow.PlaceRequested += OnPlaceRequested; }
    void OnDisable() { ScreenFlow.PlaceRequested -= OnPlaceRequested; }

    bool Building => GameActions.InGame && GameActions.IsBlue && GameActions.Phase == "build";
    bool Aligned => !requireMarker || marker == null || marker.IsAligned;
    float Yaw => Camera.main.transform.eulerAngles.y + yawOffset;

    GameObject MakeDisc(Color c, float diameter)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(go.GetComponent<Collider>());
        go.transform.localScale = new Vector3(diameter, 0.003f, diameter);
        var shader = Shader.Find("Sprites/Default");   // always included in builds
        if (shader != null) go.GetComponent<Renderer>().material = new Material(shader) { color = c };
        go.SetActive(false);
        return go;
    }

    void Start()
    {
        reticle = MakeDisc(new Color(0.22f, 0.65f, 1f, 0.9f), 0.12f);
        selection = MakeDisc(new Color(1f, 0.8f, 0.2f, 0.9f), 0.22f);
    }

    bool TryHit(Vector2 screen, out Vector3 pos, out string how)
    {
        if (raycastManager.Raycast(screen, hits, TrackableType.PlaneWithinPolygon))
        { pos = hits[0].pose.position; how = "surface"; return true; }

        if (useMarkerPlane && marker != null && marker.IsAligned && marker.How == "marker" && markerRoot != null)
        {
            var ray = Camera.main.ScreenPointToRay(screen);
            var table = new Plane(Vector3.up, markerRoot.position);
            if (table.Raycast(ray, out float d) && d < 4f)
            { pos = ray.GetPoint(d); how = "marker table"; return true; }
        }

        if (allowFeaturePoints &&
            raycastManager.Raycast(screen, hits, TrackableType.PlaneEstimated | TrackableType.FeaturePoint))
        { pos = hits[0].pose.position; how = "approximate"; return true; }

        pos = default;
        how = "none";
        return false;
    }

    void OnPlaceRequested(string deviceId)
    {
        if (!Aligned) { Debug.Log("[Place] look at the marker first"); return; }
        var center = new Vector2(Screen.width / 2f, Screen.height / 2f);
        if (!TryHit(center, out var p, out var how)) { Debug.Log("[Place] no surface under the disc"); return; }
        selectedId = deviceId;
        Debug.Log("[Place] " + deviceId + " on " + how);
        placement.PlaceWorld(deviceId, p, Yaw);
    }

    void Update()
    {
        bool building = Building;
        var center = new Vector2(Screen.width / 2f, Screen.height / 2f);

        Vector3 rp = default;
        string how = "none";
        hitNow = building && Aligned && TryHit(center, out rp, out how);
        lastHow = hitNow ? how : "none";

        if (hitNow)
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
        if (building && Aligned && selectedId != null && TryHit(pos, out var tp, out _))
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
            hint = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, wordWrap = true };
            hint.normal.textColor = new Color(1f, 0.8f, 0.2f);
        }
        string text;
        if (!Aligned) text = "Set the origin first: scan the marker or press Origin here";
        else if (selectedId != null) text = "Tap a surface to move: " + selectedId;
        else if (hitNow) text = "Press PLACE (" + lastHow + ")";
        else text = "No surface under the disc: move the phone slowly over a textured desk";
        GUI.Label(new Rect(20, Screen.height * 0.22f, Screen.width - 40, 80), text, hint);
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