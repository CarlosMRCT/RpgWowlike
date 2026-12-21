using System.Collections.Generic;
using Godot;

namespace RpgWowlike.Game.UI;

/// <summary>
/// The dark "clock" over an ability icon. The dark slice covers the time that is left and
/// shrinks clockwise from the top until the ability is ready.
/// </summary>
public partial class CooldownSweep : Control
{
    private const int Segments = 48;

    [Export] public Color ShadeColor { get; set; } = new(0f, 0f, 0f, 0.65f);

    private float _fractionRemaining;

    /// <summary>From 1 (just started) to 0 (ready).</summary>
    public float FractionRemaining
    {
        get => _fractionRemaining;
        set
        {
            value = Mathf.Clamp(value, 0f, 1f);
            if (Mathf.IsEqualApprox(value, _fractionRemaining))
            {
                return;
            }

            _fractionRemaining = value;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        if (_fractionRemaining <= 0f)
        {
            return;
        }

        Vector2 size = Size;
        Vector2 center = size / 2f;
        float radius = size.Length(); // big enough to reach the corners, clipped below

        // Screen angles grow clockwise (y points down). -90 degrees is straight up.
        float end = Mathf.Tau * 0.75f;
        float start = end - Mathf.Tau * _fractionRemaining;
        int steps = Mathf.Max(2, Mathf.CeilToInt(Segments * _fractionRemaining));

        var pie = new List<Vector2> { center };
        for (int i = 0; i <= steps; i++)
        {
            float angle = Mathf.Lerp(start, end, (float)i / steps);
            pie.Add(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
        }

        Vector2[] square = { Vector2.Zero, new(size.X, 0f), size, new(0f, size.Y) };
        foreach (Vector2[] piece in Geometry2D.IntersectPolygons(pie.ToArray(), square))
        {
            DrawColoredPolygon(piece, ShadeColor);
        }
    }
}
