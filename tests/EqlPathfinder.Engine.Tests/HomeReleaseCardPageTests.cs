using System.Text.Json.Nodes;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// The 1.0 card under Where to level (docs/specs/release-1-0.md): routes for everyone, no beta notice, one card once, the first time
/// Home draws a place; at the cap, past 50, with no route yet and for a player who has answered it, nothing is drawn or marked seen.
/// </summary>
public sealed class HomeReleasePages : IAsyncLifetime
{
    internal PageRun Fastest { get; private set; } = null!;
    internal PageRun Balanced { get; private set; } = null!;
    internal PageRun Unplayed { get; private set; } = null!;
    internal PageRun NoRoute { get; private set; } = null!;
    internal PageRun AtTheCap { get; private set; } = null!;
    internal PageRun Answered { get; private set; } = null!;
    internal PageRun Tour { get; private set; } = null!;
    internal PageRun Done { get; private set; } = null!;
    internal PageRun Picked { get; private set; } = null!;
    internal PageRun OffTheRelease { get; private set; } = null!;
    internal PageRun Past50 { get; private set; } = null!;

    /// <summary>Routes for everyone on a copy that is not in the beta, who has not chosen a way (or has chosen Balanced).</summary>
    internal static JsonObject For(JsonObject m, bool neverChose = true, params string[] seen)
    {
        m["settings"]!["beta"] = false; m["settings"]!["routes"] = true; m["settings"]!["routesForEveryone"] = true;
        m["settings"]!["noticesSeen"] = new JsonArray(seen.Select(s => (JsonNode)JsonValue.Create(s)!).ToArray());
        var route = m["route"] as JsonObject ?? new JsonObject();
        route["neverChose"] = neverChose; route["name"] = neverChose ? "Fastest" : "Balanced"; route["choice"] = neverChose ? "fastest" : "balanced";
        m["route"] = route;
        return m;
    }

