using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>Pins what <see cref="XpBars.Fifth"/> gives pages today (percent of the landing level's bar, kills unpenalised), so a change under it cannot move a shown number.</summary>
public class XpBarsFifthTests
{
    [Fact]
    public void FifthIsAFifthOfTheKillsRawXpInTheLandingBarsPercent()
    {
        var kills = new Dictionary<int, double> { [10] = 50, [11] = 20 };
        Assert.Equal(0.2 * (50 * XpBars.Bar(10) + 20 * XpBars.Bar(11)) / XpBars.Bar(11), XpBars.Fifth(kills, 11), 9);
        Assert.Equal(0.2 * (50 * XpBars.Bar(10) + 20 * XpBars.Bar(11)) / XpBars.Bar(50), XpBars.Fifth(kills, 50), 9);
        Assert.Equal(10 + 4 * XpBars.Growth(11), XpBars.Fifth(kills, 10), 9);   // 20% of 50 in level 10, and 20% of 20 in level 11 at level 10's bar
        Assert.Equal(0, XpBars.Fifth(new Dictionary<int, double>(), 10));
    }
}
