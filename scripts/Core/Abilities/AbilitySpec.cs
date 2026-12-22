namespace RpgWowlike.Core.Abilities;

/// <summary>
/// The rules of one ability (cost, cooldown, range, target), independent of what it does.
/// Built from the data files in resources/abilities; the effect itself is applied by the game.
/// </summary>
public sealed record AbilitySpec
{
    public string Id { get; init; } = "";

    /// <summary>Hero level at which the ability is learned (1: known from the start).</summary>
    public int RequiredLevel { get; init; } = 1;

    public int ResourceCost { get; init; }

    /// <summary>Own cooldown in seconds (0 means only the global cooldown applies).</summary>
    public float CooldownSeconds { get; init; }

    public bool TriggersGlobalCooldown { get; init; } = true;

    public bool RequiresTarget { get; init; }

    /// <summary>Minimum distance to the target in meters (0 for none). Only with a target.</summary>
    public float MinRange { get; init; }

    /// <summary>Maximum distance to the target in meters. Only with a target.</summary>
    public float MaxRange { get; init; }
}
