using System.Text.RegularExpressions;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

public class LootLedgerTests
{
    /// <summary>Every mote and fragment line in the fixture lands in the ledger, at every tier (not only above Major).</summary>
    [Fact]
    public async Task LedgerCountsEveryTierAndEveryFragment()
    {
        var fixture = TestLog.BefallenUnrest;
        var dir = Path.Combine(Path.GetTempPath(), "pf-ledger-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var log = Path.Combine(dir, TestLog.LiveName);
        File.Copy(fixture, log);

        // Expected, counted straight from the text.
        var rx = new Regex(@"^\[[^\]]+\] You looted (a|an|\d+) (Mote|Fragment)s? of (?:(\w+) )?Potential from .+ and stored it in your currency$");
        var expected = new Dictionary<(LootKind, MoteTier), long>();
        int fragmentLines = 0;
        foreach (var line in File.ReadLines(log))
        {
            var m = rx.Match(line);
            if (!m.Success) continue;
            var kind = m.Groups[2].Value == "Fragment" ? LootKind.Fragment : LootKind.Mote;
            Assert.True(MoteTiers.TryParse(m.Groups[3].Value, out var tier));
            int n = int.TryParse(m.Groups[1].Value, out var c) ? c : 1;
            expected[(kind, tier)] = expected.GetValueOrDefault((kind, tier)) + n;
            if (kind == LootKind.Fragment) fragmentLines++;
        }
        Assert.Contains(expected.Keys, k => k.Item1 == LootKind.Fragment && k.Item2 < MoteTier.Greater);

        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using (var svc = new TrackerService(store, TestLog.Logs(log), new TrackerOptions(), new FixedClock(new DateTime(2026, 11, 14, 15, 0, 0))))
                await svc.ImportHistoryAsync();
            var (totals, since) = store.LootTotals(TestLog.Key);
            Assert.NotNull(since);
            foreach (var ((kind, tier), n) in expected)
                Assert.Equal(n, totals.Where(t => t.Kind == kind && t.Tier == tier).Sum(t => t.Count));
            Assert.Equal(expected.Values.Sum(), totals.Sum(t => t.Count));
            Assert.Equal(fragmentLines, store.NotableDrops(TestLog.Key, 10_000).Count(d => d.Kind == LootKind.Fragment));

            // Every pickup, each tied to the crawl it dropped in.
            var all = store.AllLoot(TestLog.Key);
            Assert.Equal(expected.Values.Sum(), all.Sum(x => x.Count));
            Assert.Contains(all, x => x.InInstance && x.Place is { } p && p.StartsWith("Befallen D"));
            Assert.Contains(all, x => x.Chest && x.Kind == LootKind.Fragment);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }

    /// <summary>Open-world loot has its visit's id now, and still reads as outside an instance (open-world-visits, decision 1: AllLoot reads the visit's OpenWorld fact).</summary>
    [Fact]
    public async Task LootInAnOpenWorldVisitReadsAsOutsideAnInstance()
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-ledger-ow-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var log = Path.Combine(dir, TestLog.LiveName);
        File.WriteAllLines(log, [
            "[Sun Nov 15 10:00:00 2026] You have entered West Karana.",
            "[Sun Nov 15 10:01:00 2026] You gain experience! (2.000%)",
            "[Sun Nov 15 10:01:00 2026] You have slain a gnoll!",
            "[Sun Nov 15 10:01:05 2026] You looted a Mote of Infinitesimal Potential from a gnoll's corpse and stored it in your currency",
            "[Sun Nov 15 10:05:00 2026] You have entered Befallen 4 (Refined).",
            "[Sun Nov 15 10:06:00 2026] You gain experience! (2.000%)",
            "[Sun Nov 15 10:06:00 2026] You have slain a ghoul!",
            "[Sun Nov 15 10:06:05 2026] You looted a Mote of Infinitesimal Potential from a ghoul's corpse and stored it in your currency",
            "[Sun Nov 15 10:55:00 2026] You have entered Oggok.",
        ]);
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using (var svc = new TrackerService(store, TestLog.Logs(log), new TrackerOptions(), new FixedClock(new DateTime(2026, 11, 15, 11, 0, 0))))
                await svc.ImportHistoryAsync();
            var all = store.AllLoot(TestLog.Key);
            var open = Assert.Single(all, x => !x.InInstance);
            Assert.Equal("West Karana", open.Place);
            var inst = Assert.Single(all, x => x.InInstance);
            Assert.Equal("Befallen D4", inst.Place);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }
}
