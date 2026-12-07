using System.Text.Json;
using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Pages;
using static EqlPathfinder.Engine.Tests.ClassHistoryPageTests;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// History → Relevels' rows on the beta (docs/specs/relevel-history.md): the page draws what the engine's <c>reinc.classHistory</c> says, read as a player reads it.
/// The fixtures are the engine's own scenarios through the real log lines (ClassHistoryPageTests), sent as the window would on top of a leveling player.
/// </summary>
public sealed class RelevelHistoryPages : IAsyncLifetime
{
    internal PageRun Rotation { get; private set; } = null!;
    internal PageRun Opened { get; private set; } = null!;
    internal PageRun Fastest { get; private set; } = null!;
    internal PageRun Helping { get; private set; } = null!;
    internal PageRun OffBeta { get; private set; } = null!;
    internal PageRun Like { get; private set; } = null!;

    private static async Task<JsonObject> Beta(HistoryPage page, Action<JsonObject>? edit = null) => Beta(await HomeGoalPages.Leveling("motes", "D4"), page, edit);

    private static JsonObject Beta(JsonObject m, HistoryPage page, Action<JsonObject>? edit = null)
    {
        var history = JsonNode.Parse(JsonSerializer.Serialize(page, PageJson.Options))!.AsObject();
        edit?.Invoke(history);
        m["reinc"]!["classHistory"] = history;
        return m;
    }

    private static string Barbarian(HistoryPage p) => p.Rows.Single(r => r.Race == "Barbarian").Key;

