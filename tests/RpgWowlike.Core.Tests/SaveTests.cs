using System;
using System.IO;
using RpgWowlike.Core.Combat;
using RpgWowlike.Core.Quests;
using RpgWowlike.Core.Save;
using Xunit;

namespace RpgWowlike.Core.Tests;

public class SaveSerializerTests
{
    private static SaveData Sample() => new()
    {
        SavedAtUtc = new DateTime(2026, 12, 22, 1, 0, 0, DateTimeKind.Utc),
        Player = new PlayerSave { X = 1.5f, Y = 0.1f, Z = -8f, Yaw = 3.14f, Health = 80, Resource = 25.5f, Level = 3, Experience = 40 },
        Quests = { new QuestSave { Id = "skeletons_in_village", State = QuestState.InProgress, Kills = 3 } },
    };

    [Fact]
    public void Round_trip_keeps_every_field()
    {
        SaveData loaded = SaveSerializer.FromJson(SaveSerializer.ToJson(Sample()))!;

        Assert.Equal(SaveData.CurrentVersion, loaded.Version);
        Assert.Equal(new DateTime(2026, 12, 22, 1, 0, 0, DateTimeKind.Utc), loaded.SavedAtUtc);
        Assert.Equal(1.5f, loaded.Player.X);
        Assert.Equal(-8f, loaded.Player.Z);
        Assert.Equal(3.14f, loaded.Player.Yaw);
        Assert.Equal(80, loaded.Player.Health);
        Assert.Equal(25.5f, loaded.Player.Resource);
        Assert.Equal(3, loaded.Player.Level);
        Assert.Equal(40, loaded.Player.Experience);
        QuestSave quest = Assert.Single(loaded.Quests);
        Assert.Equal("skeletons_in_village", quest.Id);
        Assert.Equal(QuestState.InProgress, quest.State);
        Assert.Equal(3, quest.Kills);
    }

    [Fact]
    public void Quest_state_is_written_as_a_word()
    {
        Assert.Contains("\"InProgress\"", SaveSerializer.ToJson(Sample()));
    }

    [Fact]
    public void Unknown_fields_from_a_newer_feature_are_ignored()
    {
        const string json = """
            { "Version": 1, "Player": { "Health": 50, "Gold": 7 }, "Inventory": ["sword"] }
            """;

        SaveData loaded = SaveSerializer.FromJson(json)!;

        Assert.Equal(50, loaded.Player.Health);
    }

    [Fact]
    public void Missing_fields_load_with_defaults()
    {
        SaveData loaded = SaveSerializer.FromJson("""{ "Version": 1, "Player": null }""")!;

        Assert.NotNull(loaded.Player);
        Assert.Empty(loaded.Quests);
    }

    [Fact]
    public void Save_from_before_leveling_loads_at_level_1()
    {
        const string json = """
            { "Version": 1, "Player": { "X": 2, "Health": 90, "Resource": 10 }, "Quests": [] }
            """;

        SaveData loaded = SaveSerializer.FromJson(json)!;

        Assert.Equal(1, loaded.Player.Level);
        Assert.Equal(0, loaded.Player.Experience);
        Assert.Equal(90, loaded.Player.Health);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("""{ "Version": 99 }""")]
    [InlineData("""{ "Version": 0 }""")]
    public void Broken_or_future_saves_read_as_null(string json)
    {
        Assert.Null(SaveSerializer.FromJson(json));
    }

    [Fact]
    public void Quests_without_id_are_dropped()
    {
        SaveData loaded = SaveSerializer.FromJson("""{ "Version": 1, "Quests": [ { "Id": "" }, null, { "Id": "a" } ] }""")!;

        Assert.Equal("a", Assert.Single(loaded.Quests).Id);
    }
}

