using System.Globalization;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Parsing;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// The game writes dbg.txt in chunks, minutes behind the loadout files, so a swap row was stamped with the swap before it:
/// two rows at one time, the second the next swap (docs/specs/swap-pair-misread.md). The rows here keep the pattern of a
/// real loadout_events table (11-29 and 11-30) with made-up times and the stand-in's name.
/// </summary>
public class SwapPairTests
{
    private static readonly DateTime D1 = new(2026, 11, 29), D2 = new(2026, 11, 30);
    private static DateTime At(DateTime day, string hms) => day + TimeSpan.Parse(hms, CultureInfo.InvariantCulture);
    private static string L(DateTime day, string hms, string body) =>
        $"[{At(day, hms).ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {body}";
    private static string Ding(DateTime day, string hms, int level) => L(day, hms, $"You have gained a level! Welcome to level {level}!");
    private static string Who(DateTime day, string hms, string who) => L(day, hms, $"{who} ZONE: New Sebilis Expedition");
    private static LoadoutSwapped Swap(DateTime day, string hms, int slot) => new(At(day, hms), slot);

    /// <summary>A re-read, as the app does it: every stored row queued in id order, then the log.</summary>
    private static (PathfinderEngine e, TrackerTests.Sink s) Reread(LoadoutSwapped[] rows, IEnumerable<string> lines)
    {
        var sink = new TrackerTests.Sink();
        var e = new PathfinderEngine("Standin", new TrackerOptions(), sink);
        long id = 0;
        foreach (var r in rows) e.Queue(++id, r);
        foreach (var l in lines) e.ProcessLine(l);
        e.Flush();
        return (e, sink);
    }

    private static string? Mem(PathfinderEngine e, int slot) =>
        e.State.Slots.TryGetValue(slot, out var m) && m.Classes is { Count: > 0 } c ? string.Join("/", c) : null;

    // ------------------------------------------------------------------ 11-30: [3,2] at the login, then the chain to [6,5]

    /// <summary>
    /// Slot 3 (CLR/SHD/WIZ) played 37 to 50 after a login. Truth: swap to 2 at 16:30, to 1 at 16:35, to 2 at 16:36, to 6 at
    /// 17:20. The rows say 2 at the login, 1 at 16:30, 2 at 16:35, 6 at 16:36, then a restart's 6 at 17:20 and 5 at 17:20.
    /// </summary>
    private static (PathfinderEngine e, TrackerTests.Sink s) Login()
    {
        LoadoutSwapped[] rows =
        [
            Swap(D1, "22:00:00", 3),
            Swap(D2, "12:00:00", 3), Swap(D2, "12:00:00", 2),
            Swap(D2, "16:30:00", 1), Swap(D2, "16:35:00", 2), Swap(D2, "16:36:00", 6),
            Swap(D2, "17:20:00", 6), Swap(D2, "17:20:00", 5),
        ];
        var lines = new List<string>
        {
            L(D1, "21:59:45", "Welcome to EverQuest Legends!"),
            Who(D1, "22:00:10", "[36 CLR/SHD/WIZ] Standin (Erudite)"),
            Ding(D1, "23:30:00", 37),
            L(D2, "12:00:15", "Welcome to EverQuest Legends!"),
        };
        for (int lv = 38; lv <= 50; lv++) lines.Add(Ding(D2, At(D2, "12:20:00").AddMinutes(20 * (lv - 38)).ToString("HH:mm:ss"), lv));
        lines.AddRange(
        [
            Who(D2, "16:30:20", "[50 SHD/SHM/WIZ] Standin (Iksar)"),
            Who(D2, "16:35:05", "[50 PAL/MNK/SHM] Standin (Froglok)"),
            Who(D2, "16:45:00", "[50 SHD/SHM/WIZ] Standin (Iksar)"),
            Who(D2, "17:20:30", "[50 WAR/DRU/BRD] Standin (Ogre)"),
        ]);
        return Reread(rows, lines);
    }

