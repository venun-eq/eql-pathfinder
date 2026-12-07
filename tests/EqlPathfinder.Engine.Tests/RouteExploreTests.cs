using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>Tries and See the world (docs/specs/routes-explore.md), engine part: what each picks, when, and the words a page shows as they are.</summary>
public class RouteExploreTests
{


    /// <summary>Levels 20 to 29 at D4, each place read (name, hours a level, your visits, shared visits).</summary>
    private static RouteInputs Inputs(IEnumerable<(string Place, double Hours, int Own, int Shared)> places, string choice = RoutePrefs.Balanced, bool tries = true, string seed = "relevel-1")
    {
        var cells = new List<RouteCell>();
        foreach (var (place, hours, own, shared) in places)
            for (int l = 20; l < 30; l++) cells.Add(new RouteCell(l, 4, place, hours, 100, own, shared, own == 0 ? 0 : 1));
        return new RouteInputs { From = 20, To = 30, FarmRate = 100, Farmed = [3, 4], CellsRevision = "r", Cells = cells, Choice = choice, Try = tries, TrySeed = seed, FitToken = false };
    }

    private static readonly (string, double, int, int) Home = ("Home D4", 0.5, 5, 5);

    [Fact]
    public void ARouteWithTheSwitchOnTriesAPlaceWithFewVisitsAtTheRoutesDifficultyAndSaysSoWithItsPrice()
    {
        var on = RouteAnswers.RouteFor(Inputs([Home, ("Lost Place D4", 0.505, 0, 1)]));
        var off = RouteAnswers.RouteFor(Inputs([Home, ("Lost Place D4", 0.505, 0, 1)], tries: false));
        Assert.NotNull(on.Try);
        Assert.Equal("Lost Place D4", on.Try!.Place);
        Assert.Equal((20, 30), (on.Try.From, on.Try.To));
        Assert.Equal("a try: 1 visit so far (players who share)", on.Try.Words);
        Assert.Equal("≈ +3 min", on.Try.Price);
        Assert.Equal("+3 min this relevel", on.Try.SwitchPrice);
        Assert.Contains("is a try: 1 visit so far, so its time is a rough guess.", on.Try.Rough);
        Assert.Equal(off.Hours + on.Try.ExtraHours, on.Hours, 6);
        var leg = Assert.Single(on.Stops);
        Assert.True(leg.Try);
        Assert.Equal("a try: 1 visit so far (players who share)", leg.TryWords);
        Assert.Equal("≈ +3 min", leg.Price);
        Assert.True(Assert.Single(on.Strip).Try);
        Assert.Null(off.Try);
        Assert.False(Assert.Single(off.Stops).Try);
    }

    [Fact]
    public void ATryThatCostsNothingShowsNoPrice()
    {
        var a = RouteAnswers.RouteFor(Inputs([Home, ("Lost Place D4", 0.5, 0, 1)]));
        Assert.NotNull(a.Try);
        Assert.Null(a.Try!.Price);
        Assert.Null(a.Try.SwitchPrice);
    }

    [Fact]
    public void APlaceNobodyHasBeenToIsNeverATry()
    {
        var a = RouteAnswers.RouteFor(Inputs([Home, ("Lost Place D4", 0.5, 0, 0)]));
        Assert.Null(a.Try);
    }

    [Fact]
    public void ATryKeepsTheDifficultyTheRoutePlays()
    {
        var cells = Inputs([Home]).Cells.Concat(Enumerable.Range(20, 10).Select(l => new RouteCell(l, 3, "Lost Place D3", 0.5, 100, 0, 1, 0))).ToList();
        Assert.Null(RouteAnswers.RouteFor(Inputs([Home]) with { Cells = cells }).Try);
    }

    [Fact]
    public void ATryCostsAtMost15MinutesAndOnFastestAtMost5()
    {
        var places = new[] { Home, ("Lost Place D4", 0.55, 0, 1) };   // 30 min over 10 levels
        Assert.Null(RouteAnswers.RouteFor(Inputs(places)).Try);
        places = [Home, ("Lost Place D4", 0.515, 0, 1)];            // 9 min
        Assert.NotNull(RouteAnswers.RouteFor(Inputs(places)).Try);
        Assert.Null(RouteAnswers.RouteFor(Inputs(places, RoutePrefs.Fastest)).Try);
        Assert.NotNull(RouteAnswers.RouteFor(Inputs([Home, ("Lost Place D4", 0.504, 0, 1)], RoutePrefs.Fastest)).Try);
    }

    private static string TryOf(IEnumerable<(string, double, int, int)> places, int from = 20) =>
        RouteAnswers.RouteFor(Inputs(places) with { From = from }).Try?.Place ?? "none";

