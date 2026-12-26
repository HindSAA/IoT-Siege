using System.Collections.Generic;
using UnityEngine;

public class DeviceDecorations : MonoBehaviour
{
    [SerializeField] PlacementManager placement;
    [SerializeField] GameObject fortressPrefab;
    [SerializeField] GameObject capturedFlagPrefab;
    [SerializeField] GameObject shieldDomePrefab;

    [Header("Largest dimension, metres")]
    [SerializeField] float fortressSize = 0.28f;
    [SerializeField] float flagSize = 0.16f;
    [SerializeField] float shieldSize = 0.30f;

    [Header("Height above the device base, metres")]
    [SerializeField] float fortressHeight = 0.16f;
    [SerializeField] float flagHeight = 0.10f;

    readonly Dictionary<string, GameObject> items = new();
    float next;

    void Update()
    {
        if (Time.time < next) return;
        next = Time.time + 0.4f;

        var keep = new HashSet<string>();
        if (GameActions.InGame)
        {
            foreach (var dev in GameActions.Devices)
            {
                string id = (string)dev["id"];
                var t = placement.GetDevice(id);
                if (t == null || !t.gameObject.activeSelf) continue;
                Sync(keep, id + ":fortress", t, fortressPrefab, fortressSize, fortressHeight, true);
                Sync(keep, id + ":flag", t, capturedFlagPrefab, flagSize, flagHeight, GameActions.IsCaptured(dev));
                Sync(keep, id + ":shield", t, shieldDomePrefab, shieldSize, 0f, (string)dev["status"] == "quarantined");
            }
        }

        var stale = new List<string>();
        foreach (var kv in items) if (!keep.Contains(kv.Key)) stale.Add(kv.Key);
        foreach (var k in stale)
        {
            if (items[k] != null) Destroy(items[k]);
            items.Remove(k);
        }
    }

    void Sync(HashSet<string> keep, string key, Transform parent, GameObject prefab,
              float size, float height, bool wanted)
    {
        if (!wanted || prefab == null) return;
        keep.Add(key);
        if (!items.TryGetValue(key, out var go) || go == null || go.transform.parent != parent)
        {
            if (go != null) Destroy(go);
            go = Instantiate(prefab, parent);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            if (!FitSize.ToLargestDimension(go, size))
                Debug.LogWarning("[Decor] " + prefab.name + " has no mesh: run IoT Siege > Check AR prefabs");
            items[key] = go;
        }
        go.transform.position = parent.position + Vector3.up * height;
    }
}