using System;
using System.Numerics;
using RpgWowlike.Core.AI;
using Xunit;

namespace RpgWowlike.Core.Tests;

public class AggroBrainTests
{
    private static readonly Vector3 Spawn = Vector3.Zero;

    // aggro 6 m, leash 25 m, attack range 2 m
    private static AggroBrain NewBrain() => new(Spawn, 6f, 25f, 2f);

    [Fact]
    public void Wanders_while_target_is_far_or_missing()
    {
        var brain = NewBrain();

        Assert.Equal(AggroAction.Wander, brain.Update(Spawn, new Vector3(10, 0, 0)).Action);
        Assert.Equal(AggroAction.Wander, brain.Update(Spawn, null).Action);
        Assert.Equal(AggroState.Idle, brain.State);
    }

    [Fact]
    public void Chases_a_target_that_comes_within_aggro_radius()
    {
        var brain = NewBrain();
        var target = new Vector3(5, 0, 0);

        AggroDecision decision = brain.Update(Spawn, target);

        Assert.Equal(AggroState.Chasing, brain.State);
        Assert.Equal(AggroAction.MoveTo, decision.Action);
        Assert.Equal(target, decision.Point);
    }

    [Fact]
    public void Height_difference_is_ignored()
    {
        var brain = NewBrain();

        brain.Update(Spawn, new Vector3(5, 50, 0));

        Assert.Equal(AggroState.Chasing, brain.State);
    }

    [Fact]
    public void Being_attacked_starts_the_chase_from_any_distance()
    {
        var brain = NewBrain();
        var target = new Vector3(20, 0, 0);

        brain.OnAttacked();

        Assert.Equal(AggroAction.MoveTo, brain.Update(Spawn, target).Action);
    }

    [Fact]
    public void Attacks_when_within_attack_range()
    {
        var brain = NewBrain();
        brain.OnAttacked();
        var target = new Vector3(1.5f, 0, 0);

        AggroDecision decision = brain.Update(Spawn, target);

        Assert.Equal(AggroAction.Attack, decision.Action);
        Assert.Equal(target, decision.Point);
    }

    [Fact]
    public void Returns_to_spawn_point_when_target_dies()
    {
        var brain = NewBrain();
        var position = new Vector3(8, 0, 3);
        brain.OnAttacked();
        brain.Update(position, new Vector3(9, 0, 3));

        AggroDecision decision = brain.Update(position, null);

        Assert.Equal(AggroState.Returning, brain.State);
        Assert.True(brain.IsEvading);
        Assert.Equal(AggroAction.MoveTo, decision.Action);
        Assert.Equal(Spawn, decision.Point);
    }

    [Fact]
    public void Returns_when_pulled_beyond_leash_radius()
    {
        var brain = NewBrain();
        brain.OnAttacked();

        AggroDecision decision = brain.Update(new Vector3(26, 0, 0), new Vector3(27, 0, 0));

        Assert.Equal(AggroState.Returning, brain.State);
        Assert.Equal(Spawn, decision.Point);
    }

    [Fact]
    public void Ignores_target_and_attacks_while_returning()
    {
        var brain = NewBrain();
        var position = new Vector3(10, 0, 0);
        brain.OnAttacked();
        brain.Update(position, null);

        brain.OnAttacked();
        AggroDecision decision = brain.Update(position, new Vector3(10.5f, 0, 0));

        Assert.Equal(AggroState.Returning, brain.State);
        Assert.Equal(AggroAction.MoveTo, decision.Action);
        Assert.Equal(Spawn, decision.Point);
    }

    [Fact]
    public void Goes_back_to_idle_once_home()
    {
        var brain = NewBrain();
        brain.OnAttacked();
        brain.Update(new Vector3(10, 0, 0), null);

        AggroDecision decision = brain.Update(new Vector3(0.3f, 0, 0), null);

        Assert.Equal(AggroState.Idle, brain.State);
        Assert.False(brain.IsEvading);
        Assert.Equal(AggroAction.Wander, decision.Action);
    }

    [Fact]
    public void Reset_stops_any_fight()
    {
        var brain = NewBrain();
        brain.OnAttacked();

        brain.Reset();

        Assert.Equal(AggroState.Idle, brain.State);
    }

    [Theory]
    [InlineData(-1f, 25f, 2f)]
    [InlineData(6f, 25f, 0f)]
    [InlineData(6f, 6f, 2f)]
    public void Rejects_invalid_radii(float aggro, float leash, float attack)
    {
        Assert.Throws<ArgumentException>(() => new AggroBrain(Spawn, aggro, leash, attack));
    }
}
