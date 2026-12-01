using System.Text.Json.Nodes;

namespace EqlPathfinder.Engine.Tests;

/// <summary>kunark-owned-words: the words pages pick for a capFill the engine says is not owned (docs/specs/kunark-owned-words.md).</summary>
public sealed class CapFillNotOwnedPages : IAsyncLifetime
{
    internal PageRun Home { get; private set; } = null!;
    internal PageRun Campaign { get; private set; } = null!;
    internal PageRun History { get; private set; } = null!;
    internal PageRun Buyer { get; private set; } = null!;

    // Not owned: no day (the engine sends null), whatever the date.
    static JsonObject Fill(string plan, double? bar = null, int? run = null, bool floor = false) => new()
    {
        ["plan"] = plan,
        ["run"] = run,
        ["cap"] = 50,
        ["expansion"] = "Kunark",
        ["day"] = null,
        ["owning"] = "NotOwned",
        ["bar"] = bar,
        ["barWords"] = bar is not { } b ? null : b >= 100 ? "100%" : $"{b}%",
        ["full"] = bar >= 100,
        ["estimated"] = false,
        ["floor"] = floor,
    };

    static async Task<JsonObject> Farming(JsonObject fill)
    {
        var m = await PageMessage.FarmingAtTheCap();
        m["reinc"]!["homeNow"]!.AsObject()["capFill"] = fill;
        return m;
    }

    static async Task<JsonObject> Leveling(JsonObject fill)
    {
        var m = await PageMessage.FromFixture();
        var runs = m["reinc"]!["campaign"]!["runs"]!.AsArray();
        var r = runs[0]!.AsObject();
        r["state"] = "leveling"; r["level"] = 32; r["etaHours"] = 6.2; r["crawls"] = 9; r["capFill"] = fill;
        runs[1]!.AsObject()["state"] = "next";
        return m;
    }

    static JsonObject Row(JsonObject like, string gain)
    {
        var row = (JsonObject)JsonNode.Parse(like.ToJsonString())!;
        row["levelStart"] = gain == "ding" ? 49 : 50; row["levelEnd"] = 50; row["gain"] = gain; row["capBar"] = 34.0; row["capRose"] = false; row["lostAt"] = null; row["tooShort"] = false; row["trio"] = "RNG/ENC/BST";
        return row;
    }

