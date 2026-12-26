using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ImageMarkerOrigin : MonoBehaviour
{
    [SerializeField] ARTrackedImageManager imageManager;
    [SerializeField] ARAnchorManager anchorManager;
    [SerializeField] ARRaycastManager raycastManager;
    [SerializeField] Transform markerRoot;

    bool aligned;
    string how = "none";
    ARAnchor currentAnchor;
    static readonly List<ARRaycastHit> hits = new();

    public bool IsAligned => aligned;
    public string How => how;   // "marker", "manual" or "none"

    void OnEnable() { imageManager.trackablesChanged.AddListener(OnChanged); }
    void OnDisable() { imageManager.trackablesChanged.RemoveListener(OnChanged); }

    // button "Marker": forget the current origin and wait for the printed marker
    public void Resync()
    {
        Release();
        aligned = false;
        how = "none";
        Debug.Log("[Origin] waiting for the marker");
    }

    void Release()
    {
        markerRoot.SetParent(null, true);
        if (currentAnchor != null) Destroy(currentAnchor.gameObject);
        currentAnchor = null;
    }

    // button "Origin here": no printed marker. Both players stand on the same spot,
    // facing the same wall, and press it at the same time.
    public void SetOriginHere()
    {
        var cam = Camera.main.transform;
        Vector3 fwd = cam.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.05f) { fwd = cam.up; fwd.y = 0f; }
        if (fwd.sqrMagnitude < 0.0001f) { Debug.Log("[Origin] hold the phone upright"); return; }
        fwd.Normalize();

        float floorY = cam.position.y - 1.3f;   // estimate if no floor plane is detected
        if (raycastManager != null &&
            raycastManager.Raycast(new Ray(cam.position, Vector3.down), hits, TrackableType.PlaneWithinPolygon))
            floorY = hits[0].pose.position.y;

        Apply(new Pose(new Vector3(cam.position.x, floorY, cam.position.z),
                       Quaternion.LookRotation(fwd, Vector3.up)), "manual");
    }

    void OnChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        if (how == "marker") return;   // the marker is the best source and wins over "manual"
        foreach (var img in args.added) TryAlign(img);
        foreach (var img in args.updated) TryAlign(img);
    }

    void TryAlign(ARTrackedImage img)
    {
        if (how == "marker" || img.trackingState != TrackingState.Tracking) return;
        // the marker lies flat: Y is up, forward is the TOP edge of the printed image
        Vector3 fwd = img.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) return;
        Apply(new Pose(img.transform.position, Quaternion.LookRotation(fwd.normalized, Vector3.up)), "marker");
    }

    async void Apply(Pose pose, string method)
    {
        Release();
        aligned = true;
        how = method;
        markerRoot.SetPositionAndRotation(pose.position, pose.rotation);

        var result = await anchorManager.TryAddAnchorAsync(pose);   // ARCore keeps correcting an anchor
        if (result.status.IsSuccess())
        {
            currentAnchor = result.value;
            markerRoot.SetParent(currentAnchor.transform, true);
        }
        Debug.Log("[Origin] " + method + (result.status.IsSuccess() ? " + anchored" : " (anchor failed)"));
    }
}