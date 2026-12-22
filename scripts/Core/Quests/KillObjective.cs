using System;

namespace RpgWowlike.Core.Quests;

/// <summary>"Kill <see cref="Required"/> enemies of type <see cref="EnemyType"/>": a counter that stops at the goal.</summary>
public sealed class KillObjective
{
    public KillObjective(string enemyType, int required)
    {
        if (string.IsNullOrWhiteSpace(enemyType))
        {
            throw new ArgumentException("Enemy type is required.", nameof(enemyType));
        }

        if (required < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(required), "At least one kill is required.");
        }

        EnemyType = enemyType;
        Required = required;
    }

    /// <summary>Id of the enemy kind that counts (for example "skeleton").</summary>
    public string EnemyType { get; }

    public int Required { get; }

    public int Count { get; private set; }

    public bool IsComplete => Count >= Required;

    /// <summary>Counts the kill if it is the right type and the goal is not reached yet. Returns true if it counted.</summary>
    public bool RegisterKill(string enemyType)
    {
        if (IsComplete || !string.Equals(enemyType, EnemyType, StringComparison.Ordinal))
        {
            return false;
        }

        Count++;
        return true;
    }

    /// <summary>Sets the kill count when loading a save (kept between 0 and <see cref="Required"/>).</summary>
    public void Restore(int count) => Count = Math.Clamp(count, 0, Required);
}
