using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>route-from-runs, part 2 of routes that count crawls (docs/specs/route-from-runs.md): made-up crawls and cells, nobody's log.</summary>
public class RouteFromRunsTests
{
    private static readonly DateTime T0 = new(2026, 11, 1);
    private const string Trio = "WAR/CLR/DRU";

    private static CrawlFact Crawl(string place, int d, int start, double levels, double minutes, string trio = Trio) =>
        new(place, d, start, start, true, false, levels * XpBars.Bar(start), minutes, trio, T0);

    private static IEnumerable<RouteCell> Cells(string place, int d, int from, int to, double hours = 0.1, bool finished = false, double? clearMinutes = null) =>
        Enumerable.Range(from, to - from).Select(L => new RouteCell(L, d, $"{place} D{d}", hours, 60, 5, 0, 1)
        { Finished = finished, ClearHours = clearMinutes / 60, ClearLevels = clearMinutes == null ? null : 0.5 });

    private static RouteInputs Inputs(int from, int to, IEnumerable<RouteCell> cells, IEnumerable<CrawlFact> crawls, int startPercent = 0) => new()
    {
        From = from,
        To = to,
        StartPercent = startPercent,
        FarmRate = 50,
        Farmed = [3, 4],
        Choice = RoutePrefs.Fastest,
        FitToken = false,
        Try = false,
        Cells = cells.ToList(),
        Crawls = crawls.ToList(),
        RankByLevel = Enumerable.Repeat(0, to - from).ToList(),
        CellsRevision = "r",
        Trio = Trio,
        TravelMinutes = 0,
    };

    private static CrawlAsk Ask(string place, int d, double from, int to) => new(place, d, from, to, to, _ => 0, PerLevelKnown: true);

    [Fact]
    public void ADungeonStopsCountMinutesAndHoursAreTheMatrixsOwnAnswer()
    {
        var crawls = new[] { Crawl("The Pit", 1, 12, 0.5, 10), Crawl("The Pit", 1, 12, 0.25, 20) };
        var answer = RouteAnswers.RouteFor(Inputs(10, 20, Cells("The Pit", 1, 10, 20), crawls));
        var stop = Assert.Single(answer.Stops);
        var own = CrawlMatrix.Of(crawls).For(Ask("The Pit", 1, 10, 20))!;
        Assert.NotNull(stop.Count);
        Assert.Equal(own.Low, stop.Count!.Low);
        Assert.Equal(own.High, stop.Count.High);
        Assert.Equal(own.Minutes, stop.Count.Minutes);
        Assert.Equal(own.Minutes!.Value / 60, stop.Hours, 9);                      // hours = the count's minutes / 60, never the level time (0.1 h x 10)
        Assert.Equal(stop.Hours, answer.Hours, 9);                                  // the route's hours are the stops' (no travel)
        Assert.Equal(stop.Hours, Assert.Single(answer.Strip).Hours, 9);
        Assert.Equal(10, stop.FromAt);
        Assert.Equal(own.ReachesMost[own.High!.Value - 1], stop.ReachesAt);
    }

    [Fact]
    public void AStopWithNoCrawlsKeepsTheLevelTimeAndNoCount()
    {
        var answer = RouteAnswers.RouteFor(Inputs(10, 20, Cells("The Pit", 1, 10, 20), []));
        var stop = Assert.Single(answer.Stops);
        Assert.Equal(CrawlSource.PerLevel, stop.Count!.Source);                      // "no runs counted here yet"
        Assert.Null(stop.Count.Low);
        Assert.Equal(1.0, stop.Hours, 9);
        Assert.False(stop.Guess);
        Assert.Equal(20, stop.ReachesAt);
    }

