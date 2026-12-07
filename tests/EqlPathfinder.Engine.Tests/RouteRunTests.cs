using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>docs/specs/token-runs.md: a reinc-token place or a pin is at least one run, priced at its time less what its XP saves around it.</summary>
public class RouteRunTests
{
    private static readonly DateTime Patch = new(2026, 11, 10, 12, 0, 0), After = Patch.AddDays(2);

    private static IEnumerable<RouteCell> At(string place, int difficulty, double minutes, int from, int to, double? runMinutes = null, double runLevels = 0.5, Func<int, double>? minutesAt = null)
    {
        for (int L = from; L < to; L++)
            yield return new RouteCell(L, difficulty, place, (minutesAt?.Invoke(L) ?? minutes) / 60, 60, 5, 0, 1)
            { RunHours = runMinutes / 60, RunLevels = runMinutes == null ? null : runLevels, ClearHours = runMinutes / 60, ClearLevels = runMinutes == null ? null : runLevels };
    }

    private static RouteModel Model(params IEnumerable<RouteCell>[] places) => new(places.SelectMany(p => p).ToList());
    private static RouteAsk Fastest() => new(RouteChoice.Fastest, 50, 10, 20);

    /// <summary>Hate at 6 min a level (12 at level 15, the slowest), Lair at 30 a level but a 10-minute crawl that gives half a level.</summary>
    private static RouteModel Lair(bool withRunData = true, int lairFrom = 10) =>
        Model(At("Plane of Hate D0", 0, 6, 10, 21, minutesAt: L => L == 15 ? 12 : 6), At("Nagafen's Lair D2", 2, 30, lairFrom, 21, withRunData ? 10 : null));

    [Fact]
    public void ATokenPlaceIsOneRunAtTheSlowestLevelAndPricesItsTimeLessWhatItsXpSaves()
    {
        var ask = Fastest() with { TokenPlaces = ["Nagafen's Lair"], TokenStillNeeded = 1 };
        var free = Lair().Shape(Fastest());
        var route = Lair().Shape(ask);
        var run = Assert.Single(route.Plan.Runs);
        Assert.Equal("Nagafen's Lair D2", run.Place);
        Assert.Equal(15, run.Level);                                                  // where the route is slowest: the run's XP saves the most there
        Assert.False(run.Ding);
        Assert.DoesNotContain(route.Plan.Steps, s => s.Cell.Place.StartsWith("Nagafen"));   // no level played there
        Assert.Equal(10 - 0.5 * 12, route.TokenExtraHours!.Value * 60, 6);            // 10 min less half of a 12-minute level: +4 min
        Assert.Equal(route.Hours - free.Hours, route.TokenExtraHours.Value, 6);
        var fit = Assert.Single(route.TokenFits);
        Assert.Equal(route.TokenExtraHours.Value, fit.ExtraHours, 9);
        Assert.Equal(run, fit.Run);
        var after = route.Plan.Legs.Single(l => l.From <= 15 && 15 < l.To);           // the leg that plays level 15 keeps its levels, less time, fewer levels played
        Assert.Equal(15, after.From);
        Assert.Equal(after.To - after.From - 0.5, after.LevelsPlayed, 9);
    }

    [Fact]
    public void APlaceThatLevelsOnTheRouteAlreadyAddsNothingAndKeepsItsStretch()
    {
        var model = Model(At("Kedge Keep D1", 1, 6, 10, 21, 10), At("Plane of Hate D0", 0, 9, 10, 21));
        var route = model.Shape(Fastest() with { Pins = [new RoutePin("Kedge Keep")], TokenPlaces = ["Kedge Keep"], TokenStillNeeded = 1 });
        var pin = Assert.Single(route.Pins);
        Assert.False(pin.Run);
        Assert.Equal((10, 20), (pin.From, pin.To));                                   // the whole stretch the route stays there
        Assert.Equal(0, pin.ExtraHours);
        Assert.Empty(route.Plan.Runs);
        Assert.Equal(0, route.TokenExtraHours);
    }


