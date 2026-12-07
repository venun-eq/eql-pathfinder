using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Plan's two parts and Home's words on the beta (docs/specs/relevel-words.md, part 1): the real pages in headless Edge, fed what the engine sends
/// (<c>reinc.relevelWords</c>, a leveling run's <c>members</c>), read as a player reads them.
/// </summary>
public sealed class RelevelWordsPages : IAsyncLifetime
{
    internal PageRun Plan { get; private set; } = null!;
    internal PageRun Home { get; private set; } = null!;

    /// <summary>The plan with 12 reincarnations at the cap, the 13th leveling (HUM, BRD, SHM at 38 and ROG at 1) and the 14th next, on the beta.</summary>
    internal static async Task<JsonObject> LevelingPlan(bool beta = true)
    {
        var m = await PageMessage.FromFixture();
        m["settings"]!["beta"] = beta; m["settings"]!["routes"] = beta;
        var c = m["reinc"]!["campaign"]!.AsObject();
        var runs = c["runs"]!.AsArray();
        for (int i = 0; i < 12; i++) runs[i]!["state"] = "done";
        var lev = runs[12]!.AsObject();
        lev["state"] = "leveling"; lev["level"] = 38; lev["etaHours"] = 7.4; lev["crawls"] = 5;
        lev["members"] = JsonNode.Parse("""[{"member":"HUM","level":38},{"member":"BRD","level":38},{"member":"SHM","level":38},{"member":"ROG","level":1}]""");
        runs[13]!["state"] = "next"; runs[13]!["xpUnsure"] = true;   // the engine says this row's penalty follows a class the log can't pin
        c["done"] = 13; c["leveling"] = 1; c["left"] = runs.Count - 13;
        m["reinc"]!["relevelWords"] = Words(plan: """{"made":13,"of":48,"state":"going"}""");
        m["reinc"]!["levelingBoard"] = JsonNode.Parse(Board);
        return m;
    }

    /// <summary>What the engine sends for Plan → Leveling (<c>reinc.levelingBoard</c>): HUM, BRD, SHM at 38 and ROG at 1 on two trios, SHD at 50; the trio on now is row 1.</summary>
    internal const string Board = """
        {"cap":50,"kunarkDay":"2026-12-08","columns":[
          {"label":"1–9","from":1,"to":9,"atCap":false,"slim":false,"tiles":[{"code":"ROG","isRace":false,"level":1,"atCap":false,"fullBar":false,"trio":"PAL/CLR/ROG","number":2,"now":false,"noTrio":false}]},
          {"label":"10–19","from":10,"to":19,"atCap":false,"slim":true,"tiles":[]},
          {"label":"20–29","from":20,"to":29,"atCap":false,"slim":true,"tiles":[]},
          {"label":"30–39","from":30,"to":39,"atCap":false,"slim":false,"tiles":[
            {"code":"BRD","isRace":false,"level":38,"atCap":false,"fullBar":false,"trio":"SHD/SHM/BRD","number":1,"now":true,"noTrio":false},
            {"code":"SHM","isRace":false,"level":38,"atCap":false,"fullBar":false,"trio":"SHD/SHM/BRD","number":1,"now":true,"noTrio":false},
            {"code":"HUM","isRace":true,"level":38,"atCap":false,"fullBar":false,"trio":"SHD/SHM/BRD","number":1,"now":true,"noTrio":false}]},
          {"label":"40–49","from":40,"to":49,"atCap":false,"slim":true,"tiles":[]},
          {"label":"At 50","from":50,"to":50,"atCap":true,"slim":false,"tiles":[{"code":"SHD","isRace":false,"level":50,"atCap":true,"fullBar":false,"trio":null,"number":null,"now":false,"noTrio":false}]}],
         "rows":[
          {"number":1,"trio":"SHD/SHM/BRD","stretches":[{"who":["BRD","HUM","SHM"],"from":38,"to":50}],"helpers":["SHD"],"from":38,"to":50,"hours":7.4,"sources":["you"],"date":"2026-12-03","now":true},
          {"number":2,"trio":"PAL/CLR/ROG","stretches":[{"who":["ROG"],"from":1,"to":50}],"helpers":["PAL","CLR"],"from":1,"to":50,"hours":null,"sources":[],"date":null,"now":false}],
         "nowNumber":1,"note":"None","classesBelow":4,"classesAtCap":1,"raceBelow":true,"classLevels":85,"raceLevels":12,"hours":null,"sources":["you"],"backAt":null,"beforeKunark":null,
         "hoursPerDay":3.8,"then":14,"made":true}
        """;

