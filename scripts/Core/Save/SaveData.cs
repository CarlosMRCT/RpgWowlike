using System;
using System.Collections.Generic;
using RpgWowlike.Core.Quests;

namespace RpgWowlike.Core.Save;

/// <summary>
/// Everything that is kept between sessions, as plain data written to a JSON file.
/// Enemies are not saved: they respawn anyway. To keep old saves working when new
/// features arrive (XP, inventory...), add new properties with a sensible default:
/// a save that lacks them loads with that default, and fields this version does not
/// know are ignored. Bump <see cref="CurrentVersion"/> only when an existing field
/// changes meaning, and convert old saves in <see cref="SaveSerializer"/>.
/// </summary>
public sealed class SaveData
{
    /// <summary>Format version written by this build of the game.</summary>
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;

    /// <summary>When the save was made (UTC), shown on the title screen.</summary>
    public DateTime SavedAtUtc { get; set; }

    public PlayerSave Player { get; set; } = new();

    /// <summary>Every quest the player has touched (accepted or turned in).</summary>
    public List<QuestSave> Quests { get; set; } = new();
}

/// <summary>Where the player stands and how they are doing.</summary>
public sealed class PlayerSave
{
    public float X { get; set; }

    public float Y { get; set; }

    public float Z { get; set; }

    /// <summary>Horizontal facing, in radians.</summary>
    public float Yaw { get; set; }

    public int Health { get; set; }

    /// <summary>Fury, mana or energy (one value, the rules depend on the class).</summary>
    public float Resource { get; set; }

    /// <summary>Hero level. Saves made before leveling existed load at level 1.</summary>
    public int Level { get; set; } = 1;

    /// <summary>Experience inside the current level (0 in older saves).</summary>
    public int Experience { get; set; }
}

/// <summary>One quest's progress, matched to the quest by <see cref="Id"/>.</summary>
public sealed class QuestSave
{
    public string Id { get; set; } = "";

    public QuestState State { get; set; }

    public int Kills { get; set; }
}
