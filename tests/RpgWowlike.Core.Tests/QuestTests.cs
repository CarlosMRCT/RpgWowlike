using System;
using System.Collections.Generic;
using RpgWowlike.Core.Quests;
using Xunit;

namespace RpgWowlike.Core.Tests;

public class QuestTests
{
    private static Quest NewQuest(int required = 5) =>
        new("wolves_in_village", "Lobos na vila", new KillObjective("goblin", required));

    private static Quest ReadyQuest(int required = 5)
    {
        Quest quest = NewQuest(required);
        quest.Accept();
        for (int i = 0; i < required; i++)
        {
            quest.RegisterKill("goblin");
        }

        return quest;
    }

    [Fact]
    public void Starts_available_with_no_kills()
    {
        Quest quest = NewQuest();

        Assert.Equal(QuestState.Available, quest.State);
        Assert.Equal(0, quest.Objective.Count);
        Assert.False(quest.IsActive);
    }

    [Fact]
    public void Accept_moves_available_to_in_progress()
    {
        Quest quest = NewQuest();

        Assert.True(quest.Accept());

        Assert.Equal(QuestState.InProgress, quest.State);
        Assert.True(quest.IsActive);
    }

    [Fact]
    public void Kills_before_accepting_do_not_count()
    {
        Quest quest = NewQuest();

        Assert.False(quest.RegisterKill("goblin"));
        quest.Accept();

        Assert.Equal(0, quest.Objective.Count);
    }

    [Fact]
    public void Kills_of_another_type_do_not_count()
    {
        Quest quest = NewQuest();
        quest.Accept();

        Assert.False(quest.RegisterKill("wolf"));

        Assert.Equal(0, quest.Objective.Count);
    }

    [Fact]
    public void Counts_kills_and_stays_in_progress_until_the_last_one()
    {
        Quest quest = NewQuest(5);
        quest.Accept();

        for (int i = 0; i < 4; i++)
        {
            Assert.True(quest.RegisterKill("goblin"));
        }

        Assert.Equal(4, quest.Objective.Count);
        Assert.Equal(QuestState.InProgress, quest.State);

        quest.RegisterKill("goblin");

        Assert.Equal(5, quest.Objective.Count);
        Assert.Equal(QuestState.ReadyToTurnIn, quest.State);
        Assert.True(quest.IsActive);
    }

    [Fact]
    public void Kills_after_the_goal_do_not_go_past_it()
    {
        Quest quest = ReadyQuest(5);

        Assert.False(quest.RegisterKill("goblin"));

        Assert.Equal(5, quest.Objective.Count);
        Assert.Equal(QuestState.ReadyToTurnIn, quest.State);
    }

    [Fact]
    public void Cannot_turn_in_before_the_objective_is_done()
    {
        Quest quest = NewQuest();
        Assert.False(quest.TurnIn());

        quest.Accept();
        quest.RegisterKill("goblin");

        Assert.False(quest.TurnIn());
        Assert.Equal(QuestState.InProgress, quest.State);
    }

    [Fact]
    public void Turn_in_moves_ready_to_completed()
    {
        Quest quest = ReadyQuest();

        Assert.True(quest.TurnIn());

        Assert.Equal(QuestState.Completed, quest.State);
        Assert.False(quest.IsActive);
    }

    [Fact]
    public void Completed_is_final()
    {
        Quest quest = ReadyQuest();
        quest.TurnIn();

        Assert.False(quest.Accept());
        Assert.False(quest.RegisterKill("goblin"));
        Assert.False(quest.TurnIn());
        Assert.Equal(QuestState.Completed, quest.State);
    }

    [Fact]
    public void Cannot_accept_twice()
    {
        Quest quest = NewQuest();
        quest.Accept();

        Assert.False(quest.Accept());
        Assert.Equal(QuestState.InProgress, quest.State);
    }

    [Fact]
    public void Fires_each_state_change_once_in_order()
    {
        Quest quest = NewQuest(2);
        var states = new List<QuestState>();
        quest.StateChanged += states.Add;

        quest.Accept();
        quest.Accept();
        quest.RegisterKill("goblin");
        quest.RegisterKill("goblin");
        quest.RegisterKill("goblin");
        quest.TurnIn();
        quest.TurnIn();

        Assert.Equal(new[] { QuestState.InProgress, QuestState.ReadyToTurnIn, QuestState.Completed }, states);
    }

    [Fact]
    public void Fires_progress_only_for_kills_that_count()
    {
        Quest quest = NewQuest(2);
        int progress = 0;
        quest.ProgressChanged += () => progress++;

        quest.RegisterKill("goblin");
        quest.Accept();
        quest.RegisterKill("wolf");
        quest.RegisterKill("goblin");
        quest.RegisterKill("goblin");
        quest.RegisterKill("goblin");

        Assert.Equal(2, progress);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Objective_needs_at_least_one_kill(int required)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new KillObjective("goblin", required));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Objective_needs_an_enemy_type(string enemyType)
    {
        Assert.Throws<ArgumentException>(() => new KillObjective(enemyType, 5));
    }
}
