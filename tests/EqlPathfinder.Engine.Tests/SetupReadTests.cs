using System.Globalization;
using System.Text.RegularExpressions;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;
using Microsoft.Data.Sqlite;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Setup never leaves a player stuck on Ready (docs/specs/welcome-stuck-on-ready.md): how a read that stops is told
/// apart, what the Ready step is told in each case, when a read counts as stuck, and what a report may carry.
/// The logs here are made up (Grimsby on erudin); the locks are real, taken the way another program takes them.
/// </summary>
public class SetupReadTests
{
    private static readonly DateTime Start = new(2026, 11, 14, 12, 0, 0);

    private static string Line(int second, string text) =>
        $"[{Start.AddSeconds(second).ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {text}";

    private static string[] Lines(int count) =>
        [Line(0, "Welcome to EverQuest!"), .. Enumerable.Range(1, count).Select(i => Line(i, "You have entered Plane of Fear."))];

    /// <summary>A character with two log files (the older one bigger) in a folder of its own, and its store.</summary>
    private static async Task With(Func<string, string, TrackerService, Task> body)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-setup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var old = Path.Combine(dir, "eqlog_Grimsby_erudin_2026-11-01.txt");
        var live = Path.Combine(dir, "eqlog_Grimsby_erudin.txt");
        File.WriteAllLines(old, Lines(400));
        File.WriteAllLines(live, Lines(100));
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using var svc = new TrackerService(store, new CharacterLogs("Grimsby", "erudin", live, [old, live]), new TrackerOptions(), new FixedClock(Start.AddHours(1)));
            await body(old, live, svc);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    private static Task<object> Summary(TrackerService svc) => svc.Query(s => (object)s.RosterCounts());

    private sealed class Reports : IProgress<double>
    {
        public readonly List<double> Seen = [];
        public void Report(double value) { lock (Seen) Seen.Add(value); }
    }

    // ------------------------------------------------------------------ how a stop is told apart

    [Fact]
    public async Task ALogAnotherProgramHoldsStopsTheReadAsInUseWithTryAgainAndHowFarItGot()
    {
        await With(async (_, live, svc) =>
        {
            SetupOutcome stopped;
            using (new FileStream(live, FileMode.Open, FileAccess.ReadWrite, FileShare.None))   // a backup or a scan holding it
                stopped = await SetupRead.RunAsync(svc, Summary);
            Assert.False(stopped.Read);
            Assert.Equal(SetupCause.LogInUse, stopped.Cause);
            Assert.True(stopped.CanRetry);
            Assert.InRange(stopped.Percent, 1, 99);   // the older file was read: "stopped at n%"
            Assert.False(string.IsNullOrWhiteSpace(stopped.Error));
        });
    }

