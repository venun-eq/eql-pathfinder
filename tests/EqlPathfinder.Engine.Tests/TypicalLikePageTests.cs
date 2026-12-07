using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Pages;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// The pages that read the typical (docs/specs/typical-like-for-like.md, Readers): Home's sub-line, legend, kind labels, break label, reason line and too-little sentence, and History's
/// race card, "Against your usual then" and patch divider, each drawn from the engine's own <see cref="LevelRace"/> made as LevelUsualTests make it.
/// </summary>
public sealed class TypicalLikePages : IAsyncLifetime
{
    internal PageRun Mixed { get; private set; } = null!;
    internal PageRun Break { get; private set; } = null!;
    internal PageRun D2 { get; private set; } = null!;
    internal PageRun D3 { get; private set; } = null!;
    internal PageRun Few { get; private set; } = null!;
    internal PageRun Prepatch { get; private set; } = null!;
    internal PageRun HistoryBreak { get; private set; } = null!;
    internal PageRun Rows { get; private set; } = null!;
    internal PageRun LateBreak { get; private set; } = null!;

    private static JsonNode Sent(LevelRace r) => JsonSerializer.SerializeToNode(r, PageJson.Options)!;

    private static List<TrioRelevel> Others(int n, int diff, double hpl = 0.1, params (int From, int To, int Diff)[] ways) =>
        Enumerable.Range(0, n).Select(i => LevelRaceTests.Rel($"T{i}/X/Y", 1, 50, diff, hpl, day: 1 + i, ways: ways)).ToList();

    internal static LevelRace Race(IEnumerable<TrioRelevel> others, TrioRelevel raced) => LevelRaceTests.Race([.. others, raced], others.Count());

    private static TrioRelevel Killing(TrioRelevel r, Func<JourneyLeg, double> perMinute) => r with { Legs = r.Legs.Select(l => l with { Kills = (int)Math.Round(l.ActiveMinutes * perMinute(l)) }).ToList() };

    /// <summary>D4 1-25 (2.4 h a level run of 0.1 h, the D0-D2 relevels' 1.6 h there) then D0 to 41; kills 13% slower at 20-25 and 14% faster from 25.</summary>
    internal static LevelRace MixedRace()
    {
        var d4 = Others(3, 4, 0.1);
        var fast = Enumerable.Range(0, 3).Select(i => LevelRaceTests.Rel($"F{i}/X/Y", 1, 50, 0, 1.6 / 24, day: 5 + i)).ToList();
        var others = d4.Concat(fast).Select(o => Killing(o, _ => 2.0));
        var raced = Killing(LevelRaceTests.Rel("PAL/MNK/SHM", 1, 41, hoursPerLevel: 0.1, done: false, day: 20, ways: [(1, 20, 4), (20, 25, 4), (25, 41, 0)]), l => l.LevelFrom switch { 20 => 1.74, 25 => 2.28, _ => 2.0 });
        return Race(others, raced);
    }

    /// <summary>D4 1-12, D3 12-25 (nobody played it), D0 25-44.</summary>
    internal static LevelRace BreakRace()
    {
        var others = Others(3, 4, 0.1, (1, 25, 4), (25, 50, 0));
        var raced = LevelRaceTests.Rel("PAL/MNK/SHM", 1, 44, hoursPerLevel: 0.12, done: false, day: 20, ways: [(1, 12, 4), (12, 25, 3), (25, 44, 0)]);
        return Race(others, raced);
    }

    /// <summary>D4 1-30, D3 30-44 (nobody played it) at about 7.5 h: the break is at the right edge, so its label has too little room beside the bracket.</summary>
    internal static LevelRace LateBreakRace()
    {
        var others = Others(3, 4, 0.15, (1, 30, 4), (30, 50, 0));
        return Race(others, LevelRaceTests.Rel("PAL/MNK/SHM", 1, 44, hoursPerLevel: 0.17, done: false, day: 20, ways: [(1, 30, 4), (30, 44, 3)]));
    }

    internal static LevelRace AllD3Race() => Race(Others(4, 4), LevelRaceTests.Rel("PAL/MNK/SHM", 1, 30, 3, 0.12, done: false, day: 20));

