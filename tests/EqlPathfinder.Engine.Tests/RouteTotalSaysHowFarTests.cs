using System.Text.Json;
using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Pages;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/route-total-says-how-far.md: a route whose numbers stop at a level never reports its time as reaching 50. The player's case: one
/// character at 24, one finished Ruins of Old Guk D1 clear and no community numbers, so the route has 8 minutes for 24 → 25 and nothing after.
/// Every page that names those minutes names 25 with them, the level the route's own answer says they reach (<see cref="RouteAnswer.ReachesTo"/>).
/// </summary>
public class RouteTotalSaysHowFarTests
{
    private static RouteInputs OneLevel(string choice) => new()
    {
        From = 24,
        To = 50,
        FarmRate = 50,
        Farmed = [3, 4],
        CellsRevision = "one-guk-clear",
        Cells = [new RouteCell(24, 1, "Ruins of Old Guk D1", 8 / 60.0, 0, 5, 0, 1)],
        Choice = choice,
    };

    [Fact]
    public void TheRoutesHoursReachTheLevelAfterTheLastOneWithNumbers()
    {
        var a = RouteAnswers.RouteFor(OneLevel(RoutePrefs.Fastest));
        Assert.Equal(8 / 60.0, a.Hours, 3);
        Assert.Equal(25, a.ReachesTo);
    }

    /// <summary>Home: "≈ 8 min to 25 on your route", never "to 50". The Now answer's level for the hours is the route's, not the cap.</summary>
    [Fact]
    public void HomesHoursToGoNameTheLevelTheyReachNotTheCap()
    {
        var a = RouteAnswers.RouteFor(OneLevel(RoutePrefs.Fastest));
        var now = NowAnswers.Of(new NowInputs("k", [], 50, a));
        Assert.Equal(8 / 60.0, now.Hours!.Value, 3);
        Assert.Equal(25, now.HoursTo);
    }

    /// <summary>Ask: each way's "8 min" comes with the level it reaches, from that way's own answer, so the page can say how far.</summary>
    [Fact]
    public void AsksWaysEachCarryTheLevelTheirHoursReach()
    {
        var three = RouteStrategies.Cards.Select(c => RouteAnswers.RouteFor(OneLevel(c.Word))).ToList();
        var page = JsonSerializer.SerializeToNode(RoutePage.Of(three[0], RouteCards.Of(three), false))!.AsObject();
        var choices = page["choices"]!.AsArray();
        Assert.NotEmpty(choices);
        Assert.All(choices, c => Assert.Equal(25, c!["reachesTo"]?.GetValue<int>()));
        Assert.Equal(25, page["reachesTo"]?.GetValue<int>());
    }

    private static RouteInputs Cells(int to, params RouteCell[] cells) => OneLevel(RoutePrefs.Fastest) with { To = to, Cells = cells };
    private static RouteCell Guk(int level) => new(level, 1, "Ruins of Old Guk D1", 8 / 60.0, 0, 5, 0, 1);

    private static JsonObject PageOf(RouteInputs inputs)
    {
        var three = RouteStrategies.Cards.Select(c => RouteAnswers.RouteFor(inputs with { Choice = c.Word })).ToList();
        var world = RouteAnswers.RouteFor(inputs with { Choice = RoutePrefs.SeeTheWorld });
        return JsonSerializer.SerializeToNode(RoutePage.Of(three[0], RouteCards.Of(three, world), false))!.AsObject();
    }

    /// <summary>See the world carries its own level, and the way's words say "D1 to 25" while the hours stop short.</summary>
    [Fact]
    public void SeeTheWorldAndTheWaysWordsSayWhereTheHoursStop()
    {
        var page = PageOf(OneLevel(RoutePrefs.Fastest));
        Assert.Equal(25, page["world"]!["reachesTo"]?.GetValue<int>());
        Assert.Equal("D1 to 25", page["choices"]!.AsArray()[0]!["words"]!.GetValue<string>());
        Assert.Equal("D1 to 25", RouteAnswers.RouteFor(OneLevel(RoutePrefs.Fastest)).CardWords);
    }

    /// <summary>The guard: numbers all the way read as today, "D1 all the way", and the level is the route's own end.</summary>
    [Fact]
    public void NumbersAllTheWayReadAsTheyDidWithTheEndAsTheLevel()
    {
        var inputs = Cells(26, Guk(24), Guk(25));
        var a = RouteAnswers.RouteFor(inputs);
        Assert.Equal(26, a.ReachesTo);
        Assert.Equal("D1 all the way", a.CardWords);
        var now = NowAnswers.Of(new NowInputs("k", [], 26, a));
        Assert.Equal(26, now.HoursTo);
        var page = PageOf(inputs);
        Assert.All(page["choices"]!.AsArray(), c => Assert.Equal(26, c!["reachesTo"]?.GetValue<int>()));
        Assert.Equal(26, page["to"]?.GetValue<int>());
    }

