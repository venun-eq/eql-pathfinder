using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

public class RouteModelTests
{
    /// <summary>A place with the same minutes a level, Major-eq an hour and visits at levels from..to-1 (arrays of <paramref name="levels"/>, like the file's 49).</summary>
    private static PlaceLevels Place(string name, double minutes, double t5, int visits, int from = 1, int to = 50, int levels = 49)
    {
        var m = new double?[levels];
        var h = new double[levels];
        var c = new int[levels];
        for (int L = from; L < to && L <= levels; L++) { m[L - 1] = minutes; h[L - 1] = t5; c[L - 1] = visits; }
        return new PlaceLevels(name, m, h, c, new DateTime?[levels]);
    }

    /// <summary>D4: 12 min a level at 60 Major-eq/h (12 Major-eq a level). D0: 6 min at 5 (0.5 a level). The extra 11.5 Major-eq costs 0.1 h: 115 an hour.</summary>
    private static RouteModel Model(Func<int, int>? rank = null, int levels = 49) => new(RouteModel.Cells(
        [Place("Befallen D4", 12, 60, 5, 1, levels + 1, levels), Place("Hate D0", 6, 5, 5, 1, levels + 1, levels)], []), rank == null ? default : Xp.Of(rank));

    /// <summary>D4 earns 60 Major-eq/h up to level 39 and 30 from 40 (extra per extra hour 115, then 55); D0 as above.</summary>
    private static List<RouteCell> Falling()
    {
        var cells = new List<RouteCell>();
        for (int L = 1; L < 50; L++)
        {
            cells.Add(new RouteCell(L, 4, "D4 place", 12 / 60.0, L < 40 ? 60 : 30, 5, 0, 1));
            cells.Add(new RouteCell(L, 0, "D0 place", 6 / 60.0, 5, 5, 0, 1));
        }
        return cells;
    }

    [Fact]
    public void ARouteAt50AfterKunarkReadsPlayAt50And51()
    {
        // The cells are 54 long (the joined file); play only at 50-51. With no cap a window reads to the array's end.
        var shared = Place("Befallen D4", 20, 100, 8, 50, 52, 54);
        var cells = RouteModel.Cells([], [shared]);
        Assert.Equal(20, cells.Single(c => c.Level == 50).HoursPerLevel * 60, 6);
        Assert.Contains(cells, c => c.Level == 49);                  // 49 sees 50 and 51
        Assert.NotNull(shared.Window(50));
        Assert.NotNull(shared.Window(49));
    }

    [Fact]
    public void BlendLeansOnSharedUntilYouHaveVisits()
    {
        RouteCell At(int own, int shared)
        {
            PlaceLevels[] mine = own == 0 ? [] : [Place("Befallen D4", 10, 50, own)];
            PlaceLevels[] theirs = shared == 0 ? [] : [Place("Befallen D4", 20, 100, shared)];
            return RouteModel.Cells(mine, theirs).Single(c => c.Level == 5);
        }
        Assert.Equal(20, At(0, 8).HoursPerLevel * 60, 6);           // nothing of yours: all shared
        Assert.Equal(0, At(0, 8).OwnWeight);
        Assert.Equal(10, At(4, 0).HoursPerLevel * 60, 6);           // no shared cell: all yours
        Assert.Equal(0.5, At(3, 8).OwnWeight, 6);                   // 3 visits against a well-covered cell: half each
        Assert.Equal(15, At(3, 8).HoursPerLevel * 60, 6);
        Assert.Equal(75, At(3, 8).T5PerHour, 6);
        Assert.True(At(12, 8).OwnWeight > 0.75);                    // many visits: yours
        Assert.Equal(0.5, At(1, 1).OwnWeight, 6);                   // one shared visit weighs as one, not three
    }

    [Fact]
    public void CellPicksTheBestPlacePerDifficulty()
    {
        var cells = RouteModel.Cells(
            [Place("Befallen D4", 12, 60, 5), Place("Guk D4", 10, 90, 5), Place("Hate D0", 6, 5, 5), Place("Kedge D0", 4, 2, 5), Place("Sky · open world", 1, 99, 5)], []);
        var model = new RouteModel(cells);
        Assert.Equal("Guk D4", model.Best(7, 4)!.Place);    // farmed: most Major-eq an hour
        Assert.Equal("Kedge D0", model.Best(7, 0)!.Place);  // not farmed: fewest hours a level
        Assert.DoesNotContain(cells, c => c.Place.Contains("open world"));
        Assert.Equal(4, cells.Count(c => c.Level == 7));    // every place stays an option for a route to pick from
    }

