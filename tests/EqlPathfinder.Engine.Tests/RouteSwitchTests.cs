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
        Assert.False((s with { Beta = false }).Routes);
    }
}
