using Godot;
using RpgWowlike.Core.Quests;
using RpgWowlike.Game.Animation;
using RpgWowlike.Game.Data;
using RpgWowlike.Game.Interaction;
using RpgWowlike.Game.UI;

namespace RpgWowlike.Game.Quests;

/// <summary>
/// An NPC that offers one quest. Shows a floating "!" while the quest is available and a "?"
/// when it is ready to turn in. Pressing E nearby opens a dialog whose text and buttons
/// depend on the quest state (the state rules are in the Core <see cref="Quest"/>).
/// </summary>
public partial class QuestGiver : StaticBody3D, IInteractable
{
    /// <summary>Scene-tree group of every quest NPC (the save system looks them up here).</summary>
    public const string Group = "quest_giver";

    [Export] public string DisplayName { get; set; } = "Aldeão";

    [Export] public QuestDefinition QuestDefinition { get; set; } = null!;

    /// <summary>How high the "!"/"?" bobs up and down, in meters.</summary>
    [Export] public float MarkerBobHeight { get; set; } = 0.12f;

    public Quest Quest { get; private set; } = null!;

    public Vector3 InteractPosition => GlobalPosition;

    public string InteractPrompt => $"Falar com {DisplayName}";

    /// <summary>Played when the player talks to the NPC ("library/name"). Empty: none.</summary>
    [Export] public string GreetAnimation { get; set; } = "Simulation/Waving";

    /// <summary>Played when the quest is turned in.</summary>
    [Export] public string ThanksAnimation { get; set; } = "Simulation/Cheering";

    private Label3D _marker = null!;
    private CharacterAnimator? _animator;
    private float _markerBaseY;
    private float _time;

    public override void _Ready()
    {
        AddToGroup(IInteractable.Group);
        AddToGroup(Group);
        GetNode<Label3D>("Nameplate").Text = DisplayName;
        _marker = GetNode<Label3D>("QuestMarker");
        _markerBaseY = _marker.Position.Y;
        _animator = GetNodeOrNull<CharacterAnimator>("AnimationTree");

        Quest = QuestDefinition.ToQuest();
        Quest.StateChanged += _ => UpdateMarker();
        UpdateMarker();
    }

    public override void _Process(double delta)
    {
        if (!_marker.Visible)
        {
            return;
        }

        _time += (float)delta;
        Vector3 position = _marker.Position;
        position.Y = _markerBaseY + Mathf.Sin(_time * 3f) * MarkerBobHeight;
        _marker.Position = position;
    }

    public void Interact(PlayerInteraction player)
    {
        QuestDefinition data = QuestDefinition;
        QuestDialog dialog = player.Dialog;
        string title = $"{DisplayName}: {Quest.Title}";
        _animator?.PlayAction(GreetAnimation);

        switch (Quest.State)
        {
            case QuestState.Available:
                dialog.Open(
                    title,
                    $"{data.OfferText}\n\nObjetivo: {data.ObjectiveText}{RewardLine()}",
                    new DialogOption("Aceitar", () =>
                    {
                        player.QuestLog.Add(Quest);
                        Quest.Accept();
                    }),
                    new DialogOption("Recusar"));
                break;

            case QuestState.InProgress:
                dialog.Open(
                    title,
                    $"{data.InProgressText}\n\nProgresso: {Quest.Objective.Count}/{Quest.Objective.Required}",
                    new DialogOption("Fechar"));
                break;

            case QuestState.ReadyToTurnIn:
                dialog.Open(
                    title,
                    data.ReadyText,
                    new DialogOption("Entregar", () => TurnIn(player)),
                    new DialogOption("Fechar"));
                break;

            case QuestState.Completed:
                dialog.Open(DisplayName, data.AfterCompletionText, new DialogOption("Fechar"));
                break;
        }
    }

    private void TurnIn(PlayerInteraction player)
    {
        if (!Quest.TurnIn())
        {
            return;
        }

        _animator?.PlayAction(ThanksAnimation);
        player.Dialog.Open(
            $"{DisplayName}: {Quest.Title} (concluída)",
            $"{QuestDefinition.CompletionText}{RewardLine()}",
            new DialogOption("Fechar"));
        player.QuestLog.Combat.GainExperience(QuestDefinition.ExperienceReward);
    }

    private string RewardLine() =>
        QuestDefinition.ExperienceReward > 0 ? $"\nRecompensa: {QuestDefinition.ExperienceReward} de experiência" : "";

    private void UpdateMarker()
    {
        switch (Quest.State)
        {
            case QuestState.Available:
                _marker.Text = "!";
                _marker.Visible = true;
                break;

            case QuestState.ReadyToTurnIn:
                _marker.Text = "?";
                _marker.Visible = true;
                break;

            default:
                _marker.Visible = false;
                break;
        }
    }
}
