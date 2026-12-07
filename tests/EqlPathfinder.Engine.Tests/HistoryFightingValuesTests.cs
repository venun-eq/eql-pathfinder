using System.Text.Json;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Combat;
using EqlPathfinder.Engine.Parsing;
using EqlPathfinder.Engine.Sharing;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>The engine values History's new cells read, and the count's guards (docs/specs/history-fighting-time.md, Decisions 3, 5, 7).</summary>
public class HistoryFightingValues
{
    private static readonly DateTime T0 = new(2026, 11, 16, 18, 0, 0);
    private static (int At, string Body) L(int at, string body) => HistoryFightingCountTests.L(at, body);

    private static Visit Crawl(int kills, long damage, long taken, double fightSeconds, bool meter, bool finished = false)
    {
        var v = new Visit { Id = "v", Zone = "Kedge Keep", BaseZone = "Kedge Keep", Difficulty = 4, Start = T0, ActiveSeconds = 1026, Kills = kills, KillPercent = kills * 2, Completed = finished, Closed = true, ExitedAt = T0.AddMinutes(17.1) };
        v.Damage.Total = damage; v.Damage.Taken = taken; v.Damage.FightSeconds = fightSeconds;
        if (meter) v.Damage.FightRule = DamageTally.MeterRule;
        for (int i = 0; i < kills; i++) v.KillTimes.Add(T0.AddSeconds((i + 1) * 1026.0 / (kills + 1)));
        v.Damage.ByAbility = new() { ["a"] = 5, ["b"] = 4, ["c"] = 3, ["d"] = 2, ["e"] = 1 };
        return v;
    }

    private static VisitStats Stats(Visit v) => VisitStats.From(v, T0.AddMinutes(17.1), new TrackerOptions());

    [Fact]
    public void BetweenSecondsAreActiveOutsideFightsOverTheKills()
    {
        var s = Stats(Crawl(40, 240_000, 5880, 588, true));
        Assert.Equal((s.ActiveMinutes - 9.8) * 60 / 40, s.BetweenSeconds!.Value, 6);
        Assert.Null(Stats(Crawl(40, 0, 0, 0, true)).BetweenSeconds);
    }

    [Fact]
    public void TakenPerSecondIsDamageTakenOverFightingAndBlankWithNoFighting()
    {
        Assert.Equal(10, Stats(Crawl(40, 240_000, 5880, 588, true)).TakenPerSecond!.Value, 6);
        Assert.Null(Stats(Crawl(40, 0, 0, 0, true)).TakenPerSecond);
        Assert.Null(Stats(Crawl(3, 50_000, 900, 120, true)).TakenPerSecond);   // under the rate rule's kills: a dash
    }

    [Fact]
    public void ATallyWithoutTheMetersRuleIsTheOldCountAndHasTopFourAbilities()
    {
        Assert.True(Stats(Crawl(40, 240_000, 5880, 588, false)).FightOldCount);
        var s = Stats(Crawl(40, 240_000, 5880, 588, true));
        Assert.False(s.FightOldCount);
        Assert.Equal(["a", "b", "c", "d"], s.TopAbilities.Select(x => x.Key));
        Assert.False(Stats(Crawl(40, 0, 0, 0, true)).FightOldCount);
    }

    private static LevelingSegment Seg(int level, int minutes, double? dps, string id, bool grouped = false) =>
        new("Kedge Keep D2", "Kedge Keep", 2, T0.AddDays(minutes), level, 30, 1, 0, 0, 0, 40, 0, 0, 0, "crawl", grouped ? 1 : 0, null) { VisitId = id, Completed = true, FightDps = dps };

