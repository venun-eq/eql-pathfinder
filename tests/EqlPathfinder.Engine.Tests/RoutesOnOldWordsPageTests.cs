using System.Text.Json.Nodes;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// release-1-0: with routes on, Home's off-route branches (no band, between relevels, farming's Done card) draw none of the early words:
/// "mostly D4" (rule 18) and "your best at" / "behind your best" verdicts (rule 33). With routes off each stays as it is today.
/// </summary>
public sealed class RoutesOnOldWordsPages : IAsyncLifetime
{
    internal PageRun On { get; private set; } = null!;
    internal PageRun Off { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        async Task<JsonObject> Leveling(bool routes) { var m = await HomeGoalPages.Leveling("motes", "D4"); m["settings"]!["routes"] = routes; return m; }
        var (on, off) = (await Leveling(true), await Leveling(false));
        var farmOn = (await PageMessage.FarmingAtTheCap()).With("settings.routes", true);
        var farmOff = (await PageMessage.FarmingAtTheCap()).With("settings.routes", false);
        PageStep[] Modes(JsonObject leveling, JsonObject farming) =>
            [PageStep.Send(leveling), PageStep.Read("relevel"), PageStep.Send(farming), PageStep.Read("farming"), PageStep.Click("[data-home-mode=\"between\"]"), PageStep.Read("between")];
        var runs = await PageRuns.AtOnce(h => h.Run("home", Modes(on, farmOn)), h => h.Run("home", Modes(off, farmOff)));
        (On, Off) = (runs.Runs[0], runs.Runs[1]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class RoutesOnOldWordsPageTests(RoutesOnOldWordsPages p) : IClassFixture<RoutesOnOldWordsPages>
{
    private static readonly string[] Old = ["mostly", "your best at", "behind your best", "ahead of your best", "Splits against your best", "Counting motes", "Nothing to beat", "Faded:", "like Ask's route"];

    [Theory]
    [InlineData("relevel")]
    [InlineData("between")]
    [InlineData("farming")]
    public void WithRoutesOnNoEarlyWordsShowOnHome(string mode)
    {
        var at = p.On.At(mode);
        var text = string.Join("\n", new[] { "homeHero", "homeMain", "homeSide" }.Select(at.Text));
        Assert.NotEqual("", at.Text("homeHero"));
        foreach (var w in Old) Assert.DoesNotContain(w, text, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The guard: the same fixtures with routes off do say them, so the test above can fail.</summary>
    [Fact]
    public void WithRoutesOffTheyStayAsToday()
    {
        var all = string.Join("\n", new[] { "relevel", "between", "farming" }.SelectMany(m => new[] { "homeHero", "homeMain", "homeSide" }.Select(p.Off.At(m).Text)));
        Assert.Contains("mostly D4", all, StringComparison.OrdinalIgnoreCase);
    }
}
