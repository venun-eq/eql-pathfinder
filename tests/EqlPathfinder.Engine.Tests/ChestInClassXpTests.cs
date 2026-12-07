using System.Globalization;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// A crawl's Reward Chest is a step in each class's XP, the one owner of its XP in the place (per-character-xp, part 3). It lands at the line that completes the
/// crawl: a fifth of the raw XP of the kills before it, for every class of the trio that ran it, spilling over a ding into the next level or the cap's bar.
/// Kills after it, still in the zone, are not part of it.
/// </summary>
public class ChestInClassXpTests
{
    private sealed class Run(PathfinderEngine engine, DateTime start)
    {
        private DateTime _t = start;
        public readonly List<Visit> Closed = [];
        public DateTime Now => _t;
        public void Feed(string text) { if (!text.StartsWith('~')) _t = _t.AddSeconds(20); engine.ProcessLine($"[{_t.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {text.TrimStart('~')}"); }
        public void Kills(int n, double each) { for (int k = 0; k < n; k++) { Feed($"You gain experience! ({each.ToString("0.000", CultureInfo.InvariantCulture)}%)"); Feed("~You have slain a dread guard!"); } }
        public void Chest() { Feed("You have completed the Dungeon Crawl and earned reward loot!"); Feed("~You gained reward experience from the Dungeon Crawl!"); }
    }

    private sealed class CollectingSink(List<Visit> into) : ITrackerSink { public void OnVisitClosed(Visit v) => into.Add(v); }

    private static (PathfinderEngine Engine, Run Run) Start(string trio, int level, DateTime? at = null)
    {
        var closed = new List<Visit>();
        var engine = new PathfinderEngine("Standin", new TrackerOptions(), new CollectingSink(closed));
        var run = new Run(engine, at ?? new DateTime(2026, 11, 18, 12, 0, 0));
        run.Feed($"[{level - 1} {trio}] Standin (Iksar) ZONE: Befallen");
        run.Feed($"You have gained a level! Welcome to level {level}!");
        run.Closed.AddRange(closed);
        return (engine, run);
    }

    /// <summary>The chest is 20% of the kills before it, and goes to each class of the trio; a class outside the trio gets none.</summary>
    [Fact]
    public void TheChestLandsInEveryClassOfTheTrioThatRanTheCrawl()
    {
        var (e, r) = Start("SHD/SHM/WIZ", 36);
        r.Feed("[35 MNK/ENC/BRD] Standin (Iksar) ZONE: Befallen");   // another trio's classes sit at 36 with nothing (a ding)
        r.Feed("You have gained a level! Welcome to level 36!");
        r.Feed("[36 SHD/SHM/WIZ] Standin (Iksar) ZONE: Befallen");
        r.Feed("You have entered Kedge Keep 2 (Refined).");
        r.Kills(10, 2);
        r.Chest();
        foreach (var c in new[] { "SHD", "SHM", "WIZ" }) Assert.Equal(36.24, e.Tracker.ClassPlace(c)!.Level, 3);
        Assert.Equal(36.0, e.Tracker.ClassPlace("ENC")!.Level, 3);
    }

    /// <summary>Kills after the chest are not part of it: the chest stays 20% of the crawl's kills before it, and what follows adds only itself.</summary>
    [Fact]
    public void KillsAfterTheChestAreNotPartOfIt()
    {
        var (e, r) = Start("WAR/CLR/PAL", 36);
        r.Feed("You have entered Kedge Keep 2 (Refined).");
        r.Kills(10, 2);
        r.Chest();
        r.Kills(5, 2);
        var p = e.Tracker.PlaceInLevel()!;
        Assert.Equal(36.34, p.Level, 3);   // 20 and 4, then 10 more kills
        Assert.Equal(4, p.ChestPercent);
        Assert.True(p.Estimated);
    }

