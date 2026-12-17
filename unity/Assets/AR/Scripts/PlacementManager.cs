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
    [SerializeField] GameObject devicePrefab;             // fallback: the cube
    [SerializeField] DevicePrefabEntry[] devicePrefabs;   // one prefab per device id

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

    public void PlaceWorld(string id, Vector3 worldPos, float worldRotY)
    {
        Vector3 local = root.InverseTransformPoint(worldPos);
        float localRot = Mathf.DeltaAngle(root.eulerAngles.y, worldRotY);
        Spawn(id, local, localRot);
        Save();
        DevicePlaced?.Invoke(id, local, localRot);
    }

    void Spawn(string id, Vector3 local, float rotY)
    {
        if (placed.TryGetValue(id, out var old)) Destroy(old);
        var go = Instantiate(PrefabFor(id), root);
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
        Load();   // TEMPORARY: the marker will call Load() after alignment
    }
}