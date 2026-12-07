using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Pages;

namespace EqlPathfinder.Engine.Tests;

/// <summary>docs/specs/token-run-full-clear.md: a token run is one whole finished clear, from your own crawls only.</summary>
public class TokenFullClearTests
{
    private const string Guk = "Ruins of Old Guk D0", Hate = "Plane of Hate D1";

    private static IEnumerable<RouteCell> At(string place, double minutes, double? clearMinutes, int from = 25, int to = 35, int own = 5)
    {
        int d = int.Parse(place[^1].ToString());
        for (int L = from; L < to; L++)
            yield return new RouteCell(L, d, place, minutes / 60, 60, own, 0, 1) { ClearHours = clearMinutes / 60, ClearLevels = clearMinutes == null ? null : 0.5 };
    }

    private static RouteAsk Ask() => new(RouteChoice.Fastest, 50, 27, 31) { TokenPlaces = ["Ruins of Old Guk"], TokenStillNeeded = 1 };

    [Fact]
    public void NoFinishedCrawlOfYoursMeansNoRunAndNoOneLevelPrice()
    {
        var model = new RouteModel(At(Guk, 12, null).Concat(At(Hate, 20, null)).ToList());
        var route = model.Shape(Ask());
        Assert.Empty(route.TokenFits);
        Assert.Empty(route.TokenPlaces);
        Assert.Empty(route.Plan.Runs);
        Assert.Equal(0, route.TokenExtraHours ?? 0);
    }

    [Fact]
    public void ARunIsTheWholeClearNotALevel()
    {
        var model = new RouteModel(At(Guk, 12, 38).Concat(At(Hate, 5, null)).ToList());
        var route = model.Shape(Ask());
        var run = Assert.Single(route.Plan.Runs);
        Assert.Equal(38, run.Hours * 60, 6);
        Assert.Equal(Guk, run.Place);
        Assert.DoesNotContain(route.Plan.Steps, s => s.Cell.Place == Guk);   // never played as a level
        Assert.InRange(route.TokenExtraHours!.Value * 60, 20, 38.0001);      // its time less the XP it saves, never one level's 12
        Assert.Equal(run, Assert.Single(route.TokenFits).Run);
    }

    [Fact]
    public void ALevelsPlaceThatCoversAWholeClearIsTheTokenForFree()
    {
        var model = new RouteModel(At(Guk, 15, 30).Concat(At(Hate, 40, null)).ToList());   // Guk levels all four levels: 60 min, a clear is 30
        var route = model.Shape(Ask());
        Assert.Equal(0, route.TokenExtraHours);
        Assert.Empty(route.Plan.Runs);
        Assert.Equal(0, Assert.Single(route.TokenFits).ExtraHours);
    }

    [Fact]
    public void ALevelsPlaceThatFallsShortOfAClearAddsTheRest()
    {
        var model = new RouteModel(At(Guk, 6, 60, 27, 28).Concat(At(Guk, 30, 60, 28, 31)).Concat(At(Hate, 7, null, 28, 31)).ToList());   // Guk plays only 27 (6 min): 54 min of a 60 clear are left
        var route = model.Shape(Ask());
        var run = Assert.Single(route.Plan.Runs);
        Assert.Equal(54, run.Hours * 60, 6);
        Assert.Equal(Guk, run.Place);
    }

    [Fact]
    public void YourFarCrawlIsReadAtAnyDistance()
    {
        var own = new PlaceLevels(Guk, new double?[50], new double[50], new int[50], new DateTime?[50]) { Runs = new RunStats(new double[50], new double[50]) };
        own.Runs!.Minutes[19] = 41; own.Runs.Levels[19] = 0.4;   // one finished crawl, at level 20
        Assert.Equal((41.0, 0.4), own.ClearNear(45));
        Assert.Equal((41.0, 0.4), own.ClearNear(2));
        Assert.Null(own.RunNear(45));                            // a pin still reads a crawl within one level
        Assert.Null(new PlaceLevels(Guk, new double?[50], new double[50], new int[50], new DateTime?[50]).ClearNear(30));
    }

    [Fact]
    public void AskHomeAndTheRoutePageShowTheSameRunMinutes()
    {
        var cells = At(Guk, 12, 38).Concat(At(Hate, 5, null)).ToList();
        var a = RouteAnswers.RouteFor(new RouteInputs
        {
            From = 27,
            To = 31,
            Choice = RoutePrefs.Fastest,
            FarmRate = 100,
            Farmed = [3, 4],
            Cells = cells,
            CellsRevision = "r",
            Pins = [],
            FitToken = true,
            TokenNeeded = 5,
            TokenDone = 4,
            TokenMissing = ["Ruins of Old Guk"],
        });
        var stop = a.Stops.Single(s => s.Run);
        Assert.Equal(38, stop.Hours * 60, 6);
        var legs = System.Text.Json.JsonSerializer.SerializeToNode(RoutePage.Of(a, new RouteCards([], [], new Dictionary<int, string>()), false), System.Text.Json.JsonSerializerOptions.Web)!["legs"]!.AsArray();
        Assert.Equal(stop.Hours, legs.Single(l => l!["run"]?.GetValue<bool>() == true)!["hours"]!.GetValue<double>(), 9);
        Assert.Null(stop.NextBest);   // a run keeps its own words (stop-says-why)
    }

