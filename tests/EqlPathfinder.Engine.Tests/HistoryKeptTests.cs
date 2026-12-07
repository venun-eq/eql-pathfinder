using System.Globalization;
using System.IO.Compression;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Pathfinder keeps what it has read (docs/specs/history-kept.md): after the player deletes, trims or zips a log, the
/// relevels, the best and the usual it read from that log are still there through the read of the whole history an
/// update makes (a release with reread: true, a changed Kunark answer: App.RebuildThenStartAsync → ImportHistoryAsync).
/// Made-up lines: two finished relevels (WAR/CLR/PAL, MNK/DRU/SHM, 35 to 50) and a third begun (RNG/ENC/BST at 36).
/// </summary>
public class HistoryKeptTests
{
    internal static readonly DateTime Now = FixedClock.Day;
    internal static readonly DateTime T0 = Now.AddHours(-12);
    internal static string L(DateTime t, string body) => $"[{t.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {body}";

    /// <summary>The whole log, and the line the third relevel starts at (what a trim keeps from).</summary>
    internal static (List<string> Lines, int ThirdStarts) Played()
    {
        var lines = new List<string>();
        double at = 0;
        void Line(string text) => lines.Add(L(T0.AddMinutes(at), text));
        void Reinc(string[] classes, string trio, string zone)
        {
            foreach (var c in classes) Line($"You have gained the ability \"Class Reincarnation: {c}\" at a cost of 0 ability points.");
            at += 1;
            Line($"[35 {trio}] Venun (Ogre) ZONE: {zone}");
            at += 1;
        }
        void Crawl(string zone, int difficulty, int level, double minutes, int motes)
        {
            Line($"You have entered {zone} {difficulty} (Refined).");
            for (int k = 0; k < 20; k++) { at += minutes / 20; Line("You gain experience! (5.000%)"); Line("You have slain a dread guard!"); }
            Line($"You have gained a level! Welcome to level {level + 1}!");
            at += 0.5;
            Line("You have completed the Dungeon Crawl and earned reward loot!");
            if (motes > 0) Line($"You looted {motes} Mote of Major Potential from Reward Chest and stored it in your currency");
            at += 2;
        }
        Reinc(["Warrior", "Cleric", "Paladin"], "WAR/CLR/PAL", "Kedge Keep");
        for (int lv = 35; lv < 44; lv++) Crawl("Kedge Keep", 2, lv, 16, 3);
        for (int lv = 44; lv < 50; lv++) Crawl("Plane of Hate", 4, lv, 30, 12);
        Reinc(["Monk", "Druid", "Shaman"], "MNK/DRU/SHM", "The Ruins of Old Guk");
        for (int lv = 35; lv < 44; lv++) Crawl("Kedge Keep", 2, lv, 12, 2);
        for (int lv = 44; lv < 50; lv++) Crawl("Plane of Hate", 4, lv, 28, 12);
        int third = lines.Count;
        Reinc(["Ranger", "Enchanter", "Beastlord"], "RNG/ENC/BST", "Kedge Keep");
        Crawl("Kedge Keep", 2, 35, 16, 3);
        Line("You have entered The Lake of Ill Omen.");
        Line("[36 RNG/ENC/BST] Venun (Ogre) ZONE: The Lake of Ill Omen");
        return (lines, third);
    }

    /// <summary>What the player has from the log: finished relevels, the best place for level 40 at D2 and the usual hours 35 to 44 at D2.</summary>
    internal sealed record Kept(int FinishedRelevels, string? Best, double? BestHours, double Usual35To44);

    internal static Task<Kept> What(TrackerService svc) => svc.Query(s =>
    {
        var model = new RouteModel(RouteModel.Cells(s.AskData().Places, []));
        var best = model.Best(40, 2);
        return new Kept(s.Journeys().Count(j => j.Done), best?.Place, best == null ? null : Math.Round(best.HoursPerLevel, 4),
            Math.Round(model.Usual(35, 44, 2).Hours, 4));
    });

    internal sealed class Game : IDisposable
    {
        public readonly string Dir = Path.Combine(Path.GetTempPath(), "pf-kept-" + Guid.NewGuid().ToString("N"));
        public string Logs => Path.Combine(Dir, "Logs");
        public string Live => Path.Combine(Logs, "eqlog_Venun_oggok.txt");
        public string Db => Path.Combine(Dir, "pathfinder.db");
        public Game() { Directory.CreateDirectory(Logs); }

