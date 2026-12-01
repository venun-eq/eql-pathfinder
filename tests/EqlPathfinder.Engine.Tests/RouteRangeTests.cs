using System.Runtime.CompilerServices;
using System.Text.Json;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Pages;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// The window's half of Ask's From and To (docs/specs/routes-shape-settings.md): a preview over the range asked, the
/// engine's check of a range, and whose entry a route setting changes. The page's half is RouteRangePageTests.
/// </summary>
public class RouteRangeTests
{
    private const string Entry = "{\"choice\":\"balanced\",\"switchLevel\":null,\"pins\":[],\"fitToken\":true}";

    /// <summary>The message askroute.js posts for a step off the default: the entry, a key that carries the range, and the range.</summary>
    private static string Moved(int from, int to)
    {
        var key = Entry[..^1] + $",\"from\":{from},\"to\":{to}}}";
        return $"{{\"type\":\"routePreview\",\"route\":{Entry},\"key\":{JsonSerializer.Serialize(key)},\"from\":{from},\"to\":{to}}}";
    }

    /// <summary>
    /// A look at 21–30 on a character at 21 (cap 50) is the route from 21 to 30, and asking for it changes neither the
    /// default preview nor the page data's route in force, which still run from 21 to the cap (the kept route is keyed
    /// by the range).
    /// </summary>
    [Fact]
    public Task APreviewOfAMovedRangeRunsOverTheLevelsAsked() => RoutePreviewAndUseTests.WithARelevelOn(async svc =>
    {
        var plain = $"{{\"type\":\"routePreview\",\"route\":{Entry},\"key\":{JsonSerializer.Serialize(Entry)}}}";
        var before = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAnswer.For(s, plain)));
        Assert.Equal(21, (int?)before["route"]?["from"]);   // the default, as today
        Assert.Equal(50, (int?)before["route"]?["to"]);

        var moved = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAnswer.For(s, Moved(21, 30))));
        Assert.Equal(JsonDocument.Parse(Moved(21, 30)).RootElement.GetProperty("key").GetString(), (string?)moved["key"]);
        Assert.Equal(21, (int?)moved["route"]?["from"]);
        Assert.Equal(30, (int?)moved["route"]?["to"]);

        var after = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAnswer.For(s, plain)));
        Assert.Equal(50, (int?)after["route"]?["to"]);
        var data = await svc.Query(s => RoutePreviewAndUseTests.Node(RoutePreviewAndUseTests.BetaPageData(s, new RoutePrefs { Choice = RoutePrefs.Balanced })));
        Assert.Equal(21, (int?)data["route"]?["from"]);
        Assert.Equal(50, (int?)data["route"]?["to"]);
    });

    /// <summary>From on or past To, From below 1 and To past the cap: each is answered with its key and no route, so the page goes back to the default and says so.</summary>
    [Theory]
    [InlineData(30, 30)]
    [InlineData(31, 30)]
    [InlineData(0, 30)]
    [InlineData(21, 51)]
    public Task ARangeTheEngineCannotReadIsAnsweredWithNoRoute(int from, int to) => RoutePreviewAndUseTests.WithARelevelOn(async svc =>
    {
        var message = Moved(from, to);
        var answer = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAnswer.For(s, message)));
        Assert.Equal("routePreview", (string?)answer["kind"]);
        Assert.Equal(JsonDocument.Parse(message).RootElement.GetProperty("key").GetString(), (string?)answer["key"]);
        Assert.True(answer.ContainsKey("route"), "the answer says there's no route, it doesn't leave the field out");
        Assert.Null(answer["route"]);
    });

    /// <summary>
    /// The tour sets its own key for a first run, and it stayed set: a player who later tracked another character had
    /// Ask's Use and Settings write the tour's character's entry (the architect's review of route-preview-and-use).
    /// </summary>
    [Fact]
    public void TheTrackedCharacterOwnsTheRouteSettingOverTheToursKey()
    {
        Assert.Equal("Venun_oggok", RoutePrefs.Owner(tracked: "Venun_oggok", tour: "Standin_oggok"));
        Assert.Equal("Standin_oggok", RoutePrefs.Owner(tracked: null, tour: "Standin_oggok"));   // a first run: no service yet
        Assert.Null(RoutePrefs.Owner(tracked: null, tour: null));
    }

    /// <summary>
    /// Source text, for what no test can reach: the window's ApplySetting (the test project can't load the app) takes
    /// the key from the engine's <see cref="RoutePrefs.Owner"/> with the tracked character first, not an order of its own.
    /// </summary>
    [Fact]
    public void TheWindowAsksTheEngineWhoseRouteASettingChanges()
    {
        var source = File.ReadAllText(AppFile("App.Settings.cs"));
        Assert.Contains("RoutePrefs.Owner(_service?.Logs.Key, RouteKey)", source);
    }

    private static string AppFile(string name, [CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "EqlPathfinder.App", name));
}
