using System;

namespace RpgWowlike.Core.Combat;

/// <summary>
/// Current and maximum health of anything that can fight (player or enemy).
/// Damage and healing are clamped to [0, Max]. Reaching 0 fires <see cref="Died"/> once;
/// a dead unit ignores damage and healing until <see cref="Restore"/> brings it back.
/// </summary>
public sealed class Health
{
    public Health(int max)
    {
        if (max <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(max), max, "Max health must be positive.");
        }

        Max = max;
        Current = max;
    }

    public int Max { get; private set; }

    public int Current { get; private set; }

    public bool IsDead => Current <= 0;

    /// <summary>Current / Max, from 0 to 1. Handy for health bars.</summary>
    public float Fraction => (float)Current / Max;

    /// <summary>Fired whenever <see cref="Current"/> changes.</summary>
    public event Action? Changed;

    /// <summary>Fired once when health reaches 0.</summary>
    public event Action? Died;

    /// <summary>Removes health and returns how much was actually removed.</summary>
    public int TakeDamage(int amount)
    {
        ThrowIfNegative(amount);
        if (IsDead || amount == 0)
        {
            return 0;
        }

        int applied = Math.Min(amount, Current);
        Current -= applied;
        Changed?.Invoke();

        if (IsDead)
        {
            Died?.Invoke();
        }

        return applied;
    }

    /// <summary>Adds health (never above Max) and returns how much was actually added.</summary>
    public int Heal(int amount)
    {
        ThrowIfNegative(amount);
        if (IsDead)
        {
            return 0;
        }

        int applied = Math.Min(amount, Max - Current);
        if (applied > 0)
        {
            Current += applied;
            Changed?.Invoke();
        }

        return applied;
    }

    /// <summary>Back to full health, also when dead (used on respawn).</summary>
    public void Restore()
    {
        if (Current == Max)
        {
            return;
        }

        Current = Max;
        Changed?.Invoke();
    }

    /// <summary>
    /// Changes the maximum (on level up). Current health keeps the same amount of damage
    /// taken, never below 1 for a living unit; a dead unit stays dead.
    /// </summary>
    public void SetMax(int max)
    {
        if (max <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(max), max, "Max health must be positive.");
        }

        if (max == Max)
        {
            return;
        }

        int missing = Max - Current;
        Max = max;
        if (!IsDead)
        {
            Current = Math.Clamp(max - missing, 1, max);
        }

        Changed?.Invoke();
    }

    /// <summary>Sets health when loading a save. Kept between 1 and Max: a save never loads a dead hero.</summary>
    public void SetCurrent(int value)
    {
        value = Math.Clamp(value, 1, Max);
        if (value == Current)
        {
            return;
        }

        Current = value;
        Changed?.Invoke();
    }

    private static void ThrowIfNegative(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Amount cannot be negative.");
        }
    }
}
