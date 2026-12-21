using UnityEngine;

public class PlacementNetworkBridge : MonoBehaviour
{
    [SerializeField] PlacementManager placement;
    [SerializeField] TMPro.TMP_Text statusLabel;   // optional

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
        if (!GameActions.InGame) { SetStatus("Not connected: placed locally only"); return; }
        if (!GameActions.IsBlue) { SetStatus("Only Blue places devices"); return; }

        string requestId = GameActions.Place(id, R2(p.x), R2(p.y), R2(p.z), rotY);
        SetStatus("place_device sent: " + id + " (" + requestId + ")");
    }

    void OnError(string requestId, string code, string message)
    {
        SetStatus("Server refused: " + code);
        net.Send("request_state", null);   // redraw from the server's truth
    }

    void SetStatus(string text)
    {
        Debug.Log("[Bridge] " + text);
        if (statusLabel) statusLabel.text = text;
    }
}