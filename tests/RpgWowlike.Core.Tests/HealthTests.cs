using System;
using RpgWowlike.Core.Combat;
using Xunit;

namespace RpgWowlike.Core.Tests;

public class HealthTests
{
    [Fact]
    public void Starts_at_full_health()
    {
        var health = new Health(100);

        Assert.Equal(100, health.Current);
        Assert.Equal(100, health.Max);
        Assert.False(health.IsDead);
        Assert.Equal(1f, health.Fraction);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Rejects_non_positive_max(int max)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Health(max));
    }

    [Fact]
    public void Damage_reduces_health_and_returns_amount_applied()
    {
        var health = new Health(100);

        int applied = health.TakeDamage(30);

        Assert.Equal(30, applied);
        Assert.Equal(70, health.Current);
        Assert.Equal(0.7f, health.Fraction, 3);
    }

    [Fact]
    public void Overkill_damage_stops_at_zero_and_reports_only_what_was_left()
    {
        var health = new Health(50);
        health.TakeDamage(40);

        int applied = health.TakeDamage(25);

        Assert.Equal(10, applied);
        Assert.Equal(0, health.Current);
        Assert.True(health.IsDead);
    }

    [Fact]
    public void Died_fires_exactly_once()
    {
        var health = new Health(20);
        int deaths = 0;
        health.Died += () => deaths++;

        health.TakeDamage(15);
        Assert.Equal(0, deaths);

        health.TakeDamage(15);
        health.TakeDamage(15);
        Assert.Equal(1, deaths);
    }

    [Fact]
    public void Dead_unit_ignores_damage_and_healing()
    {
        var health = new Health(20);
        health.TakeDamage(20);

        Assert.Equal(0, health.TakeDamage(5));
        Assert.Equal(0, health.Heal(5));
        Assert.Equal(0, health.Current);
    }

    [Fact]
    public void Healing_never_goes_above_max()
    {
        var health = new Health(100);
        health.TakeDamage(10);

        int applied = health.Heal(50);

        Assert.Equal(10, applied);
        Assert.Equal(100, health.Current);
    }

    [Fact]
    public void Changed_fires_only_when_health_actually_changes()
    {
        var health = new Health(100);
        int changes = 0;
        health.Changed += () => changes++;

        health.Heal(10);       // already full
        health.TakeDamage(0);  // nothing
        Assert.Equal(0, changes);

        health.TakeDamage(10);
        health.Heal(5);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void Negative_amounts_are_rejected()
    {
        var health = new Health(100);

        Assert.Throws<ArgumentOutOfRangeException>(() => health.TakeDamage(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => health.Heal(-1));
    }

    [Fact]
    public void Restore_brings_a_dead_unit_back_to_full()
    {
        var health = new Health(40);
        health.TakeDamage(40);

        health.Restore();

        Assert.False(health.IsDead);
        Assert.Equal(40, health.Current);
    }

    [Fact]
    public void Can_die_again_after_restore()
    {
        var health = new Health(10);
        int deaths = 0;
        health.Died += () => deaths++;

        health.TakeDamage(10);
        health.Restore();
        health.TakeDamage(10);

        Assert.Equal(2, deaths);
    }
}

public class HealthMaxTests
{
    [Fact]
    public void Raising_max_keeps_the_damage_taken()
    {
        var health = new Health(200);
        health.TakeDamage(50);

        health.SetMax(220);

        Assert.Equal(220, health.Max);
        Assert.Equal(170, health.Current);
    }

    [Fact]
    public void Lowering_max_never_kills()
    {
        var health = new Health(200);
        health.TakeDamage(150);

        health.SetMax(40);

        Assert.Equal(1, health.Current);
        Assert.False(health.IsDead);
    }

    [Fact]
    public void Restore_after_raising_max_fills_the_new_max()
    {
        var health = new Health(100);
        health.SetMax(140);
        health.TakeDamage(10);

        health.Restore();

        Assert.Equal(140, health.Current);
    }
}
