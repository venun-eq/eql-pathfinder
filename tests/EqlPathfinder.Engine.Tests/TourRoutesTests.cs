using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>The numbers on the tour's three cards (docs/specs/routes-words-pass.md line 5): the routes solved from the players who share alone, at no XP penalty, from 1 to the highest level they cover.</summary>
public class TourRoutesTests
{
    private static List<RouteCell> Cells(int top) =>
        Enumerable.Range(1, top).SelectMany(l => new[]
        {
            new RouteCell(l, 4, "Befallen D4", 0.30, 120, 0, 5, 0),
            new RouteCell(l, 2, "Kedge Keep D2", 0.20, 40, 0, 5, 0),
        }).ToList();

    [Fact]
    public void ThreeChoicesAreSolvedFromOneToTheHighestLevelCovered()
    {
        var t = Assert.IsType<TourRoutes>(TourRoutes.Of(Cells(49), [3, 4]));
        Assert.Equal(50, t.To);
        Assert.Equal([RoutePrefs.MostMotes, RoutePrefs.Balanced, RoutePrefs.Fastest], t.Choices.Select(c => c.Choice));
        Assert.All(t.Choices, c => { Assert.True(c.Hours > 0); Assert.True(c.T5 > 0); });
        Assert.True(t.Choices[0].T5 >= t.Choices[2].T5);          // most motes earns the most Major-eq
        Assert.True(t.Choices[2].Hours <= t.Choices[0].Hours);    // fastest takes the least time
    }

    [Fact]
    public void TheHighestLevelIsTheEngines_NotALiteral() => Assert.Equal(40, TourRoutes.Of(Cells(39), [3, 4])!.To);

    [Fact]
    public void NoCommunityOrALevelWithNoNumbersGivesNothing()
    {
        Assert.Null(TourRoutes.Of([], [3, 4]));
    }

    /// <summary>A level with no numbers ends the route there, and the foot's "levels 1–N" says so: the numbers never leave a level out.</summary>
    [Fact]
    public void ALevelWithNoNumbersEndsTheRouteBeforeIt() => Assert.Equal(20, TourRoutes.Of(Cells(49).Where(c => c.Level != 20).ToList(), [3, 4])!.To);
}