    [Fact]
    public async Task TryAgainOnceTheLogIsFreeReadsFromZeroAndFinishes()
    {
        await With(async (_, live, svc) =>
        {
            using (new FileStream(live, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.False((await SetupRead.RunAsync(svc, Summary)).Read);
            var again = new Reports();
            var done = await SetupRead.RunAsync(svc, Summary, again);
            Assert.True(done.Read);
            Assert.False(done.SummaryFailed);
            Assert.Equal(100, done.Percent);
            Assert.NotNull(done.Summary);
            Assert.Equal(0, again.Seen.First());   // the bar starts again from 0%
        });
    }

    [Fact]
    public async Task AnErrorNobodyExpectedStopsTheReadWithItsMessageAndNoTryAgain()
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-setup-" + Guid.NewGuid().ToString("N"));
        var notAFile = Directory.CreateDirectory(Path.Combine(dir, "eqlog_Grimsby_erudin.txt")).FullName;   // reading it is refused
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using var svc = new TrackerService(store, new CharacterLogs("Grimsby", "erudin", notAFile, [notAFile]), new TrackerOptions(), new FixedClock(Start.AddHours(1)));
            var stopped = await SetupRead.RunAsync(svc, Summary);
            Assert.False(stopped.Read);
            Assert.Equal(SetupCause.Unknown, stopped.Cause);
            Assert.False(stopped.CanRetry);
            Assert.False(string.IsNullOrWhiteSpace(stopped.Error));
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    [Fact]
    public async Task ASummaryThatFailsAfterTheReadStillLetsThePlayerStart()
    {
        await With(async (_, _, svc) =>
        {
            var done = await SetupRead.RunAsync(svc, _ => throw new InvalidOperationException("the roster query broke"));
            Assert.True(done.Read);   // the history is there: "You're ready", Start tracking enabled
            Assert.True(done.SummaryFailed);
            Assert.Contains("the roster query broke", done.Error);
        });
    }

    /// <summary>Errors as Windows and SQLite raise them, by their codes and not their words (a German Windows words them in German).</summary>
    public static TheoryData<string, Exception, SetupCause> Causes => new()
    {
        { "sharing violation", new IOException("in use", unchecked((int)0x80070020)), SetupCause.LogInUse },
        { "lock violation", new IOException("locked", unchecked((int)0x80070021)), SetupCause.LogInUse },
        { "wrapped, as a task's fault is", new AggregateException(new IOException("in use", unchecked((int)0x80070020))), SetupCause.LogInUse },
        { "database busy", new SqliteException("database is locked", 5), SetupCause.DatabaseInUse },
        { "database table locked", new SqliteException("database table is locked", 6), SetupCause.DatabaseInUse },
        { "disk full", new IOException("full", unchecked((int)0x80070070)), SetupCause.DiskFull },
        { "handle disk full", new IOException("full", unchecked((int)0x80070027)), SetupCause.DiskFull },
        { "database full", new SqliteException("database or disk is full", 13), SetupCause.DiskFull },
        { "file not found", new FileNotFoundException("gone"), SetupCause.Unknown },
        { "access denied", new UnauthorizedAccessException("denied"), SetupCause.Unknown },
        { "database corrupt", new SqliteException("malformed", 11), SetupCause.Unknown },
        { "a bug", new InvalidOperationException("Sequence contains no elements"), SetupCause.Unknown },
    };

    [Theory]
    [MemberData(nameof(Causes))]
    public void OnlyTheCausesAPlayerCanFixAreToldApart(string what, Exception ex, SetupCause cause) =>
        Assert.True(SetupRead.Classify(ex) == cause, $"{what}: {SetupRead.Classify(ex)}, not {cause}");

    // ------------------------------------------------------------------ a failed read is read again

    [Fact]
    public async Task AReadThatStoppedPartWayIsReadAgainWhenTrackingStarts()
    {
        await With(async (_, live, svc) =>
        {
            using (new FileStream(live, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                await Assert.ThrowsAnyAsync<IOException>(() => svc.ImportHistoryAsync());
            // App.StartTracking re-reads on exactly this: "Start tracking anyway" must not track from a half-read history.
            Assert.True(svc.NeedsRebuild || !svc.HasHistory, "the older file's offset was kept, so tracking would start without the rest");
        });
    }

    [Fact]
    public async Task AReadHeldOpenOnItsSecondFileIsNotHistoryYet()
    {
        // Once the first file's offset is in, App.StartTracking must still see "no history" and queue the re-read.
        var dir = Path.Combine(Path.GetTempPath(), "pf-setup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var old = Path.Combine(dir, "eqlog_Grimsby_erudin_2026-11-01.txt");
        var live = Path.Combine(dir, "eqlog_Grimsby_erudin.txt");
        File.WriteAllLines(old, Lines(400));
        File.WriteAllLines(live, Lines(400));
        var logs = new CharacterLogs("Grimsby", "erudin", live, [old, live]);
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using var svc = new TrackerService(store, logs, new TrackerOptions(), new FixedClock(Start.AddHours(1)));
            bool? duringSecond = null;
            var progress = new Progress2(p => { if (p > 60 && duringSecond == null) duringSecond = svc.HasHistory; });
            await svc.ImportHistoryAsync(progress);
            Assert.False(duringSecond, "mid-read the first file's offset counted as a history");
            Assert.True(svc.HasHistory);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    private sealed class Progress2(Action<double> on) : IProgress<double>
    {
        public void Report(double v) => on(v);
    }

    [Fact]
    public async Task AFailedReadThenALiveStepSavesNoHistoryForTheNextStart()
    {
        // "Start tracking anyway" after a failed read follows the live log; if that saved a checkpoint, the next start
        // would take the live log's offset for a whole history and never read the rest.
        var dir = Path.Combine(Path.GetTempPath(), "pf-setup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var old = Path.Combine(dir, "eqlog_Grimsby_erudin_2026-11-01.txt");
        var live = Path.Combine(dir, "eqlog_Grimsby_erudin.txt");
        File.WriteAllLines(old, Lines(400));
        File.WriteAllLines(live, Lines(100));
        var logs = new CharacterLogs("Grimsby", "erudin", live, [old, live]);
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using (var svc = new TrackerService(store, logs, new TrackerOptions(), new FixedClock(Start)))
            {
                using (new FileStream(live, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    await Assert.ThrowsAnyAsync<IOException>(() => svc.ImportHistoryAsync());
                svc.Start();
                await svc.Query(_ => 0);
                await svc.Query(_ => 0);   // the first step, reading the live log, is done before the second query runs
            }   // and the loop saves as it stops
            using var next = new TrackerService(store, logs, new TrackerOptions(), new FixedClock(Start.AddHours(1)));
            Assert.False(next.HasHistory, "the live step saved a checkpoint, so the next start wouldn't read the history");
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    // ------------------------------------------------------------------ stuck

    [Fact]
    public void AReadWithNoNewPercentForTwoMinutesIsStalledUntilItMovesOrFinishes()
    {
        var clock = new FixedClock(Start);
        var stall = new ReadStall(clock);
        stall.Moved(0);
        clock.Now = Start.AddSeconds(119);
        Assert.False(stall.Stalled);
        clock.Now = Start.AddMinutes(2);
        Assert.True(stall.Stalled, "two minutes at 0%");
        stall.Moved(0.4);   // the same whole percent isn't a move
        Assert.True(stall.Stalled, "0.4% is still 0%");
        stall.Moved(1);
        Assert.False(stall.Stalled);
        stall.Moved(100);
        clock.Now = Start.AddMinutes(4);
        Assert.True(stall.Stalled, "two minutes at 100% with no finish: the reported case");
        stall.Finished();
        clock.Now = Start.AddMinutes(30);
        Assert.False(stall.Stalled);
    }

    // ------------------------------------------------------------------ what a report carries

    private const string ErrorLog = """
        [2026-11-25 09:12:01] tracker: System.Exception: from before this setup
           at EqlPathfinder.Engine.Live.TrackerService.Loop()
        [2026-11-25 14:03:22] import: System.IO.IOException: The process cannot access the file 'C:\Users\Someone\OneDrive - Home\Games\EQ Legends\Logs\eqlog_Grimsby_erudin.txt' because it is being used by another process.
           at frame 1 in D:\a\EQLPathfinder\src\EqlPathfinder.Engine\IO\LogReader.cs:line 15
           at frame 2
           at frame 3
           at frame 4
           at frame 5
           at frame 6
           at frame 7
           at frame 8
           at frame 9
        [2026-11-25 14:03:23] import: System.IO.InvalidDataException: grimsby: at 2:03 PM, line [Wed Nov 25 14:01:09 2026] Grimsby tells the group, 'pulling now'
           at EqlPathfinder.Engine.IO.LogReader.Read()
        [2026-11-25 14:03:23] welcome roster: System.InvalidOperationException: Nullable object must have a value.
           at EqlPathfinder.Engine.Live.TrackerService.Query()
        [2026-11-25 14:03:24] import: System.IO.IOException: Could not find a part of the path '\\nas\games\Logs\eqlog_Grimsby_erudin.txt' or C:/Users/Someone/Logs.
        """;

    private static readonly SetupReportFacts Facts = new(SetupStop.ReadFailed, 100, "Grimsby", ErrorLog, new DateTime(2026, 11, 25, 14, 0, 0),
        14, 212.4, "Windows 11 (26300)", 100);

    [Fact]
    public void TheReportHoldsNoCharacterNameFolderClockTimeOrLogLine()
    {
        var was = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");   // 212,4 would be the locale leaking in
        string text;
        try { text = SetupReport.Text(Facts); }
        finally { CultureInfo.CurrentCulture = was; }

        var lines = text.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
        Assert.Equal("Setup stopped on its last step (Ready): the read failed at 100%.", lines[0]);
        Assert.Equal("Log: 14 files, 212.4 MB. Windows 11 (26300), 100% scaling.", lines[^1]);
        Assert.Contains(@"<folder>\eqlog_<character>_erudin.txt", text);
        Assert.Contains("import: System.IO.IOException: The process cannot access the file", text);
        Assert.Contains("at frame 7", text);          // an entry's first 8 lines
        Assert.DoesNotContain("at frame 8", text);
        Assert.DoesNotContain("from before this setup", text);   // only what this setup wrote
        Assert.Contains("<log line>", text);   // quoted in an IO error's message, which is kept
        // Not an error of Windows' or SQLite's: its label, type and frames go, its own words stay here (the user, 11-25).
        Assert.Contains("welcome roster: System.InvalidOperationException: <message kept on this PC>", text);
        Assert.Contains("at EqlPathfinder.Engine.Live.TrackerService.Query()", text);
        Assert.DoesNotContain("Nullable object", text);

        Assert.DoesNotContain("grimsby", text, StringComparison.OrdinalIgnoreCase);
        foreach (var folder in new[] { "Someone", "OneDrive", "EQ Legends", @"C:\", "C:/", @"D:\", @"\\nas" })
            Assert.DoesNotContain(folder, text);
        Assert.DoesNotContain("pulling now", text);   // another player's line, or chat, never leaves the PC
        Assert.DoesNotMatch(new Regex(@"\d{1,2}:\d{2}"), text);
        Assert.DoesNotContain("2026-11-25", text);
    }

    [Fact]
    public void AnotherCharactersLogNameIsTakenOutToo()
    {
        // The folder holds the player's other characters, and a read can name any of them.
        var log = """
            [2026-11-25 14:03:22] import: System.IO.IOException: The process cannot access the file 'C:\Users\Someone\Logs\eqlog_Arwenna_oggok.txt' because it is being used by another process.
               at frame 1
            """;
        var text = SetupReport.Text(Facts with { ErrorLog = log });
        Assert.Contains(@"<folder>\eqlog_<character>_oggok.txt", text);
        Assert.DoesNotContain("Arwenna", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("import: System.IO.IOException: The process cannot access the file", text);
    }

    [Fact]
    public void AKeyQuotedByAnErrorThatIsntWindowsOrSQLitesStaysOnThisPC()
    {
        // .NET quotes the data it failed on, and no pattern knows a name or a piece of chat when it sees one.
        var log = """
            [2026-11-25 14:03:23] welcome roster: System.Collections.Generic.KeyNotFoundException: The given key 'Arwenna says hail' was not present in the dictionary.
               at System.Collections.Generic.Dictionary`2.get_Item(TKey key)
               at EqlPathfinder.Engine.Live.TrackerService.Query()
            [2026-11-25 14:03:24] import: System.FormatException: The input string 'Tolan' was not in a correct format.
            [2026-11-25 14:03:25] import: Microsoft.Data.Sqlite.SqliteException (0x80004005): SQLite Error 11: 'database disk image is malformed'.
            [2026-11-25 14:03:26] import: System.UnauthorizedAccessException: Access to the path 'C:\Users\Someone\Logs\eqlog_Grimsby_erudin.txt' is denied.
            """;
        var text = SetupReport.Text(Facts with { ErrorLog = log });
        Assert.Contains("welcome roster: System.Collections.Generic.KeyNotFoundException: <message kept on this PC>", text);
        Assert.Contains("at EqlPathfinder.Engine.Live.TrackerService.Query()", text);
        Assert.Contains("import: System.FormatException: <message kept on this PC>", text);
        foreach (var quoted in new[] { "Arwenna", "says hail", "Tolan", "was not present", "correct format" })
            Assert.DoesNotContain(quoted, text);
        // Windows' and SQLite's own words go, cleaned.
        Assert.Contains("database disk image is malformed", text);
        Assert.Contains(@"Access to the path '<folder>\eqlog_<character>_erudin.txt' is denied.", text);
    }

    /// <summary>Rule 7 of the cleaning: when it can't be trusted, the entries are left out and the report's first and last lines go alone.</summary>
    public static TheoryData<string, SetupReportFacts> Untrusted => new()
    {
        { "no character known", Facts with { Character = "" } },
        { "cleaning throws on the log it was given", Facts with { ErrorLog = null! } },
    };

    [Theory]
    [MemberData(nameof(Untrusted))]
    public void WhenCleaningCantBeTrustedOnlyTheFirstAndLastLinesGo(string what, SetupReportFacts facts)
    {
        var lines = SetupReport.Text(facts).Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Length > 0).ToList();
        Assert.True(lines.SequenceEqual(["Setup stopped on its last step (Ready): the read failed at 100%.",
            "Log: 14 files, 212.4 MB. Windows 11 (26300), 100% scaling."]), $"{what}: {string.Join(" | ", lines)}");
    }

    /// <summary>The server takes 4,000 characters of text (server/src/feedback.ts): the report leaves a quarter for the player's own words.</summary>
    [Fact]
    public void TheReportFitsWhatTheServerTakesWithRoomForThePlayersWords()
    {
        var many = string.Join("\n", Enumerable.Range(0, 60).Select(i =>
            $"[2026-11-25 14:{i % 60:00}:00] import: System.IO.IOException: entry {i} " + new string('x', 150) + "\n   at frame 1\n   at frame 2"));
        var text = SetupReport.Text(Facts with { ErrorLog = many });
        Assert.InRange(text.Length, 1, 3000);
        Assert.StartsWith("Setup stopped on its last step (Ready)", text);
        Assert.EndsWith("100% scaling.", text.TrimEnd());
        Assert.Contains("entry 59", text);   // the newest entries are the ones kept
    }

    [Fact]
    public void TheReportSaysWhichWayTheSetupStopped()
    {
        Assert.StartsWith("Setup stopped on its last step (Ready): the summary failed.", SetupReport.Text(Facts with { Stop = SetupStop.SummaryFailed }));
        Assert.StartsWith("Setup stopped on its last step (Ready): nothing moved for 2 minutes at 37%.",
            SetupReport.Text(Facts with { Stop = SetupStop.Stalled, Percent = 37 }));
    }
}