    internal static async Task<JsonObject> Played()
    {
        JsonObject drawn = null!;
        await RouteOneAnswerTests.WithTheReportsRelevel(async svc =>
            drawn = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAndUseTests.BetaPageData(s, new Analysis.RoutePrefs { Choice = Analysis.RoutePrefs.Fastest }))));
        return drawn;
    }

    public async Task InitializeAsync()
    {
        var fastest = For((JsonObject)(await Played()).DeepClone());
        var balanced = For((JsonObject)fastest.DeepClone(), neverChose: false);
        var unplayed = For((await NowStripPages.Message()));
        HomeWhereToLevelPages.OneRelevelAtLevelOne(unplayed);
        var unplayedNone = For((await NowStripPages.Message()));
        unplayedNone["reinc"]!["now"]!["strip"] = new JsonArray(); unplayedNone["reinc"]!["now"]!["hours"] = null;
        var cap = For(await PageMessage.FarmingAtTheCap());
        var answered = For((JsonObject)fastest.DeepClone(), true, "routes-for-everyone");
        var tour = For((JsonObject)fastest.DeepClone(), true, "how-you-level");
        var past50 = KunarkPages.After((JsonObject)fastest.DeepClone());   // Kunark's levels 51 to 55 are the new ones: this relevel is at 52, with its band and its place
        past50["reinc"]!["journeyRaces"]!["now"]!["now"]!["level"] = 52;
        var off = (JsonObject)fastest.DeepClone(); off["settings"]!["routesForEveryone"] = false;   // the one line taken back: the beta's notice, no card
        var runs = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(fastest), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(balanced), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(unplayed), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(unplayedNone), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(cap), PageStep.Read("shown")));
        (Fastest, Balanced, Unplayed, NoRoute, AtTheCap) = (runs.Runs[0], runs.Runs[1], runs.Runs[2], runs.Runs[3], runs.Runs[4]);
        runs = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(answered), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(tour), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(fastest), PageStep.Click("#homeRelease [data-release=ok]"), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(fastest), PageStep.Click("#homeRelease [data-release=pick]"), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(off), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(past50), PageStep.Read("shown")));
        (Answered, Tour, Done, Picked, OffTheRelease, Past50) = (runs.Runs[0], runs.Runs[1], runs.Runs[2], runs.Runs[3], runs.Runs[4], runs.Runs[5]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class HomeReleaseCardPageTests(HomeReleasePages p) : IClassFixture<HomeReleasePages>
{
    [Fact]
    public void BelowTheCapTheCardFollowsWhereToLevelAndSaysYourRouteIsFastest()
    {
        var shown = p.Fastest.At("shown");
        Assert.Contains("Where to level", shown.Text("homeHero"), StringComparison.OrdinalIgnoreCase);
        var card = shown.Text("homeRelease");
        Assert.Contains("New in 1.0: your route", card);
        Assert.Contains("Where to level, above, is your route", card);
        Assert.Contains("How it's going compares each stretch of levels with your usual there.", card);
        Assert.Contains("Your route is Fastest until you pick another way.", card);
        Assert.Contains("Pick another way", card);
        Assert.Equal("", shown.Text("homeNotice"));   // no beta notice with routes for everyone
    }

    [Fact]
    public void AChosenRouteReadsByName() => Assert.Contains("Your route: Balanced.", p.Balanced.At("shown").Text("homeRelease"));

    [Fact]
    public void ARelevelWithNoCrawlYetHasTheCardWithoutHowItsGoing()
    {
        var card = p.Unplayed.At("shown").Text("homeRelease");
        Assert.Contains("Where to level, above, is your route", card);
        Assert.DoesNotContain("How it's going", card);
        Assert.Contains("Your route is Fastest", card);
    }

    [Fact]
    public void NoRouteYetAndTheCapDrawNoCardAndMarkNothingSeen()
    {
        foreach (var run in new[] { p.NoRoute, p.AtTheCap })
        {
            Assert.Equal("", run.At("shown").Text("homeRelease"));
            Assert.Empty(run.PostedAs("notice"));
        }
        Assert.Contains("No route yet", p.NoRoute.At("shown").Text("homeHero"));
    }

    [Fact]
    public void PastFiftyWithAPlaceInTheBandDrawsNoCardAndMarksNothingSeen()
    {
        Assert.Contains("Where to level", p.Past50.At("shown").Text("homeHero"), StringComparison.OrdinalIgnoreCase);   // the band's place is drawn
        Assert.Equal("", p.Past50.At("shown").Text("homeRelease"));
        Assert.Empty(p.Past50.PostedAs("notice"));
    }

    [Fact]
    public void ThePlayerWhoAnsweredOrWasAskedInTheTourNeverSeesTheCard()
    {
        Assert.Equal("", p.Answered.At("shown").Text("homeRelease"));
        Assert.Equal("", p.Tour.At("shown").Text("homeRelease"));
        Assert.Equal("", p.Tour.At("shown").Text("homeNotice"));
    }

    [Fact]
    public void OKClosesTheCardAndPostsTheNoticeOnce()
    {
        var seen = Assert.Single(p.Done.PostedAs("notice"));
        Assert.Equal("routes-for-everyone", (string?)seen["id"]);
        Assert.Equal("ok", (string?)seen["action"]);
        Assert.Equal("", p.Done.At("shown").Text("homeRelease"));
    }

    [Fact]
    public void PickAnotherWayPostsTheSameNoticeAndShowsSettings()
    {
        var seen = Assert.Single(p.Picked.PostedAs("notice"));
        Assert.Equal("routes-for-everyone", (string?)seen["id"]);
        Assert.Equal("ok", (string?)seen["action"]);
        Assert.Equal("settings", p.Picked.Page);
        Assert.Contains("How you level", p.Picked.At("shown").Text("settingsBody"));
    }

    [Fact]
    public void TakingTheReleaseBackBringsTheBetaNoticeAndNoCard()
    {
        var shown = p.OffTheRelease.At("shown");
        Assert.Contains("New in the beta: your route", shown.Text("homeNotice"));
        Assert.Equal("", shown.Text("homeRelease"));
    }

    /// <summary>Report #48: Where to level's strip draws the played part of the relevel (a stop with its visits) before the dashed legs of the route.</summary>
    [Fact]
    public void WhereToLevelsStripDrawsThePlayedPartBeforeTheRoutesDashedLegs()
    {
        var titles = p.Fastest.At("shown").Hover("homeHero").Split((char)10).Where(l => l.Contains("levels ", StringComparison.Ordinal)).ToList();
        Assert.True(titles.Count > 1, string.Join(" | ", titles));
        Assert.Contains(" visit", titles[0]);                       // the played part first...
        Assert.Contains(titles, l => !l.Contains(" visit"));        // ...then the route's legs
    }
}
