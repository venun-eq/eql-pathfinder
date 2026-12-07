using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>docs/specs/token-run-at-the-end.md: a token run worth more than the last level ends the route on that run, with no leg of nothing after it.</summary>
public class RouteRunAtTheEndTests
{
    /// <summary>Kedge at 6 min a level (30 at the last level, the slowest), Hate at 60 a level with a 42-minute run worth 1.4 levels: the run goes at the last level.</summary>
    private static RouteAnswer Answer(int cap)
    {
        var cells = new List<RouteCell>();
        for (int L = cap - 4; L < cap; L++)
        {
            cells.Add(new RouteCell(L, 1, "Kedge Keep D1", (L == cap - 1 ? 30 : 6) / 60.0, 60, 5, 0, 1));
            cells.Add(new RouteCell(L, 0, "Plane of Hate D0", 1, 60, 5, 0, 1) { RunHours = 42 / 60.0, RunLevels = 1.4, ClearHours = 42 / 60.0, ClearLevels = 1.4 });
        }
        return RouteAnswers.RouteFor(new RouteInputs
        {
            From = cap - 4,
            To = cap,
            FarmRate = 50,
            Farmed = [3, 4],
            CellsRevision = "r",
            Cells = cells,
            Choice = RoutePrefs.Fastest,
            FitToken = true,
            TokenNeeded = 1,
            TokenMissing = ["Plane of Hate"],
        });
    }

    [Theory]
    [InlineData(50)]   // the cap without Kunark
    [InlineData(55)]   // with Kunark
    public void ATokenRunWorthMoreThanTheLastLevelEndsTheRoute(int cap)
    {
        var a = Answer(cap);
        var run = Assert.Single(a.Route.Plan.Runs);
        Assert.Equal(cap - 1, run.Level);                                                // the run stays at the last level
        Assert.False(run.Ding);

        // Ask's legs: no leg of nothing after the run, and the route ends on it.
        Assert.All(a.Route.Plan.Legs, l => Assert.True(l.LevelsPlayed > 0, $"{l.Place} {l.From}–{l.To} plays no level"));
        Assert.Equal(cap - 1, a.Route.Plan.Legs[^1].To);
        var last = a.Stops[^1];
        Assert.True(last.Run);
        Assert.Equal((cap - 1, cap), (last.From, last.To));                              // it plays the last level
        Assert.All(a.Stops.Where(s => !s.Run), s => Assert.True(s.LevelsPlayed > 0));

        // The strip (Ask, Home, Your time at each place): the run is a box over the last level, never a sliver or an empty box.
        Assert.All(a.Strip, b => Assert.True(b.To > b.From, $"{b.Place} {b.From}–{b.To} is an empty box"));
        Assert.Equal((cap - 1, cap, true), (a.Strip[^1].From, a.Strip[^1].To, a.Strip[^1].Run));
        Assert.Equal(a.Hours, a.Strip.Sum(b => b.Hours), 9);
        Assert.Equal(cap, a.Curve[^1].Level);

        // Home's card and the overlay's Next: Kedge, then the run, and nothing more.
        Assert.Equal(2, a.First.Count);
        Assert.True(a.First[1].Run);
        Assert.Equal(0, a.MoreAfterFirst);

        // Plan's board and Up next read the route ahead: its difficulty runs reach the cap.
        var ahead = a.Ahead(0);
        Assert.Equal(cap, ahead.Runs[^1].To);
        Assert.Equal(cap, ahead.Projection[^1].Level);
    }

    /// <summary>Kedge at 6 min a level, 30 at <paramref name="slow"/>; Hate at 60 a level with a 42-minute run worth 1.4 levels; Fear D3 open at <paramref name="slow"/> only.</summary>
    private static RouteModel Model(int from, int to, int slow)
    {
        var cells = new List<RouteCell>();
        for (int L = from; L < to; L++)
        {
            cells.Add(new RouteCell(L, 1, "Kedge Keep D1", (L == slow ? 30 : 6) / 60.0, 60, 5, 0, 1));
            cells.Add(new RouteCell(L, 0, "Plane of Hate D0", 1, 60, 5, 0, 1) { RunHours = 42 / 60.0, RunLevels = 1.4, ClearHours = 42 / 60.0, ClearLevels = 1.4 });
        }
        cells.Add(new RouteCell(slow, 3, "Plane of Fear D3", 2, 60, 5, 0, 1));
        return new RouteModel(cells);
    }

    [Fact]
    public void ARunWorthAWholeLevelMidRoutePlaysThatLevelAndTheNextLegStartsAfterIt()
    {
        var a = RouteAnswers.RouteFor(new RouteInputs
        {
            From = 40,
            To = 46,
            FarmRate = 50,
            Farmed = [3, 4],
            CellsRevision = "r",
            Cells = Enumerable.Range(40, 6).SelectMany(Model(40, 46, 42).CellsAt).ToList(),
            Choice = RoutePrefs.Fastest,
            FitToken = true,
            TokenNeeded = 1,
            TokenMissing = ["Plane of Hate"],
        });
        Assert.Equal([(40, 42, false), (42, 43, true), (43, 46, false)], a.Stops.Select(s => (s.From, s.To, s.Run)));
        Assert.True(a.Stops[1].Whole);
        Assert.All(a.Stops.Where(s => !s.Run), s => Assert.False(s.Whole));
        // Every level has the difficulty of the stop that plays it (the race's level-by-level difficulty reads this): the run's D0 at 42.
        Assert.Equal(0, a.Stops.First(s => s.From <= 42 && 42 < s.To).Difficulty);
    }

    [Fact]
    public void APinAtALevelAnEarlierPinnedRunPlaysWholeHoldsThatLevel()
    {
        var ask = new RouteAsk(RouteChoice.Fastest, 50, 40, 46) { Pins = [new RoutePin("Plane of Hate"), new RoutePin("Plane of Fear")] };
        var route = Model(40, 46, 42).Shape(ask);
        Assert.True(route.Pins[0].Run);
        Assert.Equal(42, route.Pins[0].RunLevel);
        Assert.Equal((42, 43), (route.Pins[1].From, route.Pins[1].To));
    }
}
