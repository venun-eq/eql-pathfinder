using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Ask's Your route (beta), one run: the fixture's page data with the route in force (none saved), a click on Most
/// motes (read as "picked"), the window's answer that it can't preview that pick (read as "refused"), the answer with
/// its route (read as "previewed"), then Use this route (read as "used").
/// </summary>
public sealed class RoutePreviewPages : IAsyncLifetime
{
    /// <summary>The key askroute.js makes for a choice with no pins and the token on (its routeKey: the entry as JSON).</summary>
    internal static string Key(string choice) => $"{{\"choice\":\"{choice}\",\"switchLevel\":null,\"pins\":[],\"fitToken\":true,\"try\":true}}";

    internal PageRun Run { get; private set; } = null!;
    internal JsonObject Data { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        Data = await PageMessage.WithRoute();
        var first = await PageMessage.Answer(PageMessage.LevelFromHere);
        var route = ((JsonObject)Data["route"]!.DeepClone()).With("choice", RoutePrefs.MostMotes);
        var refused = new JsonObject { ["kind"] = "routePreview", ["route"] = null, ["key"] = Key(RoutePrefs.MostMotes) };
        var previewed = new JsonObject { ["kind"] = "routePreview", ["route"] = route, ["key"] = Key(RoutePrefs.MostMotes) };
        var opened = await PageRuns.AtOnce(h => h.Run("ask",
            PageStep.Send(Data), PageStep.Send(first),
            PageStep.Click($"#askBody [data-route-choice=\"{RoutePrefs.MostMotes}\"]"), PageStep.Read("picked"),
            PageStep.Send(refused), PageStep.Read("refused"),
            PageStep.Click("#askBody [data-route-use]"), PageStep.Read("usedAfterRefusal"),   // Use must not save the dropped pick
            PageStep.Click($"#askBody [data-route-choice=\"{RoutePrefs.MostMotes}\"]"),   // the refused pick was dropped: a second click asks afresh
            PageStep.Send(previewed), PageStep.Read("previewed"),
            PageStep.Click("#askBody [data-route-use]"), PageStep.Read("used")));
        Run = opened.Runs[0];
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

/// <summary>
/// The page's half of the preview and Use round trip (docs/specs/route-preview-and-use.md): what it asks the window,
/// what it does with each answer, and what Use saves. The window's half is RoutePreviewAndUseTests.
/// </summary>
public class RoutePreviewPageTests(RoutePreviewPages pages) : IClassFixture<RoutePreviewPages>
{
    [Fact]
    public void PickingAChoiceAsksTheWindowForItsPreviewWithItsKey()
    {
        var asked = pages.Run.At("picked").PostedAs("routePreview");
        var last = Assert.Single(asked);
        Assert.Equal(RoutePreviewPages.Key(RoutePrefs.MostMotes), (string?)last["key"]);
        Assert.Equal(RoutePrefs.MostMotes, (string?)last["route"]?["choice"]);
        Assert.Contains("Working it out…", pages.Run.At("picked").Text("askBody"));   // waiting, until the answer comes
    }

    /// <summary>#29: a pick the window answers with no route stops waiting and says so; Use stays off.</summary>
    [Fact]
    public void APickTheWindowCannotPreviewStopsWorkingItOut()
    {
        var shown = pages.Run.At("refused").Text("askBody");
        Assert.Contains("Use this route", shown);                // the page is drawn...
        Assert.DoesNotContain("Working it out…", shown);          // ...and no longer waits
        Assert.DoesNotContain("Home and the overlay follow it", shown);
        Assert.Contains("Couldn't work out Most motes, so your route is still", shown);
        var saved = pages.Run.At("usedAfterRefusal").PostedAs("setting").Where(p => (string?)p["key"] == "route");
        Assert.DoesNotContain(saved, p => (string?)p["value"]?["choice"] == RoutePrefs.MostMotes);   // Use can't save the refused pick
    }

    /// <summary>Once the preview of the pick is back, Use saves that pick, whole, as the route (the setting `route`).</summary>
    [Fact]
    public void AnAnsweredPreviewLetsUseSaveThePickAsTheRoute()
    {
        Assert.Contains("Home follows it once you use it.", pages.Run.At("previewed").Text("askBody"));
        var saved = pages.Run.PostedAs("setting").Where(p => (string?)p["key"] == "route" && (string?)p["value"]?["choice"] == RoutePrefs.MostMotes).ToList();
        var used = Assert.Single(saved);
        Assert.Equal(RoutePrefs.MostMotes, (string?)used["value"]?["choice"]);
        Assert.True((bool?)used["value"]?["fitToken"]);
    }
}