    [Fact]
    public void FightDpsUsualIsTheMedianOfEarlierVisitsHereWithinTwoLevelsLeavingOutOldCountsAndFarLevels()
    {
        var run = Seg(38, 10, 400, "now");
        var u = FightUsual.For(run, [Seg(36, 1, 300, "a"), Seg(37, 2, 360, "b"), Seg(40, 3, 420, "c"), Seg(38, 4, null, "old"), Seg(45, 5, 900, "far"), Seg(38, 20, 999, "later")])!;
        Assert.Equal(360, u.Dps);
        Assert.Equal(3, u.Runs);
        Assert.Equal("levels 36–40", u.Levels);
        Assert.Null(FightUsual.For(run, [Seg(36, 1, 300, "a"), Seg(37, 2, 360, "b")])!.Dps);   // no usual under 3
        Assert.Null(FightUsual.For(run, [Seg(36, 1, 300, "a"), Seg(37, 2, 360, "b"), Seg(38, 3, 400, "g", true)])!.Dps);   // grouped apart from solo
    }

    private static PathfinderEngine Feed(PathfinderEngine? e, IEnumerable<(int At, string Body)> lines)
    {
        e ??= new PathfinderEngine("Standin", new TrackerOptions(), new TrackerTests.Sink());
        foreach (var (at, body) in lines)
            e.ProcessLine($"[{T0.AddSeconds(at).ToString("ddd MMM dd HH:mm:ss yyyy", System.Globalization.CultureInfo.InvariantCulture)}] {body}");
        return e;
    }

    private static (int, string)[] Open() => [L(-60, "You have gained a level! Welcome to level 30!"), L(0, "You have entered Nektropos Castle 4 (Refined).")];

    [Fact]
    public void ARestartMidFightGivesTheSameSecondsAsReadingOnThrough()
    {
        (int, string)[] first = [.. Open(), .. HistoryFightingCountTests.Hits("a ghoul", 10, 13), L(14, "A ghoul hits YOU for 40 points of damage.")];
        (int, string)[] rest = [.. HistoryFightingCountTests.Hits("a ghoul", 16, 19), .. HistoryFightingCountTests.Kill(19, "a ghoul"), .. HistoryFightingCountTests.Hits("a skeleton", 26, 29)];
        var whole = Feed(Feed(null, first), rest);
        var saved = Feed(null, first);
        var back = new PathfinderEngine("Standin", new TrackerOptions(), new TrackerTests.Sink(), JsonSerializer.Deserialize<EngineState>(JsonSerializer.Serialize(saved.State))!);
        Feed(back, rest);
        Assert.Equal(whole.State.Current!.Damage.FightSeconds, back.State.Current!.Damage.FightSeconds);
        Assert.True(back.State.Current.Damage.FightSeconds > 10);
    }

    [Fact]
    public void AMissOpensTheFightAndAMobsMissOnYouDoesToo_AndAGroupMembersHitsChangeNothing()
    {
        (int, string)[] miss = [L(8, "You try to crush a ghoul, but miss!"), .. HistoryFightingCountTests.Hits("a ghoul", 10, 13), .. HistoryFightingCountTests.Kill(13, "a ghoul")];
        Assert.Equal(HistoryFightingCountTests.Meter(miss), HistoryFightingCountTests.History(miss));
        (int, string)[] mobMiss = [L(8, "A ghoul tries to hit YOU, but YOU dodge!"), .. HistoryFightingCountTests.Hits("a ghoul", 10, 13), .. HistoryFightingCountTests.Kill(13, "a ghoul")];
        Assert.Equal(HistoryFightingCountTests.Meter(mobMiss), HistoryFightingCountTests.History(mobMiss));
        (int, string)[] solo = [.. HistoryFightingCountTests.Hits("a ghoul", 10, 13), .. HistoryFightingCountTests.Kill(13, "a ghoul")];
        (int, string)[] grouped = [L(2, "Bobby crushes a ghoul for 90 points of damage."), L(3, "Bobby crushes a ghoul for 90 points of damage."), .. solo, L(20, "Bobby crushes a skeleton for 90 points of damage.")];
        Assert.Equal(HistoryFightingCountTests.History(solo), HistoryFightingCountTests.History(grouped));
    }

