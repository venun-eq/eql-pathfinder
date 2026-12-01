using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>Kunark day one (docs/specs/kunark-day-one-pace.md): the play past the old cap, grouped as one leveling Home's card reads (<c>homeNow.leveling</c>).</summary>
public class KunarkDayOnePaceTests
{
    private sealed class Log(DateTime t0)
    {
        public readonly List<string> Lines = [];
        public double At;
        public DateTime Time => t0.AddMinutes(At);
        public void L(string text) => Lines.Add($"[{Time.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {text}");
        public void Who(int level, string zone = "The Lake of Ill Omen") { L($"[{level} PAL/MNK/SHM] Venun (Froglok) ZONE: {zone}"); At += 1; }
        /// <summary>A crawl of <paramref name="kills"/> kills over <paramref name="minutes"/>; finished with a ding to <paramref name="level"/> + 1, or left open.</summary>
        public void Crawl(int level, double minutes, int kills, bool finish)
        {
            L("You have entered The Ruins of Old Guk 2 (Refined).");
            for (int k = 0; k < kills; k++) { At += minutes / kills; L("You gain experience! (5.000%)"); L("You have slain a dread guard!"); }
            if (!finish) return;
            L($"You have gained a level! Welcome to level {level + 1}!");
            At += 0.5;
            L("You have completed the Dungeon Crawl and earned reward loot!");
            At += 2;
            L("You have entered The Lake of Ill Omen."); At += 1;
            Who(level + 1);
        }
    }

    private static async Task<JsonNode> Data(Log log, bool kunark = true) => (await Read(log, kunark)).Data;

    /// <summary>The page data, and what History, Relevels.Of and the share payload say, read from one tracker.</summary>
    private static async Task<(JsonNode Data, string Relevels, string Shared)> Read(Log log, bool kunark = true)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-dayone-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "eqlog_Venun_oggok.txt");
        File.WriteAllLines(file, log.Lines);
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            var options = new TrackerOptions { Expansions = kunark ? Expansions.All : [Expansions.All[0]], Routes = true, Route = new RoutePrefs { Choice = RoutePrefs.Balanced } };
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", file, [file]), options, new FixedClock(log.Time.AddMinutes(3)));
            await svc.ImportHistoryAsync();
            svc.Start();
            var data = JsonNode.Parse(JsonSerializer.Serialize(await svc.Query(s => s.ReincarnationData()), PageJson.Options))!;
            var relevels = JsonSerializer.Serialize(await svc.Query(s => Relevels.Of(new Roster(), s.Journeys(), 50)), PageJson.Options);
            var p = await svc.Query(s => s.SharePayload("test", new byte[16]));
            return (data, relevels, JsonSerializer.Serialize(new { p.Reincarnations, p.Relevels }, PageJson.Options));
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    /// <summary>12-09, PAL/MNK/SHM at 50 since before the day; <paramref name="played"/> is what it plays past 50.</summary>
    private static Log Day(Action<Log>? played)
    {
        var log = new Log(new DateTime(2026, 12, 9, 9, 0, 0));
        log.Who(50);
        played?.Invoke(log);
        return log;
    }

    [Fact]
    public async Task PlayPast50IsOneLevelingWithHoursAndARateAndNoUsualAtTheLevelsAhead()
    {
        var h = (await Data(Day(l => { l.Crawl(50, 14, 20, true); l.Crawl(51, 14, 20, true); })))["homeNow"]!;
        var lv = h["leveling"]!;
        Assert.Equal(("MNK/PAL/SHM", 50, 52), ((string?)lv["trioKey"], (int?)lv["from"], (int?)lv["to"]));
        Assert.InRange((double)lv["activeHours"]!, 0.4, 0.5);
        Assert.InRange((double)lv["levelsPerHour"]!, 3.9, 4.6);   // 2 levels in 28 min
        Assert.Equal(55, (int?)lv["noUsualTo"]);
        Assert.Equal(53, (int?)lv["noUsualFrom"]);   // at 52 the route has hours for 52 and 53 (the place played, a level on): the rest is named
    }

    [Fact]
    public async Task PlayPast50WithTooLittleToRateHasHoursAndNoRate()
    {
        var lv = (await Data(Day(l => l.Crawl(50, 3, 5, false))))["homeNow"]!["leveling"]!;
        Assert.True((double)lv["activeHours"]! > 0);
        Assert.Null(lv["levelsPerHour"]);
    }

    [Fact]
    public async Task NothingPlayedPast50HasNoLeveling()
    {
        var h = (await Data(Day(null)))["homeNow"]!;
        Assert.Equal("relevel", (string?)h["mode"]);
        Assert.Null(h["leveling"]);
    }

    [Fact]
    public async Task ANonBuyerAt50GetsNoLevelingAndNoCard()
    {
        var h = (await Data(Day(l => l.Crawl(50, 14, 20, true)), kunark: false))["homeNow"]!;
        Assert.Null(h["leveling"]);
        Assert.NotEqual("relevel", (string?)h["mode"]);
    }

    [Fact]
    public async Task JourneysAndCampaignAreTheSameWithAndWithoutThePlayPastTheOldCap()
    {
        var (withData, withRelevels, withShared) = await Read(Day(l => l.Crawl(50, 14, 20, true)));
        var (withoutData, withoutRelevels, withoutShared) = await Read(Day(null));
        var (with, without) = (withData, withoutData);
        Assert.Equal(withoutRelevels, withRelevels);   // Relevels.Of, over the same journeys
        Assert.Equal(withoutShared, withShared);   // the share payload's relevels and reincarnations
        Assert.Equal(without["paces"]!.ToJsonString(), with["paces"]!.ToJsonString());
        Assert.Equal(without["stretches"]!.AsArray().Select(x => x!["relevel"]?.ToJsonString()).Where(x => x != null).ToList(), with["stretches"]!.AsArray().Select(x => x!["relevel"]?.ToJsonString()).Where(x => x != null).ToList());   // History's groups
        Assert.Equal(without["journeys"]!.ToJsonString(), with["journeys"]!.ToJsonString());
        Assert.Equal(without["campaign"]!["runs"]!.ToJsonString(), with["campaign"]!["runs"]!.ToJsonString());
        Assert.NotNull(with["homeNow"]!["leveling"]);   // the case: it was played
    }
}
