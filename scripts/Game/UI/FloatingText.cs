using Godot;

namespace RpgWowlike.Game.UI;

/// <summary>Combat numbers that rise and fade above a unit (damage, healing).</summary>
public static class FloatingText
{
    public static void Spawn(Node3D above, string text, Color color, float scale = 1f)
    {
        var label = new Label3D
        {
            Text = text,
            Modulate = color,
            FontSize = Mathf.RoundToInt(56 * scale),
            OutlineSize = 12,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true,
        };

        Node root = above.GetTree().CurrentScene;
        root.AddChild(label);
        // A little random sideways offset so consecutive numbers do not overlap.
        label.GlobalPosition = above.GlobalPosition + new Vector3((float)GD.RandRange(-0.3, 0.3), 2.2f, 0f);

        Tween tween = label.CreateTween().SetParallel();
        tween.TweenProperty(label, "position:y", label.Position.Y + 1.2f, 1.0);
        tween.TweenProperty(label, "modulate:a", 0f, 1.0).SetDelay(0.4);
        tween.Chain().TweenCallback(Callable.From(label.QueueFree));
    }
}
