using System;
using System.Collections.Generic;
using System.Numerics;

namespace RpgWowlike.Core.AI;

/// <summary>
/// Spreads points on the ground (XZ plane) in a ring around a center, e.g. enemies around a tree.
/// Angles are evenly spaced with a little jitter so the group does not look like a perfect circle.
/// </summary>
public static class RingPlacement
{
    public static IReadOnlyList<Vector3> Around(Vector3 center, int count, float minRadius, float maxRadius, Random random)
    {
        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, "Count cannot be negative.");
        }

        if (minRadius < 0 || maxRadius < minRadius)
        {
            throw new ArgumentException("Radii must satisfy 0 <= minRadius <= maxRadius.");
        }

        var points = new List<Vector3>(count);
        if (count == 0)
        {
            return points;
        }

        float step = MathF.Tau / count;
        float startAngle = (float)random.NextDouble() * MathF.Tau;
        for (int i = 0; i < count; i++)
        {
            float jitter = ((float)random.NextDouble() - 0.5f) * step * 0.5f;
            float angle = startAngle + i * step + jitter;
            float radius = minRadius + (float)random.NextDouble() * (maxRadius - minRadius);
            points.Add(center + new Vector3(MathF.Cos(angle) * radius, 0f, MathF.Sin(angle) * radius));
        }

        return points;
    }
}