    /// <summary>The chest is held short of the level's end, the ding replaces it with the real size, and a later crawl's chest is its own.</summary>
    [Fact]
    public void ADingReplacesTheEstimateAndALaterChestIsItsOwn()
    {
        var (e, r) = Start("WAR/CLR/PAL", 36);
        r.Feed("You have entered Kedge Keep 2 (Refined).");
        r.Kills(18, 5);
        r.Chest();
        Assert.Equal(36.95, e.Tracker.PlaceInLevel()!.Level, 3);   // 90 and a fifth of it, held at 95
        r.Feed("You have gained a level! Welcome to level 37!");
        Assert.Equal(37.0, e.Tracker.PlaceInLevel()!.Level, 3);
        Assert.Equal(0, e.Tracker.PlaceInLevel()!.ChestPercent);
        r.Feed("You have entered Kedge Keep 2 (Refined).");
        r.Kills(10, 2);
        r.Chest();
        Assert.Equal(37.24, e.Tracker.PlaceInLevel()!.Level, 3);
    }

    /// <summary>A chest that makes the ding to the cap: the part past it starts the cap's bar for every class that dinged.</summary>
    [Fact]
    public void AChestThatDingsTheCapSpillsIntoEveryClassesCapBar()
    {
        var (e, r) = Start("WAR/CLR/PAL", 49);
        r.Feed("You have entered Kedge Keep 2 (Refined).");
        r.Kills(9, 10);                                            // 90% of 49's bar: its fifth is 18, 10 of them fill the level
        r.Feed("You gained reward experience from the Dungeon Crawl!");
        r.Feed("~You have gained a level! Welcome to level 50!");
        double spill = 8 / XpBars.Growth(50);
        foreach (var c in new[] { "WAR", "CLR", "PAL" }) Assert.Equal(50 + spill / 100, e.Tracker.ClassPlace(c)!.Level, 3);
    }

    /// <summary>At the cap the chest fills the cap's bar, no further than full, and the cap bar the visit's row reports is the same number: one chest, counted once each place.</summary>
    [Fact]
    public void AChestAtTheCapIsInTheClassesBarAndInTheVisitsRowOnce()
    {
        var closed = new List<Visit>();
        var engine = new PathfinderEngine("Standin", new TrackerOptions(), new CollectingSink(closed));
        var r = new Run(engine, new DateTime(2026, 11, 18, 12, 0, 0));
        r.Feed("[49 WAR/CLR/PAL] Standin (Iksar) ZONE: Befallen");
        r.Feed("You have gained a level! Welcome to level 50!");
        r.Feed("You have entered Kedge Keep 2 (Refined).");
        r.Kills(10, 5);
        r.Chest();
        Assert.Equal(60, e(engine, "WAR"), 3);
        r.Feed("You have entered Befallen.");
        engine.Flush();
        var visit = closed.Single(v => v.Rewards.Count > 0);
        Assert.Equal(60, VisitStats.From(visit, r.Now, engine.Options).CapBar, 3);
        r.Kills(80, 1);
        r.Feed("You have entered Kedge Keep 2 (Refined).");
        r.Kills(1, 1);
        Assert.Equal(99.99, e(engine, "WAR"), 2);   // full at the cap: the bar banks no more
    }

    private static double e(PathfinderEngine engine, string cls) => (engine.Tracker.ClassPlace(cls)!.Level - 50) * 100;

    /// <summary>A chest read before a /who names the trio waits with the segment's other steps and lands in the classes the /who names.</summary>
    [Fact]
    public void AChestReadBeforeTheWhoLandsInTheClassesItNames()
    {
        var engine = new PathfinderEngine("Standin", new TrackerOptions(), new CollectingSink([]));
        var r = new Run(engine, new DateTime(2026, 11, 18, 12, 0, 0));
        r.Feed("You have gained a level! Welcome to level 36!");
        r.Feed("You have entered Kedge Keep 2 (Refined).");
        r.Kills(10, 2);
        r.Chest();
        r.Feed("[36 WAR/CLR/PAL] Standin (Iksar) ZONE: Kedge Keep");
        Assert.Equal(36.24, engine.Tracker.ClassPlace("WAR")!.Level, 3);
    }
}
