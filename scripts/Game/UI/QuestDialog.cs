using System;
using Godot;

namespace RpgWowlike.Game.UI;

/// <summary>A button in the <see cref="QuestDialog"/>. Every button closes the dialog after running its action.</summary>
public sealed record DialogOption(string Label, Action? OnChosen = null);

/// <summary>
/// NPC conversation box: a title, a short text and one or more buttons. Esc closes it.
/// The buttons are created from code each time it opens, so the same box serves
/// "Aceitar/Recusar", "Entregar" or just "Fechar".
/// </summary>
public partial class QuestDialog : PanelContainer
{
    public bool IsOpen => Visible;

    /// <summary>Fired whenever the dialog closes (button, Esc, walking away).</summary>
    public event Action? Closed;

    private Label _title = null!;
    private Label _body = null!;
    private HBoxContainer _buttons = null!;

    public override void _Ready()
    {
        _title = GetNode<Label>("Margin/VBox/Title");
        _body = GetNode<Label>("Margin/VBox/Body");
        _buttons = GetNode<HBoxContainer>("Margin/VBox/Buttons");
        Visible = false;
    }

    public void Open(string title, string body, params DialogOption[] options)
    {
        _title.Text = title;
        _body.Text = body;

        foreach (Node child in _buttons.GetChildren())
        {
            _buttons.RemoveChild(child);
            child.QueueFree();
        }

        foreach (DialogOption option in options)
        {
            var button = new Button { Text = option.Label, CustomMinimumSize = new Vector2(120, 36) };
            button.Pressed += () => Choose(option);
            _buttons.AddChild(button);
        }

        Visible = true;
    }

    public void Close()
    {
        if (!Visible)
        {
            return;
        }

        Visible = false;
        Closed?.Invoke();
    }

    public override void _Input(InputEvent @event)
    {
        // _Input runs before the game's own input, so Esc closes the dialog instead of clearing the target.
        if (Visible && @event.IsActionPressed("cancel"))
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    private void Choose(DialogOption option)
    {
        // Close first: the action may open the dialog again (turning in shows the thanks text).
        Close();
        option.OnChosen?.Invoke();
    }
}
