using Newtonsoft.Json.Linq;
using UnityEngine;

public class NetTester : MonoBehaviour
{
    private string lastEvent = "nothing yet";

    private void Start()
    {
        NetworkClient client = NetworkClient.Instance;
        if (client == null)
        {
            Debug.LogWarning("[Test] No NetworkClient in the scene");
            return;
        }
        client.Connected += role => lastEvent = "Connected as " + role;
        client.StateReceived += state => lastEvent = "State received, phase " + state["phase"];
        client.EffectReceived += effect => lastEvent = "Effect: " + effect["effect"];
        client.AckReceived += (requestId, data) => lastEvent = "Ack " + requestId;
        client.ErrorReceived += (requestId, code, message) => lastEvent = "Error " + code + ": " + message;
        client.Disconnected += code => lastEvent = "Disconnected (code " + code + ")";
    }

    private void OnGUI()
    {
        NetworkClient client = NetworkClient.Instance;
        if (client == null)
        {
            return;
        }
        GUI.skin.label.fontSize = 22;
        GUI.skin.button.fontSize = 22;
        GUILayout.BeginArea(new Rect(20, 20, 700, 600));
        GUILayout.Label("Role: " + (client.Role ?? "not logged in"));
        JObject state = client.State;
        if (state != null)
        {
            GUILayout.Label("Phase: " + state["phase"]);
            GUILayout.Label("Blue credits: " + state["players"]["blue"]["credits"] + "    Red energy: " + state["players"]["red"]["energy"]);
        }
        GUILayout.Label("Last event: " + lastEvent);
        if (GUILayout.Button("Place router"))
        {
            client.Send("place_device", new { device_id = "router", position = new { x = 0f, y = 0f, z = -1f, rot_y = 0f } });
        }
        if (GUILayout.Button("End phase"))
        {
            client.Send("end_phase", null);
        }
        if (GUILayout.Button("Request state"))
        {
            client.Send("request_state", null);
        }
        GUILayout.EndArea();
    }
}