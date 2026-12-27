using Newtonsoft.Json.Linq;
using UnityEngine;

public class EffectPlayer : MonoBehaviour
{
    public static string LastEffect = "none";

    [SerializeField] PlacementManager placement;
    [SerializeField] Transform root;              // MarkerRoot
    [SerializeField] GameObject shieldPrefab;
    [SerializeField] float shieldSize = 0.32f;
    [SerializeField] float shieldSeconds = 5f;
    [SerializeField] float flashSeconds = 3f;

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
        LastEffect = effect + " " + id + " (t=" + Time.time.ToString("0") + ")";
        Debug.Log("[Effect] " + LastEffect);

        if (effect == "attack_blocked" || effect == "fix_confirmed")
            Show(id, shieldPrefab, shieldSize, new Color(0.3f, 0.8f, 1f, 0.4f), shieldSeconds);
        else if (effect == "attack_landed")
            Show(id, null, 0.22f, new Color(1f, 0.25f, 0.3f, 0.45f), flashSeconds);
    }

    void Show(string id, GameObject prefab, float size, Color fallbackColor, float seconds)
    {
        var t = string.IsNullOrEmpty(id) ? null : placement.GetDevice(id);
        if (t == null) { LastEffect += " [device missing on this phone]"; return; }

        GameObject go = null;
        if (prefab != null)
        {
            go = Instantiate(prefab, root);
            if (!FitSize.ToLargestDimension(go, size)) { Destroy(go); go = null; }
        }
        if (go == null)
        {
            go = FitSize.Fallback(root, fallbackColor, size);
            go.transform.position = t.position + Vector3.up * (size * 0.4f);
        }
        else FitSize.StandOn(go, t.position);

        Destroy(go, seconds);
    }
}