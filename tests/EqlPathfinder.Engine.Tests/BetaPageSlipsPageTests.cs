using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Pages;

namespace EqlPathfinder.Engine.Tests;

/// <summary>docs/specs/beta-page-slips.md: the beta's pages read right. Home, Plan and the words the other pages pick, in the real page.</summary>
public sealed class BetaSlipPages : IAsyncLifetime
{
    internal PageRun Home { get; private set; } = null!;
    internal PageRun Plan { get; private set; } = null!;
    internal PageRun Camp { get; private set; } = null!;
    internal PageRun Fill { get; private set; } = null!;

    private static List<MemberState> Members(string race, int level)
    {
        var d = DateTime.Today;
        var m = new List<MemberState> { new(race, true, level, 0, true, d, "BER/PAL/ROG", d) };
        m.Add(new MemberState("Barbarian", true, 50, 3, true, d, null, d));
        m.AddRange(new[] { "BER", "PAL", "ROG" }.Select(c => new MemberState(c, false, level, 1, true, d, "BER/PAL/ROG", d)));
        m.AddRange("WAR CLR DRU SHM RNG ENC MAG NEC WIZ MNK SHD BST BRD".Split(' ').Select(c => new MemberState(c, false, 50, 1, true, d, null, d)));
        return m;
    }

    private static JsonObject Stretch(string noUsual, string levels, double judged) => new()
    {
        ["place"] = "Estate of Unrest",
        ["difficulty"] = 0,
        ["from"] = 18,
        ["to"] = 24,
        ["hours"] = 0.5,
        ["usualHours"] = 0.3,
        ["aheadMinutes"] = -3.0,
        ["way"] = "behind",
        ["shared"] = false,
        ["noUsual"] = JsonNode.Parse(noUsual),
        ["levels"] = JsonNode.Parse(levels),
        ["judgedHours"] = judged,
    };

    private static JsonNode BoardOf(List<MemberState> members) => System.Text.Json.JsonSerializer.SerializeToNode(
        BoardPage.Of(LevelingBoard.Of(new BoardInput(50, members, "BER/PAL/ROG", (_, _) => new LevelPace(0.2, PaceSource.Shared), new DateOnly(2026, 12, 1), 3.8, null, null, OnlyRaceNow: true, RaceNow: "High Elf")), null, 3.8, 14, true, t => BoardPage.GameOrder(t, "PAL/ROG/BER", [])), PageJson.Options)!;

