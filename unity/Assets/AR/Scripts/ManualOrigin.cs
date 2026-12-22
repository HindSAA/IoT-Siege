using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ManualOrigin : MonoBehaviour
{
    [SerializeField] Transform markerRoot;
    [SerializeField] ARRaycastManager raycastManager;
    [SerializeField] TMPro.TMP_Text statusLabel;   // optional

    static readonly List<ARRaycastHit> hits = new();

    public void SetOriginHere()
    {
        var cam = Camera.main.transform;

        Vector3 fwd = cam.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.05f) { fwd = cam.up; fwd.y = 0f; }
        if (fwd.sqrMagnitude < 0.0001f) { Say("Hold the phone upright"); return; }
        fwd.Normalize();

        float floorY = cam.position.y - 1.3f;   // fallback guess
        string how = "estimated floor";
        if (raycastManager != null &&
            raycastManager.Raycast(new Ray(cam.position, Vector3.down), hits, TrackableType.PlaneWithinPolygon))
        {
            floorY = hits[0].pose.position.y;
            how = "detected floor";
        }

        markerRoot.SetPositionAndRotation(
            new Vector3(cam.position.x, floorY, cam.position.z),
            Quaternion.LookRotation(fwd, Vector3.up));

        Say("Origin set (" + how + ")");
        if (GameActions.InGame) NetworkClient.Instance.Send("request_state", null);   // redraw devices
    }

    void Say(string text)
    {
        Debug.Log("[Origin] " + text);
        if (statusLabel) statusLabel.text = text;
    }
}