    public async Task InitializeAsync()
    {
        JsonObject page = null!;
        await RouteOneAnswerTests.WithTheReportsRelevel(async svc => page = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAndUseTests.BetaPageData(s, new RoutePrefs { Choice = RoutePrefs.Balanced }))));
        JsonObject Home(LevelRace r)
        {
            var m = (JsonObject)page.DeepClone();
            m["reinc"]!["levelRaceHome"] = Sent(r);
            return m;
        }
        JsonObject History(LevelRace r)
        {
            var m = (JsonObject)page.DeepClone();
            m["reinc"]!["levelRace"] = Sent(r);
            m["settings"]!["routes"] = true;
            return m;
        }
        var few = Race(Others(2, 4, 0.1, (1, 25, 4), (25, 50, 0)), LevelRaceTests.Rel("PAL/MNK/SHM", 1, 30, hoursPerLevel: 0.12, done: false, day: 20, ways: [(1, 25, 4), (25, 30, 0)]));
        var prepatch = Race(Enumerable.Range(0, 4).Select(i => LevelRaceTests.Rel($"P{i}/X/Y", 1, 50, 4, 0.1, day: -30 + i)).ToList(), LevelRaceTests.Rel("PAL/MNK/SHM", 1, 30, hoursPerLevel: 0.12, done: false, day: 20));
        var allD3 = AllD3Race();
        // D0 to 30, then the first D2 stretch ever: the D0-D2 relevels are one kind, so the line is solid there
        var d2 = Race([.. new[] { 0.1, 0.11, 0.12 }.Select((h, i) => LevelRaceTests.Rel($"T{i}/X/Y", 1, 50, 0, h, day: 1 + i))], LevelRaceTests.Rel("PAL/MNK/SHM", 1, 40, hoursPerLevel: 0.08, done: false, day: 20, ways: [(1, 30, 0), (30, 40, 2)]));
        var rows = await HistoryRows();
        var opened = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(Home(MixedRace())), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(Home(BreakRace())), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(Home(allD3)), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(Home(d2)), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(Home(few)), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(Home(prepatch)), PageStep.Read("shown")),
            h => h.Run("relevels", PageStep.Send(History(BreakRace())), PageStep.Read("shown")),
            h => h.Run("relevels", PageStep.Send(rows), PageStep.Click("[data-rel=sort][data-v=new]"), PageStep.Read("rows")),
            h => h.Run("home", PageStep.Send(Home(LateBreakRace())), PageStep.Read("shown")));
        (Mixed, Break, D3, D2, Few, Prepatch, HistoryBreak, Rows) = (opened.Runs[0], opened.Runs[1], opened.Runs[2], opened.Runs[3], opened.Runs[4], opened.Runs[5], opened.Runs[6], opened.Runs[7]);
        LateBreak = opened.Runs[8];
    }

    /// <summary>History's rotation with each row's "then" answer set: the oldest from before the patch (its divider), the newest after it.</summary>
    private static async Task<JsonObject> HistoryRows()
    {
        var m = await HomeGoalPages.Leveling("motes", "D4");
        var history = JsonNode.Parse(JsonSerializer.Serialize(ClassHistoryPageTests.Judged(ClassHistoryPageTests.Rotation(), "CLR/ENC/MNK", 2.0), PageJson.Options))!.AsObject();
        var rows = history["rows"]!.AsArray().OfType<JsonObject>().ToList();
        foreach (var r in rows) { r["thenWay"] = "behind"; r["thenMinutes"] = -12.0; r["beforePatch"] = false; }
        rows.OrderBy(r => (DateTime)r["first"]!).First()["beforePatch"] = true;   // the engine sets it (ClassHistoryPageTests); the page draws the divider above the first one it meets
        m["reinc"]!["classHistory"] = history;
        return m;
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class TypicalLikePageTests(TypicalLikePages pages) : IClassFixture<TypicalLikePages>
{
    private static string Home(PageRun r) => Regex.Replace(r.At("shown").Text("homeHero") + " " + r.At("shown").Text("homeMain"), @"\s+", " ");

    /// <summary>The sub-line names the stretches at their exact difficulties; the legend names no difficulty; each kind is labelled on the chart; the verdict is the race's.</summary>
    [Fact]
    public void HomeNamesTheStretchesInTheSubLineAndTheKindsOnTheLineButNoDifficultyInTheLegend()
    {
        var t = Home(pages.Mixed);
        var race = TypicalLikePages.MixedRace();
        Assert.Contains("D4 1–25 · D0 25–41 so far", t);
        var legend = t[t.IndexOf("You · dashed = projected", StringComparison.Ordinal)..t.IndexOf("your usual at 41", StringComparison.Ordinal)];
        Assert.Contains("Your usual at the same difficulties", legend);
        Assert.DoesNotMatch(@"D[0-4]", legend);   // the legend names no difficulty
        // the chart's own labels (the engine's kind marks), not the reason line's "(D0–D2)"
        var chart = Regex.Replace(pages.Mixed.At("shown").Text("raceChart"), @"\s+", " ");
        Assert.Matches(@"D4.*D0–D2", chart);
        Assert.DoesNotMatch(@"D4.*D0–D2.*D0–D2", chart);
        Assert.Contains($"{(int)Math.Round(Math.Abs(race.Verdict!.AheadMinutes))} min behind your usual at 41", t);
        Assert.Contains("Your usual: the middle of your last 10 relevels since the 11-10 patch", t);
    }

    /// <summary>The reason line: kill speed in words, the D4 stretch's hours beside the fast relevels', in the one line under the chart.</summary>
    [Fact]
    public void HomeSaysTheReasonKillSpeedThenTheD4StretchBesideTheFastRelevels()
    {
        var race = TypicalLikePages.MixedRace();
        var d = Assert.Single(race.Reasons!.Difficulty);
        var t = Home(pages.Mixed);
        Assert.Contains($"D4 at 1–25 took {d.Hours:0.0} h; your fast relevels (D0–D2) take {d.FastHours:0.0} h there.", t);
        Assert.Contains("Behind at 20–25: kills 13% slower than your usual there.", t);
        Assert.Contains("Ahead at 25–41: kills 14% faster than your usual there.", t);
    }

    /// <summary>A break late on the chart, with no room right of its bracket, still says which levels and why, left of the bracket.</summary>
    [Fact]
    public void ALateBreakStillSaysWhyOnTheChart()
    {
        var race = TypicalLikePages.LateBreakRace();
        Assert.Equal((30, 44), (Assert.Single(race.ChartBreaks).From, race.ChartBreaks[0].To));
        Assert.Contains("No usual at 30–44", Regex.Replace(pages.LateBreak.At("shown").Text("raceChart"), @"\s+", " "));
    }

    [Fact]
    public void ABreakSaysWhichLevelsItLeftOutInTheVerdictAndWhyOnTheChart()
    {
        var t = Home(pages.Break);
        Assert.Contains("· 12–25 not counted", t);
        Assert.Contains("No usual at 12–25: none of your relevels played D3 there", t);
        Assert.Contains("D3 12–25", t);
    }

    [Fact]
    public void AllD3WithNoD3RelevelsHasNoVerdictAndSaysWhenTheUsualStarts()
    {
        var t = Home(pages.D3);
        Assert.DoesNotMatch(@"(ahead of|behind) your usual", t);
        Assert.Contains("Your usual starts once 3 of your relevels since the 11-10 patch have played these levels the same way.", t);
    }

    [Fact]
    public void UnderThreeSaysHowManyYouHaveAndAPrePatchHistorySaysNoneYet()
    {
        var few = Home(pages.Few);
        Assert.Contains("Your usual starts once 3 of your relevels since the 11-10 patch have played these levels the same way (you have 2).", few);
        Assert.DoesNotMatch(@"(ahead of|behind) your usual", few);
        Assert.DoesNotContain("Kills ", few.Replace("KILL SPEED", ""));
        Assert.Contains("No relevel since the 11-10 patch has played these levels yet.", Home(pages.Prepatch));
        // the sentence under the chart says it, so no bracket and label repeat it (3 or more relevels that never played D3 do break the line)
        Assert.DoesNotMatch(@"No usual at \d", few);
        Assert.DoesNotMatch(@"No usual at \d", Home(pages.Prepatch));
        Assert.Contains("No usual at 1–30: none of your relevels played D3 there", Home(pages.D3));
        // D3 with no fast relevels: the grey fact says the D4 hours alone
        var d = Assert.Single(TypicalLikePages.AllD3Race().Reasons!.Difficulty);
        Assert.Contains($"D3 at 1–30 took {d.Hours:0.0} h; your D4 relevels take {d.D4Hours:0.0} h there.", Home(pages.D3));
    }

    /// <summary>The first D2 stretch ever: D0, D1 and D2 are one kind, so the fast relevels give it a usual and nothing breaks.</summary>
    [Fact]
    public void AFirstEverD2StretchHasAUsualFromTheFastRelevels()
    {
        var t = Home(pages.D2);
        Assert.Contains("D0–D2 1–40 so far", t[t.IndexOf("The race", StringComparison.Ordinal)..][..200]);
        Assert.DoesNotMatch(@"No usual at \d", t);
        Assert.DoesNotContain("not counted", t);
        Assert.Matches(@"(ahead of|behind) your usual at 40|Even with your usual", t);
    }

    /// <summary>History's race card says the same break and the same verdict as Home's, in the words of the one engine answer.</summary>
    [Fact]
    public void HistoryRaceCardSaysTheBreakAndTheVerdictHomeSays()
    {
        var t = pages.HistoryBreak.At("shown").Text("relevelsBody");
        Assert.Contains("· 12–25 not counted", t);
        Assert.Contains("No usual at 12–25: none of your relevels played D3 there", t);
    }

    [Fact]
    public void HistoryRowsSayHowTheyWentAgainstYourUsualThenAndTheDividerSaysWhichRacedBefore()
    {
        var t = pages.Rows.Text("relRows");
        Assert.Contains("Against your usual then: 12 min behind", t);
        Assert.Single(Regex.Matches(t, "Before the 11-10 patch: each relevel below raced the relevels before it"));
    }
}
