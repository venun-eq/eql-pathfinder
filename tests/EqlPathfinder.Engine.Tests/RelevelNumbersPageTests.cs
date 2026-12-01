using System.Text.Json.Nodes;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/relevels-how-it-went.md: Visits' relevel line reads the engine's stretch words (on routes) or the "mostly" word (off routes),
/// and Home at the cap says its one relevel number once.
/// </summary>
public class RelevelNumbersPageTests
{
    private const string Words = "D4 1–36 · D2 36–50";

    private static async Task<string> VisitsLine(bool routes)
    {
        var m = await HomeGoalPages.Leveling("motes", "D4");
        var st = m["reinc"]!["stretches"]![0]!.AsObject();
        st["relevel"] = 0; st["kind"] = "relevel"; st["title"] = "Relevel 21 · RNG/DRU/BRD";
        var js = m["reinc"]!["journeys"]!.AsArray();
        foreach (var j in js.OfType<JsonObject>()) { j["stretchWords"] = Words; j["mostly"] = "D4"; j["typicalOfKind"] = 46.0; j["activeHours"] = 5.0; j["t5PerHour"] = 60.0; }
        HomeGoalPages.Put(m, "settings.routes", routes);
        var run = await PageRuns.AtOnce(h => h.Run("crawls", PageStep.Send(m), PageStep.Read("visits")));
        return run.Runs[0].Text("crawlTable");
    }

    [Fact]
    public async Task OnRoutesTheRelevelLineReadsItsStretchesAndNoKindWord()
    {
        var text = await VisitsLine(true);
        Assert.Contains(Words, text);
        Assert.DoesNotContain("mostly", text);
        Assert.DoesNotContain("typical", text);
    }

    [Fact]
    public async Task OffRoutesTheRelevelLineKeepsMostlyAndHasNoStretches()
    {
        var text = await VisitsLine(false);
        Assert.Contains("mostly D4", text);
        Assert.DoesNotContain(Words, text);
    }

    private static async Task<string> CapHero(int next, bool counted)
    {
        var m = (await PageMessage.FarmingAtTheCap()).With("reinc.homeNow.mode", "between");
        HomeGoalPages.Put(m, "reinc.homeNow.nextNumber", next);
        if (counted) foreach (var r in m["reinc"]!["races"]!.AsArray().OfType<JsonObject>()) r["entered"] = 1;
        var run = await PageRuns.AtOnce(h => h.Run("home", PageStep.Send(m), PageStep.Read("cap")));
        return run.Runs[0].Text("homeHero");
    }

    [Fact]
    public async Task AtTheCapUpNextSaysTheRelevelNumberOnceAndOfTheCampaign()
    {
        var text = await CapHero(13, true);
        Assert.Matches(@"(?i)Up next · relevel 13 of \d+ in your campaign", text);
        Assert.DoesNotContain("run 13", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WithNothingCountedUpNextKeepsRun1Of()
    {
        var text = await CapHero(1, false);
        Assert.Matches(@"(?i)Up next · run 1 of \d+ in your campaign", text);
        Assert.DoesNotContain("relevel 1 of", text, StringComparison.OrdinalIgnoreCase);
    }
}
