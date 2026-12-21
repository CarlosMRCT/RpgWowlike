namespace RpgWowlike.Core.Combat;

/// <summary>
/// How a class resource (fury, mana, energy...) behaves. Every class uses the same
/// <see cref="ResourcePool"/>; only these numbers change. Fury, for example, starts at 0,
/// grows when dealing and taking damage and decays out of combat, while mana would start
/// full and regenerate.
/// </summary>
public sealed record ResourceRules
{
    public float Max { get; init; } = 100f;

    /// <summary>Value at the start and after a reset (respawn).</summary>
    public float StartValue { get; init; }

    /// <summary>Resource gained per point of damage the unit deals.</summary>
    public float GainPerDamageDealt { get; init; }

    /// <summary>Resource gained per point of damage the unit takes.</summary>
    public float GainPerDamageTaken { get; init; }

    /// <summary>Change per second while in combat (positive regenerates, negative decays).</summary>
    public float InCombatPerSecond { get; init; }

    /// <summary>Change per second while out of combat (positive regenerates, negative decays).</summary>
    public float OutOfCombatPerSecond { get; init; }
}
