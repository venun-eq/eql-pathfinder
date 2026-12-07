using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>The wiring from the tracker to the race by levels (docs/specs/relevel-race-by-levels.md): behind the beta, from the relevel on now.</summary>
public class LevelRaceWiringTests
{
    private static readonly RoutePrefs Balanced = new() { Choice = RoutePrefs.Balanced };

    private static Task<JsonNode> PageOf(TrackerService svc) =>
        svc.Query(s => (JsonNode)RoutePreviewAndUseTests.Node(PageData.Build(s, null, new CampaignPlan(), PageDataTests.Settings() with { Beta = true, OnBetaBuild = true }, null, t => t.RouteInForce(Balanced), Balanced)));

    [Fact]
    public Task OnTheBetaTheRelevelOnNowIsRacedFromItsFirstLevel() =>
        RouteOneAnswerTests.WithTheReportsRelevel(async (svc, options) =>
        {
            options.Routes = true;
            options.Route = Balanced;
            var reinc = (await PageOf(svc))["reinc"]!;
            var race = reinc["levelRace"];
            Assert.NotNull(race);
            Assert.Equal("RNG/ENC/BST", (string)race!["trio"]!);
            Assert.False((bool)race["done"]!);
            Assert.Equal((int)race["from"]!, (int)race["you"]![0]!["level"]!);
            Assert.Equal(0, (double)race["you"]![0]!["hours"]!);
            Assert.NotNull(reinc["levelRaceBetween"]);
            // Home's own: sent when the journey it draws started at the race's first level (here both at 35)
            Assert.Equal((int)race["from"]!, (int)reinc["levelRaceHome"]!["from"]!);
            Assert.Equal((int)race["from"]!, (int)reinc["journeys"]![0]!["levelFrom"]!);
            // Campaign's cap-day count reads the sum of typical at every level (Queries.cs: Between(...).Hours, times each run's XP). This fixture has no cap day
            // (no next cap that is owned), so there is no count to compare: it must stay null rather than read the old whole-relevel typical.
            Assert.NotNull(reinc["campaign"]);
            Assert.Null(reinc["campaign"]!["capDeadline"]);
        });

    [Fact]
    public async Task OffTheBetaThePagesAreToldNothingOfIt()
    {
        using var routesOff = RouteSwitch.Try(false);
        await RouteOneAnswerTests.WithTheReportsRelevel(async (svc, options) =>
        {
            var reinc = (await svc.Query(s => (JsonNode)RoutePreviewAndUseTests.Node(PageData.Build(s, null, new CampaignPlan(), PageDataTests.Settings()))))["reinc"]!;
            Assert.Null(reinc["levelRace"]);
            Assert.Null(reinc["levelRaceBetween"]);
            Assert.Null(reinc["levelRaceHome"]);
        });
    }
}
