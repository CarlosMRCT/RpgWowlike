using System;
using Godot;
using RpgWowlike.Core.AI;
using RpgWowlike.Core.Combat;
using RpgWowlike.Game.Data;

namespace RpgWowlike.Game.Enemies;

/// <summary>
/// A hostile unit. The rules live in Core: <see cref="Health"/> for hit points and
/// <see cref="WanderBrain"/> for idling/wandering around its spawn point; this node only
/// moves the body, shows the name plate and the selection ring, and hides itself on death.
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

    private WanderBrain _brain = null!;
    private CollisionShape3D _collisionShape = null!;
    private Node3D _selectionRing = null!;
    private float _gravity;

    public override void _Ready()
    {
        AddToGroup(Group);

        _collisionShape = GetNode<CollisionShape3D>("CollisionShape3D");
        _selectionRing = GetNode<Node3D>("SelectionRing");
        GetNode<Label3D>("Nameplate").Text = Definition.DisplayName;
        _gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");

        Health = new Health(Definition.MaxHealth);
        Health.Died += OnHealthDied;

        _brain = new WanderBrain(
            WanderCenter.ToNumerics(),
            WanderMinRadius,
            WanderMaxRadius,
            Definition.MinIdleSeconds,
            Definition.MaxIdleSeconds,
            Definition.MoveSpeed,
            IsStationary,
            new Random());

        // Start facing away from the center (a guard looking outwards from its tree).
        FaceDirection(GlobalPosition - WanderCenter);
        SetTargeted(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!IsAlive)
        {
            return;
        }

        float dt = (float)delta;
        Vector3 velocity = Velocity;
        velocity.Y = IsOnFloor() ? 0f : velocity.Y - _gravity * dt;

        System.Numerics.Vector3? destination = _brain.Update(dt, GlobalPosition.ToNumerics());
        if (destination is { } target)
        {
            Vector3 direction = target.ToGodot() - GlobalPosition;
            direction.Y = 0f;
            direction = direction.Normalized();
            velocity.X = direction.X * Definition.MoveSpeed;
            velocity.Z = direction.Z * Definition.MoveSpeed;
            FaceDirection(direction);
        }
        else
        {
            velocity.X = 0f;
            velocity.Z = 0f;
        }

        Velocity = velocity;
        MoveAndSlide();
    }

    /// <summary>Shows or hides the red ring under the enemy's feet.</summary>
    public void SetTargeted(bool targeted)
    {
        _selectionRing.Visible = targeted;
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
        Visible = false;
        // Changing physics state from inside a physics callback must be deferred.
        _collisionShape.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);
        Died?.Invoke(this);
    }
}
