using System.Text.Json.Nodes;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/relevels-how-it-went.md: Relevels and Visits read the engine's one number and its stretch words, as given.
/// The number shows for everyone; the stretches only on routes, and the "mostly" word only off routes.
/// </summary>
public class RelevelsHowItWentPageTests
{
    private const string Words = "D4 1–36 · D2 36–50";

    private static async Task<JsonObject> Message(bool routes)
    {
        var m = await HomeGoalPages.Leveling("motes", "D4");
        var js = m["reinc"]!["journeys"]!.AsArray();
        for (var i = 0; i < js.Count; i++) { js[i]!["number"] = 20 + i; js[i]!["stretchWords"] = i == 0 ? Words : "D3 1–50"; }
        HomeGoalPages.Put(m, "settings.routes", routes);
        return m;
    }

    private static async Task<string> RelevelsText(bool routes)
    {
        var m = await Message(routes);
        var run = await PageRuns.AtOnce(h => h.Run("relevels", PageStep.Send(m), PageStep.Read("routes")));
        return run.Runs[0].Text("relevelsBody");
    }

    [Fact]
    public async Task EachRowSaysItsOneNumberUnderTheTrioOnAndOffRoutes()
    {
        foreach (var routes in new[] { true, false })
        {
            var text = await RelevelsText(routes);
            Assert.Matches(@"relevel 2\d · ", text);
            Assert.DoesNotContain("relevel 1 ·", text);
        }
    }

    [Fact]
    public async Task OnRoutesTheStretchesSitUnderTheStripAndInTheBestLegend()
    {
        var text = await RelevelsText(true);
        Assert.Contains(Words, text);   // the first journey's line, whole
        Assert.Matches(@"Your best: [^\n]*· D[34] 1–", text);
    }

    [Fact]
    public async Task OffRoutesThereIsNoStretchLine()
    {
        var text = await RelevelsText(false);
        Assert.DoesNotContain("D4 1–36", text);
        Assert.DoesNotContain("D3 1–50", text);
    }
}
