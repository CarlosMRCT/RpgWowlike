using Godot;
using RpgWowlike.Core.Abilities;
using RpgWowlike.Game.Data;

namespace RpgWowlike.Game.UI;

/// <summary>
/// One action bar slot: icon, key, cost, cooldown sweep and the "can't use" tint
/// (red without target or out of range, blue without enough resource).
/// </summary>
public partial class AbilityButton : Button
{
    private static readonly Color OutOfRangeTint = new(1f, 0.25f, 0.25f);
    private static readonly Color NoResourceTint = new(0.3f, 0.35f, 1f);

    private ColorRect _iconColor = null!;
    private Label _iconText = null!;
    private TextureRect _iconTexture = null!;
    private CooldownSweep _sweep = null!;
    private Label _cooldownText = null!;
    private Label _hotkey = null!;
    private Label _cost = null!;
    private Panel _activeBorder = null!;

    public override void _Ready()
    {
        _iconColor = GetNode<ColorRect>("IconColor");
        _iconText = GetNode<Label>("IconColor/IconText");
        _iconTexture = GetNode<TextureRect>("IconTexture");
        _sweep = GetNode<CooldownSweep>("Sweep");
        _cooldownText = GetNode<Label>("CooldownText");
        _hotkey = GetNode<Label>("Hotkey");
        _cost = GetNode<Label>("Cost");
        _activeBorder = GetNode<Panel>("ActiveBorder");
    }

    public void Setup(AbilityDefinition ability, string hotkey, string resourceName)
    {
        _iconColor.Color = ability.IconColor;
        _iconText.Text = ability.IconText;
        _iconTexture.Texture = ability.Icon;
        _iconTexture.Visible = ability.Icon != null;
        _hotkey.Text = hotkey;
        _cost.Text = ability.ResourceCost > 0 ? ability.ResourceCost.ToString() : "";

        string details = ability.ResourceCost > 0 ? $"{ability.ResourceCost} de {resourceName}" : "Sem custo";
        if (ability.CooldownSeconds > 0f)
        {
            details += $"   Recarga: {ability.CooldownSeconds:0.#} s";
        }

        TooltipText = $"{ability.DisplayName}\n{details}\n{ability.Description}";
    }

    /// <param name="showSeconds">False during the global cooldown, which only shows the sweep (like WoW).</param>
    public void Refresh(AbilityStatus status, Cooldown cooldown, bool showSeconds)
    {
        _sweep.FractionRemaining = cooldown.FractionRemaining;
        _cooldownText.Visible = showSeconds && !cooldown.IsReady;
        if (_cooldownText.Visible)
        {
            _cooldownText.Text = Mathf.CeilToInt(cooldown.Remaining).ToString();
        }

        Color tint = status switch
        {
            AbilityStatus.NoTarget or AbilityStatus.OutOfRange or AbilityStatus.TooClose => OutOfRangeTint,
            AbilityStatus.NotEnoughResource => NoResourceTint,
            _ => Colors.White,
        };
        _iconColor.Modulate = tint;
        _iconTexture.Modulate = tint;
        _hotkey.Modulate = tint == OutOfRangeTint ? OutOfRangeTint : Colors.White;
        _activeBorder.Visible = status == AbilityStatus.AlreadyActive;
    }
}
