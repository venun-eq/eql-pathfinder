using System.Text.Json;
using EqlPathfinder.Engine.Community;
using EqlPathfinder.Engine.Sharing;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/community-pool-clean.md: the NAS job publishes minutes a level from the players who share, one number per
/// level, difficulty group and play (solo or grouped), so a player's own relevel can be set beside the pool's. Built from
/// the shared crawls' facts (active time, levels from the kill rows, rank 0), never from the relevel summaries apps send.
/// </summary>
public class CommunityLevelsTests
{
    private static readonly DateTime Now = new(2026, 12, 5, 12, 0, 0);
    private static readonly CommunityRules Rules = new(MinPlayers: 2, MinCrawls: 5);

    // 20 kills spread over the time, with one level's XP between them (as CommunitySplitTests builds them).
    private static List<CompactRow> Kills(int level, bool grouped, double minutes) =>
        Enumerable.Range(0, 20).Select(i => new CompactRow(FormattableString.Invariant($"[{Math.Round(i * (minutes - 1) * 60 / 19)},5,{(grouped ? 1 : 0)},8,{level}]"))).ToList();

    private static SharedCrawl Crawl(int level, double minutes, int difficulty = 4, bool grouped = false, string day = "2026-11-20",
        string zone = "Befallen", int rank = 0) =>
        new("c" + Guid.NewGuid().ToString("N")[..8], day, 1, "crawl", zone, difficulty, "WIZ/ENC/CLR", true, "who", "Ogre", rank, level, level + 1,
            minutes * 60, true, false, null, Kills(level, grouped, minutes), [], [], [],
            new SharedDamage(1000, minutes * 30, 0, new Dictionary<string, long>(), new Dictionary<string, long> { ["Fireball"] = 1000 }),
            new Dictionary<string, int>(), new SharedLoot(new Dictionary<int, int> { [5] = 4 }, new Dictionary<int, int>(), new Dictionary<int, int>(), new Dictionary<int, int>()), End: 0);

    private static IEnumerable<PlayerCrawl> Times(string player, int n, Func<SharedCrawl> crawl) =>
        Enumerable.Range(0, n).Select(_ => new PlayerCrawl(player, crawl()));

    private static CommunityLevel? At(IEnumerable<CommunityLevel> rows, int level, string group, string play) =>
        rows.SingleOrDefault(r => r.Level == level && r.Difficulties == group && r.Play == play);

    [Fact]
    public void EachLevelHasMinutesForFastAndFarmedDifficultiesWithSoloAndGroupedApart()
    {
        // Three players at level 20: solo D4 at 30 minutes a level, grouped D4 at 40, solo D0 at 15.
        var crawls = new[] { "p1", "p2", "p3" }.SelectMany(p =>
            Times(p, 5, () => Crawl(20, 30)).Concat(Times(p, 5, () => Crawl(20, 40, grouped: true))).Concat(Times(p, 5, () => Crawl(20, 15, difficulty: 0))))
            .ToList();
        var rows = CommunityBuilder.Levels(crawls, [], Rules);
        var farmedSolo = At(rows, 20, "farmed", "solo");
        var farmedGroup = At(rows, 20, "farmed", "group");
        var fastSolo = At(rows, 20, "fast", "solo");
        Assert.NotNull(farmedSolo);
        Assert.NotNull(farmedGroup);
        Assert.NotNull(fastSolo);
        Assert.InRange(farmedSolo!.Minutes, 27, 33);
        Assert.InRange(farmedGroup!.Minutes, 36, 44);
        Assert.InRange(fastSolo!.Minutes, 13, 17);
        Assert.Equal(3, farmedSolo.Players);
        Assert.Null(At(rows, 20, "fast", "group"));   // nobody grouped at D0
    }

    [Fact]
    public void ThePoolsNumberIsTheMiddlePlayersNotTheMostCrawls()
    {
        // One player with 30 quick crawls, two with 5 slow ones: each player is one voice.
        var crawls = Times("p1", 30, () => Crawl(25, 10)).Concat(Times("p2", 5, () => Crawl(25, 40))).Concat(Times("p3", 5, () => Crawl(25, 44))).ToList();
        var row = At(CommunityBuilder.Levels(crawls, [], Rules with { MinBandPlayers = 3 }), 25, "farmed", "solo");
        Assert.NotNull(row);
        Assert.InRange(row!.Minutes, 36, 46);
        Assert.True(row.Low < row.Minutes && row.Minutes <= row.High, $"middle half {row.Low}-{row.High} around {row.Minutes}");
    }