    public async Task InitializeAsync()
    {
        JsonObject drawn = null!;
        await RouteOneAnswerTests.WithTheReportsRelevel(async svc =>
            drawn = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAndUseTests.BetaPageData(s, new RoutePrefs { Choice = RoutePrefs.Balanced }))));
        JsonObject Variant(JsonObject s, int difficulty)
        {
            var m = (JsonObject)drawn.DeepClone();
            m["reinc"]!["bandHome"]!["verdict"]!["stretches"] = new JsonArray(s);
            foreach (var l in m["reinc"]!["journeys"]!.AsArray().SelectMany(j => j!["route"]?.AsArray() ?? []).OfType<JsonObject>()) l["difficulty"] = difficulty;
            return m;
        }
        var part = Variant(Stretch("[18,19,20]", "[21,22,23]", 0.2), 4);
        var whole = Variant(Stretch("[]", "[18,19,20,21,22,23]", 0.5), 2);
        var none = Variant(Stretch("[18,19,20,21,22,23]", "[]", 0), 4);
        var unjudged = none["reinc"]!["bandHome"]!["verdict"]!["stretches"]![0]!.AsObject();
        unjudged["usualHours"] = null; unjudged["aheadMinutes"] = null; unjudged["way"] = null;
        var noBand = (JsonObject)whole.DeepClone();   // the strip without a verdict: Ask's route from here, dashed
        noBand["reinc"]!.AsObject()["bandHome"] = null;
        Home = (await PageRuns.AtOnce(h => h.Run("home", PageStep.Send(part), PageStep.Read("part"), PageStep.Send(whole), PageStep.Read("whole"), PageStep.Send(none), PageStep.Read("none"), PageStep.Send(noBand), PageStep.Read("no band")))).Runs[0];

        var plan = await RelevelWordsPages.LevelingPlan();
        plan["reinc"]!["levelingBoard"] = BoardOf(Members("High Elf", 44));
        plan["reinc"]!["homeNow"]!.AsObject()["now"] = JsonNode.Parse("""{"trio":"PAL/ROG/BER","trioKey":"BER/PAL/ROG","race":"High Elf","level":44,"number":14}""");
        plan["reinc"]!.AsObject()["currentTrio"] = "PAL/ROG/BER";
        var noRace = JsonNode.Parse(plan.ToJsonString())!.AsObject();
        noRace["reinc"]!["levelingBoard"] = BoardOf(Members("High Elf", 44).Where(x => !x.IsRace).ToList());
        Plan = (await PageRuns.AtOnce(h => h.Run("campaign", PageStep.Send(plan), PageStep.Read("race on now"), PageStep.Send(noRace), PageStep.Read("no race")))).Runs[0];

        var more = await PageMessage.FromFixture();
        more["reinc"]!["races"]!.AsArray()[0]!["rank"] = 1;
        Camp = (await PageRuns.AtOnce(h => h.Run("campaign", PageStep.Send(more), PageStep.Click("#campBody [data-camp=\"more\"]"), PageStep.Read("more"),
            PageStep.Click("#campBody [data-lock]"), PageStep.Read("unticked")))).Runs[0];

        JsonObject Leveling(int count)
        {
            var m = PageMessage.FromFixture().GetAwaiter().GetResult();
            var runs = m["reinc"]!["campaign"]!["runs"]!.AsArray();
            var r = runs[0]!.AsObject();
            r["state"] = "leveling"; r["level"] = 32; r["etaHours"] = 6.2; r["crawls"] = 9;
            r["capFill"] = JsonNode.Parse("""{"plan":"levelsOn","run":null,"cap":50,"expansion":"Kunark","day":"2026-12-08","bar":null,"barWords":null,"full":false,"estimated":false,"floor":false}""");
            runs[1]!.AsObject()["state"] = "next";
            m["reinc"]!["campaign"]!.AsObject()["capDeadline"] = JsonNode.Parse($$"""{"state":"count","expansion":"Kunark","day":"2026-12-08","oldCap":50,"newCap":55,"count":{{count}},"rate":2.0,"runHours":5.0,"levelingHours":3.0,"days":14,"lastRun":{{(count == 0 ? "null" : "1")}}}""");
            return m;
        }
        Fill = (await PageRuns.AtOnce(h => h.Run("campaign", PageStep.Send(Leveling(0)), PageStep.Read("none fit"), PageStep.Send(Leveling(2)), PageStep.Read("some fit")))).Runs[0];
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class BetaPageSlipsPageTests(BetaSlipPages pages) : IClassFixture<BetaSlipPages>
{
    private string Body(string at) => pages.Home.At(at).Text("homeMain") + pages.Home.At(at).Text("homeSide");
    private static string Flat(string s) => Regex.Replace(s, @"\s+", " ");
    private static string Web([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "EqlPathfinder.App", "web"));
    private static string Src(string rel) => File.ReadAllText(Path.Combine(Web(), rel));

    [Fact]
    public void ATrioIsWrittenInTheOrderTheGameWroteItAndTheRaceFollowsTheClasses()
    {
        var t = Flat(pages.Plan.At("race on now").Text("campBody"));
        Assert.Contains("PAL/ROG/BER", t);
        Assert.DoesNotContain("BER/PAL/ROG", t);
        Assert.Contains("PAL, ROG, BER 44→50 · High Elf 44→50", t);
        Assert.DoesNotContain("HIE, ", t);
        Assert.DoesNotContain("Barbarian", t);
    }

    [Fact]
    public void TheBoardKeepsTheRaceInAColumnOfItsOwnAndCountsClasses()
    {
        var t = Flat(pages.Plan.At("race on now").Text("campBody"));
        Assert.Matches(@"RACE\s+High Elf 44", t);
        Assert.DoesNotContain("Barbarian", t);
        Assert.Contains("3 of 16 classes below 50, 13 at 50 · High Elf 44", t);
    }

    [Fact]
    public void WithNoRaceKnownTheColumnSaysTypeWho() =>
        Assert.Matches(@"RACE\s+type /who", Flat(pages.Plan.At("no race").Text("campBody")));

    [Fact]
    public void TheBoardIsMadeFromTheRaceOnNowAndNeverAnOldOne()
    {
        var d = DateTime.Today;
        var all = new List<MemberState> { new("High Elf", true, 44, 0, true, d, null, d), new("Barbarian", true, 50, 3, true, d, null, d), new("PAL", false, 44, 1, true, d, null, d) };
        Assert.Equal(["High Elf", "PAL"], LevelingBoard.RaceNowOnly(all, "High Elf").Select(m => m.Member));
        Assert.Equal(["PAL"], LevelingBoard.RaceNowOnly(all, null).Select(m => m.Member));
    }

    [Fact]
    public void TheUnlockedRacesAskAndEveryRaceStartsTicked()
    {
        var t = Flat(pages.Camp.At("more").Text("campBody"));
        Assert.Contains("Which races have you unlocked?", t, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Pathfinder plans as if you have all 16. Untick any you haven't: it's planned last.", t);
        Assert.DoesNotContain("Races you haven't unlocked", t, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("· played", t);
        Assert.Contains("✓ ", t);
    }

    [Fact]
    public void AnUntickedRaceSaysNotUnlocked() =>
        Assert.Contains("· not unlocked", pages.Camp.At("unticked").Text("campBody"));

    [Fact]
    public void TheLevelingRunPromisesNoBarWhenNoRunFitsBeforeTheDay()
    {
        Assert.DoesNotContain("then fill 50's bar", pages.Fill.At("none fit").Text("campBand"));
        Assert.Contains("then fill 50's bar before 12-08", pages.Fill.At("some fit").Text("campBand"));
    }

    [Fact]
    public void APartlyJudgedPlaceRowShowsTheLevelsItJudges()
    {
        var t = Flat(Body("part"));
        Assert.Contains("judged at 21–24 · no usual at 18–21 yet", t);
        Assert.Contains("≈ 0.2", t);
    }

    [Fact]
    public void AFullyJudgedOrUnjudgedRowIsAsBefore()
    {
        var whole = Flat(Body("whole"));
        Assert.DoesNotContain("judged at", whole);
        Assert.Contains("0.5", whole);
        Assert.DoesNotContain("judged at", Flat(Body("none")));
        Assert.Contains("no usual", Body("none"));
    }

    [Fact]
    public void TheStripKeyNamesTheStripesOnlyWhenOneIsDrawn()
    {
        Assert.Contains("dashed = your route ahead · striped = D0 to D3", Flat(pages.Home.At("whole").Text("homeHero")));
        Assert.DoesNotContain("striped", pages.Home.At("part").Text("homeHero"));
    }

    [Fact]
    public void TheKeyWithoutAVerdictNamesTheStripesToo() =>
        Assert.Contains("dashed = Ask's route from here · striped = D0 to D3", Flat(pages.Home.At("no band").Text("homeHero")));

    [Fact]
    public void HistoryLegendNamesTheSameStripes() => Assert.DoesNotContain("D1 to D3", Src("js/race.js"));

    [Fact]
    public void TheFarmLineUnderYourBestPlaceSaysSinceThePatchWhenYourRowsAre()
    {
        var ask = Src("js/ask.js");
        Assert.DoesNotContain("older rates run lower", ask);
        Assert.Contains("const when = f.scope === \"patch\" ? \"Since the 11-10 patch\" : \"All time\"", ask);
    }

    [Fact]
    public void TheSourcesCardLetsALongValueWrap() =>
        Assert.DoesNotContain("x.length > 30", Src("js/ask.js"));   // the caller says whether a part wraps, not the length of escaped HTML

    [Fact]
    public void NoPlayerReadsReincAsAWord()
    {
        foreach (var f in new[] { "js/askroute.js", "js/home.js" })
            Assert.DoesNotMatch(@"next reinc token", Src(f).Replace("eincarnation token", "").ToLowerInvariant());
        Assert.Contains("Next reincarnation token", Src("js/askroute.js"));
    }

    [Fact]
    public void TheTourExplainsMajorEq() =>
        Assert.Contains("Each mote and fragment you loot counts as the Major motes it's worth, called Major-eq (a Greater is 2), and drops above Major are called out as they land.", Src("welcome.html"));
}
