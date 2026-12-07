using System.Globalization;
using System.Text.Json;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>docs/specs/routes-you-can-shape.md: the choice in force, Like you play, pins, travel, the reinc token.</summary>
public class RouteShapeTests
{
    // ---- the route's cells (plain inputs, as RouteModelTests builds them)

    /// <summary>A place at levels from..to-1, the same minutes a level and Major-eq an hour at each, well visited.</summary>
    private static IEnumerable<RouteCell> At(string place, int difficulty, double minutes, double t5PerHour, int from, int to, double? clearMinutes = null)
    {
        for (int L = from; L < to; L++) yield return new RouteCell(L, difficulty, place, minutes / 60, t5PerHour, 5, 0, 1) { ClearHours = clearMinutes / 60, ClearLevels = clearMinutes == null ? null : 0.5 };
    }

    private static RouteModel Model(params IEnumerable<RouteCell>[] places) => new(places.SelectMany(p => p).ToList());

    private static RouteAsk Fastest(int from = 10, int to = 20) => new(RouteChoice.Fastest, 50, from, to);

    // ---- the choice in force

    [Fact]
    public void TheChoiceInForceIsTheSavedOneAndLikeYouPlayNeedsAFinishedRelevel()
    {
        Assert.Equal(RoutePrefs.Balanced, RouteShape.InForce(new RoutePrefs { Choice = RoutePrefs.Balanced }, 3));
        Assert.Equal(RoutePrefs.Fastest, RouteShape.InForce(new RoutePrefs { Choice = RoutePrefs.Fastest }, 0));
        Assert.Equal(RoutePrefs.Row, RouteShape.InForce(new RoutePrefs { Choice = RoutePrefs.Row, SwitchLevel = 45 }, 3));
        Assert.Equal(RoutePrefs.Fastest, RouteShape.InForce(null, 3));                     // nothing saved: the quickest is the default
        Assert.Equal(RoutePrefs.Fastest, RouteShape.InForce(null, 0));
        Assert.Equal(RoutePrefs.Fastest, RouteShape.InForce(new RoutePrefs(), 0));
        Assert.Equal(RoutePrefs.LikeYouPlay, RouteShape.InForce(new RoutePrefs { Choice = RoutePrefs.LikeYouPlay }, 3)); // picked: kept
        Assert.Equal(RoutePrefs.Fastest, RouteShape.InForce(new RoutePrefs { Choice = RoutePrefs.LikeYouPlay }, 0));     // no finished relevel: Fastest
        Assert.Equal(RoutePrefs.Fastest, RouteShape.InForce(new RoutePrefs { Choice = RoutePrefs.Row }, 3)); // a row with no level
    }

    [Fact]
    public void AChoiceFromALaterAppReadsBackAsFastestAndKeepsItsPins()
    {
        // routes-explore adds a fourth word, See the world. Leaving the beta or going back a version must read it, not throw.
        // AppSettings writes settings.json with default options (WriteIndented only), so this reads it the same way.
        const string later = """{ "Choice": "exploreMore", "SwitchLevel": null, "Pins": [ { "Place": "Kedge Keep", "Difficulty": 0 } ], "FitToken": false, "Explore": 2 }""";
        var prefs = JsonSerializer.Deserialize<RoutePrefs>(later, new JsonSerializerOptions { WriteIndented = true })!;
        Assert.Equal(RoutePrefs.Fastest, RouteShape.InForce(prefs, 3));
        Assert.Equal(RoutePrefs.Fastest, RouteShape.InForce(prefs, 0));
        Assert.Equal(RoutePrefs.Fastest, RoutePrefs.SavedWord(prefs));
        Assert.Equal(new RoutePin("Kedge Keep", 0), Assert.Single(prefs.Pins));
        Assert.False(prefs.FitToken);
    }

    // ---- Like you play

    private static IReadOnlyDictionary<int, int> Played(params (int From, int To, int D)[] stretches) =>
        stretches.SelectMany(s => Enumerable.Range(s.From, s.To - s.From).Select(L => (L, s.D))).ToDictionary(x => x.L, x => x.D);

