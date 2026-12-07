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

    static CapBarRow Row(string gain, double bar, int minute = 0, DateTime? end = null) =>
        new("BER/ENC/DRU", gain, bar, false, Now.AddMinutes(minute), end) { Place = "Kedge Keep D0", Zone = "Kedge Keep" };

    [Fact]
    public void TheStripsPlacesAreScaledDownToTheModelsBarAndTheRestIsOneUnnamedPart()
    {
        var past = CapFills.Since([Row("ding", 4), Row("bar", 30, 1), Row("bar", 70, 2)], "DRU", Now.AddMinutes(-1), false, 52);
        Assert.Equal(52, past.Parts.Sum(p => p.Percent), 6);   // the model's bar is the whole: the rows add up to more
        var short_ = CapFills.Since([Row("ding", 4), Row("bar", 30, 1)], "DRU", Now.AddMinutes(-1), false, 50);
        Assert.Equal(50, short_.Parts.Sum(p => p.Percent), 6);
        Assert.Equal("", short_.Parts[^1].Place);   // 16% played where no row holds it
        Assert.Equal(2, short_.Crawls);
    }

    [Fact]
    public void TheStripsWindowStartsAtTheClassesDingOrAtEveryRowForAFloorAndHasNoneWithNeither()
    {
        var rows = new[] { Row("bar", 60, -10, Now.AddMinutes(-5)), Row("ding", 5, 0, Now.AddMinutes(20)), Row("bar", 10, 21), Row("bar", 10, 22, null) with { Trio = "WAR/CLR/SHM" } };
        Assert.Equal(2, CapFills.Since(rows, "DRU", Now.AddMinutes(10), false, 15).Crawls);   // the ding's own crawl counts, what came before it doesn't
        Assert.Equal(3, CapFills.Since(rows, "DRU", null, true, 75).Crawls);                   // a floor: every row at the cap
        Assert.Empty(CapFills.Since(rows, "DRU", null, false, 0).Parts);                       // no ding, no floor: no places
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
}
