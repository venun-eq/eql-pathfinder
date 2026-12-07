using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>Routes' words agree (docs/specs/routes-words-pass.md): Home's route line, legend, tile link and splits ahead, Help, and the past-50 no-route words.</summary>
public sealed class RoutesWordsPages : IAsyncLifetime
{
    internal PageRun Band { get; private set; } = null!;
    internal PageRun NoCount { get; private set; } = null!;
    internal PageRun Help { get; private set; } = null!;
    internal PageRun Shared { get; private set; } = null!;
    internal PageRun Unplayed { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        JsonObject band = null!;
        await RouteOneAnswerTests.WithTheReportsRelevel(async svc =>
            band = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAndUseTests.BetaPageData(s, new RoutePrefs { Choice = RoutePrefs.Balanced }))));
        band["reinc"]!["bandHome"]!["toGo"]!["strip"]!.AsArray()[0]!["token"] = true;
        band["reinc"]!["bandHome"]!["toGo"]!["runs"] = new JsonArray(new JsonObject { ["difficulty"] = 2, ["from"] = 36, ["to"] = 50 });   // one run ahead: "D2 to 50"
        var noCount = (JsonObject)band.DeepClone();
        band["route"]!["token"] = new JsonObject { ["done"] = 5, ["needed"] = 8 };
        noCount["route"]!.AsObject().Remove("token");
        var help = await PageMessage.WithRoute();
        help["settings"] ??= new JsonObject();
        help["settings"]!["beta"] = true; help["settings"]!["routes"] = true;
        var off = (JsonObject)help.DeepClone(); off["settings"]!["beta"] = false; off["settings"]!["routes"] = false;
        var shared = (await PageMessage.Answer(PageMessage.Level1To20)).With("route.from", 50).With("route.to", 55).With("route.legs", new JsonArray()).With("route.gaps", new JsonArray(50, 51, 52, 53, 54)).With("levelCap", 55);
        shared["community"] = new JsonObject { ["players"] = 12 };
        var unplayed = await NowStripPages.Message();   // the relevel not played yet draws the same legend under its strip
        var count = new JsonObject { ["done"] = 5, ["needed"] = 8 };
        if (unplayed["route"] is JsonObject answer) answer["token"] = count;
        else unplayed["route"] = new JsonObject { ["token"] = count };
        var fixture = KunarkPages.After(await PageMessage.FromFixture());
        var opened = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(band), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(noCount), PageStep.Read("shown")),
            h => h.Run("help", PageStep.Send(help), PageStep.Read("on"), PageStep.Send(off), PageStep.Read("off")),
            h => h.Run("ask", PageStep.Send(fixture), PageStep.Send(shared), PageStep.Read("shared")),
            h => h.Run("home", PageStep.Send(unplayed), PageStep.Read("shown")));
        (Band, NoCount, Help, Shared, Unplayed) = (opened.Runs[0], opened.Runs[1], opened.Runs[2], opened.Runs[3], opened.Runs[4]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class RoutesWordsPageTests(RoutesWordsPages pages) : IClassFixture<RoutesWordsPages>
{
    private static string Flat(string s) => Regex.Replace(s.Replace(' ', ' '), @"\s+", " ");

    [Fact]
    public void TheRouteLineNamesTheLevelsItCovers()
    {
        var hero = Flat(pages.Band.At("shown").Text("homeHero"));
        Assert.Contains("Your route: Balanced (D2 to 50)", hero);
        Assert.DoesNotContain("all the way", hero);
    }

    [Fact]
    public void TheDiamondLegendCarriesTheTokenCountWhenTheStripHasADiamond()
    {
        var hero = Flat(pages.Band.At("shown").Text("homeHero"));
        Assert.Contains("dashed = your route ahead", hero);
        Assert.Contains("◆ counts toward your next reincarnation token (5 of 8 places)", hero);
        Assert.DoesNotContain("(5 of 8 places) (", hero);
    }

    [Fact]
    public void WithoutTheCountTheLegendEndsAtToken()
    {
        var hero = Flat(pages.NoCount.At("shown").Text("homeHero"));
        Assert.Contains("◆ counts toward your next reincarnation token", hero);
        Assert.DoesNotContain("places)", hero);
    }

    /// <summary>The relevel not played yet has its own hero, and its legend carries the same count.</summary>
    [Fact]
    public void TheNotPlayedYetHeroCarriesTheTokenCountToo()
    {
        var hero = Flat(pages.Unplayed.At("shown").Text("homeHero"));
        Assert.Contains("Ask: where to level →", hero);   // the not-played-yet hero, not the band's
        Assert.Contains("◆ counts toward your next reincarnation token (5 of 8 places)", hero);
    }

    [Fact]
    public void TheTileLinksYourRouteOnRoutes()
    {
        var hero = pages.Band.At("shown").Text("homeHero");
        Assert.Contains("Your route →", hero);
        Assert.DoesNotContain("Ask's route →", hero);
    }

    [Fact]
    public void TheRowsAheadPutTheEstimateUnderYouAndNoUsualUnderUsual()
    {
        var side = Flat(pages.Band.At("shown").Text("homeSide"));
        Assert.Contains("Hours at each stretch against your usual there, at the difficulty you played it; faded, your route ahead.", side);
        Assert.Matches(@"\d+–\d+( shared)?( · [≈\d to]+ runs?)? ≈ \d+\.\d · ", side);   // a joined box counts its runs (the engine's sum) before the hours
        Assert.DoesNotContain("Usual (h) ≈", side);
        Assert.DoesNotMatch(@"\d+–\d+( shared)?( · [≈\d to]+ runs?)? · ≈ \d+\.\d", side);   // no hours in the usual column (a run count may sit between)
    }

    [Fact]
    public void HelpSaysHoursToGoAreTheRoutesEstimateOnRoutes()
    {
        var on = Flat(pages.Help.At("on").Text("helpRelevelsNote"));
        Assert.Contains("Hours to go on Home are your route's estimate: your usual at each stretch, across all your trios, re-figured for this trio's XP penalty. Where your visits are thin, players who share fill in.", on);
        Assert.DoesNotContain("doesn't forecast", on);
    }

    [Fact]
    public void HelpOffRoutesKeepsOnlyTheTrueSentence()
    {
        var off = Flat(pages.Help.At("off").Text("helpRelevelsNote"));
        Assert.Equal("Ask's hours by place come from crawls, yours and the community's.", off);
    }

    [Fact]
    public void PastFiftyWithTheSharedNumbersSaysARouteNeedsAFewCrawls()
    {
        var t = Flat(pages.Shared.At("shared").Text("askBody"));
        Assert.Contains("No route past 50 yet", t);
        Assert.Contains("Kunark opened levels 51 to 55 on 12-08. A route there needs a few crawls at a place, yours or from players who share.", t);
        Assert.DoesNotContain("neither your logs", t);
        Assert.DoesNotContain("Ask fills this in", t);
    }
}
