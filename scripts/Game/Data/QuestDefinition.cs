using Godot;
using RpgWowlike.Core.Quests;

namespace RpgWowlike.Game.Data;

/// <summary>
/// Data for one "kill N enemies" quest, saved as a .tres Resource (see resources/quests/):
/// its name, what to kill and what the NPC says at each step. A new quest is a new .tres file.
/// </summary>
[GlobalClass]
public partial class QuestDefinition : Resource
{
    /// <summary>Stable id, used when saving.</summary>
    [Export] public string Id { get; set; } = "quest";

    /// <summary>Name shown in the dialog and the tracker, e.g. "Esqueletos na vila".</summary>
    [Export] public string Title { get; set; } = "Missão";

    /// <summary>Which enemy kind counts.</summary>
    [ExportGroup("Objective")]
    [Export] public EnemyDefinition TargetEnemy { get; set; } = null!;

    [Export(PropertyHint.Range, "1,100")] public int RequiredKills { get; set; } = 5;

    /// <summary>Experience given when the quest is turned in.</summary>
    [Export(PropertyHint.Range, "0,100000")] public int ExperienceReward { get; set; } = 150;

    /// <summary>One line describing the goal, shown under the offer text.</summary>
    [Export(PropertyHint.MultilineText)] public string ObjectiveText { get; set; } = "";

    /// <summary>What the NPC says when offering the quest ("!").</summary>
    [ExportGroup("Dialog")]
    [Export(PropertyHint.MultilineText)] public string OfferText { get; set; } = "";

    /// <summary>What the NPC says if you talk to them before finishing.</summary>
    [Export(PropertyHint.MultilineText)] public string InProgressText { get; set; } = "";

    /// <summary>What the NPC says when you come back with the objective done ("?").</summary>
    [Export(PropertyHint.MultilineText)] public string ReadyText { get; set; } = "";

    /// <summary>Shown right after turning in.</summary>
    [Export(PropertyHint.MultilineText)] public string CompletionText { get; set; } = "";

    /// <summary>What the NPC says on later visits, once the quest is done.</summary>
    [Export(PropertyHint.MultilineText)] public string AfterCompletionText { get; set; } = "";

    public Quest ToQuest() => new(Id, Title, new KillObjective(TargetEnemy.TypeId, RequiredKills));
}
