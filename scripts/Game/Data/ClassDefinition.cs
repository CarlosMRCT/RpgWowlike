using Godot;
using RpgWowlike.Core.Combat;
using RpgWowlike.Core.Progression;

namespace RpgWowlike.Game.Data;

/// <summary>
/// Data for one playable class, saved as a .tres Resource (see resources/classes/): health,
/// how its resource behaves, its auto attack and its abilities. The mage or the rogue will be
/// new .tres files with mana or energy rules and their own abilities.
/// </summary>
[GlobalClass]
public partial class ClassDefinition : Resource
{
    [Export] public string DisplayName { get; set; } = "Classe";

    [Export(PropertyHint.Range, "1,10000")] public int MaxHealth { get; set; } = 200;

    /// <summary>Resource name shown in the HUD, like "Fúria".</summary>
    [ExportGroup("Resource")]
    [Export] public string ResourceDisplayName { get; set; } = "Fúria";

    [Export] public Color ResourceColor { get; set; } = new(0.8f, 0.1f, 0.1f);

    [Export] public float ResourceMax { get; set; } = 100f;

    [Export] public float ResourceStart { get; set; }

    [Export] public float GainPerDamageDealt { get; set; }

    [Export] public float GainPerDamageTaken { get; set; }

    [Export] public float InCombatPerSecond { get; set; }

    [Export] public float OutOfCombatPerSecond { get; set; }

    [ExportGroup("Auto attack")]
    [Export] public int MinDamage { get; set; } = 8;

    [Export] public int MaxDamage { get; set; } = 12;

    [Export] public float SwingSeconds { get; set; } = 2f;

    /// <summary>Distance (center to center, in meters) at which auto attacks hit.</summary>
    [Export] public float MeleeRange { get; set; } = 3f;

    /// <summary>Highest level the hero can reach.</summary>
    [ExportGroup("Leveling")]
    [Export(PropertyHint.Range, "1,100")] public int MaxLevel { get; set; } = 5;

    /// <summary>Experience to go from level 1 to 2.</summary>
    [Export(PropertyHint.Range, "1,100000")] public int FirstLevelXp { get; set; } = 100;

    /// <summary>How much more each next level costs than the previous one.</summary>
    [Export(PropertyHint.Range, "0,100000")] public int XpIncreasePerLevel { get; set; } = 50;

    /// <summary>Max health gained per level above 1.</summary>
    [Export(PropertyHint.Range, "0,1000")] public int HealthPerLevel { get; set; } = 20;

    /// <summary>Added to both minimum and maximum auto attack damage per level above 1.</summary>
    [Export(PropertyHint.Range, "0,100")] public int DamagePerLevel { get; set; } = 2;

    [ExportGroup("Abilities")]
    [Export] public float GlobalCooldownSeconds { get; set; } = 1.5f;

    /// <summary>In action bar order: the first one goes on key 1.</summary>
    [Export] public Godot.Collections.Array<AbilityDefinition> Abilities { get; set; } = new();

    public LevelCurve ToLevelCurve() => new()
    {
        MaxLevel = MaxLevel,
        FirstLevelXp = FirstLevelXp,
        XpIncreasePerLevel = XpIncreasePerLevel,
    };

    public ResourceRules ToResourceRules() => new()
    {
        Max = ResourceMax,
        StartValue = ResourceStart,
        GainPerDamageDealt = GainPerDamageDealt,
        GainPerDamageTaken = GainPerDamageTaken,
        InCombatPerSecond = InCombatPerSecond,
        OutOfCombatPerSecond = OutOfCombatPerSecond,
    };
}