    public async Task InitializeAsync()
    {
        var chip = await Farming(Fill("later", 64, 20));
        chip["snapshot"]!["session"]!.AsObject()["visits"] = 2;
        chip["snapshot"]!["session"]!.AsObject()["capBar"] = 23.0;
        chip["reinc"]!.AsObject()["capNotOwned"] = "Kunark";
        var visits = await PageMessage.FromFixture();
        var like = (JsonObject)visits["history"]!.AsArray()[0]!;
        visits["history"] = new JsonArray(Row(like, "bar"), Row(like, "ding"));
        visits["reinc"]!.AsObject()["capNotOwned"] = "Kunark";
        var buyer = await PageMessage.FromFixture();
        buyer["history"] = new JsonArray(Row(like, "bar"));
        var opened = await PageRuns.AtOnce(
            h => h.Run("home",
                PageStep.Send(Farming(Fill("levelsOn", 100)).GetAwaiter().GetResult()), PageStep.Read("full"),
                PageStep.Send(Farming(Fill("levelsOn", 64)).GetAwaiter().GetResult()), PageStep.Read("part"),
                PageStep.Send(Farming(Fill("later", 64, 20)).GetAwaiter().GetResult()), PageStep.Read("later"),
                PageStep.Send(Farming(Fill("later", 100, 20)).GetAwaiter().GetResult()), PageStep.Read("later full"),
                PageStep.Send(Farming(Fill("none", 64)).GetAwaiter().GetResult()), PageStep.Read("none"),
                PageStep.Send(Farming(Fill("levelsOn", 12, floor: true)).GetAwaiter().GetResult()), PageStep.Read("floor"),
                PageStep.Send(Farming(Fill("levelsOn")).GetAwaiter().GetResult()), PageStep.Read("unseen"),
                PageStep.Send(Farming(Fill("next", run: 13)).GetAwaiter().GetResult()), PageStep.Read("next"),
                PageStep.Send(chip), PageStep.Read("chip")),
            h => h.Run("campaign",
                PageStep.Send(Leveling(Fill("levelsOn")).GetAwaiter().GetResult()), PageStep.Read("fill"),
                PageStep.Send(Leveling(Fill("next", run: 2)).GetAwaiter().GetResult()), PageStep.Read("reincarnate")),
            h => h.Run("crawls", PageStep.Send(visits), PageStep.Read("not owned")),
            h => h.Run("crawls", PageStep.Send(buyer), PageStep.Read("buyer")));
        Home = opened.Runs[0];
        Campaign = opened.Runs[1];
        History = opened.Runs[2];
        Buyer = opened.Runs[3];
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class CapFillNotOwnedPageTests(CapFillNotOwnedPages pages) : IClassFixture<CapFillNotOwnedPages>
{
    private string Hero(string at) => pages.Home.At(at).Text("homeHero");

    [Fact]
    public void AFullBarIsKeptForTheNextLevelIfYouBuyAndAddsNothing()
    {
        var t = Hero("full");
        Assert.Contains("FARMING AT 50", t);
        Assert.Contains("Level 50's bar is full, kept for 51 if you buy Kunark. More XP at 50 adds nothing to it.", t);
        Assert.DoesNotContain("12-08", t);
    }

    [Fact]
    public void APartBarHasNoDateNoHoursAndNoFillItAdvice()
    {
        var t = Hero("part");
        Assert.Contains("Level 50's bar: 64% full, kept for 51 if you buy Kunark.", t);
        Assert.DoesNotContain("fill it", t);
        Assert.DoesNotContain("starts Kunark", t);
    }

    [Fact]
    public void ALaterRunAndTheFloorKeepTheirWordsWithoutADate()
    {
        Assert.Contains("Level 50's bar: 64% full, kept for 51 if you buy Kunark, unless this trio reincarnates first (run 20 in your campaign).", Hero("later"));
        Assert.Contains("Level 50's bar is full, kept for 51 if you buy Kunark, unless this trio reincarnates first (run 20 in your campaign). More XP at 50 adds nothing to it.", Hero("later full"));
        Assert.Contains("Level 50's bar: 64% full, kept for 51 if you buy Kunark, unless this trio reincarnates first.", Hero("none"));
        Assert.Contains("Level 50's bar: at least 12% full (your log began after this trio reached 50), kept for 51 if you buy Kunark.", Hero("floor"));
    }

    [Fact]
    public void NothingSeenAtTheCapGivesNoLineAndReincarnatesNextReadsAsToday()
    {
        Assert.DoesNotContain("Kunark", Hero("unseen"));
        Assert.Contains("Your campaign reincarnates this trio next (run 13), so its XP at 50 is lost when it does. The motes you farm here are kept.", Hero("next"));
    }

    [Fact]
    public void TheSessionChipHoverSaysIfYouBuyKunark() =>
        Assert.Contains("Kept for 51 if you buy Kunark, unless this trio reincarnates first.", pages.Home.At("chip").Hover("homeHero"));

    [Fact]
    public void CampaignSaysNothingAfterTheBandButKeepsReincarnate()
    {
        Assert.DoesNotContain("then fill", pages.Campaign.At("fill").Text("campBand"));
        Assert.DoesNotContain("then fill", pages.Campaign.At("fill").Text("campBody"));
        Assert.Contains("then reincarnate at the ding", pages.Campaign.At("reincarnate").Text("campBand"));
    }

    [Fact]
    public void HistoryHoverSaysIfYouBuyKunarkForANonBuyerAndWhenTheCapRisesForOthers()
    {
        var h = pages.History.At("not owned").Hover("crawlTable");
        Assert.Contains("kept for 51 if you buy Kunark, unless RNG/ENC/BST reincarnates first", h);
        Assert.DoesNotContain("when the cap rises", h);
        Assert.Contains("kept for 51 when the cap rises", pages.Buyer.At("buyer").Hover("crawlTable"));
    }
}
