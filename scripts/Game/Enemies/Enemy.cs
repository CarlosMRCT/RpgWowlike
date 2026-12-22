using System;
using Godot;
using RpgWowlike.Core.AI;
using RpgWowlike.Core.Combat;
using RpgWowlike.Core.Life;
using RpgWowlike.Game.Animation;
using RpgWowlike.Game.Combat;
using RpgWowlike.Game.Data;
using RpgWowlike.Game.UI;

namespace RpgWowlike.Game.Enemies;

/// <summary>
/// A hostile unit. The rules live in Core: <see cref="Health"/> for hit points,
/// <see cref="WanderBrain"/> for idling/wandering around its tree, <see cref="AggroBrain"/>
/// for chasing the player and going home, <see cref="AutoAttack"/> for its hits and
/// <see cref="DeathCycle"/> for falling, disappearing and coming back. This node moves the
/// body, drives its <see cref="CharacterAnimator"/> (walk, run, swing, death) and shows the name plate and the selection ring.
/// </summary>
public partial class Enemy : CharacterBody3D
{
    public const string Group = "enemies";

    [Export] public EnemyDefinition Definition { get; set; } = null!;

    /// <summary>Center of the area it wanders in (global position), set by the spawner.</summary>
    [Export] public Vector3 WanderCenter { get; set; }

    [Export] public float WanderMinRadius { get; set; } = 2.5f;

    [Export] public float WanderMaxRadius { get; set; } = 5f;

    /// <summary>If true the enemy stands guard instead of wandering.</summary>
    [Export] public bool IsStationary { get; set; }

    public Health Health { get; private set; } = null!;

    public string DisplayName => Definition.DisplayName;

    public bool IsAlive => !Health.IsDead;

    /// <summary>Fired when this enemy dies (after its health reaches 0).</summary>
    public event Action<Enemy>? Died;

    private WanderBrain _wander = null!;
    private AggroBrain _aggro = null!;
    private AutoAttack _attack = null!;
    private DeathCycle _death = null!;
    private CollisionShape3D _collisionShape = null!;
    private Node3D _selectionRing = null!;
    private Node3D _nameplate = null!;
    private CharacterAnimator _animator = null!;
    private float _gravity;

    /// <summary>Where it appeared, the point it returns to after a chase and respawns at.</summary>
    private Vector3 _spawnPosition;
    private Vector3 _spawnRotation;