    private static readonly DateTime Reinc = new(2026, 11, 25, 12, 0, 0);

    private static List<MemberState> Fresh() =>
        [new("High Elf", true, 1, 0, true, null, null, null), new("BER", false, 1, 1, true, Reinc, null, null), new("PAL", false, 1, 1, true, Reinc, null, null), new("ROG", false, 1, 1, true, Reinc, null, null)];

    private static List<MemberState> Classes(int level, string trio) =>
        [.. trio.Split('/').Select(c => new MemberState(c, false, level, 1, true, null, trio, Reinc)), new("High Elf", true, level, 0, true, null, trio, Reinc)];

    /// <summary>The leveling plan with the board the engine itself makes from these members (so the words are proven on what it sends).</summary>
    private static async Task<JsonObject> BoardMessage(int made, int cap, List<MemberState> members, string? now, PaceAt? pace, IReadOnlySet<string>? full = null)
    {
        var m = await LevelingPlan();
        m["reinc"]!["relevelWords"] = Words(plan: $$"""{"made":{{made}},"of":48,"state":"{{(made > 0 ? "going" : "none")}}"}""", trios: "[]");
        if (cap > 50) m["reinc"]!["levelCap"] = cap;
        var board = LevelingBoard.Of(new BoardInput(cap, members, now, pace, new DateOnly(2026, 12, 1), made > 0 && pace != null ? 3.8 : null, null, full));
        m["reinc"]!["levelingBoard"] = System.Text.Json.JsonSerializer.SerializeToNode(BoardPage.Of(board, null, made > 0 && pace != null ? 3.8 : null, made > 0 ? 14 : 0, made > 0), PageJson.Options);
        return m;
    }

    internal static JsonNode Words(string plan = """{"made":13,"of":48,"state":"going"}""", string now = "null", string below = "[]", string ask = "null", bool approx = false,
        string trios = """[{"trio":"SHD/SHM/BRD","climbers":"HUM, BRD, SHM","from":38,"to":38,"now":true}]""", string? nextUnsure = null, int? nextAltRank = null, bool trioKnown = true) =>
        JsonNode.Parse($$"""{"plan":{{plan}},"now":{{now}},"below":{{below}},"ask":{{ask}},"approx":{{(approx ? "true" : "false")}},"trios":{{trios}},"nextUnsure":{{(nextUnsure == null ? "null" : $"\"{nextUnsure}\"")}},"nextAltRank":{{(nextAltRank?.ToString() ?? "null")}},"trioKnown":{{(trioKnown ? "true" : "false")}}}""")!;

    internal const string NowSham = """{"trio":"SHD/SHM/BRD","name":"HUM, BRD, SHM","helping":"BRD 25 helps: it levels again once SHM reaches 25."}""";
    internal const string Parked = """[{"class":"MNK","level":31,"lastTrio":"CLR/ENC/MNK","lastEarned":"2026-11-28T20:00:00","daysAgo":3},{"class":"ROG","level":1,"lastTrio":null,"lastEarned":null,"daysAgo":null}]""";