    /// <summary>A gap in the middle (numbers at 24 and 30 only): the hours are those to 25, the minutes past the gap never join them.</summary>
    [Fact]
    public void MinutesFromPastAGapNeverCountToTheLevelTheHoursReach()
    {
        var a = RouteAnswers.RouteFor(Cells(50, Guk(24), Guk(30) with { HoursPerLevel = 6 / 60.0 }));
        Assert.Equal(25, a.ReachesTo);
        var now = NowAnswers.Of(new NowInputs("k", [], 50, a));
        Assert.Equal(8 / 60.0, now.Hours!.Value, 3);
        Assert.Equal(25, now.HoursTo);
        var page = PageOf(Cells(50, Guk(24), Guk(30) with { HoursPerLevel = 6 / 60.0 }));
        Assert.All(page["choices"]!.AsArray(), c => Assert.Equal(8 / 60.0, c!["hours"]!.GetValue<double>(), 3));
    }

    /// <summary>The first level ahead has no numbers but a later one has: no hours at all, never "to 24".</summary>
    [Fact]
    public void WhenTheFirstLevelAheadHasNoNumbersThereAreNoHours()
    {
        var a = RouteAnswers.RouteFor(Cells(50, Guk(26)));
        Assert.Equal(24, a.ReachesTo);
        var now = NowAnswers.Of(new NowInputs("k", [], 50, a));
        Assert.Null(now.Hours);
        Assert.Null(now.HoursTo);
    }