    public override void _Ready()
    {
        AddToGroup(Group);

        _collisionShape = GetNode<CollisionShape3D>("CollisionShape3D");
        _selectionRing = GetNode<Node3D>("SelectionRing");
        _animator = GetNode<CharacterAnimator>("AnimationTree");
        var nameplate = GetNode<Label3D>("Nameplate");
        nameplate.Text = Definition.DisplayName;
        _nameplate = nameplate;
        _gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");

        Health = new Health(Definition.MaxHealth);
        Health.Died += OnHealthDied;

        _aggro = new AggroBrain(
            GlobalPosition.ToNumerics(), Definition.AggroRadius, Definition.LeashRadius, Definition.AttackRange);
        _attack = new AutoAttack(Definition.MinDamage, Definition.MaxDamage, Definition.SwingSeconds, new Random());
        _death = new DeathCycle(Definition.CorpseSeconds, Definition.RespawnSeconds);
        _death.CorpseRemoved += OnCorpseRemoved;
        _death.Respawned += OnRespawned;

        // Start facing away from the center (a guard looking outwards from its tree).
        FaceDirection(GlobalPosition - WanderCenter);
        _spawnPosition = GlobalPosition;
        _spawnRotation = Rotation;

        _wander = NewWanderBrain();
        SetTargeted(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (!IsAlive)
        {
            _death.Tick(dt);
            return;
        }

        if (_animator.IsSpawning)
        {
            // Still climbing out of the ground: no moving or fighting yet.
            return;
        }

        PlayerCombat? player = PlayerCombat.Find(GetTree());
        Node3D? playerBody = player != null && player.IsAlive ? player.Body : null;
        AggroDecision decision = _aggro.Update(GlobalPosition.ToNumerics(), playerBody?.GlobalPosition.ToNumerics());

        Vector3 velocity = Velocity;
        velocity.Y = IsOnFloor() ? 0f : velocity.Y - _gravity * dt;
        Vector3 horizontal = Vector3.Zero;

        switch (decision.Action)
        {
            case AggroAction.Wander:
                if (_wander.Update(dt, GlobalPosition.ToNumerics()) is { } wanderPoint)
                {
                    horizontal = DirectionTo(wanderPoint.ToGodot()) * Definition.MoveSpeed;
                }

                break;

            case AggroAction.MoveTo:
                horizontal = DirectionTo(decision.Point.ToGodot()) * Definition.ChaseSpeed;
                break;

            case AggroAction.Attack:
                FaceDirection(decision.Point.ToGodot() - GlobalPosition);
                break;
        }

        if (horizontal != Vector3.Zero)
        {
            FaceDirection(horizontal);
        }

        // The swing timer runs while chasing too, so the first hit lands on arrival.
        bool inRange = decision.Action == AggroAction.Attack;
        if (_aggro.State == AggroState.Chasing && _attack.Tick(dt, inRange) is { } swing && player != null)
        {
            _animator.PlayAttack();
            player.TakeDamage(swing.Damage);
        }

        if (_aggro.IsEvading)
        {
            // Like WoW's evade: heals back to full on the way home.
            Health.Restore();
        }

        velocity.X = horizontal.X;
        velocity.Z = horizontal.Z;
        Velocity = velocity;
        MoveAndSlide();
    }

    /// <summary>
    /// Damage from the player goes through here: it makes the enemy fight back. Returns the
    /// damage applied (0 while it is going home, shown as "Evadiu").
    /// </summary>
    public int TakeDamage(int amount)
    {
        if (_aggro.IsEvading)
        {
            FloatingText.Spawn(this, "Evadiu", Colors.LightGray);
            return 0;
        }

        _aggro.OnAttacked();
        int applied = Health.TakeDamage(amount);
        if (IsAlive)
        {
            _animator.PlayHit();
        }

        return applied;
    }

    /// <summary>Shows or hides the red ring under the enemy's feet.</summary>
    public void SetTargeted(bool targeted)
    {
        _selectionRing.Visible = targeted && IsAlive;
    }

    private WanderBrain NewWanderBrain() => new(
        WanderCenter.ToNumerics(),
        WanderMinRadius,
        WanderMaxRadius,
        Definition.MinIdleSeconds,
        Definition.MaxIdleSeconds,
        Definition.MoveSpeed,
        IsStationary,
        new Random());

    private Vector3 DirectionTo(Vector3 point)
    {
        Vector3 direction = point - GlobalPosition;
        direction.Y = 0f;
        return direction.Normalized();
    }

    private void FaceDirection(Vector3 direction)
    {
        direction.Y = 0f;
        if (direction.LengthSquared() < 0.0001f)
        {
            return;
        }

        // Godot's "forward" is -Z, so this yaw turns -Z towards the direction.
        Rotation = new Vector3(0f, Mathf.Atan2(-direction.X, -direction.Z), 0f);
    }

    private void OnHealthDied()
    {
        Velocity = Vector3.Zero;
        _death.Die();
        _selectionRing.Visible = false;
        _nameplate.Visible = false;
        // Changing physics state from inside a physics callback must be deferred.
        _collisionShape.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);

        _animator.PlayDeath();

        Died?.Invoke(this);
    }

    private void OnCorpseRemoved()
    {
        Visible = false;
    }

    private void OnRespawned()
    {
        GlobalPosition = _spawnPosition;
        Rotation = _spawnRotation;
        Velocity = Vector3.Zero;
        Health.Restore();
        _aggro.Reset();
        _wander = NewWanderBrain();
        _nameplate.Visible = true;
        _animator.PlaySpawn();
        _collisionShape.SetDeferred(CollisionShape3D.PropertyName.Disabled, false);
        Visible = true;
    }
}
