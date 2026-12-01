using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>Below the cap, a farmed or grouped visit is judged by levels an hour too, in the beta (docs/specs/levels-judged-below-cap.md, rule 19).</summary>
public class LevelsJudgedBelowCapTests
{
    private static readonly DateTime T0 = new(2026, 11, 16, 18, 0, 0);
    private static readonly TrackerOptions Beta = new() { Routes = true }, Off = new();
    private static readonly int[] Farmed = [3, 4];
    private static int _n;

    private static LevelingSegment Seg(string place, int level = 40, double minutes = 15, bool grouped = false, bool earlier = true) =>
        new(place, "Kedge Keep", int.Parse(place[^1..]), earlier ? T0.AddHours(-1000 + ++_n) : T0.AddHours(++_n), level, minutes, 0.2, 10, 0, 0, 60, 0, 0, 2, "crawl",
            grouped ? 1 : 0, null)
        { VisitId = $"v{++_n}", KillLevels = 0.2, Completed = true, Refunded = true, Ended = true };

    private static Verdict Judge(TrackerOptions o, LevelingSegment run, List<LevelingSegment> here) => Verdicts.Judge(run, here, here, Farmed, o);

    private static (LevelingSegment Run, List<LevelingSegment> Here) SlowAtD4(int level = 40, bool grouped = false)
    {
        var earlier = Enumerable.Range(0, 3).Select(_ => Seg("Kedge Keep D4", level, 15, grouped)).ToList();
        var run = Seg("Kedge Keep D4", level, 30, grouped, earlier: false);   // twice the minutes for the same kills: slow
        return (run, [.. earlier, run]);
    }

    [Fact]
    public void ADFourVisitBelowTheCapIsJudgedByLevelsTooInTheBeta()
    {
        var (run, here) = SlowAtD4();
        var v = Judge(Beta, run, here);
        Assert.Equal(VisitKinds.Farming, v.Kind);
        Assert.NotNull(v.Farm);
        Assert.Equal("slow", v.Levels!.Pace.Verdict);
        Assert.Null(v.Pace);   // the leveling slot stays the leveling visits'
    }

    [Fact]
    public void AGroupedVisitBelowTheCapIsJudgedByLevelsToo()
    {
        var (run, here) = SlowAtD4(grouped: true);
        var v = Judge(Beta, run, here);
        Assert.Equal(VisitKinds.Grouped, v.Kind);
        Assert.Equal("slow", v.Levels!.Pace.Verdict);
    }

    [Fact]
    public void OffTheBetaAFarmedVisitIsJudgedByTheRateAlone()
    {
        var (run, here) = SlowAtD4();
        var v = Judge(Off, run, here);
        Assert.NotNull(v.Farm);
        Assert.Null(v.Levels);
    }

    [Fact]
    public void AtTheCapAFarmedVisitIsJudgedByTheRateAlone()
    {
        var (run, here) = SlowAtD4(level: 50);
        var v = Judge(Beta, run, here);
        Assert.NotNull(v.Farm);
        Assert.Null(v.Levels);
    }

    [Fact]
    public void TheUsualIsTheSamePlaceAndDifficultyOnlyAndAnEarlyRunHasNone()
    {
        var run = Seg("Kedge Keep D4", earlier: false);
        Assert.Equal("none", Judge(Beta, run, [run]).Levels!.Pace.Verdict);
        // Earlier visits at another difficulty or another place are not its usual.
        var elsewhere = Enumerable.Range(0, 4).Select(_ => Seg("Kedge Keep D3")).Concat(Enumerable.Range(0, 4).Select(_ => Seg("Kedge Keep D4") with { Place = "Other Place D4", Zone = "Other Place" })).ToList();
        Assert.Equal("none", Judge(Beta, run, [.. elsewhere, run]).Levels!.Pace.Verdict);
    }

    private static VisitStats Row(string id, int hour, double minutes, double? speed, string? pace) =>
        VisitStats.From(new Visit { Id = id, Zone = "Kedge Keep", BaseZone = "Kedge Keep", Difficulty = 4, Start = T0.AddHours(hour), LevelStart = 40, Closed = true }, T0.AddHours(hour).AddMinutes(minutes), Beta)
            with
        { ActiveMinutes = minutes, Leveled = speed == null ? null : new LeveledToo(pace!, speed, null, null, null) };

    [Fact]
    public void AStopCarriesItsLevelingSpeedAndCountsSlowRunsOnlyWhenNearUsual()
    {
        // Two runs of equal minutes at 0.9 and 0.8: the stop's speed is 0.85, at the edge, so its one slow run is counted.
        var rows = new List<VisitStats> { Row("b", 1, 10, 0.8, "slow"), Row("a", 0, 10, 0.9, "pace") };
        Stretches.Assign(rows, [], 50);
        Assert.All(rows, r => { Assert.Equal(0.85, r.StopLevelPace!.Speed!.Value, 6); Assert.Equal(1, r.StopLevelSlow); });

        // Below the edge the stop is slow as a whole: no count.
        var slow = new List<VisitStats> { Row("b", 1, 10, 0.7, "slow"), Row("a", 0, 10, 0.9, "pace") };
        Stretches.Assign(slow, [], 50);
        Assert.All(slow, r => Assert.Equal(0, r.StopLevelSlow));

        // No row with a leveling speed: no stop pace, no count.
        var none = new List<VisitStats> { Row("b", 1, 10, null, null), Row("a", 0, 10, null, null) };
        Stretches.Assign(none, [], 50);
        Assert.All(none, r => { Assert.Null(r.StopLevelPace); Assert.Equal(0, r.StopLevelSlow); });
    }

    [Fact]
    public void TheLevelingVerdictLandsBesideTheRateAndLeavesKillSpeedAlone()
    {
        var (run, here) = SlowAtD4();
        var st = VisitStats.From(new Visit { Id = "x", Zone = "Kedge Keep", BaseZone = "Kedge Keep", Difficulty = 4, Start = T0, LevelStart = 40, Closed = true }, T0.AddHours(1), Beta);
        var row = Verdicts.Apply(st, Judge(Beta, run, here));
        Assert.Equal("slow", row.Leveled!.Pace);
        Assert.NotNull(row.Leveled.KillSpeed);
        Assert.NotNull(row.FarmVerdict);
        Assert.Null(row.KillSpeed);   // the Kill speed tile and a relevel's pace read KillSpeed: farmed visits stay out of them
        Assert.Null(row.Pace);
        Assert.Null(KillSpeeds.Over([row]).Speed);
    }
}
