using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// One level and one time to go (docs/specs/level-one-answer.md): the open relevel's level is one number that Home's hero, its
/// splits, the race, Up next, Ask's answer, the overlay and Campaign all read, and its hours to go are Home's. The case is
/// route-one-answer's relevel (RNG/ENC/BST at 36 after one crawl), then a ding outside an instance that only the loadout saw.
/// </summary>
public class LevelOneAnswerTests
{
    private static readonly string[] DingOutside = ["You have gained a level! Welcome to level 37!"];
    private static readonly RoutePrefs Balanced = new() { Choice = RoutePrefs.Balanced };

    private static double Num(JsonNode? n) => n?.GetValue<double>() ?? double.NaN;

    private static Task OnTheBeta(string[] after, Func<TrackerService, JsonNode, Task> body) =>
        RouteOneAnswerTests.WithTheReportsRelevel(async (svc, options) =>
        {
            options.Routes = true;
            options.Route = Balanced;
            var data = await svc.Query(s => RoutePreviewAndUseTests.Node(PageData.Build(s, null, new CampaignPlan(), PageDataTests.Settings() with { Beta = true, OnBetaBuild = true }, null, t => t.RouteInForce(Balanced), Balanced)));
            await body(svc, data);
        }, after);

    /// <summary>The level every view of the open relevel shows, as each one's data carries it.</summary>
    [Fact]
    public Task EveryViewReadsTheOpenRelevelsOneLevel() => OnTheBeta(DingOutside, async (svc, data) =>
    {
        var reinc = data["reinc"]!;
        int level = (int)reinc["homeNow"]!["now"]!["level"]!;
        Assert.Equal(37, level);   // the ding the loadout saw is the level: it's the furthest the relevel is known to have reached
        var j = reinc["journeys"]![(int)reinc["homeNow"]!["now"]!["journeyIndex"]!]!;
        Assert.Equal(level, (int)j["level"]!);                                            // the hero, Up next and the parked rows
        Assert.Equal(level, (int)Math.Floor(Num(reinc["journeyRaces"]!["now"]!["now"]!["level"])));   // the race and Splits
        Assert.Equal(level, (int)reinc["bandHome"]!["level"]!);
        Assert.Equal(level, (int)data["route"]!["from"]!);                               // Ask's route starts there
        Assert.Equal(level, (int)reinc["home"]!["level"]!);                              // Ask's level answer on Home
        var snap = await svc.Query(s => s.BuildSnapshot());
        Assert.Equal(level, snap.Journey!.Level);                                         // the overlay's header
    });

    /// <summary>Time to go: with the routes on, the hours Home says are the hours the overlay and Campaign say, and the relevel's own.</summary>
    [Fact]
    public Task HomesTimeToGoIsTheOverlaysAndCampaigns() => OnTheBeta([], async (svc, data) =>
    {
        var reinc = data["reinc"]!;
        double home = Num(reinc["bandHome"]!["toGo"]!["hours"]);
        Assert.True(home > 0);
        var j = reinc["journeys"]![(int)reinc["homeNow"]!["now"]!["journeyIndex"]!]!;
        Assert.Equal(home, Num(j["etaHours"]), 6);
        var snap = await svc.Query(s => s.BuildSnapshot());
        Assert.Equal(home, snap.Journey!.EtaHours!.Value, 6);
    });

    /// <summary>Off the beta nothing moves: the relevel's hours to go are its finished relevels' model, as before.</summary>
    [Fact]
    public Task OffTheBetaTheModelsHoursStay() => RouteOneAnswerTests.WithTheReportsRelevel(async svc =>
    {
        var journeys = await svc.Query(s => s.Journeys());
        var open = journeys.First(x => !x.Done);
        var snap = await svc.Query(s => s.BuildSnapshot());
        Assert.Equal(open.EtaHours, snap.Journey!.EtaHours);
    });

    private static Journey Open(string race, int daysIn, int levelNow) =>
        new("RNG/ENC/BST", "BST/ENC/RNG", race, new DateTime(2026, 11, 1).AddDays(daysIn), new DateTime(2026, 11, 1).AddDays(daysIn), new DateTime(2026, 11, 2).AddDays(daysIn), 1, levelNow, false, 10, 12, 3, 100, 0, 0, 0, 0,
            [], null, null, null, []);

    /// <summary>
    /// Two open relevels of one trio, the parked one newer (an Ogre started after the Troll you are on): the loadout's level goes to
    /// the Troll you are on, and with the race unknown to neither (not a guess); the one rule is HomeState's.
    /// </summary>
    [Fact]
    public void TheLoadoutsLevelGoesToTheRelevelItsRaceIsOn()
    {
        List<Journey> journeys = [Open("Ogre", 2, 33), Open("Troll", 1, 33)];   // newest first
        var racing = TrackerService.WithLoadoutLevel(journeys, 37, "RNG/ENC/BST", "Troll", 50, new Roster(), null, []);
        Assert.Null(racing[0].LoadoutLevel);
        Assert.Equal(37, racing[1].LoadoutLevel);
        var unknown = TrackerService.WithLoadoutLevel(journeys, 37, "RNG/ENC/BST", null, 50, new Roster(), null, []);
        Assert.All(unknown, j => Assert.Null(j.LoadoutLevel));
        var only = TrackerService.WithLoadoutLevel([journeys[0]], 37, "RNG/ENC/BST", null, 50, new Roster(), null, []);
        Assert.Equal(37, only[0].LoadoutLevel);
    }

    /// <summary>
    /// Campaign's leveling row is the open relevel's level and the journey's hours (the journey Home and the overlay read): the plan
    /// row needs a relevel with a race reincarnation line the shared log does not have, so the row builder is given one directly.
    /// </summary>
    [Fact]
    public void CampaignsLevelingRowReadsTheRelevelsLevelAndHours()
    {
        var at = new DateTime(2026, 11, 20, 12, 0, 0);
        string[] trio = ["RNG", "ENC", "BST"];
        var journey = Open("Ogre", 0, 33) with { EtaHours = 4.25, EtaTo = 50 };
        var plan = new CampaignPlan { Loadouts = [new CampaignLoadout { Race = "Ogre", Classes = [.. trio], Times = 1 }], Since = at.AddDays(-1) };
        var relevel = new Relevel("RNG/ENC/BST", "BST/ENC/RNG", "Ogre", at, 37, false, journey, 0, 1, at);
        var classes = ClassNames.All.Select(c => c.Abbrev).ToDictionary(c => c, _ => 0);
        var races = ClassNames.Races.ToDictionary(r => r, _ => 0);
        var view = Campaign.Evaluate(plan, classes, races, [new ReincarnationEvent(at, "Ogre", trio)], [relevel]);
        var row = view.Runs.Single(r => r.State == "leveling");
        Assert.Equal(37, row.Level);
        Assert.Equal(4.25, row.EtaHours);
        Assert.Equal(50, row.EtaTo);
    }
}
