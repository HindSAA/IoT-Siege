using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class PlaceFromScreens : MonoBehaviour
{
    [SerializeField] ARRaycastManager raycastManager;
    [SerializeField] PlacementManager placement;
    [SerializeField] float fallbackDistance = 1.5f;

    static readonly List<ARRaycastHit> hits = new();
    GameObject reticle;
    string selectedId;   // device chosen with PLACE; a tap on the free camera area moves it

    void OnEnable() { ScreenFlow.PlaceRequested += OnPlaceRequested; }
    void OnDisable() { ScreenFlow.PlaceRequested -= OnPlaceRequested; }

    void Start()
    {
        reticle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        reticle.name = "PlaceReticle";
        Destroy(reticle.GetComponent<Collider>());
        reticle.transform.localScale = new Vector3(0.12f, 0.003f, 0.12f);
        reticle.GetComponent<Renderer>().material.color = new Color(0.22f, 0.65f, 1f);
        reticle.SetActive(false);
    }

    // planes first (a desk is a plane), feature points only if no plane is hit
    bool TryHit(Vector2 screen, out Vector3 pos)
    {
        if (raycastManager.Raycast(screen, hits, TrackableType.PlaneWithinPolygon))
        { pos = hits[0].pose.position; return true; }
        if (raycastManager.Raycast(screen, hits, TrackableType.PlaneEstimated | TrackableType.FeaturePoint))
        { pos = hits[0].pose.position; return true; }
        pos = default;
        return false;
    }

    void OnPlaceRequested(string deviceId)
    {
        var cam = Camera.main;
        if (cam == null) return;
        selectedId = deviceId;

        var center = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Vector3 worldPos = TryHit(center, out var p)
            ? p
            : cam.transform.position + cam.transform.forward * fallbackDistance;
        placement.PlaceWorld(deviceId, worldPos, cam.transform.eulerAngles.y);
    }

    void Update()
    {
        bool building = GameActions.InGame && GameActions.IsBlue && GameActions.Phase == "build";
        if (!building) { selectedId = null; reticle.SetActive(false); return; }

        var center = new Vector2(Screen.width / 2f, Screen.height / 2f);
        if (TryHit(center, out var rp))
        {
            reticle.SetActive(true);
            reticle.transform.position = rp + Vector3.up * 0.002f;
        }
        else reticle.SetActive(false);

        // tap on a free camera area: move the selected device there
        if (selectedId != null && TryGetTap(out var tap) && !IsOverUi(tap) && TryHit(tap, out var tp))
            placement.PlaceWorld(selectedId, tp, Camera.main.transform.eulerAngles.y);
    }

    static bool IsOverUi(Vector2 p)
    {
        var es = UnityEngine.EventSystems.EventSystem.current;
        return (es != null && es.IsPointerOverGameObject()) || GamePanel.IsPointerOverPanel(p);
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