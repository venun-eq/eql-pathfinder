using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>route-past-ding: the route's leg past the ding, from the bar now to full (docs/specs/route-past-ding.md).</summary>
public sealed class CapRouteTests
{
    static readonly DateTime Now = new(2026, 11, 29, 12, 0, 0);
    const string Trio = "BER/DRU/ENC";

    static CapVisit V(string place, double minutes, double bar, double penalty = 1, double t5 = 0) =>
        new(place, minutes, bar, penalty, t5) { Zone = place[..^3], Difficulty = place[^1] - (char)48 };

    // Kedge: 30 min fills 25% of a rank-0 bar (2 h a bar), 100 Major-eq/h. Guk: 60 min fills 25% (4 h a bar), 300 Major-eq/h.
    static IReadOnlyList<CapRate> Rates() => CapRoutes.Rates([
        V("Kedge Keep D0", 30, 25, 1, 50), V("Kedge Keep D0", 30, 25, 1, 50), V("Kedge Keep D0", 30, 25, 1, 50),
        V("Gukbottom D4", 60, 25, 1, 300), V("Gukbottom D4", 60, 25, 1, 300), V("Gukbottom D4", 60, 25, 1, 300)]);

    static CapFill Fill(string plan, double? bar = null, bool floor = false) =>
        CapFills.WithBar(new CapFill(plan, plan == "next" ? 13 : null, 50, "Kunark", "2026-12-08"), (bar, false, floor));

    [Fact]
    public void ARateIsHoursForAWholeBarAtRank0FromHowFastEachVisitFilledIt()
    {
        var kedge = Rates().Single(r => r.Place == "Kedge Keep D0");
        Assert.Equal(2, kedge.HoursPerBar, 6);
        Assert.Equal(3, kedge.Crawls);
        Assert.Equal(100, kedge.T5PerHour, 6);
        // a trio with a rank-1 penalty (2x bar) that filled 12.5% in 30 min filled 25% of a rank-0 bar: the same 2 h a bar
        Assert.Equal(2, CapRoutes.Rates([V("A D0", 30, 12.5, 2)]).Single().HoursPerBar, 6);
        // a visit with no bar, or too short to rate, is no rate
        Assert.Empty(CapRoutes.Rates([V("A D0", 30, 0), V("A D0", 2, 20)]));
    }

    [Fact]
    public void FastestFillsTheBarAtTheQuickestPlaceForWhatIsLeftAtTheTriosXp()
    {
        var leg = CapRoutes.Leg(Fill("levelsOn", 64), RouteChoice.Fastest, 50, Rates(), 1.3, 2)!;
        Assert.Equal("Kedge Keep D0", leg.Place);
        Assert.Equal(0.36 * 2 * 1.3, leg.Hours!.Value, 6);   // 36% left, 2 h a bar at rank 0, the trio's bar 1.3x
        Assert.False(leg.AtMost);
        Assert.Equal(64, leg.From);
        Assert.Equal(0, leg.Moves);
        Assert.Equal(3, leg.Crawls);
    }

    [Fact]
    public void MostMotesFillsItWhereTheMotesAreAndBalancedTradesTheTwo()
    {
        Assert.Equal("Gukbottom D4", CapRoutes.Leg(Fill("levelsOn", 64), RouteChoice.MostMotes, 50, Rates(), 1, 2)!.Place);
        // Balanced prices an hour at twice the farm rate (100): Guk's extra 2 h earn 200 more Major-eq a bar... per hour 300 vs 100 (200 over the price)
        Assert.Equal("Gukbottom D4", CapRoutes.Leg(Fill("levelsOn", 64), RouteChoice.Balanced, 50, Rates(), 1, 2)!.Place);
        var slow = CapRoutes.Rates([V("Kedge Keep D0", 30, 25, 1, 50), V("Kedge Keep D0", 30, 25, 1, 50), V("Kedge Keep D0", 30, 25, 1, 50), V("Slow D4", 60, 25, 1, 90), V("Slow D4", 60, 25, 1, 90), V("Slow D4", 60, 25, 1, 90)]);
        Assert.Equal("Kedge Keep D0", CapRoutes.Leg(Fill("levelsOn", 64), RouteChoice.Balanced, 50, slow, 1, 2)!.Place);   // 90 an hour is under the 100 an hour costs
    }

    [Theory]
    [InlineData("levelsOn", true)]
    [InlineData("later", true)]
    [InlineData("none", true)]
    [InlineData("next", false)]
    public void EveryTrioStillBeingPlayedHasALegButOneReincarnatedNext(string plan, bool has) =>
        Assert.Equal(has, CapRoutes.Leg(Fill(plan, 40), RouteChoice.Fastest, 50, Rates(), 1, 2) != null);