        /// <summary>A service as the app makes one at start, on the files Logs and its subfolders hold now.</summary>
        public TrackerService Service(PathfinderStore store, IReadOnlyList<Expansion>? expansions = null) =>
            new(store, LogDiscovery.FindCharacters(Logs).Single(), new TrackerOptions { Expansions = expansions ?? [Expansions.All[0]] }, new FixedClock(Now));

        public void Dispose() { try { Directory.Delete(Dir, true); } catch (IOException) { } }
    }

    /// <summary>The log read once, then <paramref name="act"/> done to it with Pathfinder closed, then an update's read of the whole history.</summary>
    static async Task<(Kept Before, Kept After)> ReadActThenReread(Action<Game, List<string>, int> act, bool reread = true)
    {
        using var g = new Game();
        var (lines, third) = Played();
        File.WriteAllLines(g.Live, lines);
        using var store = new PathfinderStore(g.Db);
        Kept before;
        using (var first = g.Service(store))
        {
            await first.ImportHistoryAsync();
            first.Start();
            before = await What(first);
        }
        act(g, lines, third);
        using var next = g.Service(store);   // the app's next start, on the new version: the stored history first
        if (reread) await next.ImportHistoryAsync();      // then the read a release with reread: true asks for
        next.Start();
        return (before, await What(next));
    }

    /// <summary>The game's next log after the old one is gone: the player logs in, and a /who.</summary>
    internal static void FreshLog(Game g) =>
        File.WriteAllLines(g.Live, [L(Now.AddMinutes(-5), "[36 RNG/ENC/BST] Venun (Ogre) ZONE: The Lake of Ill Omen")]);

    internal static void AssertKept(Kept before, Kept after)
    {
        Assert.Equal(2, before.FinishedRelevels);   // the fixture reads as meant
        Assert.NotNull(before.Best);
        Assert.True(before.Usual35To44 > 0);
        Assert.Equal(before, after);
    }

    /// <summary>The control: with the log untouched, the update's read gives back what the first read had.</summary>
    [Fact]
    public async Task AReReadWithTheLogInPlaceKeepsEverything()
    {
        var (before, after) = await ReadActThenReread((_, _, _) => { });
        AssertKept(before, after);
    }

    /// <summary>The control for when the loss comes: a start that doesn't read the history again keeps what's stored, the log deleted or not.</summary>
    [Fact]
    public async Task AStartWithoutAReReadKeepsEverythingAfterTheLogIsDeleted()
    {
        var (before, after) = await ReadActThenReread((g, _, _) => { File.Delete(g.Live); FreshLog(g); }, reread: false);
        AssertKept(before, after);
    }

    [Fact]
    public async Task RelevelsBestAndUsualAreKeptAfterTheLogIsDeleted()
    {
        var (before, after) = await ReadActThenReread((g, _, _) => { File.Delete(g.Live); FreshLog(g); });
        AssertKept(before, after);
    }

    [Fact]
    public async Task RelevelsBestAndUsualAreKeptAfterTheLogIsTrimmed()
    {
        var (before, after) = await ReadActThenReread((g, lines, third) => File.WriteAllLines(g.Live, lines.Skip(third)));
        AssertKept(before, after);
    }

    [Fact]
    public async Task RelevelsBestAndUsualAreKeptAfterTheLogIsZipped()
    {
        var (before, after) = await ReadActThenReread((g, _, _) =>
        {
            using (var zip = ZipFile.Open(Path.Combine(g.Logs, "eqlog_Venun_oggok.zip"), ZipArchiveMode.Create))
                zip.CreateEntryFromFile(g.Live, "eqlog_Venun_oggok.txt");
            File.Delete(g.Live);
            FreshLog(g);
        });
        AssertKept(before, after);
    }

    [Fact]
    public async Task AChangedKunarkAnswerKeepsEverythingAfterTheLogIsDeleted()
    {
        using var g = new Game();
        File.WriteAllLines(g.Live, Played().Lines);
        using var store = new PathfinderStore(g.Db);
        Kept before;
        using (var first = g.Service(store)) { await first.ImportHistoryAsync(); first.Start(); before = await What(first); }
        File.Delete(g.Live); FreshLog(g);
        using var next = g.Service(store, Expansions.All);   // the player now says Kunark is bought
        Assert.True(next.NeedsRebuild);
        await next.ImportHistoryAsync();
        Assert.False(next.NeedsRebuild);
        next.Start();
        AssertKept(before, await What(next));
    }

