using System.Globalization;
using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// A Reward Chest's XP counts in the level as soon as it is opened (docs/specs/chest-xp-in-the-level.md): one place inside the level,
/// <see cref="Tracker.PlaceInLevel"/>, and every reader takes it. The case is route-one-answer's relevel at 36 after a ding, then a crawl
/// of made-up kills and a chest. A chest's estimate is a fifth of the crawl's kill XP.
/// </summary>
public class ChestInTheLevelTests
{
    private static double Num(JsonNode? n) => n?.GetValue<double>() ?? double.NaN;

    /// <summary>A crawl at Kedge Keep: <paramref name="kills"/> kills of <paramref name="each"/> percent, then the chest's lines.</summary>
    private static string[] Crawl(int kills, double each, bool chest = true)
    {
        var lines = new List<string> { "You have entered Kedge Keep 2 (Refined)." };
        for (int k = 0; k < kills; k++)
        {
            lines.Add($"You gain experience! ({each.ToString("0.000", CultureInfo.InvariantCulture)}%)");
            lines.Add("~You have slain a dread guard!");
        }
        lines.Add("You have completed the Dungeon Crawl and earned reward loot!");
        if (chest) lines.Add("~You gained reward experience from the Dungeon Crawl!");
        return [.. lines];
    }

    private static Task On(string[] after, Func<TrackerService, JsonNode, Task> body) =>
        RouteOneAnswerTests.WithTheReportsRelevel(async (svc, options) =>
        {
            options.Routes = true;
            options.Route = new RoutePrefs { Choice = RoutePrefs.Balanced };
            var data = await svc.Query(s => RoutePreviewAndUseTests.Node(PageData.Build(s, null, new CampaignPlan(), PageDataTests.Settings() with { Beta = true, OnBetaBuild = true }, null, t => t.RouteInForce(options.Route), options.Route)));
            await body(svc, data);
        }, after);

    /// <summary>The owner: kills plus a fifth of them, with the mark and the percent the chest adds.</summary>
    [Fact]
    public Task TheChestIsCountedInThePlace() => On(Crawl(10, 2), async (svc, _) =>
    {
        var p = await svc.Query(s => s.PlaceInLevel());
        Assert.NotNull(p);
        Assert.Equal(36.24, p!.Level, 2);
        Assert.True(p.Estimated);
        Assert.Equal(4, p.ChestPercent);
    });

    /// <summary>Every reader gives the place itself (not its floor): the race's level, Home's journey, the overlay's bar.</summary>
    [Fact]
    public Task EveryReaderTakesThePlaceItself() => On(Crawl(10, 2), async (svc, data) =>
    {
        var reinc = data["reinc"]!;
        var now = reinc["journeyRaces"]!["now"]!["now"]!;
        Assert.Equal(36.24, Num(now["level"]), 2);
        Assert.True((bool)now["levelEstimated"]!);
        Assert.Equal(4, (int)now["chestPercent"]!);
        var j = reinc["journeys"]![(int)reinc["homeNow"]!["now"]!["journeyIndex"]!]!;
        Assert.Equal(36.24, Num(j["place"]!["level"]), 2);
        var snap = await svc.Query(s => s.BuildSnapshot());
        Assert.Equal(24, snap.LevelPercent!.Value, 1);
        Assert.True(snap.LevelEstimated);
        Assert.Equal(36, (int)reinc["homeNow"]!["now"]!["level"]!);   // the whole level stays whole
    });

    /// <summary>The overlay's minutes count from the place with the chest in it, not from the kills alone.</summary>
    [Fact]
    public Task TheOverlaysMinutesCountFromThePlaceWithTheChest() => On(Crawl(10, 2), async (svc, _) =>
    {
        var snap = await svc.Query(s => s.BuildSnapshot());
        Assert.NotNull(snap.NextLevelMinutes);
        double lvh = snap.Current?.LevelsPerHour is > 0.1 ? snap.Current.LevelsPerHour!.Value : snap.Pace?.Run?.ExpectedLevelsPerHour ?? double.NaN;
        Assert.Equal((100 - snap.LevelPercent!.Value) / 100 / lvh * 60, snap.NextLevelMinutes!.Value, 3);
        Assert.True(snap.LevelPercent.Value > 23.5);
    });

    /// <summary>An estimate that would pass the end of the level is held at .95.</summary>
    [Fact]
    public Task AnEstimatePastTheEndIsHeld() => On(Crawl(18, 5), async (svc, _) =>
    {
        var p = await svc.Query(s => s.PlaceInLevel());
        Assert.Equal(36.95, p!.Level, 2);
        Assert.True(p.Estimated);
    });

