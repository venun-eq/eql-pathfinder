using System.Globalization;
using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Pages;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// One hours to go and one ahead or behind for your relevel (docs/specs/one-relevel-number.md): Home, Ask, Plan, History and the overlay show the
/// same engine answer for the open relevel, and a place at a level is weighed one way wherever it is solved.
/// </summary>
public class OneRelevelNumberTests
{
    private static double Num(JsonNode? n) => n?.GetValue<double>() ?? double.NaN;

    private static PlaceLevels Place(string name, double minutes, int visits, int from, int to)
    {
        var m = new double?[49]; var t5 = new double[49]; var n = new int[49]; var last = new DateTime?[49];
        for (int L = from; L < to; L++) (m[L - 1], t5[L - 1], n[L - 1], last[L - 1]) = (minutes, 10, visits, new DateTime(2026, 11, 20));
        return new PlaceLevels(name, m, t5, n, last);
    }

    private static AskData Data(PlaceLevels p) => new() { Places = [p], Bands = [], Difficulties = [], Published = true };

    /// <summary>
    /// A place both you and the players who share have played, at a level: Ask's chain and the route model (Home's, Plan's, the overlay's) read the same minutes.
    /// 4 of your visits at 8 minutes a level against 6 of theirs at 12 weigh 4 ÷ (4 + 3) yours in the route model; the chain used 4 ÷ (4 + 1).
    /// </summary>
    [Fact]
    public void APlaceAtALevelIsWeighedOneWay()
    {
        var mine = Place("Estate of Unrest D4", 8, 4, 20, 30);
        var theirs = Place("Estate of Unrest D4", 12, 6, 20, 30);
        var chain = Ask.Chain(Data(mine), 20, 22, countMotes: false, farmRate: 50, pool: Data(theirs));
        var cells = RouteModel.Cells([mine], [theirs]).Where(c => c.Level is 20 or 21).ToList();
        Assert.Equal(2, cells.Count);
        Assert.Equal(Math.Round(cells.Sum(c => c.HoursPerLevel) * 60, 1), chain.Minutes, 6);   // a leg's minutes are rounded to a tenth
        Assert.Equal(Math.Round(cells[0].OwnWeight, 2), Assert.Single(chain.Legs).MineShare, 6);
    }

    private static string? HomesHistoryToGo(JsonNode r) =>
        (string?)r["classHistory"]!["rows"]!.AsArray().FirstOrDefault(x => (bool)x!["now"]!)?["active"]?.AsArray().Select(a => (string?)a!["toGo"]).FirstOrDefault(t => t != null);

    /// <summary>
    /// The open relevel's hours to go, for each choice the player may have in force and after a ding the loadout alone saw: Home's route line, its hero, Ask's route,
    /// Plan's board, History's Active column and the overlay's header read one number.
    /// </summary>
    [Theory]
    [InlineData(RoutePrefs.Balanced, false)]
    [InlineData(RoutePrefs.Fastest, false)]
    [InlineData(RoutePrefs.MostMotes, false)]
    [InlineData(RoutePrefs.Balanced, true)]
    public Task EveryViewShowsTheSameHoursToGo(string choice, bool ding) => RouteOneAnswerTests.WithTheReportsRelevel(async (svc, options) =>
    {
        var saved = new RoutePrefs { Choice = choice };
        options.Routes = true;
        options.Route = saved;
        var data = await svc.Query(s => RoutePreviewAndUseTests.Node(PageData.Build(s, null, new CampaignPlan(), PageDataTests.Settings() with { Beta = true, OnBetaBuild = true }, null, t => t.RouteInForce(saved), saved)));
        var snap = await svc.Query(s => s.BuildSnapshot());
        var r = data["reinc"]!;
        double home = Num(r["bandHome"]!["toGo"]!["hours"]);
        Assert.True(home > 0);
        Assert.Equal(home, Num(data["route"]!["hours"]), 6);                                                       // Ask
        Assert.Equal(home, snap.Journey!.EtaHours!.Value, 6);                                                      // the overlay's header
        Assert.Equal(home, Num(r["levelingBoard"]!["rows"]!.AsArray().First(x => (bool)x!["now"]!)!["hours"]), 6);    // Plan
        Assert.Equal(Math.Round(home, 1).ToString("0.0", CultureInfo.InvariantCulture), HomesHistoryToGo(r));        // History's Active column
    }, ding ? ["You have gained a level! Welcome to level 37!"] : []);

    /// <summary>One ahead or behind: History's line for the relevel on says what Home's verdict says, in minutes and in its word.</summary>
    [Fact]
    public Task HistoryAndHomeSayTheSameAheadOrBehind() => RouteOneAnswerTests.WithTheReportsRelevel(async (svc, options) =>
    {
        var saved = new RoutePrefs { Choice = RoutePrefs.Balanced };
        options.Routes = true;
        options.Route = saved;
        var data = await svc.Query(s => RoutePreviewAndUseTests.Node(PageData.Build(s, null, new CampaignPlan(), PageDataTests.Settings() with { Beta = true, OnBetaBuild = true }, null, t => t.RouteInForce(saved), saved)));
        var r = data["reinc"]!;
        var verdict = r["levelRaceHome"]!["verdict"]!;                                                                 // the race's own verdict: History's and the legend's too (typical-like-for-like)
        Assert.NotNull((string?)verdict["way"]);
        var line = r["classHistory"]!["rows"]!.AsArray().First(x => (bool)x!["now"]!)!["lines"]!.AsArray().Last()!;
        Assert.Equal((string?)verdict["way"], (string?)line["way"]);
        Assert.Equal(Num(verdict["aheadMinutes"]), Num(line["aheadMinutes"]), 6);
        var card = r["levelRace"]!;                                                                                    // History's race card says it too
        Assert.Equal((string?)verdict["way"], (string?)card["usualWay"]);
        Assert.Equal(Num(verdict["aheadMinutes"]), Num(card["usualAheadMinutes"]), 6);
    });
}
