using System;

namespace RpgWowlike.Core.Quests;

/// <summary>
/// A "kill N enemies" quest and its state machine:
/// Available → (Accept) → InProgress → (last kill) → ReadyToTurnIn → (TurnIn) → Completed.
/// Any other move is refused (the method returns false and nothing changes), so the game
/// can call these freely without checking first. Declining an offer is simply not accepting:
/// the quest stays Available.
/// </summary>
public sealed class Quest
{
    public Quest(string id, string title, KillObjective objective)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Quest id is required.", nameof(id));
        }

        Id = id;
        Title = title;
        Objective = objective ?? throw new ArgumentNullException(nameof(objective));
    }

    /// <summary>Stable id, for saving.</summary>
    public string Id { get; }

    /// <summary>Name shown in the tracker and the dialog, e.g. "Esqueletos na vila".</summary>
    public string Title { get; }

    public KillObjective Objective { get; }

    public QuestState State { get; private set; } = QuestState.Available;

    /// <summary>True while the quest shows in the tracker (accepted and not turned in).</summary>
    public bool IsActive => State is QuestState.InProgress or QuestState.ReadyToTurnIn;

    /// <summary>Fired after every state change, with the new state.</summary>
    public event Action<QuestState>? StateChanged;

    /// <summary>Fired when a kill counts towards the objective.</summary>
    public event Action? ProgressChanged;

    public bool Accept()
    {
        if (State != QuestState.Available)
        {
            return false;
        }

        SetState(QuestState.InProgress);
        return true;
    }

    /// <summary>Tells the quest an enemy died. Only counts while in progress and for the right type.</summary>
    public bool RegisterKill(string enemyType)
    {
        if (State != QuestState.InProgress || !Objective.RegisterKill(enemyType))
        {
            return false;
        }

        ProgressChanged?.Invoke();
        if (Objective.IsComplete)
        {
            SetState(QuestState.ReadyToTurnIn);
        }

        return true;
    }

    public bool TurnIn()
    {
        if (State != QuestState.ReadyToTurnIn)
        {
            return false;
        }

        SetState(QuestState.Completed);
        return true;
    }

    /// <summary>
    /// Puts the quest back where a save left it. The kill count is kept within the goal and
    /// the state is corrected to match it (an "in progress" quest with every kill is ready
    /// to turn in; an available quest has no kills), so a hand-edited save cannot break it.
    /// </summary>
    public void Restore(QuestState state, int kills)
    {
        Objective.Restore(state == QuestState.Available ? 0 : kills);
        if (state == QuestState.InProgress && Objective.IsComplete)
        {
            state = QuestState.ReadyToTurnIn;
        }
        else if (state == QuestState.ReadyToTurnIn && !Objective.IsComplete)
        {
            state = QuestState.InProgress;
        }
        else if (state == QuestState.Completed)
        {
            Objective.Restore(Objective.Required);
        }

        ProgressChanged?.Invoke();
        SetState(state);
    }

    private void SetState(QuestState state)
    {
        State = state;
        StateChanged?.Invoke(state);
    }
}
