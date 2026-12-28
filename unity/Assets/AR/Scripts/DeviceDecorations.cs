using System.Collections.Generic;
using UnityEngine;

public class DeviceDecorations : MonoBehaviour
{
    [SerializeField] PlacementManager placement;
    [SerializeField] Transform root;                 // MarkerRoot
    [SerializeField] GameObject fortressPrefab;
    [SerializeField] GameObject capturedFlagPrefab;
    [SerializeField] GameObject shieldDomePrefab;

    [Header("Largest dimension, metres")]
    [SerializeField] float fortressSize = 0.22f;
    [SerializeField] float flagSize = 0.16f;
    [SerializeField] float shieldSize = 0.30f;

    [Header("Height above the device base, metres")]
    [SerializeField] float fortressHeight = 0.10f;
    [SerializeField] float flagHeight = 0.10f;

    readonly Dictionary<string, GameObject> items = new();
    readonly HashSet<string> warned = new();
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
                Sync(keep, id + ":fortress", t, fortressPrefab, fortressSize, fortressHeight, true, false, Color.white);
                Sync(keep, id + ":flag", t, capturedFlagPrefab, flagSize, flagHeight, GameActions.IsCaptured(dev), true, new Color(1f, 0.25f, 0.3f, 0.9f));
                Sync(keep, id + ":shield", t, shieldDomePrefab, shieldSize, 0f, (string)dev["status"] == "quarantined", true, new Color(0.3f, 0.8f, 1f, 0.35f));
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

    void Sync(HashSet<string> keep, string key, Transform device, GameObject prefab, float size,
              float height, bool wanted, bool fallbackIfBroken, Color fallbackColor)
    {
        if (!wanted) return;
        if (!items.TryGetValue(key, out var go) || go == null)
        {
            go = null;
            if (prefab != null)
            {
                go = Instantiate(prefab, root);
                if (!FitSize.ToLargestDimension(go, size)) { Destroy(go); go = null; }
            }
            if (go == null && fallbackIfBroken) go = FitSize.Fallback(root, fallbackColor, size);
            if (go == null)
            {
                if (warned.Add(key)) Debug.LogWarning("[Decor] " + key + ": prefab missing or without model");
                return;
            }
            items[key] = go;
        }
        keep.Add(key);
        FitSize.StandOn(go, device.position + Vector3.up * height);
    }
}