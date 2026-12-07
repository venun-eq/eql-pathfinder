using System.Text.Json.Nodes;

namespace EqlPathfinder.Engine.Tests;

/// <summary>Home's relevel not played yet, drawn from the route answer (docs/specs/now-answer.md): the token's stop is a narrow slice, and the line under the strip names the route.</summary>
public sealed class NowStripPages : IAsyncLifetime
{
    internal PageRun Drawn { get; private set; } = null!;

    /// <summary>The relevel not played yet, with a token stop on its strip. Routes' words send it too, for the legend's count.</summary>
    internal static async Task<JsonObject> Message()
    {
        var m = await HomeGoalPages.Leveling("motes", "D4");
        m["reinc"]!["homeNow"]!["now"]!["journeyIndex"] = null;   // no crawl yet: no journey, Home draws Leveling's card
        m["reinc"]!["now"] = new JsonObject
        {
            ["on"] = true,
            ["level"] = 1,
            ["hours"] = 9.5,
            ["name"] = "Quick and steady",
            ["strip"] = new JsonArray(
                new JsonObject { ["place"] = "Befallen D1", ["from"] = 1, ["to"] = 30, ["hours"] = 6.0, ["token"] = false, ["run"] = 1 },
                new JsonObject { ["place"] = "Kedge Keep D2", ["from"] = 30, ["to"] = 31, ["hours"] = 0.2, ["token"] = true, ["run"] = 2 }),   // 1 level of 49: too narrow for a label
        };
        return m;
    }

    public async Task InitializeAsync()
    {
        var m = await Message();
        var opened = await PageRuns.AtOnce(h => h.Run("home", PageStep.Send(m), PageStep.Read("shown")));
        Drawn = opened.Runs[0];
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class NowStripPageTests(NowStripPages pages) : IClassFixture<NowStripPages>
{
    /// <summary>The caption explains the diamond, so a token stop too narrow for its name still shows one, on the strip itself.</summary>
    [Fact]
    public void ANarrowTokenStopShowsTheDiamondOnTheStrip()
    {
        var hero = pages.Drawn.At("shown").Text("homeHero");
        Assert.Contains("◆ counts toward your next reincarnation token", hero);
        Assert.Contains("◆", hero.Replace("◆ counts toward your next reincarnation token", ""));
    }

    [Fact]
    public void TheLineUnderTheStripNamesTheRoute()
    {
        var hero = pages.Drawn.At("shown").Text("homeHero");
        Assert.Contains("Your route: Quick and steady", hero);
        Assert.DoesNotContain("your saved choice", hero);
    }
}
