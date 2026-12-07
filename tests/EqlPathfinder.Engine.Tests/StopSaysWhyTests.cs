using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Pages;

namespace EqlPathfinder.Engine.Tests;

/// <summary>Every stop says why it is there, and a stop none of your visits back says its next best way (docs/specs/stop-says-why.md): the engine owns every fact the pages draw.</summary>
public class StopSaysWhyTests
{
    private const string Guk = "Ruins of Old Guk D0", Befallen = "Befallen D1", Mistmoore = "Castle of Mistmoore D1";

    private static RouteCell Cell(int level, string place, double hours, int own, int shared, int solo = 0, double t5 = 10)
    {
        int d = int.Parse(place[^1].ToString());
        return new RouteCell(level, d, place, hours, t5, own, shared, own == 0 ? 0 : 0.5) { SharedSolo = solo, SharedAt = shared, SoloAt = solo };
    }

    private static RouteInputs Inputs(IEnumerable<RouteCell> cells, int from = 18, int to = 25, string choice = RoutePrefs.Fastest, IReadOnlyList<RoutePin>? pins = null) => new()
    {
        From = from,
        To = to,
        Choice = choice,
        FarmRate = 100,
        Farmed = [3, 4],
        Cells = cells.ToList(),
        CellsRevision = "r",
        Pins = pins ?? [],
        FitToken = false,
    };

    /// <summary>Guk D0 is quickest at 18-24 on 2 shared solo runs (more at 22-24); Befallen D1 at 18-20 and Mistmoore D1 at 18-24 are the better-covered ways round it.</summary>
    private static List<RouteCell> Fresh(int gukOwn = 0, int gukSharedFirst = 2, int gukSharedLate = 6)
    {
        var cells = new List<RouteCell>();
        for (int l = 18; l <= 24; l++)
        {
            int runs = l < 22 ? gukSharedFirst : gukSharedLate;
            cells.Add(Cell(l, Guk, 0.5, gukOwn, runs, runs));
            if (l <= 20) cells.Add(Cell(l, Befallen, 0.55, 0, 5, 5));
            cells.Add(Cell(l, Mistmoore, 0.6, 0, 5, 5));
        }
        return cells;
    }

    private static RouteStop GukStop(RouteAnswer a) => a.Stops.First(s => s.Place == Guk);

    [Fact]
    public void StopWhySaysSharedCounts()
    {
        var why = GukStop(RouteAnswers.RouteFor(Inputs(Fresh()))).Why!;
        Assert.Equal("players who share: 2 runs at level 18, both solo · most at 22–25", why.Long);
        Assert.Equal("players who share: 2 runs at 18", why.Short);
        Assert.Equal((0, 2, 2), (why.OwnVisits, why.SharedRuns, why.Solo));
    }

    [Fact]
    public void StopWhySaysSoloAndGroupWords()
    {
        string Words(int runs, int solo) => GukStop(RouteAnswers.RouteFor(Inputs(Fresh(gukSharedLate: runs).Select(c => c.Place == Guk ? c with { SharedVisits = runs, SharedSolo = solo, SharedAt = runs, SoloAt = solo } : c)))).Why!.Long;
        Assert.Equal("players who share: 1 run at level 18, solo", Words(1, 1));
        Assert.Equal("players who share: 5 runs at level 18, all solo", Words(5, 5));
        Assert.Equal("players who share: 4 runs at level 18, 3 solo", Words(4, 3));
        Assert.Equal("players who share: 4 runs at level 18, all in groups", Words(4, 0));
    }

    [Fact]
    public void StopWhyMostAtWhenThin()
    {
        // The busiest level has 3 against 2: not twice, so nothing about "most at".
        var why = GukStop(RouteAnswers.RouteFor(Inputs(Fresh(gukSharedLate: 3)))).Why!;
        Assert.Equal("players who share: 2 runs at level 18, both solo", why.Long);
        Assert.Null(why.MostFrom);
        // Exactly twice does show it.
        var twice = GukStop(RouteAnswers.RouteFor(Inputs(Fresh(gukSharedLate: 4)))).Why!;
        Assert.Equal((22, 25), (twice.MostFrom, twice.MostTo));
    }

    [Fact]
    public void StopWhySaysYourVisitsAndBoth()
    {
        var own = GukStop(RouteAnswers.RouteFor(Inputs(Fresh(gukOwn: 6, gukSharedFirst: 0, gukSharedLate: 0)))).Why!;
        Assert.Equal("your 6 visits here", own.Long);
        Assert.Equal("your 6 visits", own.Short);
        var both = GukStop(RouteAnswers.RouteFor(Inputs(Fresh(gukOwn: 3, gukSharedFirst: 9, gukSharedLate: 9)))).Why!;
        Assert.Equal("your 3 visits here · players who share: 9 runs at level 18", both.Long);
        Assert.Equal("your 3 visits", both.Short);
        var one = GukStop(RouteAnswers.RouteFor(Inputs(Fresh(gukOwn: 1, gukSharedFirst: 0, gukSharedLate: 0)))).Why!;
        Assert.Equal("your 1 visit here", one.Long);
    }

