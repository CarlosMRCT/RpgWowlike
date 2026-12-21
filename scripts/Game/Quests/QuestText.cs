using RpgWowlike.Core.Quests;

namespace RpgWowlike.Game.Quests;

/// <summary>How a quest's progress is written on screen (tracker and center messages).</summary>
public static class QuestText
{
    /// <summary>"Esqueletos na vila: 3/5".</summary>
    public static string Progress(Quest quest) =>
        $"{quest.Title}: {quest.Objective.Count}/{quest.Objective.Required}";

    /// <summary>Tracker line, with a hint once the objective is done.</summary>
    public static string TrackerLine(Quest quest) => quest.State == QuestState.ReadyToTurnIn
        ? $"{Progress(quest)} (pronta para entregar)"
        : Progress(quest);
}
