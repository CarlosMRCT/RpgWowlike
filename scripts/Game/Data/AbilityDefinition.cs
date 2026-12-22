using Godot;
using RpgWowlike.Core.Abilities;

namespace RpgWowlike.Game.Data;

/// <summary>
/// Data for one ability, saved as a .tres Resource (see resources/abilities/). The rules part
/// (cost, cooldown, range, target) becomes a Core <see cref="AbilitySpec"/>; the effect is
/// applied by PlayerCombat.
/// </summary>
[GlobalClass]
public partial class AbilityDefinition : Resource
{
    [Export] public string Id { get; set; } = "";

    /// <summary>Name shown in the tooltip.</summary>
    [Export] public string DisplayName { get; set; } = "Habilidade";

    [Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";

    /// <summary>Optional icon. Without one, the button shows <see cref="IconColor"/> and <see cref="IconText"/>.</summary>
    [Export] public Texture2D? Icon { get; set; }

    [Export] public Color IconColor { get; set; } = new(0.4f, 0.4f, 0.4f);

    /// <summary>Short text for the placeholder icon, like "GH".</summary>
    [Export] public string IconText { get; set; } = "";

    /// <summary>Hero level at which the ability is learned (1: from the start).</summary>
    [Export(PropertyHint.Range, "1,100")] public int RequiredLevel { get; set; } = 1;

    [Export(PropertyHint.Range, "0,100")] public int ResourceCost { get; set; }

    /// <summary>Resource gained on use (Charge generates fury).</summary>
    [Export(PropertyHint.Range, "0,100")] public float ResourceGain { get; set; }

    [Export(PropertyHint.Range, "0,600,0.5")] public float CooldownSeconds { get; set; }

    [Export] public bool TriggersGlobalCooldown { get; set; } = true;

    [Export] public bool RequiresTarget { get; set; }

    [Export(PropertyHint.Range, "0,100,0.5")] public float MinRange { get; set; }

    [Export(PropertyHint.Range, "0,100,0.5")] public float MaxRange { get; set; } = 5f;

    [Export] public AbilityEffect Effect { get; set; }

    /// <summary>Number used by the effect (bonus damage, charge speed, heal percent, damage).</summary>
    [Export] public float EffectValue { get; set; }

    /// <summary>
    /// Animation of the player's model ("library/name") when the ability lands: on use for most
    /// abilities, on the empowered swing for "next attack" abilities and on arrival for a charge.
    /// Empty: no animation.
    /// </summary>
    [Export] public string Animation { get; set; } = "";

    public AbilitySpec ToSpec() => new()
    {
        Id = Id,
        RequiredLevel = RequiredLevel,
        ResourceCost = ResourceCost,
        CooldownSeconds = CooldownSeconds,
        TriggersGlobalCooldown = TriggersGlobalCooldown,
        RequiresTarget = RequiresTarget,
        MinRange = MinRange,
        MaxRange = MaxRange,
    };
}
