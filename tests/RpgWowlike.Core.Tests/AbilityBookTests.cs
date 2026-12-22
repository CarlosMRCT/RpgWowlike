using RpgWowlike.Core.Abilities;
using Xunit;

namespace RpgWowlike.Core.Tests;

public class AbilityBookTests
{
    private const int Strike = 0;
    private const int Charge = 1;

    private static AbilityBook CreateBook() => new(new[]
    {
        new AbilitySpec { Id = "strike", ResourceCost = 15, RequiresTarget = true, MaxRange = 3f },
        new AbilitySpec { Id = "charge", CooldownSeconds = 15f, RequiresTarget = true, MinRange = 8f, MaxRange = 25f },
    });

    private static AbilityContext TargetAt(float distance, int resource = 100) =>
        new(HasTarget: true, DistanceToTarget: distance, AvailableResource: resource);

    [Fact]
    public void Using_an_ability_starts_the_global_cooldown_for_all_of_them()
    {
        var book = CreateBook();

        Assert.Equal(AbilityStatus.Ready, book.TryUse(Strike, TargetAt(2f)));
        Assert.Equal(AbilityStatus.OnGlobalCooldown, book.Check(Strike, TargetAt(2f)));
        Assert.Equal(AbilityStatus.OnGlobalCooldown, book.Check(Charge, TargetAt(10f)));

        book.Tick(1.5f);
        Assert.Equal(AbilityStatus.Ready, book.Check(Strike, TargetAt(2f)));
    }

    [Fact]
    public void Own_cooldown_outlasts_the_global_cooldown()
    {
        var book = CreateBook();
        book.TryUse(Charge, TargetAt(10f));

        book.Tick(1.5f);
        Assert.Equal(AbilityStatus.OnCooldown, book.Check(Charge, TargetAt(10f)));
        Assert.Equal(13.5f, book.VisibleCooldown(Charge).Remaining, 3);

        book.Tick(13.5f);
        Assert.Equal(AbilityStatus.Ready, book.Check(Charge, TargetAt(10f)));
    }

    [Theory]
    [InlineData(5f, AbilityStatus.TooClose)]
    [InlineData(30f, AbilityStatus.OutOfRange)]
    [InlineData(12f, AbilityStatus.Ready)]
    public void Range_is_checked_against_min_and_max(float distance, AbilityStatus expected)
    {
        Assert.Equal(expected, CreateBook().Check(Charge, TargetAt(distance)));
    }

    [Fact]
    public void Reports_missing_target_and_missing_resource()
    {
        var book = CreateBook();

        Assert.Equal(AbilityStatus.NoTarget, book.Check(Strike, new AbilityContext(false, 0f, 100)));
        Assert.Equal(AbilityStatus.NotEnoughResource, book.Check(Strike, TargetAt(2f, resource: 10)));
    }

    [Fact]
    public void A_failed_use_starts_no_cooldown()
    {
        var book = CreateBook();

        Assert.Equal(AbilityStatus.NotEnoughResource, book.TryUse(Strike, TargetAt(2f, resource: 0)));
        Assert.True(book.GlobalCooldown.IsReady);
    }
}

public class AbilityLevelTests
{
    [Fact]
    public void Ability_is_not_learned_below_its_required_level()
    {
        var book = new AbilityBook(new[] { new AbilitySpec { Id = "mortal_strike", RequiredLevel = 2 } });

        Assert.Equal(AbilityStatus.NotLearned, book.TryUse(0, new AbilityContext(false, 0f, 100, Level: 1)));
        Assert.True(book.GlobalCooldown.IsReady);
        Assert.Equal(AbilityStatus.Ready, book.Check(0, new AbilityContext(false, 0f, 100, Level: 2)));
    }
}
