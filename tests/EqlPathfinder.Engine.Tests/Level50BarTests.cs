using EqlPathfinder.Engine.Tracking;
using Xunit;

namespace EqlPathfinder.Engine.Tests;

/// <summary>level-50-bar: level 50's bar from the kills that filled it (docs/specs/level-50-bar.md).</summary>
public class Level50BarTests
{
    [Fact]
    public void Level50sBarIsTheOneItsKillsMeasured() => Assert.Equal(1.12, XpBars.Growth(50), 6);
}