    public async Task InitializeAsync()
    {
        var leveling = await LevelingPlan();
        var twoTrios = await LevelingPlan();
        twoTrios["reinc"]!["relevelWords"] = Words(trios: """[{"trio":"SHD/SHM/BRD","climbers":"HUM, BRD, SHM","from":38,"to":38,"now":true},{"trio":"PAL/CLR/ROG","climbers":"ROG","from":1,"to":1,"now":false}]""");
        var noneBelow = await LevelingPlan();
        noneBelow["reinc"]!["relevelWords"] = Words(trios: "[]", trioKnown: false);
        noneBelow["reinc"]!["levelingBoard"] = JsonNode.Parse(Board.Replace("\"rows\":[", "\"rows\":[],\"was\":[").Replace("\"classesBelow\":4", "\"classesBelow\":0"));   // every class at 50 in the log: no trio, no class below
        var firstClimb = await BoardMessage(0, 50, Fresh(), "BER/PAL/ROG", (_, _) => new LevelPace(0.2, PaceSource.Shared));
        var kunark = await BoardMessage(13, 55, Classes(50, "BER/PAL/ROG"), "BER/PAL/ROG", null, new HashSet<string> { "BER", "PAL", "ROG", "HIE" });
        kunark["reinc"]!["newLevels"] = JsonNode.Parse("""{"expansion":"Kunark","day":"2026-12-08","from":50,"to":55,"rank":1}""");
        var capped = await BoardMessage(13, 50, Classes(50, "BER/PAL/ROG"), null, null);
        var nothing = await PageMessage.FromFixture();
        nothing["settings"]!["beta"] = true; nothing["settings"]!["routes"] = true;
        nothing["reinc"]!["relevelWords"] = Words(plan: """{"made":0,"of":48,"state":"none"}""", trios: "[]");
        Plan = (await PageRuns.AtOnce(h => h.Run("campaign",
            PageStep.Send(leveling), PageStep.Read("opens on leveling"),
            PageStep.Click("#campBody [data-camp-tab=\"reincarnations\"]"), PageStep.Read("reincarnations"),
            PageStep.Click("#campBody [data-camp-climb]"), PageStep.Read("from the row"),
            PageStep.Click("#campBody [data-camp-tab=\"reincarnations\"]"), PageStep.Send(nothing), PageStep.Read("nothing made"),
            PageStep.Send(twoTrios), PageStep.Click("#campBody [data-camp-tab=\"leveling\"]"), PageStep.Read("two trios"),
            PageStep.Send(noneBelow), PageStep.Read("none below"),
            PageStep.Send(firstClimb), PageStep.Read("first climb"), PageStep.Send(kunark), PageStep.Read("kunark"), PageStep.Send(capped), PageStep.Read("capped"), PageStep.Send(twoTrios),
            PageStep.Click("#campBody [data-go=\"ask\"]"), PageStep.Read("its route")))).Runs[0];

        var between = (await PageMessage.FarmingAtTheCap());
        between["settings"]!["beta"] = true; between["settings"]!["routes"] = true;
        between["reinc"]!["relevelWords"] = Words(nextUnsure: "SHM", nextAltRank: 4, approx: true);
        between["reinc"]!["classes"]!.AsArray()[0]!["logged"] = 2;   // the log has seen a reincarnation: the ranks are counts, not the first-time guess
        NextRun(between)["rankAfter"] = 2;
        var betweenFour = JsonNode.Parse(between.ToJsonString())!.AsObject();
        NextRun(betweenFour)["rankAfter"] = 4;   // the next reincarnation is at rank 4 whichever way SHM answers: the engine sends no alternative and no "≈"
        betweenFour["reinc"]!["relevelWords"] = Words();
        var unknownTrio = await PageMessage.FarmingAtTheCap();   // a class changed on the loadout: the trio isn't known
        unknownTrio["settings"]!["beta"] = true; unknownTrio["settings"]!["routes"] = true;
        unknownTrio["snapshot"]!["trio"] = null; unknownTrio["reinc"]!["currentTrio"] = null;
        unknownTrio["reinc"]!["trioNow"] = JsonNode.Parse("""{"state":"unknown","from":null,"trio":null,"settles":false,"full":false,"held":0,"heldLevel":0,"classChanged":true}""");
        unknownTrio["reinc"]!["homeNow"]!["loadout"] = JsonNode.Parse("""{"slot":5,"state":"classes"}""");
        unknownTrio["reinc"]!["homeNow"]!["capFill"] = JsonNode.Parse("""{"plan":"next","run":15,"cap":50,"expansion":"Kunark","day":"2026-12-08","owning":"Owned"}""");
        unknownTrio["reinc"]!["relevelWords"] = Words(plan: """{"made":14,"of":48,"state":"going"}""", below: Parked, trioKnown: false);
        var asked = await HomeGoalPages.Leveling("motes", "D4");
        asked["settings"]!["beta"] = true; asked["settings"]!["routes"] = true;
        asked["reinc"]!["relevelWords"] = Words(now: NowSham, below: Parked, ask: """{"class":"SHM","counted":2,"yes":3,"no":2}""", approx: true);
        var answered = await HomeGoalPages.Leveling("motes", "D4");
        answered["settings"]!["beta"] = true; answered["settings"]!["routes"] = true;
        answered["reinc"]!["relevelWords"] = Words(now: NowSham, below: Parked);
        Home = (await PageRuns.AtOnce(h => h.Run("home",
            PageStep.Send(asked), PageStep.Read("leveling asks"),
            PageStep.Click("#homeHero [data-rank-answer=\"yes\"]"), PageStep.Read("answered at once"),
            PageStep.Send(answered), PageStep.Read("answer came back"),
            PageStep.Send(between), PageStep.Click("[data-home-mode=\"between\"]"), PageStep.Read("between"),
            PageStep.Send(betweenFour), PageStep.Click("[data-home-mode=\"between\"]"), PageStep.Read("between at four"),
            PageStep.Send(unknownTrio), PageStep.Click("[data-home-mode=\"farming\"]"), PageStep.Read("trio unknown")))).Runs[0];
    }

