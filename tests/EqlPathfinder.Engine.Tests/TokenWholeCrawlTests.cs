using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>docs/specs/token-run-whole-crawl.md: a token run is the whole finished crawl, however many levels it earned.</summary>
public class TokenWholeCrawlTests
{
    private const string Paineel = "Ruins of Old Paineel D0";
    private static readonly DateTime Day = new(2026, 11, 20, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>A crawl shaped like a real one: one visit, 68 active minutes, from 43 to 46 (3.9 levels of XP), finished.</summary>
    private static LevelingSegment Crawl() =>
        new(Paineel, "Ruins of Old Paineel", 0, Day, 43, 68, 3.9, 20, 0, 0, 300, 0, 0) { Completed = true, Ended = true };

    private static IEnumerable<LevelingSegment> Befallen() =>
        Enumerable.Range(38, 12).Select(L => new LevelingSegment("Befallen D4", "Befallen", 4, Day.AddDays(-1).AddHours(L), L, 10, 0.99, 20, 0, 0, 100, 0, 0) { Completed = true, Ended = true });

    private static IEnumerable<LevelingSegment> TheirD4() =>
        Enumerable.Range(38, 12).Select(L => new LevelingSegment("Ruins of Old Paineel D4", "Ruins of Old Paineel", 4, Day.AddDays(-2).AddHours(L), L, 14, 0.99, 20, 0, 0, 100, 0, 0) { Completed = true, Ended = true });

    private static RouteModel Model(bool sharedD4 = false) =>
        new(RouteModel.Cells(AskData.From(Befallen().Append(Crawl()), Day.AddDays(-30), Day, drift: false, minDifficulties: 1).Places,
            sharedD4 ? AskData.From(TheirD4(), Day.AddDays(-30), Day, drift: false, minDifficulties: 1).Places : []));

    /// <summary>The place's other play: an unfinished visit that counts, beside the finished crawl the speed numbers leave out.</summary>
    private static LevelingSegment Hunt() =>
        new(Paineel, "Ruins of Old Paineel", 0, Day.AddDays(-5), 41, 28, 0.6, 20, 0, 0, 38, 0, 0) { Ended = true };

    /// <summary>Report #53's state: the player's only clear was played before the DDD nerf, so Ask's speeds leave it out; short crawls elsewhere stay in.</summary>
    [Fact]
    public void AClearTheSpeedNumbersLeaveOutStillPricesItsPlace()
    {
        var places = AskData.From(Befallen().Append(Hunt()), Day.AddDays(-30), Day, drift: false, minDifficulties: 1, clears: [Crawl()]).Places;
        var route = new RouteModel(RouteModel.Cells(places, [])).Shape(Ask());
        var run = Assert.Single(route.Plan.Runs);
        Assert.Equal(68, run.Hours * 60, 0);   // not the ten minutes of the crawls beside it
        Assert.Null(places.Single(p => p.Place == Paineel).Minutes[44 - 1]);   // the clear gives no speed: only its length
    }

    private static RouteAsk Ask() => new(RouteChoice.Fastest, 50, 40, 50) { TokenPlaces = ["Ruins of Old Paineel"], TokenStillNeeded = 1 };

    [Fact]
    public void ACrawlOverSeveralLevelsIsPricedAtItsWholeActiveTime()
    {
        var route = Model().Shape(Ask());
        var run = Assert.Single(route.Plan.Runs);
        Assert.Equal(68, run.Hours * 60, 0);   // never a level's slice (about 13)
    }

    [Fact]
    public void TheSameWhereAnotherDifficultyIsTheTokenPlace()
    {
        var route = Model(true).Shape(Ask());
        var run = Assert.Single(route.Plan.Runs);
        Assert.Equal(68, run.Hours * 60, 0);
    }

    private static ShapedRoute Solved(RouteModel model, int from = 40, double banksPast = 0) =>
        model.Shape(Ask() with { From = from, BanksPastCap = banksPast > 0 });

    [Fact]
    public void AWholeClearOfSeveralLevelsCarriesItsXpIntoTheLevelsAfterItAndReachesTheLevelItEnds()
    {
        var route = Solved(Model(true));
        var run = Assert.Single(route.Plan.Runs);
        Assert.Equal(run.Level + 3, run.Reaches);                                          // 3.9 levels of XP from an empty bar: 3 dings
        Assert.All(route.Plan.Steps.Where(s => s.Level >= run.Level && s.Level < run.Reaches), s => Assert.Equal(0, s.Share, 9));
        Assert.Equal(0.1, route.Plan.Steps.Single(s => s.Level == run.Reaches).Share, 6);   // the rest of the XP is 0.9 of the level it reaches
        Assert.All(route.Plan.Legs, l => Assert.False(l.From < run.Reaches && l.To > run.Level && l.From >= run.Level));   // no leg over a level the run covers
        Assert.DoesNotContain(route.Plan.Legs, l => l.Hours <= 0);
    }

    [Fact]
    public void TheCarryUsesEachLevelsOwnPenaltyAndNeverTheLevelsTheOldCrawlGained()
    {
        // 3.9 levels of rank-0 XP: at a 2.0 bar it is 1.95 levels of bars, so it reaches one level on (3.9 would suggest three).
        var cells = RouteModel.Cells(AskData.From(Befallen().Append(Crawl()), Day.AddDays(-30), Day, drift: false, minDifficulties: 1).Places, []);
        var route = new RouteModel(cells, new Xp(null, 2.0)).Shape(Ask());
        var run = Assert.Single(route.Plan.Runs);
        Assert.Equal(run.Level + 1, run.Reaches);
        Assert.Equal(3.9 / 2.0, run.Levels, 6);
    }

    [Fact]
    public void ARunsWordsSayWhereItReachesAndNeverAWholeLevelUnderOne()
    {
        var run = new RouteCrawl("Paineel D4", 4, 44, 1.1, 5, 2.6, "your visits") { Reaches = 46 };
        Assert.Equal("One run at 44 · reaches 46", RouteShape.RunLegWords(run, false, 50));
        Assert.Equal("One run at 44 · 90% of a level", RouteShape.RunLegWords(run with { Reaches = 44, Levels = 0.95 }, false, 50));
        var over = run with { Level = 48, Reaches = 50, Past = true };
        Assert.Equal("One run at 48 · reaches 50 · the rest is banked in 50's bar", RouteShape.RunLegWords(over, true, 50));
        Assert.Equal("One run at 48 · reaches 50", RouteShape.RunLegWords(over, false, 50));
    }

    // Decisions 12-02 (docs/specs/token-run-whole-crawl.md): the raw clear, where a token run is offered, and a borrowed time says so.

    /// <summary>A clear Ask's speeds leave out is priced at its raw minutes: the pace drift scales the visits Ask keeps, never the clear (68, not 45).</summary>
    [Fact]
    public void AClearLeftOutForTheNerfIsPricedAtItsRawMinutes()
    {
        var now = new DateTime(2026, 11, 16, 12, 0, 0);
        var old = now.AddDays(-60);
        var kept = Enumerable.Range(0, 7).SelectMany(i => new[]
        {
            Visit($"Zone{i} D4", 10 + i * 5, 20, old), Visit($"Zone{i} D4", 10 + i * 5, 10 * Math.Sqrt(2), now.AddDays(-30)), Visit($"Zone{i} D4", 10 + i * 5, 10, now.AddDays(-1)),
        }).Append(Hunt() with { Start = now.AddDays(-5) }).ToList();
        var clear = Crawl() with { Start = old };
        var data = AskData.From(kept, Day.AddDays(-90), now, minDifficulties: 1, clears: [clear]);
        Assert.NotNull(data.Drift);
        Assert.Equal(68, data.Places.Single(p => p.Place == Paineel).Runs!.Minutes[43 - 1], 6);
    }

    private static LevelingSegment Visit(string place, int level, double minutesPerLevel, DateTime start) =>
        new(place, place[..^3], 4, start, level, minutesPerLevel * 2, 2, 0, 0, 0, 40, 0, 200) { Ended = true };

    /// <summary>Paineel D4 levels faster than Befallen (3 minutes a level), so the route plays Paineel D4 and a D4 run there would save the move: the picker must still offer only D0, the one difficulty finished there.</summary>
    private static IEnumerable<LevelingSegment> PaineelAt(int d, double minutes, int from = 38, int count = 12) =>
        Enumerable.Range(from, count).Select(L => new LevelingSegment($"Ruins of Old Paineel D{d}", "Ruins of Old Paineel", d, Day.AddDays(-L), L, minutes, 0.99, 20, 0, 0, 100, 0, 0) { Ended = true });

    [Fact]
    public void ATokenRunIsOfferedAtADifficultyYouHaveFinishedThere()
    {
        var visits = Befallen().Append(Crawl()).Concat(PaineelAt(4, 3, 45, 1)).Concat(PaineelAt(2, 30));
        var model = new RouteModel(RouteModel.Cells(AskData.From(visits, Day.AddDays(-90), Day, drift: false, minDifficulties: 1).Places, []));
        var route = model.Shape(Ask());
        Assert.Contains(route.Plan.Steps, s => s.Cell.Place.EndsWith("Paineel D4"));   // the route does level there, so a D4 run would save the move
        var run = Assert.Single(route.Plan.Runs);
        Assert.Equal(0, run.Difficulty);
        Assert.Equal("your visits", run.Source);
    }

    /// <summary>No finished crawl at the place: the easiest difficulty, priced from the crawls at other places, and it says so.</summary>
    [Fact]
    public void WithNoFinishedCrawlThereTheTokenRunIsTheEasiestAndSaysItsTimeIsFromOtherPlaces()
    {
        var visits = Befallen().Concat(PaineelAt(4, 3, 45, 1)).Concat(PaineelAt(2, 30)).Concat(PaineelAt(0, 30));
        var model = new RouteModel(RouteModel.Cells(AskData.From(visits, Day.AddDays(-90), Day, drift: false, minDifficulties: 1).Places, []));
        var route = model.Shape(Ask());
        Assert.Contains(route.Plan.Steps, s => s.Cell.Place.EndsWith("Paineel D4"));
        var run = Assert.Single(route.Plan.Runs);
        Assert.Equal(0, run.Difficulty);
        Assert.StartsWith(RouteModel.BorrowedSource, run.Source);
        Assert.Equal("a guess from your crawls at other places near level " + run.Level, run.Source);
    }

    /// <summary>Two places with a 1h clear worth 2.4 levels each; Kedge is slow at 44 to 47 so the runs want to sit there.</summary>
    private static RouteAnswer TwoRuns(params string[] places)
    {
        var cells = new List<RouteCell>();
        for (int L = 40; L < 50; L++)
        {
            cells.Add(new RouteCell(L, 1, "Kedge Keep D1", L is >= 44 and <= 47 ? 10 : 1, 60, 5, 0, 1));
            foreach (var p in places) cells.Add(new RouteCell(L, 0, p + " D0", 50, 60, 5, 0, 1) { RunHours = 1, RunLevels = 2.4, ClearHours = 1, ClearLevels = 2.4 });
        }
        return RouteAnswers.RouteFor(new RouteInputs
        {
            From = 40,
            To = 50,
            FarmRate = 50,
            Farmed = [3, 4],
            CellsRevision = "w" + places.Length,
            Cells = cells,
            Choice = RoutePrefs.Fastest,
            FitToken = true,
            TokenNeeded = places.Length,
            TokenMissing = places,
        });
    }

    [Fact]
    public void ASecondRunInsideTheFirstsLevelsStartsWhereTheFirstStops()
    {
        var runs = TwoRuns("Plane of Hate", "Guk").Route.Plan.Runs.OrderBy(r => r.Level).ToList();
        Assert.Equal(2, runs.Count);
        Assert.True(runs[1].Level >= runs[0].Reaches, $"{runs[0].Level}-{runs[0].Reaches} then {runs[1].Level}");   // never "One run at 44 · reaches 48" for a run played at 46
        Assert.True(runs[1].Reaches > runs[1].Level);
    }

    [Fact]
    public void ARunStopSpansTheLevelsItReachesAndTheNextStopStartsThere()
    {
        var a = TwoRuns("Plane of Hate");
        var run = Assert.Single(a.Stops, s => s.Run);
        Assert.Equal(44, run.From);
        Assert.Equal(46, run.To);
        Assert.True(run.Whole);
        Assert.Contains("reaches 46", run.Words);
        Assert.Equal("", run.Share);
        var next = a.Stops[a.Stops.ToList().IndexOf(run) + 1];
        Assert.Equal(46, next.From);
    }

    /// <summary>A place whose only play is the left-out clear (no kept visit there) still has its clear: 68 minutes, not the crawls beside it.</summary>
    [Fact]
    public void APlaceWithOnlyALeftOutClearStillPricesItsRun()
    {
        var places = AskData.From(Befallen(), Day.AddDays(-30), Day, drift: false, minDifficulties: 1, clears: [Crawl()]).Places;
        Assert.Equal(68, places.Single(p => p.Place == Paineel).Runs!.Minutes[43 - 1], 6);
        var run = Assert.Single(new RouteModel(RouteModel.Cells(places, [])).Shape(Ask()).Plan.Runs);
        Assert.Equal(68, run.Hours * 60, 0);
        Assert.Equal("your visits", run.Source);
    }
}