    [Fact]
    public void ARunPlayedAtALevelAPlaceAlsoLevelsThroughTakesItsSavingOffThatLevelOnce()
    {
        // Kedge is the quicker place at 15 only; the pinned Lair run goes where it saves most, which is 15 too. Kedge is then kept as forced, and Fear (open at 10-13 only, so its run is elsewhere) makes the route solve again with that forced step.
        var model = Model(At("Plane of Hate D0", 0, 6, 10, 21, minutesAt: L => L == 15 ? 12 : 6), At("Kedge Keep D1", 1, 7, 15, 16),
            At("Nagafen's Lair D2", 2, 30, 10, 21, 10), At("Plane of Fear D3", 3, 30, 10, 14, 10));
        var ask = Fastest() with { Pins = [new RoutePin("Nagafen's Lair", 2)], TokenPlaces = ["Kedge Keep", "Plane of Fear"], TokenStillNeeded = 2 };
        var route = model.Shape(ask);
        Assert.Equal(2, route.Plan.Runs.Count);
        var kedge = route.Plan.Steps.Single(s => s.Level == 15);
        Assert.Equal("Kedge Keep D1", kedge.Cell.Place);
        Assert.Equal(7 * 0.5, kedge.Hours * 60, 6);                                   // 7 min less the pinned run's half level, taken off once, however often the route is solved again
        double steps = route.Plan.Steps.Sum(s => s.Hours), runs = route.Plan.Runs.Sum(r => r.Hours);
        Assert.Equal(steps + runs + route.TravelHours, route.Hours, 9);
    }

    [Fact]
    public void APinnedPlaceOffTheFreeRouteThatLevelsBeatsARunAndHoldsSeveralLevels()
    {
        // Kedge is 0.1 min a level quicker than Hate from 11, which a 5 min move never repays, so the free route stays at Hate. Pinned, Kedge costs one move
        // and then holds every level it is quicker at: four minutes, against a run's two moves and its 10 minutes less the XP's saving.
        var model = Model(At("Plane of Hate D0", 0, 6, 10, 21), At("Kedge Keep D1", 1, 5.9, 11, 21, 10));
        var free = model.Shape(Fastest() with { MinutesPerMove = 5 });
        Assert.DoesNotContain(free.Plan.Steps, s => s.Cell.Place.StartsWith("Kedge"));
        var route = model.Shape(Fastest() with { MinutesPerMove = 5, Pins = [new RoutePin("Kedge Keep")] });
        var pin = Assert.Single(route.Pins);
        Assert.False(pin.Run);
        Assert.Equal((11, 20), (pin.From, pin.To));
        Assert.Equal(5 - 0.1 * 9, pin.ExtraHours!.Value * 60, 6);
        Assert.Empty(route.Plan.Runs);
    }

    [Fact]
    public void UnderMostMotesARunGoesWhereItCostsTheFewestMotesNotWhereTheRouteIsSlowest()
    {
        var ask = new RouteAsk(RouteChoice.MostMotes, 50, 10, 20) { TokenPlaces = ["Nagafen's Lair"], TokenStillNeeded = 1 };
        // Lair's levels hold fewer motes than Hate's (4 min a level against 6), so a stretch there loses motes, while a crawl's 10 minutes gain them.
        var model = Model(At("Plane of Hate D0", 0, 6, 10, 21, minutesAt: L => L == 15 ? 12 : 6), At("Nagafen's Lair D2", 2, 4, 10, 21, 10));
        var run = Assert.Single(model.Shape(ask).Plan.Runs);
        Assert.NotEqual(15, run.Level);                                               // 15 is the level with the most motes: a run's XP would take half of them away
    }

