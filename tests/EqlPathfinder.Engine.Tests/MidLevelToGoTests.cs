using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Pages;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// release-1-0, check only (no fix): at 48.26 Where to level reads "to 49 · ≈ 23 min". Is that the time left in the level, or a whole level's time?
/// The case is route-one-answer's relevel at 36 with a quarter of the level played. The test states what the engine does today and fails when it changes,
/// so whoever sizes the fix (report #50, chest-xp-in-the-level) sees the finding move.
/// </summary>
public class MidLevelToGoTests
{
    private static readonly string[] AQuarterOfALevel = new[] { "You have entered Kedge Keep 2 (Refined)." }.Concat(Enumerable.Repeat("You gain experience! (5.000%)", 5)).ToArray();

    private static double Num(JsonNode? n) => n?.GetValue<double>() ?? double.NaN;

    private static async Task<(double Level, int From, double Hours, double FromAt)> FirstLeg(string[] after)
    {
        (double, int, double, double) got = default;
        await RouteOneAnswerTests.WithTheReportsRelevel(async (svc, options) =>
        {
            var data = await svc.Query(s => RoutePreviewAndUseTests.Node(RoutePreviewAndUseTests.BetaPageData(s, new RoutePrefs { Choice = RoutePrefs.Balanced })));
            var leg = data["reinc"]!["bandHome"]!["toGo"]!["first"]![0]!;
            got = (Num(data["reinc"]!["journeyRaces"]!["now"]!["now"]!["level"]), (int)leg["from"]!, Num(leg["hours"]), Num(data["route"]!["legs"]![0]!["fromAt"]));
        }, after);
        return got;
    }

    [Fact]
    public async Task TheFirstLegsTimeCountsOnlyWhatIsLeftOfTheLevelWithAQuarterOfItPlayed()
    {
        var start = await FirstLeg([]);
        var quarter = await FirstLeg(AQuarterOfALevel);
        Assert.Equal(36, start.Level);
        Assert.InRange(quarter.Level, 36.2, 36.3);              // a quarter of level 36 is played...
        Assert.InRange(quarter.FromAt, 36.2, 36.3);             // ...the first leg's count is asked from where the bar stands, so a start fraction that is ignored fails here...
        Assert.Equal(36, quarter.From);                         // ...the leg still starts at the whole level 36 ("to 37")...
        Assert.Equal(0.825, quarter.Hours, 6);                  // ...and its hours are the counted runs' (route-from-runs): the same 49.5 minutes as from the whole level, since a quarter of a level never shortens a crawl (Balanced now keeps the best counted route of the three ways, so this is that route's first leg: 34.5 minutes before).
        Assert.Equal(start.Hours, quarter.Hours, 6);
        Assert.True(quarter.Hours <= start.Hours + 1e-9);        // what is left of the level never costs more than the whole level
    }
}