    [Fact]
    public void ALineOnlyTheClockReadsRaisesNeitherEventsNorEventLine()
    {
        var e = Feed(null, Open());
        int seen = 0; e.EventLine = (_, _) => seen++;
        long events = e.Events;
        Feed(e, [L(5, "You try to crush a ghoul, but miss!"), L(6, "Bobby crushes a ghoul for 90 points of damage.")]);
        Assert.Equal(0, seen);
        Assert.Equal(events, e.Events);
    }

    [Fact]
    public void AnOldTallyIsSentAsFightSecondsWithItsHashUnchangedAndANewOneAsFightingSeconds()
    {
        string Json(SharedDamage d) => JsonSerializer.Serialize(d, ShareClient.Json);
        var old = new SharedDamage(10, 5, 0, new Dictionary<string, long>(), new Dictionary<string, long>());
        Assert.DoesNotContain("fightingSeconds", Json(old));
        Assert.Contains("\"fightSeconds\":5", Json(old));
        var fresh = new SharedDamage(10, null, 0, new Dictionary<string, long>(), new Dictionary<string, long>(), 5);
        Assert.Contains("\"fightingSeconds\":5", Json(fresh));
        Assert.DoesNotContain("fightSeconds", Json(fresh));
    }

    [Fact]
    public void TheBuilderSendsAnOldTalliesSecondsAsFightSecondsAndANewOnesAsFightingSeconds()
    {
        var e = new PathfinderEngine("Standin", new TrackerOptions(), new TrackerTests.Sink());
        Visit Old = Crawl(40, 240_000, 5880, 588, false), New = Crawl(40, 240_000, 5880, 588, true);
        Old.Id = "old"; New.Id = "new"; New.Start = T0.AddHours(1); New.ExitedAt = New.Start.AddMinutes(17.1);
        var p = ShareBuilder.Build("1.0", "oggok", "Standin", [1, 2, 3], [Old, New], [], [], [], e.State, new TrackerOptions());
        Assert.Equal(2, p.Crawls.Count);
        var (o, n) = (p.Crawls[0].Damage, p.Crawls[1].Damage);
        Assert.Equal((588.0, (double?)null), (o.FightSeconds ?? -1, o.FightingSeconds));
        Assert.Equal((null, 588.0), (n.FightSeconds, n.FightingSeconds));
    }

    [Fact]
    public void TheEngineWorksOutTheAbilitySharesTheFightingShareTheUsualPercentAndTheCapSide()
    {
        var s = Stats(Crawl(40, 15, 5880, 588, true));   // abilities 5 4 3 2 1 of 15 damage: the top four leave the 1
        Assert.Equal([("a", 33), ("b", 27), ("c", 20), ("d", 13)], s.AbilityPercents.Select(a => (a.Key, a.Value)).ToList());
        Assert.Equal(7, s.OtherAbilityPercent);
        Assert.Equal((int)Math.Round(588 / 60.0 / s.ActiveMinutes * 100, MidpointRounding.AwayFromZero), s.FightingPercent);
        Assert.Equal(108, s.WithUsual(s.FightDps!.Value / 1.08, 6, "levels 36–40").FightUsualPercent);
        Assert.Null(s.WithUsual(null, 2, "").FightUsualPercent);
        Assert.Empty(Stats(Crawl(40, 0, 0, 0, true)).AbilityPercents);
        Assert.Null(Stats(Crawl(40, 0, 0, 0, true)).FightingPercent);
        VisitStats Row(string gain, int day) => Stats(Crawl(5, 100, 0, 60, true)) with { Gain = gain, Start = T0.AddDays(day) };
        Assert.True(VisitStats.NewestBelowCap([]));
        Assert.True(VisitStats.NewestBelowCap([Row("bar", 0), Row("levels", 1)]));   // the newest decides
        Assert.False(VisitStats.NewestBelowCap([Row("levels", 0), Row("bar", 1)]));
        Assert.False(VisitStats.NewestBelowCap([Row("lost", 2), Row("levels", 1)]));
    }
}
