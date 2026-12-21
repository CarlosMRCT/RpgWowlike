using Godot;
using RpgWowlike.Game.Combat;

namespace RpgWowlike.Game.UI;

/// <summary>Player frame at the top left: class name, health bar and the class resource bar below it.</summary>
public partial class PlayerFrame : PanelContainer
{
    private Label _nameLabel = null!;
    private ProgressBar _healthBar = null!;
    private Label _healthText = null!;
    private ProgressBar _resourceBar = null!;
    private Label _resourceText = null!;
    private PlayerCombat? _combat;

    public override void _Ready()
    {
        _nameLabel = GetNode<Label>("Margin/VBox/Name");
        _healthBar = GetNode<ProgressBar>("Margin/VBox/HealthBar");
        _healthText = GetNode<Label>("Margin/VBox/HealthBar/Text");
        _resourceBar = GetNode<ProgressBar>("Margin/VBox/ResourceBar");
        _resourceText = GetNode<Label>("Margin/VBox/ResourceBar/Text");
    }

    public void Bind(PlayerCombat combat)
    {
        _combat = combat;
        _nameLabel.Text = combat.Class.DisplayName;

        // The resource bar takes the class color (red fury; blue mana later).
        var fill = new StyleBoxFlat { BgColor = combat.Class.ResourceColor };
        _resourceBar.AddThemeStyleboxOverride("fill", fill);

        combat.Health.Changed += Refresh;
        combat.Resource.Changed += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        if (_combat == null)
        {
            return;
        }

        _healthBar.MaxValue = _combat.Health.Max;
        _healthBar.Value = _combat.Health.Current;
        _healthText.Text = $"{_combat.Health.Current} / {_combat.Health.Max}";

        _resourceBar.MaxValue = _combat.Resource.Max;
        _resourceBar.Value = _combat.Resource.Current;
        _resourceText.Text = $"{_combat.Class.ResourceDisplayName} {_combat.Resource.Points} / {(int)_combat.Resource.Max}";
    }
}
