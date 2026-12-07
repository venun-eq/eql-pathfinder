using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Live;

namespace EqlPathfinder.Engine.Tests;

/// <summary>Off the routes beta the overlay carries no route word, and a live farmed crawl below the cap still carries its levels verdict (docs/specs/overlay-rows.md).</summary>
public class OverlayOffBetaTests
{
    /// <summary>A finished D4 crawl at 36 (12 kills, then its completion), after the report's relevel.</summary>
    private static string[] D4Crawl() =>
        ["You have entered Kedge Keep 4 (Refined).", .. Enumerable.Repeat("You have slain a dread guard!", 12), "You have completed the Dungeon Crawl and earned reward loot!"];

    [Fact]
    public Task OffTheBetaTheOverlayIsNotOnRouteAndItsEtaHasNoNote() =>
        RouteOneAnswerTests.WithTheReportsRelevel(async (svc, options) =>
        {
            Assert.False(options.Routes);
            var snap = await svc.Query(s => s.BuildSnapshot());
            Assert.NotNull(snap.Journey?.EtaHours);
            Assert.False(snap.OnRoute);
            var eta = OverlayRows.Eta(snap.Journey, snap.OnRoute);
            Assert.Matches(@"^≈ \d+\.\d h to 50$", eta);
        }, []);

    [Fact]
    public Task OnTheBetaTheEtaSaysOnRoute() =>
        RouteOneAnswerTests.WithTheReportsRelevel(async (svc, options) =>
        {
            options.Routes = true;
            options.Route = new RoutePrefs { Choice = RoutePrefs.Balanced };
            var snap = await svc.Query(s => s.BuildSnapshot());
            Assert.True(snap.OnRoute);
            Assert.EndsWith(" h to 50 on route", OverlayRows.Eta(snap.Journey, snap.OnRoute));
        }, []);

    /// <summary>Fails if <c>levelsToo: true</c> leaves TrackerService.Judge: History's stay beta only, the overlay's never.</summary>
    [Fact]
    public Task ALiveFarmedCrawlBelowTheCapCarriesItsLevelsVerdictWithRoutesOff() =>
        RouteOneAnswerTests.WithTheReportsRelevel(async (svc, options) =>
        {
            Assert.False(options.Routes);
            var snap = await svc.Query(s => s.BuildSnapshot());
            Assert.Equal(4, snap.Current?.Difficulty);
            Assert.True(snap.Level < 50);
            Assert.NotNull(snap.Pace?.Levels);
            Assert.NotNull(snap.Next?.LastLevels);
        }, D4Crawl());
}