    [Fact]
    public void LikeYouPlayKeepsEachStretchAsYourLastThreeRelevelsPlayedItMost()
    {
        var newest = Played((1, 6, 4), (6, 10, 0), (10, 13, 2));
        var second = Played((1, 6, 4), (6, 10, 4));
        var third = Played((1, 6, 0), (6, 10, 0));
        var fourth = Played((1, 10, 4));                         // older than three: left out, or 6-9 would tie 2-2
        var route = RouteShape.LikeYouPlay([newest, second, third, fourth]);
        Assert.NotNull(route);
        Assert.Equal(4, route[1]);                               // 1-5: D4 in two of three
        Assert.Equal(0, route[7]);                               // 6-9: D0 in two of three
        Assert.Equal(2, route[10]);                              // only the newest played 10: its difficulty
        var tie = RouteShape.LikeYouPlay([Played((1, 10, 4)), Played((1, 10, 0))])!;
        Assert.Equal(4, tie[5]);                                 // a tie goes to the newest
    }

    [Fact]
    public void WithNoFinishedRelevelLikeYouPlayHasNoRoute()
    {
        Assert.Null(RouteShape.LikeYouPlay([]));
        Assert.NotNull(RouteShape.LikeYouPlay([Played((1, 50, 4))]));
    }

    [Fact]
    public void LikeYouPlayFoldsAShortFlipIntoItsLongerNeighbour()
    {
        var route = RouteShape.LikeYouPlay([Played((20, 23, 2), (23, 24, 1), (24, 30, 2), (30, 32, 4), (32, 40, 0))])!;
        Assert.Equal(2, route[23]);                              // one level of D1 between D2s
        Assert.Equal(2, route[31]);                              // two levels of D4 between D2 (now 10 long) and D0 (8 long): the longer
        Assert.Equal(0, route[39]);
        var tie = RouteShape.LikeYouPlay([Played((1, 4, 4), (4, 5, 1), (5, 8, 0))])!;
        Assert.Equal(4, tie[4]);                                 // equal neighbours: the earlier
    }

    [Fact]
    public void LikeYouPlayKeepsLongStretchesAndFoldsAShortEndIntoItsNeighbour()
    {
        var route = RouteShape.LikeYouPlay([Played((1, 2, 1), (2, 5, 2), (5, 8, 4), (8, 9, 0))])!;
        Assert.Equal(2, route[1]);                               // a one-level first stretch takes its only neighbour's
        Assert.Equal(2, route[3]);                               // three levels stay
        Assert.Equal(4, route[6]);
        Assert.Equal(4, route[8]);                               // a one-level last stretch too
        var long3 = RouteShape.LikeYouPlay([Played((1, 4, 1), (4, 7, 2))])!;
        Assert.Equal(1, long3[1]);                               // three-level ends stay
        Assert.Equal(2, long3[6]);
    }

    [Fact]
    public void ATokenRunBetweenTwoDifficultiesTakesEachLevelsNearestPlayedNotItsOwnFills()
    {
        var route = RouteShape.LikeYouPlay([Played((1, 44, 1), (44, 46, RouteShape.NoVote), (46, 51, 4))])!;
        Assert.Equal(1, route[44]);
        Assert.Equal(4, route[45]);
        Assert.Null(RouteShape.LikeYouPlay([Played((44, 46, RouteShape.NoVote))]));
    }

    [Fact]
    public void ALairTokenRunIsASingleRunAndDoesNotSetTheDifficultyOfItsLevels()
    {
        var at = DateTime.Parse("2026-11-01");
        JourneyLeg Leg(string zone, int d, int a, int b, int crawls) => new(zone, d, a, b, crawls, 30, b - a, 0);
        var j = new Journey("WAR / CLR / RNG", "CLR/RNG/WAR", "Human", at, at, at.AddHours(5), 1, 50, true, 5, 5, 4, 100, 0, 0, 49, 1,
            [Leg("Kedge Keep", 1, 40, 44, 4), Leg("Nagafen's Lair", 2, 44, 46, 1), Leg("Kedge Keep", 1, 46, 50, 4)], null, null, null, []);
        var route = RouteShape.LikeYouPlay([RouteShape.PlayedBy(j)])!;
        Assert.Equal(RouteShape.NoVote, RouteShape.PlayedBy(j)[44]);    // the token run votes for nothing
        Assert.Equal(1, route[44]);                              // the smoothing fills it with D1
        Assert.Equal(1, route[45]);
        var worked = new Journey(j.Trio, j.TrioKey, j.Race, at, at, at.AddHours(5), 1, 50, true, 5, 5, 4, 100, 0, 0, 49, 1,
            [Leg("Nagafen's Lair", 2, 44, 46, 3)], null, null, null, []);
        Assert.Equal(2, RouteShape.PlayedBy(worked)[44]);        // three crawls there is a stretch you played, not a token run
    }

