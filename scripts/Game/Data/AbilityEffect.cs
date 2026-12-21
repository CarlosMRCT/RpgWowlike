namespace RpgWowlike.Game.Data;

/// <summary>
/// What an ability does when used. Each effect is a small, reusable building block; a new
/// ability for another class is usually a new .tres file that picks one of these.
/// </summary>
public enum AbilityEffect
{
    None,

    /// <summary>Adds EffectValue damage to the next auto attack (Heroic Strike).</summary>
    NextAttackBonusDamage,

    /// <summary>Rushes to the target at EffectValue meters per second (Charge).</summary>
    ChargeToTarget,

    /// <summary>Heals EffectValue percent of maximum health (Victory Shout).</summary>
    HealPercentOfMaxHealth,
}
