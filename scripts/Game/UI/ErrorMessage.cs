using Godot;

namespace RpgWowlike.Game.UI;

/// <summary>Red text at the top of the screen, like WoW's "Fora de alcance". Fades by itself.</summary>
public partial class ErrorMessage : Label
{
    [Export] public float VisibleSeconds { get; set; } = 1.5f;

    private Tween? _tween;

    public override void _Ready()
    {
        Modulate = Colors.Transparent;
    }

    public void ShowMessage(string message)
    {
        if (string.IsNullOrEmpty(message))
        {
            return;
        }

        Text = message;
        _tween?.Kill();
        Modulate = Colors.White;
        _tween = CreateTween();
        _tween.TweenProperty(this, "modulate:a", 0f, 0.4).SetDelay(VisibleSeconds);
    }
}
