using System.Collections.Generic;
using RpgWowlike.Core.Progression;
using Xunit;

namespace RpgWowlike.Core.Tests;

public class LevelCurveTests
{
    [Fact]
    public void Each_level_costs_more_than_the_previous_one()
    {
        var curve = new LevelCurve { MaxLevel = 5, FirstLevelXp = 100, XpIncreasePerLevel = 50 };

        Assert.Equal(100, curve.XpToNextLevel(1));
        Assert.Equal(150, curve.XpToNextLevel(2));
        Assert.Equal(250, curve.XpToNextLevel(4));
        Assert.Equal(0, curve.XpToNextLevel(5));
    }

    [Theory]
    [InlineData(1, 200)]
    [InlineData(2, 220)]
    [InlineData(5, 280)]
    public void Scale_adds_the_per_level_amount_above_level_1(int level, int expected)
    {
        Assert.Equal(expected, LevelCurve.Scale(200, 20, level));
    }
}

public class ExperienceTests
{
    private static Experience Create() => new(new LevelCurve { MaxLevel = 5, FirstLevelXp = 100, XpIncreasePerLevel = 50 });

    [Fact]
    public void Starts_at_level_1_with_no_experience()
    {
        Experience experience = Create();

        Assert.Equal(1, experience.Level);
        Assert.Equal(0, experience.Xp);
        Assert.Equal(100, experience.XpToNextLevel);
    }

    [Fact]
    public void Reaching_the_goal_levels_up_and_keeps_the_rest()
    {
        Experience experience = Create();
        var levels = new List<int>();
        experience.LeveledUp += levels.Add;

        experience.Gain(80);
        Assert.Empty(levels);

        Assert.Equal(1, experience.Gain(40));
        Assert.Equal(2, experience.Level);
        Assert.Equal(20, experience.Xp);
        Assert.Equal(new[] { 2 }, levels);
    }

    [Fact]
    public void A_big_reward_can_pass_several_levels()
    {
        Experience experience = Create();
        var levels = new List<int>();
        experience.LeveledUp += levels.Add;

        Assert.Equal(2, experience.Gain(260));

        Assert.Equal(3, experience.Level);
        Assert.Equal(10, experience.Xp);
        Assert.Equal(new[] { 2, 3 }, levels);
    }

    [Fact]
    public void Experience_stops_at_the_max_level()
    {
        Experience experience = Create();

        experience.Gain(10_000);

        Assert.Equal(5, experience.Level);
        Assert.True(experience.IsMaxLevel);
        Assert.Equal(0, experience.Xp);
        Assert.Equal(0, experience.Gain(50));
        Assert.Equal(0, experience.Xp);
    }

    [Fact]
    public void Changed_fires_on_gain()
    {
        Experience experience = Create();
        int changes = 0;
        experience.Changed += () => changes++;

        experience.Gain(10);
        experience.Gain(0);

        Assert.Equal(1, changes);
    }

    [Theory]
    [InlineData(3, 40, 3, 40)]
    [InlineData(0, 50, 1, 50)]
    [InlineData(9, 50, 5, 0)]
    [InlineData(2, 999, 2, 149)]
    [InlineData(2, -5, 2, 0)]
    public void Restore_keeps_values_within_the_curve(int level, int xp, int expectedLevel, int expectedXp)
    {
        Experience experience = Create();
        bool leveledUp = false;
        experience.LeveledUp += _ => leveledUp = true;

        experience.Restore(level, xp);

        Assert.Equal(expectedLevel, experience.Level);
        Assert.Equal(expectedXp, experience.Xp);
        Assert.False(leveledUp);
    }
}
