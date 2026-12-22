using System;
using System.Collections.Generic;
using System.Linq;

namespace RpgWowlike.Core.Abilities;

/// <summary>
/// The abilities of one unit with their cooldowns and the shared global cooldown.
/// <see cref="Check"/> says whether an ability can be used; <see cref="TryUse"/> also starts
/// its cooldowns. Paying the resource is left to the caller (see ResourcePool.TrySpend) so
/// this class works for any resource.
/// </summary>
public sealed class AbilityBook
{
    public const float DefaultGlobalCooldownSeconds = 1.5f;

    private readonly Cooldown[] _cooldowns;
    private readonly Cooldown _globalCooldown = new();

    public AbilityBook(IEnumerable<AbilitySpec> abilities, float globalCooldownSeconds = DefaultGlobalCooldownSeconds)
    {
        Abilities = abilities.ToArray();
        _cooldowns = Abilities.Select(_ => new Cooldown()).ToArray();
        GlobalCooldownSeconds = globalCooldownSeconds;
    }

    public IReadOnlyList<AbilitySpec> Abilities { get; }

    public float GlobalCooldownSeconds { get; }

    public Cooldown GlobalCooldown => _globalCooldown;

    public Cooldown CooldownOf(int index) => _cooldowns[index];

    public AbilityStatus Check(int index, AbilityContext context)
    {
        AbilitySpec spec = Abilities[index];

        if (context.Level < spec.RequiredLevel)
        {
            return AbilityStatus.NotLearned;
        }

        if (!_cooldowns[index].IsReady)
        {
            return AbilityStatus.OnCooldown;
        }

        if (spec.TriggersGlobalCooldown && !_globalCooldown.IsReady)
        {
            return AbilityStatus.OnGlobalCooldown;
        }

        if (context.IsAlreadyActive)
        {
            return AbilityStatus.AlreadyActive;
        }

        if (spec.RequiresTarget)
        {
            if (!context.HasTarget)
            {
                return AbilityStatus.NoTarget;
            }

            if (context.DistanceToTarget < spec.MinRange)
            {
                return AbilityStatus.TooClose;
            }

            if (context.DistanceToTarget > spec.MaxRange)
            {
                return AbilityStatus.OutOfRange;
            }
        }

        if (context.AvailableResource < spec.ResourceCost)
        {
            return AbilityStatus.NotEnoughResource;
        }

        return AbilityStatus.Ready;
    }

    /// <summary>Checks the ability and, when ready, starts its own and the global cooldown.</summary>
    public AbilityStatus TryUse(int index, AbilityContext context)
    {
        AbilityStatus status = Check(index, context);
        if (status != AbilityStatus.Ready)
        {
            return status;
        }

        AbilitySpec spec = Abilities[index];
        if (spec.CooldownSeconds > 0f)
        {
            _cooldowns[index].Start(spec.CooldownSeconds);
        }

        if (spec.TriggersGlobalCooldown)
        {
            _globalCooldown.Start(GlobalCooldownSeconds);
        }

        return AbilityStatus.Ready;
    }

    /// <summary>
    /// The cooldown to draw on the ability's button: its own cooldown or the global one,
    /// whichever ends later.
    /// </summary>
    public Cooldown VisibleCooldown(int index)
    {
        Cooldown own = _cooldowns[index];
        if (!Abilities[index].TriggersGlobalCooldown)
        {
            return own;
        }

        return _globalCooldown.Remaining > own.Remaining ? _globalCooldown : own;
    }

    public void Tick(float deltaSeconds)
    {
        _globalCooldown.Tick(deltaSeconds);
        foreach (Cooldown cooldown in _cooldowns)
        {
            cooldown.Tick(deltaSeconds);
        }
    }
}