    /// <summary>Kills already past .95: the chest adds nothing and there is no mark.</summary>
    [Fact]
    public Task KillsPastThePointAreTheKillsPlaceWithNoMark() => On(Crawl(19, 5.1), async (svc, _) =>
    {
        var p = await svc.Query(s => s.PlaceInLevel());
        Assert.Equal(36.969, p!.Level, 2);
        Assert.False(p.Estimated);
    });

    /// <summary>No chest line: no estimate, no mark.</summary>
    [Fact]
    public Task NoChestNoMark() => On(Crawl(10, 2, chest: false), async (svc, _) =>
    {
        var p = await svc.Query(s => s.PlaceInLevel());
        Assert.Equal(36.20, p!.Level, 2);
        Assert.False(p.Estimated);
    });

    /// <summary>The next ding gives the chest its real size, the place moves on past the estimate and the mark goes.</summary>
    [Fact]
    public Task TheDingTakesTheMarkAway() => On([.. Crawl(18, 5), "You have gained a level! Welcome to level 37!", "You gain experience! (2.000%)", "~You have slain a dread guard!"], async (svc, _) =>
    {
        var p = await svc.Query(s => s.PlaceInLevel());
        Assert.Equal(37.02, p!.Level, 2);
        Assert.False(p.Estimated);
    });

    /// <summary>Two chests in one level both count, with one mark.</summary>
    [Fact]
    public Task TwoChestsInOneLevelBothCount() => On([.. Crawl(5, 4), .. Crawl(5, 4)], async (svc, _) =>
    {
        var p = await svc.Query(s => s.PlaceInLevel());
        Assert.Equal(36 + 0.40 + 0.04 + 0.04, p!.Level, 2);   // 40% of kills, a fifth of each crawl's 20%
        Assert.True(p.Estimated);
    });

    /// <summary>A chest whose own XP made the ding: the part past it stays an estimate in the new level.</summary>
    [Fact]
    public Task AChestThatDingsSpillsAnEstimateIntoTheNextLevel() => On([.. Crawl(9, 10, chest: false), "You gained reward experience from the Dungeon Crawl!", "~You have gained a level! Welcome to level 37!"], async (svc, _) =>
    {
        // 90% of kills, then the chest's line and the ding in its second: a fifth of 90% is 18 points, 10 sized the old level and 8 are in the new one, in the bars of level 37.
        var p = await svc.Query(s => s.PlaceInLevel());
        Assert.Equal(37 + 0.08 / XpBars.Growth(37), p!.Level, 3);
        Assert.True(p.Estimated);
    });

    /// <summary>
    /// The route's hours (Home's to the cap, Ask's total and first leg, the overlay's header) start from the place: the chest's 4% leaves that much less of
    /// level 36 to play. The whole-level start stays ("from 36").
    /// </summary>
    [Fact]
    public async Task TheRoutesHoursStartFromThePlaceWithTheChest()
    {
        double without = 0, with = 0, firstWithout = 0, firstWith = 0, atWithout = 0, atWith = 0;
        await On(Crawl(10, 2, chest: false), (_, data) =>
        {
            without = Num(data["route"]!["hours"]); firstWithout = Num(data["route"]!["legs"]![0]!["hours"]); atWithout = Num(data["route"]!["legs"]![0]!["fromAt"]);
            Assert.Equal(36, (int)data["route"]!["from"]!);
            return Task.CompletedTask;
        });
        await On(Crawl(10, 2), async (svc, data) =>
        {
            with = Num(data["route"]!["hours"]); firstWith = Num(data["route"]!["legs"]![0]!["hours"]); atWith = Num(data["route"]!["legs"]![0]!["fromAt"]);
            Assert.Equal(36, (int)data["route"]!["from"]!);
            Assert.Equal(with, Num(data["reinc"]!["bandHome"]!["toGo"]!["hours"]), 6);   // Home says Ask's hours
            var snap = await svc.Query(s => s.BuildSnapshot());
            Assert.Equal(with, snap.Journey!.EtaHours!.Value, 6);                          // so does the overlay
        });
        // The hours are a count of whole runs now (docs/specs/route-from-runs.md): a 4% chest moves where the first stop starts, and takes time off only when it saves a run.
        Assert.True(atWith > atWithout, $"{atWith} against {atWithout}");
        Assert.True(with <= without, $"{with} against {without}");
        Assert.True(firstWith <= firstWithout);
    }

