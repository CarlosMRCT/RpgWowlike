using Godot;
using RpgWowlike.Game.Enemies;

namespace RpgWowlike.Game.UI;

/// <summary>
/// WoW-style target frame at the top of the screen: name and health bar of the selected enemy.
/// Hidden while nothing is targeted.
/// </summary>
public partial class TargetFrame : PanelContainer
{
    private Label _nameLabel = null!;
    private ProgressBar _healthBar = null!;
    private Label _healthText = null!;
    private Enemy? _target;

    public override void _Ready()
    {
        _nameLabel = GetNode<Label>("Margin/VBox/Name");
        _healthBar = GetNode<ProgressBar>("Margin/VBox/HealthBar");
        _healthText = GetNode<Label>("Margin/VBox/HealthBar/HealthText");
        Visible = false;
    }

    public void ShowTarget(Enemy? target)
    {
        if (_target != null)
        {
            _target.Health.Changed -= RefreshHealth;
        }

        _target = target;
        if (target == null)
        {
            Visible = false;
            return;
        }

        _nameLabel.Text = target.DisplayName;
        target.Health.Changed += RefreshHealth;
        RefreshHealth();
        Visible = true;
    }

    private void RefreshHealth()
    {
        if (_target == null)
        {
            return;
        }

        _healthBar.MaxValue = _target.Health.Max;
        _healthBar.Value = _target.Health.Current;
        _healthText.Text = $"{_target.Health.Current} / {_target.Health.Max}";
    }
}
