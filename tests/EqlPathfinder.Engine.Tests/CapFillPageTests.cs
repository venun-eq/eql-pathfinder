using System.Text.Json.Nodes;

namespace EqlPathfinder.Engine.Tests;

/// <summary>fill-cap-bar-before-kunark: the words Home and Campaign pick for the engine's capFill (docs/specs/fill-cap-bar-before-kunark.md).</summary>
public sealed class CapFillPages : IAsyncLifetime
{
    internal PageRun Run { get; private set; } = null!;

    static JsonObject Fill(string plan, double? bar = null, int? run = null, bool floor = false, bool est = false) => new()
    {
        ["plan"] = plan,
        ["run"] = run,
        ["cap"] = 50,
        ["expansion"] = "Kunark",
        ["day"] = "2026-12-08",
        ["bar"] = bar,
        ["barWords"] = bar is not { } b ? null : b >= 100 ? "100%" : $"{b}%",
        ["full"] = bar >= 100,
        ["estimated"] = est,
        ["floor"] = floor,
    };

    // The engine leaves capFill out when it has none (before the next cap is known, from its day), so the message gets it set or left out.
    static async Task<JsonObject> Farming(JsonObject? fill)
    {
        var m = await PageMessage.FarmingAtTheCap();
        if (fill != null) m["reinc"]!["homeNow"]!.AsObject()["capFill"] = fill;
        return m;
    }

    static async Task<JsonObject> Leveling(JsonObject? fill)
    {
        var m = await PageMessage.FromFixture();
        var runs = m["reinc"]!["campaign"]!["runs"]!.AsArray();
        var r = runs[0]!.AsObject();
        r["state"] = "leveling"; r["level"] = 32; r["etaHours"] = 6.2; r["crawls"] = 9; if (fill != null) r["capFill"] = fill;
        runs[1]!.AsObject()["state"] = "next";
        return m;
    }

    public async Task InitializeAsync()
    {
        var opened = await PageRuns.AtOnce(
            h => h.Run("home",
                PageStep.Send(Farming(Fill("levelsOn", 64)).GetAwaiter().GetResult()), PageStep.Read("kept"),
                PageStep.Send(Farming(Fill("levelsOn", 100)).GetAwaiter().GetResult()), PageStep.Read("full"),
                PageStep.Send(Farming(Fill("next", run: 13)).GetAwaiter().GetResult()), PageStep.Read("lost"),
                PageStep.Send(Farming(Fill("later", 64, 20)).GetAwaiter().GetResult()), PageStep.Read("later"),
                PageStep.Send(Farming(Fill("none", 64)).GetAwaiter().GetResult()), PageStep.Read("none"),
                PageStep.Send(Farming(Fill("levelsOn", 12, floor: true)).GetAwaiter().GetResult()), PageStep.Read("floor"),
                PageStep.Send(Farming(Fill("levelsOn", 64, est: true)).GetAwaiter().GetResult()), PageStep.Read("estimated"),
                PageStep.Send(Farming(Fill("levelsOn")).GetAwaiter().GetResult()), PageStep.Read("unseen"),
                PageStep.Send(Farming(null).GetAwaiter().GetResult()), PageStep.Read("after the cap's day")),
            h => h.Run("campaign",
                PageStep.Send(Leveling(Fill("levelsOn")).GetAwaiter().GetResult()), PageStep.Read("fill"),
                PageStep.Send(Leveling(Fill("next", run: 2)).GetAwaiter().GetResult()), PageStep.Read("reincarnate"),
                PageStep.Send(Leveling(Fill("later", run: 5)).GetAwaiter().GetResult()), PageStep.Read("later"),
                PageStep.Send(Leveling(null).GetAwaiter().GetResult()), PageStep.Read("after the cap's day")));
        Run = opened.Runs[0];
        Campaign = opened.Runs[1];
    }

    internal PageRun Campaign { get; private set; } = null!;
    public Task DisposeAsync() => Task.CompletedTask;
}

public class CapFillPageTests(CapFillPages pages) : IClassFixture<CapFillPages>
{
    private string Home(string at) => pages.Run.At(at).Text("homeHero");
    private string Band(string at) => pages.Campaign.At(at).Text("campBand");

    [Fact]
    public void ATrioThatLevelsOnSaysHowFullTheBarIsAndToFillItBeforeTheDay() =>
        Assert.Contains("Level 50's bar: 64% full. Your campaign doesn't reincarnate this trio again, so fill it before 12-08 and it starts Kunark at 51.", Home("kept"));

    [Fact]
    public void AFullBarSaysMoreXpAddsNothing() =>
        Assert.Contains("Level 50's bar is full, so this trio starts Kunark at 51. More XP at 50 adds nothing to it.", Home("full"));

    [Fact]
    public void TheNextRunsTrioSaysItsXpAtTheCapIsLostAndTheMotesAreKept() =>
        Assert.Contains("Your campaign reincarnates this trio next (run 13), so its XP at 50 is lost when it does. The motes you farm here are kept.", Home("lost"));

    [Fact]
    public void ALaterRunOrNoPlanSaysUnlessAndNamesTheRunWhenThereIsOne()
    {
        Assert.Contains("Level 50's bar: 64% full, kept for 51 unless this trio reincarnates before 12-08 (run 20 in your campaign).", Home("later"));
        Assert.Contains("Level 50's bar: 64% full, kept for 51 unless this trio reincarnates before 12-08.", Home("none"));
    }

    [Fact]
    public void ADingTheLogLacksIsAFloorAndAnEstimateIsMarked()
    {
        Assert.Contains("Level 50's bar: at least 12% full (your log began after this trio reached 50).", Home("floor"));
        Assert.Contains("Level 50's bar: ≈ 64% full.", Home("estimated"));
    }

    [Fact]
    public void NothingSeenLeavesTheBarOutAndNeverSaysZero()
    {
        var t = Home("unseen");
        Assert.Contains("Your campaign doesn't reincarnate this trio again, so fill level 50's bar before 12-08 and it starts Kunark at 51.", t);
        Assert.DoesNotContain("0% full", t);
    }

    [Fact]
    public void WithoutTheEngineSayingSoHomeReadsAsToday()
    {
        var t = Home("after the cap's day");
        Assert.Contains("FARMING AT 50", t);
        Assert.DoesNotContain("bar", t.Replace("+", ""));
    }

    [Fact]
    public void TheBandsLevelingLineSaysWhatComesAfterTheDing()
    {
        Assert.Contains("then fill 50's bar before 12-08", Band("fill"));
        Assert.Contains("then reincarnate at the ding", Band("reincarnate"));
    }

    [Fact]
    public void ALaterRunOrNoSayingAddsNothingToTheBand()
    {
        Assert.Contains("Leveling:", Band("later"));
        Assert.DoesNotContain("then ", Band("later").Replace("Next to reincarnate", ""));
        Assert.DoesNotContain("then fill", Band("after the cap's day"));
    }

    [Fact]
    public void TheRunsRowHasTheShortWords() =>
        Assert.Contains("then fill 50's bar", pages.Campaign.At("fill").Text("campBody"));
}
