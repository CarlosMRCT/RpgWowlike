using Godot;

namespace RpgWowlike.Game;

/// <summary>
/// Player movement: WASD relative to the camera's horizontal angle, gravity and jump.
/// The character turns to face the camera direction while moving or while the
/// camera is being rotated, so A/D strafe like WoW with the right mouse button held.
/// </summary>
public partial class PlayerController : CharacterBody3D
{
    [Export] public float MoveSpeed { get; set; } = 7f;
    [Export] public float BackwardSpeedMultiplier { get; set; } = 0.6f;
    [Export] public float JumpVelocity { get; set; } = 5f;
    [Export] public float TurnSpeed { get; set; } = 12f;

    private ThirdPersonCamera _camera = null!;
    private float _gravity;

    public override void _Ready()
    {
        _camera = GetNode<ThirdPersonCamera>("CameraPivot");
        _gravity = (float)ProjectSettings.GetSetting("physics/3d/default_gravity");
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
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
}
