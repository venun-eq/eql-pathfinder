using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>Home in the beta, built once: the route ahead with its stops read in runs (<see cref="StopFixtures.HomeInRuns"/>) and the same with no run fields (today's words).</summary>
public sealed class StopsHomePages : IAsyncLifetime
{
    internal PageRun Home { get; private set; } = null!;
    internal PageRun NoCrawls { get; private set; } = null!;
    internal PageRun NoRouteOtherwise { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        JsonObject drawn = null!;
        await RouteOneAnswerTests.WithTheReportsRelevel(async svc =>
            drawn = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAndUseTests.BetaPageData(s, new RoutePrefs { Choice = RoutePrefs.Balanced }))));
        var runs = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(StopFixtures.HomeInRuns(drawn)), PageStep.Read("runs"), PageStep.Send(StopFixtures.HomeToday(drawn)), PageStep.Read("today")),
            h => h.Run("home", PageStep.Send(StopFixtures.HomeNoRoute(drawn, true)), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(StopFixtures.HomeNoRoute(drawn, false)), PageStep.Read("shown")));
        (Home, NoCrawls, NoRouteOtherwise) = (runs.Runs[0], runs.Runs[1], runs.Runs[2]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

/// <summary>docs/specs/stops-read-in-runs.md: each page prints the stop's count, time and source line the engine sent and works out none of them.</summary>
public class StopsReadInRunsPageTests(StopsHomePages pages) : IClassFixture<StopsHomePages>
{
    private static string Flat(string s) => Regex.Replace(s, @"\s+", " ");

    private static async Task<PageRun> AskRun(JsonArray legs, JsonArray? chips = null, params PageStep[] more) =>
        new PageHarness().Run("ask", [PageStep.Send(await StopFixtures.Ask(legs, chips)), PageStep.Send(await PageMessage.Answer(PageMessage.LevelFromHere)), .. more, PageStep.Read("a")]);

    [Fact]
    public async Task AskPrintsEachStopsCountTimeAndSourceLineAsTheEngineSentThem()
    {
        var ask = Flat((await AskRun(StopFixtures.Sources())).At("a").Text("askBody"));
        Assert.Contains("Befallen D4 Levels 10–20 · counted from your 9 runs here at levels 9–15", ask);
        Assert.Contains("4 to 5 runs ≈ 1.1 h time", ask);
        Assert.Contains("Estate of Unrest D0 Levels 20–24 · a guess from your one run here at level 12", ask);
        Assert.Contains("≈ 4 runs ≈ 24 min time", ask);
        Assert.Contains("a guess from your 6 D1 runs here at levels 9–14 · the time may be off", ask);
        Assert.Contains("≈ 3 to 5 runs ≈ 30 min time", ask);
        Assert.Contains("Levels 28–32 · no runs counted here yet · players who share, 7 min a level — runs ≈ 36 min time", ask);
        Assert.Contains("Lake Rathetear · open world Levels 32–34 · hunt to 34 · your hunts here: 25 min for 2 levels — runs ≈ 24 min time", ask);
        Assert.DoesNotContain("0 runs", ask);
    }

    [Fact]
    public async Task AskTakesTheWordsFromTheEngineAndNotFromTheMinutes()
    {
        var legs = StopFixtures.Sources();
        legs[0]!["sourceLine"] = "counted from engine words, not the page's";
        legs[0]!["count"]!["low"] = 7; legs[0]!["count"]!["high"] = 7; legs[0]!["hours"] = 3.0;   // minutes that would make 2 runs of 90 if a page divided
        var ask = Flat((await AskRun(legs)).At("a").Text("askBody"));
        Assert.Contains("Levels 10–20 · counted from engine words, not the page's", ask);
        Assert.Contains("7 runs ≈ 3.0 h time", ask);
    }

    [Fact]
    public async Task ATokenRunRowReadsOneRunAndItsChipReadsTheRunsTimeAndPrice()
    {
        var leg = StopFixtures.Leg("Ruins of Old Guk", 1, 45, 46, 0.64, StopFixtures.OneRunHere(), token: true, run: true);
        var chip = StopFixtures.Chip("Ruins of Old Guk", "Guk", StopFixtures.OneRunHere(), 0.64, 0.38);
        var ask = Flat((await AskRun(new JsonArray(leg), new JsonArray(chip))).At("a").Text("askBody"));
        Assert.Contains("Level 45 · 1 run, to 46 · counted from your 3 runs here at levels 41–46", ask);
        Assert.Contains("1 run ≈ 38 min time", ask);
        Assert.Contains("Guk · 1 run · ≈ 38 min · +23 min to the route", ask);
    }

    [Fact]
    public async Task AStopWithNoEngineWordsKeepsTodaysRow()
    {
        var leg = StopFixtures.Leg("Befallen", 4, 10, 20, 1.1, null);
        leg["sourceLine"] = null;
        var ask = Flat((await AskRun(new JsonArray(leg))).At("a").Text("askBody"));
        Assert.DoesNotContain("runs", ask.Split("Use this route")[0].Replace("Major-eq/h", ""));
        Assert.Contains("1.1 h time", ask);
    }

    [Fact]
    public void HomeTitleNamesRunsLeftThenTheLevelAndTheMinutesAndTheSourceLineReplacesMinutesALevel()
    {
        var hero = Flat(pages.Home.At("runs").Text("homeHero"));
        Assert.Contains("Kedge Keep D2 · 1 run · to 40 · ≈ 38 min", hero);
        Assert.Contains("Counted from your 3 runs here at levels 41–46", hero);
        Assert.Contains("Then Ruins of Old Guk D2 ◆ · ≈ 2 runs · to 40", hero);
        Assert.DoesNotContain("Kedge Keep D2 · 2 runs", hero);   // the stop's own count is 2: the title says the 1 run left
        Assert.DoesNotContain("min a level", hero);
        Assert.DoesNotContain("done here", hero);
        Assert.Contains("min a level", Flat(pages.Home.At("today").Text("homeHero")));
    }

    [Fact]
    public void HomeSideCardAndUpNextCarryTheCountsOfTheStopsAhead()
    {
        Assert.Contains("Ruins of Old Guk D2 ◆ 40–40 · 4 to 5 runs", Flat(pages.Home.At("runs").Text("homeSide")));
        Assert.DoesNotContain("Kedge Keep D2 to 40 (2 runs)", Flat(pages.Home.At("runs").Text("upNext")));
        Assert.Contains("Next: Kedge Keep D2 to 40 (1 run), then Ruins of Old Guk D2 ◆ to 40 (≈ 2 runs).", Flat(pages.Home.At("runs").Text("upNext")));
        Assert.Contains("Next: Kedge Keep D2 until 40, then Ruins of Old Guk D2 ◆.", Flat(pages.Home.At("today").Text("upNext")));
    }

    /// <summary>A joined strip box has no count and no source line, only the sum of its stops' runs: the side card still counts it and Home's strip still ticks it.</summary>
    [Fact]
    public void AJoinedBoxWithNoSourceLineStillDrawsItsCountAndTicks()
    {
        Assert.Contains("4 to 5 runs", Flat(pages.Home.At("runs").Text("homeSide")));
        Assert.Contains("3+1", pages.Home.At("runs").Ticks("homeHero").Split(' '));   // the joined box's 4 to 5 runs: three solid ticks, one dashed
        Assert.DoesNotContain("runs", Flat(pages.Home.At("today").Text("homeSide")).Replace("min a level", ""));
        Assert.All(pages.Home.At("today").Ticks("homeHero").Split(' '), t => Assert.Equal("0+0", t));   // a stop with no engine numbers draws no ticks
    }

    private const string NoCrawlsWords = "Finish one crawl and the route counts from it.";

    [Fact]
    public async Task AskWithNoCrawlAndNoCommunityFileSaysFinishOneCrawl()
    {
        var run = new PageHarness().Run("ask", [PageStep.Send(await StopFixtures.AskNoCrawls()), PageStep.Send(await PageMessage.Answer(PageMessage.LevelFromHere)), PageStep.Read("a")]);
        Assert.Contains(NoCrawlsWords, Flat(run.At("a").Text("askBody")));
        Assert.DoesNotContain("Neither your logs", run.At("a").Text("askBody"));
    }

    [Fact]
    public async Task AskWithCommunityNumbersButNoneAtTheseLevelsKeepsTodaysWords()
    {
        var m = await StopFixtures.AskNoCrawls();
        m["route"]!["noCrawls"] = false;
        var run = new PageHarness().Run("ask", [PageStep.Send(m), PageStep.Send(await PageMessage.Answer(PageMessage.LevelFromHere)), PageStep.Read("a")]);
        Assert.Contains("Neither your logs nor the players who share have numbers", Flat(run.At("a").Text("askBody")));
        Assert.DoesNotContain("finish one crawl", run.At("a").Text("askBody"));
    }

    [Fact]
    public void HomeWithNoCrawlsReadsTheSameWordsUnderItsUnchangedTitle()
    {
        var hero = Flat(pages.NoCrawls.At("shown").Text("homeHero"));
        Assert.Contains("No route yet at these levels", hero);
        Assert.Contains(NoCrawlsWords, hero);
        var other = Flat(pages.NoRouteOtherwise.At("shown").Text("homeHero"));
        Assert.Contains("No route yet at these levels", other);
        Assert.DoesNotContain("finish one crawl", other);
    }

    [Fact]
    public async Task TheStripDrawsOneTickBetweenTheRunsOfTheLowCountAndDashesTheRestOfTheHigh()
    {
        var ticks = (await AskRun(StopFixtures.Sources())).At("a").Ticks("askBody").Split(' ');
        Assert.Equal(["3+1", "3+0", "2+2", "0+0", "0+0"], ticks);   // 4 to 5 runs, 4 runs, 3 to 5 runs, per level (no count), a hunt
    }

    [Fact]
    public async Task TheCountsInfoOpensWithTheEnginesWords()
    {
        // The (i) is on screen when clicked, as a player's is: a click that scrolls #main closes the popover, as scrolling does for a player.
        var run = await AskRun(new JsonArray(StopFixtures.Sources()[0]!.DeepClone()), null, PageStep.Scroll(573)   // the row sits 573 px down: scrolled there first, the click's focus has nowhere to scroll
            , PageStep.Click("#askBody [data-info=\"runCount\"]"));
        Assert.Contains("From your 9 finished runs at Befallen D4", Flat(run.At("a").Text("infoPop")));
    }
}
