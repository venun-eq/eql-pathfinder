using System.Text.Json;
using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Pages;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// History's race by levels as the page draws it (docs/specs/relevel-race-by-levels.md): the engine's answer (<see cref="LevelRaces.Of"/>, made as the tests
/// of it make it) sent as the page data's <c>reinc.levelRace</c> on the beta, and what the page says of it read back.
/// </summary>
public sealed class LevelRacePages : IAsyncLifetime
{
    internal PageRun From10 { get; private set; } = null!;
    internal PageRun Short { get; private set; } = null!;
    internal PageRun None { get; private set; } = null!;
    internal PageRun Off { get; private set; } = null!;
    internal PageRun NoRaceRoutesOn { get; private set; } = null!;
    internal PageRun NoRaceRoutesOff { get; private set; } = null!;

    private static JsonNode Sent(LevelRace r) => JsonSerializer.SerializeToNode(r, PageJson.Options)!;

    public async Task InitializeAsync()
    {
        JsonObject page = null!;
        await RouteOneAnswerTests.WithTheReportsRelevel(async svc => page = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAndUseTests.BetaPageData(s, new RoutePrefs { Choice = RoutePrefs.Balanced }))));
        JsonObject With(LevelRace? r, bool beta = true)
        {
            var m = (JsonObject)page.DeepClone();
            m["reinc"]!["levelRace"] = r == null ? null : Sent(r);
            m["settings"]!["routes"] = beta;
            return m;
        }
        JsonObject WithAGap(bool beta)   // no race by levels sent, and the race against your best has a gap to say
        {
            var m = With(null, beta);
            m["reinc"]!["journeyRaces"]!["all"]!["now"] = new JsonObject { ["gap"] = 0.4, ["gapWay"] = "behind", ["curveLevel"] = 30.5 };
            return m;
        }
        var ways = new (int, int, int)[] { (10, 36, 4), (36, 50, 2) };
        var raced = LevelRaceTests.Rel("WAR/DRU/BRD", 10, 50, day: 9, hoursPerLevel: 0.2, ways: ways);
        var others = Enumerable.Range(0, 4).Select(i => LevelRaceTests.Rel($"A{i}/B/C", 1, 50, day: i, hoursPerLevel: 0.1 + 0.01 * i, ways: [(1, 36, 4), (36, 50, 2)])).ToList();
        var from10 = LevelRaceTests.Race(others.Append(raced).ToList(), 4);
        var shorts = Enumerable.Range(0, 5).Select(i => LevelRaceTests.Rel($"S{i}/B/C", 1, 10, hoursPerLevel: 0.05 + 0.01 * i, day: i)).Append(LevelRaceTests.Rel("WAR/CLR/ROG", 1, 10, hoursPerLevel: 0.08, day: 9) with { Climbers = [new ClimberSpan("WAR", false, 1, 10)] }).ToList();
        var shortRace = LevelRaceTests.Race(shorts, 5);
        var alone = LevelRaceTests.Race([LevelRaceTests.Rel("WAR/CLR/ROG", 1, 10)], 0);
        var opened = await PageRuns.AtOnce(
            h => h.Run("relevels", PageStep.Send(With(from10)), PageStep.Read("shown")),
            h => h.Run("relevels", PageStep.Send(With(shortRace)), PageStep.Read("shown")),
            h => h.Run("relevels", PageStep.Send(With(alone)), PageStep.Read("shown")),
            h => h.Run("relevels", PageStep.Send(With(from10, beta: false)), PageStep.Read("shown")),
            h => h.Run("relevels", PageStep.Send(WithAGap(true)), PageStep.Read("shown")),
            h => h.Run("relevels", PageStep.Send(WithAGap(false)), PageStep.Read("shown")));
        (From10, Short, None, Off) = (opened.Runs[0], opened.Runs[1], opened.Runs[2], opened.Runs[3]);
        (NoRaceRoutesOn, NoRaceRoutesOff) = (opened.Runs[4], opened.Runs[5]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class LevelRacePageTests(LevelRacePages pages) : IClassFixture<LevelRacePages>
{
    private static string Body(PageRun r) => r.At("shown").Text("relevelsBody");

    [Fact]
    public void ATenToFiftyIsTitledAndWordedFromTenWithATableOfRanges()
    {
        var t = Body(pages.From10);
        Assert.Contains("The race · WAR/DRU/BRD · 10→50", t);
        Assert.Contains("Raced from 10", t);
        Assert.Contains("Your best played this way: A0/B/C, from its 10", t);
        Assert.Contains("This relevel", t);
        Assert.Contains("Typical from", t);
        Assert.Contains("10–20", t);
        Assert.Contains("46–50", t);
        Assert.Contains("4 relevels", t);
        Assert.Contains("10→50", t);
        Assert.Contains("Every relevel counts for the levels it covered", t);
    }

    /// <summary>The card's sentence is the engine's verdict (design rule 33): "3.4 h behind your usual at 50", with the best's own dashed gap entry naming your best.</summary>
    [Fact]
    public void TheCardsSentenceSaysBehindYourUsualAndTheGapLineStaysYourBest()
    {
        var t = Body(pages.From10);
        Assert.Contains("3.4 h behind your usual at 50", t);   // 8.0 h played against the usual's 4.6 h: the race's own verdict, no other judging
        Assert.DoesNotContain("your best at 50 behind", t);
        Assert.Matches(@"(ahead of|behind) your best at \d+", t);   // the dashed gap line's own legend entry
        Assert.DoesNotContain("3.4 h behind your best", t);
    }

    [Fact]
    public void AShortRelevelIsNamedByItsClimberRacedInMinutesWithNoTable()
    {
        var t = Body(pages.Short);
        Assert.Contains("The race · WAR/CLR/ROG · WAR 1→10", t);
        Assert.Contains("min", t);
        Assert.DoesNotContain("Typical from", t);
        Assert.Contains("Typical 1→10 at D4: from 5 relevels.", t);
    }

    [Fact]
    public void WithNoOtherRelevelTheNothingYetWordsAreSaid()
    {
        var t = Body(pages.None);
        Assert.Contains("No other relevel of yours has played 1–10 yet. Each one counts for the levels it covers.", t);
        Assert.DoesNotContain("Your best played this way", t);
    }

    [Fact]
    public void OffTheBetaHistoryIsAsItWas()
    {
        var t = Body(pages.Off);
        Assert.DoesNotContain("Every relevel counts for the levels it covered", t);
        Assert.DoesNotContain("Raced from 10", t);
        Assert.Contains("Every relevel", t);   // the list below the race, which was always there
    }

    /// <summary>Done line "no 'behind your best' on History": with no race by levels sent, the gap against your best is for routes off only.</summary>
    [Fact]
    public void WithNoRaceByLevelsTheGapToYourBestIsSaidWithRoutesOffAndNotWithRoutesOn()
    {
        Assert.DoesNotMatch(@"(ahead of|behind) your best", Body(pages.NoRaceRoutesOn));
        Assert.Matches(@"(ahead of|behind) your best", Body(pages.NoRaceRoutesOff));
    }
}

/// <summary>Home's race by levels as the page draws it (docs/specs/relevel-race-by-levels.md): the engine's <c>reinc.levelRaceHome</c>, made as the tests of it make it, on the beta's Home.</summary>
public sealed class HomeLevelRacePages : IAsyncLifetime
{
    internal PageRun Going { get; private set; } = null!;
    internal PageRun NoBest { get; private set; } = null!;
    internal PageRun Plain { get; private set; } = null!;

    private static JsonNode Sent(LevelRace r) => JsonSerializer.SerializeToNode(r, PageJson.Options)!;

    public async Task InitializeAsync()
    {
        JsonObject page = null!;
        await RouteOneAnswerTests.WithTheReportsRelevel(async svc => page = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAndUseTests.BetaPageData(s, new RoutePrefs { Choice = RoutePrefs.Balanced }))));
        JsonObject With(LevelRace? r)
        {
            var m = (JsonObject)page.DeepClone();
            m["reinc"]!["levelRaceHome"] = r == null ? null : Sent(r);
            return m;
        }
        var raced = LevelRaceTests.Rel("SHD/SHM/BRD", 25, 38, done: false, hoursPerLevel: 0.15, day: 9);
        var all = Enumerable.Range(0, 3).Select(i => LevelRaceTests.Rel($"A{i}/B/C", 1, 50, hoursPerLevel: 0.1 + 0.01 * i, day: i)).Append(raced).ToList();
        var going = LevelRaceTests.Race(all, 3);
        var alone = LevelRaceTests.Race([raced], 0);
        var opened = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(With(going)), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(With(alone)), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(With(null)), PageStep.Read("shown")));
        (Going, NoBest, Plain) = (opened.Runs[0], opened.Runs[1], opened.Runs[2]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class HomeLevelRacePageTests(HomeLevelRacePages pages) : IClassFixture<HomeLevelRacePages>
{
    private static string Home(PageRun r) => System.Text.RegularExpressions.Regex.Replace(r.At("shown").Text("homeHero") + " " + r.At("shown").Text("homeMain"), @"\s+", " ");

    [Fact]
    public void ARelevelThatStartedAt25IsRacedFromItsFirstLevelAndHomeNamesTheBest()
    {
        var t = Home(pages.Going);
        Assert.Contains("The race from 25 to 50", t);
        Assert.Contains("31 min behind your usual at 38", t);   // the race's own verdict (1.9 h played, a usual of 1.4 h), not a number the test hands in
        Assert.Contains("from 25 to 38. Your usual at these levels and difficulties: 1.4 h.", t);
        Assert.Contains("Your best played this way: 1.3 h", t);   // 13 levels at 0.1 h
        Assert.Contains("(A0/B/C, its 25→38)", t);
        Assert.Contains("Your best played this way: A0/B/C, from its 25", t);
    }

    [Fact]
    public void WithNoRelevelPlayedTheSameWayTheSentenceEndsAfterTheUsualAndThereIsNoBest()
    {
        var t = Home(pages.NoBest);
        Assert.Contains("The race from 25 to 50", t);
        Assert.DoesNotContain("Your best played this way", t);
    }

    [Fact]
    public void WithoutTheEnginesRaceHomeIsAsItWas()
    {
        var t = Home(pages.Plain);
        Assert.Contains("The race to 50", t);
        Assert.DoesNotContain("The race from", t);
        Assert.Contains("played at the levels that have a usual", t);
    }
}