    [Fact]
    public void PlayFromBeforeThePatchSetsNoLevelsNumber()
    {
        // The same three players at level 30 on 11-09 (before the 11-10 patch) and at level 31 since.
        var crawls = new[] { "p1", "p2", "p3" }.SelectMany(p =>
            Times(p, 5, () => Crawl(30, 30, day: "2026-11-09")).Concat(Times(p, 5, () => Crawl(31, 30)))).ToList();
        var rows = CommunityBuilder.Levels(crawls, [], Rules);
        Assert.NotNull(At(rows, 31, "farmed", "solo"));
        Assert.Null(At(rows, 30, "farmed", "solo"));
    }

    [Fact]
    public void ALevelOnlyOnePlayerSharedHasNoNumber()
    {
        var crawls = Times("p1", 10, () => Crawl(12, 20))
            .Concat(new[] { "p1", "p2", "p3" }.SelectMany(p => Times(p, 5, () => Crawl(13, 20)))).ToList();
        var rows = CommunityBuilder.Levels(crawls, [], Rules);
        Assert.NotNull(At(rows, 13, "farmed", "solo"));
        Assert.Null(At(rows, 12, "farmed", "solo"));
    }

    [Fact]
    public void AReincarnatedPlayersMinutesAreReadAtRankZero()
    {
        // Rank 3 needs more XP a level than rank 0: the same 30 minutes for one level at rank 3 is fewer minutes at rank 0.
        var at0 = new[] { "p1", "p2" }.SelectMany(p => Times(p, 5, () => Crawl(22, 30))).ToList();
        var at3 = new[] { "p1", "p2" }.SelectMany(p => Times(p, 5, () => Crawl(22, 30, rank: 3))).ToList();
        var r0 = At(CommunityBuilder.Levels(at0, [], Rules), 22, "farmed", "solo");
        var r3 = At(CommunityBuilder.Levels(at3, [], Rules), 22, "farmed", "solo");
        Assert.NotNull(r0);
        Assert.NotNull(r3);
        Assert.True(r3!.Minutes < r0!.Minutes, $"rank 3 read as {r3.Minutes} min a level against {r0.Minutes} at rank 0");
    }

    [Fact]
    public void ThePublishedFileCarriesTheLevelsAndAnInstalledAppStillReadsIt()
    {
        var crawls = new[] { "p1", "p2", "p3" }.SelectMany(p => Times(p, 5, () => Crawl(20, 30))).ToList();
        var f = CommunityBuilder.Build(crawls, [], Rules, Now);
        Assert.NotNull(f.Levels);
        Assert.Contains(f.Levels!, r => r.Level == 20 && r.Difficulties == "farmed" && r.Play == "solo");
        // Fields are added, never given a new meaning: today's reader takes the file as before (schema 2, places of 49).
        var json = JsonSerializer.Serialize(f, CommunityBuilder.Json);
        Assert.Equal(2, f.Schema);
        Assert.NotNull(CommunityData.Parse(json));
    }

    [Fact]
    public void ARowHasItsMiddleHalfFromItsMinimumPlayersByDefaultAndTheConfigCanRaiseIt()
    {
        // The user, 12-05: pace isn't sensitive and sharing is opt-in, so the band follows the row's own minimum (min_players);
        // a page decides how many players it needs to draw one. min_band_players can still raise it.
        var two = new[] { "p1", "p2" }.Select((p, i) => Times(p, 5, () => Crawl(25, 20 + i * 10))).SelectMany(x => x).ToList();
        var three = two.Concat(Times("p3", 5, () => Crawl(25, 40))).ToList();
        var r2 = At(CommunityBuilder.Levels(two, [], new CommunityRules(MinPlayers: 2, MinCrawls: 5)), 25, "farmed", "solo");
        Assert.NotNull(r2);
        Assert.Equal(2, r2!.Players);
        Assert.NotNull(r2.Low);
        Assert.NotNull(r2.High);
        var r3 = At(CommunityBuilder.Levels(three, [], new CommunityRules(MinPlayers: 2, MinCrawls: 5, MinBandPlayers: 4)), 25, "farmed", "solo");
        Assert.NotNull(r3);
        Assert.InRange(r3!.Minutes, 27, 33);   // the median is there
        Assert.Null(r3.Low);
        Assert.Null(r3.High);
    }

    [Fact]
    public void AFileWithNoPlayCarriesNoLevelsAndNoZeros()
    {
        Assert.Empty(CommunityBuilder.Build([], [], Rules, Now).Levels!);
    }

    [Fact]
    public void PlayWithoutADifficultySetsNoLevelsRow()
    {
        var crawls = new[] { "p1", "p2", "p3" }.SelectMany(p => Times(p, 5, () => Crawl(20, 30, difficulty: 4) with { Difficulty = null })).ToList();
        Assert.Empty(CommunityBuilder.Levels(crawls, [], Rules));
    }
}
