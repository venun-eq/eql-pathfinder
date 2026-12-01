using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>One "even" (docs/specs/even-and-durations.md): a difference is even when it rounds to 0 whole minutes, under 30 seconds either way.</summary>
public class EvenTests
{
    [Theory]
    [InlineData(29, "even")]
    [InlineData(-29, "even")]
    [InlineData(0, "even")]
    [InlineData(31, "ahead")]
    [InlineData(-31, "behind")]
    [InlineData(40, "ahead")]
    public void ADifferenceIsEvenUnderThirtySecondsEitherWay(double seconds, string way) => Assert.Equal(way, Rates.Way(seconds / 60));

    [Fact]
    public void NoDifferenceHasNoWay() => Assert.Null(Rates.Way(null));

    [Fact]
    public void EachDifferenceTheEngineSendsCarriesItsWay()
    {
        Assert.Equal("behind", new BandStretch("Hate", 4, 21, 28, 1, 1, -0.7, false, [], [], 1).Way);   // 40 s behind
        Assert.Equal("even", new BandStretch("Hate", 4, 21, 28, 1, 1, 0.4, false, [], [], 1).Way);
        Assert.Null(new BandStretch("Hate", 4, 21, 28, 1, null, null, false, [], [], 1).Way);
        Assert.Equal("ahead", new BandVerdict([], 0.9, [], 1, 1).Way);
        Assert.Equal("behind", new RaceSplit(38, 6.9, true, 7.1, 1.0 / 60 * 40).Way);   // + is slower
        Assert.Equal("even", new RaceSplit(38, 6.9, true, 7.1, 0.2 / 60).Way);
    }

    [Fact]
    public void AnAskAlternativeIsEvenWithTheRouteWhenItsMinutesRoundToTheSame()
    {
        Assert.Equal("even", EqlPathfinder.Engine.Pages.AskAlternative.WayAgainst(65.2, 65.0));
        Assert.Equal("behind", EqlPathfinder.Engine.Pages.AskAlternative.WayAgainst(132, 65));
        Assert.Equal("ahead", EqlPathfinder.Engine.Pages.AskAlternative.WayAgainst(50, 65));
    }

    [Fact]
    public void TheTokenAndSwitchWordsUseDecimalHoursFromAnHour()
    {
        Assert.Equal("+1.1 h for the token", RouteWords.TokenLine(1 + 5 / 60.0, 0.2));
        Assert.Equal("+1.1 h", RouteWords.SwitchWords(1 + 5 / 60.0));
        Assert.Equal("1.5 h quicker", RouteWords.SwitchWords(-1.5));
    }
}