    [Fact]
    public void TheDrawHoldsStillWhenTheLevelMovesOrACandidateIsAddedElsewhere()
    {
        (string, double, int, int)[] ab = [Home, ("Lost Place D4", 0.505, 0, 1), ("Other Place D4", 0.505, 1, 0)];
        string first = TryOf(ab);
        Assert.NotEqual("none", first);
        foreach (int from in new[] { 21, 23, 26 }) Assert.Equal(first, TryOf(ab, from));   // a ding does not move it
        Assert.Equal(first, TryOf(ab.Reverse().ToArray()));                                 // nor does the list's order
        // A candidate added elsewhere changes the pick only to itself, never to the other old one.
        foreach (var extra in new[] { "Alpha D4", "Beta D4", "Gamma D4", "Delta D4" })
        {
            string withExtra = TryOf([.. ab, (extra, 0.505, 0, 2)]);
            Assert.True(withExtra == first || withExtra == extra, $"{extra} moved the pick to {withExtra}");
            Assert.Equal(withExtra, TryOf([.. ab, (extra, 0.505, 0, 2)], 24));
        }
        Assert.NotEqual(Inputs(ab).Key, Inputs(ab, tries: false).Key);
    }

    [Fact]
    public void ATryAlreadyPlayedThisRelevelIsTheRelevelsOneTry()
    {
        (string, double, int, int)[] places = [Home, ("Lost Place D4", 0.505, 0, 1)];
        Assert.NotNull(RouteAnswers.RouteFor(Inputs(places)).Try);
        Assert.Null(RouteAnswers.RouteFor(Inputs(places) with { TryPlayed = true }).Try);
        Assert.NotEqual(Inputs(places).Key, (Inputs(places) with { TryPlayed = true }).Key);
        // The fact: a closed crawl of this relevel at a place that had under 3 visits at each of its levels before the relevel.
        var before = Enumerable.Range(20, 10).Select(l => new RouteCell(l, 4, "Lost Place D4", 0.5, 100, 1, 1, 1)).ToList();
        var (played, held) = RouteExplore.TryOf([new PlayedCrawl("Lost Place D4", 21, 24)], before, (_, _) => null);
        Assert.True(played);
        Assert.Equal(new RouteTryHeld("Lost Place D4", 4, 21, 24, 2, "your visits and players who share"), held);
        Assert.Equal(26, RouteExplore.TryOf([new PlayedCrawl("Lost Place D4", 21, 24)], before, (_, _) => 26).Held!.To);   // the draw's levels, when they are remembered
        Assert.False(RouteExplore.TryOf([new PlayedCrawl("Home D4", 21, 24)], before, (_, _) => null).Played);              // no cell: not a place with few visits
        Assert.False(RouteExplore.TryOf([new PlayedCrawl("Lost Place D3", 21, 24)], before, (_, _) => null).Played);        // another difficulty
        Assert.False(RouteExplore.TryOf([], before, (_, _) => null).Played);
        // A known place with a long leg is no try: 4-6 visits a level before, however many crawls the leg has now.
        var known = Enumerable.Range(20, 10).Select(l => new RouteCell(l, 4, "Home D4", 0.5, 100, 2, 2 + l % 3, 1)).ToList();
        Assert.False(RouteExplore.TryOf([new PlayedCrawl("Home D4", 20, 30)], known, (_, _) => null).Played);
        // One well-covered level in the leg is enough: it is not the try's shape.
        var mixed = before.Select(c => c.Level == 22 ? c with { OwnVisits = 4 } : c).ToList();
        Assert.False(RouteExplore.TryOf([new PlayedCrawl("Lost Place D4", 21, 24)], mixed, (_, _) => null).Played);
    }

    [Fact]
    public void ACrawlThatRunsPastTheTrysEndIsStillTheTry()
    {
        // The try drew 21-24; the player kept crawling to 26. Levels 24-25 had no cell before (or 3+ visits): they are past the try, so the crawl is still it.
        var thin = Enumerable.Range(21, 3).Select(l => new RouteCell(l, 4, "Lost Place D4", 0.5, 100, 1, 1, 1)).ToList();
        var crawl = new PlayedCrawl("Lost Place D4", 21, 26);
        var (played, held) = RouteExplore.TryOf([crawl], thin, (_, _) => 24);
        Assert.True(played);
        Assert.Equal(26, held!.To);
        var known = thin.Concat(Enumerable.Range(24, 2).Select(l => new RouteCell(l, 4, "Lost Place D4", 0.5, 100, 2, 2, 1))).ToList();
        Assert.True(RouteExplore.TryOf([crawl], known, (_, _) => 24).Played);
        Assert.False(RouteExplore.TryOf([crawl], known.Where(c => c.Level != 21).ToList(), (_, _) => 24).Played);   // no thin cell where it began: not a try
    }

