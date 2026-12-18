using System;
using System.Linq;
using System.Numerics;
using RpgWowlike.Core.AI;
using Xunit;

namespace RpgWowlike.Core.Tests;

public class RingPlacementTests
{
    private static readonly Vector3 Center = new(14, 0, 10);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Places_the_requested_number_of_points_inside_the_ring(int count)
    {
        var points = RingPlacement.Around(Center, count, 2.5f, 4.5f, new Random(7));

        Assert.Equal(count, points.Count);
        foreach (Vector3 point in points)
        {
            Assert.InRange(Vector3.Distance(point, Center), 2.5f - 0.001f, 4.5f + 0.001f);
            Assert.Equal(Center.Y, point.Y);
        }
    }

    [Fact]
    public void Points_are_spread_around_the_center()
    {
        var points = RingPlacement.Around(Center, 3, 3f, 3f, new Random(3));

        // Evenly spaced with jitter of at most a quarter step: neighbours are at least
        // half a step (60 degrees for 3 points) apart, i.e. at least 3 m on a 3 m ring.
        var pairs = from a in points from b in points where a != b select Vector3.Distance(a, b);
        Assert.All(pairs, distance => Assert.True(distance >= 3f - 0.01f, $"too close: {distance}"));
    }

    [Fact]
    public void Zero_points_is_allowed()
    {
        Assert.Empty(RingPlacement.Around(Center, 0, 1f, 2f, new Random(1)));
    }

    [Fact]
    public void Rejects_invalid_arguments()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RingPlacement.Around(Center, -1, 1f, 2f, new Random(1)));
        Assert.Throws<ArgumentException>(() => RingPlacement.Around(Center, 2, 3f, 2f, new Random(1)));
    }
}