    private static string Web(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../src/EqlPathfinder.App/web/js", file));

    /// <summary>race.js's etaWords (Home's relevel rows, How it's going, Plan's run rows) says "to 25" below the cap, not only past 50.</summary>
    [Fact]
    public void EtaWordsNameTheLevelWheneverItIsBelowTheCap()
    {
        var race = Web("race.js");
        Assert.Contains("j.etaTo < cap()", race);
        Assert.DoesNotContain("j.etaTo < n.to", race);
        Assert.Contains("etaWords(x)", Web("campaign.js"));
    }

    /// <summary>Home's Leveling card, the beta card and the relevel row's "→" end read the route's own level.</summary>
    [Fact]
    public void HomeNamesTheLevelTheHoursReach()
    {
        var home = Web("home.js");
        Assert.DoesNotContain("to ${cap()}</b> on your route", home);
        Assert.Contains("to ${nw.reachesTo ?? cap()}</b> on your route", home);
        Assert.Contains("cap: nw.reachesTo < cap() ? nw.reachesTo : null", home);
    }

    /// <summary>Ask's cards say where the hours stop under the big line, against the route's own end.</summary>
    [Fact]
    public void AskNamesWhereEachWaysHoursStop()
    {
        var ask = Web("askroute.js");
        Assert.Contains("no hours yet for ${c.reachesTo}–${v.to}", ask);
    }

    private static RouteCell Cell(int level, string place, double minutes, double t5PerHour) => new(level, 1, place, minutes / 60.0, t5PerHour, 5, 0, 1);

    private static JsonObject PageWithLike(RouteInputs inputs)
    {
        var three = RouteStrategies.Cards.Select(c => RouteAnswers.RouteFor(inputs with { Choice = c.Word })).ToList();
        var world = RouteAnswers.RouteFor(inputs with { Choice = RoutePrefs.SeeTheWorld });
        var like = RouteAnswers.RouteFor(inputs with { Choice = RoutePrefs.LikeYouPlay, Finished = [new Dictionary<int, int> { [24] = 1 }], FinishedCount = 1 });
        return JsonSerializer.SerializeToNode(RoutePage.Of(three[0], RouteCards.Of(three, world, like), false))!.AsObject();
    }

    /// <summary>Review finding 2: Like you play shows the hours to the level it reaches, as the cards do, never the minutes past the gap.</summary>
    [Fact]
    public void LikeYouPlayCountsOnlyTheHoursToTheLevelItReaches()
    {
        var page = PageWithLike(Cells(50, Guk(24), Guk(30) with { HoursPerLevel = 6 / 60.0 }));
        Assert.Equal(25, page["like"]!["reachesTo"]!.GetValue<int>());
        Assert.Equal(8 / 60.0, page["like"]!["hours"]!.GetValue<double>(), 3);
    }

    /// <summary>Review finding 3: the first level ahead has no numbers, a later one has: each way, See the world and Like send no hours, so no card reads "under 1 min".</summary>
    [Fact]
    public void WaysWithNoNumbersAtTheFirstLevelAheadSendNoHours()
    {
        var page = PageWithLike(Cells(50, Guk(26)));
        Assert.All(page["choices"]!.AsArray(), c => Assert.Null(c!["hours"]));
        Assert.Null(page["world"]!["hours"]);
        Assert.Null(page["like"]!["hours"]);
    }

    /// <summary>Review finding 5: Now with no hours says no level either, so Home draws no "no hours yet" under an empty slot.</summary>
    [Fact]
    public void TheNowPageHasNoLevelWhenItHasNoHours()
    {
        var a = RouteAnswers.RouteFor(Cells(50, Guk(26)));
        var now = NowAnswers.Of(new NowInputs("k", [], 50, a));
        var page = JsonSerializer.SerializeToNode(TrackerService.NowPage(now, 50, null))!.AsObject();
        Assert.Null(page["reachesTo"]);
        var ok = RouteAnswers.RouteFor(OneLevel(RoutePrefs.Fastest));
        var okPage = JsonSerializer.SerializeToNode(TrackerService.NowPage(NowAnswers.Of(new NowInputs("k", [], 50, ok)), 50, null))!.AsObject();
        Assert.Equal(25, okPage["reachesTo"]!.GetValue<int>());
    }

    /// <summary>Review finding 6: Major-eq (each way's, See the world's, Like's) and the comparisons stop at the level the hours reach.</summary>
    [Fact]
    public void MajorEqAndComparisonsStopAtTheLevelTheHoursReach()
    {
        var page = PageWithLike(Cells(50, Cell(24, "Ruins of Old Guk D1", 8, 10), Cell(30, "Ruins of Old Guk D1", 6, 100)));
        double t5 = 8 / 60.0 * 10;
        Assert.All(page["choices"]!.AsArray(), c => Assert.Equal(t5, c!["t5"]!.GetValue<double>(), 3));
        Assert.Equal(t5, page["world"]!["t5"]!.GetValue<double>(), 3);
        Assert.Equal(t5, page["like"]!["t5"]!.GetValue<double>(), 3);
        Assert.All(page["choices"]!.AsArray(), c => Assert.Null(c!["less"]));
    }

    /// <summary>Review finding 7: a move to a place that starts past the gap is not travel to the level the hours reach.</summary>
    [Fact]
    public void TravelToAPlacePastTheGapNeverCounts()
    {
        var inputs = Cells(50, Guk(24), Cell(26, "Najena D1", 6, 0)) with { TravelMinutes = 5 };
        var a = RouteAnswers.RouteFor(inputs);
        Assert.Equal(25, a.ReachesTo);
        Assert.Equal(8 / 60.0, a.HoursToReach, 3);
    }

    /// <summary>Designer finding: Ask's "N moves · minutes" line counts only the moves that start below the level the hours reach, as the hours do.</summary>
    [Fact]
    public void TheMovesLineCountsOnlyTheMovesBelowTheLevelTheHoursReach()
    {
        var none = PageOf(Cells(50, Guk(24), Cell(26, "Najena D1", 6, 0)) with { TravelMinutes = 5 });
        Assert.Equal((0, 0.0), (none["moves"]!.GetValue<int>(), none["travelHours"]!.GetValue<double>()));
        var one = PageOf(Cells(50, Guk(24), Cell(25, "Najena D1", 6, 0), Cell(30, "Guk Two D1", 6, 0)) with { TravelMinutes = 5 });
        Assert.Equal(1, one["moves"]!.GetValue<int>());
        Assert.Equal(5 / 60.0, one["travelHours"]!.GetValue<double>(), 6);
    }

    /// <summary>Designer finding: under an hour the minutes read as the hero reads them, in Up next, the beta rows and Plan.</summary>
    [Fact]
    public void UnderAnHourEveryPlaceSaysMinutes()
    {
        Assert.Contains("const activeWords = h =>", Web("core.js"));
        var home = Web("home.js");
        Assert.DoesNotContain("${fmt(j.etaHours)} active hours", home);
        Assert.DoesNotContain("${fmt(route.hours)} active hours", home);
        Assert.Contains("activeWords(j.etaHours)", home);
        Assert.Contains("timeWords(x.etaHours * 60)", Web("campaign.js"));
    }
}
