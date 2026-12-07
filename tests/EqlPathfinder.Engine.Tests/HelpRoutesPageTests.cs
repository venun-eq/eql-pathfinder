using System.Text.Json.Nodes;

namespace EqlPathfinder.Engine.Tests;

/// <summary>Help's routes card in the beta (docs/specs/routes-help.md): the engine's example, the choices, and The math.</summary>
public sealed class HelpRoutesPages : IAsyncLifetime
{
    internal PageRun Run { get; private set; } = null!;
    public const string Example = "D4 at 40 earns 95 more Major-eq than D2 for each extra hour it takes. Balanced keeps D4 while that beats twice the farm rate (2 × 50 Major-eq/h = 100), so Balanced leaves D4 at 40.";

    internal static async Task<JsonObject> Beta(bool beta, string? example)
    {
        var m = await PageMessage.WithRoute();
        m["settings"] ??= new JsonObject();
        m["settings"]!["beta"] = beta;
        m["settings"]!["routes"] = beta;   // the engine's one switch (RouteSwitch): the card follows it, not Join the beta
        m["route"]!["help"] = new JsonObject { ["example"] = example };
        return m;
    }

    public async Task InitializeAsync()
    {
        var on = await Beta(true, Example); var none = await Beta(true, null); var off = await Beta(false, Example); var noRoute = await Beta(true, null); noRoute.Remove("route");
        var opened = await PageRuns.AtOnce(h => h.Run("help",
            PageStep.Send(on), PageStep.Read("beta"), PageStep.Click("#help-routes summary"), PageStep.Read("opened"),
            PageStep.Send(none), PageStep.Read("noExample"),
            PageStep.Send(noRoute), PageStep.Read("noRoute"),
            PageStep.Send(off), PageStep.Read("off")));
        Run = opened.Runs[0];
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class HelpRoutesPageTests(HelpRoutesPages pages) : IClassFixture<HelpRoutesPages>
{
    [Fact]
    public void HelpShowsTheRoutesCardInTheBeta()
    {
        var card = pages.Run.At("beta").Text("help-routes");
        Assert.Contains("Your route is the difficulty you level at, level by level. Home compares each stretch with your usual there.", card);
        Assert.Contains(HelpRoutesPages.Example, card);
        foreach (var name in new[] { "Most motes", "Balanced", "Fastest", "Like you play", "See the world" }) Assert.Contains(name, card);
        Assert.Contains("know little", card);
        Assert.Contains("The math", card);
        var math = pages.Run.At("opened").Text("help-routes");
        Assert.Contains("extra Major-eq ÷ extra hours", math);
        Assert.Contains("at your 3rd visit it's half yours", math);
        Assert.Contains("Players who share are used where at least 2 of them have been", math);
        Assert.Contains("Travel between places comes from your logs", math);
        Assert.DoesNotContain("exact", math);
        Assert.Contains("Farm rate", card);   // the example's farm rate, its source and the Settings link
    }

    [Fact]
    public void HelpSaysThereIsNoExampleYet()
    {
        var card = pages.Run.At("noExample").Text("help-routes");
        Assert.DoesNotContain("No example", card);   // the words are the engine's alone; the page adds none
        Assert.DoesNotContain("more Major-eq for each extra hour", card);
    }

    [Fact]
    public void HelpShowsTheCardInTheBetaBeforeThereIsARoute()
    {
        var card = pages.Run.At("noRoute").Text("help-routes");
        Assert.Contains("How your route is picked", card);
        Assert.DoesNotContain("No example", card);
        Assert.Contains("Balanced", card);
    }

    [Fact]
    public async Task HelpHidesTheCardWhenTheBetaIsOnButRoutesAreNot()
    {
        var m = await HelpRoutesPages.Beta(true, HelpRoutesPages.Example);
        m["settings"]!["routes"] = false;   // Join the beta on, a regular build installed
        var run = (await PageRuns.AtOnce(h => h.Run("help", PageStep.Send(m), PageStep.Read("regular")))).Runs[0];
        Assert.Equal("", run.At("regular").Text("help-routes"));
    }

    [Fact]
    public async Task HelpsRoutesCardCarriesTheBetaTagUntilRoutesAreForEveryone()
    {
        var beta = await HelpRoutesPages.Beta(true, HelpRoutesPages.Example); beta["settings"]!["routesForEveryone"] = false; var all = await HelpRoutesPages.Beta(true, HelpRoutesPages.Example);
        all["settings"]!["routesForEveryone"] = true;
        var run = (await PageRuns.AtOnce(h => h.Run("help", PageStep.Send(beta), PageStep.Read("tag"), PageStep.Send(all), PageStep.Read("noTag")))).Runs[0];
        Assert.Contains("beta", run.At("tag").Text("help-routes"));
        Assert.DoesNotContain("beta", run.At("noTag").Text("help-routes"));
    }

    [Fact]
    public void HelpHasNoRoutesCardOutsideTheBeta() => Assert.Equal("", pages.Run.At("off").Text("help-routes"));
}
