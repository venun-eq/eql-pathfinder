using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

public class BandCompareTests
{
    private static PlaceLevels Place(string name, double minutes, double t5, int visits, int from = 1, int to = 50, int levels = 49)
    {
        var m = new double?[levels];
        var h = new double[levels];
        var c = new int[levels];
        for (int L = from; L < to && L <= levels; L++) { m[L - 1] = minutes; h[L - 1] = t5; c[L - 1] = visits; }
        return new PlaceLevels(name, m, h, c, new DateTime?[levels]);
    }

    private static readonly DateTime T0 = new(2026, 11, 19, 18, 0, 0);

    /// <summary>Report #26's relevel 8 (DRU/BRD/NEC, 11-19 to 11-20): D4 from 10 to 32, then D0. Minutes are the crawls' active minutes; crawls start below <paramref name="below"/>.</summary>
    private static List<BandCrawl> Relevel8(int below = 45)
    {
        (string, int, int, int, double)[] rows =
        [
            ("Befallen D4", 4, 10, 15, 29), ("Befallen D4", 4, 15, 18, 16), ("Befallen D4", 4, 18, 20, 13),
            ("Unrest D4", 4, 20, 22, 21), ("Unrest D4", 4, 22, 24, 19), ("Unrest D4", 4, 24, 25, 19),
            ("Mistmoore D4", 4, 25, 27, 61), ("Mistmoore D4", 4, 29, 32, 34),
            ("Mistmoore D0", 0, 32, 33, 11), ("Kedge D0", 0, 33, 35, 26), ("Kedge D0", 0, 35, 37, 22), ("Kedge D0", 0, 37, 39, 21),
            ("Kedge D0", 0, 39, 40, 18), ("Kedge D0", 0, 40, 41, 16), ("Kedge D0", 0, 41, 42, 14), ("Kedge D0", 0, 42, 43, 15),
            ("Kedge D0", 0, 43, 44, 12), ("Nagafen D1", 1, 44, 44, 10),
        ];
        return rows.Select((r, i) => new BandCrawl(r.Item1, r.Item2, r.Item3, r.Item4, r.Item5, T0.AddMinutes(i * 40))).Where(c => c.LevelFrom < below).ToList();
    }

    /// <summary>Your usual: D4 10 min a level, D0 12 min a level, from 5 visits of yours.</summary>
    private static RouteModel Usual() => new(RouteModel.Cells([Place("Befallen D4", 10, 40, 5), Place("Hate D0", 12, 3, 5)], []));

    [Fact]
    public void Relevel8IsJudgedPlaceByPlaceAtItsOwnDifficultyOverTheLevelsGained()
    {
        var v = BandCompare.Judge(Relevel8(), Usual());
        Assert.Equal([("Befallen D4", 10, 20), ("Unrest D4", 20, 25), ("Mistmoore D4", 25, 32), ("Mistmoore D0", 32, 33), ("Kedge D0", 33, 44)],
            v.Stretches.Select(s => (s.Place, s.From, s.To)).ToArray());
        // 27 and 28 were never gained by a counted crawl (the hole): Mistmoore D4 is judged on 5 levels, not 7.
        Assert.Equal(42, v.Stretches[0].AheadMinutes!.Value, 6);              // 10 levels x 10 = 100, played 58
        Assert.Equal(-9, v.Stretches[1].AheadMinutes!.Value, 6);              // 5 x 10 = 50, played 59
        Assert.Equal(-45, v.Stretches[2].AheadMinutes!.Value, 6);             // 5 x 10 = 50, played 95
        Assert.Equal(-12, v.Stretches.Where(s => s.Difficulty == 4).Sum(s => s.AheadMinutes!.Value), 6);   // D4: 12 min behind
        Assert.Equal(1 - 22, v.Stretches.Where(s => s.Difficulty == 0).Sum(s => s.AheadMinutes!.Value), 6);   // D0: 21 behind
        Assert.Equal(-33, v.AheadMinutes!.Value, 6);
        Assert.Empty(v.NoUsual);
    }

    [Fact]
    public void TheVerdictCarriesBothTotalsOverTheJudgedLevels()
    {
        var v = BandCompare.Judge(Relevel8(), Usual());
        Assert.Equal((58 + 59 + 95 + 11 + 154) / 60.0, v.Hours!.Value, 6);
        Assert.Equal((100 + 50 + 50 + 12 + 132) / 60.0, v.UsualHours!.Value, 6);
        Assert.Equal(v.AheadMinutes!.Value, (v.UsualHours.Value - v.Hours.Value) * 60, 6);   // the page draws these and adds nothing up
        var none = BandCompare.Judge(Relevel8(), new RouteModel(RouteModel.Cells([], [])));
        Assert.Null(none.Hours);
        Assert.Null(none.UsualHours);
    }