    [Fact]
    public void AMostMotesRouteCanTakeThePlaceWithFewerMotesAnHour()
    {
        // A: 30 Major-eq/h over 1 h a level (30 a level); B: 25 over 2 h (50 a level). Usual takes A (best rate), Most motes takes B.
        var model = new RouteModel(RouteModel.Cells([Place("A D4", 60, 30, 5), Place("B D4", 120, 25, 5)], []));
        Assert.Equal("A D4", model.Best(7, 4)!.Place);
        Assert.Equal("B D4", model.Solve(RouteChoice.MostMotes, 50, 5, 10).Steps[0].Cell.Place);
        Assert.Equal("A D4", model.Solve(RouteChoice.Fastest, 50, 5, 10).Steps[0].Cell.Place);
    }

    [Fact]
    public void OneLuckyCrawlDoesNotWinAPlace()
    {
        // A single own crawl at 110 Major-eq/h (the Nagafen crawl) ranks after a place with visits behind it, at its difficulty.
        var model = new RouteModel(RouteModel.Cells([Place("Nagafen D4", 12, 110, 1), Place("Befallen D4", 12, 60, 5)], []));
        Assert.Equal("Befallen D4", model.Best(7, 4)!.Place);
        Assert.Equal("Befallen D4", model.Solve(RouteChoice.MostMotes, 50, 5, 10).Steps[0].Cell.Place);
        var alone = new RouteModel(RouteModel.Cells([Place("Nagafen D4", 12, 110, 1)], []));
        Assert.Equal("Nagafen D4", alone.Best(7, 4)!.Place);                  // thin is still better than nothing
        var shared = new RouteModel(RouteModel.Cells([Place("Nagafen D4", 12, 110, 1)], [Place("Nagafen D4", 12, 110, 8)]));
        Assert.Equal("Nagafen D4", shared.Best(7, 4)!.Place);
    }

    [Fact]
    public void APlaceIsReadWithinOneLevelOfTheLevel()
    {
        var cells = RouteModel.Cells([Place("Befallen D4", 12, 60, 5, 5, 6)], []);        // played at level 5 only
        Assert.Equal([4, 5, 6], cells.Select(c => c.Level));                               // read within one level, as Ask does
    }

    [Fact]
    public void AClosedZoneHasNoCellBelowItsGate()
    {
        var cells = RouteModel.Cells([Place("Plane of Hate D4", 12, 60, 5)], []);         // Plane of Hate opens at 46
        Assert.Equal(46, cells.Min(c => c.Level));                                         // 45 would read 46 through the window, but the zone is shut
    }

    [Fact]
    public void HoursScalePerLevelByItsOwnPenalty()
    {
        var plain = Model().Usual(1, 11, 4);
        var penalised = Model(L => L >= 6 ? 3 : 0).Usual(1, 11, 4);          // +30% from level 6 only
        Assert.Equal(10 * 12 / 60.0, plain.Hours, 6);
        Assert.Equal((5 + 5 * 1.3) * 12 / 60.0, penalised.Hours, 6);
        Assert.Equal(penalised.Hours * 60, penalised.T5, 6);                   // loot an hour is the same, so Major-eq grows with the hours
        Assert.True(penalised.LevelsPerHour < plain.LevelsPerHour);
        Assert.Equal(10 / penalised.Hours, penalised.LevelsPerHour!.Value, 6);
    }

    [Fact]
    public void UsualOfAStretchNamesItsGaps()
    {
        var model = new RouteModel(RouteModel.Cells([Place("Befallen D4", 12, 60, 5, 1, 10)], [Place("Befallen D4", 12, 60, 4, 8, 13)]));
        var u = model.Usual(1, 16, 4);
        Assert.Equal([14, 15], u.Missing);                                     // read within a level: 13 stands on 12
        Assert.Equal([11, 12, 13], u.SharedOnly);                              // yours to 9 (10 reads 9); 8-9 have both, 11-13 only players who share
        Assert.Equal(13 * 12 / 60.0, u.Hours, 6);                              // levels with no number add no hours
        Assert.Equal(13 / u.Hours, u.LevelsPerHour!.Value, 6);
        Assert.Empty(model.Usual(1, 13, 4).Missing);
    }

