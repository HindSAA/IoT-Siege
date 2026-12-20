using UnityEngine;

public class PlacementNetworkBridge : MonoBehaviour
{
    [SerializeField] PlacementManager placement;
    [SerializeField] TMPro.TMP_Text statusLabel;   // optional: shows the last network result

    NetworkClient net;

    static float R2(float v) => Mathf.Round(v * 100f) / 100f;

    void OnEnable() { placement.DevicePlaced += OnPlaced; }

    void Start()
    {
        net = NetworkClient.Instance;
        if (net != null) net.ErrorReceived += OnError;
        else SetStatus("No NetworkClient in the scene");
    }

    void OnDisable() { placement.DevicePlaced -= OnPlaced; }

    void OnDestroy() { if (net != null) net.ErrorReceived -= OnError; }

    void OnPlaced(string id, Vector3 p, float rotY)
    {
        if (net == null) { SetStatus("No NetworkClient"); return; }
        if (!net.IsConnected || net.Role == null) { SetStatus("Not connected: placed locally only"); return; }
        if (net.Role != "blue") { SetStatus("Role " + net.Role + ": only Blue places devices"); return; }

        string requestId = net.Send("place_device", new
        {
            device_id = id,
            position = new { x = R2(p.x), y = R2(p.y), z = R2(p.z), rot_y = Mathf.Round(rotY) }
        });
        SetStatus("place_device sent: " + id + " (" + requestId + ")");
    }

    void OnError(string requestId, string code, string message)
    {
        SetStatus("Server refused " + requestId + ": " + code);
    }

    void SetStatus(string text)
    {
        Debug.Log("[Bridge] " + text);
        if (statusLabel) statusLabel.text = text;
    }
}