    [Fact]
    public void AHeldTrySaysTheVisitsItHasNow()
    {
        (string, double, int, int)[] places = [Home, ("Lost Place D4", 0.505, 1, 1)];   // 2 visits now: the player has been there since the relevel
        var held = new RouteTryHeld("Lost Place D4", 4, 21, 24, 1, "players who share");   // the count from before is for the thin check only
        var a = RouteAnswers.RouteFor(Inputs(places) with { From = 21, TryPlayed = true, TryHeld = held });
        Assert.Equal("a try: 2 visits so far (your visits and players who share)", a.Try!.Words);
    }


    /// <summary>The wiring, from facts alone: no answer drawn first, as after a restart. Kedge Keep D2 was crawled once at 35 by the finished relevel (1 visit: thin), so the crawl is the try.</summary>
    [Fact]
    public Task TheTryStateComesFromFactsAlone() => RouteOneAnswerTests.WithTheReportsRelevel(async svc =>
    {
        var inputs = await svc.Query(s => s.RouteInputsFor(null, (35, 50)));
        Assert.True(inputs.TryPlayed);
        Assert.Equal("Kedge Keep D2", inputs.TryHeld!.Place);                          // held while from < its end
        Assert.True(inputs.TryHeld.To >= 36);
        var past = await svc.Query(s => s.RouteInputsFor(null, (inputs.TryHeld.To, 50)));
        Assert.True(past.TryPlayed);
        Assert.Null(past.TryHeld);                                                     // its levels are done
        // Another choice's card or a look's shorter range drawn first changes nothing: the end is the saved choice's draw, not what was last drawn in memory.
        _ = await svc.Query(s => s.RouteAnswerFor(null, (35, 40)));
        _ = await svc.Query(s => s.RouteAnswerFor(new RoutePrefs { Choice = RoutePrefs.Fastest }));
        var again = await svc.Query(s => s.RouteInputsFor(null, (35, 50)));
        Assert.Equal(inputs.TryHeld, again.TryHeld);
    });
    [Fact]
    public void APlayedTryIsHeldForTheRestOfItsLevelsAndNoSecondOneIsDrawn()
    {
        (string, double, int, int)[] places = [Home, ("Lost Place D4", 0.505, 2, 1), ("Other D4", 0.505, 0, 1)];   // Lost Place has 3 visits now: no longer thin
        var held = new RouteTryHeld("Lost Place D4", 4, 21, 24, 1, "players who share");
        foreach (int at in new[] { 21, 22, 23 })
        {
            var a = RouteAnswers.RouteFor(Inputs(places) with { From = at, TryPlayed = true, TryHeld = held });
            Assert.NotNull(a.Try);
            Assert.Equal("Lost Place D4", a.Try!.Place);
            Assert.Equal("21–24", a.Try.Range);
            Assert.Equal("a try: 3 visits so far (your visits and players who share)", a.Try.Words);   // the visits now, not the 1 from before
            Assert.True(a.Stops[0].Try);
            Assert.Equal(24, a.Stops[0].To);
        }
        Assert.Null(RouteAnswers.RouteFor(Inputs(places) with { From = 24, TryPlayed = true, TryHeld = held }).Try);   // its levels are done
        Assert.Null(RouteAnswers.RouteFor(Inputs(places) with { From = 22, TryPlayed = true }).Try);                    // played and done: no second
        Assert.Null(RouteAnswers.RouteFor(Inputs(places, tries: false) with { From = 22, TryPlayed = true, TryHeld = held }).Try);
        Assert.NotEqual(Inputs(places).Key, (Inputs(places) with { TryHeld = held }).Key);
    }

    [Fact]
    public void ATryCrawlThatDingsMidCrawlKeepsItsTag()
    {
        var route = RouteAnswers.RouteFor(Inputs([Home, ("Lost Place D4", 0.505, 0, 1)]));   // the try is 20-30
        var now = NowAnswers.Of(new NowInputs("k", [], 40, route));
        Assert.Null(now.TryFor("Lost Place", 4, 30));                                         // by the level reached, it has dropped
        Assert.NotNull(now.TryForCrawl("Lost Place", 4, 29, 30));                             // by where the crawl started, it has not
        Assert.Null(now.TryForCrawl("Lost Place", 4, 30, 30));
        Assert.NotNull(now.TryForCrawl("Lost Place", 4, null, 25));
    }

