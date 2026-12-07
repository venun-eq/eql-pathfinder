using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// The quickest route is the default (docs/specs/time-first-default.md), on the pages: the engine's own page data with a finished relevel
/// (Ask's cards and the notice), a Like you play pick before one finishes, and Home's kind line on the beta.
/// </summary>
public sealed class TimeFirstDefaultPages : IAsyncLifetime
{
    internal PageRun Notice { get; private set; } = null!;
    internal PageRun Cards { get; private set; } = null!;
    internal PageRun Plain { get; private set; } = null!;
    internal PageRun LikeNoRelevel { get; private set; } = null!;
    internal PageRun Kind { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        JsonObject never = null!, likeNone = null!;
        await RouteOneAnswerTests.WithTheReportsRelevel(async svc =>
            never = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAndUseTests.BetaPageData(s, null))));
        await RoutePreviewAndUseTests.WithARelevelOn(async svc =>
            likeNone = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAndUseTests.BetaPageData(s, new RoutePrefs { Choice = RoutePrefs.LikeYouPlay }))));
        var first = await PageMessage.Answer(PageMessage.LevelFromHere);
        var plain = (JsonObject)never.DeepClone();
        plain["route"]!["choices"]![0]!["words"] = "";   // a Fastest card the engine has no words for
        var kind = await HomeGoalPages.Leveling("motes", "D4");   // a farmed relevel on now: the old line said "Counting motes"
        kind["route"] = new JsonObject { ["choice"] = RoutePrefs.Fastest, ["name"] = "Fastest", ["savedChoice"] = RoutePrefs.Fastest, ["savedName"] = "Fastest", ["fromHere"] = null };
        var opened = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(((JsonObject)never.DeepClone()).With("settings.routesForEveryone", false)), PageStep.Read("shown"), PageStep.Click("#homeNotice [data-notice=\"fastest\"].primary")),
            h => h.Run("ask", PageStep.Send(never.DeepClone()), PageStep.Send(first.DeepClone()), PageStep.Read("shown")),
            h => h.Run("ask", PageStep.Send(plain), PageStep.Send(first.DeepClone()), PageStep.Read("shown")),
            h => h.Run("ask", PageStep.Send(likeNone.DeepClone()), PageStep.Send(first.DeepClone()), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(kind), PageStep.Read("shown")));
        (Notice, Cards, Plain, LikeNoRelevel, Kind) = (opened.Runs[0], opened.Runs[1], opened.Runs[2], opened.Runs[3], opened.Runs[4]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class TimeFirstDefaultPageTests(TimeFirstDefaultPages p) : IClassFixture<TimeFirstDefaultPages>
{
    [Fact]
    public void TheNoticesGoldButtonIsFastestAndLikeIPlayCarriesItsPrice()
    {
        var shown = p.Notice.At("shown").Text("homeNotice");
        Assert.Contains("Until you pick, your route is Fastest.", shown);
        Assert.Matches(@"Like I play · \+", shown);
        var saved = Assert.Single(p.Notice.PostedAs("setting"), s => (string?)s["key"] == "routeChoice");
        Assert.Equal(RoutePrefs.Fastest, (string?)saved["value"]);   // the click on the primary button saved Fastest
    }

    [Fact]
    public void AsksCardsRunFastestBalancedMostMotesLikeYouPlayAndTheUnpickedOneIsPriced()
    {
        var ask = p.Cards.At("shown").Text("askBody");
        var lines = ask.Split((char)10).Select(l => l.Trim()).ToList();
        int[] at = new[] { "Fastest", "Balanced", "Most motes", "Like you play" }.Select(w => lines.IndexOf(w)).ToArray();
        Assert.DoesNotContain(-1, at);
        Assert.Equal(at.OrderBy(x => x), at);
        Assert.Contains("over Fastest", ask);
    }

    [Fact]
    public void AFastestCardWithNoWordsFromTheEngineSaysTheQuickestPlaces() =>
        Assert.Contains("The quickest places at each level", p.Plain.At("shown").Text("askBody"));

    [Fact]
    public void LikeYouPlayPickedBeforeAFinishedRelevelIsTheGoldCardWithFastestsNumbers()
    {
        var ask = p.LikeNoRelevel.At("shown").Text("askBody");
        Assert.Contains("Fastest until you've finished a relevel", ask);
        Assert.DoesNotContain("over Fastest", ask);
        Assert.Contains("Like you play", ask);
    }

    [Fact]
    public void OnTheBetaHomesKindLineGivesTheRouteInForce()
    {
        var hero = p.Kind.At("shown").Text("homeHero");
        Assert.Contains("Your route: ", hero);
        Assert.Contains("Change →", hero);
        Assert.DoesNotContain("Counting motes", hero);
    }
}
