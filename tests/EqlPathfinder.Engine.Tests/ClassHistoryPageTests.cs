using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Tracking;
using static EqlPathfinder.Engine.Tests.RotationRelevelTests;
using static EqlPathfinder.Engine.Tests.TrioRelevelTests;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/relevel-history.md, the words History → Relevels says: the engine decides each line (rule 4), so these read what the page is told.
/// Every scenario is real log lines through the engine, as ClassClimbsTests.
/// </summary>
public class ClassHistoryPageTests
{
    private static HistoryPage Page(IEnumerable<string> lines, string? trioNow = null, double? toGo = null)
    {
        var (e, v) = Play(lines);
        var rs = TrioRelevels.Of(PlayFacts.From(v, e.State), e.State, new TrackerOptions());
        var h = ClassClimbs.Of(rs, e.State.Roster, trioNow is null ? null : Key(trioNow), toGo);
        return ClassHistoryPage.Of(h, _ => null, _ => null, []);
    }

    internal static IEnumerable<string> UsersExample() =>
        Capped("WAR/DRU/CLR", "ENC/SHD/MNK")
            .Concat(Reincarnate(D(11, 19, 9), "Human", "Bard", "Shaman", "Rogue"))
            .Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Human", 1, 25))
            .Concat(Crawl(D(11, 20, 10), "CLR/ENC/SHM", "Human", 1, 10))
            .Concat(Crawl(D(11, 21, 10), "SHD/SHM/BRD", "Human", 10, 25))
            .Concat(Crawl(D(11, 21, 14), "SHD/SHM/BRD", "Human", 25, 38));

    internal static IEnumerable<string> Parting() =>
        Capped("PAL/WAR/ROG")
            .Concat(Reincarnate(D(11, 19, 9), "Human", "Cleric", "Enchanter", "Monk"))
            .Concat(Crawl(D(11, 19, 10), "CLR/ENC/MNK", "Human", 1, 22))
            .Concat(Crawl(D(11, 20, 10), "ENC/MNK/PAL", "Human", 22, 30));

    [Fact]
    public void TheUsersExampleIsOneNamedRowWithEachClassItsHoursAndHomesHoursToGo()
    {
        var page = Page(UsersExample(), "SHD/SHM/BRD", 7.4);
        var row = Assert.Single(page.Rows);
        Assert.Equal(("HUM, BRD, SHM", "1→38", "Human", "now, level 38", 3, true), (row.Classes, row.Span, row.Race, row.State, row.Trios, row.Now));
        Assert.Equal(["each"], row.Active.Select(a => a.Who));   // the fixture's crawls are as long, so each class has the same hours; the race has no line of its own
        Assert.All(row.Active, a => Assert.Equal("7.4", a.ToGo));
        Assert.Matches(@"^\d+\.\d h$", row.Active[0].Hours);
        Assert.Equal("BRD's active hours from 1 to 38, on 2 trios. The hours it helped at 25 aren't counted.", row.Active[0].Title);
        Assert.Matches(@"^HUM, BRD, SHM · 1→38: \d+\.\d h each, on 3 trios\.$", row.Heading);
    }

    [Fact]
    public void ItsWordsTellEachPartInOrderAndNameTheTrioOnce()
    {
        var row = Assert.Single(Page(UsersExample()).Rows);
        Assert.Matches(@"^HUM, BRD 1→25 on WAR/DRU/BRD, \d+\.\d h · SHM 1→10 on CLR/ENC/SHM, \d+\.\d h, 10→25 on SHD/SHM/BRD, \d+\.\d h · together 25→38, \d+\.\d h$", row.Words);
        Assert.Equal("parked at 38", row.State);
        Assert.False(row.Now);
        Assert.All(row.Active, a => Assert.Null(a.ToGo));   // a parked class gets no hours to go (rule 2)
    }

    [Fact]
    public void WhereMembersWaitedItSaysSoAndMarksTheLaneAtThatLevel()
    {
        var row = Assert.Single(Page(UsersExample()).Rows);
        Assert.Equal("HUM helped at 25 while SHM leveled 1→10 (not in their hours); HUM and BRD helped at 25 while SHM leveled 10→25 (not in their hours)", row.Help);   // a sentence for each climb that was helped: BRD joined at 10
        Assert.Equal(ClassHistoryPage.HelpTitle, row.HelpTitle);
        var apart = row.Strip[0];
        Assert.False(apart.Together);
        var pair = Assert.Single(apart.Lanes, l => l.Labels[0].Text.StartsWith("HUM, BRD"));
        Assert.Equal("HUM, BRD · WAR/DRU/BRD", pair.Labels[0].Text);
        Assert.Equal([25], pair.Waits);
        var shm = Assert.Single(apart.Lanes, l => l.Labels[0].Text.StartsWith("SHM"));
        Assert.Equal([(1, "SHM · CLR/ENC/SHM"), (10, "SHD/SHM/BRD")], shm.Labels.Select(l => (l.At, l.Text)));
        Assert.Empty(shm.Waits);
        Assert.True(row.Strip[1].Together);
        var block = Assert.Single(row.Strip[1].Lanes);
        Assert.Equal("together from 25 on SHD/SHM/BRD", Assert.Single(block.Labels).Text);
        Assert.Equal([(25, 38)], block.Stretches.Select(s => (s.From, s.To)));
    }