    [Fact]
    public void ATrysVisitsAreTheLowestAcrossItsLevels()
    {
        var cells = Inputs([Home]).Cells.Concat(Enumerable.Range(20, 10).Select(l => new RouteCell(l, 4, "Lost Place D4", 0.505, 100, 0, l == 20 ? 2 : 1, 1))).ToList();
        var t = RouteAnswers.RouteFor(Inputs([Home]) with { Cells = cells }).Try!;
        Assert.Equal(1, t.Visits);
        Assert.Equal("a try: 1 visit so far (players who share)", t.Words);
    }

    [Fact]
    public void ATrysRatesAreRoughAndAKnownLegsAreNot()
    {
        var on = RouteAnswers.RouteFor(Inputs([Home, ("Lost Place D4", 0.505, 0, 1)]));
        Assert.True(on.Stops.Single().RatesRough);
        Assert.False(RouteAnswers.RouteFor(Inputs([Home])).Stops.Single().RatesRough);
    }

    [Fact]
    public void TheCardsKeepTheTry()
    {
        var a = RouteAnswers.RouteFor(Inputs([Home, ("Lost Place D4", 0.505, 0, 1)]));
        Assert.Equal("Lost Place D4", a.Card.Plan.Legs.Single().Place);
    }

    [Fact]
    public void SeeTheWorldPicksTheFewestOfYourVisitsWithinHalfAsLongAgainAndTagsEachLeg()
    {
        var a = RouteAnswers.RouteFor(Inputs([Home, ("Fresh D4", 0.55, 0, 4), ("Slow D4", 0.9, 0, 4)], RoutePrefs.SeeTheWorld));
        Assert.Equal("See the world", a.Name);
        Assert.Null(a.Try);
        var leg = Assert.Single(a.Stops);
        Assert.Equal("Fresh D4", leg.Place);
        Assert.Equal("new to you", leg.Know);
        Assert.Equal("+30 min against Home", leg.Price);
        Assert.Equal("mix", a.World!.Kind);
        Assert.Equal("Places you've been least, at Balanced's difficulties", a.World.CardWords);
        Assert.StartsWith("0.5 h longer and ", a.World.VsBalanced);
        Assert.EndsWith(" than Balanced", a.World.VsBalanced);
    }

    [Fact]
    public void SeeTheWorldBreaksTiesToTheQuickerAndCountsYourVisitsOnly()
    {
        var a = RouteAnswers.RouteFor(Inputs([Home, ("A D4", 0.6, 1, 9), ("B D4", 0.55, 1, 0)], RoutePrefs.SeeTheWorld));
        Assert.Equal("B D4", a.Stops.Single().Place);
        Assert.Equal("been once", a.Stops.Single().Know);
    }

    [Theory]
    [InlineData(0, "new to you")]
    [InlineData(1, "been once")]
    [InlineData(2, "been twice")]
    [InlineData(9, "been 9 times")]
    public void TheWordsForHowWellYouKnowAPlace(int own, string words) => Assert.Equal(words, RouteExplore.KnowWords(own));

    [Fact]
    public void WhereYouKnowEveryPlaceSeeTheWorldIsBalancedsRouteAndSaysWhy()
    {
        var places = new[] { ("Home D4", 0.5, 9, 9), ("Other D4", 0.6, 3, 3) };
        var world = RouteAnswers.RouteFor(Inputs(places, RoutePrefs.SeeTheWorld));
        var balanced = RouteAnswers.RouteFor(Inputs(places, RoutePrefs.Balanced, tries: false));
        Assert.Equal("known", world.World!.Kind);
        Assert.Equal("You know every place with numbers at 20–30: Balanced's route", world.World.CardWords);
        Assert.StartsWith("Every place with numbers at these levels has 3 or more of your visits", world.World.Why);
        Assert.Equal("See the world (Balanced's places for now)", world.World.RouteLine);
        Assert.Equal(balanced.Hours, world.Hours, 6);
        var leg = Assert.Single(world.Stops);
        Assert.Equal("been 9 times", leg.Know);
        Assert.Equal("nothing newer to you has numbers here", leg.Note);
    }

    [Fact]
    public void WhereNothingIsYoursYetSeeTheWorldIsBalancedsRouteForNow()
    {
        var places = new[] { ("Home D4", 0.5, 0, 6), ("Other D4", 0.6, 0, 6) };
        var world = RouteAnswers.RouteFor(Inputs(places, RoutePrefs.SeeTheWorld));
        Assert.Equal("new", world.World!.Kind);
        Assert.Equal("Everywhere is new to you yet: Balanced's route for now", world.World.CardWords);
        Assert.Equal("Home D4", world.Stops.Single().Place);
        Assert.Equal("new to you", world.Stops.Single().Know);
    }

