using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>What pages and the overlay used to work out from raw rows, as engine answers (docs/specs/page-answers.md).</summary>
public class PageAnswersTests
{
    private static readonly DateTime T0 = new(2026, 11, 10, 8, 0, 0);

    private static Journey Relevel(double fromHour, double toHour, bool done) => new("WAR/CLR/ROG", "CLR/ROG/WAR", null, T0.AddHours(fromHour), T0.AddHours(fromHour), T0.AddHours(toHour),
        1, 50, done, 4, 5, 3, 180, 0, 0, 30, 0, [], null, null, null, []);

    [Fact]
    public void VisitsOfARelevelAreItsCrawlsWithinFiveMinutesOfItsEnd()
    {
        var rows = new List<VisitStats>
        {
            StretchTests.Row("after", 6),
            StretchTests.Row("late", 4.0 + 4 / 60.0),
            StretchTests.Row("tooLate", 4.0 + 6 / 60.0),
            StretchTests.Row("raid", 3) with { Difficulty = null },
            StretchTests.Row("in", 2),
            StretchTests.Row("before", 0.5),
        };
        var journeys = new List<Journey> { Relevel(1, 4, done: true), Relevel(5, 9, done: false) };
        Assert.Equal(["late", "in"], Stretches.VisitsOf(rows, journeys, journeys[0]).Select(v => v.Id));
        Assert.Equal(["after"], Stretches.VisitsOf(rows, journeys, journeys[1]).Select(v => v.Id));
    }

    [Fact]
    public void ACrawlInNoJourneyTakesTheNewestOpenJourneyThatStartedBeforeIt()
    {
        var rows = new List<VisitStats> { StretchTests.Row("stray", 6), StretchTests.Row("early", 0.5), StretchTests.Row("afterDone", 4.5) };
        var journeys = new List<Journey> { Relevel(1, 4, done: true), Relevel(5, 9, done: false) };   // no CrawlIds anywhere
        Assert.Equal(["stray"], Stretches.VisitsOf(rows, journeys, journeys[1]).Select(v => v.Id));
        Assert.Empty(Stretches.VisitsOf(rows, journeys, journeys[0]));
        var each = Stretches.VisitsOfEach(rows, journeys);
        Assert.Equal(["stray"], each[1].Select(v => v.Id));
    }

    /// <summary>
    /// Design rule 30: an open-world row joins only the relevel whose members earned its XP. One no relevel holds (no trio named its
    /// loadout: the real Plane of Fear 46 to 49 on 11-30) is not the open relevel parked at 37 only because that one started before it.
    /// </summary>
    [Fact]
    public void AnOpenWorldRowNoRelevelHoldsIsNotTakenByTheNewestOpenOne()
    {
        var row = StretchTests.Row("ow", 6, level: 46, zone: "The Plane of Fear") with { Difficulty = null, OpenWorld = true };
        var journeys = new List<Journey> { Relevel(5, 9, done: false) };
        var stretches = Stretches.Assign([row], journeys, 50);
        Assert.Null(Assert.Single(stretches).Relevel);
    }

    [Fact]
    public void ACrawlHoldsItsJourneysOwnVisitsNotATimeWindow()
    {
        var rows = new List<VisitStats> { StretchTests.Row("both", 4.0 + 4 / 60.0), StretchTests.Row("second", 5.5) };
        // Which relevel a visit sits under is the journey's own crawls (Journey.CrawlIds, from Journeys.Build), not a time window: "both" is the first relevel's last crawl, closed after the next one started.
        var journeys = new List<Journey> { Relevel(1, 4, done: true) with { CrawlIds = ["both"] }, Relevel(4.0 + 3 / 60.0, 9, done: false) with { CrawlIds = ["second"] } };
        Assert.Equal(["both"], Stretches.VisitsOf(rows, journeys, journeys[0]).Select(v => v.Id));
        Assert.Equal(["second"], Stretches.VisitsOf(rows, journeys, journeys[1]).Select(v => v.Id));
        var each = Stretches.VisitsOfEach(rows, journeys);
        Assert.Equal(["both"], each[0].Select(v => v.Id));
        Assert.Equal(["second"], each[1].Select(v => v.Id));
    }

    [Fact]
    public void CrawlTilesAreTheSixSumsOverTheVisitsShown()
    {
        var a = StretchTests.Row("a", 1) with { ActiveMinutes = 30, T5 = 60, T5PerHour = 120, KillLevels = 1, RewardLevels = 0.5, HighTierT5 = 8 };
        var b = StretchTests.Row("b", 2) with { ActiveMinutes = 90, T5 = 30, T5PerHour = 20, KillLevels = 2, RewardLevels = 0, HighTierT5 = 0 };
        var c = StretchTests.Row("c", 3) with { ActiveMinutes = 60, T5 = 5, T5PerHour = null, KillLevels = 0, RewardLevels = 0, HighTierT5 = 2 };
        var t = CrawlTiles.Of([a, b, c]);
        Assert.Equal(3, t.Visits);
        Assert.Equal(3.0, t.ActiveHours, 6);
        Assert.Equal(3.5, t.Levels, 6);
        Assert.Equal(95.0, t.T5, 6);
        Assert.Equal(10.0, t.HighTierT5, 6);
        Assert.Equal((60 + 30) * 60.0 / (30 + 90), t.T5PerHour!.Value, 6);   // the visits that have a rate: c is left out
        Assert.Null(CrawlTiles.Of([c]).T5PerHour);
        Assert.Null(CrawlTiles.Of([]).T5PerHour);
    }

