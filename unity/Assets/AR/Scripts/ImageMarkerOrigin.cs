using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ImageMarkerOrigin : MonoBehaviour
{
    [SerializeField] ARTrackedImageManager imageManager;
    [SerializeField] ARAnchorManager anchorManager;
    [SerializeField] Transform markerRoot;

    bool aligned;
    ARAnchor currentAnchor;

    public bool IsAligned => aligned;

    void OnEnable() { imageManager.trackablesChanged.AddListener(OnChanged); }
    void OnDisable() { imageManager.trackablesChanged.RemoveListener(OnChanged); }

    // wired to the small button: look at the marker again
    public void Resync()
    {
        aligned = false;
        markerRoot.SetParent(null, true);
        if (currentAnchor != null) Destroy(currentAnchor.gameObject);
        currentAnchor = null;
        Debug.Log("[Origin] waiting for the marker");
    }

    void OnChanged(ARTrackablesChangedEventArgs<ARTrackedImage> args)
    {
        if (aligned) return;
        foreach (var img in args.added) TryAlign(img);
        foreach (var img in args.updated) TryAlign(img);
    }

    async void TryAlign(ARTrackedImage img)
    {
        if (aligned || img.trackingState != TrackingState.Tracking) return;

        // the marker lies flat: Y is up, forward is the TOP edge of the printed image
        Vector3 fwd = img.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) return;
        aligned = true;   // lock immediately so one detection is enough
        var pose = new Pose(img.transform.position, Quaternion.LookRotation(fwd.normalized, Vector3.up));

        markerRoot.SetPositionAndRotation(pose.position, pose.rotation);
        var result = await anchorManager.TryAddAnchorAsync(pose);   // ARCore keeps correcting an anchor
        if (result.status.IsSuccess())
        {
            currentAnchor = result.value;
            markerRoot.SetParent(currentAnchor.transform, true);
        }
        Debug.Log("[Origin] aligned on the marker");
    }
}