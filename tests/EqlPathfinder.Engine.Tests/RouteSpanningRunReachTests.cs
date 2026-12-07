using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>docs/specs/route-total-says-how-far.md finding 7: a run that spans past the level the hours stop at counts only up to that level.</summary>
public class RouteSpanningRunReachTests
{
    private static ShapedRoute Route(RouteCrawl run) => new(
        new RoutePlan([new RouteStep(43, new RouteCell(43, 1, "Aa D1", 1, 60, 0, 0, 1), 1, 10)], [45]) { Runs = [run] },
        0, 0, [], [], null);

    private static IEnumerable<RouteCell> At(string place, int difficulty, double minutes, int from, int to, double? runMinutes = null, double runLevels = 0.5, Func<int, double>? minutesAt = null)
    {
        for (int L = from; L < to; L++)
            yield return new RouteCell(L, difficulty, place, (minutesAt?.Invoke(L) ?? minutes) / 60, 60, 5, 0, 1)
            { RunHours = runMinutes / 60, RunLevels = runMinutes == null ? null : runLevels, ClearHours = runMinutes / 60, ClearLevels = runMinutes == null ? null : runLevels };
    }

    [Fact]
    public void ALevelARunPassesThroughIsNeverAGapAndTheHoursReachPastIt()
    {
        // Hate has numbers at 10-15 and 18-20 (16 borrows 15, 17 has none); a Lair crawl at 15 earns 3 levels of XP, so it covers 15, 16 and 17.
        var model = new RouteModel([.. At("Plane of Hate D0", 0, 6, 10, 16, minutesAt: L => L == 15 ? 12 : 6), .. At("Plane of Hate D0", 0, 6, 18, 21), .. At("Nagafen's Lair D2", 2, 30, 15, 16, 10, 3)]);
        var route = model.Shape(new RouteAsk(RouteChoice.Fastest, 50, 10, 20) { TokenPlaces = ["Nagafen's Lair"], TokenStillNeeded = 1 });
        var run = Assert.Single(route.Plan.Runs);
        Assert.True(run.Level < 17 && run.Reaches > 17, $"{run.Level} to {run.Reaches}");
        Assert.DoesNotContain(17, route.Plan.Gaps);
        Assert.Equal(20, route.ReachesTo(20));
    }

    [Fact]
    public void ARunThatStartsBelowAndStopsBeforeTheGapCountsInFull()
    {
        var r = Route(new RouteCrawl("Bb D1", 1, 44, 4, 8, 1, "your visits", Reaches: 45));
        Assert.Equal(1 + 4, r.HoursReaching(50), 6);
    }
}
