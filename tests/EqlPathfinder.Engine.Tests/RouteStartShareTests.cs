using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/chest-xp-in-the-level.md: a route that starts part-way into its level (the place with a chest in it) plays only the rest of that level:
/// the first step's <c>Share</c> is that rest, so levels an hour, "one run at N" and the minutes to go read it.
/// </summary>
public class RouteStartShareTests
{
    /// <summary>Kedge at <paramref name="slowHours"/> hours a level at 46 and one at the rest; Hate at 50 hours a level with a 42-minute run worth <paramref name="runLevels"/> levels, token missing or not.</summary>
    private static RouteAnswer Answer(int startPercent, bool token, double runLevels = 0.3, double slowHours = 2)
    {
        var cells = new List<RouteCell>();
        for (int L = 46; L < 50; L++)
        {
            cells.Add(new RouteCell(L, 1, "Kedge Keep D1", (L == 46 ? slowHours : 1), 60, 5, 0, 1));
            cells.Add(new RouteCell(L, 0, "Plane of Hate D0", 50, 60, 5, 0, 1) { RunHours = 42 / 60.0, RunLevels = runLevels, ClearHours = 42 / 60.0, ClearLevels = runLevels });
        }
        return RouteAnswers.RouteFor(new RouteInputs
        {
            From = 46,
            To = 50,
            StartPercent = startPercent,
            FarmRate = 50,
            Farmed = [3, 4],
            CellsRevision = "s" + startPercent + token + runLevels + slowHours,
            Cells = cells,
            Choice = RoutePrefs.Fastest,
            FitToken = token,
            TokenNeeded = token ? 1 : 0,
            TokenMissing = token ? ["Plane of Hate"] : [],
        });
    }

    [Fact]
    public void TheFirstLegPlaysTheRestOfTheLevelAtTheLevelsRate()
    {
        var a = Answer(50, token: false);
        var leg = Assert.Single(a.Route.Plan.Legs);                // Kedge, 46 to the cap
        Assert.Equal(1.0 + 3, leg.Hours, 6);                        // half of 46's two hours, then three levels of one
        Assert.Equal(0.5 + 3, leg.LevelsPlayed, 6);                 // so the leg plays 3.5 levels, not 4
    }

    [Fact]
    public void ATokenRunAtTheStartLevelSavesWhatItsXpGivesOfTheRestNotOfTheWhole()
    {
        var a = Answer(50, token: true);
        var run = Assert.Single(a.Route.Plan.Runs);
        Assert.Equal(46, run.Level);                                // the run sits where the level is slowest
        var leg = Assert.Single(a.Route.Plan.Legs);
        Assert.Equal(0.2 + 3, leg.LevelsPlayed, 6);                 // 0.5 left less the run's 0.3
        Assert.Equal(0.2 * 2 + 3, leg.Hours, 6);                    // 0.2 of 46's two hours: not 0.5 * 0.7 of them
    }

    [Fact]
    public void ARunWorthMoreThanTheRestOfTheStartLevelPlaysThatLevelWhole()
    {
        var a = Answer(80, token: true, runLevels: 0.5, slowHours: 10);            // 0.2 left, the run gives 0.5
        var run = Assert.Single(a.Route.Plan.Runs);
        Assert.Equal(46, run.Level);
        var leg = Assert.Single(a.Route.Plan.Legs);
        Assert.Equal((47, 2.7, 2.7), (leg.From, leg.LevelsPlayed, leg.Hours));       // the 0.3 of the run left over carries into 47
        Assert.True(a.Stops.First(s => s.Run).Whole);
    }

    /// <summary>Home's "to 49 · ≈ 23 min": the minutes a level at the card's place are the level's own, not the cut level's hours spread over a whole one.</summary>
    [Fact]
    public void TheMinutesALevelAreThePlacesNotTheCutLevelsSpreadOverAWholeOne()
    {
        var a = Answer(50, token: false);
        var box = a.First[0];
        Assert.Equal((46, 50), (box.From, box.To));
        Assert.Equal(3.5, box.Levels!.Value, 6);
        Assert.Equal((int)Math.Round(4.0 * 60 / 3.5), box.MinutesPerLevel);       // 69, not 4 hours over 4 levels (60)
        Assert.Equal(box.MinutesPerLevel, a.Strip[0].MinutesPerLevel);
    }
}
