using UnityEngine;
using UnityEngine.UI;

/// <summary>Credits or energy as a row of pips, drawn as one mesh.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class PipMeter : MaskableGraphic
{
    [SerializeField, Range(1, 20)] private int max = 10;
    [SerializeField, Range(0, 20)] private int value = 10;
    [SerializeField] private Color emptyColour = new Color(1f, 1f, 1f, 0.3f);

    public void Set(int newValue, int newMax)
    {
        newMax = Mathf.Clamp(newMax, 1, 20);
        newValue = Mathf.Clamp(newValue, 0, newMax);
        if (newValue == value && newMax == max)
        {
            return;
        }
        value = newValue;
        max = newMax;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = GetPixelAdjustedRect();
        float step = r.width / max;
        float lean = r.height * 0.25f;
        for (int i = 0; i < max; i++)
        {
            Color c = i < value ? color : emptyColour * new Color(1f, 1f, 1f, color.a);
            float left = r.xMin + i * step;
            float right = left + step - 2f;
            int start = vh.currentVertCount;
            vh.AddVert(new Vector3(left, r.yMin), c, Vector2.zero);
            vh.AddVert(new Vector3(left + lean, r.yMax), c, Vector2.zero);
            vh.AddVert(new Vector3(right, r.yMax), c, Vector2.zero);
            vh.AddVert(new Vector3(right - lean, r.yMin), c, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
