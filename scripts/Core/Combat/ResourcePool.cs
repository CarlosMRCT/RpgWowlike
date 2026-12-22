using System;

namespace RpgWowlike.Core.Combat;

/// <summary>
/// The current amount of a class resource, kept between 0 and <see cref="ResourceRules.Max"/>.
/// The value is a float so slow gains and decays (like 0.8 fury per damage point) are not
/// lost to rounding; the HUD shows it rounded down.
/// </summary>
public sealed class ResourcePool
{
    public ResourcePool(ResourceRules rules)
    {
        if (rules.Max <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(rules), rules.Max, "Max must be positive.");
        }

        Rules = rules;
        Current = Math.Clamp(rules.StartValue, 0f, rules.Max);
    }

    public ResourceRules Rules { get; }

    public float Current { get; private set; }

    public float Max => Rules.Max;

    /// <summary>Whole points available, what costs are compared against and the HUD shows.</summary>
    public int Points => (int)MathF.Floor(Current);

    /// <summary>Fired whenever <see cref="Current"/> changes.</summary>
    public event Action? Changed;

    public bool CanAfford(int cost) => Points >= cost;

    /// <summary>Spends the cost if there is enough and returns whether it was spent.</summary>
    public bool TrySpend(int cost)
    {
        if (cost < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cost), cost, "Cost cannot be negative.");
        }

        if (!CanAfford(cost))
        {
            return false;
        }

        Set(Current - cost);
        return true;
    }

    public void Gain(float amount) => Set(Current + amount);

    public void OnDamageDealt(int damage) => Gain(damage * Rules.GainPerDamageDealt);

    public void OnDamageTaken(int damage) => Gain(damage * Rules.GainPerDamageTaken);

    /// <summary>Applies regeneration or decay for the elapsed time.</summary>
    public void Tick(float deltaSeconds, bool inCombat)
    {
        float rate = inCombat ? Rules.InCombatPerSecond : Rules.OutOfCombatPerSecond;
        if (rate != 0f)
        {
            Set(Current + rate * deltaSeconds);
        }
    }

    /// <summary>Back to the start value (used on respawn).</summary>
    public void Reset() => Set(Rules.StartValue);

    /// <summary>Sets the value when loading a save (kept between 0 and Max).</summary>
    public void SetCurrent(float value) => Set(value);

    private void Set(float value)
    {
        value = Math.Clamp(value, 0f, Rules.Max);
        if (value == Current)
        {
            return;
        }

        Current = value;
        Changed?.Invoke();
    }
}
