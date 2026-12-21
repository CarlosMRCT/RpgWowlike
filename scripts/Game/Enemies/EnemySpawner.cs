using System;
using System.Collections.Generic;
using Godot;
using RpgWowlike.Core.AI;

namespace RpgWowlike.Game.Enemies;

/// <summary>
/// Place one next to each tree: when the level starts it creates <see cref="Count"/> enemies
/// in a ring around itself. The first <see cref="StationaryCount"/> stand guard, the rest wander.
/// </summary>
public partial class EnemySpawner : Node3D
{
    [Export] public PackedScene EnemyScene { get; set; } = null!;

    [Export(PropertyHint.Range, "0,10")] public int Count { get; set; } = 3;

    [Export(PropertyHint.Range, "0,10")] public int StationaryCount { get; set; } = 1;

    /// <summary>Keep clear of the tree trunk and crown.</summary>
    [Export] public float MinRadius { get; set; } = 2.5f;

    [Export] public float MaxRadius { get; set; } = 5f;

    public override void _Ready()
    {
        IReadOnlyList<System.Numerics.Vector3> offsets = RingPlacement.Around(
            System.Numerics.Vector3.Zero, Count, MinRadius, MaxRadius, Random.Shared);

        for (int i = 0; i < offsets.Count; i++)
        {
            var enemy = EnemyScene.Instantiate<Enemy>();
            enemy.Name = $"Enemy{i + 1}";
            enemy.Position = offsets[i].ToGodot() + Vector3.Up * 0.1f;
            enemy.WanderCenter = GlobalPosition;
            enemy.WanderMinRadius = MinRadius;
            enemy.WanderMaxRadius = MaxRadius;
            enemy.IsStationary = i < StationaryCount;
            AddChild(enemy);
        }
    }
}
