using System;

namespace RpgWowlike.Core.Progression;

/// <summary>
/// The hero's level and the experience gathered towards the next one. <see cref="Gain"/> can
/// pass several levels at once; experience past the max level is dropped.
/// </summary>
public sealed class Experience
{
    public Experience(LevelCurve curve)
    {
        Curve = curve ?? throw new ArgumentNullException(nameof(curve));
        if (curve.MaxLevel < 1)
        {
            throw new ArgumentException("Max level must be at least 1.", nameof(curve));
        }
    }

    public LevelCurve Curve { get; }

    public int Level { get; private set; } = 1;

    /// <summary>Experience inside the current level (back to 0 on each level up).</summary>
    public int Xp { get; private set; }

    /// <summary>Experience the current level needs in total (0 at the max level).</summary>
    public int XpToNextLevel => Curve.XpToNextLevel(Level);

    public bool IsMaxLevel => Level >= Curve.MaxLevel;

    /// <summary>Fired whenever the level or the experience changes (the XP bar listens).</summary>
    public event Action? Changed;

    /// <summary>Fired once per level gained, with the new level.</summary>
    public event Action<int>? LeveledUp;

    /// <summary>Adds experience and returns how many levels were gained (usually 0 or 1).</summary>
    public int Gain(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Experience cannot be negative.");
        }

        if (amount == 0 || IsMaxLevel)
        {
            return 0;
        }

        int levelsGained = 0;
        Xp += amount;
        while (!IsMaxLevel && Xp >= XpToNextLevel)
        {
            Xp -= XpToNextLevel;
            Level++;
            levelsGained++;
        }

        if (IsMaxLevel)
        {
            Xp = 0;
        }

        Changed?.Invoke();
        for (int level = Level - levelsGained + 1; level <= Level; level++)
        {
            LeveledUp?.Invoke(level);
        }

        return levelsGained;
    }

    /// <summary>
    /// Puts back a level and experience from a save, kept within the curve (level 1 to max,
    /// experience below what the level needs), so a hand-edited save cannot break it.
    /// Does not fire <see cref="LeveledUp"/>.
    /// </summary>
    public void Restore(int level, int xp)
    {
        Level = Math.Clamp(level, 1, Curve.MaxLevel);
        Xp = IsMaxLevel ? 0 : Math.Clamp(xp, 0, XpToNextLevel - 1);
        Changed?.Invoke();
    }
}