    [Fact]
    public void NextBestCoversTheStopsLevels()
    {
        var cells = Fresh().Concat(Enumerable.Range(25, 3).Select(l => Cell(l, Mistmoore, 0.6, 0, 5, 5))).ToList();
        var a = RouteAnswers.RouteFor(Inputs(cells, to: 28));
        var best = GukStop(a).NextBest!;
        Assert.Equal(["Befallen D1 18–21", "Castle of Mistmoore D1 from 21"], best.Places.Select(p => p.Carries ? $"{p.Name} from {p.From}" : $"{p.Name} {p.From}–{p.To}"));
        Assert.Equal(0, best.More);
        // 3 levels at +0.05 h and 4 at +0.1 h: 33 min against the whole route (the other levels are held).
        Assert.Equal(33, Math.Round(best.Hours * 60));
        Assert.Equal("+33 min", best.Price);
        Assert.Equal("Befallen D1 18–21, then Castle of Mistmoore D1 from 21 · +33 min", best.Line);
    }

    [Fact]
    public void NextBestIsPricedWithMajorEqOffFastest()
    {
        var cells = Fresh().Select(c => c.Place == Guk ? c : c with { T5PerHour = 7 }).ToList();
        // Most motes weighs Major-eq only: Guk (10 an hour) beats the others (7), so the way round costs Major-eq.
        var best = GukStop(RouteAnswers.RouteFor(Inputs(cells, choice: RoutePrefs.MostMotes))).NextBest!;
        Assert.EndsWith(" Major-eq", best.Price);
        Assert.Contains("−", best.Price);
        Assert.DoesNotContain("Major-eq", GukStop(RouteAnswers.RouteFor(Inputs(cells))).NextBest!.Price);
    }

    [Fact]
    public void NextBestOnlyWhereNoVisitOfYours()
    {
        Assert.NotNull(GukStop(RouteAnswers.RouteFor(Inputs(Fresh()))).NextBest);
        Assert.Null(GukStop(RouteAnswers.RouteFor(Inputs(Fresh(gukOwn: 2)))).NextBest);
        var pinned = GukStop(RouteAnswers.RouteFor(Inputs(Fresh(), pins: [new RoutePin("Ruins of Old Guk", 0)])));
        Assert.True(pinned.Pinned);
        Assert.Null(pinned.NextBest);
        Assert.NotNull(pinned.Why);   // a pinned stop still says why
        // A try and a token run have their own words, never a next best.
        var tried = RouteAnswers.RouteFor(Inputs(Fresh(), choice: RoutePrefs.MostMotes)).Stops;
        Assert.All(tried.Where(s => s.Try || s.Run), s => Assert.Null(s.NextBest));
        var token = RouteAnswers.RouteFor(Inputs(Fresh().Select(c => c.Place == Guk ? c with { RunHours = 0.4, RunLevels = 2.0 } : c)) with { FitToken = true });
        Assert.All(token.Stops.Where(s => s.Run), s => Assert.Null(s.NextBest));
    }

    [Fact]
    public void NowPageAndRoutePageCarryTheSameWhy()
    {
        var a = RouteAnswers.RouteFor(Inputs(Fresh()));
        var stop = GukStop(a);
        var now = NowAnswers.Of(new NowInputs("k", [], 50, a));
        var first = System.Text.Json.JsonSerializer.SerializeToNode(Live.TrackerService.NowPage(now, 50, null), System.Text.Json.JsonSerializerOptions.Web)!["first"]![0]!;
        var legs = System.Text.Json.JsonSerializer.SerializeToNode(RoutePage.Of(a, new RouteCards([], [], new Dictionary<int, string>()), false), System.Text.Json.JsonSerializerOptions.Web)!["legs"]!.AsArray();
        var leg = legs.First(l => l!["from"]!.GetValue<int>() == stop.From)!;
        Assert.Equal(Guk, first["place"]!.GetValue<string>());
        Assert.Equal(stop.Why!.Long, first["why"]!["long"]!.GetValue<string>());
        Assert.Equal(stop.Why.Long, leg["why"]!.GetValue<string>());
        Assert.Equal(stop.NextBest!.Line, first["nextBest"]!["line"]!.GetValue<string>());
        Assert.Equal(stop.NextBest.Line, leg["nextBest"]!.GetValue<string>());
    }

