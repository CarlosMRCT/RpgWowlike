using System;
using System.Linq;
using Godot;
using RpgWowlike.Core.Abilities;
using RpgWowlike.Core.Combat;
using RpgWowlike.Core.Life;
using RpgWowlike.Core.Progression;
using RpgWowlike.Game.Animation;
using RpgWowlike.Game.Data;
using RpgWowlike.Game.Enemies;
using RpgWowlike.Game.Targeting;
using RpgWowlike.Game.UI;

namespace RpgWowlike.Game.Combat;

/// <summary>
/// The player's fighting side, built from a <see cref="ClassDefinition"/>: health, class
/// resource, auto attack and abilities. The rules are Core classes; this node feeds them the
/// game situation (target, distance, time), applies ability effects and talks to the HUD.
/// On death it shows the death screen and, after <see cref="DeathScreenSeconds"/>, brings the
/// player back at <see cref="RespawnPoint"/> with full health and the resource reset.
/// Kills and quests give experience; each level raises max health and auto attack damage and
/// can unlock abilities (see AbilityDefinition.RequiredLevel).
/// </summary>
public partial class PlayerCombat : Node
{
    /// <summary>Group used by enemies to find the player (a Godot group is a tag for looking nodes up).</summary>
    public const string Group = "player";

    [Export] public ClassDefinition Class { get; set; } = null!;

    [Export] public PlayerTargeting Targeting { get; set; } = null!;

    [Export] public PlayerFrame? PlayerFrame { get; set; }

    [Export] public ActionBar? ActionBar { get; set; }

    [Export] public ErrorMessage? ErrorMessage { get; set; }

    /// <summary>Yellow text in the middle of the screen, used for "Nível 2!" and new abilities.</summary>
    [Export] public ErrorMessage? Announcer { get; set; }

    [Export] public DeathScreen? DeathScreen { get; set; }

    /// <summary>Where the player comes back after dying (the house door). Facing is taken from its rotation.</summary>
    [Export] public Node3D? RespawnPoint { get; set; }

    [Export(PropertyHint.Range, "0,30,0.1")] public float DeathScreenSeconds { get; set; } = 3f;

    /// <summary>Plays the swing, ability, hit and death animations of the player's model.</summary>
    [Export] public CharacterAnimator? Animator { get; set; }

    public Health Health { get; private set; } = null!;

    public ResourcePool Resource { get; private set; } = null!;

    public CombatState CombatState { get; private set; } = null!;

    public AbilityBook Abilities { get; private set; } = null!;

    public AutoAttack AutoAttack { get; private set; } = null!;

    public Experience Experience { get; private set; } = null!;

    public bool IsAlive => !Health.IsDead;

    /// <summary>Fired when the player's damage kills an enemy (quests count these).</summary>
    public event Action<Enemy>? KilledEnemy;

    /// <summary>The player's body in the world.</summary>
    public Node3D Body => _controller;

    private PlayerController _controller = null!;
    private DeathCycle _death = null!;

    // Animations waiting for their moment: the empowered swing and the end of a charge.
    private string _empoweredSwingAnimation = "";
    private string _chargeArrivalAnimation = "";

    /// <summary>The player in the scene tree, or null if there is none.</summary>
    public static PlayerCombat? Find(SceneTree tree) => tree.GetFirstNodeInGroup(Group) as PlayerCombat;

    public override void _Ready()
    {
        AddToGroup(Group);
        _controller = GetParent<PlayerController>();
        _controller.ChargeArrived += OnChargeArrived;

        Health = new Health(Class.MaxHealth);
        Resource = new ResourcePool(Class.ToResourceRules());
        CombatState = new CombatState();
        Abilities = new AbilityBook(Class.Abilities.Select(a => a.ToSpec()), Class.GlobalCooldownSeconds);
        AutoAttack = new AutoAttack(Class.MinDamage, Class.MaxDamage, Class.SwingSeconds, new Random());
        Health.Died += OnDied;
        Experience = new Experience(Class.ToLevelCurve());
        Experience.LeveledUp += OnLeveledUp;

        // The player's body never lies around: the death screen covers the whole wait.
        _death = new DeathCycle(DeathScreenSeconds, DeathScreenSeconds);
        _death.Respawned += OnRespawned;

        PlayerFrame?.Bind(this);
        ActionBar?.Bind(this);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!IsAlive)
        {
            return;
        }

