namespace RpgWowlike.Core.Abilities;

/// <summary>Why an ability can or cannot be used right now, in the order it is checked.</summary>
public enum AbilityStatus
{
    Ready,
    NotLearned,
    OnCooldown,
    OnGlobalCooldown,
    AlreadyActive,
    NoTarget,
    TooClose,
    OutOfRange,
    NotEnoughResource,
}

/// <summary>
/// What the ability checks need to know about the situation at the moment of use.
/// <paramref name="IsAlreadyActive"/> covers effects that cannot stack, like a Heroic Strike
/// already waiting for the next swing. <paramref name="Level"/> is the hero's level, compared
/// with each ability's required level.
/// </summary>
public readonly record struct AbilityContext(
    bool HasTarget,
    float DistanceToTarget,
    int AvailableResource,
    bool IsAlreadyActive = false,
    int Level = 1);
