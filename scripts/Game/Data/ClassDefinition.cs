using Godot;
using RpgWowlike.Core.Combat;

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

    [ExportGroup("Abilities")]
    [Export] public float GlobalCooldownSeconds { get; set; } = 1.5f;

    /// <summary>In action bar order: the first one goes on key 1.</summary>
    [Export] public Godot.Collections.Array<AbilityDefinition> Abilities { get; set; } = new();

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