    private static PathfinderStore.LootRow Loot(DateTime t, LootKind k, MoteTier tier, int n, bool chest, string? place, bool inst) =>
        new(t, k, tier, n, chest, "src", place, inst);

    [Fact]
    public void LootTilesCountTiersChestsAndAboveT5FromTheRowsTheFilterKeeps()
    {
        var now = new DateTime(2026, 11, 25, 12, 0, 0);
        var rows = new List<PathfinderStore.LootRow>
        {
            Loot(now.AddHours(-1), LootKind.Mote, MoteTier.Major, 4, false, "Befallen D4", true),
            Loot(now.AddHours(-2), LootKind.Fragment, MoteTier.Greater, 2, true, "Befallen D4", true),
            Loot(now.AddDays(-10), LootKind.Mote, MoteTier.Grand, 1, false, "Kedge Keep D4", true),
        };
        var visits = new List<VisitStats> { StretchTests.Row("v", 0) with { Kills = 10, T5PerHour = 30, T5 = 15, ActiveMinutes = 30, Completed = true, Start = now.AddHours(-1) } };
        var all = LootTiles.Of(rows, visits, 2.0, new LootFilter(), now);
        Assert.Equal(4 + 2 * 2 * 2 + 8, all.Total, 6);   // 4 T5 motes, 2 Greater fragments at 2 x value 2, one Grand mote of 8
        Assert.Equal(2 * 2 * 2 + 8, all.HighT5, 6);
        Assert.Equal(2 * 2 * 2, all.ChestT5, 6);
        Assert.Equal(2, all.Fragments);
        Assert.Equal(8.0, all.FragmentT5, 6);
        Assert.Equal(3, all.Tiers.Count(t => t.Motes + t.Fragments > 0));
        Assert.Equal(["Befallen D4", "Kedge Keep D4"], all.Places.Select(p => p.Place));
        var week = LootTiles.Of(rows, visits, 2.0, new LootFilter(Time: "7d"), now);
        Assert.Equal(12.0, week.Total, 6);
        Assert.Equal(now.AddDays(-7), week.Since);
        Assert.Equal(1, week.Crawls);
        Assert.Equal(10, week.Kills);
        Assert.Equal(0.5, week.RatedHours, 6);
        Assert.Equal(15.0, week.RatedT5, 6);
        var zone = LootTiles.Of(rows, visits, 2.0, new LootFilter(Zone: "Kedge Keep D4"), now);
        Assert.Equal(8.0, zone.Total, 6);
        var chest = LootTiles.Of(rows, visits, 2.0, new LootFilter(Source: "chest"), now);
        Assert.Equal(8.0, chest.Total, 6);
    }

    [Fact]
    public void TheBanksT5IsTheOneValuation()
    {
        int[] bank = [0, 8, 0, 0, 0, 3, 1, 0, 0, 0, 1];   // index 0 is unused
        Assert.Equal(8 * 0.0625 + 3 + 2 + 32, MoteTiers.T5Of(bank), 9);
        Assert.Equal(MoteTiers.T5Value(MoteTier.Grand), MoteTiers.T5Of([0, 0, 0, 0, 0, 0, 0, 0, 1]), 9);
    }

    private static HighTierDrop Drop(LootKind k, MoteTier t, int n, string src, DateTime time) => new() { Kind = k, Tier = t, Count = n, Source = src, Time = time };

    [Fact]
    public void DropBannerNamesOneDropAndSumsSeveralBestFirst()
    {
        var now = DateTime.Now;
        var one = DropBanner.Of([Drop(LootKind.Fragment, MoteTier.Grand, 1, "Reward Chest", now)], 1.6);
        Assert.Equal("★ Fragment of Grand Potential", one.Title);
        Assert.Equal("12.8 Major-eq · Reward Chest", one.Detail);
        var many = DropBanner.Of([Drop(LootKind.Mote, MoteTier.Greater, 1, "Reward Chest", now), Drop(LootKind.Mote, MoteTier.Grand, 2, "Reward Chest", now)], 1.6);
        Assert.Equal("★ 2 drops above Major · 18 Major-eq", many.Title);
        Assert.Equal("Mote of Grand Potential ×2 · 16 Major-eq · Reward Chest\nMote of Greater Potential · 2 Major-eq · Reward Chest", many.Detail);
    }

    [Fact]
    public void TheCrawlsDropsAreThoseSinceItStarted()
    {
        var start = new DateTime(2026, 11, 25, 10, 0, 0);
        var drops = new[] { Drop(LootKind.Mote, MoteTier.Greater, 1, "a", start.AddMinutes(5)), Drop(LootKind.Mote, MoteTier.Greater, 1, "b", start.AddMinutes(-5)) };
        Assert.Equal(["a"], DropBanner.InCrawl(drops, start).Select(d => d.Source));
    }
}