    private static JsonObject NextRun(JsonObject m) => m["reinc"]!["campaign"]!["runs"]!.AsArray().OfType<JsonObject>().First(r => (string?)r["state"] == "next");

    public Task DisposeAsync() => Task.CompletedTask;
}

public class RelevelWordsPageTests(RelevelWordsPages pages) : IClassFixture<RelevelWordsPages>
{
    private static string Plain(string s) => s.Replace(' ', ' ');

    /// <summary>The page text as one line: a board's tiles and rows are blocks, read left to right.</summary>
    private static string Flat(string s) => Regex.Replace(Plain(s), @"\s+", " ");

    /// <summary>"Run 13 of 48" read as a third word beside reincarnation and relevel: Plan counts reincarnations made (rule 5).</summary>
    [Fact]
    public void ReincarnationsCountsTheReincarnationsMadeAndNamesTheNextOne()
    {
        var t = Plain(pages.Plan.At("reincarnations").Text("campBody"));
        Assert.Contains("13 of 48 reincarnations made", t);
        Assert.Contains("Next: reincarnation 14", t);
        Assert.Contains("Back at 50 · reincarnations 1–12", t);
        Assert.DoesNotMatch(new Regex(@"\b[Rr]uns?\b"), t);
        Assert.DoesNotContain("Played", t);
    }

    [Fact]
    public void NothingMadeYetReadsFortyEightToMake()
    {
        var t = Plain(pages.Plan.At("nothing made").Text("campBody"));
        Assert.Contains("48 reincarnations to make", t);
        Assert.DoesNotContain("Leveling back to 50", t);
    }

    /// <summary>With no class below the cap the card says so, and no line says which trio is on.</summary>
    [Fact]
    public void LevelingSaysNoClassIsBelowTheCapWhenNoneIs()
    {
        var t = Plain(pages.Plan.At("none below").Text("campBody"));
        Assert.Contains("Every class is at 50.", t);
        Assert.Contains("Then: reincarnation 14 · Reincarnations →", t);
        Assert.DoesNotContain("You're on ", t);
        Assert.DoesNotContain("Which trio you're on", t);
    }

    /// <summary>A reincarnation with classes below the cap says so on its row, with every member's level, and links to its climb.</summary>
    [Fact]
    public void ALevelingReincarnationShowsItsMembersLevelsAndLinksToLeveling()
    {
        var t = Plain(pages.Plan.At("reincarnations").Text("campBody"));
        Assert.Contains("HUM 38 · BRD 38 · SHM 38 · ROG 1", t);
        Assert.Contains("Leveling back to 50 →", t);
        Assert.Contains("Leveling · 1 reincarnation with classes below 50", t);
    }

    /// <summary>The stats line leaves a zero count out and says "made" for what was reincarnated.</summary>
    [Fact]
    public void TheReincarnationsListCountsWhatIsMadeAndLeavesZerosOut()
    {
        var t = Plain(pages.Plan.At("reincarnations").Text("campBody"));
        Assert.DoesNotContain("0 done", t);
        Assert.DoesNotContain("played before", t);
        Assert.Contains("1 leveling", t);
    }

    /// <summary>Leveling opens first while a class from the plan is below the cap, and lists the trios the player has leveled on.</summary>
    /// <summary>release-1-0: Plan's words follow the routes switch, not Join the beta.</summary>
    [Fact]
    public async Task PlansWordsFollowTheRoutesSwitchNotJoinTheBeta()
    {
        var on = await RelevelWordsPages.LevelingPlan(); on["settings"]!["beta"] = false; on["settings"]!["routes"] = true;
        var off = await RelevelWordsPages.LevelingPlan(); off["settings"]!["beta"] = true; off["settings"]!["routes"] = false;
        var run = (await PageRuns.AtOnce(h => h.Run("campaign", PageStep.Send(on), PageStep.Read("on"), PageStep.Send(off), PageStep.Read("off")))).Runs[0];
        var (a, b) = (Flat(run.At("on").Text("campBody")), Flat(run.At("off").Text("campBody")));
        Assert.Contains("Your classes by level", a);
        Assert.DoesNotContain("Your classes by level", b);
    }