public sealed class SaveFileTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "rpg-save-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void No_file_means_no_save()
    {
        var file = new SaveFile(Path.Combine(_folder, "save.json"));

        Assert.False(file.Exists);
        Assert.Null(file.TryRead());
    }

    [Fact]
    public void Write_creates_the_folder_and_reads_back()
    {
        var file = new SaveFile(Path.Combine(_folder, "sub", "save.json"));

        file.Write(new SaveData { Player = new PlayerSave { Health = 42 } });

        Assert.True(file.Exists);
        Assert.Equal(42, file.TryRead()!.Player.Health);
        Assert.False(File.Exists(file.Path + ".tmp"));
    }

    [Fact]
    public void Write_replaces_the_previous_save()
    {
        var file = new SaveFile(Path.Combine(_folder, "save.json"));
        file.Write(new SaveData { Player = new PlayerSave { Health = 10 } });

        file.Write(new SaveData { Player = new PlayerSave { Health = 20 } });

        Assert.Equal(20, file.TryRead()!.Player.Health);
    }

    [Fact]
    public void Corrupted_file_reads_as_null()
    {
        Directory.CreateDirectory(_folder);
        var file = new SaveFile(Path.Combine(_folder, "save.json"));
        File.WriteAllText(file.Path, "{ broken");

        Assert.Null(file.TryRead());
    }
}

public class SaveRulesTests
{
    [Fact]
    public void Can_save_when_alive_and_out_of_combat()
    {
        Assert.Null(SaveRules.WhyCannotSave(isDead: false, inCombat: false));
    }

    [Fact]
    public void Cannot_save_while_dead_or_in_combat()
    {
        Assert.NotNull(SaveRules.WhyCannotSave(isDead: true, inCombat: false));
        Assert.NotNull(SaveRules.WhyCannotSave(isDead: false, inCombat: true));
    }
}

public class RestoreTests
{
    private static Quest NewQuest() => new("q", "Quest", new KillObjective("skeleton", 5));

    [Fact]
    public void Restore_puts_quest_in_progress_with_kills()
    {
        Quest quest = NewQuest();
        QuestState? announced = null;
        quest.StateChanged += state => announced = state;

        quest.Restore(QuestState.InProgress, 3);

        Assert.Equal(QuestState.InProgress, quest.State);
        Assert.Equal(3, quest.Objective.Count);
        Assert.Equal(QuestState.InProgress, announced);
    }

    [Fact]
    public void Restored_quest_keeps_counting_kills()
    {
        Quest quest = NewQuest();
        quest.Restore(QuestState.InProgress, 4);

        quest.RegisterKill("skeleton");

        Assert.Equal(QuestState.ReadyToTurnIn, quest.State);
    }

    [Theory]
    [InlineData(QuestState.InProgress, 5, QuestState.ReadyToTurnIn, 5)]
    [InlineData(QuestState.InProgress, 99, QuestState.ReadyToTurnIn, 5)]
    [InlineData(QuestState.ReadyToTurnIn, 2, QuestState.InProgress, 2)]
    [InlineData(QuestState.Available, 3, QuestState.Available, 0)]
    [InlineData(QuestState.Completed, 0, QuestState.Completed, 5)]
    [InlineData(QuestState.InProgress, -4, QuestState.InProgress, 0)]
    public void Restore_fixes_inconsistent_saves(QuestState saved, int kills, QuestState expected, int expectedKills)
    {
        Quest quest = NewQuest();

        quest.Restore(saved, kills);

        Assert.Equal(expected, quest.State);
        Assert.Equal(expectedKills, quest.Objective.Count);
    }

    [Fact]
    public void Completed_quest_cannot_be_accepted_again_after_restore()
    {
        Quest quest = NewQuest();
        quest.Restore(QuestState.Completed, 5);

        Assert.False(quest.Accept());
    }

    [Theory]
    [InlineData(50, 50)]
    [InlineData(0, 1)]
    [InlineData(-10, 1)]
    [InlineData(500, 100)]
    public void Health_set_current_stays_alive_and_within_max(int value, int expected)
    {
        var health = new Health(100);

        health.SetCurrent(value);

        Assert.Equal(expected, health.Current);
        Assert.False(health.IsDead);
    }

    [Fact]
    public void Resource_set_current_is_clamped()
    {
        var pool = new ResourcePool(new ResourceRules { Max = 100f });

        pool.SetCurrent(250f);

        Assert.Equal(100f, pool.Current);
    }
}
