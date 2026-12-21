using Godot;
using RpgWowlike.Core.Abilities;
using RpgWowlike.Game.Combat;

namespace RpgWowlike.Game.UI;

/// <summary>
/// The ability buttons at the bottom of the screen, one per class ability. Each button is an
/// instance of AbilityButton.tscn; clicking it or pressing its key uses the ability.
/// </summary>
public partial class ActionBar : HBoxContainer
{
    [Export] public PackedScene ButtonScene { get; set; } = null!;

    private PlayerCombat? _combat;
    private AbilityButton[] _buttons = System.Array.Empty<AbilityButton>();

    /// <summary>Input Map action for slot <paramref name="index"/>: ability_1, ability_2...</summary>
    public static string ActionName(int index) => $"ability_{index + 1}";

    public void Bind(PlayerCombat combat)
    {
        _combat = combat;
        var abilities = combat.Class.Abilities;
        _buttons = new AbilityButton[abilities.Count];

        for (int i = 0; i < abilities.Count; i++)
        {
            var button = ButtonScene.Instantiate<AbilityButton>();
            AddChild(button);
            button.Setup(abilities[i], HotkeyText(i), combat.Class.ResourceDisplayName);

            int slot = i; // captured by the lambda below
            button.Pressed += () => combat.TryUseAbility(slot);
            _buttons[i] = button;
        }
    }

    public override void _Process(double delta)
    {
        if (_combat == null)
        {
            return;
        }

        for (int i = 0; i < _buttons.Length; i++)
        {
            Cooldown cooldown = _combat.Abilities.VisibleCooldown(i);
            bool isGlobal = cooldown == _combat.Abilities.GlobalCooldown;
            _buttons[i].Refresh(_combat.GetStatus(i), cooldown, showSeconds: !isGlobal);
        }
    }

    /// <summary>The key bound in the Input Map, so the button shows the real key if it is changed.</summary>
    private static string HotkeyText(int index)
    {
        foreach (InputEvent inputEvent in InputMap.ActionGetEvents(ActionName(index)))
        {
            if (inputEvent is InputEventKey key)
            {
                return key.PhysicalKeycode != Key.None ? key.AsTextPhysicalKeycode() : key.AsTextKeycode();
            }
        }

        return (index + 1).ToString();
    }
}