        for (int i = 0; i < Class.Abilities.Count; i++)
        {
            string action = ActionBar.ActionName(i);
            if (InputMap.HasAction(action) && @event.IsActionPressed(action))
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
        if (!IsAlive)
        {
            _death.Tick(dt);
            return;
        }

        CombatState.Tick(dt);
        Resource.Tick(dt, CombatState.InCombat);
        Abilities.Tick(dt);

        Enemy? target = Targeting.Current;
        bool inMeleeRange = target != null && target.IsAlive && !_controller.IsCharging
            && DistanceTo(target) <= Class.MeleeRange;

        if (AutoAttack.Tick(dt, inMeleeRange) is { } swing && target != null)
        {
            if (!swing.IsEmpowered || Animator?.PlayAction(_empoweredSwingAnimation) != true)
            {
                Animator?.PlayAttack();
            }

            // Heroic Strike hits show bigger and in yellow.
            Color color = swing.IsEmpowered ? new Color(1f, 0.85f, 0.2f) : Colors.White;
            DamageEnemy(target, swing.Damage, color, swing.IsEmpowered ? 1.5f : 1f);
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
        if (ability.RequiresTarget || ability.Effect == AbilityEffect.AreaDamage)
        {
            CombatState.MarkHostileAction();
        }

        ApplyEffect(ability);
    }

    /// <summary>Damage from enemies goes through here so it also builds the class resource.</summary>
    public void TakeDamage(int amount)
    {
        if (!IsAlive)
        {
            return;
        }

        int applied = Health.TakeDamage(amount);
        if (Health.IsDead)
        {
            // Dying does not build fury (it is reset on respawn anyway).
            return;
        }

        Resource.OnDamageTaken(applied);
        CombatState.MarkHostileAction();
        Animator?.PlayHit();
        FloatingText.Spawn(_controller, applied.ToString(), new Color(1f, 0.25f, 0.2f), 0.8f);
    }

    private void ApplyEffect(AbilityDefinition ability)
    {
        switch (ability.Effect)
        {
            case AbilityEffect.NextAttackBonusDamage:
                AutoAttack.QueueBonus(Mathf.RoundToInt(ability.EffectValue));
                _empoweredSwingAnimation = ability.Animation;
                break;

            case AbilityEffect.ChargeToTarget when Targeting.Current != null:
                _chargeArrivalAnimation = ability.Animation;
                // Stop a bit inside melee range so the first swing lands right away.
                _controller.StartCharge(Targeting.Current, ability.EffectValue, Class.MeleeRange * 0.6f);
                break;

            case AbilityEffect.HealPercentOfMaxHealth:
                Animator?.PlayAction(ability.Animation);
                int healed = Health.Heal(Mathf.CeilToInt(Health.Max * ability.EffectValue / 100f));
                FloatingText.Spawn(_controller, $"+{healed}", new Color(0.3f, 1f, 0.3f));
                break;

            case AbilityEffect.DirectDamage when Targeting.Current is { IsAlive: true } target:
                Animator?.PlayAction(ability.Animation);
                DamageEnemy(target, Mathf.RoundToInt(ability.EffectValue), new Color(1f, 0.85f, 0.2f), 1.4f);
                break;

            case AbilityEffect.AreaDamage:
                Animator?.PlayAction(ability.Animation);
                int damage = Mathf.RoundToInt(ability.EffectValue);
                foreach (Enemy enemy in GetTree().GetNodesInGroup(Enemy.Group).OfType<Enemy>().ToList())
                {
                    if (enemy.IsAlive && DistanceTo(enemy) <= ability.MaxRange)
                    {
                        DamageEnemy(enemy, damage, new Color(0.6f, 0.8f, 1f), 1.2f);
                    }
                }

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
            alreadyActive,
            Experience.Level);
    }

    /// <summary>Every hit the player lands goes through here: fury, floating number, kill and experience.</summary>
    private void DamageEnemy(Enemy target, int damage, Color color, float scale)
    {
        int applied = target.TakeDamage(damage);
        CombatState.MarkHostileAction();
        if (applied == 0)
        {
            // The enemy is evading (going home): it shows "Evadiu" by itself.
            return;
        }

        Resource.OnDamageDealt(applied);
        FloatingText.Spawn(target, damage.ToString(), color, scale);
        if (!target.IsAlive)
        {
            KilledEnemy?.Invoke(target);
            GainExperience(target.Definition.ExperienceReward);
        }
    }

    /// <summary>Adds experience (kills, quests) and shows "+20 XP" above the player.</summary>
    public void GainExperience(int amount)
    {
        if (amount <= 0 || Experience.IsMaxLevel)
        {
            return;
        }

        FloatingText.Spawn(_controller, $"+{amount} XP", new Color(0.75f, 0.5f, 1f), 0.9f);
        Experience.Gain(amount);
    }

    private void OnLeveledUp(int level)
    {
        ApplyLevelStats();
        Health.Restore();
        FloatingText.Spawn(_controller, $"Nível {level}!", new Color(1f, 0.85f, 0.2f), 1.8f);

        string message = $"Você alcançou o nível {level}!";
        foreach (AbilityDefinition ability in Class.Abilities.Where(a => a.RequiredLevel == level))
        {
            message += $"\nNova habilidade: {ability.DisplayName}";
        }

        Announcer?.ShowMessage(message);
    }

    /// <summary>Max health and auto attack damage for the current level.</summary>
    private void ApplyLevelStats()
    {
        int level = Experience.Level;
        Health.SetMax(LevelCurve.Scale(Class.MaxHealth, Class.HealthPerLevel, level));
        AutoAttack.SetDamage(
            LevelCurve.Scale(Class.MinDamage, Class.DamagePerLevel, level),
            LevelCurve.Scale(Class.MaxDamage, Class.DamagePerLevel, level));
    }

    private void OnChargeArrived()
    {
        Animator?.PlayAction(_chargeArrivalAnimation);
    }

    private void OnDied()
    {
        _death.Die();
        _controller.Die();
        Animator?.PlayDeath();
        Targeting.SetTarget(null);
        AutoAttack.QueueBonus(0);
        DeathScreen?.ShowDeath();
    }

    /// <summary>Puts the player where a save left them, with that level, health and resource.</summary>
    public void LoadState(Vector3 position, float yaw, int level, int experience, int health, float resource)
    {
        _controller.Respawn(position, yaw);
        Experience.Restore(level, experience);
        ApplyLevelStats();
        Health.SetCurrent(health);
        Resource.SetCurrent(resource);
        CombatState.Reset();
    }

    private void OnRespawned()
    {
        Node3D? point = RespawnPoint;
        Vector3 position = point?.GlobalPosition ?? _controller.GlobalPosition;
        float yaw = point?.GlobalRotation.Y ?? _controller.Rotation.Y;

        Health.Restore();
        Resource.Reset();
        CombatState.Reset();
        _controller.Respawn(position, yaw);
        Animator?.Revive();
        DeathScreen?.HideDeath();
    }

    /// <summary>Horizontal distance, center to center, like WoW range checks.</summary>
    private float DistanceTo(Node3D other)
    {
        Vector3 offset = other.GlobalPosition - _controller.GlobalPosition;
        offset.Y = 0f;
        return offset.Length();
    }
}
