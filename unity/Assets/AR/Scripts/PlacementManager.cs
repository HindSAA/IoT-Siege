using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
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
    public class DevicePrefabEntry { public string deviceId; public GameObject prefab; }

    [SerializeField] Transform root;                      // MarkerRoot
    [SerializeField] GameObject devicePrefab;             // fallback prefab
    [SerializeField] DevicePrefabEntry[] devicePrefabs;   // one prefab per device id
    [SerializeField] bool loadLocalCache = false;         // offline fallback only; the server state is the truth
    [SerializeField, Range(0.2f, 2f)] float deviceScale = 0.38f;   // overall size of all devices
    // id, local position (relative to root), local rot_y
    public event System.Action<string, Vector3, float> DevicePlaced;

    readonly Dictionary<string, GameObject> placed = new();
    string FilePath => Path.Combine(Application.persistentDataPath, "state.json");

    GameObject PrefabFor(string id)
    {
        if (devicePrefabs != null)
            foreach (var e in devicePrefabs)
                if (e.deviceId == id && e.prefab != null) return e.prefab;
        return devicePrefab;
    }

    public Transform GetDevice(string id) =>
        placed.TryGetValue(id, out var go) && go != null ? go.transform : null;

    // Called when the player places a device on this phone
    public void PlaceWorld(string id, Vector3 worldPos, float worldRotY)
    {
        Vector3 local = root.InverseTransformPoint(worldPos);
        float localRot = Mathf.DeltaAngle(root.eulerAngles.y, worldRotY);
        Spawn(id, local, localRot);
        Save();
        DevicePlaced?.Invoke(id, local, localRot);
    }

    // Called when the server state says where a device is (no event, no save)
    public void ApplyRemote(string id, Vector3 local, float rotY)
    {
        if (placed.TryGetValue(id, out var go) && go != null)
        {
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = Vector3.one * deviceScale;
        }
        else Spawn(id, local, rotY);
    }

    public void RemoveExcept(HashSet<string> keep)
    {
        var remove = new List<string>();
        foreach (var kv in placed)
            if (!keep.Contains(kv.Key)) remove.Add(kv.Key);
        foreach (var id in remove)
        {
            if (placed[id] != null) Destroy(placed[id]);
            placed.Remove(id);
        }
    }

    void Spawn(string id, Vector3 local, float rotY)
    {
        var prefab = PrefabFor(id);
        if (prefab == null) { Debug.LogWarning("No prefab for " + id); return; }
        if (placed.TryGetValue(id, out var old) && old != null) Destroy(old);
        var go = Instantiate(prefab, root);
        go.transform.localPosition = local;
        go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        placed[id] = go;
        go.transform.localScale = Vector3.one * deviceScale;
    }

    public void Save()
    {
        var list = new List<SavedDevice>();
        foreach (var kv in placed)
        {
            if (kv.Value == null) continue;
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
        foreach (var go in placed.Values) if (go != null) Destroy(go);
        placed.Clear();
        if (File.Exists(FilePath)) File.Delete(FilePath);
    }

    void OnApplicationPause(bool paused) { if (paused) Save(); }

    void Start()
    {
        Debug.Log("Save file: " + FilePath);
        if (loadLocalCache) Load();
    }
}