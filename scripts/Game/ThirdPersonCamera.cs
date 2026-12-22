using Godot;

namespace RpgWowlike.Game;

/// <summary>
/// WoW-style third person camera. Lives on a Node3D pivot (top level, so it does not
/// inherit the player's rotation) that follows the target. Holding the camera_rotate
/// action (right mouse button) orbits the camera; the mouse wheel zooms. The child
/// SpringArm3D pulls the camera in front of walls so it never clips through them.
/// </summary>
public partial class ThirdPersonCamera : Node3D
{
    [Export] public Node3D? Target { get; set; }
    [Export] public float PivotHeight { get; set; } = 1.6f;
    [Export] public float MouseSensitivity { get; set; } = 0.005f;
    [Export] public float MinPitchDegrees { get; set; } = -75f;
    [Export] public float MaxPitchDegrees { get; set; } = 30f;
    [Export] public float MinZoom { get; set; } = 2f;
    [Export] public float MaxZoom { get; set; } = 15f;
    [Export] public float ZoomStep { get; set; } = 1f;
    [Export] public float ZoomSmoothing { get; set; } = 10f;

    /// <summary>True while the player holds the rotate button.</summary>
    public bool IsRotating { get; private set; }

    /// <summary>Horizontal camera angle in radians. Player movement is relative to it.</summary>
    public float Yaw { get; private set; }

    private SpringArm3D _springArm = null!;
    private float _pitch;
    private float _targetZoom;
    private Vector2 _mousePositionBeforeCapture;

    public override void _Ready()
    {
        _springArm = GetNode<SpringArm3D>("SpringArm3D");
        _targetZoom = _springArm.SpringLength;
        Yaw = Rotation.Y;
        _pitch = Rotation.X;
        FollowTarget();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("camera_rotate"))
        {
            StartRotating();
        }
        else if (@event.IsActionReleased("camera_rotate"))
        {
            StopRotating();
        }
        else if (@event is InputEventMouseMotion motion && IsRotating)
        {
            Yaw -= motion.Relative.X * MouseSensitivity;
            _pitch -= motion.Relative.Y * MouseSensitivity;
            _pitch = Mathf.Clamp(_pitch, Mathf.DegToRad(MinPitchDegrees), Mathf.DegToRad(MaxPitchDegrees));
            Rotation = new Vector3(_pitch, Yaw, 0f);
        }
        else if (@event.IsActionPressed("camera_zoom_in"))
        {
            _targetZoom = Mathf.Max(MinZoom, _targetZoom - ZoomStep);
        }
        else if (@event.IsActionPressed("camera_zoom_out"))
        {
            _targetZoom = Mathf.Min(MaxZoom, _targetZoom + ZoomStep);
        }
    }

    /// <summary>Turns the camera to a horizontal angle (used on respawn), keeping pitch and zoom.</summary>
    public void SetYaw(float yaw)
    {
        Yaw = yaw;
        Rotation = new Vector3(_pitch, Yaw, 0f);
        FollowTarget();
    }

    public override void _Notification(int what)
    {
        // Alt+Tab or the pause menu opening while rotating: give the cursor back.
        if (what == NotificationWMWindowFocusOut || what == NotificationPaused)
        {
            StopRotating();
        }
    }

    public override void _Process(double delta)
    {
        float weight = 1f - Mathf.Exp(-ZoomSmoothing * (float)delta);
        _springArm.SpringLength = Mathf.Lerp(_springArm.SpringLength, _targetZoom, weight);
    }

    public override void _PhysicsProcess(double delta)
    {
        // The player (parent) runs its physics step first, so we follow its new position.
        FollowTarget();
    }

    private void FollowTarget()
    {
        if (Target != null)
        {
            GlobalPosition = Target.GlobalPosition + Vector3.Up * PivotHeight;
        }
    }

    private void StartRotating()
    {
        if (IsRotating)
        {
            return;
        }

        IsRotating = true;
        _mousePositionBeforeCapture = GetViewport().GetMousePosition();
        Input.MouseMode = Input.MouseModeEnum.Captured;
    }

    private void StopRotating()
    {
        if (!IsRotating)
        {
            return;
        }

        IsRotating = false;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        // Like WoW, the cursor reappears where it was when the button was pressed.
        Input.WarpMouse(_mousePositionBeforeCapture);
    }
}