    [Fact]
    public void LevelingOpensFirstWhileAClassIsBelowTheCapAndListsTheTriosWithTheirRoute()
    {
        var t = Flat(pages.Plan.At("opens on leveling").Text("campBody"));
        Assert.Contains("Your classes by level", t);
        Assert.Contains("1–9", t);
        Assert.Contains("BRD 38 1 SHD/SHM/BRD", t);   // a tile: the class and level, then its trio's number and name
        Assert.Contains("SHD 50", t);                  // a class at the cap is a chip, with no trio
        Assert.Contains("The trios, in order", t);
        Assert.Contains("1 SHD/SHM/BRD SHM, BRD 38→50 · HUM 38→50", t);
        Assert.Contains("≈ 7.4 h", t);
        Assert.Contains("about 12-03", t);
        Assert.Contains("Its route →", t);
        Assert.DoesNotContain("Which trio you're on", t);   // the trio on now is a row: no line above says it isn't known
        Assert.Contains("Then: reincarnation 14 · Reincarnations →", t);
        Assert.DoesNotMatch(new Regex(@"\+≈[\d.]+ h"), t);
        Assert.DoesNotContain("13 of 48 reincarnations made", t);
    }

    [Fact]
    public void TheLinksBetweenTheTwoPartsLandOnTheOtherPartAtTheRow()
    {
        Assert.Contains("The trios, in order", Plain(pages.Plan.At("from the row").Text("campBody")));
    }

    /// <summary>Home leads with the trio on now over the classes climbing; no relevel number.</summary>
    [Fact]
    public void HomeNamesTheTrioOnNowOverTheClassesClimbing()
    {
        var t = Plain(pages.Home.At("answer came back").Text("homeHero")).ToUpperInvariant();
        Assert.Contains("LEVELING NOW · ON SHD/SHM/BRD", t);
        Assert.Contains("HUM, BRD, SHM", t);
        Assert.DoesNotContain("RELEVEL 7", t);
        Assert.Contains("BRD 25 HELPS: IT LEVELS AGAIN ONCE SHM REACHES 25.", t);
    }

    [Fact]
    public void ParkedListsClassesWithTheirTrioAndNoHoursToGo()
    {
        var t = Plain(pages.Home.At("answer came back").Text("homeHero"));
        Assert.Contains("MNK", t); Assert.Contains("31 / 50", t); Assert.Contains("last leveled on CLR/ENC/MNK, 3 days ago", t);
        Assert.Contains("ROG", t); Assert.Contains("not leveled since it reincarnated", t);
        Assert.DoesNotContain("+ 1 more in History", t);
        var from = t.IndexOf("MNK", StringComparison.Ordinal);
        var parked = t[from..(t.IndexOf("not leveled since it reincarnated", StringComparison.Ordinal))];
        Assert.DoesNotContain("≈", parked);
    }

