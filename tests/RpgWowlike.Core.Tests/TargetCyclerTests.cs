using System.Collections.Generic;
using System.Numerics;
using RpgWowlike.Core.Targeting;
using Xunit;

namespace RpgWowlike.Core.Tests;

public class TargetCyclerTests
{
    private sealed record Dummy(string Name, Vector3 Position);

    private static readonly Dummy Near = new("near", new Vector3(2, 0, 0));
    private static readonly Dummy Middle = new("middle", new Vector3(0, 0, 5));
    private static readonly Dummy Far = new("far", new Vector3(-9, 0, 0));
    private static readonly Dummy OutOfRange = new("out", new Vector3(50, 0, 0));

    private static readonly List<Dummy> All = new() { Far, OutOfRange, Near, Middle };

    private static Dummy? Next(Dummy? current, IEnumerable<Dummy>? candidates = null) =>
        TargetCycler.Next(candidates ?? All, d => d.Position, Vector3.Zero, current, maxRange: 20f);

    [Fact]
    public void Without_target_picks_the_nearest()
    {
        Assert.Same(Near, Next(null));
    }

    [Fact]
    public void Cycles_from_nearest_to_farthest_and_wraps_around()
    {
        Assert.Same(Middle, Next(Near));
        Assert.Same(Far, Next(Middle));
        Assert.Same(Near, Next(Far));
    }

    [Fact]
    public void Ignores_candidates_out_of_range()
    {
        var onlyFarAway = new List<Dummy> { OutOfRange };

        Assert.Null(Next(null, onlyFarAway));
    }

    [Fact]
    public void Current_target_out_of_range_restarts_at_the_nearest()
    {
        Assert.Same(Near, Next(OutOfRange));
    }

    [Fact]
    public void Single_candidate_stays_selected()
    {
        var single = new List<Dummy> { Middle };

        Assert.Same(Middle, Next(Middle, single));
    }

    [Fact]
    public void No_candidates_returns_null()
    {
        Assert.Null(Next(null, new List<Dummy>()));
    }
}