    [Fact]
    public async Task AReadStoppedPartWayThenTheLogDeletedKeepsWhatIsStored()
    {
        using var g = new Game();
        File.WriteAllLines(g.Live, Played().Lines);
        using var store = new PathfinderStore(g.Db);
        using (var first = g.Service(store)) await first.ImportHistoryAsync();
        using var cts = new CancellationTokenSource();
        using (var second = g.Service(store))
            try { await second.ImportHistoryAsync(new Sync(_ => cts.Cancel()), cts.Token); } catch (OperationCanceledException) { }
        int stored;
        using (var probe = g.Service(store)) stored = await probe.Query(s => s.Journeys().Count(j => j.Done));
        File.Delete(g.Live); FreshLog(g);
        using var next = g.Service(store);
        await next.ImportHistoryAsync();
        next.Start();
        Assert.True(await next.Query(s => s.Journeys().Count(j => j.Done)) >= stored);
    }

    internal sealed class Sync(Action<double> on) : IProgress<double> { public void Report(double v) => on(v); }

    static async Task<TrackerService> OlderReader(Game g, PathfinderStore store)
    {
        using (var first = g.Service(store)) await first.ImportHistoryAsync();
        var key = LogDiscovery.FindCharacters(g.Logs).Single().Key;
        var old = store.LoadCheckpoint(key)!;
        old.State.Version = 5;
        store.Commit(key, new PathfinderStore.Batch(), old);
        return g.Service(store);
    }

    [Fact]
    public async Task AnOlderReadersHistoryIsKeptAfterTheLogIsDeleted()
    {
        using var g = new Game();
        File.WriteAllLines(g.Live, Played().Lines);
        using var store = new PathfinderStore(g.Db);
        using var next = await OlderReader(g, store);
        File.Delete(g.Live); FreshLog(g);
        using var again = g.Service(store);
        Assert.True(again.NeedsRebuild);
        await again.ImportHistoryAsync();
        Assert.False(again.NeedsRebuild);
        Assert.Equal(5, again.KeptFrom);
        Assert.Equal(5, again.SharePayload("1.0.0", new byte[16]).Engine);
    }

    [Fact]
    public async Task AnOlderCheckpointWithNoLogLeftSeedsTheTrioOnNeverSure()
    {
        using var g = new Game();
        File.WriteAllLines(g.Live, Played().Lines);
        using var store = new PathfinderStore(g.Db);
        using (var first = g.Service(store)) await first.ImportHistoryAsync();
        var key = LogDiscovery.FindCharacters(g.Logs).Single().Key;
        var old = store.LoadCheckpoint(key)!;
        old.State.Version = 29; old.State.Level = 30; old.State.LevelPositionKnown = true; old.State.KillPercentInLevel = 40;
        old.State.Classes = ["Warrior", "Cleric", "Wizard"];
        old.State.ClassXp.Clear(); old.State.Segment = null;
        store.Commit(key, new PathfinderStore.Batch(), old);
        File.Delete(g.Live); FreshLog(g);
        using (var again = g.Service(store)) await again.ImportHistoryAsync();
        var xp = store.LoadCheckpoint(key)!.State.ClassXp;
        Assert.Equal(["CLR", "WAR", "WIZ"], xp.Keys.Order().ToArray());
        Assert.All(xp.Values, c => { Assert.Equal(30, c.Level); Assert.Equal(40, c.Percent); Assert.False(c.Sure); });
    }

    [Fact]
    public async Task AReReadWithEveryLogInPlaceReadsThemAgain()
    {
        using var g = new Game();
        File.WriteAllLines(g.Live, Played().Lines);
        using var store = new PathfinderStore(g.Db);
        using var next = await OlderReader(g, store);
        Assert.True(next.NeedsRebuild);
        await next.ImportHistoryAsync();
        Assert.False(next.NeedsRebuild);
        Assert.Null(next.KeptFrom);
        Assert.Equal(EngineState.CurrentVersion, next.SharePayload("1.0.0", new byte[16]).Engine);
    }

