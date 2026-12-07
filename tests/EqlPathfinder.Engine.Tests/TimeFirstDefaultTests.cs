using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>The quickest route is the default (docs/specs/time-first-default.md): no word, an unknown word and Like you play without a finished relevel all read as Fastest.</summary>
public class TimeFirstDefaultTests
{
    private static RouteInputs Inputs(string? choice, int finished) => new()
    {
        From = 1,
        To = 50,
        XpByLevel = [1.0],
        FarmRate = 100,
        Farmed = [3, 4],
        CellsRevision = "r",
        Choice = choice!,
        FinishedCount = finished,
    };

    [Fact]
    public void ANewSavedRouteDefaultsToFastest() => Assert.Equal(RoutePrefs.Fastest, new RoutePrefs().Choice);

    [Fact]
    public void NoWordAnUnknownWordAndLikeYouPlayWithNoFinishedRelevelResolveToFastest()
    {
        Assert.Equal(RoutePrefs.Fastest, RouteStrategies.Resolve(Inputs("exploreMore", 3)).Word);
        Assert.Equal(RoutePrefs.Fastest, RouteStrategies.Resolve(Inputs("", 3)).Word);
        Assert.Equal(RoutePrefs.Fastest, RouteStrategies.Resolve(Inputs(RoutePrefs.LikeYouPlay, 0)).Word);
        Assert.Equal(RoutePrefs.Fastest, RouteStrategies.Resolve(Inputs(RoutePrefs.Row, 3)).Word);   // a row with no level
        Assert.Equal(RoutePrefs.LikeYouPlay, RouteStrategies.Resolve(Inputs(RoutePrefs.LikeYouPlay, 2)).Word);
    }

    [Fact]
    public void TheStrategiesAndCardsRunFastestBalancedMostMotesThenLikeYouPlayAndSeeTheWorld()
    {
        Assert.Equal([RoutePrefs.Fastest, RoutePrefs.Balanced, RoutePrefs.MostMotes, RoutePrefs.LikeYouPlay, RoutePrefs.SeeTheWorld, RoutePrefs.Row], RouteStrategies.All.Select(s => s.Word));
        Assert.Equal([RoutePrefs.Fastest, RoutePrefs.Balanced, RoutePrefs.MostMotes], RouteStrategies.Cards.Select(s => s.Word));
    }

    private static double Num(System.Text.Json.Nodes.JsonNode? n) => (double)n!;

    [Fact]
    public Task APlayerWhoNeverPickedHasFastestInForceAndLikeYouPlayPricedOverIt() => RouteOneAnswerTests.WithTheReportsRelevel(async svc =>
    {
        var route = await svc.Query(s => RoutePreviewAndUseTests.Node(s.RouteInForce(null)));
        Assert.Equal(RoutePrefs.Fastest, (string?)route["choice"]);
        Assert.True((bool)route["neverChose"]!);
        Assert.Equal([RoutePrefs.Fastest, RoutePrefs.Balanced, RoutePrefs.MostMotes], route["choices"]!.AsArray().Select(c => (string?)c!["choice"]));
        var like = route["like"];
        Assert.NotNull(like);   // the case has two finished relevels
        double fastest = Num(route["choices"]![0]!["hours"]);
        double extra = Num(like!["hours"]) - fastest;
        Assert.True(Num(like["hours"]) > 0 && Num(like["t5"]) > 0);
        string? price = (string?)like["price"];
        if (Math.Round(extra * 60) >= 1) Assert.Equal("+" + RouteWords.Minutes((int)Math.Round(extra * 60)), price);
        else Assert.Null(price);
    });

    [Fact]
    public Task LikeYouPlayOncePickedIsKeptWithAFinishedRelevel() => RouteOneAnswerTests.WithTheReportsRelevel(async svc =>
    {
        var route = await svc.Query(s => RoutePreviewAndUseTests.Node(s.RouteInForce(new RoutePrefs { Choice = RoutePrefs.LikeYouPlay })));
        Assert.Equal(RoutePrefs.LikeYouPlay, (string?)route["choice"]);   // picked and kept: two relevels finished
    });

    [Fact]
    public Task WithNoFinishedRelevelThereIsNoLikeYouPlayCard() => RoutePreviewAndUseTests.WithARelevelOn(async svc =>
    {
        var route = await svc.Query(s => RoutePreviewAndUseTests.Node(s.RouteInForce(null)));
        Assert.Null(route["like"]);
    });

    [Fact]
    public Task LikeYouPlayPickedBeforeAFinishedRelevelIsSentAsSavedBesideFastestInForce() => RoutePreviewAndUseTests.WithARelevelOn(async svc =>
    {
        var route = await svc.Query(s => RoutePreviewAndUseTests.Node(s.RouteInForce(new RoutePrefs { Choice = RoutePrefs.LikeYouPlay })));
        Assert.Equal(RoutePrefs.Fastest, (string?)route["choice"]);
        Assert.Equal(RoutePrefs.LikeYouPlay, (string?)route["savedChoice"]);
        Assert.Equal("Like you play", (string?)route["savedName"]);
        Assert.Null(route["like"]);
    });
}
