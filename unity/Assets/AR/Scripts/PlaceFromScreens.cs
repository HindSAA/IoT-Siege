using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class PlaceFromScreens : MonoBehaviour
{
    [SerializeField] ARRaycastManager raycastManager;
    [SerializeField] PlacementManager placement;
    [SerializeField] float fallbackDistance = 1.5f;   // metres in front of the camera if no surface is found

    static readonly List<ARRaycastHit> hits = new();
    const TrackableType Types =
        TrackableType.PlaneWithinPolygon | TrackableType.PlaneEstimated | TrackableType.FeaturePoint;

    void OnEnable() { ScreenFlow.PlaceRequested += OnPlaceRequested; }
    void OnDisable() { ScreenFlow.PlaceRequested -= OnPlaceRequested; }

    void OnPlaceRequested(string deviceId)
    {
        var cam = Camera.main;
        if (cam == null) return;

        var center = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Vector3 worldPos;
        if (raycastManager.Raycast(center, hits, Types))
            worldPos = hits[0].pose.position;
        else
            worldPos = cam.transform.position + cam.transform.forward * fallbackDistance;

        // PlaceWorld shows the device and raises the event that the bridge sends as place_device
        placement.PlaceWorld(deviceId, worldPos, cam.transform.eulerAngles.y);
    }
}