    /// <summary>The try's read-back is kept by the draw without the place inside the level: a kill that moves the place a percent redraws nothing.</summary>
    [Fact]
    public Task TheTrysReadBackIsKeptByADrawWithoutThePlace() => On(Crawl(10, 2), async (svc, _) =>
    {
        var inputs = await svc.Query(s => s.RouteInputsFor(null));
        Assert.True(inputs.StartPercent > 0);
        var key = await svc.Query(s => s.TryStateKey);
        Assert.EndsWith("|" + (inputs with { StartPercent = 0, TryPlayed = false, TryHeld = null }).Key, key);
    });

    private sealed class Sink : ITrackerSink
    {
        public List<Visit> Closed { get; } = new();
        public void OnVisitClosed(Visit visit) => Closed.Add(visit);
    }

    /// <summary>
    /// A made-up log with chests: just before each ding the place is at the end of the level, within the estimate's error. Odd levels fill with a
    /// crawl of 83% of kills and its chest, even ones with two crawls of 40% and their chests.
    /// </summary>
    [Fact]
    public void JustBeforeEachDingThePlaceIsAtTheEndOfTheLevel()
    {
        var engine = new PathfinderEngine("Venun", new TrackerOptions(), new Sink());
        var t = new DateTime(2026, 11, 25, 9, 0, 0);
        void Feed(string text) { if (!text.StartsWith('~')) t = t.AddSeconds(20); text = text.TrimStart('~'); engine.ProcessLine($"[{t.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {text}"); }
        Feed("[35 WAR/CLR/PAL] Venun (Ogre) ZONE: Kedge Keep");   // PlaceInLevel is a trio's place: with no /who it is unknown, by the spec
        Feed("You have gained a level! Welcome to level 36!");
        for (int level = 36; level < 46; level++)
        {
            foreach (var line in level % 2 == 1 ? Crawl(5, 16.6) : [.. Crawl(5, 8), .. Crawl(5, 8)]) Feed(line);
            var place = engine.Tracker.PlaceInLevel();
            Assert.NotNull(place);
            Assert.Equal(level, place!.Whole);
            Assert.InRange(place.Level - level, 0.90, 0.9999);
            Feed($"You have gained a level! Welcome to level {level + 1}!");
        }
    }

    private sealed class Feeder(PathfinderEngine engine, DateTime start)
    {
        private DateTime _t = start;
        public void To(DateTime t) => _t = t;
        public void Feed(string text) { if (!text.StartsWith('~')) _t = _t.AddSeconds(20); text = text.TrimStart('~'); engine.ProcessLine($"[{_t.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {text}"); }
    }

    /// <summary>
    /// A chest opened at level 50 on the last day of the old cap is closed at once (nothing can size it); Kunark's first night, the place at 50 counts it from the same
    /// estimate the cap bar uses (a fifth of the crawl's kill XP), with the mark, and the ding to 51 takes it away.
    /// </summary>
    [Fact]
    public void AChestOpenedAtTheOldCapCountsInTheKeptBarOnKunarksFirstNight()
    {
        var sink = new Sink();
        var engine = new PathfinderEngine("Venun", new TrackerOptions(), sink);
        var f = new Feeder(engine, new DateTime(2026, 12, 7, 20, 0, 0));
        f.Feed("[49 WAR/CLR/PAL] Venun (Ogre) ZONE: Kedge Keep");
        f.Feed("You have gained a level! Welcome to level 50!");
        foreach (var line in Crawl(10, 5)) f.Feed(line);                               // 50% of the cap's bar from kills, its chest a fifth of that
        Assert.Equal(50.60, engine.Tracker.PlaceInLevel()!.Level, 2);                  // the chest lands in the cap's bar at the crawl's completion: 50% of kills and its fifth, with no mark at the cap itself
        Assert.False(engine.Tracker.PlaceInLevel()!.Estimated);
        f.To(new DateTime(2026, 12, 8, 19, 0, 0));
        f.Feed("You gain experience! (1.000%)");
        f.Feed("~You have slain a dread guard!");
        var night = engine.Tracker.PlaceInLevel()!;
        Assert.Equal(50.61, night.Level, 2);                                           // 50 + 51% of kills + 10% from the chest
        Assert.True(night.Estimated);
        Assert.Equal(10, night.ChestPercent);
        Assert.Equal(50.61, engine.Tracker.PlaceInLevel(55)!.Level, 2);
        f.Feed("You have gained a level! Welcome to level 51!");
        f.Feed("You gain experience! (3.000%)");
        f.Feed("~You have slain a dread guard!");
        var after = engine.Tracker.PlaceInLevel()!;
        Assert.Equal(51.03, after.Level, 2);
        Assert.False(after.Estimated);
    }