    [Fact]
    public void SeeTheWorldNeverPicksAPlaceNobodyHasBeen()
    {
        var places = new[] { Home, ("Lost Place D4", 0.4, 0, 0) };
        Assert.Equal("Home D4", RouteAnswers.RouteFor(Inputs(places, RoutePrefs.SeeTheWorld)).Stops.Single().Place);
    }

    [Fact]
    public void TheFifthCardIsMeasuredAgainstBalancedAsShownAndTheOtherThreeAreUnchanged()
    {
        var inputs = Inputs([Home, ("Fresh D4", 0.55, 0, 4), ("Lost Place D4", 0.515, 0, 1)]);
        var three = RouteStrategies.Cards.Select(c => RouteAnswers.RouteFor(inputs with { Choice = c.Word })).ToList();
        var world = RouteAnswers.RouteFor(inputs with { Choice = RoutePrefs.SeeTheWorld });
        var cards = RouteCards.Of(three, world);
        var balanced = three.Single(a => a.Choice == RoutePrefs.Balanced);
        Assert.NotNull(balanced.Try);   // the Balanced card shown has its try on, at a price that cannot round away
        Assert.True(balanced.Try!.ExtraHours >= 0.1);
        Assert.Equal(3, cards.Cards.Count);
        Assert.Equal(RoutePrefs.SeeTheWorld, cards.World!.Choice);
        double dh = world.Card.Hours - balanced.Card.Hours, dt = world.Card.T5 - balanced.Card.T5;
        Assert.Equal(RouteExplore.VsWords(dh, dt), cards.World.Less);
        Assert.Null(RouteCards.Of(three).World);
    }

    [Fact]
    public void ThePriceLineSaysEachNumbersOwnWay()
    {
        Assert.Equal("0.7 h longer and 32 Major-eq less than Balanced", RouteExplore.VsWords(0.7, -32));
        Assert.Equal("0.7 h quicker and 32 Major-eq more than Balanced", RouteExplore.VsWords(-0.7, 32));
        Assert.Equal("the same as Balanced", RouteExplore.VsWords(0.01, 0.2));
        Assert.Equal("0.7 h longer and 32 Major-eq more than Balanced", RouteExplore.VsWords(0.7, 32));
    }

    [Fact]
    public void SeeTheWorldIsASavedChoiceAndTheTrySwitchIsSavedWithIt()
    {
        Assert.True(RoutePrefs.KnownChoice(RoutePrefs.SeeTheWorld));
        Assert.Equal(RoutePrefs.SeeTheWorld, RouteShape.InForce(new RoutePrefs { Choice = RoutePrefs.SeeTheWorld }, 0));
        Assert.True(new RoutePrefs().Try);
        var off = new RoutePrefs { Choice = RoutePrefs.Balanced, Try = false };
        Assert.False(RouteCode.Decode(RouteCode.Encode(off), 50)!.Try);
        Assert.True(RouteCode.Decode(RouteCode.Encode(off with { Try = true }), 50)!.Try);
        Assert.DoesNotContain("try", RouteCode.Encode(off with { Try = true }));
    }

    [Fact]
    public void TheNowAnswerCarriesTheTryAndTagsItsStop()
    {
        var route = RouteAnswers.RouteFor(Inputs([Home, ("Lost Place D4", 0.505, 0, 1)]));
        var now = NowAnswers.Of(new NowInputs("k", [], 30, route));
        Assert.Equal(route.Try, now.Try);
        Assert.True(now.Next[0].Try);
        Assert.Equal("≈ +3 min", now.Next[0].Price);
        Assert.Null(NowAnswers.Of(new NowInputs("k", [], 30, null)).Try);
    }

    [Fact]
    public void TheNowAnswerSaysWhetherThisCrawlIsTheTry()
    {
        var route = RouteAnswers.RouteFor(Inputs([Home, ("Lost Place D4", 0.505, 0, 1)]));
        var now = NowAnswers.Of(new NowInputs("k", [], 30, route));
        Assert.Equal(route.Try, now.TryFor("Lost Place", 4, 25));
        Assert.Null(now.TryFor("Lost Place", 3, 25));    // another difficulty
        Assert.Null(now.TryFor("Home", 4, 25));          // another place
        Assert.Null(now.TryFor("Lost Place", 4, 30));    // past the try's levels
        Assert.Null(now.TryFor("Lost Place", 4, 19));
        Assert.Null(now.TryFor("Lost Place", 4, null));
    }
}