    [Fact]
    public void LikeYouPlayFoldsTheShortestStretchFirst()
    {
        // D4 x6, D1 x2, D2 x1, D0 x3: the one-level D2 goes first and takes D0 (3 beats 2), so the D1 pair then joins the D4 (6 beats 4).
        // Left to right, the D1 pair would go first and the D2 level would end up D4.
        var route = RouteShape.LikeYouPlay([Played((1, 7, 4), (7, 9, 1), (9, 10, 2), (10, 13, 0))])!;
        Assert.Equal(4, route[8]);
        Assert.Equal(0, route[9]);
        Assert.Equal(0, route[12]);
    }

    [Fact]
    public void LikeYouPlayHoldsOneDifficultyOnAMixedHistoryLikeTheUsers()
    {
        // Three relevels: a D1 level at 26, Lair 44-45 D2 in two of three, Fear D1 at 46, Fear D0 at 47, Hate D4 at 48-49.
        var newest = Played((1, 26, 2), (26, 27, 1), (27, 46, 2), (46, 47, 1), (47, 48, 0), (48, 50, 4));
        var second = Played((1, 26, 2), (26, 27, 1), (27, 44, 2), (44, 47, 1), (47, 48, 0), (48, 50, 4));
        var third = Played((1, 50, 2));
        var route = RouteShape.LikeYouPlay([newest, second, third])!;
        Assert.Equal(49, route.Count);
        Assert.All(route, kv => Assert.Equal(2, kv.Value));      // every one-level flip and the two-level D4 end fold into D2
    }

    [Fact]
    public void LikeYouPlayHasNoShortStretchInsideTheRoute()
    {
        var alternating = Played(Enumerable.Range(1, 12).Select(L => (L, L + 1, L % 2 == 0 ? 2 : 1)).ToArray());
        var route = RouteShape.LikeYouPlay([alternating])!;
        var runs = route.OrderBy(k => k.Key).GroupAdjacent().ToList();
        Assert.True(runs.Count <= 2, string.Join(",", route.OrderBy(k => k.Key).Select(k => k.Value)));
    }

    // ---- pins

    [Fact]
    public void APinIsPlacedAtItsCheapestLevelsAndSaysWhatItAdds()
    {
        // Fastest is Hate D0 at 6 min a level; Kedge Keep D0 takes 8 and is open only at 14-17.
        var model = Model(At("Plane of Hate D0", 0, 6, 5, 1, 50), At("Kedge Keep D0", 0, 8, 3, 14, 18), At("Befallen D4", 4, 12, 60, 1, 50));
        var free = model.Shape(Fastest());
        var pinned = model.Shape(Fastest() with { Pins = [new RoutePin("Kedge Keep", 0)] });
        var pin = Assert.Single(pinned.Pins);
        Assert.Equal(0, pin.Difficulty);
        Assert.InRange(pin.From!.Value, 14, 17);
        Assert.Equal(pin.From + 1, pin.To);                                          // one level: one crawl there, no more
        Assert.Contains(pinned.Plan.Steps, s => s.Cell.Place == "Kedge Keep D0");
        Assert.Equal(2 / 60.0, pin.ExtraHours!.Value, 6);                            // +2 min, with no travel asked
        Assert.Equal(pinned.Hours - free.Hours, pin.ExtraHours.Value, 6);
        var onRoute = Assert.Single(model.Shape(Fastest() with { Pins = [new RoutePin("Plane of Hate", 0)] }).Pins);
        Assert.Equal(0, onRoute.ExtraHours);                                         // "already on your route"
    }

    [Fact]
    public void APinWithoutADifficultyTakesTheCheapestOneForTheChoice()
    {
        var model = Model(At("Plane of Hate D0", 0, 6, 5, 1, 50), At("Befallen D4", 4, 12, 60, 1, 50),
            At("Kedge Keep D0", 0, 8, 3, 14, 18), At("Kedge Keep D4", 4, 13, 50, 14, 18));
        Assert.Equal(0, Assert.Single(model.Shape(Fastest() with { Pins = [new RoutePin("Kedge Keep")] }).Pins).Difficulty);
        var motes = new RouteAsk(RouteChoice.MostMotes, 50, 10, 20) { Pins = [new RoutePin("Kedge Keep")] };
        Assert.Equal(4, Assert.Single(model.Shape(motes).Pins).Difficulty);
    }