    [Fact]
    public void TheTokenTotalIsTheSumOfWhatEachPlaceAddedWhenFitted()
    {
        var model = Model(At("Plane of Hate D0", 0, 6, 10, 21, minutesAt: L => L == 15 ? 12 : 6), At("Nagafen's Lair D2", 2, 30, 10, 21, 10),
            At("Plane of Fear D3", 3, 30, 10, 21, 8, runLevels: 0.4), At("Plane of Sky D0", 0, 7, 10, 21, 6));
        var route = model.Shape(Fastest() with { MinutesPerMove = 4, TokenPlaces = ["Nagafen's Lair", "Plane of Fear", "Plane of Sky"], TokenStillNeeded = 3 });
        Assert.Equal(3, route.TokenFits.Count);
        Assert.Equal(route.TokenFits.Sum(f => f.ExtraHours), route.TokenExtraHours!.Value, 9);
    }
    [Fact]
    public void APinOnASlowPlaceIsOneRunToo()
    {
        var route = Lair().Shape(Fastest() with { Pins = [new RoutePin("Nagafen's Lair", 2)] });
        var pin = Assert.Single(route.Pins);
        Assert.True(pin.Run);
        Assert.Equal(15, pin.RunLevel);
        Assert.Equal((15, 16), (pin.From, pin.To));
        Assert.Equal(4, pin.ExtraHours!.Value * 60, 6);
        Assert.Single(route.Plan.Runs);
    }

    [Fact]
    public void ARunAfterTheDingCountsItsXpOnlyForATrioThatLevelsOnPastTheCap()
    {
        // Lair is open at 12-19 only. Run in the middle: two moves; at the ding: one. Moves cost 2 min each.
        var model = Model(At("Plane of Hate D0", 0, 6, 10, 21), At("Nagafen's Lair D2", 2, 30, 12, 21, 10));
        var ask = Fastest() with { MinutesPerMove = 2, Pins = [new RoutePin("Nagafen's Lair", 2)] };
        var none = model.Shape(ask);                                                  // the XP counts for nothing: 12 min at the ding, 11 in the middle
        Assert.False(Assert.Single(none.Plan.Runs).Ding);
        var banked = model.Shape(ask with { BanksPastCap = true });                  // banked: 12 less 3 = 9, under 11
        var run = Assert.Single(banked.Plan.Runs);
        Assert.True(run.Ding);
        Assert.Equal(20, run.Level);
        Assert.True(Assert.Single(banked.Pins).Ding);
    }

    [Fact]
    public void APlaceWithNoFinishedClearAnywhereIsLeftUnpriced()
    {
        var route = Lair(withRunData: false).Shape(Fastest() with { TokenPlaces = ["Nagafen's Lair"], TokenStillNeeded = 1 });
        Assert.Empty(route.Plan.Runs);
        Assert.DoesNotContain(route.Plan.Steps, s => s.Cell.Place == "Nagafen's Lair D2");   // never a level's time for a token: no finished clear, no place (token-run-full-clear)
        Assert.Empty(route.TokenFits);
        Assert.Equal(0, route.TokenExtraHours ?? 0);
    }

    [Theory]
    [InlineData(0.7, "70% of a level")]
    [InlineData(0.04, "10% of a level")]
    [InlineData(0.96, "90% of a level")]
    [InlineData(0.95, "90% of a level")]
    public void ARunsXpIsSaidTheWayTheGamesBarShowsIt(double levels, string words) => Assert.Equal(words, RouteShape.ShareWords(levels));


