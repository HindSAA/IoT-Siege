using System.Collections.Generic;
using UnityEngine;

public class DeviceDecorations : MonoBehaviour
{
    [SerializeField] PlacementManager placement;
    [SerializeField] GameObject fortressPrefab;
    [SerializeField] GameObject capturedFlagPrefab;
    [SerializeField] GameObject shieldDomePrefab;
    [SerializeField] float fortressScale = 0.06f, fortressHeight = 0.25f;
    [SerializeField] float flagScale = 0.1f, flagHeight = 0.2f;
    [SerializeField] float shieldScale = 0.12f;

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
                Sync(keep, id + ":fortress", t, fortressPrefab, fortressScale, fortressHeight, true);
                Sync(keep, id + ":flag", t, capturedFlagPrefab, flagScale, flagHeight, GameActions.IsCaptured(dev));
                Sync(keep, id + ":shield", t, shieldDomePrefab, shieldScale, 0f, (string)dev["status"] == "quarantined");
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
              float scale, float height, bool wanted)
    {
        if (!wanted || prefab == null) return;
        keep.Add(key);
        if (!items.TryGetValue(key, out var go) || go == null || go.transform.parent != parent)
        {
            if (go != null) Destroy(go);
            go = Instantiate(prefab, parent);
            items[key] = go;
        }
        go.transform.localPosition = Vector3.up * height;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * scale;
    }
}