    [Fact]
    public void AZeroLevelCrawlJoinsTheStretchBeforeIt()
    {
        var v = BandCompare.Judge(Relevel8(), Usual());
        Assert.Equal(154 / 60.0, v.Stretches[^1].Hours, 6);                   // Kedge's crawls plus the D1 crawl that gained nothing
        Assert.DoesNotContain(v.Stretches, s => s.Difficulty == 1);
    }

    [Fact]
    public void LevelsWithNoUsualAreNamedAndLeftOut()
    {
        // D0 has numbers for 1-35 only (a window of one level reaches 36): 37-43 have none.
        var partial = new RouteModel(RouteModel.Cells([Place("Befallen D4", 10, 40, 5), Place("Hate D0", 12, 3, 5, 1, 36)], []));
        var v = BandCompare.Judge(Relevel8(), partial);
        Assert.Equal([37, 38, 39, 40, 41, 42, 43], v.NoUsual);
        // judged on 32-36: Mistmoore's level 32 (11 min) and Kedge's 33-36, held to 4 of its 11 levels' share of 154 min
        Assert.Equal(60 - (11 + 154 * 4 / 11.0), v.Stretches.Where(s => s.Difficulty == 0).Sum(s => s.AheadMinutes!.Value), 6);
        var none = BandCompare.Judge(Relevel8(), new RouteModel(RouteModel.Cells([Place("Befallen D4", 10, 40, 5)], [])));
        Assert.Null(none.Stretches[^1].AheadMinutes);
        Assert.Equal(-12, none.AheadMinutes!.Value, 6);                          // the verdict is the D4 stretches alone
    }

    [Fact]
    public void AStretchOnSharedNumbersIsTagged()
    {
        var model = new RouteModel(RouteModel.Cells([Place("Befallen D4", 10, 40, 5)], [Place("Befallen D4", 10, 40, 8), Place("Hate D0", 12, 3, 8)]));
        var v = BandCompare.Judge(Relevel8(), model);
        Assert.False(v.Stretches[0].Shared);
        Assert.True(v.Stretches[^1].Shared);
    }

    [Fact]
    public void ToGoRunsTheRouteAndNamesLevelsWithNoHours()
    {
        var model = new RouteModel(RouteModel.Cells([Place("Befallen D4", 10, 40, 5), Place("Hate D0", 12, 3, 5)], []));
        var to50 = BandCompare.Ahead(model, RouteChoice.Fastest, 50, 35, 50);
        Assert.Equal(15 * 10 / 60.0, to50.Hours, 6);                          // fastest is the 10-minute level
        Assert.Null(to50.NoHoursFrom);
        var kunark = BandCompare.Ahead(model, RouteChoice.Fastest, 50, 35, 55);
        Assert.Equal(to50.Hours, kunark.Hours, 6);                             // 51-55 add nothing
        Assert.Equal((50, 55), (kunark.NoHoursFrom, kunark.NoHoursTo));   // the hours stop at 50, so 50 → 51 is the first with none
    }

    private static readonly Func<int, int?> Balanced40 = L => L < 40 ? 4 : 0;

    [Fact]
    public void ChangePointFindsWhereTheNewRunBegan()
    {
        // At 39, not 40 (off-route-both-ways D1): at 40 this route plays D0 itself, and the notice has nothing left to offer.
        var off = SwitchDetector.Find(Relevel8(39), Balanced40);   // the route is D4 to 40: D0 from 32 is off it
        Assert.NotNull(off);
        Assert.Equal(32, off!.SinceLevel);
        Assert.Equal(4, off.Crawls);                                // 32-33, 33-35, 35-37, 37-39
        Assert.Equal(11 + 26 + 22 + 21, off.Minutes, 6);
        Assert.Equal(40, off.RouteSwitchLevel);
    }

    [Fact]
    public void TheUsualLineRunsLevelByLevelAtTheDifficultyPlayedAndStopsAtAGap()
    {
        var curve = BandCompare.UsualCurve(BandCompare.Judge(Relevel8(), Usual()), Usual());
        Assert.Equal((0, 10), (curve[0].Hours, curve[0].Level));
        Assert.Equal(20 * 10 / 60.0, curve.First(p => p.Level == 32).Hours, 3);      // 27-28 were never gained: the line skips them
        Assert.Equal((20 * 10 + 12 * 12) / 60.0, curve[^1].Hours, 3);
        Assert.Equal(44, curve[^1].Level);
        var partial = new RouteModel(RouteModel.Cells([Place("Befallen D4", 10, 40, 5), Place("Hate D0", 12, 3, 5, 1, 36)], []));
        Assert.Equal(37, BandCompare.UsualCurve(BandCompare.Judge(Relevel8(), partial), partial)[^1].Level);   // level 36 has a cell (a window of one level), 37 has none
    }