    [Fact]
    public void UpNextCountsReincarnationsInThePlan()
    {
        var t = Plain(pages.Home.At("between").Text("homeHero"));
        Assert.Contains("Up next · reincarnation 14 of 48 in your plan", t.Replace("UP NEXT", "Up next"), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("+≈", t);   // SHM's rank isn't known: the penalty reads about
        Assert.Contains("rank", t);
    }

    /// <summary>"or 4 if SHM is 3/3" is the engine's alternative: shown when it sends one, and not otherwise (the page holds no rank threshold).</summary>
    [Fact]
    public void UpNextSaysTheEnginesAlternativeRankOnlyWhenItSendsOne()
    {
        Assert.Contains("rank 2, or 4 if SHM is 3/3", Plain(pages.Home.At("between").Text("homeHero")));
        var t = Plain(pages.Home.At("between at four").Text("homeHero"));
        Assert.Contains("rank 4", t);
        Assert.DoesNotContain("or 4 if", t);
        Assert.DoesNotContain("+≈", t);
    }

    /// <summary>Rule 16: while the classes on the loadout aren't known, the classes below the cap are "Below 50", not "Parked", and nothing says "this trio".</summary>
    [Fact]
    public void WithTheTrioUnknownTheClassesAreBelowFiftyAndTheCapBarNamesNoTrio()
    {
        var t = Plain(pages.Home.At("trio unknown").Text("homeHero"));
        Assert.Contains("Classes not known yet", t);
        Assert.Contains("Below 50", t, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Parked", t, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("this trio next", t);
    }

    /// <summary>Home's words are the game's: a plan and reincarnations, never a campaign or a relevel to come.</summary>
    [Fact]
    public void HomeCallsThePlanAPlanAndTheNextOneAReincarnation()
    {
        var t = Plain(pages.Home.At("between").Text("homeHero"));
        Assert.Contains("From your plan.", t);
        Assert.Contains("Your plan →", t);
        Assert.Contains("Next reincarnation", t);
        Assert.DoesNotContain("campaign", t, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Next relevel", t);
    }

    /// <summary>The penalty follows a class the log can't pin: "≈", and one question under it, which the answer settles at once.</summary>
    [Fact]
    public void AnUnsureRankAsksOnHomeAndTheAnswerPostsACountAndClearsTheQuestionAtOnce()
    {
        var asked = Plain(pages.Home.At("leveling asks").Text("homeHero"));
        Assert.Contains("+≈", asked);
        Assert.Contains("Is SHM at 3/3? Your log says SHM is at 2/3, and it started after SHM was first played.", asked);
        Assert.Contains("Yes, 3/3", asked); Assert.Contains("No, 2/3", asked);

        var at = pages.Home.At("answered at once");
        Assert.DoesNotContain("Is SHM at 3/3?", Plain(at.Text("homeHero")));
        Assert.DoesNotContain("+≈", Plain(at.Text("homeHero")));
        var sent = pages.Home.PostedAs("counts").Single()["value"]!.AsObject();
        Assert.Equal(3, (int)sent["class:SHM"]!);   // the engine's Yes count, posted as it came
    }

    /// <summary>The XP column of a reincarnation row reads "+≈" where the engine marks its penalty as following an unknown rank.</summary>
    [Fact]
    public void AReincarnationRowsXpReadsApproximateWhileItsRankIsUnknown()
    {
        var t = Plain(pages.Plan.At("reincarnations").Text("campBody"));
        Assert.Matches(new Regex(@"\+≈\d+%"), t);
    }

    /// <summary>Its route → opens Ask on the trio on now's route; a trio not on now has no link until Ask can show it (ask-route-any-trio).</summary>
    [Fact]
    public void ItsRouteIsOnlyOnTheTrioOnNowAndOpensAsksRoute()
    {
        var t = Flat(pages.Plan.At("two trios").Text("campBody"));
        Assert.Contains("PAL/CLR/ROG ROG 1→50", t);
        Assert.Equal(2, Regex.Matches(t, "Its route →").Count);   // the Next card and the row on now: row 2 has none
        var ask = pages.Plan.PostedAs("ask").Single();
        Assert.Equal("level", (string?)ask["q"]);
    }

    /// <summary>A first climb says "At 50", names no source but players who share, gives no race note, and no (i) says "your pace".</summary>
    [Fact]
    public void AFirstClimbSaysAt50AndOnlyPlayersWhoShareAndNoRaceNote()
    {
        var t = Flat(pages.Plan.At("first climb").Text("campBody"));
        Assert.Contains("AT 50", t);   // the column label, in capitals as drawn
        Assert.DoesNotContain("BACK AT 50", t);
        Assert.Contains("at the pace of players who share", t);
        Assert.Contains("A date for 50 shows after a week of your play.", t);
        Assert.Contains("49 for High Elf", t);
        Assert.DoesNotContain("earns first on any trio", t);
        Assert.DoesNotContain("your pace", t);
    }

    /// <summary>Kunark day: a full bar at 50 gives one level, 51, on the first kill; no hours, a date line that says why.</summary>
    [Fact]
    public void KunarkDayFullBarsReachFiftyOneAndHoursWaitForPlayers()
    {
        var t = Flat(pages.Plan.At("kunark").Text("campBody"));
        Assert.Contains("so all four reach 51 on the first kill", t);
        Assert.Contains("50+: its bar at 50 is full, so 51 comes on the first kill.", t);
        Assert.DoesNotContain("55 comes on the first kill", t);
        Assert.Contains("Hours and dates show once you or players who share have leveled 51–55.", t);
        Assert.Contains("AT 55", t);
    }

    /// <summary>Every class at 50: nothing to order, so no legend and no "Pathfinder's order".</summary>
    [Fact]
    public void EveryClassAtTheCapHasNoLegendAndNoOrder()
    {
        var t = Flat(pages.Plan.At("capped").Text("campBody"));
        Assert.Contains("Every class is at 50.", t);
        Assert.DoesNotContain("Pathfinder's order", t);
        Assert.DoesNotContain("Under each class", t);
    }
}
