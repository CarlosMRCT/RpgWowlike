using Godot;

namespace RpgWowlike.Game.Data;

/// <summary>
/// Data for one kind of enemy, saved as a .tres Resource (see resources/enemies/).
/// A new enemy type is a new .tres file, no code change needed.
/// </summary>
[GlobalClass]
public partial class EnemyDefinition : Resource
{
    /// <summary>Stable id of this enemy kind, used by quest objectives ("kill 5 skeleton").</summary>
    [Export] public string TypeId { get; set; } = "enemy";

    /// <summary>Name shown above the enemy and in the target frame.</summary>
    [Export] public string DisplayName { get; set; } = "Inimigo";

    [Export(PropertyHint.Range, "1,10000")] public int MaxHealth { get; set; } = 50;

    /// <summary>Walking speed while wandering, in meters per second.</summary>
    [Export(PropertyHint.Range, "0.1,20,0.1")] public float MoveSpeed { get; set; } = 1.5f;

    [Export(PropertyHint.Range, "0,30,0.1")] public float MinIdleSeconds { get; set; } = 2f;

    [Export(PropertyHint.Range, "0,30,0.1")] public float MaxIdleSeconds { get; set; } = 5f;

    /// <summary>The player is noticed (and chased) when closer than this, in meters.</summary>
    [ExportGroup("Combat")]
    [Export(PropertyHint.Range, "0,50,0.5")] public float AggroRadius { get; set; } = 6f;

    /// <summary>Gives up the chase and goes home when this far from its spawn point.</summary>
    [Export(PropertyHint.Range, "1,100,0.5")] public float LeashRadius { get; set; } = 25f;

    /// <summary>Running speed while chasing or going home, in meters per second.</summary>
    [Export(PropertyHint.Range, "0.1,20,0.1")] public float ChaseSpeed { get; set; } = 4.5f;

    [Export(PropertyHint.Range, "0.5,10,0.1")] public float AttackRange { get; set; } = 2f;

    [Export(PropertyHint.Range, "0,1000")] public int MinDamage { get; set; } = 6;

    [Export(PropertyHint.Range, "0,1000")] public int MaxDamage { get; set; } = 10;

    [Export(PropertyHint.Range, "0.1,10,0.1")] public float SwingSeconds { get; set; } = 2f;

    /// <summary>Experience the player gets for killing one.</summary>
    [Export(PropertyHint.Range, "0,10000")] public int ExperienceReward { get; set; } = 20;

    /// <summary>How long the body lies on the ground before disappearing.</summary>
    [ExportGroup("Death")]
    [Export(PropertyHint.Range, "0,30,0.1")] public float CorpseSeconds { get; set; } = 2f;

    /// <summary>Seconds from death until it comes back at its spawn point with full health.</summary>
    [Export(PropertyHint.Range, "0,300,0.5")] public float RespawnSeconds { get; set; } = 20f;
}