    [Fact]
    public void OneStrayCrawlIsNotASwitch()
    {
        var crawls = Relevel8(32).ToList();
        crawls.Add(new BandCrawl("Mistmoore D0", 0, 32, 33, 70, T0.AddHours(30)));        // one D0 crawl, an hour and ten
        Assert.Null(SwitchDetector.Find(crawls, Balanced40));
    }

    [Fact]
    public void UnderAnHourIsNotYetOffRoute()
    {
        var crawls = Relevel8(32).ToList();
        crawls.Add(new BandCrawl("Mistmoore D0", 0, 32, 33, 11, T0.AddHours(30)));
        crawls.Add(new BandCrawl("Kedge D0", 0, 33, 35, 26, T0.AddHours(31)));        // 2 crawls, 37 minutes
        Assert.Null(SwitchDetector.Find(crawls, Balanced40));
        crawls.Add(new BandCrawl("Kedge D0", 0, 35, 37, 22, T0.AddHours(32)));        // 59 minutes: still not
        Assert.Null(SwitchDetector.Find(crawls, Balanced40));
        crawls.Add(new BandCrawl("Kedge D0", 0, 37, 39, 21, T0.AddHours(33)));        // 80 minutes
        Assert.Equal(32, SwitchDetector.Find(crawls, Balanced40)!.SinceLevel);
    }

    [Fact]
    public void PlayThatMatchesTheRouteIsOnRoute()
    {
        // D4 to 32 then D0 is the route's own shape when the route says D4 to 32.
        Assert.Null(SwitchDetector.Find(Relevel8(), L => L < 32 ? 4 : 0));
    }

    [Fact]
    public void ASteadyRelevelHasNoChangePoint()
    {
        var allFast = Enumerable.Range(0, 8).Select(i => new BandCrawl("Kedge D0", 0, 10 + i, 11 + i, 20, T0.AddHours(i))).ToList();
        Assert.Null(SwitchDetector.Find(allFast, Balanced40));       // played D0 from the start: nothing changed
    }

    [Fact]
    public void ARelevelEndsAtTheDingCapBarCrawlsCountForNothing()
    {
        // The level never passes the cap (docs/pace.md): a crawl 48 to 50 whose last 15 minutes were the bar filling past the ding, then a crawl 50 to 50.
        BandCrawl[] crawls = [new("Befallen D4", 4, 48, 50, 60, T0, DingMinutes: 45), new("Befallen D4", 4, 50, 50, 100, T0.AddHours(2))];
        var v = BandCompare.Judge(crawls, Usual(), 50);
        var s = Assert.Single(v.Stretches);
        Assert.Equal((48, 50), (s.From, s.To));
        Assert.Equal(0.75, s.Hours, 6);                                        // the time to the ding; the 50-to-50 crawl adds nothing
        Assert.Equal(20 - 45, s.AheadMinutes!.Value, 6);
    }

    [Fact]
    public void ARouteThatLeavesD4AndComesBackIsDescribedRunByRun()
    {
        var model = new RouteModel(RouteModel.Cells([Place("Befallen D4", 10, 40, 5), Place("Hate D0", 5, 3, 5, 30, 40)], []));
        var route = BandCompare.Ahead(model, RouteChoice.Fastest, 50, 20, 50);
        Assert.Equal([4, 0, 4], route.Runs.Select(r => r.Difficulty).ToArray());
        Assert.Equal(20, route.Runs[0].From);
        Assert.Equal(50, route.Runs[^1].To);
        Assert.True(route.Runs[1].From >= 25 && route.Runs[1].To <= 45);
        Assert.Equal(2, route.Moves);
        Assert.Equal(route.Legs.Sum(l => l.Hours), route.Hours, 6);            // the travel is in the legs
    }

