using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>fill-cap-bar-before-kunark: what Campaign does with a trio before the next cap, and how full the cap's bar is.</summary>
public sealed class CapFillTests
{
    static readonly DateTime Now = new(2026, 11, 29, 12, 0, 0);
    static readonly IReadOnlyList<Expansion> List = Expansions.All;

    static CampaignRun Run(int n, string state, params string[] classes) =>
        new(n, 1, "Human", classes, state, 0, 1.0, [], []);

    static readonly string[] Ber = ["BER", "ENC", "DRU"], Rng = ["RNG", "ENC", "BST"];

    [Fact]
    public void ANonBuyerAt50On1210GetsTheBarsAnswerWithNoDayNoLegAndNoRouteTo55()
    {
        var notOwned = Ownership.ListFor(Expansions.All, [new ExpansionAnswer("Kunark", Owning.NotOwned)]);
        var after = new DateTime(2026, 12, 10, 12, 0, 0);
        var runs = new[] { Run(1, "done", Ber), Run(2, "next", Rng) };
        var fill = CapFills.For("BER/DRU/ENC", runs, 0, 50, notOwned, after)!;
        Assert.Equal(("levelsOn", "Kunark", 50, Owning.NotOwned), (fill.Plan, fill.Expansion, fill.Cap, fill.Owning));
        Assert.Null(fill.Day);
        var withBar = CapFills.WithBar(fill, (64, false, false));
        Assert.Equal("64%", withBar.BarWords);
        // the engine sends a non-buyer no leg, from Home's bar or a relevel's whole bar
        var rates = CapRoutes.Rates(Enumerable.Range(0, 3).Select(_ => new CapVisit("Kedge Keep D0", 30, 25, 1, 50) { Zone = "Kedge Keep", Difficulty = 0 }));
        Assert.NotEmpty(rates);
        Assert.Null(CapRoutes.Leg(withBar, RouteChoice.Fastest, 50, rates, 1, 2));
        Assert.Null(CapRoutes.Relevel(fill, RouteChoice.Fastest, 50, rates, 1, 2));
        // an assumed player's still has one
        var assumed = CapFills.WithBar(CapFills.For("BER/DRU/ENC", runs, 0, 50, List, Now)!, (64, false, false));
        Assert.NotNull(CapRoutes.Leg(assumed, RouteChoice.Fastest, 50, rates, 1, 2));
    }

    [Fact]
    public void ATrioCampaignPlaysNoMoreLevelsOn()
    {
        var runs = new[] { Run(1, "done", Ber), Run(2, "next", Rng) };
        var f = CapFills.For("BER/DRU/ENC", runs, 0, 50, List, Now)!;
        Assert.Equal("levelsOn", f.Plan);
        Assert.Null(f.Run);
    }

    [Fact]
    public void TheNextRunsTrioIsReincarnatedNextWithItsRunNumber()
    {
        var runs = new[] { Run(1, "done", Rng), Run(2, "next", Ber), Run(3, "planned", Rng) };
        var f = CapFills.For("BER/DRU/ENC", runs, 11, 50, List, Now)!;
        Assert.Equal("next", f.Plan);
        Assert.Equal(13, f.Run);   // the 11 played before the plan are added, as the page numbers runs
    }

    [Fact]
    public void ALaterRunsTrioIsReincarnatedLaterAndNoRunsIsNoPlan()
    {
        var runs = new[] { Run(1, "next", Rng), Run(2, "planned", Ber) };
        var f = CapFills.For("BER/DRU/ENC", runs, 0, 50, List, Now)!;
        Assert.Equal("later", f.Plan);
        Assert.Equal(2, f.Run);
        Assert.Equal("none", CapFills.For("BER/DRU/ENC", [], 0, 50, List, Now)!.Plan);
    }

