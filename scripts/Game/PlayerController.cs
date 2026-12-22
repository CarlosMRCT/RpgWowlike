using Godot;

namespace RpgWowlike.Game;

/// <summary>
/// Player movement: WASD relative to the camera's horizontal angle, gravity and jump.
/// The character turns to face the camera direction while moving or while the
/// camera is being rotated, so A/D strafe like WoW with the right mouse button held.
/// During a charge the player's input is ignored and the body rushes to the target.
/// While dead the body does not move at all.
/// </summary>
public partial class PlayerController : CharacterBody3D
{
    [Export] public float MoveSpeed { get; set; } = 7f;
    [Export] public float BackwardSpeedMultiplier { get; set; } = 0.6f;
    [Export] public float JumpVelocity { get; set; } = 5f;
    [Export] public float TurnSpeed { get; set; } = 12f;

    /// <summary>A charge that has not reached its target after this long gives up (stuck on a wall).</summary>
    [Export] public float MaxChargeSeconds { get; set; } = 1.5f;

    public bool IsCharging => _chargeTarget != null;

    /// <summary>Fired when a charge reaches its target (not when it is cut short).</summary>
    public event System.Action? ChargeArrived;

    public bool IsDead { get; private set; }

    private ThirdPersonCamera _camera = null!;
    private float _gravity;
    private Node3D? _chargeTarget;
    private float _chargeSpeed;
    private float _chargeStopDistance;
    private float _chargeElapsed;

    public override void _Ready()
    {
        _camera = GetNode<ThirdPersonCamera>("CameraPivot");
        _gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        if (IsDead)
        {
            return;
        }

        if (IsCharging)
        {
            ProcessCharge(dt);
            return;
        }

        Vector3 velocity = Velocity;

        if (!IsOnFloor())
        {
            velocity.Y -= _gravity * dt;
        }
        else if (Input.IsActionJustPressed("jump"))
        {
            velocity.Y = JumpVelocity;
        }

        // x: left/right, y: forward (negative) / backward (positive).
        Vector2 input = Input.GetVector("move_left", "move_right", "move_forward", "move_backward");

        float yaw = _camera.Yaw;
        var forward = new Vector3(-Mathf.Sin(yaw), 0f, -Mathf.Cos(yaw));
        var right = new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));
        Vector3 direction = right * input.X - forward * input.Y;

        float speed = input.Y > 0f ? MoveSpeed * BackwardSpeedMultiplier : MoveSpeed;
        velocity.X = direction.X * speed;
        velocity.Z = direction.Z * speed;

        Velocity = velocity;
        MoveAndSlide();

        if (_camera.IsRotating || direction != Vector3.Zero)
        {
            float weight = 1f - Mathf.Exp(-TurnSpeed * dt);
            Rotation = new Vector3(0f, Mathf.LerpAngle(Rotation.Y, yaw, weight), 0f);
        }
    }

    /// <summary>Stops all movement until <see cref="Respawn"/>.</summary>
    public void Die()
    {
        IsDead = true;
        StopCharge();
        Velocity = Vector3.Zero;
    }

    /// <summary>Teleports to <paramref name="position"/> facing <paramref name="yaw"/> (camera too) and allows movement again.</summary>
    public void Respawn(Vector3 position, float yaw)
    {
        IsDead = false;
        GlobalPosition = position;
        Velocity = Vector3.Zero;
        Rotation = new Vector3(0f, yaw, 0f);
        _camera.SetYaw(yaw);
    }

    /// <summary>Rushes towards the target until within <paramref name="stopDistance"/> meters.</summary>
    public void StartCharge(Node3D target, float speed, float stopDistance)
    {
        _chargeTarget = target;
        _chargeSpeed = speed;
        _chargeStopDistance = stopDistance;
        _chargeElapsed = 0f;
    }

    private void ProcessCharge(float dt)
    {
        _chargeElapsed += dt;
        Node3D? target = _chargeTarget;
        if (target == null || !IsInstanceValid(target) || target is Enemies.Enemy { IsAlive: false }
            || _chargeElapsed > MaxChargeSeconds)
        {
            StopCharge();
            return;
        }

        Vector3 toTarget = target.GlobalPosition - GlobalPosition;
        toTarget.Y = 0f;
        if (toTarget.Length() <= _chargeStopDistance + 0.01f)
        {
            StopCharge();
            ChargeArrived?.Invoke();
            return;
        }

        Vector3 direction = toTarget.Normalized();
        // Do not overshoot: on the last frame move only what is left.
        float speed = Mathf.Min(_chargeSpeed, (toTarget.Length() - _chargeStopDistance) / dt);
        Velocity = new Vector3(direction.X * speed, Velocity.Y - _gravity * dt, direction.Z * speed);
        Rotation = new Vector3(0f, Mathf.Atan2(-direction.X, -direction.Z), 0f);
        MoveAndSlide();
    }

    private void StopCharge()
    {
        _chargeTarget = null;
        Velocity = new Vector3(0f, Velocity.Y, 0f);
    }
}
