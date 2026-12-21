using System.Linq;
using Godot;
using RpgWowlike.Game.Combat;
using RpgWowlike.Game.Quests;
using RpgWowlike.Game.UI;

namespace RpgWowlike.Game.Interaction;

/// <summary>
/// The E key: talks to the nearest <see cref="IInteractable"/> within <see cref="Range"/>
/// meters, shows "E: Falar com ..." while one is in reach and closes the dialog when the
/// player walks away or dies.
/// </summary>
public partial class PlayerInteraction : Node
{
    [Export(PropertyHint.Range, "0.5,10,0.1")] public float Range { get; set; } = 3f;

    [Export] public PlayerCombat Combat { get; set; } = null!;

    [Export] public QuestLog QuestLog { get; set; } = null!;

    [Export] public QuestDialog Dialog { get; set; } = null!;

    /// <summary>Small hint above the action bar.</summary>
    [Export] public Label? Prompt { get; set; }

    private Node3D _player = null!;
    private IInteractable? _talkingTo;

    public override void _Ready()
    {
        _player = GetParent<Node3D>();
        if (Prompt != null)
        {
            Prompt.Visible = false;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed("interact"))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        if (Dialog.IsOpen)
        {
            // E again closes the conversation, like Esc.
            Dialog.Close();
            return;
        }

        if (Combat.IsAlive && Nearest() is { } target)
        {
            _talkingTo = target;
            target.Interact(this);
        }
    }

    public override void _Process(double delta)
    {
        if (Dialog.IsOpen && _talkingTo != null && (!Combat.IsAlive || !InRange(_talkingTo)))
        {
            Dialog.Close();
        }

        if (Prompt != null)
        {
            IInteractable? nearest = Combat.IsAlive && !Dialog.IsOpen ? Nearest() : null;
            Prompt.Visible = nearest != null;
            if (nearest != null)
            {
                Prompt.Text = $"E: {nearest.InteractPrompt}";
            }
        }
    }

    private IInteractable? Nearest() => GetTree().GetNodesInGroup(IInteractable.Group)
        .OfType<IInteractable>()
        .Where(InRange)
        .OrderBy(DistanceTo)
        .FirstOrDefault();

    private bool InRange(IInteractable target) => DistanceTo(target) <= Range;

    /// <summary>Horizontal distance, center to center, like the combat range checks.</summary>
    private float DistanceTo(IInteractable target)
    {
        Vector3 offset = target.InteractPosition - _player.GlobalPosition;
        offset.Y = 0f;
        return offset.Length();
    }
}
