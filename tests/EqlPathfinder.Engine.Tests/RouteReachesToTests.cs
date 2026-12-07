using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/kunark-card-level-between.md: the level the route's hours run to and the level "no hours yet" starts at are one level, the one the
/// legs end at. A gap at level L is the step L → L+1, so the first gap is where the hours stop.
/// </summary>
public class RouteReachesToTests
{
    /// <summary>Kunark's first night: numbers for 50 → 52 only, the cap at 55.</summary>
    private static RouteAnswer Kunark() => RouteAnswers.RouteFor(new RouteInputs
    {
        From = 50,
        To = 55,
        FarmRate = 50,
        Farmed = [3, 4],
        CellsRevision = "kunark-first-night",
        Cells = [new RouteCell(50, 1, "Kedge Keep D1", 0.2, 60, 5, 0, 1), new RouteCell(51, 1, "Kedge Keep D1", 0.2, 60, 5, 0, 1)],
        Choice = RoutePrefs.Fastest,
    });

    [Fact]
    public void TheHoursRunToTheLevelTheLegsEndAt()
    {
        var a = Kunark();
        Assert.Equal(52, a.Route.Plan.Legs[^1].To);
        Assert.Equal(52, a.ReachesTo);
    }

    [Fact]
    public void NoHoursYetStartsWhereTheHoursStop()
    {
        var toGo = Kunark().Ahead(1);
        Assert.Equal((52, 52, 55), (toGo.ReachesTo, toGo.NoHoursFrom, toGo.NoHoursTo));
    }

    [Fact]
    public void BandCompareNamesTheSameLevel()
    {
        var a = Kunark();
        var ahead = BandCompare.Ahead(a.Route.Plan);
        Assert.Equal((52, 55), (ahead.NoHoursFrom, ahead.NoHoursTo));
    }
}