    [Fact]
    public void VisitsHeaderNamesTheTrioWhoClimbedHowFarAndTheRace()
    {
        var row = Assert.Single(Page(UsersExample()).Rows);
        Assert.Equal(["WAR/DRU/BRD · HUM and BRD 1→25 · Human", "CLR/ENC/SHM · SHM 1→10 · Human", "SHD/SHM/BRD · SHM 10→38, HUM and BRD 25→38 · Human"], row.Lines.Select(l => l.Header));
        Assert.All(row.Lines, l => Assert.True(l.Start < l.End));
    }

    [Fact]
    public void LikeForLikeNamesALineByItsTrioAndWhoClimbedHowFar()
    {
        var page = Page(UsersExample());
        var l = page.Rows[0].Lines;
        // A journey (like-for-like's line) starts and ends inside the same stretch of play: the name is the trio line's, without the race.
        Assert.Equal("WAR/DRU/BRD · HUM and BRD 1→25", ClassHistoryPage.NameOf(page, l[0].TrioKey, l[0].Start.AddMinutes(-5), l[0].End.AddMinutes(5)));
        Assert.Equal("SHD/SHM/BRD · SHM 10→38, HUM and BRD 25→38", ClassHistoryPage.NameOf(page, l[2].TrioKey, l[2].Start, l[2].End));
        Assert.Null(ClassHistoryPage.NameOf(page, "nobody", l[0].Start, l[0].End));
    }

    [Fact]
    public void LikeForLikeAndWhereTheHoursWentNameTheTrioLineNotARelevelNumber()
    {
        var page = Page(UsersExample());
        var l = page.Rows[0].Lines[0];
        var pace = new TrioPace("WAR/DRU/BRD", l.TrioKey, 1.1, "solo", 3, 0, 0, true, 7.6, 1, 3) { Level = 25, Start = l.Start.AddMinutes(-5), End = l.End.AddMinutes(5) };
        var detour = new RelevelDetour("Castle at 3–9", 0.5, "WAR/DRU/BRD, relevel 3: 1.2 Lv/h there, against 2.0 usual for those levels") { TrioKey = l.TrioKey, Number = 3, Rest = "1.2 levels/h there, against 2.0 usual for those levels" };
        var named = TrackerService.PacesNow(new RelevelPaceResult([pace], [detour]), null, page);
        Assert.Equal("WAR/DRU/BRD · HUM and BRD 1→25", named.Paces[0].Name);
        Assert.Equal("WAR/DRU/BRD · HUM and BRD 1→25: 1.2 levels/h there, against 2.0 usual for those levels", named.Detours[0].Line);
        var off = TrackerService.PacesNow(new RelevelPaceResult([pace], [detour]), null, null);
        Assert.Null(off.Paces[0].Name);   // off the beta: today's words
        Assert.Null(off.Detours[0].Line);
    }

    [Fact]
    public void CaseThirtyFourIsOneRowThreeLanesAndEachClassHasTheSameHours()
    {
        var row = Assert.Single(Page(Case34()).Rows);
        Assert.Equal(("BAR, BRD, DRU, WAR", "1→50", ""), (row.Classes, row.Span, row.State));
        var each = Assert.Single(row.Active);
        Assert.Equal("each", each.Who);
        Assert.Null(each.ToGo);
        Assert.EndsWith($"{each.Hours} each, on 4 trios.", row.Heading);
        Assert.StartsWith("Apart 1→10: BAR, WAR on WAR/CLR/ROG, DRU on ENC/DRU/MNK, BRD on SHD/WIZ/BRD", row.Words);
        Assert.Contains(" each · together 10→50 on WAR/DRU/BRD, ", row.Words);
        Assert.Equal([3, 1], row.Strip.Select(p => p.Lanes.Count));
        Assert.Equal("together from 10 on WAR/DRU/BRD", row.Strip[1].Lanes[0].Labels[0].Text);
        Assert.Equal(["WAR/CLR/ROG", "ENC/DRU/MNK", "SHD/WIZ/BRD", "WAR/DRU/BRD"], row.Lines.Select(l => l.Trio));
        Assert.Equal(["BAR, WAR", "DRU", "BRD", "all four"], row.Lines.Select(l => l.Leveled));
        Assert.Equal(3, row.Selected);   // the latest trio opens
        Assert.Equal((10, 50), (row.Lines[3].From, row.Lines[3].To));
    }

