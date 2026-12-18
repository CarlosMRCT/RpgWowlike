using System;
using RpgWowlike.Core.Combat;
using Xunit;

namespace RpgWowlike.Core.Tests;

public class AutoAttackTests
{
    private static AutoAttack CreateAttack() => new(10, 10, swingSeconds: 2f, new Random(1));

    [Fact]
    public void Swings_on_entering_range_and_then_every_swing_interval()
    {
        var attack = CreateAttack();

        Assert.Null(attack.Tick(0.1f, targetInRange: false));
        Assert.Equal(10, attack.Tick(0.1f, targetInRange: true)?.Damage);
        Assert.Null(attack.Tick(1.9f, targetInRange: true));
        Assert.Equal(10, attack.Tick(0.1f, targetInRange: true)?.Damage);
    }

    [Fact]
    public void Queued_bonus_is_added_to_the_next_swing_only()
    {
        var attack = CreateAttack();
        attack.QueueBonus(15);

        Swing? empowered = attack.Tick(0.1f, targetInRange: true);
        Assert.Equal(25, empowered?.Damage);
        Assert.True(empowered?.IsEmpowered);
        Assert.False(attack.HasQueuedBonus);
        Assert.Equal(10, attack.Tick(2f, targetInRange: true)?.Damage);
    }

    [Fact]
    public void Damage_stays_within_the_range()
    {
        var attack = new AutoAttack(8, 12, swingSeconds: 1f, new Random(42));

        for (int i = 0; i < 50; i++)
        {
            int damage = attack.Tick(1f, targetInRange: true)!.Value.Damage;
            Assert.InRange(damage, 8, 12);
        }
    }
}
