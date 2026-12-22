using System;

namespace RpgWowlike.Core.Combat;

/// <summary>
/// Automatic melee swings: while the target is in range, one swing every
/// <see cref="SwingSeconds"/>. An ability can add bonus damage to the next swing
/// (Heroic Strike); the bonus is consumed by that swing.
/// </summary>
public sealed class AutoAttack
{
    private readonly Random _random;
    private float _timeUntilSwing;

    public AutoAttack(int minDamage, int maxDamage, float swingSeconds, Random random)
    {
        SetDamage(minDamage, maxDamage);
        if (swingSeconds <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(swingSeconds), swingSeconds, "Swing time must be positive.");
        }

        SwingSeconds = swingSeconds;
        _random = random;
    }

    public int MinDamage { get; private set; }

    public int MaxDamage { get; private set; }

    public float SwingSeconds { get; }

    /// <summary>Extra damage waiting for the next swing (0 when nothing is queued).</summary>
    public int QueuedBonus { get; private set; }

    public bool HasQueuedBonus => QueuedBonus > 0;

    /// <summary>Changes the damage range (it grows with the hero's level).</summary>
    public void SetDamage(int minDamage, int maxDamage)
    {
        if (minDamage < 0 || maxDamage < minDamage)
        {
            throw new ArgumentException("Damage range must satisfy 0 <= min <= max.");
        }

        MinDamage = minDamage;
        MaxDamage = maxDamage;
    }

    public void QueueBonus(int bonus)
    {
        if (bonus < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bonus), bonus, "Bonus cannot be negative.");
        }

        QueuedBonus = bonus;
    }

    /// <summary>
    /// Advances the swing timer. Returns the swing that happened this tick, or null. Out of range the timer still runs, so the first hit lands as soon as the target
    /// comes into range.
    /// </summary>
    public Swing? Tick(float deltaSeconds, bool targetInRange)
    {
        // The small tolerance keeps float rounding (2 - 1.9 - 0.1) from delaying a swing by a frame.
        _timeUntilSwing = MathF.Max(0f, _timeUntilSwing - deltaSeconds);
        if (!targetInRange || _timeUntilSwing > 0.0001f)
        {
            return null;
        }

        _timeUntilSwing = SwingSeconds;
        var swing = new Swing(_random.Next(MinDamage, MaxDamage + 1) + QueuedBonus, QueuedBonus);
        QueuedBonus = 0;
        return swing;
    }
}

/// <summary>One auto attack hit. <see cref="BonusDamage"/> is the part that came from a queued ability.</summary>
public readonly record struct Swing(int Damage, int BonusDamage)
{
    public bool IsEmpowered => BonusDamage > 0;
}