    [Fact]
    public void MostMotesNeverSwitchesBalancedSwitchesWhereTheTradeFails()
    {
        var model = new RouteModel(Falling());
        var most = model.Solve(RouteChoice.MostMotes, 50, 1, 50);
        Assert.All(most.Steps, s => Assert.Equal(4, s.Cell.Difficulty));
        var balanced = model.Solve(RouteChoice.Balanced, 50, 1, 50);           // an hour is worth 100
        Assert.All(balanced.Steps.Where(s => s.Level < 40), s => Assert.Equal(4, s.Cell.Difficulty));
        Assert.All(balanced.Steps.Where(s => s.Level >= 40), s => Assert.Equal(0, s.Cell.Difficulty));
        Assert.Equal(["D4 place", "D0 place"], balanced.Legs.Select(l => l.Place).ToArray());
        Assert.Equal((1, 40, 40, 50), (balanced.Legs[0].From, balanced.Legs[0].To, balanced.Legs[1].From, balanced.Legs[1].To));
        var cheapHour = model.Solve(RouteChoice.Balanced, 10, 1, 50);          // an hour is worth only 20: D4 stays everywhere
        Assert.All(cheapHour.Steps, s => Assert.Equal(4, s.Cell.Difficulty));
    }

    [Fact]
    public void FastestIsTheQuickestRoute()
    {
        var fast = Model().Solve(RouteChoice.Fastest, 50, 1, 50);
        Assert.All(fast.Steps, s => Assert.Equal(0, s.Cell.Difficulty));
        Assert.Equal(49 * 6 / 60.0, fast.Hours, 6);
        Assert.True(fast.Hours < Model().Solve(RouteChoice.MostMotes, 50, 1, 50).Hours);
    }

    [Fact]
    public void ThePenaltyMovesHoursNotTheSwitchLevel()
    {
        var none = new RouteModel(Falling()).Solve(RouteChoice.Balanced, 50, 1, 50);
        var penalised = new RouteModel(Falling(), Xp.Of(_ => 3)).Solve(RouteChoice.Balanced, 50, 1, 50);
        Assert.Equal(none.Legs.Select(l => l.To), penalised.Legs.Select(l => l.To));
        Assert.Equal(none.Hours * 1.3, penalised.Hours, 6);
    }

    [Fact]
    public void DinkelbachFindsTheBestRatePath()
    {
        // Eight levels, three options each that don't line up neatly: the best ratio over all 3^8 routes must be found.
        var rnd = new Random(7);
        var cells = new List<RouteCell>();
        for (int L = 1; L <= 8; L++)
            for (int d = 0; d < 3; d++)
                cells.Add(new RouteCell(L, d, $"P{d}", 0.05 + rnd.NextDouble() * 0.3, rnd.NextDouble() * 80, 5, 0, 1));
        double best = 0;
        for (int mask = 0; mask < 6561; mask++)
        {
            double h = 0, t = 0;
            for (int L = 1, m = mask; L <= 8; L++, m /= 3)
            {
                var c = cells.Single(x => x.Level == L && x.Difficulty == m % 3);
                h += c.HoursPerLevel; t += c.T5PerLevel;
            }
            best = Math.Max(best, t / h);
        }
        Assert.Equal(best, new RouteModel(cells).BestRate(1, 9).T5PerHour!.Value, 6);
    }

    [Fact]
    public void SwitchRowsListHoursAndTheTradeEachWay()
    {
        var rows = Model().Rows(1, 50);
        Assert.Equal([50, 45, 40, 35, 30, 25, 20, 15, 10, 5, 1], rows.Select(r => r.SwitchLevel));     // never, each fifth, then fastest from 1
        Assert.Equal(49 * 12 / 60.0, rows[0].Hours, 6);
        Assert.Equal(49 * 6 / 60.0, rows[^1].Hours, 6);
        Assert.Null(rows[0].LostPerHourSaved);
        Assert.Equal(5 * (12 - 0.5) / (5 * 0.1), rows[1].LostPerHourSaved!.Value, 6);                  // 5 levels to D0 lose 57.5 Major-eq and save 0.5 h
        Assert.True(rows.Zip(rows.Skip(1)).All(p => p.First.Hours > p.Second.Hours));
    }

    [Fact]
    public void TheCapIsNotHardCoded()
    {
        var plan = Model(levels: 54).Solve(RouteChoice.MostMotes, 50, 1, 55);
        Assert.Equal(54, plan.Steps.Count);
        Assert.Equal(55, plan.Legs[^1].To);
        Assert.Equal(54 * 12 / 60.0, plan.Hours, 6);
    }

    [Fact]
    public void LevelsWithNoNumbersAreGapsNotZeros()
    {
        var plan = new RouteModel(RouteModel.Cells([Place("Befallen D4", 12, 60, 5, 1, 30)], [])).Solve(RouteChoice.Balanced, 50, 1, 50);
        Assert.Equal(30, plan.Steps.Count);                                    // 30 reads from 29, within a level
        Assert.Equal(Enumerable.Range(31, 19), plan.Gaps);
        Assert.Equal(30 * 12 / 60.0, plan.Hours, 6);
    }
}