    [Fact]
    public void EachStopStartsWhereTheLastOneEnded()
    {
        var cells = Cells("The Pit", 1, 10, 13).Concat(Cells("The Keep", 1, 13, 16)).Concat(Cells("The Hole", 1, 16, 20));
        var crawls = new[] { Crawl("The Pit", 1, 11, 0.5, 10), Crawl("The Pit", 1, 11, 0.3, 12), Crawl("The Keep", 1, 14, 0.5, 8), Crawl("The Keep", 1, 14, 0.3, 9),
            Crawl("The Hole", 1, 18, 0.5, 7), Crawl("The Hole", 1, 18, 0.25, 9) };
        var answer = RouteAnswers.RouteFor(Inputs(10, 20, cells, crawls, startPercent: 50));
        Assert.Equal(3, answer.Stops.Count);
        Assert.Equal(10.5, answer.Stops[0].FromAt, 9);                              // the bar's own fraction on the first stop
        for (int i = 1; i < 3; i++)
        {
            Assert.Equal(answer.Stops[i - 1].ReachesAt, answer.Stops[i].FromAt, 9);
            Assert.Equal(answer.Stops[i - 1].To, answer.Stops[i].From);
            var s = answer.Stops[i];
            var own = CrawlMatrix.Of(crawls).For(Ask(s.Place[..^3], 1, s.FromAt, s.To))!;   // the same facts asked from where the last ended
            Assert.Equal((own.Low, own.High, own.Minutes), (s.Count!.Low, s.Count.High, s.Count.Minutes));
        }
    }

    [Fact]
    public void AJoinedStripBoxSumsItsStopsRunsAndKeepsNoCount()
    {
        var cells = Cells("The Pit", 1, 10, 13).Concat(Cells("The Pit", 2, 13, 16));
        var crawls = new[] { Crawl("The Pit", 1, 11, 0.5, 10), Crawl("The Pit", 1, 11, 0.25, 10), Crawl("The Pit", 2, 14, 0.5, 10), Crawl("The Pit", 2, 14, 0.25, 10) };
        var answer = RouteAnswers.RouteFor(Inputs(10, 16, cells, crawls));
        var box = Assert.Single(answer.Strip);
        Assert.Null(box.Count);
        Assert.Equal(answer.Stops.Sum(s => s.Count!.Low), box.RunsLow);
        Assert.Equal(answer.Stops.Sum(s => s.Count!.High), box.RunsHigh);
        var one = RouteAnswers.RouteFor(Inputs(10, 13, Cells("The Pit", 1, 10, 13), crawls)).Strip.Single();
        Assert.NotNull(one.Count);
        Assert.Equal(one.Count!.Low, one.RunsLow);
    }

    [Fact]
    public void RunsLeftOnTheFirstStopAreTheMatrixAgainFromTheBar()
    {
        var cells = Cells("The Pit", 1, 10, 13).Concat(Cells("The Keep", 1, 13, 16));
        var crawls = new[] { Crawl("The Pit", 1, 11, 0.5, 10), Crawl("The Pit", 1, 11, 0.3, 12), Crawl("The Keep", 1, 14, 0.5, 8), Crawl("The Keep", 1, 14, 0.3, 9) };
        var answer = RouteAnswers.RouteFor(Inputs(10, 16, cells, crawls, startPercent: 50));
        var now = NowAnswers.Of(new NowInputs("k", [], 16, answer));
        var own = CrawlMatrix.Of(crawls).For(Ask("The Pit", 1, 10.5, 13))!;
        Assert.Equal((own.Low, own.High), (now.Next[0].RunsLeft!.Low, now.Next[0].RunsLeft!.High));
        Assert.Equal(answer.Stops[0].Hours, now.Next[0].Hours!.Value, 9);
        Assert.Null(now.Next[1].RunsLeft);                                          // the first stop only
        Assert.Equal(answer.Stops[1].Count!.Low, now.Next[1].Count!.Low);
    }

