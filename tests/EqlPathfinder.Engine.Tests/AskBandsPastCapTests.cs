using System.Text.Json;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Community;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Sharing;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/ask-bands-past-cap.md: Ask's farm answers, its windows' labels and the community file read the levels the
/// cap of the day allows (TrackerOptions.CapOn), not the first expansion's 50.
/// </summary>
public class AskBandsPastCapTests
{
    static readonly DateTime Before = new(2026, 12, 5), After = new(2026, 12, 9);

    /// <summary>A crawl of an hour at a level: 5 Major-eq, the levels it gained, the cap of its day.</summary>
    static LevelingSegment Crawl(string zone, DateTime start, int level, double levels, int cap) =>
        new LevelingSegment($"{zone} D4", zone, 4, start, level, 60, levels, 5, 0, 0, 40, 0, 0) { Cap = cap };

    static AskAnswer Farm(int at, IReadOnlyList<LevelingSegment> segs, CommunityData? community = null, string scope = "all") =>
        AskPage.Build(new AskQuery("farm", null, null, null, at, scope, null),
            new AskInputs(segs, 0, 0, new TrackerOptions(), at, null, 0, community, After.AddDays(1)));

    [Fact]
    public void BestFarmAt55RanksTheCrawlsPlayedAt55()
    {
        var segs = new List<LevelingSegment>();
        for (int d = 0; d < 3; d++)
        {
            segs.Add(Crawl("Plane of Fear", After.AddHours(2 + d), 55, 0, 55));       // farming at the new cap
            segs.Add(Crawl("Plane of Hate", Before.AddDays(-d), 50, 0, 50));          // farming at the old cap
        }
        var a = Farm(55, segs);
        Assert.Equal(55, a.Farm.At);
        Assert.Equal("55", a.Farm.Band);
        Assert.Equal(["Plane of Fear D4"], a.Farm.Rows.Select(r => r.Place));
    }

    [Fact]
    public void AFarmAt52ReadsTheLevelsAroundIt()
    {
        var segs = new List<LevelingSegment>();
        foreach (var L in new[] { 51, 52, 53 })
            for (int d = 0; d < 2; d++) segs.Add(Crawl("Plane of Fear", After.AddHours(L - 50 + d * 4), L, 1, 55));
        var a = Farm(52, segs);
        Assert.Equal("51-53", a.Farm.Band);
        Assert.Equal(["Plane of Fear D4"], a.Farm.Rows.Select(r => r.Place));
    }

    [Fact]
    public void AFarmAt50AfterKunarkReadsLevelingAround50NotTheOldCapsFarms()
    {
        var segs = new List<LevelingSegment>();
        for (int d = 0; d < 3; d++)
        {
            segs.Add(Crawl("Plane of Fear", After.AddHours(2 + d), 50, 1, 55));       // leveling at 50, the cap 55
            segs.Add(Crawl("Plane of Hate", Before.AddDays(-d), 50, 0, 50));          // farming at 50 when it was the cap
        }
        var a = Farm(50, segs);
        Assert.Equal("49-51", a.Farm.Band);
        Assert.Equal(["Plane of Fear D4"], a.Farm.Rows.Select(r => r.Place));
    }

    [Fact]
    public void BeforeKunarkTheFarmAt50StillReadsTheCapsBand()
    {
        var segs = Enumerable.Range(0, 3).Select(d => Crawl("Plane of Hate", Before.AddDays(-d), 50, 0, 50)).ToList();
        var a = AskPage.Build(new AskQuery("farm", null, null, null, 50, "all", null),
            new AskInputs(segs, 0, 0, new TrackerOptions(), 50, null, 0, null, Before.AddHours(12)));
        Assert.Equal("50", a.Farm.Band);
        Assert.Equal(["Plane of Hate D4"], a.Farm.Rows.Select(r => r.Place));
    }

    [Fact]
    public void EveryPlaceLabelsLevelsPast49ByTheLevelsTheyDrawOn()
    {
        var segs = new[] { Crawl("Plane of Fear", After.AddHours(2), 52, 1, 55) };
        var a = AskPage.Build(new AskQuery("places", null, null, null, 52, "all", null),
            new AskInputs(segs, 0, 0, new TrackerOptions(), 52, null, 0, null, After.AddDays(1)));
        var windows = a.Places!.Levels.ToDictionary(l => l.Level, l => l.Window);
        Assert.Equal(("48-50", "51-53", "53-54"), (windows[49], windows[52], windows[54]));
        Assert.Equal(["Plane of Fear D4"], a.Places.Levels.Single(l => l.Level == 52).Rows.Select(r => r.Place));
    }

    // ---- The community file: built by the NAS job, read by every installed app.

