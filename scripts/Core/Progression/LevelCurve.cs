using System;

namespace RpgWowlike.Core.Progression;

/// <summary>
/// How much experience each level costs and where leveling stops. Going from level 1 to 2
/// costs <see cref="FirstLevelXp"/>; every next level costs <see cref="XpIncreasePerLevel"/>
/// more than the previous one (100, 150, 200...).
/// </summary>
public sealed record LevelCurve
{
    public int MaxLevel { get; init; } = 5;

    public int FirstLevelXp { get; init; } = 100;

    public int XpIncreasePerLevel { get; init; } = 50;

    /// <summary>Experience needed to go from <paramref name="level"/> to the next one (0 at the max level).</summary>
    public int XpToNextLevel(int level)
    {
        if (level < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, "Levels start at 1.");
        }

        return level >= MaxLevel ? 0 : FirstLevelXp + (level - 1) * XpIncreasePerLevel;
    }

    /// <summary>
    /// A stat that grows by a fixed amount per level above 1, like max health:
    /// level 1 has <paramref name="baseValue"/>, level 3 has base + 2 × per level.
    /// </summary>
    public static int Scale(int baseValue, int perLevel, int level) => baseValue + perLevel * (Math.Max(level, 1) - 1);
}
