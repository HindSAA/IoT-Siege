using Newtonsoft.Json.Linq;
using UnityEngine;

public class EffectPlayer : MonoBehaviour
{
    [SerializeField] PlacementManager placement;
    [SerializeField] GameObject capturedPrefab;   // captured device
    [SerializeField] GameObject shieldPrefab;     // attack blocked / fix confirmed
    [SerializeField] float shieldSeconds = 4f;
    [SerializeField] float flagHeight = 0.12f;    // lifts the flag above the device

    NetworkClient net;

    void Start()
    {
        net = NetworkClient.Instance;
        if (net != null) net.EffectReceived += OnEffect;
        else Debug.LogWarning("[Effect] no NetworkClient");
    }

    void OnDestroy()
    {
        if (net != null) net.EffectReceived -= OnEffect;
    }

    void OnEffect(JObject data)
    {
        string effect = (string)data["effect"];
        string id = (string)data["device_id"];
        Debug.Log("[Effect] " + effect + " on " + id);

        if (effect == "attack_landed") Spawn(capturedPrefab, id, 0f, flagHeight);
        else if (effect == "attack_blocked" || effect == "fix_confirmed") Spawn(shieldPrefab, id, shieldSeconds, 0f);
    }

    void Spawn(GameObject prefab, string id, float lifetime, float height)
    {
        if (prefab == null) { Debug.LogWarning("[Effect] prefab not set"); return; }
        if (string.IsNullOrEmpty(id)) return;
        var target = placement.GetDevice(id);
        if (target == null) { Debug.LogWarning("[Effect] device not found on this phone: " + id); return; }

        var go = Instantiate(prefab, target);
        go.transform.localPosition = Vector3.up * height;
        go.transform.localRotation = Quaternion.identity;
        if (lifetime > 0f) Destroy(go, lifetime);
    }

    [ContextMenu("Test captured on camera")]
    void TestCaptured() => Spawn(capturedPrefab, "camera", 0f, flagHeight);

    [ContextMenu("Test shield on camera")]
    void TestShield() => Spawn(shieldPrefab, "camera", shieldSeconds, 0f);
}