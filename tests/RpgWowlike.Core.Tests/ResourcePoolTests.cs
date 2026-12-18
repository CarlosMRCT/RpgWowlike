using RpgWowlike.Core.Combat;
using Xunit;

namespace RpgWowlike.Core.Tests;

public class ResourcePoolTests
{
    private static readonly ResourceRules Fury = new()
    {
        Max = 100f,
        StartValue = 0f,
        GainPerDamageDealt = 0.5f,
        GainPerDamageTaken = 1f,
        OutOfCombatPerSecond = -2f,
    };

    [Fact]
    public void Fury_starts_empty_and_grows_when_dealing_and_taking_damage()
    {
        var fury = new ResourcePool(Fury);
        Assert.Equal(0, fury.Points);

        fury.OnDamageDealt(20); // +10
        fury.OnDamageTaken(5);  // +5

        Assert.Equal(15, fury.Points);
    }

    [Fact]
    public void Never_goes_above_max_or_below_zero()
    {
        var fury = new ResourcePool(Fury);

        fury.OnDamageTaken(500);
        Assert.Equal(100, fury.Points);

        fury.Tick(1000f, inCombat: false);
        Assert.Equal(0, fury.Points);
    }

    [Fact]
    public void Decays_only_out_of_combat()
    {
        var fury = new ResourcePool(Fury);
        fury.Gain(50f);

        fury.Tick(5f, inCombat: true);
        Assert.Equal(50, fury.Points);

        fury.Tick(5f, inCombat: false);
        Assert.Equal(40, fury.Points);
    }

    [Fact]
    public void Spending_requires_enough_whole_points()
    {
        var fury = new ResourcePool(Fury);
        fury.Gain(14.9f);

        Assert.False(fury.TrySpend(15));
        Assert.Equal(14, fury.Points);

        fury.Gain(0.1f);
        Assert.True(fury.TrySpend(15));
        Assert.Equal(0, fury.Points);
    }
}