    [Fact]
    public void ThreeClassesTogetherFromTheStartIsOneLaneAndOnePlainNumber()
    {
        var row = Assert.Single(Page(Reincarnate(D(11, 19, 9), "Human", "Monk", "Shaman", "Magician").Concat(Crawl(D(11, 19, 10), "MNK/SHM/MAG", "Human", 1, 50))).Rows);
        Assert.Equal("HUM, MAG, MNK, SHM", row.Classes);
        Assert.Null(Assert.Single(row.Active).Who);
        var piece = Assert.Single(row.Strip);
        Assert.Empty(Assert.Single(piece.Lanes).Labels);   // one lane and no block
        Assert.StartsWith("together 1→50 on MNK/SHM/MAG, ", row.Words);
        Assert.Null(row.Help);
    }

    [Fact]
    public void ClassesThatPartSplitAndTheOneSetDownIsParkedWhereItStopped()
    {
        var row = Assert.Single(Page(Parting(), "ENC/MNK/PAL", 3.0).Rows);
        Assert.Equal("now, level 30", row.State);
        Assert.Equal([true, false], row.Strip.Select(p => p.Together));
        Assert.Equal("together 1→22 on CLR/ENC/MNK", row.Strip[0].Lanes[0].Labels[0].Text);
        var parked = Assert.Single(row.Strip[1].Lanes, l => l.ParkedAt == 22);
        Assert.Equal("CLR · parked at 22", parked.Labels[0].Text);
        var going = Assert.Single(row.Strip[1].Lanes, l => l.ParkedAt == null);
        Assert.Equal("HUM, ENC, MNK · ENC/MNK/PAL", going.Labels[0].Text);
        Assert.Contains(" · then HUM, ENC, MNK 22→30 on ENC/MNK/PAL, ", row.Words);
        Assert.EndsWith("CLR parked at 22", row.Words);
        Assert.Equal(["CLR", "ENC, MNK"], row.Active.Select(a => a.Who));
        Assert.Equal([null, "3.0"], row.Active.Select(a => a.ToGo));   // only classes on the trio on now get +≈
    }