    /// <summary>A shared crawl as the app sends it (CommunityTests' shape): 20 kill rows at the level, on the player's day.</summary>
    static SharedCrawl Shared(string day, int level, double levels, double minutes = 30, bool grouped = false) =>
        new("c" + Guid.NewGuid().ToString("N")[..8], day, 1, "crawl", "Plane of Fear", 4, "WIZ/ENC/CLR", true, "who", "Ogre", 0, level,
            level + (int)levels, minutes * 60, true, false, null,
            Enumerable.Range(0, 20).Select(i => new CompactRow(FormattableString.Invariant($"[{i * 60},{levels * 5},{(grouped || i < 5 ? 1 : 0)},8,{level}]"))).ToList(), [], [], [],
            new SharedDamage(1000, minutes * 30, 0, new Dictionary<string, long>(), new Dictionary<string, long> { ["Fireball"] = 1000 }), new Dictionary<string, int>(),
            new SharedLoot(new Dictionary<int, int> { [5] = 4 }, new Dictionary<int, int>(), new Dictionary<int, int>(), new Dictionary<int, int>()),
            End: 0);

    static string FileOf(int level, double levels, bool andBelow50 = false)
    {
        var crawls = new List<PlayerCrawl>();
        foreach (var p in new[] { "a", "b" })
        {
            for (int i = 0; i < 3; i++) crawls.Add(new PlayerCrawl(p, Shared("2026-12-10", level, levels)));
            if (andBelow50) for (int i = 0; i < 6; i++) crawls.Add(new PlayerCrawl(p, Shared("2026-12-10", 47, 1, grouped: i >= 3)));   // the same place below 50, so `places` has an entry
        }
        var file = CommunityBuilder.Build(crawls, new CommunityRules(MinPlayers: 2, MinCrawls: 5), new DateTime(2026, 12, 11, 12, 0, 0));
        return JsonSerializer.Serialize(file, CommunityBuilder.Json);
    }

    /// <summary>
    /// What every installed app checks before it reads the file at all (CommunityData.Parse up to this branch): schema 1 or
    /// 2 and arrays of 49 a place. A file that fails it gives an old app no community numbers anywhere.
    /// </summary>
    static void OldAppsStillReadIt(string json)
    {
        using var doc = JsonDocument.Parse(json);
        Assert.InRange(doc.RootElement.GetProperty("schema").GetInt32(), 1, 2);
        var lists = new List<JsonElement> { doc.RootElement.GetProperty("places") };
        foreach (var t in new[] { "solo", "group" })
            if (doc.RootElement.TryGetProperty(t, out var tables) && tables.ValueKind == JsonValueKind.Object) lists.Add(tables.GetProperty("places"));
        Assert.Equal(3, lists.Count);
        foreach (var places in lists)
        {
            Assert.True(places.GetArrayLength() > 0, lists.IndexOf(places) + " " + json.Length);   // a loop over nothing proves nothing
            foreach (var p in places.EnumerateArray())
                foreach (var field in new[] { "minutes", "t5PerHour", "crawls", "players", "last" })
                    Assert.Equal(49, p.GetProperty(field).GetArrayLength());
        }
    }

    [Fact]
    public void SharedLevelingAt52ReachesAsksFarmAt52AndOldAppsStillReadTheFile()
    {
        var json = FileOf(52, 1);
        OldAppsStillReadIt(FileOf(52, 1, andBelow50: true));
        var community = Assert.IsType<CommunityData>(CommunityData.Parse(json));
        var a = Farm(52, [], community);
        var row = Assert.Single(a.Farm.Community ?? []);
        Assert.Equal(("Plane of Fear D4", 2), (row.Place, row.Players));
    }

    [Fact]
    public void SharedMinutesAt52ReachTheRoute()
    {
        var community = CommunityData.Parse(FileOf(52, 1))!;
        Assert.Equal(2, community.PlayersAt("Plane of Fear D4", 52, 53));
        Assert.Equal(2, CommunityData.Parse(FileOf(50, 1))!.For()!.PlayersNear("Plane of Fear D4", 50));   // no cap: the window reads to the end of the levels, as before
        var minutes = community.MinutesAt("Plane of Fear D4", 52, 53);
        Assert.InRange(minutes ?? 0, 29, 31);                                    // an hour of 30 active minutes a level
        Assert.Null(community.MinutesAt("Plane of Fear D4", 52, 54));            // level 53 isn't published
        Assert.Null(community.MinutesAt("Plane of Fear D4", 55, 56));            // nothing at the cap itself: it isn't a level that needs XP
    }

    [Fact]
    public void APlaceSharedOnlyPast49IsCountedInThePool()
    {
        var a = Farm(52, [], CommunityData.Parse(FileOf(52, 1)));
        Assert.Equal(1, a.Community!.Places);
        Assert.Equal(1, Farm(52, [], CommunityData.Parse(FileOf(52, 1, andBelow50: true))).Community!.Places);   // one place in both lists counts once
    }

    [Fact]
    public void SharedFarmingAt55IsTheBand55NotTheBand50()
    {
        var json = FileOf(55, 0);
        OldAppsStillReadIt(FileOf(55, 0, andBelow50: true));
        var file = JsonSerializer.Deserialize<CommunityFile>(json, CommunityBuilder.Json)!;
        Assert.Equal(["55"], file.Bands.Where(b => b.Place == "Plane of Fear D4" && !b.SincePatch).Select(b => b.Band));
        Assert.DoesNotContain(file.Bands, b => b.Band == "50");
        var row = Assert.Single(Farm(55, [], CommunityData.Parse(json)).Farm.Community ?? []);
        Assert.Equal(("Plane of Fear D4", 2), (row.Place, row.Players));
    }
}
