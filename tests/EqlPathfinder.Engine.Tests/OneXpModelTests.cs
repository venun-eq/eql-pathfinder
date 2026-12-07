using System.Globalization;
using System.Text.Json;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// one-xp-model (docs/specs/one-xp-model.md): every XP bar the app shows, below 50 and at 50, is a view of one model of each
/// character's XP. Home's header at the cap reads that model, as the overlay's level row does, so the two can't disagree.
/// Each test reads two readers off one service at one moment: Home's "Level 50's bar" (the reincarnation data's
/// homeNow.capFill.bar) and the overlay's level row (the snapshot's LevelPercent), and the session chip where it says so.
/// </summary>
public class OneXpModelTests
{
    static readonly DateTime Day = new(2026, 12, 5);   // before Kunark: the cap is 50
    static readonly DateTime Kunark = new(2026, 12, 8);

    static string L(DateTime t, string body) => $"[{t.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {body}";

    /// <summary>In Oggok (a swap zone) with a /who naming <paramref name="trio"/> at <paramref name="level"/>.</summary>
    static IEnumerable<string> Who(DateTime t, int level, string trio) =>
        [L(t, "You have entered Oggok."), L(t.AddSeconds(10), $"[{level} {trio}] Venun (Ogre) ZONE: Oggok")];

    /// <summary>A crawl of <paramref name="kills"/> kills at <paramref name="pct"/>% from <paramref name="t"/>; a ding to <paramref name="dingAt"/> after the first kill; out to Oggok unless <paramref name="open"/>.</summary>
    static IEnumerable<string> Crawl(DateTime t, int kills, double pct, int? dingAt = null, bool open = false)
    {
        yield return L(t, "You have entered Nektropos Castle 4 (Refined).");
        for (int i = 1; i <= kills; i++)
        {
            yield return L(t.AddMinutes(i), $"You gain experience! ({pct.ToString("0.000", CultureInfo.InvariantCulture)}%)");
            yield return L(t.AddMinutes(i), "You have slain a ghoul!");
            if (i == 1 && dingAt is { } lv) yield return L(t.AddMinutes(i), $"You have gained a level! Welcome to level {lv}!");
        }
        if (!open) yield return L(t.AddMinutes(kills + 2), "You have entered Oggok.");
    }

    sealed record Readers(double? HomeBar, bool HomeFloor, double? OverlayPercent, double SessionChip, string? HomeMode, bool HomeHasFill);

