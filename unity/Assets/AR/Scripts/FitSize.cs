using UnityEngine;

public static class FitSize
{
    static bool TryBounds(GameObject go, out Bounds b)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) { b = default; return false; }
        b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return true;
    }

    // scales the object so that its largest world-space dimension equals `meters`
    public static bool ToLargestDimension(GameObject go, float meters)
    {
        go.transform.localScale = Vector3.one;
        if (!TryBounds(go, out var b)) return false;
        float largest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (largest < 0.0001f) return false;
        go.transform.localScale = Vector3.one * (meters / largest);
        return true;
    }

    // moves the object so that the bottom centre of its bounds sits on `basePoint`
    public static void StandOn(GameObject go, Vector3 basePoint)
    {
        if (!TryBounds(go, out var b)) { go.transform.position = basePoint; return; }
        go.transform.position += basePoint - new Vector3(b.center.x, b.min.y, b.center.z);
    }

    // a visible stand-in when a prefab has no model
    public static GameObject Fallback(Transform parent, Color color, float size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, true);
        go.transform.localScale = Vector3.one * size;
        var shader = Shader.Find("Sprites/Default");   // always included in builds
        if (shader != null) go.GetComponent<Renderer>().material = new Material(shader) { color = color };
        return go;
    }
}