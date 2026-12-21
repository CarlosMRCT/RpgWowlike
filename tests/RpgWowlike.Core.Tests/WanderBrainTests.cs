using System;
using System.Numerics;
using RpgWowlike.Core.AI;
using Xunit;

namespace RpgWowlike.Core.Tests;

public class WanderBrainTests
{
    private static readonly Vector3 Home = new(10, 0, -4);

    private static WanderBrain CreateBrain(bool stationary = false, int seed = 1) =>
        new(Home, minRadius: 2f, maxRadius: 5f, minIdleSeconds: 1f, maxIdleSeconds: 2f,
            moveSpeed: 2f, stationary: stationary, random: new Random(seed));

    private static float HorizontalDistance(Vector3 a, Vector3 b) =>
        Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));

    [Fact]
    public void Stationary_brain_never_moves()
    {
        var brain = CreateBrain(stationary: true);
        var position = Home + new Vector3(3, 0, 0);

        for (int i = 0; i < 100; i++)
        {
            Assert.Null(brain.Update(0.5f, position));
        }

        Assert.Equal(WanderState.Idle, brain.State);
    }

    [Fact]
    public void Waits_before_the_first_walk()
    {
        var brain = CreateBrain();

        Assert.Null(brain.Update(0.5f, Home + new Vector3(3, 0, 0)));
        Assert.Equal(WanderState.Idle, brain.State);
    }

    [Fact]
    public void Starts_walking_after_the_idle_time()
    {
        var brain = CreateBrain();

        Vector3? destination = brain.Update(2.1f, Home + new Vector3(3, 0, 0));

        Assert.NotNull(destination);
        Assert.Equal(WanderState.Moving, brain.State);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(42)]
    public void Destinations_stay_inside_the_ring(int seed)
    {
        var brain = CreateBrain(seed: seed);
        var position = Home + new Vector3(3, 0, 0);

        for (int walk = 0; walk < 50; walk++)
        {
            Vector3 destination = brain.Update(2.1f, position)!.Value;
            float distanceFromHome = HorizontalDistance(destination, Home);
            Assert.InRange(distanceFromHome, 2f - 0.001f, 5f + 0.001f);

            // Next destination is at most a quarter turn around the ring.
            float before = MathF.Atan2(position.Z - Home.Z, position.X - Home.X);
            float after = MathF.Atan2(destination.Z - Home.Z, destination.X - Home.X);
            float turn = MathF.Abs(MathF.IEEERemainder(after - before, MathF.Tau));
            Assert.True(turn <= MathF.PI / 2 + 0.001f, $"turned {turn} rad");

            // Arrive, then go idle again.
            position = destination;
            Assert.Null(brain.Update(0.01f, position));
            Assert.Equal(WanderState.Idle, brain.State);
        }
    }

    [Fact]
    public void Keeps_heading_to_the_same_destination_while_walking()
    {
        var brain = CreateBrain();
        var start = Home + new Vector3(3, 0, 0);
        Vector3 destination = brain.Update(2.1f, start)!.Value;

        Vector3 halfway = Vector3.Lerp(start, destination, 0.5f);

        Assert.Equal(destination, brain.Update(0.1f, halfway));
        Assert.Equal(WanderState.Moving, brain.State);
    }

    [Fact]
    public void Gives_up_when_blocked_for_too_long()
    {
        var brain = CreateBrain();
        var stuckAt = Home + new Vector3(3, 0, 0);
        brain.Update(2.1f, stuckAt);

        // Never moves. Longest possible walk is ~8 m at 2 m/s -> timeout under 7 s.
        for (int i = 0; i < 80 && brain.State == WanderState.Moving; i++)
        {
            brain.Update(0.1f, stuckAt);
        }

        Assert.Equal(WanderState.Idle, brain.State);
        Assert.Null(brain.Destination);
    }

    [Fact]
    public void Keeps_the_units_height()
    {
        var brain = CreateBrain();
        var position = Home + new Vector3(3, 1.25f, 0);

        Vector3 destination = brain.Update(2.1f, position)!.Value;

        Assert.Equal(1.25f, destination.Y);
    }

    [Fact]
    public void Rejects_invalid_settings()
    {
        Assert.Throws<ArgumentException>(() =>
            new WanderBrain(Home, 5f, 2f, 1f, 2f, 2f, false, new Random(1)));
        Assert.Throws<ArgumentException>(() =>
            new WanderBrain(Home, 2f, 5f, 3f, 1f, 2f, false, new Random(1)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WanderBrain(Home, 2f, 5f, 1f, 2f, 0f, false, new Random(1)));
    }
}
