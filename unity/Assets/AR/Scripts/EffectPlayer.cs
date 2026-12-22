using Newtonsoft.Json.Linq;
using UnityEngine;

public class EffectPlayer : MonoBehaviour
{
    [SerializeField] PlacementManager placement;
    [SerializeField] GameObject capturedPrefab;   // captured device
    [SerializeField] GameObject shieldPrefab;     // attack blocked / fix confirmed
    [SerializeField] float shieldSeconds = 4f;

    NetworkClient net;

    void Start()
    {
        net = NetworkClient.Instance;
        if (net != null) net.EffectReceived += OnEffect;
    }

    void OnDestroy()
    {
        if (net != null) net.EffectReceived -= OnEffect;
    }

    void OnEffect(JObject data)
    {
        string effect = (string)data["effect"];
        string id = (string)data["device_id"];
        if (effect == "attack_landed") Spawn(capturedPrefab, id, 0f);
        else if (effect == "attack_blocked" || effect == "fix_confirmed") Spawn(shieldPrefab, id, shieldSeconds);
    }

    void Spawn(GameObject prefab, string id, float lifetime)
    {
        if (prefab == null || string.IsNullOrEmpty(id)) return;
        var target = placement.GetDevice(id);
        if (target == null) return;
        var go = Instantiate(prefab, target);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        if (lifetime > 0f) Destroy(go, lifetime);
    }

    [ContextMenu("Test captured on camera")]
    void TestCaptured() => Spawn(capturedPrefab, "camera", 0f);

    [ContextMenu("Test shield on camera")]
    void TestShield() => Spawn(shieldPrefab, "camera", shieldSeconds);
}