    /// <summary>Home's bar, the overlay's level percent and the session chip, read from one service whose clock is <paramref name="now"/>.</summary>
    /// <summary>
    /// With <paramref name="restartAt"/>: an app reads <paramref name="lines"/> on that clock and closes, the log goes on with
    /// <paramref name="afterRestart"/>, and the app that starts again on the same database is the one read.
    /// </summary>
    static async Task<Readers> Read(DateTime now, IEnumerable<string> lines, DateTime? restartAt = null, IEnumerable<string>? afterRestart = null)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-onexp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var log = Path.Combine(dir, "eqlog_Venun_oggok.txt");
            File.WriteAllLines(log, lines);
            if (restartAt is { } first)
            {
                using (var store1 = new PathfinderStore(Path.Combine(dir, "t.db")))
                using (var svc1 = new TrackerService(store1, new CharacterLogs("Venun", "oggok", log, [log]), new TrackerOptions(), new FixedClock(first)))
                {
                    await svc1.ImportHistoryAsync();
                    svc1.Start();
                    await svc1.Query(s => s.BuildSnapshot());
                }
                File.AppendAllLines(log, afterRestart ?? []);
            }
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", log, [log]), new TrackerOptions(), new FixedClock(now));
            await svc.ImportHistoryAsync();
            svc.Start();
            var snap = await svc.Query(s => s.BuildSnapshot());
            var reinc = JsonSerializer.SerializeToElement(await svc.Query(s => s.ReincarnationData(new CampaignPlan())));
            var fill = Prop(Prop(reinc, "homeNow"), "capFill");
            double? bar = Prop(fill, "bar") is { ValueKind: JsonValueKind.Number } b ? b.GetDouble() : null;
            bool floor = Prop(fill, "floor") is { ValueKind: JsonValueKind.True };
            return new Readers(bar, floor, snap.LevelPercent, snap.Session.CapBar, Prop(Prop(reinc, "homeNow"), "mode").ToString(), fill.ValueKind == JsonValueKind.Object);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    static JsonElement Prop(JsonElement e, string name)
    {
        if (e.ValueKind == JsonValueKind.Object)
            foreach (var p in e.EnumerateObject()) if (p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return p.Value;
        return default;
    }

    static void SameBar(Readers r, string what)
    {
        Assert.True(r.HomeBar != null && r.OverlayPercent != null && Math.Abs(r.HomeBar.Value - r.OverlayPercent.Value) < 0.01,
            $"{what}: Home's bar at 50 and the overlay's level row should be one model's number; Home reads {r.HomeBar?.ToString("0.###") ?? "nothing"}%, the overlay {r.OverlayPercent?.ToString("0.###") ?? "nothing"}% (Home's mode {r.HomeMode}, a cap card {(r.HomeHasFill ? "with" : "without")} a bar)");
    }

    [Fact]
    public async Task HomeAndTheOverlayShowOneBarAt50WhenTheLogBeganAfterTheDing()
    {
        // Play the log never saw: the ding to 50 is before /log on. What the log saw is a floor, and both readers show it.
        var t = Day.AddHours(9);
        var r = await Read(t.AddHours(2), [.. Who(t, 50, "PAL/MNK/SHM"), .. Crawl(t.AddMinutes(5), 8, 2)]);
        SameBar(r, "a log that began at 50");
        Assert.True(r.HomeFloor, "the ding wasn't in the log: the bar is a floor");
        Assert.Equal(16, r.HomeBar!.Value, 3);
    }

    [Fact]
    public async Task HomeAndTheOverlayShowOneBarAt50MidCrawlAfterAChestPastTheDing()
    {
        // Report #57's shape: the ding to 50 in a crawl whose chest lands past it, open-world XP, then a crawl in progress.
        var t = Day.AddHours(9);
        var lines = new List<string>(Who(t, 48, "PAL/MNK/SHM"));
        lines.AddRange(Crawl(t.AddMinutes(1), 1, 50, dingAt: 49));                // a ding to 49: the place in 49 is known
        var c = t.AddMinutes(10);
        lines.Add(L(c, "You have entered Nektropos Castle 4 (Refined)."));
        for (int i = 1; i <= 10; i++) { lines.Add(L(c.AddMinutes(i), "You gain experience! (9.000%)")); lines.Add(L(c.AddMinutes(i), "You have slain a ghoul!")); }
        lines.Add(L(c.AddMinutes(11), "You have gained a level! Welcome to level 50!"));
        lines.Add(L(c.AddMinutes(11), "You have completed the Dungeon Crawl and earned reward loot!"));
        lines.Add(L(c.AddMinutes(11), "You gained reward experience from the Dungeon Crawl!"));
        lines.Add(L(c.AddMinutes(13), "You have entered Oggok."));
        var w = c.AddMinutes(20);
        lines.Add(L(w, "You have entered The Feerrott."));
        for (int i = 1; i <= 3; i++) { lines.Add(L(w.AddMinutes(i), "You gain experience! (3.000%)")); lines.Add(L(w.AddMinutes(i), "You have slain a froglok!")); }
        var last = w.AddMinutes(10);
        lines.AddRange(Crawl(last, 5, 4, open: true));
        var r = await Read(last.AddMinutes(6), lines);
        SameBar(r, "mid-crawl after a chest that landed past the ding");
    }

    [Fact]
    public async Task HomeAndTheOverlayShowTheLowestClassBarAfterASwapAt50()
    {
        // Each class keeps its own bar: PAL and MNK at 40%, ENC at 20% from another trio; PAL/MNK/ENC shows ENC's.
        var t = Day.AddHours(9);
        var lines = new List<string>();
        lines.AddRange(Who(t, 49, "PAL/MNK/SHM"));
        lines.AddRange(Crawl(t.AddMinutes(1), 10, 3, dingAt: 50));               // 27% after the ding (the first kill is 49's)
        lines.AddRange(Who(t.AddMinutes(20), 49, "WAR/CLR/ENC"));
        lines.AddRange(Crawl(t.AddMinutes(21), 6, 2, dingAt: 50));                // 10% after the ding
        lines.AddRange(Who(t.AddMinutes(40), 50, "PAL/MNK/ENC"));
        lines.AddRange(Crawl(t.AddMinutes(41), 5, 2, open: true));                // PAL/MNK 37%, ENC 20%: the trio's bar is 20%
        var r = await Read(t.AddMinutes(48), lines);
        SameBar(r, "after a swap at 50");
        Assert.Equal(20, r.OverlayPercent!.Value, 1);
    }

    [Fact]
    public async Task AnAppRestartedMidCrawlAt50ShowsTheSameBarOnHomeAndTheOverlay()
    {
        // Restart mid-crawl: the model comes back from what's stored and the log's tail, and the crawl's kills count once.
        var t = Day.AddHours(9);
        var lines = new List<string>(Who(t, 49, "PAL/MNK/SHM"));
        lines.AddRange(Crawl(t.AddMinutes(1), 10, 3, dingAt: 50));                // 27% after the ding
        var c = t.AddMinutes(20);
        lines.AddRange(Crawl(c, 3, 2, open: true));                                // 6% of a crawl, then the app closes
        var tail = Enumerable.Range(4, 2).SelectMany(i => new[] { L(c.AddMinutes(i), "You gain experience! (2.000%)"), L(c.AddMinutes(i), "You have slain a ghoul!") });
        var r = await Read(c.AddMinutes(6), lines, restartAt: c.AddMinutes(4), afterRestart: tail);
        SameBar(r, "after a restart mid-crawl");
        Assert.Equal(37, r.OverlayPercent!.Value, 1);
    }

    [Fact]
    public async Task TheBarKeptAt50IsTheStartOf50OnKunarksDay()
    {
        // The cap rises: 40% of 50's bar banked before Kunark is where 50 stands from Kunark's day, before any kill.
        var t = Day.AddHours(9);
        var lines = new List<string>(Who(t, 49, "PAL/MNK/SHM"));
        lines.AddRange(Crawl(t.AddMinutes(1), 11, 4, dingAt: 50));               // 40% after the ding
        lines.AddRange(Who(Kunark.AddHours(9), 50, "PAL/MNK/SHM"));
        var r = await Read(Kunark.AddHours(9).AddMinutes(1), lines);
        Assert.True(r.OverlayPercent is { } p && Math.Abs(p - 40) < 0.01, $"50's bar carried into Kunark: 40%, the overlay reads {r.OverlayPercent?.ToString("0.###") ?? "nothing"}%");
    }
}