    /// <summary>12-08: a new open-world zone has no numbers at 51 and up. Today's route draws no stop for it ("no numbers yet"), no hours; the rebuild draws none either, and no hunt.</summary>
    [Fact]
    public void KunarkDayOneStopsKeptWithoutNumbers()
    {
        var crawls = new[] { Crawl("The Pit", 1, 49, 0.5, 10), Crawl("The Pit", 1, 49, 0.25, 12) };
        var answer = RouteAnswers.RouteFor(Inputs(51, 55, Cells("The Pit", 1, 40, 51), crawls));   // numbers up to 50 only
        Assert.Empty(answer.Stops);
        Assert.Empty(answer.Strip);
        Assert.DoesNotContain(answer.Stops, s => s.Hunt);
        Assert.Equal([51, 52, 53, 54], answer.Route.Plan.Gaps);
        Assert.Equal(51, answer.ReachesTo);                                         // the hours reach nowhere: "no hours yet"
        Assert.Equal(0, answer.HoursToReach);
    }

    private static IEnumerable<RouteCell> Kedge(int d, double clearMinutes) => Cells("Kedge Keep", d, 44, 50, 1.0, finished: true, clearMinutes: clearMinutes);

    private static RouteInputs TokenInputs(IEnumerable<CrawlFact> crawls) => Inputs(44, 50, Cells("Plane of Hate", 0, 44, 50, 0.3).Concat(Kedge(1, 18)).Concat(Kedge(4, 3)), crawls) with
    { FitToken = true, TokenNeeded = 1, TokenDone = 0, TokenMissing = ["Kedge Keep"], Trio = "PAL/MNK/SHM" };

    /// <summary>Fault 1: the D4 clear is 16 levels from the run's level 48; the D1 run at 46 is within the window at both difficulties, so it prices the run.</summary>
    [Fact]
    public void ATokenRunIsPricedFromTheRunWithinTheWindowNotFromAFarClear()
    {
        var crawls = new[] { Crawl("Kedge Keep", 1, 46, 0.4, 20), Crawl("Kedge Keep", 4, 32, 0.9, 5) };
        var answer = RouteAnswers.RouteFor(TokenInputs(crawls));
        var run = answer.Stops.Single(s => s.Run);
        Assert.NotNull(run.Count);
        Assert.Equal(1, run.Count!.Difficulty);                                     // the D1 run at 46, not the D4 clear at 32
        Assert.NotEqual(CrawlSource.FarClear, run.Count.Source);
        Assert.Equal(20 / 60.0, run.Hours, 9);                                      // 20 minutes, not the D4 clear's 5
        Assert.Equal((1, 1), (run.Count.Low, run.Count.High));
    }

    [Fact]
    public void WithNoRunInTheWindowTheFarClearPricesItAsAGuess()
    {
        var answer = RouteAnswers.RouteFor(TokenInputs([Crawl("Kedge Keep", 4, 32, 0.9, 5)]));
        var run = answer.Stops.Single(s => s.Run);
        Assert.Equal(CrawlSource.FarClear, run.Count!.Source);
        Assert.Equal(32, run.Count.FromLevel);
        Assert.Equal(4, run.Count.Difficulty);
        Assert.True(run.Guess);
        Assert.True(run.ByOthers);                                                  // the crawl is another trio's
        Assert.Equal(5 / 60.0, run.Hours, 9);
    }

    private static IEnumerable<RouteCell> OnlyClear(string place, double hours, double levels) =>
        Cells(place, 0, 10, 18, 0, finished: true, clearMinutes: hours * 60).Select(c => c with { ClearLevels = levels, ClearOnly = true });