    [Fact]
    public async Task RelevelsBestAndUsualAreKeptAfterAMiddleLogIsDeleted()
    {
        using var g = new Game();
        var (lines, third) = Played();
        var old = Directory.CreateDirectory(Path.Combine(g.Logs, "old")).FullName;
        File.WriteAllLines(Path.Combine(old, "eqlog_Venun_oggok_1.txt"), lines.Take(third / 2));
        File.WriteAllLines(Path.Combine(old, "eqlog_Venun_oggok_2.txt"), lines.Skip(third / 2).Take(third - third / 2));
        File.WriteAllLines(g.Live, lines.Skip(third));
        using var store = new PathfinderStore(g.Db);
        Kept before;
        using (var first = g.Service(store)) { await first.ImportHistoryAsync(); first.Start(); before = await What(first); }
        File.Delete(Path.Combine(old, "eqlog_Venun_oggok_2.txt"));
        using var next = g.Service(store);
        await next.ImportHistoryAsync();
        next.Start();
        AssertKept(before, await What(next));
    }

    /// <summary>Decision 4 (rows stored, no usable checkpoint, the logs no longer cover them): the read adds only what
    /// comes after the stored rows. An older log wholly before them moves nothing, so the next log is still skipped up
    /// to the stored rows and nothing is counted twice (the architect's review, 12-02).</summary>
    [Fact]
    public async Task ARereadWithNoCheckpointAfterAMiddleLogIsDeletedCountsNothingTwice()
    {
        using var g = new Game();
        var (lines, third) = Played();
        var old = Directory.CreateDirectory(Path.Combine(g.Logs, "old")).FullName;
        File.WriteAllLines(Path.Combine(old, "eqlog_Venun_oggok_1.txt"), lines.Take(third / 2));
        File.WriteAllLines(Path.Combine(old, "eqlog_Venun_oggok_2.txt"), lines.Skip(third / 2).Take(third - third / 2));
        File.WriteAllLines(g.Live, lines.Skip(third));
        using var store = new PathfinderStore(g.Db);
        using (var first = g.Service(store)) await first.ImportHistoryAsync();
        var key = LogDiscovery.FindCharacters(g.Logs).Single().Key;
        int kills = store.KillsSince(key, DateTime.MinValue).Count;
        store.Commit(key, new PathfinderStore.Batch(), new Checkpoint());   // the checkpoint gone, as after a stopped read
        File.Delete(Path.Combine(old, "eqlog_Venun_oggok_2.txt"));
        using var next = g.Service(store);
        await next.ImportHistoryAsync();
        Assert.True(kills > 0);
        Assert.Equal(kills, store.KillsSince(key, DateTime.MinValue).Count);
    }

    [Fact]
    public async Task RelevelsBestAndUsualAreKeptAfterTheLogIsTrimmedInsideACrawl()
    {
        var (before, after) = await ReadActThenReread((g, lines, third) => File.WriteAllLines(g.Live, lines.Skip(third + 10)));
        AssertKept(before, after);
    }

    [Fact]
    public void LogCoverageGapsAreBeforeBetweenAndAfterTheMergedSpans()
    {
        using var g = new Game();
        string F(string n, params (int From, int To)[] at) { var p = Path.Combine(g.Dir, n); File.WriteAllLines(p, at.SelectMany(a => new[] { L(T0.AddHours(a.From), "x"), L(T0.AddHours(a.To), "y") })); return p; }
        var a = F("a.txt", (0, 3)); var b = F("b.txt", (2, 5)); var c = F("c.txt", (8, 9));
        var empty = Path.Combine(g.Dir, "e.txt"); File.WriteAllText(empty, "");
        Assert.Equal(T0.AddHours(9), LogReader.LastTime(c));
        Assert.Null(LogReader.LastTime(empty));
        Assert.Equal([(null, T0), (T0.AddHours(5), T0.AddHours(8)), (T0.AddHours(9), null)],
            LogCoverage.Gaps([a, b, c, empty, Path.Combine(g.Dir, "gone.txt")]).Select(x => (x.After, x.Before)).ToArray());
        Assert.Equal([(null, null)], LogCoverage.Gaps([]).Select(x => (x.After, x.Before)).ToArray());
    }
}