    [Fact]
    public void TheDingsAfterALoginAreTheTrioPlayedWhenASecondRowSharesTheLoginTime()
    {
        var (_, s) = Login();
        var dings = s.Levels.Where(l => l.Kind == "ding" && l.Time.Date == D2).ToList();
        Assert.Equal(13, dings.Count);
        Assert.All(dings, d => Assert.Equal("CLR/SHD/WIZ", d.Detail));
    }

    [Fact]
    public void TheRosterSeesTheTrioPlayedReachTheCapAtItsDing()
    {
        var (e, _) = Login();
        var capped = At(D2, "16:20:00");
        foreach (var c in new[] { "CLR", "SHD", "WIZ" })
        {
            var i = e.State.Roster.Classes[c];
            Assert.Equal(((int?)50, (DateTime?)capped), (i.Level, i.ReachedCap));
        }
    }

    [Fact]
    public void EachWhoAfterTheChainNamesTheSlotActuallyOn()
    {
        var (e, _) = Login();
        Assert.Equal(("PAL/MNK/SHM", "SHD/SHM/WIZ", "CLR/SHD/WIZ", "WAR/DRU/BRD"), (Mem(e, 1), Mem(e, 2), Mem(e, 3), Mem(e, 6)));
        Assert.Null(Mem(e, 5));   // the last row of the pair is a later swap with no row after it to time it
        Assert.Equal(6, e.State.Loadout?.Slot);
    }

    // ------------------------------------------------------------------ 11-29: [4,3] at an app restart

    /// <summary>
    /// Slot 4 (RNG/ENC/BST) played 44 to 50 after a restart. Truth: swap to 3 at 21:00, to 2 at 21:05, to 3 at 21:10. The
    /// rows say 4 and 3 at the restart, 2 at 21:00, 3 at 21:05, and a restart's 3 at 21:10.
    /// </summary>
    private static (PathfinderEngine e, TrackerTests.Sink s) Restart()
    {
        LoadoutSwapped[] rows =
        [
            Swap(D1, "15:00:00", 4),
            Swap(D1, "18:00:00", 4), Swap(D1, "18:00:00", 3),
            Swap(D1, "21:00:00", 2), Swap(D1, "21:05:00", 3), Swap(D1, "21:10:00", 3),
        ];
        var lines = new List<string>
        {
            L(D1, "14:59:45", "Welcome to EverQuest Legends!"),
            Who(D1, "15:00:10", "[44 RNG/ENC/BST] Standin (Werewolf)"),
            L(D1, "18:00:15", "Welcome to EverQuest Legends!"),
        };
        for (int lv = 45; lv <= 50; lv++) lines.Add(Ding(D1, At(D1, "18:15:00").AddMinutes(30 * (lv - 45)).ToString("HH:mm:ss"), lv));
        lines.AddRange(
        [
            Who(D1, "21:06:00", "[1 SHD/SHM/WIZ] Standin (Iksar)"),
            Who(D1, "21:10:10", "[1 CLR/SHD/WIZ] Standin (Erudite)"),
        ]);
        return Reread(rows, lines);
    }

    [Fact]
    public void TheDingsAfterARestartAreTheSlotOnsWhenTheNextSwapSharesItsTime()
    {
        var (e, s) = Restart();
        var dings = s.Levels.Where(l => l.Kind == "ding").ToList();
        Assert.Equal(6, dings.Count);
        Assert.All(dings, d => Assert.Equal("RNG/ENC/BST", d.Detail));
        Assert.Equal(At(D1, "20:45:00"), e.State.Roster.Classes["RNG"].ReachedCap);
    }

    [Fact]
    public void AWhoAfterARestartChainNamesTheSlotActuallyOn()
    {
        var (e, _) = Restart();
        Assert.Equal(("SHD/SHM/WIZ", "CLR/SHD/WIZ", "RNG/ENC/BST"), (Mem(e, 2), Mem(e, 3), Mem(e, 4)));
    }

    // ------------------------------------------------------------------ the watch, from now on

