using System.Globalization;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// chest-at-cap-shows-short: a chest read at the cap, or one that dings it, is a fifth of the kills' XP at their own penalty, priced in the cap's bar
/// (docs/specs/chest-at-cap-shows-short.md). Kills at 49 after three reincarnations (rank 3 at 49, none at 50): 50% of 49's bar is 0.5 x 1.3 of
/// the unpenalised bar, and 50's bar is 1.12 times 49's.
/// </summary>
public class ChestAtCapPenaltyTests
{
    private const string Trio = "WAR/CLR/PAL";
    private static readonly Dictionary<int, double> Kills = new() { [49] = 50 };
    private static readonly double Bar50 = XpBars.Growth(50);

    private static Roster RankedRoster(int rank)
    {
        var r = new Roster();
        foreach (var c in Trio.Split('/')) r.Class(c).Rank = rank;
        return r;
    }

    private static Func<int, double> Penalised(int rank) => XpBars.PenalisedBar(RankedRoster(rank), Trio, DateTime.Now, new TrackerOptions())!;

    [Fact]
    public void AChestOpenedAtTheCapIsAFifthOfTheKillsAtTheirOwnPenaltyInTheCapsBar()
    {
        var c = XpBars.Reward(Kills, 50, 50, null, 0, false, false, false, false, Penalised(3));
        Assert.Equal(0.2 * 50 * 1.3 / Bar50, c.CapPercent, 6);        // 13 / 1.12 = 11.607
        Assert.Equal(13 / 1.12, c.CapPercent, 6);
        Assert.True(c.Has);
    }

    [Fact]
    public void AChestThatDingsTheCapBanksWhatTheMeasuredPartLeftOfTheFifthInTheCapsBar()
    {
        // Read at 49 (rank 3 there): 5% measured of 49's penalised bar is 6.5 of 49's plain bar's hundredths; the fifth is 13 of them; the rest, 6.5, in 50's.
        var c = XpBars.Reward(Kills, 49, 50, null, 5, false, true, false, false, Penalised(3));
        Assert.Equal(5, c.Percent, 6);
        Assert.Equal((13 - 5 * 1.3) / Bar50, c.CapPercent, 6);        // 6.5 / 1.12 = 5.804
    }

    [Fact]
    public void ACharacterWithNoRankSeesTheNumbersItSawBefore()
    {
        foreach (var bar in new Func<int, double>?[] { null, Penalised(0), XpBars.Bar })
        {
            Assert.Equal(XpBars.Fifth(Kills, 50), XpBars.Reward(Kills, 50, 50, null, 0, false, false, false, false, bar).CapPercent, 9);
            Assert.Equal(Math.Max(0, XpBars.Fifth(Kills, 49) - 5) / XpBars.Growth(50), XpBars.Reward(Kills, 49, 50, null, 5, false, true, false, false, bar).CapPercent, 9);
        }
    }

    private static Visit ChestVisit(bool dings)
    {
        var t = new DateTime(2026, 12, 7, 20, 0, 0);
        var v = new Visit { Id = "v1", Start = t, Trio = Trio, LevelStart = 49, CapDingAt = dings ? t.AddMinutes(10) : null };
        v.Rewards.Add(new VisitReward
        {
            Id = "r1",
            Time = t.AddMinutes(10),
            Level = dings ? 49 : 50,
            Sizing = false,
            Share = dings ? 5 : 0,
            KillPercentByLevel = new(Kills),
        });
        return v;
    }

    [Fact]
    public void VisitStatsFromReadsThePenaltyOfTheRosterForTheCapBar()
    {
        var o = new TrackerOptions();
        Assert.Equal(13 / 1.12, VisitStats.From(ChestVisit(false), DateTime.Now, o, roster: RankedRoster(3)).CapBar, 6);
        Assert.Equal((13 - 5 * 1.3) / Bar50, VisitStats.From(ChestVisit(true), DateTime.Now, o, roster: RankedRoster(3)).CapBar, 6);
        Assert.Equal(10 / 1.12, VisitStats.From(ChestVisit(false), DateTime.Now, o).CapBar, 6);   // no roster: as before
        Assert.Equal(10 / 1.12, VisitStats.From(ChestVisit(false), DateTime.Now, o, roster: RankedRoster(0)).CapBar, 6);
    }

    [Fact]
    public void ASessionAndAHistoryRowReadTheSameCapBar()
    {
        var o = new TrackerOptions();
        var s = SessionStats.From([ChestVisit(false), ChestVisit(false)], DateTime.Now, o, RankedRoster(3));
        Assert.Equal(2 * 13 / 1.12, s.CapBar, 6);
        Assert.Equal(2 * 10 / 1.12, SessionStats.From([ChestVisit(false), ChestVisit(false)], DateTime.Now, o).CapBar, 6);
    }