    [Fact]
    public void APinWithNoNumbersWaitsAndLeavesTheRouteAsItWas()
    {
        var model = Model(At("Plane of Hate D0", 0, 6, 5, 1, 50));
        var free = model.Shape(Fastest());
        var pinned = model.Shape(Fastest() with { Pins = [new RoutePin("Plane of Sky", 4)] });
        var pin = Assert.Single(pinned.Pins);
        Assert.Null(pin.From);                                                       // "Sky: pinned. Placed once there are numbers."
        Assert.Null(pin.ExtraHours);
        Assert.Equal(free.Hours, pinned.Hours, 9);
    }

    // ---- travel

    [Fact]
    public void EachMoveBetweenPlacesCostsItsMinutesAndAShortHopIsNotWorthTwo()
    {
        // A: 12 min a level everywhere. B: 11 min at level 15 only (1 min saved), C: 1 min at level 17 only (11 min saved).
        var model = Model(At("A D4", 4, 12, 60, 1, 50), At("B D4", 4, 11, 60, 15, 16), At("C D4", 4, 1, 60, 17, 18));
        var none = model.Shape(Fastest() with { MinutesPerMove = 0 });
        Assert.Contains(none.Plan.Steps, s => s.Cell.Place == "B D4");               // free moves: every hop is taken
        Assert.Equal(4, none.Moves);
        var five = model.Shape(Fastest() with { MinutesPerMove = 5 });
        Assert.DoesNotContain(five.Plan.Steps, s => s.Cell.Place == "B D4");         // 1 min saved for 10 min of moves
        Assert.Contains(five.Plan.Steps, s => s.Cell.Place == "C D4");               // 11 min saved for 10
        Assert.Equal(2, five.Moves);
        Assert.Equal(10 / 60.0, five.TravelHours, 6);
        Assert.Equal(five.Plan.Hours + 10 / 60.0, five.Hours, 6);
    }

    [Fact]
    public void BalancedHoldsADifficultyWhenASwitchWouldNotPayForItsMoves()
    {
        // Balanced prices an hour at 2 x 50 = 100 Major-eq, so a 5 min move is 8.3 Major-eq. D4: 30 min a level at 100 Major-eq/h (score 0 a level).
        // D2 is 18 min a level: at 90/h it scores -3.8 (loses), at 110/h +1.8 (one level), at 150/h +12 (four levels).
        static RouteAsk Ask() => new(RouteChoice.Balanced, 50, 10, 20) { MinutesPerMove = 5 };
        var small = Model(At("A D4", 4, 30, 100, 10, 20), At("A D2", 2, 18, 90, 10, 14), At("A D2", 2, 18, 110, 14, 15), At("A D2", 2, 18, 90, 15, 20));
        var held = small.Shape(Ask());
        Assert.All(held.Plan.Steps, s => Assert.Equal(4, s.Cell.Difficulty));         // +1.8 does not pay two moves (16.7)
        Assert.Equal(0, held.Moves);

        var big = Model(At("A D4", 4, 30, 100, 10, 20), At("A D2", 2, 18, 90, 10, 14), At("A D2", 2, 18, 150, 14, 18), At("A D2", 2, 18, 90, 18, 20));
        var taken = big.Shape(Ask());
        Assert.Equal(0, taken.Moves);                                                  // a change of difficulty is a switching cost, not a move between places
        Assert.All(taken.Plan.Steps.Where(s => s.Level is >= 14 and < 18), s => Assert.Equal(2, s.Cell.Difficulty));
        Assert.Equal(taken.Plan.Hours, taken.Hours, 6);                                // the hours shown leave the switching cost out; it went down at 14 and stays: going back up costs 8.3, the last two levels lose only 7.7
    }

    [Fact]
    public void ARoutesHoursStopAtTheDingToTheCap()
    {
        // Cells run past the cap (the bar at 50 and beyond): the route to 50 has a step for each level 10 to 49 and none after, pins and token places included.
        var model = Model(At("Plane of Hate D0", 0, 6, 5, 1, 60), At("Kedge Keep D0", 0, 7, 3, 40, 60));
        var route = model.Shape(Fastest(10, 50) with { Pins = [new RoutePin("Kedge Keep", 0)] });
        Assert.Equal(Enumerable.Range(10, 40), route.Plan.Steps.Select(s => s.Level));
        Assert.All(route.Pins, p => Assert.True(p.To <= 50));
    }

    // ---- the token's places on the route

