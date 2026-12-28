using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json.Linq;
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

    const string Version = "AR build 27-dec-D";
    
    static readonly List<ARRaycastHit> hits = new();

    string cached = "";
    float next;
    GUIStyle style;
    Texture2D bg;

    static string St(Behaviour b) => b == null ? "MISSING" : (b.enabled ? "on" : "off");

    void Update()
    {
        if (Time.time < next) return;
        next = Time.time + 0.3f;
        cached = Build();
    }

    string Build()
    {
        bool centerHit = raycastManager != null &&
            raycastManager.Raycast(new Vector2(Screen.width / 2f, Screen.height / 2f), hits, TrackableType.PlaneWithinPolygon);
        int planes = planeManager != null ? planeManager.trackables.count : -1;
        int images = imageManager != null ? imageManager.trackables.count : -1;

        var shown = new StringBuilder();
        var hidden = new StringBuilder();
        if (GameActions.InGame && placement != null)
        {
            foreach (var d in GameActions.Devices)
            {
                string id = (string)d["id"];
                var t = placement.GetDevice(id);
                shown.Append(id).Append(t == null ? "=none " : (t.gameObject.activeSelf ? "=shown " : "=camo "));
                string spot = GameActions.HiddenIn(d);
                hidden.Append(id).Append("=").Append(spot ?? "-")
                      .Append(d.Value<bool?>("revealed") == true ? "(revealed) " : " ");
            }
        }

        var sb = new StringBuilder();
        sb.AppendLine(Version);
        sb.AppendLine("Role / phase: " + (GameActions.InGame ? GameActions.Role + " / " + GameActions.Phase : "not connected"));
        sb.AppendLine("Planes: " + planes + "   Surface at centre: " + (centerHit ? "yes" : "NO"));
        sb.AppendLine("Marker seen: " + images + "   aligned: " + (marker != null && marker.IsAligned ? "yes" : "NO"));
        sb.AppendLine("Devices: " + shown);
        sb.AppendLine("Hidden (server): " + hidden);
        sb.AppendLine("ArInteraction " + St(FindFirstObjectByType<ArInteraction>()) +
                      "  PlaceFromScreens " + St(FindFirstObjectByType<PlaceFromScreens>()) +
                      "  DevicePlacer " + St(FindFirstObjectByType<DevicePlacer>()));
        sb.AppendLine("Decorations " + St(FindFirstObjectByType<DeviceDecorations>()) +
                      "  Effects " + St(FindFirstObjectByType<EffectPlayer>()) +
                      "  ScreenFlow " + (ScreenFlow.Instance != null ? "yes" : "NO"));
        sb.AppendLine("Last effect: " + EffectPlayer.LastEffect);
        sb.AppendLine("Last visual: " + AttackVisuals.LastVisual);
        return sb.ToString();
        
    }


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
        var r = new Rect(10, Screen.height * 0.30f, Screen.width - 20, 235);
        GUI.DrawTexture(r, bg);
        GUI.Label(new Rect(r.x + 8, r.y + 4, r.width - 16, r.height - 8), cached, style);
    }
}