    /// <summary>
    /// Fault 2: levels 10 to 18 at 1 h a level. A clears for 4 h and carries all 8 levels (net -4 h), B and C for 2 h and 4 levels each (net -2 h). Cheapest-first takes A, and the second run then
    /// shortens nothing (+2 h: -2 h in all); B and C together save 4 h more. The set is the best of the three, and the chips' extras add up to its cost.
    /// </summary>
    [Fact]
    public void TokenPlacesAreChosenAsASetNotOneAtATime()
    {
        var cells = Cells("The Pit", 0, 10, 18, 1.0).Concat(OnlyClear("Place A", 4, 8)).Concat(OnlyClear("Place B", 2, 4)).Concat(OnlyClear("Place C", 2, 4));
        var inputs = Inputs(10, 18, cells, []) with { FitToken = true, TokenNeeded = 2, TokenDone = 0, TokenMissing = ["Place A", "Place B", "Place C"] };
        var answer = RouteAnswers.RouteFor(inputs);
        Assert.Equal(["Place B", "Place C"], answer.Route.TokenPlaces.Order());
        Assert.Equal(-4, answer.Route.TokenExtraHours!.Value, 6);
        Assert.Equal(answer.Route.TokenExtraHours.Value, answer.Route.TokenFits.Sum(f => f.ExtraHours), 6);   // the chips' "+N min" add up to the set's cost
        Assert.Equal(-4, answer.Token!.Hours, 6);
    }

    /// <summary>Token chips: with crawls handed in, the chips' "+N min" are shares of the card's counted token line (<c>Token.Hours</c>), not the solver's level-based hours.</summary>
    [Fact]
    public void TheTokenChipsExtrasAddUpToTheCountedTokenLine()
    {
        var crawls = new[] { Crawl("Plane of Hate", 0, 44, 2, 30), Crawl("Kedge Keep", 1, 46, 0.4, 20) };
        var answer = RouteAnswers.RouteFor(TokenInputs(crawls));
        Assert.True(answer.Token!.Hours > 0);
        var page = System.Text.Json.JsonSerializer.SerializeToNode(Pages.RoutePage.Of(answer, new RouteCards([], [], new Dictionary<int, string>()), false), System.Text.Json.JsonSerializerOptions.Web)!;
        double sum = page["token"]!["chips"]!.AsArray().Sum(c => c!["extraHours"]?.GetValue<double>() ?? 0);
        Assert.Equal(answer.Token.Hours, sum, 6);
    }

    /// <summary>
    /// The way's choice is made on what is shown. Levels 10 to 20: Slow Hall is quicker by the level time (0.1 h a level against 0.2) but its crawls take 2.5 h a level; Quick Keep's take 20 minutes a level and its Major-eq is
    /// higher. Fastest picks on the level time, so its card would show 25 h against Balanced's 3.3 h; the card keeps the quicker counted route, and Balanced keeps the route it measures best.
    /// </summary>
    [Fact]
    public void FastestAndBalancedKeepTheBestCountedRouteOfTheThreeWays()
    {
        var cells = Cells("Slow Hall", 1, 10, 20, 0.1).Concat(Cells("Quick Keep", 1, 10, 20, 0.2).Select(c => c with { T5PerHour = 300 }));
        var crawls = new[] { Crawl("Slow Hall", 1, 12, 0.2, 30), Crawl("Slow Hall", 1, 16, 0.2, 30), Crawl("Quick Keep", 1, 12, 0.5, 10), Crawl("Quick Keep", 1, 16, 0.5, 10) };
        RouteAnswer Way(string choice) => RouteAnswers.RouteFor(Inputs(10, 20, cells, crawls) with { Choice = choice });
        var fastest = Way(RoutePrefs.Fastest); var balanced = Way(RoutePrefs.Balanced); var most = Way(RoutePrefs.MostMotes);
        Assert.True(fastest.Hours <= Math.Min(balanced.Hours, most.Hours) + 1e-9, $"Fastest {fastest.Hours:0.00} h, Balanced {balanced.Hours:0.00} h, Most motes {most.Hours:0.00} h");
        Assert.All(fastest.Stops, st => Assert.Equal("Quick Keep D1", st.Place));
        Assert.Equal(RouteChoice.Fastest, fastest.Ask.Choice);                       // the player's way stays theirs, whichever way's route the card keeps
        Assert.Equal(RouteChoice.Balanced, balanced.Ask.Choice);
    }

