using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace RpgWowlike.Core.Targeting;

/// <summary>
/// Tab targeting rule: candidates within range are ordered from nearest to farthest.
/// With no current target (or one out of range) Tab picks the nearest; otherwise it picks
/// the next one in that order, wrapping back to the nearest after the farthest.
/// </summary>
public static class TargetCycler
{
    public static T? Next<T>(
        IEnumerable<T> candidates,
        Func<T, Vector3> positionOf,
        Vector3 origin,
        T? current,
        float maxRange)
        where T : class
    {
        float maxRangeSquared = maxRange * maxRange;
        List<T> ordered = candidates
            .Select(candidate => (candidate, distance: Vector3.DistanceSquared(origin, positionOf(candidate))))
            .Where(entry => entry.distance <= maxRangeSquared)
            .OrderBy(entry => entry.distance)
            .Select(entry => entry.candidate)
            .ToList();

        if (ordered.Count == 0)
        {
            return null;
        }

        int currentIndex = current is null ? -1 : ordered.IndexOf(current);
        return ordered[(currentIndex + 1) % ordered.Count];
    }
}