    [Fact]
    public void StopWhyCountsTheStopsOwnLevelNotItsNeighbours()
    {
        // Level 17 has 5 runs, 18 has 2, 19 has 9: the window reads 5 or 9 around 18, the reason says level 18's 2 (the cells come from RouteModel.Cells).
        PlaceLevels Place(string name, int[] crawls) => new(name, Enumerable.Repeat((double?)30, 49).ToArray(), Enumerable.Repeat(5.0, 49).ToArray(), crawls, new DateTime?[49]);
        int[] shared = new int[49], solo = new int[49];
        (shared[16], shared[17], shared[18], shared[19], shared[20]) = (5, 2, 9, 9, 9);
        (solo[16], solo[17], solo[18]) = (1, 2, 4);
        var cells = RouteModel.Cells([], [Place(Guk, shared)], [Place(Guk, solo)]);
        var why = GukStop(RouteAnswers.RouteFor(Inputs(cells, 18, 21))).Why!;
        Assert.StartsWith("players who share: 2 runs at level 18, both solo · most at 19–21", why.Long);
        // A first level with no runs of its own (the window reaches it) names the first level that has some.
        shared[17] = 0;
        var gap = GukStop(RouteAnswers.RouteFor(Inputs(RouteModel.Cells([], [Place(Guk, shared)], [Place(Guk, solo)]), 18, 21))).Why!;
        Assert.StartsWith("players who share: 9 runs at level 19", gap.Long);
    }

    [Fact]
    public void NextBestIsNullWhereNoOtherPlaceHasNumbers()
    {
        var only = GukStop(RouteAnswers.RouteFor(Inputs(Fresh().Where(c => c.Place == Guk))));
        Assert.Null(only.NextBest);
        Assert.EndsWith(" · the only place with numbers at 18–25", only.Why!.Long);
        Assert.DoesNotContain("only place", only.Why.Short);
    }

    [Fact]
    public void NoReasonBesideNoNumbers()
    {
        // Level 22 has no numbers at any place: a gap, never a stop, so nothing has a reason or a next best there.
        var a = RouteAnswers.RouteFor(Inputs(Fresh().Where(c => c.Level != 22)));
        Assert.Equal(22, a.ReachesTo);
        Assert.All(a.Stops, s => Assert.False(s.From <= 22 && 22 < s.To));
        Assert.All(a.Stops, s => Assert.NotNull(s.Why));
        // Every next best stops at the level the hours reach, and a stop that starts there or later has none.
        Assert.All(a.Stops.Where(s => s.NextBest != null), s => Assert.All(s.NextBest!.Places, p => Assert.True(p.To <= a.ReachesTo)));
        Assert.All(a.Stops.Where(s => s.From >= a.ReachesTo), s => Assert.Null(s.NextBest));
        Assert.Empty(RouteAnswers.RouteFor(Inputs([])).Stops);
    }

    [Fact]
    public void EveryViewReadsTheSameFacts()
    {
        var a = RouteAnswers.RouteFor(Inputs(Fresh()));
        var stop = GukStop(a);
        var ahead = a.Ahead(0).Stops.First(s => s.Place == Guk);
        Assert.Equal(stop.Why, ahead.Why);
        Assert.Equal(stop.NextBest!.Line, ahead.NextBest!.Line);
        foreach (var box in new[] { a.Strip.First(b => b.Place == Guk), a.First.First(b => b.Place == Guk) })
        {
            Assert.Equal(stop.Why, box.Why);
            Assert.Equal(stop.NextBest!.Line, box.NextBest!.Line);
        }
        Assert.Same(a.Stops[0].NextBest, a.Stops[0].NextBest);   // worked out once per answer
    }

    [Fact]
    public void CellsCountTheSharedSoloRuns()
    {
        PlaceLevels Place(string name, int crawls) => new(name, Enumerable.Repeat((double?)30, 49).ToArray(), Enumerable.Repeat(5.0, 49).ToArray(), Enumerable.Repeat(crawls, 49).ToArray(), new DateTime?[49]);
        var cells = RouteModel.Cells([], [Place(Guk, 6)], [Place(Guk, 4)]);
        Assert.All(cells, c => Assert.True(c.SharedSolo <= c.SharedVisits));
        Assert.Contains(cells, c => c.SharedSolo > 0 && c.SharedSolo < c.SharedVisits);
        Assert.All(RouteModel.Cells([], [Place(Guk, 6)]), c => Assert.Equal(0, c.SharedSolo));
    }

    [Fact]
    public void NextBestSolveCost()
    {
        // A fresh character: 1-50, six stops at most, every stop asked for its next best.
        var cells = new List<RouteCell>();
        string[] zones = ["A D0", "B D0", "C D1", "D D1", "E D2", "F D2", "G D3"];
        for (int l = 1; l < 50; l++)
            for (int z = 0; z < zones.Length; z++)
                if ((l + z) % 3 != 0 || z < 2) cells.Add(Cell(l, zones[z], 0.4 + 0.02 * z + 0.001 * l, 0, 6, 3));
        RouteAnswers.RouteFor(Inputs(cells, 1, 50)).Stops.Select(s => s.NextBest).ToList();   // warm up the JIT
        var a = RouteAnswers.RouteFor(Inputs(cells, 1, 50));
        var watch = System.Diagnostics.Stopwatch.StartNew();   // only the next-best reads: the route's own solve is not this change's
        _ = a.Stops.Select(s => s.NextBest).ToList();
        watch.Stop();
        Assert.True(watch.ElapsedMilliseconds < 50, $"took {watch.ElapsedMilliseconds} ms");
    }
}