    /// <summary>What reads the way reads the player's: Fastest's hunt weighs hours alone (Most motes' measure would refuse a quicker zone with less Major-eq), and Home's cap leg reads <c>Ask.Choice</c> (TrackerService.LegAsk is private and only reads it).</summary>
    [Fact]
    public void AHuntIsWeighedByTheWaysOwnMeasureWhenAnotherWaysRouteIsKept()
    {
        var cells = Cells("Slow Hall", 1, 10, 20, 0.1).Concat(Cells("Quick Keep", 1, 10, 20, 0.2).Select(c => c with { T5PerHour = 300 }));
        var crawls = new[] { Crawl("Slow Hall", 1, 12, 0.2, 30), Crawl("Slow Hall", 1, 16, 0.2, 30), Crawl("Quick Keep", 1, 12, 0.5, 10), Crawl("Quick Keep", 1, 16, 0.5, 10) };
        var inputs = Inputs(10, 20, cells, crawls) with { OwnHunts = [Field(5, 10, 20)] };   // 5 minutes a level, 5 Major-eq an hour: quicker, far less Major-eq
        var fastest = RouteAnswers.RouteFor(inputs with { Choice = RoutePrefs.Fastest });
        var most = RouteAnswers.RouteFor(inputs with { Choice = RoutePrefs.MostMotes });
        Assert.Equal(RouteChoice.Fastest, fastest.Ask.Choice);
        Assert.Contains(fastest.Stops, s => s.Hunt);
        Assert.DoesNotContain(most.Stops, s => s.Hunt);
    }

    /// <summary>The kept route is not the way's own solver shape (Slow Hall by level time, Quick Keep counted): a try's cost is against the kept route, and See the world's against the Balanced card.</summary>
    [Theory]
    [InlineData(RoutePrefs.Fastest)]
    [InlineData(RoutePrefs.Balanced)]
    public void ATrysCostIsAgainstTheKeptRouteNotTheSolversOwnShape(string choice)
    {
        var cells = Cells("Slow Hall", 1, 10, 20, 0.1).Concat(Cells("Quick Keep", 1, 10, 20, 0.2).Select(c => c with { T5PerHour = 300 })).Concat(Cells("Side", 1, 12, 16, 0.05).Select(c => c with { T5PerHour = 100 }));
        var crawls = new[] { Crawl("Slow Hall", 1, 12, 0.2, 30), Crawl("Slow Hall", 1, 16, 0.2, 30), Crawl("Quick Keep", 1, 12, 0.5, 10), Crawl("Quick Keep", 1, 16, 0.5, 10), Crawl("Side", 1, 13, 0.5, 40), Crawl("Side", 1, 13, 0.4, 40) };
        var inputs = Inputs(10, 20, cells, crawls) with { Choice = choice };
        var plain = RouteAnswers.RouteFor(inputs);
        var held = RouteAnswers.RouteFor(inputs with { Try = true, TryPlayed = true, TryHeld = new RouteTryHeld("Side D1", 1, 12, 16, 1, "players who share") });
        Assert.NotNull(held.Try);
        Assert.Equal(held.CardHours - plain.CardHours, held.Try!.ExtraHours, 6);
    }

    /// <summary>Quick Keep's Major-eq a level is barely above Slow Hall's, so Balanced's solver keeps Slow Hall by the level time while its card keeps Quick Keep counted: the difference is against that card (0 h without <c>Best</c>).</summary>
    [Fact]
    public void SeeTheWorldsDifferenceIsAgainstTheBalancedCardsCountedHours()
    {
        var cells = Cells("Slow Hall", 1, 10, 20, 0.1).Concat(Cells("Quick Keep", 1, 10, 20, 0.2).Select(c => c with { T5PerHour = 35 })).Concat(Cells("Side", 1, 12, 16, 0.12).Select(c => c with { T5PerHour = 100, OwnVisits = 0 }));
        var crawls = new[] { Crawl("Slow Hall", 1, 12, 0.2, 30), Crawl("Slow Hall", 1, 16, 0.2, 30), Crawl("Quick Keep", 1, 12, 0.5, 10), Crawl("Quick Keep", 1, 16, 0.5, 10), Crawl("Side", 1, 13, 0.5, 40), Crawl("Side", 1, 13, 0.4, 40) };
        var inputs = Inputs(10, 20, cells, crawls);
        var balanced = RouteAnswers.RouteFor(inputs with { Choice = RoutePrefs.Balanced });
        var world = RouteAnswers.RouteFor(inputs with { Choice = RoutePrefs.SeeTheWorld });
        Assert.NotNull(world.World);
        Assert.Equal(world.CardHours - balanced.CardHours, world.World!.HoursVsBalanced, 6);
    }

