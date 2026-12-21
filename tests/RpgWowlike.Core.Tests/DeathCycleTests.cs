using System;
using RpgWowlike.Core.Life;
using Xunit;

namespace RpgWowlike.Core.Tests;

public class DeathCycleTests
{
    [Fact]
    public void Starts_alive_and_ticking_does_nothing()
    {
        var cycle = new DeathCycle(2f, 20f);
        int events = 0;
        cycle.CorpseRemoved += () => events++;
        cycle.Respawned += () => events++;

        cycle.Tick(100f);

        Assert.True(cycle.IsAlive);
        Assert.Equal(0, events);
        Assert.Equal(0f, cycle.SecondsUntilRespawn);
    }

    [Theory]
    [InlineData(-1f, 5f)]
    [InlineData(5f, 2f)]
    public void Rejects_invalid_times(float corpse, float respawn)
    {
        Assert.Throws<ArgumentException>(() => new DeathCycle(corpse, respawn));
    }

    [Fact]
    public void Enemy_corpse_disappears_after_2s_and_respawns_after_20s()
    {
        var cycle = new DeathCycle(2f, 20f);
        int removed = 0, respawned = 0;
        cycle.CorpseRemoved += () => removed++;
        cycle.Respawned += () => respawned++;

        cycle.Die();
        cycle.Tick(1.9f);
        Assert.Equal(LifePhase.Corpse, cycle.Phase);
        Assert.Equal(0, removed);

        cycle.Tick(0.1f);
        Assert.Equal(LifePhase.Gone, cycle.Phase);
        Assert.Equal(1, removed);

        cycle.Tick(17.9f);
        Assert.Equal(0, respawned);
        Assert.Equal(0.1f, cycle.SecondsUntilRespawn, 3);

        cycle.Tick(0.1f);
        Assert.True(cycle.IsAlive);
        Assert.Equal(1, removed);
        Assert.Equal(1, respawned);
    }

    [Fact]
    public void Same_corpse_and_respawn_time_fires_both_in_order()
    {
        var cycle = new DeathCycle(3f, 3f);
        string order = "";
        cycle.CorpseRemoved += () => order += "removed;";
        cycle.Respawned += () => order += "respawned;";

        cycle.Die();
        cycle.Tick(3f);

        Assert.Equal("removed;respawned;", order);
        Assert.True(cycle.IsAlive);
    }

    [Fact]
    public void Dying_again_while_dead_does_not_restart_the_timer()
    {
        var cycle = new DeathCycle(2f, 20f);
        int respawned = 0;
        cycle.Respawned += () => respawned++;

        cycle.Die();
        cycle.Tick(15f);
        cycle.Die();
        cycle.Tick(5f);

        Assert.Equal(1, respawned);
    }

    [Fact]
    public void Can_die_again_after_respawning()
    {
        var cycle = new DeathCycle(0f, 1f);
        int respawned = 0;
        cycle.Respawned += () => respawned++;

        cycle.Die();
        cycle.Tick(1f);
        cycle.Die();
        Assert.False(cycle.IsAlive);
        cycle.Tick(1f);

        Assert.Equal(2, respawned);
    }
}