    [Fact]
    public void ASwapRowIsNeverStampedWithTheSwapBeforeItWhenDbgIsBehind()
    {
        // dbg.txt as flushed so far: a login, then a swap at 16:30. The swap at 16:35 that wrote the slot file isn't in it yet.
        string[] lines =
        [
            "[Mon Nov 30 12:00:00 2026]00000:Starting EverQuest (Built Nov 17 2026 09:39:03)",
            "[Mon Nov 30 12:00:10 2026]00039:WorldRPServer message: server name oggok",
            "[Mon Nov 30 12:00:30 2026]00321:Received MSG_EQ_ADDPLAYER, Player = Standin, zone = Kedge Keep",
            "[Mon Nov 30 16:29:50 2026]04064:Resetting UI.",
            "[Mon Nov 30 16:30:00 2026]04078:Received MSG_EQ_ADDPLAYER, Player = Standin, zone = Kedge Keep",
        ];
        var path = Path.Combine(Path.GetTempPath(), $"dbg-{Guid.NewGuid():N}.txt");
        try
        {
            File.WriteAllLines(path, lines);
            var session = new ClientDebugLog(path).Read()!;
            var watch = new LoadoutWatch(Path.GetTempPath(), Path.GetTempPath(), "Standin", "oggok");
            var written = At(D2, "16:35:01");
            Assert.InRange(watch.SwapTime(session, written), written.AddSeconds(-30), written);
        }
        finally { File.Delete(path); }
    }

    // ------------------------------------------------------------------ the architect's decisions 2, 4 and 5

    private static ClientSession Dbg(params string[] lines)
    {
        var path = Path.Combine(Path.GetTempPath(), $"dbg-{Guid.NewGuid():N}.txt");
        try { File.WriteAllLines(path, lines); return new ClientDebugLog(path).Read()!; }
        finally { File.Delete(path); }
    }

    private static readonly string[] Run =
    [
        "[Mon Nov 30 12:00:00 2026]00000:Starting EverQuest (Built Nov 17 2026 09:39:03)",
        "[Mon Nov 30 12:00:10 2026]00039:WorldRPServer message: server name oggok",
        "[Mon Nov 30 12:00:30 2026]00321:Received MSG_EQ_ADDPLAYER, Player = Standin, zone = Kedge Keep",
        "[Mon Nov 30 16:29:50 2026]04064:Resetting UI.",
        "[Mon Nov 30 16:30:00 2026]04078:Received MSG_EQ_ADDPLAYER, Player = Standin, zone = Kedge Keep",
    ];

    [Fact]
    public void ASwapDbgShowsNearTheFilesWriteIsThisSwapAndMarkedDbg()
    {
        var watch = new LoadoutWatch(Path.GetTempPath(), Path.GetTempPath(), "Standin", "oggok");
        Assert.Equal((At(D2, "16:30:00"), "dbg"), watch.SwapStamp(Dbg(Run), At(D2, "16:30:02")));   // the arrival line before the file
        Assert.Equal((At(D2, "16:30:00"), "dbg"), watch.SwapStamp(Dbg([.. Run, "[Mon Nov 30 17:00:00 2026]00001:x"]), At(D2, "16:29:58")));   // and after it
    }

    [Fact]
    public void WhenDbgReachesPastTheWriteWithNoSwapNearItIsTheLastSwapBeforeIt()
    {
        var watch = new LoadoutWatch(Path.GetTempPath(), Path.GetTempPath(), "Standin", "oggok");
        string[] later = [.. Run, "[Mon Nov 30 17:00:00 2026]00001:Waiting to connect to zone"];
        Assert.Equal((At(D2, "16:30:00"), "dbg"), watch.SwapStamp(Dbg(later), At(D2, "16:45:00")));
    }

    [Fact]
    public void WhenDbgEndsBeforeTheWriteTheSlotsOwnWriteIsTheTimeAndMarkedFile()
    {
        var watch = new LoadoutWatch(Path.GetTempPath(), Path.GetTempPath(), "Standin", "oggok");
        Assert.Equal((At(D2, "16:34:55"), "file"), watch.SwapStamp(Dbg(Run), At(D2, "16:35:01"), At(D2, "16:34:55")));
    }

