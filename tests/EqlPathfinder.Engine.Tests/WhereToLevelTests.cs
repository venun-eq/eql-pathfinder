using EqlPathfinder.Engine.Live;

namespace EqlPathfinder.Engine.Tests;

/// <summary>"Where to level" (docs/specs/tonight-card.md): Home's card, Ask's page and the overlay before the first kill name one first place, with the engine's own "min a level".</summary>
public class WhereToLevelTests
{
    private static double Num(System.Text.Json.Nodes.JsonNode? n) => n?.GetValue<double>() ?? double.NaN;

    /// <summary>The first place's minutes a level is the engine's number on the strip box (its hours over its levels), and Home, the route answer and the overlay all carry that one first leg.</summary>
    [Fact]
    public Task HomeAndTheOverlayNameOneFirstPlaceWithTheEnginesMinutesALevel() => RouteOneAnswerTests.WithTheReportsRelevel(async (svc, options) =>
    {
        var saved = new Analysis.RoutePrefs { Choice = Analysis.RoutePrefs.Balanced };
        options.Routes = true;
        options.Route = saved;
        var data = await svc.Query(s => RoutePreviewAndUseTests.Node(RoutePreviewAndUseTests.BetaPageData(s, saved)));
        // The route now starts with a token run (one crawl, played whole), which has no minutes a level: the first place with a time a level is the one named.
        var first = data["reinc"]!["bandHome"]!["toGo"]!["strip"]!.AsArray().First(b => b!["minutesPerLevel"] != null)!;
        int from = (int)first["from"]!, to = (int)first["to"]!;
        Assert.True(to > from);
        int minutes = (int)first["minutesPerLevel"]!;
        Assert.Equal((int)Math.Round(Num(first["hours"]) * 60 / (first["levels"] is { } played ? Num(played) : to - from), MidpointRounding.AwayFromZero), minutes);
        var now = data["reinc"]!["now"]!["strip"]!.AsArray().First(b => b!["minutesPerLevel"] != null)!;
        Assert.Equal(minutes, (int)now["minutesPerLevel"]!);
        var snap = await svc.Query(s => s.BuildSnapshot());
        var ahead = snap.Ahead.First(a => a.MinutesPerLevel != null);
        Assert.Equal((string)first["place"]!, ahead.Place);
        Assert.Equal(to, ahead.To);
        Assert.Equal(minutes, ahead.MinutesPerLevel);
        var words = OverlayRows.Waiting([ahead])!;
        Assert.Equal("2 to 4 runs to 40", words.Right);   // the engine's runs left from where the player stands, in the spec's words
    });

    [Fact]
    public void TheWaitingWordsNameTheNextPlaceAndTagATry()
    {
        var words = OverlayRows.Waiting([new(@"Castle of Mistmoore D0", 38, 42, MinutesPerLevel: 18), new("Kedge Keep D2", 42, 50, MinutesPerLevel: 14)])!;
        Assert.Equal(("Castle of Mistmoore D0", "to 42 · 18 min a level", "then Kedge Keep D2"), (words.Place, words.Right, words.Then));
        var tried = OverlayRows.Waiting([new("Lower Guk D0", 38, 40, Try: true, MinutesPerLevel: 20)])!;
        Assert.Equal("a try · to 40 · 20 min a level", tried.Right);
        Assert.Null(tried.Then);
        Assert.Null(OverlayRows.Waiting([]));
    }

    /// <summary>A place whose difficulty changes (D0 to 25, then D2) is one strip box but two moves: the overlay's Next and Home's first two places read the stops, each with its own minutes a level.</summary>
    [Fact]
    public void ADifficultyChangeAtOnePlaceIsTwoMovesNotOneAveragedBox()
    {
        var cells = new List<Analysis.RouteCell>();
        for (int l = 20; l < 30; l++)
        {
            cells.Add(new(l, 0, "Castle of Mistmoore D0", l < 25 ? 0.2 : 0.6, 100, 5, 5, 1));
            cells.Add(new(l, 2, "Castle of Mistmoore D2", l < 25 ? 0.5 : 0.3, 100, 5, 5, 1));
        }
        var route = Analysis.RouteAnswers.RouteFor(new Analysis.RouteInputs { From = 20, To = 30, FarmRate = 100, Farmed = [0, 2], CellsRevision = "r", Cells = cells, Choice = Analysis.RoutePrefs.Balanced, Try = false, FitToken = false });
        Assert.Single(route.Strip);   // the strip joins them into one box
        var now = Analysis.NowAnswers.Of(new Analysis.NowInputs("k", [], 50, route));
        Assert.Equal(2, now.Next.Count);
        Assert.Equal(("Castle of Mistmoore D0", 20, 25), (now.Next[0].Place, now.Next[0].From, now.Next[0].To));
        Assert.Equal(("Castle of Mistmoore D2", 25, 30), (now.Next[1].Place, now.Next[1].From, now.Next[1].To));
        Assert.Equal(60 * 0.2, now.Next[0].MinutesPerLevel!.Value, 0);
        var home = route.Ahead(0).First;
        Assert.Equal(now.Next.Select(n => (n.Place, n.From, n.To, n.MinutesPerLevel)), home.Select(b => (b.Place, b.From, b.To, b.MinutesPerLevel)));
    }
}
