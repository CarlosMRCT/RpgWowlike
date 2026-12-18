using Godot;

namespace RpgWowlike.Game.UI;

/// <summary>Full-screen dark overlay with "Você morreu", faded in on death and out on respawn.</summary>
public partial class DeathScreen : Control
{
    [Export] public float FadeInSeconds { get; set; } = 0.8f;

    [Export] public float FadeOutSeconds { get; set; } = 0.4f;

    private Tween? _tween;

    public override void _Ready()
    {
        Visible = false;
        Modulate = Colors.Transparent;
    }

    public void ShowDeath() => FadeTo(1f, FadeInSeconds, hideAtEnd: false);

    public void HideDeath() => FadeTo(0f, FadeOutSeconds, hideAtEnd: true);

    private void FadeTo(float alpha, float seconds, bool hideAtEnd)
    {
        _tween?.Kill();
        Visible = true;
        _tween = CreateTween();
        _tween.TweenProperty(this, "modulate:a", alpha, seconds);
        if (hideAtEnd)
        {
            _tween.TweenCallback(Callable.From(Hide));
        }
    }
}