    [Fact]
    public void TheTokenSwitchFitsTheCheapestMissingPlacesAndSaysItsPrice()
    {
        var model = Model(At("Plane of Hate D0", 0, 6, 5, 1, 50), At("Kedge Keep D0", 0, 7, 3, 12, 19, 4),
            At("Permafrost D0", 0, 8, 3, 12, 19, 5), At("Plane of Fear D0", 0, 9, 3, 12, 19, 6));
        var ask = Fastest() with { TokenPlaces = ["Kedge Keep", "Permafrost", "Plane of Fear"], TokenStillNeeded = 2 };
        var route = model.Shape(ask);
        Assert.Equal(["Kedge Keep", "Permafrost"], route.TokenPlaces.Order());      // +1 and +2 min; Fear's +3 is left out
        Assert.Equal(3 / 60.0, route.TokenExtraHours!.Value, 6);
        var off = model.Shape(ask with { TokenStillNeeded = 0 });
        Assert.Empty(off.TokenPlaces);
        Assert.Equal(route.Hours - 3 / 60.0, off.Hours, 6);
    }

    // ---- from the log: travel and the token

    private sealed class Sink : ITrackerSink
    {
        public Dictionary<string, Visit> ById { get; } = new();
        public void OnVisitClosed(Visit v) => ById[v.Id] = v;
        public void OnVisitUpdated(Visit v) => ById[v.Id] = v;
        public IReadOnlyList<Visit> Visits => ById.Values.OrderBy(v => v.Start).ToList();
    }

    private static readonly DateTime Day = new(2026, 11, 25, 12, 0, 0);
    private static string L(DateTime t, string body) => $"[{t.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {body}";

    private const string Assigned = "You have been assigned the task 'Dungeon Crawler's Reincarnation Token'.";
    private const string Updated = "Your task 'Dungeon Crawler's Reincarnation Token' has been updated.";
    private const string Given = "You have been given: Dungeon Crawlers Reincarnation Token";

    /// <summary>One D4 crawl from zone-in at <paramref name="t"/>, done 10 minutes later, then out to a city. <paramref name="token"/>: the game's lines in the second it ends.</summary>
    private static IEnumerable<string> Crawl(DateTime t, string zone, string[]? token = null, bool tokenFirst = false)
    {
        yield return L(t, $"You have entered {zone} 4 (Refined).");
        yield return L(t.AddMinutes(1), "You gain experience! (2.000%)");
        yield return L(t.AddMinutes(1), "You have slain a ghoul!");
        var end = t.AddMinutes(10);
        if (tokenFirst) foreach (var l in token ?? []) yield return L(end, l);       // the same second, before the crawl's line
        yield return L(end, "You have completed the Dungeon Crawl and earned reward loot!");
        if (!tokenFirst) foreach (var l in token ?? []) yield return L(end, l);
        yield return L(end.AddSeconds(30), "You have entered Neriak - Commons.");
    }

    private static IReadOnlyList<Visit> Read(IEnumerable<string> lines) => ReadAll(lines).Visits;

    /// <summary>The visits and the token lines the engine kept, as the app's page data gets them.</summary>
    private static (IReadOnlyList<Visit> Visits, List<TokenSecond> Lines) ReadAll(IEnumerable<string> lines)
    {
        var s = new Sink();
        var e = new PathfinderEngine("Standin", new TrackerOptions(), s);
        e.ProcessLine(L(Day.AddMinutes(-1), "You have gained a level! Welcome to level 20!"));
        foreach (var l in lines) e.ProcessLine(l);
        e.Flush();
        return (s.Visits, e.State.TokenLines);
    }

    [Fact]
    public void TravelIsYourMinutesAMoveOnceYourLogsHaveFiveMoves()
    {
        // Six crawls, the place changing each time, the next zone-in 4 minutes after the last one ended; then a 2-hour break, not a move.
        var lines = new List<string>();
        var t = Day;
        for (int i = 0; i < 6; i++) { lines.AddRange(Crawl(t, i % 2 == 0 ? "Befallen" : "Unrest")); t = t.AddMinutes(14); }
        lines.AddRange(Crawl(t.AddHours(2), "Befallen"));
        var (visits, tokenLines) = ReadAll(lines);
        Assert.Equal(7, visits.Count(v => v.Completed));                            // the lines are crawls as the tracker reads them
        var rate = Travel.Of(visits);
        Assert.True(rate.Yours);
        Assert.Equal(5, rate.Moves);
        Assert.Equal(4, rate.Minutes, 1);

        var few = Travel.Of(Read(Crawl(Day, "Befallen").Concat(Crawl(Day.AddMinutes(14), "Unrest"))));
        Assert.False(few.Yours);                                                     // under 5 moves: the default, said so
        Assert.Equal(Travel.DefaultMinutes, few.Minutes);
    }