    public async Task InitializeAsync()
    {
        var rotation = Judged(ClassHistoryPageTests.Rotation(), "CLR/ENC/MNK", 2.0);
        var bar = Barbarian(rotation);
        void shortFirst(JsonObject h) => h["rows"]!.AsArray().OfType<JsonObject>().Single(r => r["key"]!.GetValue<string>() == bar)["lines"]![0]!["tooShort"] = true;
        var plain = await HomeGoalPages.Leveling("motes", "D4");
        var like = await HomeGoalPages.Leveling("motes", "D4");
        like["reinc"]!["paces"] = new JsonObject
        {
            ["paces"] = new JsonArray(
                new JsonObject { ["trio"] = "WAR/DRU/BRD", ["name"] = "WAR/DRU/BRD · HUM and BRD 1→25", ["trioKey"] = "k1", ["pace"] = 1.1, ["kind"] = "solo", ["sharedHours"] = 3.0, ["groupedShare"] = 0, ["deaths"] = 0, ["done"] = true, ["activeHours"] = 7.6, ["rank"] = 1, ["number"] = 3, ["level"] = 50, ["now"] = false },
                new JsonObject { ["trio"] = "CLR/ENC/MNK", ["name"] = "CLR/ENC/MNK · DWF, CLR 1→25", ["trioKey"] = "k2", ["pace"] = 0.9, ["kind"] = "solo", ["sharedHours"] = 1.0, ["groupedShare"] = 0, ["deaths"] = 0, ["done"] = false, ["activeHours"] = 3.2, ["rank"] = 1, ["number"] = 4, ["level"] = 25, ["now"] = false },
                new JsonObject { ["trio"] = "SHD/SHM/BRD", ["name"] = "SHD/SHM/BRD · SHM 1→7", ["trioKey"] = "k3", ["pace"] = null, ["kind"] = "solo", ["sharedHours"] = 0, ["groupedShare"] = 0, ["deaths"] = 0, ["done"] = false, ["activeHours"] = 1.0, ["rank"] = 1, ["number"] = 5, ["level"] = 7, ["now"] = true }),
            ["detours"] = new JsonArray(new JsonObject { ["name"] = "Castle of Mistmoore at 3–9", ["hours"] = 0.5, ["source"] = "WAR/DRU/BRD, relevel 3: 1.2 Lv/h there, against 2.0 usual for those levels", ["line"] = "CLR/ENC/MNK · DWF, CLR 1→25: 1.2 levels/h there, against 2.0 usual for those levels" }),
        };
        Beta(like, rotation);
        var (inRotation, inShort, inFast, inHelping) = (await Beta(rotation), await Beta(rotation, shortFirst), await Beta(rotation), await Beta(Judged(UsersExample(), "SHD/SHM/BRD", 7.4)));
        var opened = await PageRuns.AtOnce(
            h => h.Run("relevels", PageStep.Send(inRotation), PageStep.Click("[data-rel=sort][data-v=new]"), PageStep.Read("rows")),
            h => h.Run("relevels", PageStep.Send(inShort), PageStep.Click($"[data-relrow='{bar}']"), PageStep.Read("opened"),
                PageStep.Click("tr[data-trio='0']"), PageStep.Read("too short"), PageStep.Click("tr[data-trio='1']"), PageStep.Read("past")),
            h => h.Run("relevels", PageStep.Send(inFast), PageStep.Click("[data-rel=sort][data-v=fast]"), PageStep.Read("fastest")),
            h => h.Run("relevels", PageStep.Send(inHelping), PageStep.Read("helping")),
            h => h.Run("relevels", PageStep.Send(plain), PageStep.Read("off")),
            h => h.Run("relevels", PageStep.Send(like), PageStep.Read("like")));
        (Rotation, Opened, Fastest, Helping, OffBeta, Like) = (opened.Runs[0], opened.Runs[1], opened.Runs[2], opened.Runs[3], opened.Runs[4], opened.Runs[5]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class RelevelHistoryPageTests(RelevelHistoryPages pages) : IClassFixture<RelevelHistoryPages>
{
    [Fact]
    public void NewestIsARowForEachGroupOfClassesWithTheReincarnationsBetweenAndNoRelevelNumber()
    {
        var rows = pages.Rotation.Text("relRows");
        Assert.Contains("A row per group", pages.Rotation.Text("relevelsBody"));
        Assert.Contains("DWF, CLR, ENC, MNK · 1→5", rows);
        Assert.Contains("BAR, BRD, DRU, WAR · 1→50", rows);
        Assert.Contains("Dwarf · Nov 25 · now, level 5 · 1 trio", rows);
        Assert.Contains("Barbarian · Nov 19 · 4 trios", rows);
        Assert.Matches(@"◆\s+Reincarnated\s+Dwarf, CLR, ENC, MNK to 1 · Nov 25", rows);   // the diamond and the word are flex items, so a line break reads between them
        Assert.Matches(@"◆\s+Reincarnated\s+Barbarian", rows);
        Assert.DoesNotMatch(@"relevel \d", rows);
        Assert.True(rows.IndexOf("DWF, CLR", StringComparison.Ordinal) < rows.IndexOf("BAR, BRD", StringComparison.Ordinal));   // newest first
        Assert.Matches(@"each\s*2\.5 h", rows);
        Assert.Contains("+≈2.0", rows);   // Home's hours to go, on the trio on now only
        Assert.Contains("104%", rows);   // the row's kill speed
    }

    [Fact]
    public void ARowTellsEachPartInOrderWhole()
    {
        var rows = pages.Rotation.Text("relRows");
        Assert.Contains("Apart 1→10: BAR, WAR on WAR/CLR/ROG, DRU on ENC/DRU/MNK, BRD on SHD/WIZ/BRD", rows);
        Assert.Contains("together 10→50 on WAR/DRU/BRD", rows);
        Assert.Contains("together from 10 on WAR/DRU/BRD", rows);
        Assert.DoesNotContain("…", rows);   // the words wrap, they are never cut
    }

    [Fact]
    public void WhereMembersWaitedItIsOneSentenceWithItsMarkOnTheLane()
    {
        var rows = pages.Helping.Text("relRows");
        Assert.Contains("HUM and BRD helped at 25 while SHM leveled 10→25 (not in their hours)", rows);
        Assert.Contains("HUM helped at 25 while SHM leveled 1→10 (not in their hours)", rows);
        Assert.Contains("HUM, BRD, SHM · 1→38", rows);
        Assert.Contains("+≈7.4", rows);
        Assert.Contains("It earned nothing then: XP goes to the lowest in the group first.", pages.Helping.Hover("relRows"));
    }

    [Fact]
    public void FastestListsTheRowOnNowThenTheOnesAtTheCap()
    {
        var rows = pages.Fastest.Text("relRows");
        Assert.True(rows.IndexOf("DWF, CLR", StringComparison.Ordinal) < rows.IndexOf("★ BAR, BRD", StringComparison.Ordinal));
        Assert.DoesNotContain("◆", rows);   // no event lines outside Newest
    }

    [Fact]
    public void AnOpenedRowListsItsTriosAndRacesTheLatestOne()
    {
        var panel = pages.Opened.At("opened").Text("relPanel");
        foreach (var head in new[] { "Trio", "Leveled", "Levels", "Active", "Levels/h", "Against your usual", "XP to level" }) Assert.Contains(head, panel);
        foreach (var trio in new[] { "WAR/CLR/ROG", "ENC/DRU/MNK", "SHD/WIZ/BRD", "WAR/DRU/BRD" }) Assert.Contains(trio, panel);
        Assert.Contains("all four", panel);
        Assert.Contains("In your plan →", panel);
        Assert.Contains("Each trio is raced on its own, from the level it started. Click one to race it.", panel);
        Assert.Contains("WAR/DRU/BRD's race from 10 to 50, at your", panel);
        Assert.Matches(@"(\d+ min|\d+\.\d h) ahead of your usual", panel);   // the verdict has its number
    }

    [Fact]
    public void ClickingAPastTrioRacesItAndOneTooShortDoesNothing()
    {
        var tooShort = pages.Opened.At("too short").Text("relPanel");
        Assert.Contains("WAR/DRU/BRD's race from 10 to 50", tooShort);   // the click on the line too short to race left the race as it was
        Assert.Contains("too short to race", tooShort);
        var past = pages.Opened.At("past").Text("relPanel");
        Assert.Contains("ENC/DRU/MNK's race from 1 to 10", past);
    }

    [Fact]
    public void TheVerdictAndTheHoursUnderItAreOneAnswerForEachTrio()
    {
        // The opened trio (WAR/DRU/BRD) and a past one clicked: the minutes ahead are the gap between the two hours shown (to the rounding of 0.1 h each).
        foreach (var panel in new[] { pages.Opened.At("opened").Text("relPanel"), pages.Opened.At("past").Text("relPanel") })
        {
            var ahead = System.Text.RegularExpressions.Regex.Match(panel, @"(\d+(?:\.\d)?) (min|h) ahead of your usual");
            var hours = System.Text.RegularExpressions.Regex.Match(panel, @"(\d+\.\d) h from \d+ to \d+\. Your usual at these levels and difficulties: (\d+\.\d) h");
            Assert.True(ahead.Success && hours.Success, panel);
            double gap = (double.Parse(hours.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture) - double.Parse(hours.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)) * 60;
            double said = double.Parse(ahead.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) * (ahead.Groups[2].Value == "h" ? 60 : 1);
            Assert.InRange(said, gap - 6.1, gap + 6.1);
        }
    }

    [Fact]
    public void ThePanelsLikeForLikeAndHoursWentNameTheTrioNotARelevelNumber()
    {
        var text = pages.Like.Text("relevelsBody");
        Assert.Contains("WAR/DRU/BRD · HUM and BRD 1→25", text);
        Assert.DoesNotMatch(@"relevel \d", text);
        Assert.DoesNotContain("Lv/h", text);
        Assert.Contains("CLR/ENC/MNK · DWF, CLR 1→25: 1.2 levels/h there", text);
    }

    [Fact]
    public void OffTheBetaHistoryIsToday()
    {
        var text = pages.OffBeta.Text("relevelsBody");
        Assert.DoesNotContain("A row per group", text);
        Assert.Contains("★ SHD/ROG/BER", text);
    }

    [Fact]
    public void LikeForLikeSaysLevelingNowForTheTrioOnAndHoursToTheLevelForOneSetDown()
    {
        var text = pages.Like.Text("relevelsBody");
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(text, "leveling now"));
        Assert.Contains("7.6 h to 50", text);
        Assert.Contains("3.2 h to 25", text);
        Assert.DoesNotContain("stopped", text);
    }

    /// <summary>Visits (beta): a relevel's header is the trio's line `trio · who span · race`, and a reincarnation a line of its own where it happened, Start's order only.</summary>
    [Fact]
    public async Task VisitsHeaderIsTheTriosLineAndAReincarnationIsALineOfItsOwn()
    {
        var m = await HomeGoalPages.Leveling("motes", "D4");
        var reinc = m["reinc"]!.AsObject();
        var journeys = reinc["journeys"]!.AsArray().OfType<JsonObject>().OrderBy(j => j["start"]!.GetValue<DateTime>()).ToList();
        const int k = 0;
        var st = reinc["stretches"]![0]!.AsObject();
        st["relevel"] = k; st["kind"] = "relevel"; st["title"] = "Relevel 21 · RNG/DRU/BRD";
        var j = journeys[k];
        reinc["classHistory"] = new JsonObject
        {
            ["rows"] = new JsonArray(new JsonObject
            {
                ["key"] = "k",
                ["strip"] = new JsonArray(),
                ["lines"] = new JsonArray(new JsonObject
                {
                    ["trioKey"] = j["trioKey"]!.GetValue<string>(),
                    ["start"] = j["start"]!.DeepClone(),
                    ["end"] = j["end"]!.DeepClone(),
                    ["header"] = "SHD/SHM/BRD · SHM 10→38, HUM and BRD 25→38 · Human",
                })
            }),
            ["fastest"] = new JsonArray(),
            ["newest"] = new JsonArray(new JsonObject { ["event"] = new JsonObject { ["at"] = j["reincarnated"]!.DeepClone(), ["race"] = "Human", ["classes"] = "BRD, SHM, ROG" } }),
        };
        var run = (await PageRuns.AtOnce(h => h.Run("crawls", PageStep.Send(m), PageStep.Read("beta")))).Runs[0];
        var table = run.At("beta").Text("crawlTable");
        Assert.Contains("SHD/SHM/BRD · SHM 10→38, HUM and BRD 25→38 · Human", table);
        Assert.Matches(@"◆\s+Reincarnated\s+Human, BRD, SHM, ROG to 1", table);
    }
}