    [Fact]
    public void ARowTheWatchMarkedIsTakenAtItsOwnTimeAndNeverRetimed()
    {
        // Two marked rows at one second are two swaps (the second the later one): only a row with no mark can be one swap early.
        LoadoutSwapped[] rows = [new(At(D2, "10:00:00"), 1, "dbg"), new(At(D2, "10:00:00"), 2, "dbg"), new(At(D2, "12:00:00"), 3, "dbg")];
        var (e, _) = Reread(rows, [Who(D2, "10:30:00", "[20 PAL/MNK/SHM] Standin (Froglok)")]);
        Assert.Equal("PAL/MNK/SHM", Mem(e, 2));
        Assert.Null(Mem(e, 1));
    }

    [Fact]
    public void AStaleRowWaitingAtTheEndOfARunIsTakenAtTheLastLineBeforeTheNextLogin()
    {
        // Slot 2's row (stale: one swap early) has no row after it in its own run. The next run's login row isn't its time.
        LoadoutSwapped[] rows = [Swap(D1, "10:00:00", 1), Swap(D1, "10:00:00", 2), Swap(D2, "09:00:00", 3)];
        var (e, _) = Reread(rows,
        [
            L(D1, "09:59:45", "Welcome to EverQuest Legends!"),
            Who(D1, "10:00:30", "[20 PAL/MNK/SHM] Standin (Froglok)"),
            Who(D1, "11:00:00", "[20 SHD/SHM/WIZ] Standin (Iksar)"),
            Ding(D1, "11:30:00", 21),
            L(D2, "08:59:45", "Welcome to EverQuest Legends!"),
            Who(D2, "09:00:30", "[20 CLR/SHD/WIZ] Standin (Erudite)"),
        ]);
        Assert.Equal(("SHD/SHM/WIZ", null, "CLR/SHD/WIZ"), (Mem(e, 1), Mem(e, 2), Mem(e, 3)));
    }

    [Fact]
    public void AReLoginInsideOneRunDoesNotCutAStaleRowTheNextMarkedRowTimes()
    {
        // Slot 2's stale row (10:00) is timed by the marked row for slot 2 (12:00). A login line at 11:00 is a re-login in
        // the same run (the next row isn't in its window), so slot 2 isn't on before 12:00.
        LoadoutSwapped[] rows = [Swap(D1, "10:00:00", 1), Swap(D1, "10:00:00", 2), new(At(D1, "12:00:00"), 2, "dbg")];
        var (e, _) = Reread(rows,
        [
            L(D1, "09:59:45", "Welcome to EverQuest Legends!"),
            Who(D1, "10:00:30", "[20 PAL/MNK/SHM] Standin (Froglok)"),
            L(D1, "11:00:00", "Welcome to EverQuest Legends!"),
            Who(D1, "11:30:00", "[20 SHD/SHM/WIZ] Standin (Iksar)"),
            Who(D1, "12:30:00", "[20 CLR/SHD/WIZ] Standin (Erudite)"),
        ]);
        Assert.Equal(("SHD/SHM/WIZ", "CLR/SHD/WIZ"), (Mem(e, 1), Mem(e, 2)));
    }

    [Fact]
    public void ARowQueuedTwiceIsOneRow()
    {
        var e = new PathfinderEngine("Standin", new TrackerOptions(), new TrackerTests.Sink());
        e.Queue(1, Swap(D2, "10:00:00", 1));
        e.Queue(2, Swap(D2, "10:00:00", 2));
        e.Queue(2, Swap(D2, "10:00:00", 2));
        Assert.Equal(2, e.Waiting);
    }

    [Fact]
    public void AClassChangeAppliedWhileASwapRowWaitsDoesNotMoveTheCursorPastIt()
    {
        var e = new PathfinderEngine("Standin", new TrackerOptions(), new TrackerTests.Sink());
        e.Queue(1, Swap(D2, "10:00:00", 1));
        e.Queue(2, Swap(D2, "10:00:00", 2));   // stale, and no swap row after it
        e.Queue(3, new LoadoutClassesChanged(At(D2, "10:05:00")));
        e.ProcessLine(Who(D2, "10:30:00", "[20 PAL/MNK/SHM] Standin (Froglok)"));
        e.Flush();
        Assert.Equal(1, e.State.LoadoutRow);
    }
}