    [Fact]
    public void TheEightPlacesAreConfigurationAndFiveOfThemEarnAToken()
    {
        var list = ReincToken.ListOn(Day);
        Assert.Equal(8, list.Count);
        foreach (var place in new[] { "Kedge Keep", "The Ruins of Old Paineel", "Plane of Fear", "Plane of Hate", "Plane of Sky", "Nagafen's Lair" })
            Assert.Contains(place, list);
        Assert.Equal(5, ReincToken.Needed);
    }

    [Fact]
    public void TheTokenCountsTheGamesOwnLinesNotTheList()
    {
        var t = Day;
        var lines = new List<string>();
        void Add(string zone, string[]? token = null, bool first = false) { lines.AddRange(Crawl(t, zone, token, first)); t = t.AddMinutes(14); }
        Add("Plane of Hate");                                                  // listed, but before the quest: the game wrote nothing
        Add("Kedge Keep", [Assigned, Updated, Updated]);                       // the round's first
        Add("Befallen");                                                       // not listed
        Add("Kedge Keep");                                                     // a repeat: nothing
        Add("The Ruins of Old Paineel", [Updated, Updated]);
        Add("Plane of Fear", [Updated, Updated], first: true);                 // its lines a moment before the crawl's own
        var (visits, tokenLines) = ReadAll(lines);
        Assert.Equal(6, visits.Count(v => v.Completed));                            // the lines are crawls as the tracker reads them
        var token = ReincToken.Of(visits, tokenLines, Day);
        Assert.Equal(3, token.Done);
        Assert.Equal(5, token.Needed);
        Assert.Equal(["Kedge Keep", "Plane of Fear", "The Ruins of Old Paineel"], token.DonePlaces.Order());
        Assert.Equal(5, token.Missing.Count);
        Assert.Contains("Plane of Hate", token.Missing);
        Assert.DoesNotContain("Kedge Keep", token.Missing);
    }

    [Fact]
    public void TheFifthPlaceEndsTheRoundAndTheNextStartsFromNothing()
    {
        var t = Day;
        var lines = new List<string>();
        void Add(string zone, string[] token) { lines.AddRange(Crawl(t, zone, token)); t = t.AddMinutes(14); }
        Add("Kedge Keep", [Assigned, Updated, Updated]);
        Add("Plane of Fear", [Updated, Updated]);
        Add("Plane of Hate", [Updated, Updated]);
        Add("Nagafen's Lair", [Updated, Updated]);
        Add("The Ruins of Old Paineel", [Updated, Updated, Given]);
        Add("Kedge Keep", [Assigned, Updated, Updated]);                       // round two
        var read = ReadAll(lines);
        var token = ReincToken.Of(read.Visits, read.Lines, Day);
        Assert.Equal(1, token.Done);
        Assert.Equal(["Kedge Keep"], token.DonePlaces);
        Assert.Equal(7, token.Missing.Count);
    }
}

public class RoutePrefsCheckTests
{
    [Fact]
    public void TheEngineCheckKeepsAKnownWordALevelInsideTheCapAndAtMostEightPins()
    {
        Assert.NotNull(RoutePrefs.Check(new RoutePrefs { Choice = RoutePrefs.Balanced }, 50));
        Assert.Null(RoutePrefs.Check(new RoutePrefs { Choice = "exploreMore" }, 50));            // a word only a later app writes isn't the player's pick here
        Assert.Null(RoutePrefs.Check(new RoutePrefs { Choice = RoutePrefs.Row }, 50));           // a row needs its level
        Assert.Null(RoutePrefs.Check(new RoutePrefs { Choice = RoutePrefs.Row, SwitchLevel = 51 }, 50));
        Assert.NotNull(RoutePrefs.Check(new RoutePrefs { Choice = RoutePrefs.Row, SwitchLevel = 50 }, 50));
        Assert.Null(RoutePrefs.Check(new RoutePrefs { Pins = [new RoutePin("Kedge Keep", 5)] }, 50));
        Assert.Null(RoutePrefs.Check(new RoutePrefs { Pins = [.. Enumerable.Range(0, 9).Select(i => new RoutePin("Place " + i))] }, 50));
        var one = RoutePrefs.Check(new RoutePrefs { Pins = [new RoutePin("The Ruins of Old Paineel", 4), new RoutePin("ruins of old paineel")] }, 50)!;
        Assert.Equal(new RoutePin("ruins of old paineel"), Assert.Single(one.Pins));             // one pin a place: the second replaces the first
    }
}

