using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Below the cap, levels/h is judged on every page in the beta (docs/specs/levels-judged-below-cap.md): Settings' and Help's rule,
/// place by place's line and stacked chips, Visits' Verdict cell and tips. Off the beta each reads as it did.
/// </summary>
public sealed class LevelsJudgedPages : IAsyncLifetime
{
    internal PageRun Settings { get; private set; } = null!;
    internal PageRun Help { get; private set; } = null!;
    internal PageRun Home { get; private set; } = null!;
    internal PageRun Visits { get; private set; } = null!;

    /// <summary>The fixture's relevel visits made D4 farming rows, as the engine sends one below the cap: its Major-eq/h verdict and its leveling one.</summary>
    internal static JsonObject Message(bool beta, bool withLeveling = true)
    {
        var m = HomeGoalPages.Leveling("motes", "D4").GetAwaiter().GetResult();
        m["settings"] ??= new JsonObject();
        m["settings"]!["beta"] = beta; m["settings"]!["routes"] = beta;
        foreach (var r in m["history"]!.AsArray().OfType<JsonObject>().Where(r => r["difficulty"] != null))
        {
            r["baseZone"] = "Kedge Keep"; r["difficulty"] = 4; r["kind"] = "farming"; r["tooShort"] = false;
            r["farmVerdict"] = "less"; r["farmPct"] = 0.12; r["t5PerHour"] = 77; r["levelsPerHour"] = 8.5; r["farmBasis"] = "visits like this one";
            r["stopFarm"] = new JsonObject { ["verdict"] = "less", ["pct"] = 0.12, ["t5PerHour"] = 77, ["usual"] = 88, ["basis"] = "visits like this one" };
            if (!withLeveling) continue;
            r["leveled"] = new JsonObject { ["pace"] = "slow", ["killSpeed"] = 0.81 };
            r["stopLevelPace"] = new JsonObject { ["speed"] = 0.81, ["runs"] = 1, ["word"] = "19% slow", ["tone"] = "warn" };
            r["stopLevelSlow"] = 0;
        }
        var rows = m["history"]!.AsArray().OfType<JsonObject>().Where(r => r["difficulty"] != null).Select(r => (JsonNode?)JsonValue.Create(r["id"]!.GetValue<string>())).ToArray();
        m["reinc"]!["journeys"]!.AsArray()[3]!["visitIds"] = new JsonArray(rows);
        return m;
    }

    public async Task InitializeAsync()
    {
        JsonObject on = Message(true), off = Message(false);
        var opened = await PageRuns.AtOnce(
            h => h.Run("settings", PageStep.Send(on), PageStep.Read("on"), PageStep.Send(off), PageStep.Read("off")),
            h => h.Run("help", PageStep.Send(on), PageStep.Read("on"), PageStep.Send(off), PageStep.Read("off")),
            h => h.Run("home", PageStep.Send(on), PageStep.Read("on"), PageStep.Send(off), PageStep.Read("off")),
            h => h.Run("crawls", PageStep.Send(on), PageStep.Read("on"), PageStep.Send(off), PageStep.Read("off")));
        (Settings, Help, Home, Visits) = (opened.Runs[0], opened.Runs[1], opened.Runs[2], opened.Runs[3]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class LevelsJudgedPageTests(LevelsJudgedPages pages) : IClassFixture<LevelsJudgedPages>
{
    private static string Flat(string s) => Regex.Replace(s.Replace(' ', ' '), @"\s+", " ");

    [Fact]
    public void SettingsSaysEveryVisitBelowTheCapIsJudgedByLevelsPerHour()
    {
        var on = Flat(pages.Settings.At("on").Text("howYouPlay"));
        Assert.Contains("Below 50, every visit is judged by levels per hour; at these difficulties, in grouped play and in instances you never finished, by Major-eq per hour too. At 50, by Major-eq per hour alone. To rank places your own way, use Ask.", on);
        var off = Flat(pages.Settings.At("off").Text("howYouPlay"));
        Assert.Contains("Pathfinder judges a visit at these by Major-eq per hour against your usual there, and the rest as leveling", off);
        Assert.DoesNotContain("every visit is judged", off);
    }

    [Fact]
    public void HelpSaysTheSameAndOffTheBetaTheOldRule()
    {
        var on = Flat(pages.Help.At("on").Text("help-farm"));
        Assert.Contains("Below the level cap, Pathfinder judges every visit by levels per hour against your usual at that place and difficulty; at the difficulties you farm (Settings → How you play), in grouped play and in instances you never finished, by Major-eq per hour too. At the cap, by Major-eq per hour alone. On Ask,", on);
        var off = Flat(pages.Help.At("off").Text("help-farm"));
        Assert.Contains("and the rest as leveling, by levels per hour. Grouped play, instances you never finished and play at the level cap are always judged by Major-eq per hour. On Ask,", off);
    }

    [Fact]
    public void PlaceByPlaceJudgesALeveledRowByLevelsAndByTheRate()
    {
        var on = Flat(pages.Home.At("on").Text("homeSide"));
        Assert.Contains("Each row says if it was you or the place; at difficulties you farm, it judges Major-eq/h too.", on);
        Assert.Contains("19% slow", on);
        Assert.Contains("12% less Major-eq/h", on);
        Assert.Contains("77 Major-eq/h", on);
        Assert.True(on.IndexOf("19% slow", StringComparison.Ordinal) < on.IndexOf("12% less Major-eq/h", StringComparison.Ordinal), "the leveling chip is above the Major-eq/h one");
    }

    [Fact]
    public void OffTheBetaPlaceByPlaceReadsAsToday()
    {
        var off = Flat(pages.Home.At("off").Text("homeSide"));
        Assert.Contains("Farmed difficulties are judged in Major-eq an hour; the rest say when it was you, or the place.", off);
        Assert.DoesNotContain("19% slow", off);
        Assert.Contains("12% less Major-eq/h", off);
    }

    [Fact]
    public void VisitsLeadsWithTheLevelingWordThenTheRateWord()
    {
        var on = Flat(pages.Visits.At("on").Text("page-crawls"));
        Assert.Contains("19% slow · 12% less Major-eq/h", on);
        var tips = pages.Visits.At("on").Hover("page-crawls");
        Assert.Contains("Below 50, every visit by levels per hour, as kill speed", tips);
        Assert.Contains("below 50 by levels per hour too", tips);
    }

    [Fact]
    public void OffTheBetaVisitsReadsAsToday()
    {
        var off = pages.Visits.At("off");
        Assert.DoesNotContain("19% slow", off.Text("page-crawls"));
        Assert.DoesNotContain("levels per hour too", off.Hover("page-crawls"));
        Assert.Contains("12% less Major-eq/h", off.Text("page-crawls"));
    }
}
