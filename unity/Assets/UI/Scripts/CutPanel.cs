using UnityEngine;
using UnityEngine.UI;

/// <summary>Flat panel with optional cut corners, slant and fade. No texture, so all panels batch together.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class CutPanel : MaskableGraphic
{
    [SerializeField, Min(0f)] private float cutTopRight;
    [SerializeField, Min(0f)] private float cutBottomRight;
    [SerializeField, Min(0f)] private float slant;
    [SerializeField, Range(0f, 1f)] private float topAlpha = 1f;
    [SerializeField, Range(0f, 1f)] private float bottomAlpha = 1f;
    [SerializeField] private bool teamColour;

    /// <summary>True when the screen should paint this panel blue or red for the player's team.</summary>
    public bool TeamColour => teamColour;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        float limit = Mathf.Min(r.width, r.height);
        float top = Mathf.Min(cutTopRight, limit);
        float bottom = Mathf.Min(cutBottomRight, limit - top);
        Add(vh, r, r.xMin, r.yMin);
        Add(vh, r, r.xMin, r.yMax);
        Add(vh, r, r.xMax - top, r.yMax);
        Add(vh, r, r.xMax, r.yMax - top);
        Add(vh, r, r.xMax - slant, r.yMin + bottom);
        Add(vh, r, r.xMax - slant - bottom, r.yMin);
        for (int i = 1; i < 5; i++)
        {
            vh.AddTriangle(0, i, i + 1);
        }
    }

    private void Add(VertexHelper vh, Rect r, float x, float y)
    {
        Color c = color;
        c.a *= Mathf.Lerp(bottomAlpha, topAlpha, r.height <= 0f ? 1f : (y - r.yMin) / r.height);
        vh.AddVert(new Vector3(x, y), c, Vector2.zero);
    }
}
