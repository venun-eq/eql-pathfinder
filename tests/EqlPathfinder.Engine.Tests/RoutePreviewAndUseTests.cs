using System.Text.Json;
using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Ask's pick, its preview and Use this route, and Home following the route that was used
/// (docs/specs/route-preview-and-use.md, reports #29 and #30).
/// </summary>
public class RoutePreviewAndUseTests
{
    private static readonly DateTime Now = new(2026, 11, 25, 12, 0, 0);

    private static string Stamp(DateTime t) => t.ToString("ddd MMM dd HH:mm:ss yyyy", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// A log with a relevel open now and a crawl on it (so Home has a relevel to judge), and an older relevel by another
    /// trio (so the model has numbers): JourneyRaceWiringTests' shape. Runs <paramref name="body"/> on the started service.
    /// </summary>
    internal static async Task WithARelevelOn(Func<TrackerService, Task> body)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-rpu-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var log = Path.Combine(dir, "eqlog_Venun_oggok.txt");
        var t0 = Now.AddHours(-5);
        string L(double m, string text) => $"[{Stamp(t0.AddMinutes(m))}] {text}";
        var lines = new List<string>();
        void Relevel(double at, string[] classes, string trio)
        {
            foreach (var c in classes) lines.Add(L(at, $"You have gained the ability \"Class Reincarnation: {c}\" at a cost of 0 ability points."));
            lines.Add(L(at + 1, $"[20 {trio}] Venun (Ogre) ZONE: Befallen"));
            lines.Add(L(at + 2, "You have entered Befallen 1 (Refined)."));
            for (int k = 0; k < 24; k++) { lines.Add(L(at + 3 + k * 0.5, "You gain experience! (3.000%)")); lines.Add(L(at + 3 + k * 0.5, "You have slain a lava guardian!")); }
            lines.Add(L(at + 10, "You have gained a level! Welcome to level 21!"));
            lines.Add(L(at + 17, "You have completed the Dungeon Crawl and earned reward loot!"));
        }
        Relevel(0, ["Monk", "Paladin", "Druid"], "MNK/PAL/DRU");
        Relevel(120, ["Warrior", "Cleric", "Ranger"], "WAR/CLR/RNG");
        lines.Add(L(300, "[21 WAR/CLR/RNG] Venun (Ogre) ZONE: Befallen"));
        File.WriteAllLines(log, lines);
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", log, [log]), new TrackerOptions { Expansions = [new("Classic", DateTime.MinValue, 50)] }, new FixedClock(Now));
            await svc.ImportHistoryAsync();
            svc.Start();
            await body(svc);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    internal static JsonObject Node(object? o) => JsonSerializer.SerializeToNode(o, PageJson.Options)?.AsObject() ?? new JsonObject();

    /// <summary>The page data as the window builds it on the beta with <paramref name="saved"/> used (MainWindow.Refresh): through PageData, so Home's card gets the saved choice too.</summary>
    internal static object BetaPageData(TrackerService s, RoutePrefs? saved) =>
        PageData.Build(s, null, new CampaignPlan(), PageDataTests.Settings() with { Beta = true, OnBetaBuild = true }, null, t => t.RouteInForce(saved), saved);

    private static string Key(string choice) => $"{{\"choice\":\"{choice}\",\"switchLevel\":null,\"pins\":[],\"fitToken\":true}}";

    /// <summary>
    /// #29: every pick on Ask's cards is answered with the key it was asked with, so the page stops "Working it out…".
    /// The window hands the engine the message as posted, and reads nothing of it after the engine's turn.
    /// </summary>
    [Fact]
    public Task EveryPickIsAnsweredWithItsKeyAndItsRoute() => WithARelevelOn(async svc =>
    {
        var message = $"{{\"type\":\"routePreview\",\"route\":{Key(RoutePrefs.MostMotes)},\"key\":{JsonSerializer.Serialize(Key(RoutePrefs.MostMotes))}}}";
        var answer = Node(await svc.Query(s => RoutePreviewAnswer.For(s, message)));
        Assert.Equal("routePreview", (string?)answer["kind"]);
        Assert.Equal(Key(RoutePrefs.MostMotes), (string?)answer["key"]);
        Assert.Equal(RoutePrefs.MostMotes, (string?)answer["route"]?["choice"]);
    });

    /// <summary>
    /// A pick the engine's check refuses (a switch-level row with no level) is answered too, with its key and no route,
    /// so the page can say so rather than wait for ever (docs/debt.md's line on SetRoute / routeUse, the preview half).
    /// </summary>
    [Fact]
    public Task ARefusedPickIsAnsweredWithItsKeyAndNoRoute() => WithARelevelOn(async svc =>
    {
        var refused = "{\"choice\":\"row\",\"switchLevel\":null,\"pins\":[],\"fitToken\":true}";
        var message = $"{{\"type\":\"routePreview\",\"route\":{refused},\"key\":{JsonSerializer.Serialize(refused)}}}";
        var answer = Node(await svc.Query(s => RoutePreviewAnswer.For(s, message)));
        Assert.Equal("routePreview", (string?)answer["kind"]);
        Assert.Equal(refused, (string?)answer["key"]);
        Assert.True(answer.ContainsKey("route"), "the answer says there's no route, it doesn't leave the field out");
        Assert.Null(answer["route"]);
    });

    /// <summary>
    /// #30, the first slip: on the beta the page data carries the route in force, and Home's relevel card (reinc.bandHome)
    /// was dropped with it, so Home drew the route it had before the beta.
    /// </summary>
    [Fact]
    public Task OnTheBetaHomeGetsItsRelevelCardBesideTheRoute() => WithARelevelOn(async svc =>
    {
        var data = await svc.Query(s => Node(BetaPageData(s, new RoutePrefs { Choice = RoutePrefs.Fastest })));
        Assert.Equal(RoutePrefs.Fastest, (string?)data["route"]?["choice"]);   // the route is there...
        Assert.NotNull(data["reinc"]?["bandHome"]);                           // ...and Home's card with it, following the saved choice
        Assert.Equal(RoutePrefs.Fastest, (string?)data["reinc"]?["bandHome"]?["choice"]);
    });

    /// <summary>
    /// #30, the second slip: Home's relevel card followed Balanced whatever was saved. With Fastest used, its choice is
    /// the saved word and its route ahead is Fastest's.
    /// </summary>
    [Fact]
    public Task HomesRouteAheadIsTheChoiceThePlayerUsed() => WithARelevelOn(async svc =>
    {
        var reinc = await svc.Query(s => Node(s.ReincarnationData(null, null, null, routes: true, route: new RoutePrefs { Choice = RoutePrefs.Fastest })));
        var band = reinc["bandHome"];
        Assert.NotNull(band);
        Assert.Equal(RoutePrefs.Fastest, (string?)band!["choice"]);
        Assert.Equal("Fastest", (string?)band["toGo"]!["name"]);   // the route ahead is Fastest's, named as its card
        var route = await svc.Query(s => Node(s.RouteInForce(new RoutePrefs { Choice = RoutePrefs.Fastest })));
        Assert.Equal(string.Join("\n", RouteOneAnswerTests.AsksStops(route)), string.Join("\n", RouteOneAnswerTests.HomesStops(band["toGo"]!)));   // and its stops are that route's
    });
}

/// <summary>
/// Home's "Your route:" line on the beta (docs/specs/route-preview-and-use.md): the page data built through PageData with each saved choice,
/// opened on Home.
/// </summary>
public sealed class RoutePreviewHomePages : IAsyncLifetime
{
    internal PageRun Row { get; private set; } = null!;
    internal PageRun MostMotes { get; private set; } = null!;
    internal PageRun ManyLegs { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        JsonObject row = null!, most = null!, many = null!;
        await RoutePreviewAndUseTests.WithARelevelOn(async svc =>
        {
            row = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAndUseTests.BetaPageData(s, new RoutePrefs { Choice = RoutePrefs.Row, SwitchLevel = 30 })));
            most = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAndUseTests.BetaPageData(s, new RoutePrefs { Choice = RoutePrefs.MostMotes })));
            many = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAndUseTests.BetaPageData(s, new RoutePrefs { Choice = RoutePrefs.MostMotes })));
        });
        var legs = new JsonArray();
        foreach (var (d, to) in new[] { (4, 25), (2, 30), (3, 40), (1, 50) }) legs.Add(new JsonObject { ["difficulty"] = d, ["to"] = to });
        many["reinc"]!["bandHome"]!["toGo"]!["runs"] = legs;
        var opened = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(row), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(most), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(many), PageStep.Read("shown")));
        (Row, MostMotes, ManyLegs) = (opened.Runs[0], opened.Runs[1], opened.Runs[2]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class RoutePreviewHomeTests(RoutePreviewHomePages pages) : IClassFixture<RoutePreviewHomePages>
{
    private static string LineOf(PageRun run)
    {
        var text = run.Text("homeHero");
        var at = text.IndexOf("Your route:", StringComparison.Ordinal);
        Assert.True(at >= 0, "Home draws the route line on the beta's relevel card: " + text);
        var end = text.IndexOf("Change", at, StringComparison.Ordinal);
        return text[at..(end < 0 ? text.Length : end)];
    }

    [Fact]
    public void ARowReadsByItsLevelsAlone() => Assert.DoesNotContain("(", LineOf(pages.Row));

    [Fact]
    public void MostMotesReadsByItsNameWithItsLevelsBesideIt()
    {
        var line = LineOf(pages.MostMotes);
        Assert.Contains("Your route: Most motes (", line);
    }

    [Fact]
    public void AMoreThanThreeLegRouteReadsByItsNameAlone()
    {
        var line = LineOf(pages.ManyLegs);
        Assert.Contains("Your route: Most motes", line);
        Assert.DoesNotContain("(", line);
    }
}
