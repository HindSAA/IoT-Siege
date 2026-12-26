using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ArDiagnostics : MonoBehaviour
{
    [SerializeField] ARPlaneManager planeManager;
    [SerializeField] ARRaycastManager raycastManager;
    [SerializeField] ARTrackedImageManager imageManager;
    [SerializeField] ImageMarkerOrigin marker;
    [SerializeField] PlacementManager placement;
    [SerializeField] bool show = true;   // untick for the final recording

    const string Version = "AR build 26-dec-A";
    static readonly List<ARRaycastHit> hits = new();

    bool centerHit;
    float next;
    GUIStyle style;
    Texture2D bg;

    void Update()
    {
        if (Time.time < next) return;
        next = Time.time + 0.3f;
        centerHit = raycastManager != null &&
            raycastManager.Raycast(new Vector2(Screen.width / 2f, Screen.height / 2f), hits, TrackableType.PlaneWithinPolygon);
    }

    static string YesNo(bool v) => v ? "yes" : "NO";

    void OnGUI()
    {
        if (!show) return;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { fontSize = 20 };
            style.normal.textColor = Color.yellow;
            bg = new Texture2D(1, 1);
            bg.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.6f));
            bg.Apply();
        }

        int planes = planeManager != null ? planeManager.trackables.count : -1;
        int images = imageManager != null ? imageManager.trackables.count : -1;
        int devices = 0;
        foreach (string id in GameActions.DeviceIds)
            if (placement != null && placement.GetDevice(id) != null) devices++;

        var ai = FindFirstObjectByType<ArInteraction>();
        var pfs = FindFirstObjectByType<PlaceFromScreens>();
        var dp = FindFirstObjectByType<DevicePlacer>();

        string role = GameActions.InGame ? GameActions.Role + " / " + GameActions.Phase : "not connected";
        string text =
            Version + "\n" +
            "Role / phase: " + role + "\n" +
            "Planes found: " + planes + "   Surface at screen centre: " + YesNo(centerHit) + "\n" +
            "Marker seen: " + images + "   Marker aligned: " + YesNo(marker != null && marker.IsAligned) + "\n" +
            "Devices on this phone: " + devices + "\n" +
            "ArInteraction: " + (ai != null && ai.enabled ? "on" : "OFF") +
            "   PlaceFromScreens: " + (pfs != null && pfs.enabled ? "ON (untick it)" : "off") +
            "   DevicePlacer: " + (dp != null && dp.enabled ? "ON (untick it)" : "off") + "\n" +
            "ScreenFlow: " + (ScreenFlow.Instance != null ? "yes" : "NO");

        var r = new Rect(10, Screen.height * 0.30f, Screen.width - 20, 190);
        GUI.DrawTexture(r, bg);
        GUI.Label(new Rect(r.x + 8, r.y + 4, r.width - 16, r.height - 8), text, style);
    }
}