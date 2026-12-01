using System.Globalization;
using System.Runtime.CompilerServices;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>kunark-evidence-relevel: a bar emptied at 50 is not a proof, launch morning is not a silent run, and the answer is read through the tracker (docs/specs/kunark-evidence-relevel.md).</summary>
public class KunarkEvidenceRelevelTests
{
    static readonly Expansion Kunark = Expansions.All[1];
    static readonly DateTime D1 = new(2026, 12, 1), D8 = new(2026, 12, 8), D9 = new(2026, 12, 9), D10 = new(2026, 12, 10),
        D12 = new(2026, 12, 12), D15 = new(2026, 12, 15), D20 = new(2026, 12, 20);
    static readonly OwnershipEvidence NotOwned = new("Kunark", false, D8);

    static IEnumerable<KillRecord> Kills(DateTime from, int level, int n, bool xp) =>
        Enumerable.Range(0, n).Select(i => new KillRecord(from.AddMinutes(i), null, "Oggok", null, level, "a ghoul", xp ? 1.5 : 0, false, null));

    static OwnershipEvidence? Read(IEnumerable<KillRecord> kills, params LevelRecord[] levels) =>
        OwnershipEvidence.Of(OwnershipFacts.From(kills, levels), Kunark, 50);

    // ---- the engine: what the evidence reads from a character's rows

    [Fact]
    public void ARelevelBackTo50AfterASilentRunIsStillNotOwned()
    {
        // A non-buyer: 12 silent kills at 50 on 12-10 (bar full), a reincarnation on 12-12, the relevel's ding to 50 on 12-15
        // and the kills that fill the new bar there. The bar was emptied, so those XP lines say nothing about Kunark.
        var kills = Kills(D1.AddHours(10), 49, 5, true).Concat(Kills(D10.AddHours(10), 50, 12, false))
            .Concat(Kills(D12.AddHours(18), 1, 5, true)).Concat(Kills(D15.AddHours(10), 50, 5, true)).ToList();
        LevelRecord[] levels = [new(D10.AddHours(9), "ding", 50, null), new(D12.AddHours(17), "reincarnate-class", 1, "Shaman"),
            new(D15.AddHours(8), "ding", 49, null), new(D15.AddHours(9), "ding", 50, null)];
        Assert.Equal(NotOwned, Read(kills, levels));
        // The same player buying Kunark later still shows it: a ding to 51 is proof, from its day (the silent run came first).
        Assert.Equal(new OwnershipEvidence("Kunark", true, D20, AfterSilence: true), Read(kills, [.. levels, new(D20.AddHours(11), "ding", 51, null)]));
    }

    [Fact]
    public void SilentKillsAt50OnLaunchDaySayNothing()
    {
        // 12-08 from 10:00 local: the servers may not have switched yet, and the facts are per day (no clock time), so the day says nothing.
        var before = Kills(D1.AddHours(10), 49, 5, true).ToList();
        Assert.Null(Read(before.Concat(Kills(D8.AddHours(10), 50, 12, false))));
        // From the day after, a silent run is a hint as before.
        Assert.Equal(NotOwned, Read(before.Concat(Kills(D9.AddHours(10), 50, 12, false))));
    }

    // ---- the store: the same cases from a real log, as the app reads them at start (PathfinderStore.KillEvidence)

    static string L(DateTime t, string body) => $"[{t.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {body}";

    static IEnumerable<string> LogKills(DateTime from, int n, string? xp) => Enumerable.Range(1, n).SelectMany(i =>
        xp == null ? [L(from.AddMinutes(i), "You have slain a ghoul!")]
                   : new[] { L(from.AddMinutes(i), $"You gain experience! ({xp}%)"), L(from.AddMinutes(i), "You have slain a ghoul!") });

