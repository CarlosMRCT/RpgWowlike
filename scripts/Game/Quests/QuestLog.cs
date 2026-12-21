using System;
using System.Collections.Generic;
using Godot;
using RpgWowlike.Core.Quests;
using RpgWowlike.Game.Combat;
using RpgWowlike.Game.Enemies;
using RpgWowlike.Game.UI;

namespace RpgWowlike.Game.Quests;

/// <summary>
/// The player's accepted quests. Every enemy the player kills is reported to them (the
/// <see cref="Quest"/> rules decide if it counts) and progress is announced in the middle
/// of the screen, like WoW's yellow "Esqueletos na vila: 3/5".
/// </summary>
public partial class QuestLog : Node
{
    [Export] public PlayerCombat Combat { get; set; } = null!;

    /// <summary>Yellow text in the middle of the screen for progress and completion.</summary>
    [Export] public ErrorMessage? Announcer { get; set; }

    public IReadOnlyList<Quest> Quests => _quests;

    /// <summary>Fired when a quest is added, changes state or makes progress (the tracker listens).</summary>
    public event Action? Changed;

    private readonly List<Quest> _quests = new();

    public override void _Ready()
    {
        Combat.KilledEnemy += OnKilledEnemy;
    }

    /// <summary>Starts following <paramref name="quest"/>. Adding the same quest twice does nothing.</summary>
    public void Add(Quest quest)
    {
        if (_quests.Contains(quest))
        {
            return;
        }

        _quests.Add(quest);
        quest.ProgressChanged += () => OnProgress(quest);
        quest.StateChanged += state => OnStateChanged(quest, state);
        Changed?.Invoke();
    }

    private void OnKilledEnemy(Enemy enemy)
    {
        foreach (Quest quest in _quests)
        {
            quest.RegisterKill(enemy.Definition.TypeId);
        }
    }

    private void OnProgress(Quest quest)
    {
        Announcer?.ShowMessage(QuestText.Progress(quest));
        Changed?.Invoke();
    }

    private void OnStateChanged(Quest quest, QuestState state)
    {
        string? message = state switch
        {
            QuestState.InProgress => $"Missão aceita: {quest.Title}",
            QuestState.ReadyToTurnIn => $"{QuestText.Progress(quest)} (volte para entregar)",
            QuestState.Completed => $"Missão concluída: {quest.Title}",
            _ => null,
        };

        if (message != null)
        {
            Announcer?.ShowMessage(message);
        }

        Changed?.Invoke();
    }
}
