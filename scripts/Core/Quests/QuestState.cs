namespace RpgWowlike.Core.Quests;

/// <summary>Where a quest is in its life, in the order it goes through them.</summary>
public enum QuestState
{
    /// <summary>Offered by the NPC ("!" over their head), not accepted yet.</summary>
    Available,

    /// <summary>Accepted; the objective is being worked on.</summary>
    InProgress,

    /// <summary>Objective done; go back to the NPC ("?" over their head).</summary>
    ReadyToTurnIn,

    /// <summary>Turned in. Final state.</summary>
    Completed,
}