    private sealed class Sink : ITrackerSink
    {
        public void OnVisitClosed(Visit visit) { }
    }

    /// <summary>
    /// The chest of a crawl whose kills were at 49 and that dinged 50 before the chest: the place at 50 counts it, priced at the penalty the kills had (the engine's
    /// own lines now, where this once handed the place a visit; the chest is a step in the class's XP, the one owner).
    /// </summary>
    [Fact]
    public void TheKeptBarOnKunarksFirstNightCountsTheChestAtItsPenalty()
    {
        var engine = new PathfinderEngine("Venun", new TrackerOptions(), new Sink());
        var t = new DateTime(2026, 12, 7, 20, 0, 0);
        void Feed(string text) { if (!text.StartsWith('~')) t = t.AddSeconds(20); engine.ProcessLine($"[{t.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {text.TrimStart('~')}"); }
        Feed("[49 WAR/CLR/PAL] Venun (Ogre) ZONE: Kedge Keep");
        foreach (var c in Trio.Split('/')) engine.State.Roster.Class(c).Rank = 3;
        Feed("You have entered Kedge Keep 2 (Refined).");
        for (int k = 0; k < 5; k++) { Feed("You gain experience! (10.000%)"); Feed("~You have slain a dread guard!"); }   // 50% of 49's bar
        Feed("You have gained a level! Welcome to level 50!");
        Feed("You have completed the Dungeon Crawl and earned reward loot!");
        Feed("~You gained reward experience from the Dungeon Crawl!");
        var place = engine.Tracker.PlaceInLevel()!;
        Assert.Equal(50 + 13 / 1.12 / 100, place.Level, 4);             // 11.607 of the cap's bar; 10 with no penalty
    }

    /// <summary>
    /// A chest-at-the-cap visit played before any /who (no trio of its own; the next visit's /who names the loadout) in a store, and a rank-3 roster:
    /// every page that shows it reads the penalised chest, History as well as Home's recent rows and session.
    /// </summary>
    private static async Task<T> InAService<T>(Func<TrackerService, T> read)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-chestcap-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var log = Path.Combine(dir, "eqlog_Venun_oggok.txt");
        File.WriteAllText(log, "");
        try
        {
            var chest = ChestVisit(false);
            chest.Trio = null; chest.TrioFrom = "unmet"; chest.Slot = 1; chest.LevelEnd = 50;
            chest.BaseZone = chest.Zone = "Kedge Keep"; chest.Difficulty = 1;
            chest.Closed = chest.Completed = true; chest.CompletedAt = chest.LastActivity = chest.Start.AddMinutes(12);
            var next = new Visit
            {
                Id = "v2",
                Start = chest.Start.AddMinutes(15),
                Trio = Trio,
                TrioConfirmed = true,
                Slot = 1,
                LevelStart = 50,
                LevelEnd = 50,
                BaseZone = "Kedge Keep",
                Zone = "Kedge Keep",
                Difficulty = 1,
                Closed = true,
                Completed = true,
            };
            next.CompletedAt = next.LastActivity = next.Start.AddMinutes(10);
            var o = new TrackerOptions();
            foreach (var c in Trio.Split('/')) o.EnteredCounts[Roster.Key(false, c)] = new EnteredCount(3, chest.Start.AddDays(-30));
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            var batch = new PathfinderStore.Batch();
            batch.Visits.AddRange([chest, next]);
            var logs = new CharacterLogs("Venun", "oggok", log, [log]);
            store.Commit(logs.Key, batch, null);
            using var svc = new TrackerService(store, logs, o, new FixedClock(next.EndTime.AddMinutes(1)));
            await svc.ApplyEnteredCounts();
            return await svc.Query(read);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    [Fact]
    public async Task AHistoryRowReadsTheChestAtItsPenaltyUnderTheInferredTrio()
    {
        var row = (await InAService(s => s.History(10))).Single(r => r.Id == "v1");
        Assert.Equal(Trio, row.Trio);
        Assert.Equal(13 / 1.12, row.CapBar, 6);
    }

    [Fact]
    public async Task HomesRecentRowsAndSessionReadTheSameChestAsHistoryForAVisitWhoseTrioWasInferred()
    {
        var snap = await InAService(s => s.BuildSnapshot());
        Assert.Equal(13 / 1.12, snap.Recent.Single(r => r.Id == "v1").CapBar, 6);
        Assert.Equal(13 / 1.12, snap.Session.CapBar, 6);
    }
}