/// <summary>The words the page only draws (engineering rule 4): where a leg's time comes from, Balanced's price, short place names, the token's places with no numbers.</summary>
public class RouteWordsTests
{
    private static RouteStep Step(int level, int own, int shared) => new(level, new RouteCell(level, 4, "Befallen D4", 0.1, 60, own, shared, own == 0 ? 0 : 1), 0.1, 6);

    [Fact]
    public void EachLegSaysWhoseNumbersItsTimeRestsOn()
    {
        Assert.Equal("your visits", new RoutePlan([Step(1, 5, 0), Step(2, 4, 0)], []).Legs[0].Source);
        Assert.Equal("players who share", new RoutePlan([Step(1, 0, 6), Step(2, 0, 6)], []).Legs[0].Source);
        Assert.Equal("your visits and players who share", new RoutePlan([Step(1, 5, 0), Step(2, 2, 6)], []).Legs[0].Source);   // one leg, both kinds of level
    }

    [Fact]
    public void BalancedNamesItsThresholdAndTheRateItIsAMultipleOf()
    {
        var (threshold, words) = RouteShape.BalancedPrice(50);
        Assert.Equal(100, threshold);
        Assert.Equal("twice the 50 Major-eq/h a trio farming motes usually earns", words);
    }

    [Fact]
    public void SwitchWordsAndRowNamesComeFromTheEngine()
    {
        Assert.Equal("D4 to 40, then fastest", RouteShape.SwitchWords(40, 1, 50));
        Assert.Equal("D4 all the way", RouteShape.SwitchWords(50, 1, 50));
        Assert.Equal("fastest all the way", RouteShape.SwitchWords(null, 1, 50));
        Assert.Equal("Fastest 1–50", RouteShape.RowName(1, 1, 50));
    }

    private static List<RouteStep> Steps(int from, int to, Func<int, int> difficulty) =>
        Enumerable.Range(from, to - from).Select(L => new RouteStep(L, new RouteCell(L, difficulty(L), $"Befallen D{difficulty(L)}", 0.1, 60, 5, 0, 1) { ClearHours = 0.5, ClearLevels = 0.5 }, 0.1, 6)).ToList();

    [Fact]
    public void RouteWordsReadEveryLevelNotTheLastD4()
    {
        Assert.Equal("D4 all the way", RouteShape.RouteWords(Steps(1, 50, _ => 4), 1, 50));
        Assert.Equal("D4 to 40, then D3", RouteShape.RouteWords(Steps(1, 50, L => L < 40 ? 4 : 3), 1, 50));
        Assert.Equal("D3 all the way", RouteShape.RouteWords(Steps(1, 50, _ => 3), 1, 50));
        Assert.Equal("D0–D2 all the way", RouteShape.RouteWords(Steps(1, 50, L => L % 3), 1, 50));   // Fastest's card
        // The report: D3 early and D4 at the top is not "D4 all the way".
        Assert.Equal("D4 to 30, then D1–D3", RouteShape.RouteWords(Steps(1, 50, L => L < 30 ? 4 : 1 + L % 3), 1, 50));
        Assert.Equal("D4 at 30–50 · D3 elsewhere", RouteShape.RouteWords(Steps(1, 50, L => L < 30 ? 3 : 4), 1, 50));
        Assert.Equal("D4 at 1–30, 40–50 · D3 elsewhere", RouteShape.RouteWords(Steps(1, 50, L => L is >= 30 and < 40 ? 3 : 4), 1, 50));
        Assert.Equal("D4 at 39–43, 46–50 · D1–D3 elsewhere", RouteShape.RouteWords(Steps(39, 50, L => L is >= 43 and < 46 ? 1 + L % 3 : 4), 39, 50));
        Assert.Equal("D4 all but 40", RouteShape.RouteWords(Steps(35, 50, L => L == 40 ? 0 : 4), 35, 50));   // one odd level is not a list
        Assert.Equal("D4 at 30 of 49 levels · D2 elsewhere", RouteShape.RouteWords(Steps(1, 50, L => L % 5 < 2 ? 2 : 4).Where(s => s.Level < 50).ToList(), 1, 50));
        var gap = Steps(1, 50, _ => 4).Where(s => s.Level != 20).ToList();
        Assert.Equal("D4 all the way", RouteShape.RouteWords(gap, 1, 50));
    }