    /// <summary>The Base place's crawls take 2.5 h a level, the Alt place's 20 minutes; by the level time Alt is the slower (0.3 h a level against 0.1) and its Major-eq a level is Base's. What a try or See the world adds is the counted difference.</summary>
    private static (List<RouteCell> Cells, CrawlFact[] Crawls) BaseAndAlt(double altHours, int altFrom, int altTo, int altVisits)
    {
        var cells = Cells("Base", 1, 10, 20, 0.1).Concat(Cells("Alt", 1, altFrom, altTo, altHours).Select(c => c with { T5PerHour = 6 / altHours, OwnVisits = altVisits })).ToList();
        return (cells, [Crawl("Base", 1, 12, 0.2, 30), Crawl("Base", 1, 16, 0.2, 30), Crawl("Alt", 1, 12, 0.5, 10), Crawl("Alt", 1, 16, 0.5, 10)]);
    }

    [Fact]
    public void ATryYouHoldCostsTheCountedHoursNotTheSolversLevelHours()
    {
        var (cells, crawls) = BaseAndAlt(0.3, 10, 20, 5);
        var inputs = Inputs(10, 20, cells, crawls);
        var plain = RouteAnswers.RouteFor(inputs);
        var held = RouteAnswers.RouteFor(inputs with { Try = true, TryPlayed = true, TryHeld = new RouteTryHeld("Alt D1", 1, 12, 15, 1, "players who share") });
        Assert.NotNull(held.Try);
        Assert.True(held.Hours < plain.Hours - 1);                                   // the counted crawls of Alt are quicker (the level time says 0.6 h longer)
        Assert.Equal(held.Hours - plain.Hours, held.Try!.ExtraHours, 6);
    }

    [Fact]
    public void ADrawnTryCostsTheCountedHoursNotTheSolversLevelHours()
    {
        var (cells, crawls) = BaseAndAlt(0.105, 10, 20, 1);
        var inputs = Inputs(10, 20, cells, crawls);
        var plain = RouteAnswers.RouteFor(inputs);
        var drawn = RouteAnswers.RouteFor(inputs with { Try = true });
        Assert.NotNull(drawn.Try);                                                   // 3 minutes more by the level time: inside the 5-minute draw limit
        Assert.True(drawn.Hours < plain.Hours - 1);
        Assert.Equal(drawn.Hours - plain.Hours, drawn.Try!.ExtraHours, 6);
    }

    [Fact]
    public void SeeTheWorldsHoursAgainstBalancedAreTheCountedHours()
    {
        var (cells, crawls) = BaseAndAlt(0.105, 10, 20, 1);
        var inputs = Inputs(10, 20, cells, crawls);
        var balanced = RouteAnswers.RouteFor(inputs with { Choice = RoutePrefs.Balanced });
        var world = RouteAnswers.RouteFor(inputs with { Choice = RoutePrefs.SeeTheWorld });
        Assert.Equal("mix", world.World!.Kind);
        Assert.NotEqual(balanced.Hours, world.Hours, 3);
        Assert.Equal(world.Hours - balanced.Hours, world.World.HoursVsBalanced, 6);
        Assert.Equal(world.T5 - balanced.T5, world.World.T5VsBalanced, 6);
    }

