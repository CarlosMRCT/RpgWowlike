using System;
using System.Linq;
using Godot;
using RpgWowlike.Core.Targeting;
using RpgWowlike.Game.Enemies;
using RpgWowlike.Game.UI;

namespace RpgWowlike.Game.Targeting;

/// <summary>
/// Keeps the player's current target. Left click on an enemy selects it (click on anything
/// else clears it), Tab cycles nearest-first through living enemies in range and Esc clears
/// the target. A dead target is cleared automatically.
/// </summary>
public partial class PlayerTargeting : Node
{
    [Export] public float TabRange { get; set; } = 40f;

    [Export] public float ClickRayLength { get; set; } = 200f;

    /// <summary>What a mouse click can hit: world (blocks the click) and enemy.</summary>
    [Export(PropertyHint.Layers3DPhysics)] public uint ClickMask { get; set; } = 1 | 8;

    [Export] public TargetFrame? TargetFrame { get; set; }

    public Enemy? Current { get; private set; }

    /// <summary>Fired with the new target (null when cleared). Combat will listen to this.</summary>
    public event Action<Enemy?>? TargetChanged;

    private Node3D _player = null!;
    private Camera3D _camera = null!;

    public override void _Ready()
    {
        _player = GetParent<Node3D>();
        _camera = GetNode<Camera3D>("../CameraPivot/SpringArm3D/Camera3D");
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouse && @event.IsActionPressed("select_target"))
        {
            SetTarget(EnemyUnderMouse(mouse.Position));
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("target_next"))
        {
            TargetNext();
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("cancel") && Current != null)
        {
            // Esc clears the target first; with no target it is left for the menu.
            SetTarget(null);
            GetViewport().SetInputAsHandled();
        }
    }

    public void TargetNext()
    {
        var livingEnemies = GetTree().GetNodesInGroup(Enemy.Group).OfType<Enemy>().Where(e => e.IsAlive);
        Enemy? next = TargetCycler.Next(
            livingEnemies,
            enemy => enemy.GlobalPosition.ToNumerics(),
            _player.GlobalPosition.ToNumerics(),
            Current,
            TabRange);

        // Nobody in range: keep whatever is selected, like WoW.
        if (next != null)
        {
            SetTarget(next);
        }
    }

    public void SetTarget(Enemy? target)
    {
        if (target == Current)
        {
            return;
        }

        if (Current != null)
        {
            Current.SetTargeted(false);
            Current.Died -= OnTargetDied;
        }

        Current = target;

        if (Current != null)
        {
            Current.SetTargeted(true);
            Current.Died += OnTargetDied;
        }

        TargetFrame?.ShowTarget(Current);
        TargetChanged?.Invoke(Current);
    }

    private Enemy? EnemyUnderMouse(Vector2 screenPosition)
    {
        Vector3 from = _camera.ProjectRayOrigin(screenPosition);
        Vector3 to = from + _camera.ProjectRayNormal(screenPosition) * ClickRayLength;
        var query = PhysicsRayQueryParameters3D.Create(from, to, ClickMask);
        var hit = _player.GetWorld3D().DirectSpaceState.IntersectRay(query);

        if (hit.Count > 0 && hit["collider"].AsGodotObject() is Enemy enemy && enemy.IsAlive)
        {
            return enemy;
        }

        return null;
    }

    private void OnTargetDied(Enemy enemy)
    {
        if (enemy == Current)
        {
            SetTarget(null);
        }
    }
}