    [Fact]
    public void NothingIsAnsweredFromTheNextCapsDayOrWithoutOne()
    {
        var runs = new[] { Run(1, "next", Ber) };
        Assert.Null(CapFills.For("BER/DRU/ENC", runs, 0, 50, List, new DateTime(2026, 12, 8)));
        Assert.Null(CapFills.For("BER/DRU/ENC", runs, 0, 50, [List[0]], Now));
        var f = CapFills.For("BER/DRU/ENC", runs, 0, 50, List, Now)!;
        Assert.Equal("Kunark", f.Expansion);
        Assert.Equal("2026-12-08", f.Day);
    }

    static CapBarRow Row(string gain, double bar, bool est = false, int minute = 0, DateTime? lost = null) =>
        new("BER/ENC/DRU", gain, bar, est, Now.AddMinutes(minute), lost);

    [Fact]
    public void TheBarIsWhatTheKeptRowsFilledSinceTheDingAtMost100()
    {
        var r = CapFills.Bar([Row("ding", 4), Row("bar", 30, minute: 1), Row("bar", 30, minute: 2), Row("lost", 90, minute: -9, lost: Now), Row("carried", 50)], "BER/DRU/ENC", [Now.AddMinutes(-60)]);
        Assert.Equal(64, r.Bar);
        Assert.False(r.Floor);
        Assert.Equal(100, CapFills.Bar([Row("bar", 70), Row("bar", 70)], "BER/DRU/ENC", [Now.AddMinutes(-60)]).Bar);
    }

    [Fact]
    public void TheBarIsWordedByTheEngineAndFullAt100()
    {
        var fill = new CapFill("levelsOn", null, 50, "Kunark", "2026-12-08");
        Assert.Equal("64%", CapFills.WithBar(fill, (64.2, false, false)).BarWords);
        Assert.Equal("<1%", CapFills.WithBar(fill, (0.3, false, false)).BarWords);
        Assert.Equal("99%", CapFills.WithBar(fill, (99.6, false, false)).BarWords);
        Assert.True(CapFills.WithBar(fill, (100, false, false)).Full);
        Assert.Null(CapFills.WithBar(fill, (null, false, false)).BarWords);
    }

    [Fact]
    public void ABarFromBeforeTheLatestDingIsNotCountedEvenWhenNothingMarksItLost()
    {
        // A first run's bar, then a journey ended at minute 10 (no /who confirmed the trio, so no row is lost): only what follows counts.
        var r = CapFills.Bar([Row("bar", 60, minute: 1), Row("bar", 20, minute: 12), Row("bar", 10, minute: 13)], "BER/DRU/ENC", [Now.AddMinutes(10)]);
        Assert.Equal(30, r.Bar);
        Assert.False(r.Floor);
        // A journey that ended inside the newest ding row's own visit is that ding: the row counts, the bar before it doesn't.
        var d = CapFills.Bar([Row("bar", 60, minute: 1), new CapBarRow("BER/ENC/DRU", "ding", 5, false, Now.AddMinutes(8), null, Now.AddMinutes(20)), Row("bar", 10, minute: 21)], "BER/DRU/ENC", [Now.AddMinutes(10)]);
        Assert.Equal(15, d.Bar);
    }

    [Fact]
    public void ACompletionXpStillEstimatedMarksTheBar()
    {
        Assert.True(CapFills.Bar([Row("bar", 12, true)], "BER/DRU/ENC", [Now.AddMinutes(-60)]).Estimated);
        Assert.False(CapFills.Bar([Row("bar", 12)], "BER/DRU/ENC", [Now.AddMinutes(-60)]).Estimated);
    }

    [Fact]
    public void ADingTheLogLacksMakesTheBarAFloorAndNothingSeenIsNoBar()
    {
        var floor = CapFills.Bar([Row("bar", 12)], "BER/DRU/ENC", []);
        Assert.Equal(12, floor.Bar);
        Assert.True(floor.Floor);
        Assert.True(CapFills.Bar([Row("ding", 3)], "BER/DRU/ENC", []).Floor == false);   // the ding is in the row
        var none = CapFills.Bar([], "BER/DRU/ENC", []);
        Assert.Null(none.Bar);
        Assert.Null(CapFills.Bar([Row("lost", 40, lost: Now)], "BER/DRU/ENC", [Now.AddMinutes(-60)]).Bar);
    }
}