    private static PlaceLevels Field(double minutesALevel, int from, int to)
    {
        var m = new double?[49]; var t5 = new double[49]; var n = new int[49]; var last = new DateTime?[49];
        for (int l = from; l < to; l++) { m[l - 1] = minutesALevel; t5[l - 1] = 5; n[l - 1] = 2; last[l - 1] = T0; }
        return new PlaceLevels("Field · open world", m, t5, n, last);
    }

    /// <summary>Hunt stops: a zone's own minutes a level beats the dungeon's 60 here (0.5 h against 1 h a level), so the stop is a hunt with a time, no count, and the facts its time was made from.</summary>
    [Fact]
    public void AnOpenWorldZoneThatIsQuickerBecomesAHuntStopWithATimeAndNoCount()
    {
        var inputs = Inputs(10, 20, Cells("The Pit", 1, 10, 20, 1.0), []) with { OwnHunts = [Field(30, 10, 20)] };
        var stop = Assert.Single(RouteAnswers.RouteFor(inputs).Stops);
        Assert.True(stop.Hunt);
        Assert.Null(stop.Count);
        Assert.Equal("Field · open world", stop.Place);
        Assert.Equal(5.0, stop.Hours, 9);                                           // 10 levels x 30 minutes
        Assert.Equal(20, stop.ReachesAt);                                           // ends on a whole level
        Assert.Equal(new HuntFacts(2, 10, 19), stop.Hunts);
        Assert.False(stop.Guess);
    }

    /// <summary>Major-eq has one owner: the stops. A hunt replaces a dungeon stop (25 Major-eq against the dungeon's 600), and every Major-eq shown follows the stops.</summary>
    [Fact]
    public void MajorEqIsTheSumOfTheStopsWhenAHuntReplacesAStop()
    {
        var inputs = Inputs(10, 20, Cells("The Pit", 1, 10, 20, 1.0), []) with { OwnHunts = [Field(30, 10, 20)] };
        var answer = RouteAnswers.RouteFor(inputs);
        Assert.True(Assert.Single(answer.Stops).Hunt);
        double sum = answer.Stops.Sum(s => s.T5);
        Assert.Equal(sum, answer.T5, 6);
        Assert.Equal(answer.CardStops.Sum(s => s.T5), answer.CardT5, 6);
        Assert.Equal(sum, answer.CardT5Reaching(answer.To), 6);
    }

    [Fact]
    public void ADungeonThatBeatsTheZoneKeepsTheStopAndNoZoneWithoutNumbersMakesOne()
    {
        var cells = Cells("The Pit", 1, 10, 20, 1.0);
        var slow = Assert.Single(RouteAnswers.RouteFor(Inputs(10, 20, cells, []) with { OwnHunts = [Field(90, 10, 20)] }).Stops);
        Assert.False(slow.Hunt);
        Assert.Null(slow.Hunts);
        Assert.Equal(1.0 * 10, slow.Hours, 9);
        var partial = Assert.Single(RouteAnswers.RouteFor(Inputs(10, 20, cells, []) with { OwnHunts = [Field(30, 10, 14)] }).Stops);   // no numbers from 14 on (the window reaches 3 levels)
        Assert.False(partial.Hunt);
    }

    [Fact]
    public void TheFirstBoxAndTheFirstNextStopCarryTheSameRunsLeftAndNoOtherBoxDoes()
    {
        var crawls = new[] { Crawl("The Pit", 1, 12, 0.5, 10), Crawl("The Pit", 1, 12, 0.25, 20) };
        var answer = RouteAnswers.RouteFor(Inputs(10, 20, Cells("The Pit", 1, 10, 20).Concat(Cells("The Keep", 1, 20, 24)), crawls));
        Assert.NotNull(answer.First[0].RunsLeft);
        var left = answer.RunsLeftNow()!;   // CrawlCount holds lists, so equal answers are compared by what they say
        Assert.Equal((left.Source, left.Low, left.High, left.Minutes, left.ToLevel), (answer.First[0].RunsLeft!.Source, answer.First[0].RunsLeft!.Low, answer.First[0].RunsLeft!.High, answer.First[0].RunsLeft!.Minutes, answer.First[0].RunsLeft!.ToLevel));
        Assert.Equal(left.ReachesMost, answer.First[0].RunsLeft!.ReachesMost);
        Assert.All(answer.First.Skip(1), b => Assert.Null(b.RunsLeft));
    }

