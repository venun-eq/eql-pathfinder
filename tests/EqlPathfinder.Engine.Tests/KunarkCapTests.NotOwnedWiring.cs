using System.Text.Json;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

// kunark-owned-words: the engine sends the next cap's expansion on Home's data (reinc.capNotOwned) and on the live snapshot, for pages with no capFill.
public partial class KunarkCapTests
{
    static async Task<(string? Reinc, string? Snapshot)> NotOwnedSent(DateTime now, IReadOnlyList<Expansion> list)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-notowned-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var log = Path.Combine(dir, "eqlog_Venun_oggok.txt");
            File.WriteAllLines(log, FarmingAt50(now.Date));
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", log, [log]), new TrackerOptions { Expansions = list }, new FixedClock(now));
            await svc.ImportHistoryAsync();
            svc.Start();
            var snap = await svc.Query(s => s.BuildSnapshot());
            var reinc = JsonSerializer.SerializeToElement(await svc.Query(s => s.ReincarnationData(PlanOf(("Human", ["PAL", "MNK", "SHM"])))));
            var sent = reinc.TryGetProperty("capNotOwned", out var c) && c.ValueKind == JsonValueKind.String ? c.GetString() : null;
            return (sent, snap.CapNotOwned);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    [Theory]
    [InlineData(2026, 12, 10)]
    [InlineData(2026, 12, 1)]
    public async Task A_player_who_has_not_bought_Kunark_gets_its_name_on_the_data_and_the_snapshot(int y, int m, int d)
    {
        var now = new DateTime(y, m, d, 12, 0, 0);
        var notOwned = await NotOwnedSent(now, Ownership.ListFor(Expansions.All, [new ExpansionAnswer("Kunark", Owning.NotOwned)]));
        Assert.Equal("Kunark", notOwned.Reinc);
        Assert.Equal("Kunark", notOwned.Snapshot);
        var assumed = await NotOwnedSent(now, Ownership.ListFor(Expansions.All, []));
        Assert.Null(assumed.Reinc);
        Assert.Null(assumed.Snapshot);
    }
}