    [Fact]
    public void AFullBarHasNoLegAndFromTheNextCapsDayNothingIsAnswered()
    {
        Assert.Null(CapRoutes.Leg(Fill("levelsOn", 100), RouteChoice.Fastest, 50, Rates(), 1, 2));
        Assert.Null(CapFills.For(Trio, [], 0, 50, Expansions.All, new DateTime(2026, 12, 8)));   // no CapFill, so none to carry a leg
    }

    [Fact]
    public void TheDingNotReadMakesItAtMostFromTheFloorAndNothingSeenIsTheWholeBarAtMostWithNoMark()
    {
        var floor = CapRoutes.Leg(Fill("levelsOn", 12, floor: true), RouteChoice.Fastest, 50, Rates(), 1, 2)!;
        Assert.True(floor.AtMost);
        Assert.Equal(0.88 * 2, floor.Hours!.Value, 6);
        Assert.Equal(12, floor.From);
        var none = CapRoutes.Leg(Fill("levelsOn"), RouteChoice.Fastest, 50, Rates(), 1, 2)!;
        Assert.True(none.AtMost);
        Assert.Equal(2, none.Hours!.Value, 6);
        Assert.Null(none.From);   // no mark on the strip
    }

    [Fact]
    public void NoNumbersAtFiftyForAnyPlaceIsALegWithNoHoursNeverZero()
    {
        var leg = CapRoutes.Leg(Fill("levelsOn", 40), RouteChoice.Fastest, 50, [], 1, 2)!;
        Assert.True(leg.NoNumbers);
        Assert.Null(leg.Hours);
        Assert.Null(leg.Place);
    }

    [Fact]
    public void AReleveledTrioFillsTheWholeBarFromTheDingAndOnlyOneThatLevelsOnHasTheLine()
    {
        var relevel = new CapFill("levelsOn", null, 50, "Kunark", "2026-12-08");
        var leg = CapRoutes.Relevel(relevel, RouteChoice.Fastest, 50, Rates(), 1.5, 2)!;
        Assert.Equal("Kedge Keep D0", leg.Place);
        Assert.Equal(2 * 1.5, leg.Hours!.Value, 6);
        Assert.False(leg.AtMost);
        Assert.Null(CapRoutes.Relevel(relevel with { Plan = "later", Run = 20 }, RouteChoice.Fastest, 50, Rates(), 1, 2));
        Assert.Null(CapRoutes.Relevel(relevel with { Plan = "next", Run = 13 }, RouteChoice.Fastest, 50, Rates(), 1, 2));
    }

    [Fact]
    public void WhatWasFilledSinceTheDingIsKeptByPlaceAndDifficultyWithItsCrawlsAndHours()
    {
        CapBarRow R(string gain, double bar, string place, double minutes, int at) =>
            new(Trio, gain, bar, false, Now.AddMinutes(at)) { Place = place, Minutes = minutes };
        var since = CapFills.Since([R("ding", 4, "Kedge Keep D0", 6, 0), R("bar", 20, "Kedge Keep D0", 30, 10), R("bar", 40, "Gukbottom D4", 60, 100), R("lost", 90, "X D0", 99, -50)], "BER", Now.AddMinutes(-60), false, 64);
        Assert.Equal(3, since.Crawls);
        Assert.Equal(96 / 60.0, since.Hours, 6);
        Assert.Collection(since.Parts,
            a => { Assert.Equal("Kedge Keep D0", a.Place); Assert.Equal(24, a.Percent, 6); Assert.Equal(2, a.Crawls); },   // two visits at one place are one part
            b => { Assert.Equal("Gukbottom D4", b.Place); Assert.Equal(40, b.Percent, 6); });
    }

    [Fact]
    public void ATrioThatLevelsOnBanksItsXpPastTheDingSoATokenRunIsPricedAsTheBarItFills()
    {
        Assert.True(CapRoutes.BanksPastCap(new CapFill("levelsOn", null, 50, "Kunark", "2026-12-08")));
        Assert.False(CapRoutes.BanksPastCap(new CapFill("next", 13, 50, "Kunark", "2026-12-08")));
        Assert.False(CapRoutes.BanksPastCap(new CapFill("later", 20, 50, "Kunark", "2026-12-08")));
        Assert.False(CapRoutes.BanksPastCap(null));
        var inputs = new RouteInputs { Choice = RoutePrefs.Fastest, BanksPastCap = true };
        Assert.True(RouteStrategies.Resolve(inputs).Ask(inputs).BanksPastCap);
        Assert.False(RouteStrategies.Resolve(inputs with { BanksPastCap = false }).Ask(inputs with { BanksPastCap = false }).BanksPastCap);
    }

    [Fact]
    public void ATokenRunAfterTheDingSaysItsXpFillsTheBarNeverBanked()
    {
        var run = new RouteCrawl("Gukbottom D4", 4, 50, 0.2, 10, 0.4, "your visits", Ding: true);
        Assert.Equal("One run at 50, after the ding · its XP fills 50's bar", RouteShape.RunLegWords(run, true, 50));
        Assert.Equal("One run at 50, after the ding", RouteShape.RunLegWords(run, false, 50));
    }
}
