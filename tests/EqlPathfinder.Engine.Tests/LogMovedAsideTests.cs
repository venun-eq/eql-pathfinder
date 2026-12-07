using System.Globalization;
using EqlPathfinder.Engine.Combat;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Another app (the Community Edition's "Summarize and archive log") moves the game's log into Logs\companion-archive,
/// and the game starts a fresh log at the same path (docs/specs/log-moved-aside.md). Each ding is a line the player
/// played: every one is stored once, whichever file it was written to.
/// The archived file keeps the game's own name here: what the Community Edition really names it is not known yet.
/// </summary>
public class LogMovedAsideTests
{
    static readonly DateTime T0 = FixedClock.Day.AddDays(-1);
    static string L(DateTime t, string body) => $"[{t.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {body}";
    static string Who(int min) => L(T0.AddMinutes(min), "[20 PAL/MNK/SHM] Venun (Ogre) ZONE: Nagafen's Lair");
    static string Ding(int min, int level) => L(T0.AddMinutes(min), $"You have gained a level! Welcome to level {level}!");

    sealed class Game : IDisposable
    {
        public readonly string Dir = Path.Combine(Path.GetTempPath(), "pf-moved-" + Guid.NewGuid().ToString("N"));
        public string Logs => Path.Combine(Dir, "Logs");
        public string Live => Path.Combine(Logs, "eqlog_Venun_oggok.txt");
        public string Archive => Path.Combine(Logs, "companion-archive");
        public string Db => Path.Combine(Dir, "pathfinder.db");
        public Game() { Directory.CreateDirectory(Archive); }

        /// <summary>The Community Edition's move: the log goes into companion-archive, the game starts a fresh one.</summary>
        public void MoveAside(params string[] fresh)
        {
            File.Move(Live, Path.Combine(Archive, Path.GetFileName(Live)));
            File.WriteAllLines(Live, fresh);
        }

        public TrackerService Service(PathfinderStore store) =>
            new(store, LogDiscovery.FindCharacters(Logs).Single(), new TrackerOptions(), new FixedClock(FixedClock.Day));

        public void Dispose() { try { Directory.Delete(Dir, true); } catch (IOException) { } }
    }

    /// <summary>The app's next start, as TryResume makes it: one full step of the live loop, then closed.</summary>
    static async Task Resume(Game g, PathfinderStore store)
    {
        using var svc = g.Service(store);
        svc.Start();
        await svc.Query(_ => 0);   // a query runs at the start of a step: the second waits for a whole step
        await svc.Query(_ => 0);
    }

    static int[] Dings(PathfinderStore store) => [.. store.DingsPast(0).Select(d => d.Level ?? 0)];

    [Fact]
    public async Task PlayWrittenBeforeTheLogWasMovedAsideIsStillRead()
    {
        using var g = new Game();
        File.WriteAllLines(g.Live, [Who(0), Ding(1, 21)]);
        using var store = new PathfinderStore(g.Db);
        using (var first = g.Service(store)) await first.ImportHistoryAsync();

        // Played with Pathfinder closed, then the log was moved aside and the game went on in a fresh one.
        File.AppendAllLines(g.Live, [Ding(2, 22)]);
        g.MoveAside(Ding(3, 23));
        await Resume(g, store);

        Assert.Equal([21, 22, 23], Dings(store));
    }

    [Fact]
    public async Task AFreshLogLongerThanTheOldOffsetIsReadFromItsStart()
    {
        using var g = new Game();
        File.WriteAllLines(g.Live, [Who(0), Ding(1, 21)]);
        using var store = new PathfinderStore(g.Db);
        using (var first = g.Service(store)) await first.ImportHistoryAsync();

        // Pathfinder stayed closed while the fresh log grew past where it had read the old one up to.
        g.MoveAside(Who(10), Ding(11, 22), Ding(12, 23), Ding(13, 24));
        await Resume(g, store);

        Assert.Equal([21, 22, 23, 24], Dings(store));
    }

    [Fact]
    public async Task AReadOfTheWholeHistoryTakesTheMovedLogsInOrderOnce()
    {
        // A new install, a release with reread: true, or a changed Kunark answer: all read every file FindCharacters gives.
        using var g = new Game();
        File.WriteAllLines(Path.Combine(g.Archive, "eqlog_Venun_oggok.txt"), [Who(0), Ding(1, 21), Ding(2, 22)]);
        File.WriteAllLines(g.Live, [Ding(2, 22), Ding(3, 23)]);   // the fresh log repeats the archive's last line
        using var store = new PathfinderStore(g.Db);
        using (var svc = g.Service(store)) await svc.ImportHistoryAsync();

        Assert.Equal([21, 22, 23], Dings(store));
    }

    [Fact]
    public async Task APlayLogWithUnderscoresInItsNameIsReadAndAFileThatIsNotTextIsNot()
    {
        using var g = new Game();
        File.WriteAllLines(g.Live, [Ding(2, 22)]);
        File.WriteAllLines(Path.Combine(g.Archive, "eqlog_Venun_oggok_2026-11-30.txt"), [Who(0), Ding(1, 21)]);
        File.WriteAllBytes(Path.Combine(g.Archive, "eqlog_Venun_oggok.txt.zip"), [0x50, 0x4B, 3, 4, 0, 0, 0xFF, 0xFE]);

        var logs = LogDiscovery.FindCharacters(g.Logs).Single();
        Assert.Equal(["eqlog_Venun_oggok_2026-11-30.txt", "eqlog_Venun_oggok.txt"], logs.Files.Select(Path.GetFileName));

        using var store = new PathfinderStore(g.Db);
        using (var svc = g.Service(store)) await svc.ImportHistoryAsync();
        Assert.Equal([21, 22], Dings(store));
    }

    [Fact]
    public async Task ALogMovedAwayWhileTheGameWasClosedIsReadAndTheNextLogStartsFromItsTop()
    {
        using var g = new Game();
        File.WriteAllLines(g.Live, [Who(0), Ding(1, 21)]);
        using var store = new PathfinderStore(g.Db);
        using (var first = g.Service(store)) await first.ImportHistoryAsync();

        File.AppendAllLines(g.Live, [Ding(2, 22)]);
        File.Move(g.Live, Path.Combine(g.Archive, Path.GetFileName(g.Live)));   // no log at the live path at the next start
        await Resume(g, store);
        Assert.Equal([21, 22], Dings(store));

        File.WriteAllLines(g.Live, [Who(10), Ding(11, 23)]);   // the game's next log, read from its top
        await Resume(g, store);
        Assert.Equal([21, 22, 23], Dings(store));
    }

    [Fact]
    public async Task ACopyOfTheWholeLogsFolderInASubfolderChangesNothing()
    {
        using var g = new Game();
        File.WriteAllLines(g.Live, [Who(0), Ding(1, 21), Ding(2, 22)]);
        var backup = Path.Combine(g.Logs, "backup");
        Directory.CreateDirectory(backup);
        File.Copy(g.Live, Path.Combine(backup, Path.GetFileName(g.Live)));
        File.Copy(g.Live, Path.Combine(g.Archive, "eqlog_Venun_oggok.txt.bak"));

        var logs = LogDiscovery.FindCharacters(g.Logs).Single();
        Assert.Equal([g.Live], logs.Files);

        using var store = new PathfinderStore(g.Db);
        using (var svc = g.Service(store)) await svc.ImportHistoryAsync();
        Assert.Equal([21, 22], Dings(store));
    }

    [Fact]
    public async Task TheFightMeterReadsAFightFromBeforeTheMoveOnce()
    {
        using var g = new Game();
        var clock = new FixedClock(FixedClock.Day);
        var now = clock.Now;
        string S(int secs) => now.AddSeconds(secs - 100).ToString("'['ddd MMM dd HH:mm:ss yyyy'] '", CultureInfo.InvariantCulture);
        string[] Fight(int at, string mob) => [S(at) + $"You crush {mob} for 50 points of damage.", S(at + 1) + $"You have slain {mob}!"];
        File.WriteAllLines(g.Live, [S(0) + "You have entered Befallen 4 (Refined).", .. Fight(1, "a zombie")]);
        var db = Path.Combine(g.Dir, "fights.db");
        try
        {
            using (var first = new FightMeterService(LogDiscovery.FindCharacters(g.Logs).Single(), db, clock))
            {
                first.Start();
                await WaitFor(() => first.Frame is { ImportPercent: null, Fights.Count: 1 });
            }
            // Played with the meter closed, then the log was moved aside and the game went on in a fresh one.
            File.AppendAllLines(g.Live, Fight(10, "a rat"));
            g.MoveAside([S(20) + "You have entered Befallen 4 (Refined).", .. Fight(21, "a bat")]);
            using var meter = new FightMeterService(LogDiscovery.FindCharacters(g.Logs).Single(), db, clock);
            Assert.False(meter.NeedsImport);
            meter.Start();
            await WaitFor(() => meter.Store.Count("Venun_oggok") >= 3);
            await Task.Delay(1000);   // a second step: nothing is read twice
            Assert.Equal(3, meter.Store.Count("Venun_oggok"));
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); }
    }

    static async Task WaitFor(Func<bool> ok)
    {
        for (int i = 0; i < 100 && !ok(); i++) await Task.Delay(100);
        Assert.True(ok(), "the meter didn't get there in 10 seconds");
    }
}