    [Fact]
    public void SameWordsDifferentPlacesSayWhereTheyDiffer()
    {
        var most = Steps(1, 50, _ => 4);
        var balanced = Steps(1, 50, L => 4).Select(s => s.Level >= 39 ? s with { Cell = s.Cell with { Place = "Quick D4" } } : s).ToList();
        Assert.Equal("D4 all the way, quicker places 39–50", RouteShape.WordsWhereItDiffers("D4 all the way", balanced, most));
        Assert.Equal("D4 all the way", RouteShape.WordsWhereItDiffers("D4 all the way", most, most));
    }
    [Fact]
    public void ABalancedSwitchLevelOffTheStepsOfFiveGetsItsOwnRow()
    {
        var cells = Enumerable.Range(1, 49).SelectMany(L => new[] { new RouteCell(L, 4, "Befallen D4", 0.12, 60, 5, 0, 1), new RouteCell(L, 0, "Befallen D0", 0.08, 5, 5, 0, 1) }).ToList();
        var model = new RouteModel(cells);
        Assert.DoesNotContain(model.Rows(1, 50), r => r.SwitchLevel == 42);
        var rows = model.Rows(1, 50, also: [42]);
        Assert.Contains(rows, r => r.SwitchLevel == 42);
        Assert.Equal(rows.Select(r => r.SwitchLevel).OrderByDescending(x => x), rows.Select(r => r.SwitchLevel));
    }

    [Theory]
    [InlineData("The Ruins of Old Paineel", "Hole")]
    [InlineData("The Ruins of Old Guk", "Guk")]
    [InlineData("Kedge Keep", "Kedge")]
    [InlineData("Permafrost Keep", "Permafrost")]
    [InlineData("Plane of Fear", "Fear")]
    [InlineData("Plane of Sky", "Sky")]
    [InlineData("Nagafen's Lair", "Nagafen's Lair")]
    [InlineData("The Ruins of Sebilis", "Sebilis")]
    [InlineData("The Mines of Nurga", "Nurga")]
    [InlineData("The Temple of Droga", "Droga")]
    [InlineData("The City of Mist", "City of Mist")]
    [InlineData("Karnor's Castle", "Karnor's Castle")]
    [InlineData("Howling Stones", "Howling Stones")]
    public void TheTokensPlacesHaveShortNames(string place, string expected) => Assert.Equal(expected, ReincToken.ShortName(place));

    [Fact]
    public void TheCardNamesTheMissingPlacesWithNoNumbersWhenFewerHaveThemThanTheTokenNeeds()
    {
        var cells = new[] { new RouteCell(10, 4, "Kedge Keep D4", 0.1, 60, 5, 0, 1) { ClearHours = 0.5, ClearLevels = 0.5 }, new RouteCell(11, 4, "Plane of Fear D4", 0.1, 60, 5, 0, 1) { ClearHours = 0.5, ClearLevels = 0.5 }, new RouteCell(30, 4, "Plane of Sky D4", 0.1, 60, 5, 0, 1) { ClearHours = 0.5, ClearLevels = 0.5 } };
        string[] missing = ["Kedge Keep", "Plane of Fear", "Plane of Sky", "Plane of Hate", "Nagafen's Lair"];
        // From 1 to 20 only Kedge and Fear have numbers: 2 of the 4 the token needs, so the other three are named.
        Assert.Equal(["Plane of Sky", "Plane of Hate", "Nagafen's Lair"], ReincToken.NoNumbers(missing, cells, 1, 20, 4));
        // Enough have numbers (all of the 3 still needed): nothing to say, the rest are simply not needed.
        Assert.Empty(ReincToken.NoNumbers(missing, cells, 1, 50, 3));
        Assert.Empty(ReincToken.NoNumbers(missing, cells, 1, 20, 0));
    }
}

internal static class RunExtensions
{
    public static IEnumerable<(int D, int Length)> GroupAdjacent(this IEnumerable<KeyValuePair<int, int>> levels)
    {
        int? d = null;
        int n = 0;
        foreach (var kv in levels)
        {
            if (d == kv.Value) { n++; continue; }
            if (d != null) yield return (d.Value, n);
            d = kv.Value; n = 1;
        }
        if (d != null) yield return (d.Value, n);
    }
}