    [Fact]
    public void ARunsWordsComeFromTheEngineAndAfterTheDingNeverSayWasted()
    {
        var run = new RouteCrawl("Nagafen D2", 2, 46, 0.37, 20, 0.7, "your visits");
        Assert.Equal("One run at 46 · 70% of a level", RouteShape.RunLegWords(run, false, 50));
        var ding = run with { Level = 50, Ding = true };
        Assert.Equal("One run at 50, after the ding", RouteShape.RunLegWords(ding, false, 50));
        Assert.Equal("One run at 50, after the ding · its XP fills 50's bar", RouteShape.RunLegWords(ding, true, 50));
        Assert.Equal("one run at 50, after the ding", RouteShape.RunAtWords(50, true));
        Assert.Equal("one run at 46", new PinPlace(new RoutePin("X"), 2, 46, 47, 0.1) { Run = true, RunLevel = 46 }.Words);
        Assert.Null(new PinPlace(new RoutePin("X"), 2, 46, 47, 0.1).Words);
    }
    [Fact]
    public void YourFinishedCrawlsGiveEachPlacesRunAsTheMedianNearALevel()
    {
        LevelingSegment V(int level, double minutes, double levels, bool done = true, int rank = 0) =>
            new("Nagafen's Lair D2", "Nagafen's Lair", 2, After, level, minutes, levels, 0, 0, 0, 40, 0, 200, rank) { Completed = done };
        var d = AskData.From([V(44, 20, 0.6), V(44, 24, 0.8), V(44, 22, 0.7), V(44, 5, 0.1, done: false), V(46, 30, 0.4)], Patch, After);
        var lair = d.Places.Single();
        var (minutes, levels) = lair.RunNear(44)!.Value;
        Assert.Equal(22, minutes, 0);                                                 // the median of the three finished ones; the left one never counts
        Assert.Equal(0.7, levels, 1);
        Assert.Equal(22, lair.RunNear(45)!.Value.Minutes, 0);                         // none began at 45: the level below
        Assert.Equal(30, lair.RunNear(47)!.Value.Minutes, 0);                         // 46 is next to 47
        Assert.Null(lair.RunNear(30));
    }

    [Fact]
    public void ANonBuyersTokenOnTheTenthOfDecemberFitsToClassicsPlaces()
    {
        // kunark-owned-answer: a player who hasn't bought Kunark keeps Classic's 8 token places after 12-08.
        var notOwned = Tracking.Ownership.ListFor(Tracking.Expansions.All, [new Tracking.ExpansionAnswer("Kunark", Tracking.Owning.NotOwned)]);
        var day = new DateTime(2026, 12, 10, 12, 0, 0);
        Assert.Equal(Tracking.Expansions.All[0].TokenPlaces, ReincToken.ListOn(day, notOwned));
        var progress = ReincToken.Of([], [], day, notOwned);
        Assert.Equal(8, progress.Missing.Count);
        var model = Model(At("Plane of Hate D0", 0, 6, 10, 21, 5, minutesAt: L => L == 15 ? 12 : 6), At("Nagafen's Lair D2", 2, 30, 10, 21, 10));   // Hate has a clear of yours too, which its levels on the route cover
        var route = model.Shape(Fastest() with { TokenPlaces = progress.Missing, TokenStillNeeded = 1 });
        Assert.Contains(Assert.Single(route.TokenFits).Place, Tracking.Expansions.All[0].TokenPlaces!);   // one of Classic's 8: the route already plays Hate, so the cheapest fit is Hate
        Assert.Equal("Plane of Hate", route.TokenFits[0].Place);
    }

    [Fact]
    public void ATokenOnTheNinthOfDecemberListsKunarksEightPlaces()
    {
        // kunark-token-places: from 12-08 the token lists Kunark's 8, by the game's zone names (Resources\ZoneNames.txt); the day before, Classic's.
        string[] kunark = ["Chardok", "Karnor's Castle", "The Ruins of Sebilis", "Howling Stones", "Kaesora", "The City of Mist", "The Mines of Nurga", "The Temple of Droga"];
        var day = new DateTime(2026, 12, 9, 12, 0, 0);
        Assert.Equal(kunark.Order(), ReincToken.ListOn(day).Order());
        Assert.Equal(8, ReincToken.Of([], [], day).Missing.Count);
        Assert.Equal(Tracking.Expansions.All[0].TokenPlaces, ReincToken.ListOn(new DateTime(2026, 12, 7, 23, 0, 0)));
        Assert.DoesNotContain(ReincToken.ListOn(day), p => RouteShape.SamePlace(p, "New Sebilis Expedition"));   // Kunark's Sebilis is the old ruins, not the Classic crawl
    }
}