    private static PlaceLevels Played(string place, params (int Level, double Minutes, double Levels)[] runs)
    {
        var r = new RunStats(new double[50], new double[50]);
        var mins = new double?[50]; var crawls = new int[50];
        foreach (var (l, m, lv) in runs) { r.Minutes[l - 1] = m; r.Levels[l - 1] = lv; }
        for (int i = 0; i < 50; i++) { mins[i] = 10; crawls[i] = 3; }
        return new PlaceLevels(place, mins, new double[50], crawls, new DateTime?[50]) { Runs = r };
    }

    [Fact]
    public void StandInsGoFromYourClearHereToTheNearestDifficultyToYourCrawlsNearThatLevel()
    {
        // The user's own: Guk D0 cleared in 25 min at 41 and 17.5 at 50; Guk D1 in 20-33 at 39-41. An unfinished visit has no run entry.
        var d0 = Played("Ruins of Old Guk D0", (41, 25, 0.4), (50, 17.5, 0.2));
        var d1 = Played("Ruins of Old Guk D1", (39, 20, 0.3), (41, 33, 0.5));
        var cells = RouteModel.Cells([d0, d1], []);
        double Clear(string place, int level) => cells.Single(c => c.Place == place && c.Level == level).ClearHours!.Value * 60;
        Assert.Equal(25, Clear("Ruins of Old Guk D0", 41), 6);   // (a) yours here
        Assert.Equal(25, Clear("Ruins of Old Guk D0", 27), 6);   // nearest level, however far (41 is nearer than 50)
        var onlyD1 = RouteModel.Cells([Played("Ruins of Old Guk D0"), d1], []);
        Assert.Equal(33, onlyD1.Single(c => c.Place == "Ruins of Old Guk D0" && c.Level == 41).ClearHours!.Value * 60, 6);   // (b) the nearest other difficulty
        var other = RouteModel.Cells([Played("Ruins of Old Guk D0"), Played("Befallen D1", (30, 22, 0.3), (31, 26, 0.3))], []);
        Assert.Equal(24, other.Single(c => c.Place == "Ruins of Old Guk D0" && c.Level == 30).ClearHours!.Value * 60, 6);   // (c) your crawls elsewhere near that level
        Assert.Null(RouteModel.Cells([Played("Ruins of Old Guk D0")], []).First().ClearHours);   // nothing of yours: unpriced
    }

    [Fact]
    public void AFreeTokenPlaceKeepsAWholeClearWhenALaterTokenRunReSolvesTheRoute()
    {
        // Guk levels the whole route (15 min a level, a clear is 30), so it is the token for free; Hate's run then saves three levels,
        // and the re-solve must still leave Guk at least a whole clear of play.
        var hate = Enumerable.Range(25, 10).Select(L => new RouteCell(L, 1, Hate, 40.0 / 60, 60, 5, 0, 1) { ClearHours = 10.0 / 60, ClearLevels = 3 });
        var model = new RouteModel(At(Guk, 15, 30).Concat(hate).ToList());
        var route = model.Shape(Ask() with { TokenPlaces = ["Ruins of Old Guk", "Plane of Hate"], TokenStillNeeded = 2 });
        Assert.Equal(2, route.TokenFits.Count);
        double gukPlayed = route.Plan.Steps.Where(s => s.Cell.Place == Guk).Sum(s => s.Hours) + route.Plan.Runs.Where(r => r.Place == Guk).Sum(r => r.Hours);
        Assert.True(gukPlayed * 60 >= 30 - 1e-6, $"Guk plays {gukPlayed * 60:0.#} min, less than its 30-min clear");
    }

    [Fact]
    public void LeavingTheTokenPlaceOutOfTheRouteLeavesItsRunOut()
    {
        var model = new RouteModel(At(Guk, 12, 38).Concat(At(Hate, 5, null)).ToList());
        Assert.NotEmpty(model.Shape(Ask()).Plan.Runs);
        var without = model.Shape(Ask() with { Without = new RouteWithout("Ruins of Old Guk", 27, 31) });
        Assert.Empty(without.Plan.Runs);
        Assert.Empty(without.TokenFits);
    }

    [Fact]
    public void AClearAtAnyLevelPricesTheTokenPlaceEvenWhereYouNeverLeveledThere()
    {
        // The designer's log: one finished Guk D1 clear (38 min) at level 24 and nothing else there; the band is 28-30, outside the level window.
        var mins = new double?[50]; var crawls = new int[50]; var r = new RunStats(new double[50], new double[50]);
        mins[23] = 12; crawls[23] = 1; r.Minutes[23] = 38; r.Levels[23] = 0.5;
        var guk = new PlaceLevels("Ruins of Old Guk D1", mins, new double[50], crawls, new DateTime?[50]) { Runs = r };
        var cells = RouteModel.Cells([guk, Played("Befallen D1")], []);
        Assert.Contains(cells, c => c.Place == "Ruins of Old Guk D1" && c.Level == 28 && c.ClearHours > 0);   // one answer: any path that reads the cells reads the clear
        Assert.Empty(ReincToken.NoNumbers(["Ruins of Old Guk"], cells, 28, 30, 1));
        var route = new RouteModel(cells).Shape(new RouteAsk(RouteChoice.Fastest, 50, 28, 30) { TokenPlaces = ["Ruins of Old Guk"], TokenStillNeeded = 1 });
        Assert.Equal(38, Assert.Single(route.Plan.Runs).Hours * 60, 6);
        Assert.DoesNotContain(route.Plan.Steps, s => s.Cell.Place.StartsWith("Ruins of Old Guk"));   // never a level of leveling
    }
}