    private const string Mine = "[50 WAR/CLR/PAL] Venun (Ogre) ZONE: Kedge Keep", Other = "[50 ENC/MAG/NEC] Venun (Ogre) ZONE: Kedge Keep";

    /// <summary>Kunark's first night as <see cref="Mine"/> plays it, after <paramref name="before"/> on the last day of the old cap: the place and its mark.</summary>
    private static LevelPlace Night(Action<Feeder> before)
    {
        var sink = new Sink();
        var engine = new PathfinderEngine("Venun", new TrackerOptions(), sink);
        var f = new Feeder(engine, new DateTime(2026, 12, 7, 20, 0, 0));
        before(f);
        f.Feed("You have entered Permafrost Keep 2 (Refined).");                        // the last crawl closes under its own trio
        f.Feed(Mine);
        f.To(new DateTime(2026, 12, 8, 19, 0, 0));
        f.Feed("You gain experience! (1.000%)");
        f.Feed("~You have slain a dread guard!");
        return engine.Tracker.PlaceInLevel()!;
    }

    private static void ChestAt50(Feeder f, string trio, bool ding = false)
    {
        f.Feed(trio);
        if (ding) f.Feed("You have gained a level! Welcome to level 50!");
        foreach (var line in Crawl(10, 5)) f.Feed(line);
    }

    /// <summary>The chest part is the cap bar's rows: a second trio's chest at 50 is not this trio's.</summary>
    [Fact]
    public void AnotherTriosChestAtFiftyIsNotCounted()
    {
        Assert.Equal(10, Night(f => { f.Feed("You have gained a level! Welcome to level 50!"); ChestAt50(f, Mine); }).ChestPercent);
        var p = Night(f => { f.Feed("[49 WAR/CLR/PAL] Venun (Ogre) ZONE: Kedge Keep"); f.Feed("You have gained a level! Welcome to level 50!"); ChestAt50(f, Other); });
        Assert.Equal(0, p.ChestPercent);
        Assert.False(p.Estimated);
    }

    /// <summary>A chest from before the trio's last ding to the cap is in a bar that is gone: its /who at 49 says the classes started over, and their ding to 50 begins a bar at 0.</summary>
    [Fact]
    public void AChestFromBeforeTheTriosLastDingToTheCapIsNotCounted()
    {
        Assert.Equal(0, Night(f => { f.Feed("You have gained a level! Welcome to level 50!"); ChestAt50(f, Mine); f.Feed("You have entered Nagafen's Lair 2 (Refined)."); f.Feed("You have gained a level! Welcome to level 49!"); f.Feed("[49 WAR/CLR/PAL] Venun (Ogre) ZONE: Kedge Keep"); f.Feed("You have gained a level! Welcome to level 50!"); f.Feed("You gain experience! (0.100%)"); f.Feed("~You have slain a dread guard!"); }).ChestPercent);
    }

    /// <summary>A chest that dinged the cap has the part past the ding in 50's bar: it counts, as the cap bar counts it.</summary>
    [Fact]
    public void AChestThatDingedTheCapCountsItsSpill()
    {
        var p = Night(f =>
        {
            f.Feed("[48 WAR/CLR/PAL] Venun (Ogre) ZONE: Kedge Keep");
            f.Feed("You have gained a level! Welcome to level 49!");
            foreach (var line in Crawl(10, 9, chest: false)) f.Feed(line);               // 90% of 49's bar
            f.Feed("You gained reward experience from the Dungeon Crawl!");
            f.Feed("~You have gained a level! Welcome to level 50!");                   // the chest made the ding to the cap
        });
        Assert.True(p.ChestPercent > 0);
        Assert.True(p.Estimated);
    }

    /// <summary>A chest the ding left Unknown (the log was turned on mid-level) is no estimate: the place is the kills' alone.</summary>
    [Fact]
    public void AChestADingLeftUnknownIsNotCounted()
    {
        var engine = new PathfinderEngine("Venun", new TrackerOptions(), new Sink());
        var f = new Feeder(engine, new DateTime(2026, 11, 25, 9, 0, 0));
        f.Feed("[36 WAR/CLR/PAL] Venun (Ogre) ZONE: Kedge Keep");                       // the level is known, the place in it is not
        foreach (var line in Crawl(9, 10, chest: false)) f.Feed(line);
        f.Feed("You gained reward experience from the Dungeon Crawl!");
        f.Feed("~You have gained a level! Welcome to level 37!");                       // the chest made the ding: its size here can't be told
        var p = engine.Tracker.PlaceInLevel()!;
        Assert.Equal(37.0, p.Level, 3);
        Assert.False(p.Estimated);
    }
}
