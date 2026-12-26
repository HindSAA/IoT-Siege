using UnityEngine;

public static class FitSize
{
    // scales the object so that its largest world-space dimension equals `meters`
    public static bool ToLargestDimension(GameObject go, float meters)
    {
        go.transform.localScale = Vector3.one;
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return false;
        var b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        float largest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (largest < 0.0001f) return false;
        go.transform.localScale = Vector3.one * (meters / largest);
        return true;
    }
}