using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class DevicePlacer : MonoBehaviour
{
    [SerializeField] ARRaycastManager raycastManager;
    [SerializeField] PlacementManager placement;      // the Placement object
    [SerializeField] string currentDeviceId = "camera";
    [SerializeField] float fallbackDistance = 2.5f;   // metres in front of the camera

    static readonly List<ARRaycastHit> hits = new();
    const TrackableType Types =
        TrackableType.PlaneWithinPolygon | TrackableType.PlaneEstimated | TrackableType.FeaturePoint;

    void Awake()
    {
        if (raycastManager == null) raycastManager = FindFirstObjectByType<ARRaycastManager>();
        if (placement == null) placement = FindFirstObjectByType<PlacementManager>();
    }

    public void SelectDevice(string id)
    {
        if (id != "router" && id != "camera" && id != "plug" && id != "speaker")
            throw new System.ArgumentException("Unknown IoT Siege device id: " + id, nameof(id));
        currentDeviceId = id;
    }

    void Update()
    {
        if (!TryGetTap(out var screenPos) || raycastManager == null || placement == null || Camera.main == null) return;
        if (UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) return;

        Vector3 worldPos;
        if (raycastManager.Raycast(screenPos, hits, Types))
            worldPos = hits[0].pose.position;
        else
        {
            var ray = Camera.main.ScreenPointToRay(screenPos);
            worldPos = ray.GetPoint(fallbackDistance);
        }
        placement.PlaceWorld(currentDeviceId, worldPos, Camera.main.transform.eulerAngles.y);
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
