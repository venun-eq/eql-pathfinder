using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Home on the beta's relevel with the route's answer (docs/specs/route-one-answer.md D6): Home draws the answer's fields and works none out,
/// and its "Fastest from here" click is a saved setting, not the page's own memory.
/// </summary>
public sealed class HomeRouteAnswerPages : IAsyncLifetime
{
    internal PageRun Drawn { get; private set; } = null!;
    internal PageRun Clicked { get; private set; } = null!;
    internal PageRun Motes { get; private set; } = null!;
    internal PageRun Back { get; private set; } = null!;
    internal const double ToGoHours = 12.34;
    internal const string FirstBox = "Zed Hollow D2";

    public async Task InitializeAsync()
    {
        JsonObject drawn = null!, clicked = null!;
        await RouteOneAnswerTests.WithTheReportsRelevel(async svc =>
        {
            drawn = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAndUseTests.BetaPageData(s, new RoutePrefs { Choice = RoutePrefs.Balanced })));
            clicked = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAndUseTests.BetaPageData(s, new RoutePrefs { Choice = RoutePrefs.Balanced })));
        });
        // Values no sum of the stops gives: the page must draw these, whatever the stops add up to.
        var toGo = drawn["reinc"]!["bandHome"]!["toGo"]!.AsObject();
        toGo["hours"] = ToGoHours;
        toGo["t5"] = 777.0;
        toGo["strip"]!.AsArray()[0]!["place"] = FirstBox;
        toGo["first"]!.AsArray()[0]!["place"] = FirstBox;   // Up next names the first two stops unjoined (RouteAnswer.First), not the strip
        var projection = toGo["projection"]!.AsArray();
        projection[^1]!["hours"] = (double)projection[0]!["hours"]! + ToGoHours;
        clicked["reinc"]!["bandHome"]!["offRoute"] = new JsonObject
        {
            ["sinceLevel"] = 36,
            ["crawls"] = 2,
            ["minutes"] = 90.0,
            ["difficulty"] = 1,
            ["routeSwitchLevel"] = null,
            ["routeDifficulty"] = 3,
        };
        var motes = (JsonObject)clicked.DeepClone();
        motes["reinc"]!["bandHome"]!["offRoute"]!["offer"] = "mostMotes";
        var back = (JsonObject)drawn.DeepClone();
        back["route"]!["fromHere"] = new JsonObject { ["choice"] = "fastest", ["level"] = 41, ["words"] = "Fastest from 41" };
        // docs/specs/even-and-durations.md: the verdict 50 s ahead and 52 min played, a stretch 95 min behind, the engine's word with each.
        var verdict = drawn["reinc"]!["bandHome"]!["verdict"]!.AsObject();
        verdict["aheadMinutes"] = -77.0; verdict["way"] = "behind"; verdict["hours"] = 9.5;   // bandHome says something else: the hero must not draw it
        // The hero's verdict is the race's own (typical-like-for-like: levelRaceHome.verdict, History's too): set there, the page must draw these and no other.
        var raced = drawn["reinc"]!["levelRaceHome"]!["verdict"]!.AsObject();
        raced["aheadMinutes"] = 50.0 / 60; raced["way"] = "ahead"; raced["hours"] = 52.0 / 60;
        verdict["stretches"] = new JsonArray(new JsonObject
        {
            ["place"] = "Hate",
            ["difficulty"] = 4,
            ["from"] = 21,
            ["to"] = 28,
            ["hours"] = 5.0,
            ["usualHours"] = 3.4,
            ["aheadMinutes"] = -95.0,
            ["way"] = "behind",
            ["shared"] = false,
            ["noUsual"] = new JsonArray(),
            ["levels"] = new JsonArray(),
            ["judgedHours"] = 5.0,
        });
        var opened = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(drawn), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(clicked), PageStep.Read("notice"), PageStep.Click("#homeHero [data-offroute=fastest]")));
        (Drawn, Clicked) = (opened.Runs[0], opened.Runs[1]);
        var more = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(motes), PageStep.Read("notice"), PageStep.Click("#homeHero [data-offroute=mostMotes]")),
            h => h.Run("home", PageStep.Send(back), PageStep.Read("shown"), PageStep.Click("[data-from-here-end]")));
        (Motes, Back) = (more.Runs[0], more.Runs[1]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class HomeRouteAnswerPageTests(HomeRouteAnswerPages pages) : IClassFixture<HomeRouteAnswerPages>
{
    /// <summary>"to go" and Up next draw the answer's hours and its first box, not a sum of the stops.</summary>
    [Fact]
    public void HomeDrawsTheAnswersHoursAndFirstBox()
    {
        Assert.Contains("≈ 12.3 h to 50", Drawn("homeHero"));
        var up = Drawn("upNext");
        Assert.Contains("in ≈ 12.3 active hours on your route", up);
        Assert.Contains("Next: " + HomeRouteAnswerPages.FirstBox, up);
    }

    /// <summary>The click saves the choice through the engine's setting and keeps nothing of its own.</summary>
    [Fact]
    public void FastestFromHerePostsTheSettingAndNothingElse()
    {
        var posted = pages.Clicked.PostedAs("setting");
        var one = Assert.Single(posted, p => (string?)p["key"] == "routeFromHere");   // off-route-both-ways D3: the key names no choice, the value does
        Assert.Equal("fastest", one!["value"]?.ToString());
        Assert.DoesNotContain(posted, p => ((string?)p["key"] ?? "").StartsWith("routeChoice", StringComparison.Ordinal));
    }

    /// <summary>The notice's Most motes offer saves the word the button names (D3).</summary>
    [Fact]
    public void TheMostMotesOfferPostsMostMotes() =>
        Assert.Single(pages.Motes.PostedAs("setting"), p => (string?)p["key"] == "routeFromHere" && p["value"]?.ToString() == "mostMotes");

    /// <summary>Back to on Home ends this relevel's from-here, once, and the line shows the runs only, not the name in force.</summary>
    [Fact]
    public void BackToOnHomePostsTheEndOnce()
    {
        Assert.Single(pages.Back.PostedAs("setting"), p => (string?)p["key"] == "routeFromHereEnd");
        Assert.DoesNotContain("((", pages.Back.At("shown").Text("homeHero"));
    }

    /// <summary>The one "even" and the one way to write a time (docs/specs/even-and-durations.md): the verdict says 1 min ahead (not "Even"), 52 min played, the split +1.6 h.</summary>
    [Fact]
    public void TheVerdictAndTheSplitsReadTheEnginesWayInTheOneFormat()
    {
        var hero = Drawn("homeHero");
        Assert.Contains("1 min ahead of your usual", hero);
        Assert.DoesNotContain("Even with your usual", hero);
        Assert.DoesNotContain("behind your usual", hero);   // bandHome's own verdict (77 min behind, 9.5 h) is not read
        Assert.DoesNotContain("77 min", hero);
        // The beta's race by levels names the levels (relevel-race-by-levels): "52 min from 35 to 36", not "at the levels that have a usual".
        Assert.Contains("52 min from 35 to 36.", hero);
        var side = Regex.Replace(Drawn("homeSide"), @"\s+", " ");
        Assert.Contains("+1.6 h", side);
        Assert.DoesNotContain("+95 min", side);
    }

    [Fact]
    public void TheOffRouteNoticeReadsDecimalHoursFromAnHour() => Assert.Contains("(1.5 h, 2 crawls)", pages.Clicked.At("notice").Text("homeHero"));

    private string Drawn(string id) => pages.Drawn.Text(id);
}