    /// <summary>A token run first: its one run is its runs left, the same on the first box and the overlay's first stop, and the overlay prints it ("1 run to 46").</summary>
    [Fact]
    public void ATokenRunOnTheFirstStopHasItsOneRunAsRunsLeftOnTheBoxAndTheOverlay()
    {
        var answer = RouteAnswers.RouteFor(TokenInputs([Crawl("Kedge Keep", 1, 46, 0.4, 20)]) with { From = 46 });
        Assert.True(answer.Stops[0].Run);
        var left = answer.First[0].RunsLeft!;
        Assert.Equal(((int?)1, (int?)1, 20.0, false), (left.Low, left.High, left.Minutes, left.Guess));
        var now = NowAnswers.Of(new NowInputs("k", [], 50, answer));
        Assert.Equal((left.Source, left.Low, left.High, left.Minutes), (now.Next[0].RunsLeft!.Source, now.Next[0].RunsLeft!.Low, now.Next[0].RunsLeft!.High, now.Next[0].RunsLeft!.Minutes));
        Assert.StartsWith("1 run to ", EqlPathfinder.Engine.Live.OverlayRows.Waiting(now.Next)!.Right);
    }

    /// <summary>No count from where the player stands: a hunt, and a place with per-level numbers only, have no runs left (a page prints none).</summary>
    [Fact]
    public void AHuntAndAPerLevelStopHaveNoRunsLeft()
    {
        var perLevel = RouteAnswers.RouteFor(Inputs(10, 20, Cells("The Pit", 1, 10, 20), []));
        Assert.All(perLevel.First, b => Assert.Null(b.RunsLeft));
        var hunt = RouteAnswers.RouteFor(Inputs(10, 20, Cells("The Pit", 1, 10, 20, 1.0), []) with { OwnHunts = [Field(30, 10, 20)] });
        Assert.True(hunt.Stops[0].Hunt);
        Assert.Null(hunt.RunsLeftNow());
        Assert.All(hunt.First, b => Assert.Null(b.RunsLeft));
    }

    /// <summary>The matrix has no count from where the player stands (the only crawls started levels past the bar): the stop's own count is the runs left, never nothing.</summary>
    [Fact]
    public void RunsLeftFallBackToTheStopsOwnCountWhenTheMatrixHasNoneFromTheBar()
    {
        var crawls = new[] { Crawl("The Pit", 1, 16, 0.5, 10), Crawl("The Pit", 1, 16, 0.3, 12) };
        var answer = RouteAnswers.RouteFor(Inputs(10, 20, Cells("The Pit", 1, 14, 20), crawls));
        var own = answer.Stops[0].Count!;
        Assert.NotEqual(CrawlSource.PerLevel, own.Source);
        var left = answer.RunsLeftNow()!;
        Assert.Equal((own.Source, own.Low, own.High), (left.Source, left.Low, left.High));
    }

    [Fact]
    public void NoCrawlsIsTrueOnlyWhenTheRouteIsEmptyForWantOfAFinishedCrawl()
    {
        Assert.True(RouteAnswers.RouteFor(Inputs(10, 20, [], [])).NoCrawls);
        Assert.False(RouteAnswers.RouteFor(Inputs(10, 20, [], [Crawl("The Pit", 1, 12, 0.5, 10)])).NoCrawls);
        Assert.False(RouteAnswers.RouteFor(Inputs(10, 20, Cells("The Pit", 1, 10, 20), [])).NoCrawls);   // a stop from per-level numbers
    }
}
