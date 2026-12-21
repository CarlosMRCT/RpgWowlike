using System;
using System.Linq;
using Godot;
using RpgWowlike.Core.Abilities;
using RpgWowlike.Core.Combat;
using RpgWowlike.Game.Data;
using RpgWowlike.Game.Enemies;
using RpgWowlike.Game.Targeting;
using RpgWowlike.Game.UI;

namespace RpgWowlike.Game.Combat;

/// <summary>
/// The player's fighting side, built from a <see cref="ClassDefinition"/>: health, class
/// resource, auto attack and abilities. The rules are Core classes; this node feeds them the
/// game situation (target, distance, time), applies ability effects and talks to the HUD.
/// </summary>
public partial class PlayerCombat : Node
{
    [Export] public ClassDefinition Class { get; set; } = null!;

    [Export] public PlayerTargeting Targeting { get; set; } = null!;

    [Export] public PlayerFrame? PlayerFrame { get; set; }

    [Export] public ActionBar? ActionBar { get; set; }

    [Export] public ErrorMessage? ErrorMessage { get; set; }

    public Health Health { get; private set; } = null!;

    public ResourcePool Resource { get; private set; } = null!;

    public CombatState CombatState { get; private set; } = null!;

    public AbilityBook Abilities { get; private set; } = null!;

    public AutoAttack AutoAttack { get; private set; } = null!;

    private PlayerController _controller = null!;

    public override void _Ready()
    {
        _controller = GetParent<PlayerController>();

        Health = new Health(Class.MaxHealth);
        Resource = new ResourcePool(Class.ToResourceRules());
        CombatState = new CombatState();
        Abilities = new AbilityBook(Class.Abilities.Select(a => a.ToSpec()), Class.GlobalCooldownSeconds);
        AutoAttack = new AutoAttack(Class.MinDamage, Class.MaxDamage, Class.SwingSeconds, new Random());

        PlayerFrame?.Bind(this);
        ActionBar?.Bind(this);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        for (int i = 0; i < Class.Abilities.Count; i++)
        {
            if (@event.IsActionPressed(ActionBar.ActionName(i)))
            {
                TryUseAbility(i);
                GetViewport().SetInputAsHandled();
                return;
            }
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        CombatState.Tick(dt);
        Resource.Tick(dt, CombatState.InCombat);
        Abilities.Tick(dt);

        Enemy? target = Targeting.Current;
        bool inMeleeRange = target != null && target.IsAlive && !_controller.IsCharging
            && DistanceTo(target) <= Class.MeleeRange;

        if (AutoAttack.Tick(dt, inMeleeRange) is { } swing && target != null)
        {
            DealDamage(target, swing);
        }
    }

    /// <summary>Why ability <paramref name="index"/> can or cannot be used right now (also used by the HUD).</summary>
    public AbilityStatus GetStatus(int index) => Abilities.Check(index, BuildContext(index));

    public void TryUseAbility(int index)
    {
        AbilityDefinition ability = Class.Abilities[index];
        AbilityStatus status = Abilities.TryUse(index, BuildContext(index));
        if (status != AbilityStatus.Ready)
        {
            ErrorMessage?.ShowMessage(AbilityStatusText.For(status, Class.ResourceDisplayName));
            return;
        }

        Resource.TrySpend(ability.ResourceCost);
        Resource.Gain(ability.ResourceGain);
        if (ability.RequiresTarget)
        {
            CombatState.MarkHostileAction();
        }

        ApplyEffect(ability);
    }

    /// <summary>Damage from enemies goes through here so it also builds the class resource.</summary>
    public void TakeDamage(int amount)
    {
        int applied = Health.TakeDamage(amount);
        Resource.OnDamageTaken(applied);
        CombatState.MarkHostileAction();
    }

    private void ApplyEffect(AbilityDefinition ability)
    {
        switch (ability.Effect)
        {
            case AbilityEffect.NextAttackBonusDamage:
                AutoAttack.QueueBonus(Mathf.RoundToInt(ability.EffectValue));
                break;

            case AbilityEffect.ChargeToTarget when Targeting.Current != null:
                // Stop a bit inside melee range so the first swing lands right away.
                _controller.StartCharge(Targeting.Current, ability.EffectValue, Class.MeleeRange * 0.6f);
                break;

            case AbilityEffect.HealPercentOfMaxHealth:
                int healed = Health.Heal(Mathf.CeilToInt(Health.Max * ability.EffectValue / 100f));
                FloatingText.Spawn(_controller, $"+{healed}", new Color(0.3f, 1f, 0.3f));
                break;
        }
    }

    private AbilityContext BuildContext(int index)
    {
        Enemy? target = Targeting.Current;
        bool hasTarget = target != null && target.IsAlive;
        AbilityEffect effect = Class.Abilities[index].Effect;
        bool alreadyActive = effect switch
        {
            AbilityEffect.NextAttackBonusDamage => AutoAttack.HasQueuedBonus,
            AbilityEffect.ChargeToTarget => _controller.IsCharging,
            _ => false,
        };

        return new AbilityContext(
            hasTarget,
            hasTarget ? DistanceTo(target!) : 0f,
            Resource.Points,
            alreadyActive);
    }

    private void DealDamage(Enemy target, Swing swing)
    {
        int applied = target.Health.TakeDamage(swing.Damage);
        Resource.OnDamageDealt(applied);
        CombatState.MarkHostileAction();

        // Heroic Strike hits show bigger and in yellow.
        Color color = swing.IsEmpowered ? new Color(1f, 0.85f, 0.2f) : Colors.White;
        FloatingText.Spawn(target, swing.Damage.ToString(), color, swing.IsEmpowered ? 1.5f : 1f);
    }

    /// <summary>Horizontal distance, center to center, like WoW range checks.</summary>
    private float DistanceTo(Node3D other)
    {
        Vector3 offset = other.GlobalPosition - _controller.GlobalPosition;
        offset.Y = 0f;
        return offset.Length();
    }
}