    [Fact]
    public void ALogThatCameLateSaysItStartedBeforeTheLogAndNeverGuessesTheStart()
    {
        var row = Assert.Single(Page(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Human", 31, 35)).Rows);
        Assert.Equal(("31→35", true, null), (row.Span, row.BeforeLog, row.Help));
    }

    [Fact]
    public void NewestListsTheReincarnationsBetweenTheRowsByTheDateOnEachAndFastestPutsTheOneOnNowFirst()
    {
        var lines = Case34().Concat(Reincarnate(D(11, 25, 9), "Dwarf", "Cleric", "Enchanter", "Monk")).Concat(Crawl(D(11, 25, 10), "CLR/ENC/MNK", "Dwarf", 1, 5)).ToList();
        var page = Page(lines, "CLR/ENC/MNK", 2.0);
        var dwarf = page.Rows.Single(r => r.Race == "Dwarf");
        var barb = page.Rows.Single(r => r.Race == "Barbarian");
        Assert.Equal([dwarf.Key, barb.Key], page.Fastest);
        Assert.True(barb.Best);
        Assert.False(dwarf.Best);
        Assert.Equal((0, 1), (dwarf.Group, barb.Group));
        var newest = page.Newest.Take(4).Select(e => e.Row ?? e.Event!.Race).ToList();
        Assert.Equal([dwarf.Key, "Dwarf", barb.Key, "Barbarian"], newest);
        Assert.Equal(["CLR", "ENC", "MNK"], page.Newest[1].Event!.Classes.Split(", ").Order().ToArray());
    }

    /// <summary>A row says what its latest relevel was told then (<see cref="HistoryRow.ThenWay"/>, the race's verdict) and whether it began before the 11-10 patch (the list's divider).</summary>
    [Fact]
    public void ARowCarriesTheVerdictItWasToldAndWhetherItBeganBeforeThePatch()
    {
        var lines = Capped("WAR/DRU/CLR", "ENC/SHD/MNK")
            .Concat(Reincarnate(D(10, 20, 9), "Dwarf", "Cleric", "Enchanter", "Monk")).Concat(Crawl(D(10, 20, 10), "CLR/ENC/MNK", "Dwarf", 1, 5))
            .Concat(Reincarnate(D(11, 25, 9), "Human", "Bard", "Shaman", "Rogue")).Concat(Crawl(D(11, 25, 10), "SHM/BRD/ROG", "Human", 1, 5));
        var page = Judged(lines, "SHM/BRD/ROG", 2.0);
        var old = page.Rows.Single(r => r.Race == "Dwarf");
        var now = page.Rows.Single(r => r.Race == "Human");
        Assert.True(old.BeforePatch);
        Assert.False(now.BeforePatch);
        Assert.All(page.Rows, r => { Assert.Equal("ahead", r.ThenWay); Assert.True(r.ThenMinutes > 0); });
    }

    [Fact]
    public void NoRelevelsIsNoRows()
    {
        Assert.Empty(Page(Capped("WAR/DRU/BRD")).Rows);
    }

    /// <summary>The page as the app would send it, each trio judged ahead of an invented usual 50% slower (so an opened row has a race to draw) and an invented kill speed.</summary>
    internal static HistoryPage Judged(IEnumerable<string> lines, string? now, double? toGo)
    {
        TrioVerdict? Ahead(TrioRelevel r) => r.Curve.Count < 2 ? null
            : new TrioVerdict("ahead", Math.Round((r.Curve[^1].Hours * 1.5 - r.Curve[^1].Hours) * 60), r.Curve[^1].Hours, r.Curve[^1].Hours * 1.5, r.Curve.Select(p => new CurvePoint(p.Hours * 1.5, p.Level)).ToList());
        var (e, v) = Play(lines);
        var rs = TrioRelevels.Of(PlayFacts.From(v, e.State), e.State, new TrackerOptions());
        var page = ClassHistoryPage.Of(ClassClimbs.Of(rs, e.State.Roster, now is null ? null : Key(now), toGo), _ => new KillPace(1.04, 8, "Faster", "good"), Ahead, [D(11, 19, 9)]);
        // The fixtures' crawls have no loot and no deaths: each row gets invented ones, so the render shows the columns filled.
        return page with { Rows = page.Rows.Select((r, i) => r with { T5 = 14.0 + 9.5 * i, Deaths = i % 2 == 0 ? 3 : 1 }).ToList() };
    }

    /// <summary>Case 34 and a Dwarf's CLR/ENC/MNK on now at 5: the page of History's rotation.</summary>
    internal static IEnumerable<string> Rotation() =>
        Case34().Concat(Reincarnate(D(11, 25, 9), "Dwarf", "Cleric", "Enchanter", "Monk")).Concat(Crawl(D(11, 25, 10), "CLR/ENC/MNK", "Dwarf", 1, 5));

    /// <summary>
    /// Not a test: with EQLPATHFINDER_DUMP_HISTORY=&lt;folder&gt; it writes the page data of these scenarios for the render (DevSnapshots reads EQLPATHFINDER_PREVIEW_HISTORY_DIR),
    /// each trio judged ahead of an invented usual 50% slower so the opened row has a race to draw.
    /// </summary>
    [Fact]
    public void DumpFixturesForTheRenderWhenAsked()
    {
        var dir = Environment.GetEnvironmentVariable("EQLPATHFINDER_DUMP_HISTORY");
        if (string.IsNullOrEmpty(dir)) return;
        Directory.CreateDirectory(dir);
        void Dump(string name, IEnumerable<string> lines, string? now, double? toGo, string? open, string sort, int? pick = null, Func<HistoryPage, string?>? openRow = null)
        {
            var page = Judged(lines, now, toGo);
            var json = System.Text.Json.JsonSerializer.Serialize(new { page, open = openRow?.Invoke(page) ?? open, sort, pick }, EqlPathfinder.Engine.Pages.PageJson.Options);
            File.WriteAllText(Path.Combine(dir, name + ".json"), json);
        }
        var rotation = Rotation().ToList();
        Dump("relevels-rotation", rotation, "CLR/ENC/MNK", 2.0, null, "new");
        Dump("relevels-helping", UsersExample(), "SHD/SHM/BRD", 7.4, null, "fast");
        Dump("relevels-split", Parting(), "ENC/MNK/PAL", 3.0, null, "new");
        Dump("relevels-opened", rotation, "CLR/ENC/MNK", 2.0, null, "new", null, p => p.Rows.Single(r => r.Race == "Barbarian").Key);
        Dump("relevels-opened-past", rotation, "CLR/ENC/MNK", 2.0, null, "new", 1, p => p.Rows.Single(r => r.Race == "Barbarian").Key);
    }
}

