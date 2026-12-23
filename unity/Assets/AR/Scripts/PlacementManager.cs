using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

public class PlacementManager : MonoBehaviour
{
    [System.Serializable]
    public class SavedDevice
    {
        [JsonProperty("device_id")] public string deviceId;
        [JsonProperty("x")] public float x;
        [JsonProperty("y")] public float y;
        [JsonProperty("z")] public float z;
        [JsonProperty("rot_y")] public float rotY;
    }

    [System.Serializable]
    public class DevicePrefabBinding
    {
        public string deviceId;
        public GameObject prefab;
    }

    [SerializeField] Transform root;              // MarkerRoot (temporary empty object)
    [SerializeField] GameObject devicePrefab;     // fallback for older scenes without model bindings
    [SerializeField] List<DevicePrefabBinding> devicePrefabs = new();
    [SerializeField] GameServerClient gameServer;
    readonly Dictionary<string, GameObject> placed = new();
    string FilePath => Path.Combine(Application.persistentDataPath, "state.json");

    public event System.Action<JObject> ServerStateReceived;
    public GameServerClient Server => gameServer;

    void Awake()
    {
        if (root == null) root = transform;
        if (gameServer == null) gameServer = GameServerClient.Instance != null
            ? GameServerClient.Instance
            : GameServerClient.GetOrCreate();
        gameServer.Connected += OnServerConnected;
        gameServer.StateReceived += OnServerStateReceived;
    }

    void OnDestroy()
    {
        if (gameServer == null) return;
        gameServer.Connected -= OnServerConnected;
        gameServer.StateReceived -= OnServerStateReceived;
    }

    public Task<bool> ConnectToGameServerAsync(string serverAddress, string matchCode)
    {
        if (gameServer == null) gameServer = GameServerClient.GetOrCreate();
        return gameServer.ConnectAsync(serverAddress, matchCode);
    }

    public void PlaceWorld(string id, Vector3 worldPos, float worldRotY)
    {
        Vector3 local = root.InverseTransformPoint(worldPos);
        float localRot = Mathf.DeltaAngle(root.eulerAngles.y, worldRotY);
        Spawn(id, local, localRot);
        Save();
        if (gameServer != null && gameServer.Role == "blue")
            _ = SendPlacement(id, local, localRot);
    }

    async Task SendPlacement(string id, Vector3 local, float localRot)
    {
        try { await gameServer.SendPlacementAsync(id, local, localRot); }
        catch (System.Exception e) { Debug.LogError("Could not share " + id + " placement with the game server: " + e.Message); }
    }

    void OnServerConnected(string role)
    {
        if (role != "blue") return;
        foreach (var kv in placed)
        {
            var t = kv.Value.transform;
            _ = SendPlacement(kv.Key, t.localPosition, t.localEulerAngles.y);
        }
    }

    void OnServerStateReceived(JObject state)
    {
        // The server filters this role-specific view: Red receives located devices after recon
        // and ghost positions without device identities until a hidden device is revealed.
        ServerStateReceived?.Invoke(state);
    }

    void Spawn(string id, Vector3 local, float rotY)
    {
        if (placed.TryGetValue(id, out var old)) Destroy(old);
        var prefab = devicePrefab;
        foreach (var binding in devicePrefabs)
        {
            if (binding != null && binding.deviceId == id && binding.prefab != null)
            {
                prefab = binding.prefab;
                break;
            }
        }
        if (prefab == null)
        {
            Debug.LogError("No AR model prefab is configured for device " + id + ".");
            return;
        }

        var go = Instantiate(prefab, root);
        go.transform.localPosition = local;
        go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        placed[id] = go;
    }

    public void Save()
    {
        var list = new List<SavedDevice>();
        foreach (var kv in placed)
        {
            var t = kv.Value.transform;
            list.Add(new SavedDevice
            {
                deviceId = kv.Key,
                x = Mathf.Round(t.localPosition.x * 100f) / 100f,
                y = Mathf.Round(t.localPosition.y * 100f) / 100f,
                z = Mathf.Round(t.localPosition.z * 100f) / 100f,
                rotY = Mathf.Round(t.localEulerAngles.y)
            });
        }
        try
        {
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonConvert.SerializeObject(list, Formatting.Indented));
            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(tmp, FilePath);
        }
        catch (System.Exception e) { Debug.LogError("Save failed: " + e.Message); }
    }

    public void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            var list = JsonConvert.DeserializeObject<List<SavedDevice>>(File.ReadAllText(FilePath));
            foreach (var d in list)
                Spawn(d.deviceId, new Vector3(d.x, d.y, d.z), d.rotY);
        }
        catch (System.Exception e) { Debug.LogError("Load failed: " + e.Message); }
    }

    public void ClearSave()
    {
        foreach (var go in placed.Values) Destroy(go);
        placed.Clear();
        if (File.Exists(FilePath)) File.Delete(FilePath);
    }

    // Android rarely calls OnApplicationQuit, so save when the app goes to the background
    void OnApplicationPause(bool paused) { if (paused) Save(); }

    void Start()
    {
        Debug.Log("Save file: " + FilePath);
        Load();   // TEMPORARY: remove when the marker calls Load() after alignment
    }
}
