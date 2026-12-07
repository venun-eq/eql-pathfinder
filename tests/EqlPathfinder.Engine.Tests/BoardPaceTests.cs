using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>docs/specs/plan-leveling-board.md: the board's pace from the relevels' curves, per XP.</summary>
public class BoardPaceTests
{
    private static Journey J(string trio, int rank, params (double Hours, double Level)[] curve)
    {
        var at = new DateTime(2026, 11, 1);
        return new Journey(trio, trio, "Human", at, at, at.AddHours(10), 1, 50, true, 10, 10, 3, 100, 0, 0, 0, rank, [], null, null, null,
            curve.Select(c => new CurvePoint(c.Hours, c.Level)).ToList());
    }

    [Fact]
    public void HoursAtALevelAreReadAlongTheCurveAndDividedByThatLevelsMultiplier()
    {
        // 1 → 3 in 4 hours (2 each), at rank 10: the multiplier is 2, so 1 h per XP at each level.
        var table = BoardPace.Of([J("A/B/C", 10, (0, 1), (4, 3))], null, 55);
        var p = table.At("A/B/C", 1)!;
        Assert.Equal(1.0, p.Hours, 6);
        Assert.Equal(PaceSource.Trio, p.Source);
        Assert.Null(table.At("A/B/C", 3));
    }

    [Fact]
    public void AnotherTriosLevelIsYoursOnlyFromThreeRelevelsThenSharedThenNothing()
    {
        var js = Enumerable.Range(0, 3).Select(_ => J("A/B/C", 0, (0, 1), (2, 2))).ToList();
        var shared = new double?[56];
        shared[1] = 9;
        shared[5] = 7;
        var table = BoardPace.Of(js, shared, 55);
        Assert.Equal((2.0, PaceSource.You), (table.At("X/Y/Z", 1)!.Hours, table.At("X/Y/Z", 1)!.Source));
        Assert.Equal(PaceSource.Shared, table.At("X/Y/Z", 5)!.Source);
        Assert.Null(table.At("X/Y/Z", 6));
        // Two relevels are not enough to be "yours": players who share fill in.
        Assert.Equal(PaceSource.Shared, BoardPace.Of(js.Take(2).ToList(), shared, 55).At("X/Y/Z", 1)!.Source);
    }

    [Fact]
    public void YourPaceAtALevelIsYourLastFiveRelevelsThere()
    {
        // Five old relevels at 10 h a level, then five recent ones at 2 h: the (i) promises the last 5, so 2 h, not the median of all ten.
        var old = Enumerable.Range(0, 5).Select(i => J("A/B/C", 0, (0, 1), (10, 2)) with { Start = new DateTime(2026, 10, 1).AddDays(i) });
        var recent = Enumerable.Range(0, 5).Select(i => J("D/E/F", 0, (0, 1), (2, 2)) with { Start = new DateTime(2026, 11, 20).AddDays(i) });
        var p = BoardPace.Of([.. recent, .. old], null, 55).At("X/Y/Z", 1)!;
        Assert.Equal((2.0, PaceSource.You), (p.Hours, p.Source));
    }
}
