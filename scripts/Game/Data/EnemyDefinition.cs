using Godot;

namespace RpgWowlike.Game.Data;

/// <summary>
/// Data for one kind of enemy, saved as a .tres Resource (see resources/enemies/).
/// A new enemy type is a new .tres file, no code change needed.
/// </summary>
[GlobalClass]
public partial class EnemyDefinition : Resource
{
    /// <summary>Name shown above the enemy and in the target frame.</summary>
    [Export] public string DisplayName { get; set; } = "Inimigo";

    [Export(PropertyHint.Range, "1,10000")] public int MaxHealth { get; set; } = 50;

    /// <summary>Walking speed while wandering, in meters per second.</summary>
    [Export(PropertyHint.Range, "0.1,20,0.1")] public float MoveSpeed { get; set; } = 1.5f;

    [Export(PropertyHint.Range, "0,30,0.1")] public float MinIdleSeconds { get; set; } = 2f;

    [Export(PropertyHint.Range, "0,30,0.1")] public float MaxIdleSeconds { get; set; } = 5f;
}