    static async Task<List<OwnershipEvidence>> EvidenceFrom(IEnumerable<string> lines)
    {
        var dir = Path.Combine(Path.GetTempPath(), "evid-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var log = Path.Combine(dir, "eqlog_Main_oggok.txt");
            File.WriteAllLines(log, lines);
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using (var svc = new TrackerService(store, new CharacterLogs("Main", "oggok", log, [log]), new TrackerOptions(), new FixedClock(FixedClock.Day))) await svc.ImportHistoryAsync();
            return store.KillEvidence(Expansions.All);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    // 49 with XP lines on 12-01, the ding to 50 on 12-10 and 12 kills there with no XP line: a full bar at 50 after the launch.
    static IEnumerable<string> SilentAt50(string? who) => [
        L(D1.AddHours(10), "You have gained a level! Welcome to level 49!"),
        .. who == null ? [] : new[] { L(D1.AddHours(10).AddSeconds(10), $"[49 {who}] Main (Erudite) ZONE: Oggok") },
        .. LogKills(D1.AddHours(10), 5, "2.000"),
        L(D10.AddHours(9), "You have gained a level! Welcome to level 50!"),
        .. who == null ? [] : new[] { L(D10.AddHours(9).AddSeconds(10), $"[50 {who}] Main (Erudite) ZONE: Oggok") },
        .. LogKills(D10.AddHours(10), 12, null)];

    [Fact]
    public async Task ANonBuyersRelevelBackTo50ReadsAsNotOwnedFromTheirLog()
    {
        var found = await EvidenceFrom([.. SilentAt50(null),
            L(D12.AddHours(17), "You have gained the ability \"Race Reincarnation: Half Dark Elf\" at a cost of 0 ability points."),
            L(D12.AddHours(17), "You have gained the ability \"Class Reincarnation: Shadow Knight\" at a cost of 0 ability points."),
            L(D12.AddHours(17), "You have gained the ability \"Class Reincarnation: Shaman\" at a cost of 0 ability points."),
            L(D12.AddHours(17), "You have gained the ability \"Class Reincarnation: Wizard\" at a cost of 0 ability points."),
            .. LogKills(D12.AddHours(18), 5, "10.000"),
            L(D15.AddHours(8), "You have gained a level! Welcome to level 49!"),
            L(D15.AddHours(9), "You have gained a level! Welcome to level 50!"),
            .. LogKills(D15.AddHours(10), 5, "2.000")]);
        Assert.Equal(NotOwned, Assert.Single(found));
    }

    [Fact]
    public async Task ANonBuyersSwapToAnotherLoadoutAt50ReadsAsNotOwnedFromTheirLog()
    {
        // The NEC/MAG/BST bar is full at 50; on 12-15 the PAL/MNK/SHM loadout, also 50 but with its bar not full, earns XP lines.
        var found = await EvidenceFrom([.. SilentAt50("NEC/MAG/BST"),
            L(D15.AddHours(9), "[50 PAL/MNK/SHM] Main (Froglok) ZONE: Oggok"),
            .. LogKills(D15.AddHours(10), 5, "2.000")]);
        Assert.Equal(NotOwned, Assert.Single(found));
    }

    // ---- the tracker: the answer read while a re-read writes

    [Fact]
    public async Task TheAnswerReadDuringAReReadWaitsForTheTrackersWrites()
    {
        // 45,000 kills: the read commits twice on the way (every 20,000 rows) and once at the end, each in a transaction on the
        // store's one connection. The answer read on another thread (Settings' or Home's choice, as the window makes it) waits for them.
        var dir = Path.Combine(Path.GetTempPath(), "evid-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var t = new DateTime(2026, 11, 1, 12, 0, 0);
            var lines = new List<string> { L(t, "You have gained a level! Welcome to level 30!") };
            for (int i = 1; i <= 45_000; i++) { lines.Add(L(t.AddSeconds(i), "You gain experience! (0.001%)")); lines.Add(L(t.AddSeconds(i), "You have slain a ghoul!")); }
            var log = Path.Combine(dir, "eqlog_Main_oggok.txt");
            File.WriteAllLines(log, lines);
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using var svc = new TrackerService(store, new CharacterLogs("Main", "oggok", log, [log]), new TrackerOptions(), new FixedClock(FixedClock.Day));
            var read = Task.Run(() => svc.ImportHistoryAsync());
            var errors = new List<string>();
            int asked = 0;
            while (!read.IsCompleted)
            {
                try { await svc.OwnershipNowAsync(null); } catch (Exception ex) { errors.Add(ex.GetType().Name + ": " + ex.Message); }
                asked++;
            }
            await read;
            Assert.True(asked > 0);
            Assert.Empty(errors.Distinct());
            Assert.Equal(Expansions.All, await svc.OwnershipNowAsync(null));
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    // The window's code can't be loaded by a test: this keeps App.ReapplyOwnership on the tracker's read while a service runs,
    // so a choice made during a re-read is applied and the read's flag goes (the test above proves the read itself).
    [Fact]
    public void TheWindowTakesTheAnswerThroughTheTracker()
    {
        var src = File.ReadAllText(AppFile("App.Kunark.cs"));
        Assert.Contains("TrackerService.OwnershipNow(", src);
    }

    [Fact]
    public void TheOwnershipHelperGivesTheSameAnswerWithAndWithoutAService()
    {
        var dir = Path.Combine(Path.GetTempPath(), "evid-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var log = Path.Combine(dir, "eqlog_Main_oggok.txt");
            File.WriteAllLines(log, [L(new DateTime(2026, 11, 1, 12, 0, 0), "You have gained a level! Welcome to level 30!")]);
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using var svc = new TrackerService(store, new CharacterLogs("Main", "oggok", log, [log]), new TrackerOptions(), new FixedClock(FixedClock.Day));
            var without = TrackerService.OwnershipNow(null, store, null);
            Assert.Equal(Expansions.All, without);
            Assert.Equal(without, TrackerService.OwnershipNow(svc, store, null));
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    static string AppFile(string name, [CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "EqlPathfinder.App", name));
}