    [Fact]
    public void TheOffRouteNoticeNamesTheRoutesDifficultyAndWhereItChanges()
    {
        // D4 to 30, D0 to 40, D4 again: playing D0 from 20 is off it, and the route leaves D4 at 30, not at the last D4 level.
        Func<int, int?> route = L => L < 30 ? 4 : L < 40 ? 0 : 4;
        var crawls = Enumerable.Range(0, 4).Select(i => new BandCrawl("Kedge D4", 4, 10 + i, 11 + i, 20, T0.AddHours(i)))
            .Concat(Enumerable.Range(0, 4).Select(i => new BandCrawl("Kedge D0", 0, 20 + i * 2, 22 + i * 2, 20, T0.AddHours(10 + i)))).ToList();
        var off = SwitchDetector.Find(crawls, route);
        Assert.NotNull(off);
        Assert.Equal((20, 4, 30), (off!.SinceLevel, off.RouteDifficulty, off.RouteSwitchLevel));
    }

    // ---- docs/specs/off-route-both-ways.md: the notice offers the way you went, in the route's own words.

    /// <summary>A route that plays D2 from 35 to 50 (no difficulty past 49), and six D2 crawls 35 to 41 then four D4 crawls of 20 minutes from 41.</summary>
    private static (List<BandCrawl> Crawls, Func<int, int?> Route) BackAtD4OnAD2Route(Func<int, int>? routeAt = null)
    {
        var crawls = Enumerable.Range(0, 6).Select(i => new BandCrawl("Guk D2", 2, 35 + i, 36 + i, 14, T0.AddHours(i)))
            .Concat(Enumerable.Range(0, 4).Select(i => new BandCrawl("Mistmoore D4", 4, 41 + i, 42 + i, 20, T0.AddHours(10 + i)))).ToList();
        return (crawls, L => L is >= 35 and < 50 ? (routeAt ?? (_ => 2))(L) : null);
    }

    [Fact]
    public void TheNoticeOffersMostMotesWhenPlayWentHarderThanTheRoute()
    {
        var (crawls, route) = BackAtD4OnAD2Route();
        var off = SwitchDetector.Find(crawls, route);
        Assert.NotNull(off);
        Assert.Equal((41, 4), (off!.SinceLevel, off.Difficulty));   // the case: D4 since 41 on a D2 route
        Assert.Equal(RoutePrefs.MostMotes, off.Offer);
    }

    [Fact]
    public void TheNoticeOffersFastestWhenPlayWentFasterThanTheRoute()
    {
        var off = SwitchDetector.Find(Relevel8(39), Balanced40);   // D0 from 32 on a route that is D4 to 40, at 39 now
        Assert.Equal(0, off!.Difficulty);
        Assert.Equal(RoutePrefs.Fastest, off.Offer);
    }

    /// <summary>
    /// The notice offers a way from here (D1): once the route at the level reached plays the way you do, or has nothing there (the cap), it goes.
    /// When the route turns away again it is back, in the route's words from the level reached, not from where the run began.
    /// </summary>
    [Fact]
    public void TheNoticeGoesOnceTheRouteFromHerePlaysTheWayYouDo()
    {
        Assert.Null(SwitchDetector.Find(Relevel8(40), Balanced40));                       // D0 since 32, at 40 now: the route is D0 from 40
        Assert.Null(SwitchDetector.Find(Relevel8(40), L => L < 40 ? 4 : null));           // the route ends at 40: nothing ahead to follow
        // D4 to 40, D0 to 42, D4 to 50: D0 since 32 and at 44 now. The crawls begun at 40 and 41 were on the route; the route says D4 from here.
        var off = SwitchDetector.Find(Relevel8(44), L => L >= 50 ? null : L is >= 40 and < 42 ? 0 : 4);
        Assert.NotNull(off);
        Assert.Equal((32, 7, 4), (off!.SinceLevel, off.Crawls, off.RouteDifficulty));     // 32, 33, 35, 37, 39, then 42 and 43
        Assert.Equal("D4 to 50", off.RouteWords);                                          // from 44, not "D4 to 40" from 32
    }

    [Fact]
    public void TheNoticeEndsWithTheRoutesOwnWordsNeverAllTheWay()
    {
        var (crawls, route) = BackAtD4OnAD2Route();
        Assert.Equal("D2 to 50", SwitchDetector.Find(crawls, route)!.RouteWords);                       // to the route's end, not "all the way"
        Assert.Equal("D4 to 40", SwitchDetector.Find(Relevel8(39), Balanced40)!.RouteWords);           // to where the route changes
        var (mixed, fastest) = BackAtD4OnAD2Route(L => L % 3);                                          // Fastest's D0, D1 and D2 at 41 to 50
        Assert.Equal("D0–D2 to 50", SwitchDetector.Find(mixed, fastest)!.RouteWords);
    }
}
