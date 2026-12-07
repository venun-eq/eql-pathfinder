using EqlPathfinder.Engine.Pages;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Routes turn on in one place (docs/specs/routes-one-gate.md): the page data's settings.routes. Join the beta alone
/// turns them on, on the regular builds that ship (docs/specs/routes-follow-beta.md).
/// </summary>
public class RouteSwitchTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]     // Join the beta, on a regular build: on (report #41)
    [InlineData(false, true, true)]     // routes for everyone: on for all
    [InlineData(true, true, true)]
    public void RoutesAreOnForTheBetaOrForEveryone(bool beta, bool forEveryone, bool expected) =>
        Assert.Equal(expected, RouteSwitch.On(beta, forEveryone));

    [Fact]
    public void PageSettingsCarryTheSwitch()
    {
        var s = PageDataTests.Settings();
        Assert.Equal(RouteSwitch.On(s.Beta), s.Routes);
        Assert.True((s with { Beta = true, OnBetaBuild = false }).Routes);
        using var off = RouteSwitch.Try(false);
        Assert.False((s with { Beta = false }).Routes);
    }

    /// <summary>1.0 (release-1-0): routes are on for every player, and the one line set back to false gives today's beta-off pages.</summary>
    [Fact]
    public void RoutesAreOnForEveryoneAt10AndOneLineTakesItBack()
    {
        var s = PageDataTests.Settings() with { Beta = false };
        Assert.True(RouteSwitch.ForEveryone);
        Assert.True(s.Routes);
        Assert.True(s.RoutesForEveryone);
        using (RouteSwitch.Try(false))
        {
            Assert.False(RouteSwitch.ForEveryone);
            Assert.False(s.Routes);
            Assert.False(s.RoutesForEveryone);
            Assert.True((s with { Beta = true }).Routes);
        }
        Assert.True(s.Routes);
    }
}
