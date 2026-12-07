using System.Globalization;
using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// One route, read the same everywhere (docs/specs/route-one-answer.md, reports #31-#33): Ask's route, its three cards,
/// the route after Use and Home's route ahead are one answer from one set of inputs. The case is the report's: an
/// RNG/ENC/BST relevel at 35 on a cap of 50, a token round begun at Kedge, Balanced used.
/// </summary>
public class RouteOneAnswerTests
{
    private static readonly DateTime Now = new(2026, 11, 25, 12, 0, 0);

    private static string Stamp(DateTime t) => t.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture);

    /// <summary>
    /// Two finished relevels by other trios from 35 to 50 (so every level has places to choose between: Kedge D2 and D3,
    /// Guk D2, Fear D1, Hate D4, and a slow Permafrost D1 only the token goes to), then RNG/ENC/BST reincarnated and at 35, one Kedge D2 crawl played that began the
    /// token round. Made up: the places' speeds and motes are chosen so the choices differ, not copied from a log.
    /// </summary>
    internal static Task WithTheReportsRelevel(Func<TrackerService, Task> body) => WithTheReportsRelevel((svc, _) => body(svc));

    internal static Task WithTheReportsRelevel(Func<TrackerService, TrackerOptions, Task> body) => WithTheReportsRelevel(body, []);


    /// <param name="after">Log lines after the report's last one (level-one-answer adds a ding outside an instance).</param>
    internal static async Task WithTheReportsRelevel(Func<TrackerService, TrackerOptions, Task> body, string[] after)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-roa-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var log = Path.Combine(dir, "eqlog_Venun_oggok.txt");
        var t0 = Now.AddHours(-12);
        double at = 0;
        var lines = new List<string>();
        void L(string text) => lines.Add($"[{Stamp(t0.AddMinutes(at))}] {text}");
        void Reinc(string[] classes, string trio, int level, string zone)
        {
            foreach (var c in classes) L($"You have gained the ability \"Class Reincarnation: {c}\" at a cost of 0 ability points.");
            at += 1;
            L($"[{level} {trio}] Venun (Ogre) ZONE: {zone}");
            at += 1;
        }
        // One crawl a level: 20 kills of 5%, the ding on the last, the chest's motes, and the token's lines when it counts.
        void Crawl(string zone, int difficulty, int level, double minutes, int motes, bool firstOfRound = false)
        {
            L($"You have entered {zone} {difficulty} (Refined).");
            for (int k = 0; k < 20; k++)
            {
                at += minutes / 20;
                L("You gain experience! (5.000%)");
                L("You have slain a dread guard!");
            }
            L($"You have gained a level! Welcome to level {level + 1}!");
            at += 0.5;
            L("You have completed the Dungeon Crawl and earned reward loot!");
            if (firstOfRound)
            {
                L("You have been assigned the task 'Dungeon Crawler's Reincarnation Token'.");
                L("Your task 'Dungeon Crawler's Reincarnation Token' has been updated.");
                L("Your task 'Dungeon Crawler's Reincarnation Token' has been updated.");
            }
            if (motes > 0) L($"You looted {motes} Mote of Major Potential from Reward Chest and stored it in your currency");
            at += 2;
        }
        // A short first one (35 and 36): with the two below it, three relevels have played 35 at D2, so the race has a usual there (typical-like-for-like needs 3).
        at = -60;   // before the others, so their minutes and the last relevel's are as they were
        Reinc(["Rogue", "Bard", "Necromancer"], "ROG/BRD/NEC", 35, "Kedge Keep");
        Crawl("Kedge Keep", 2, 35, 17, 3);
        Crawl("Kedge Keep", 2, 36, 17, 3);
        at = 0;
        Reinc(["Warrior", "Cleric", "Paladin"], "WAR/CLR/PAL", 35, "Kedge Keep");
        for (int lv = 35; lv < 44; lv++) Crawl("Kedge Keep", 2, lv, 16, 3);
        for (int lv = 44; lv < 46; lv++) Crawl("Kedge Keep", 3, lv, 22, 6);
        for (int lv = 46; lv < 48; lv++) Crawl("Plane of Fear", 1, lv, 12, 1);
        for (int lv = 48; lv < 50; lv++) Crawl("Plane of Hate", 4, lv, 30, 12);
        Reinc(["Monk", "Druid", "Shaman"], "MNK/DRU/SHM", 35, "The Ruins of Old Guk");
        for (int lv = 35; lv < 40; lv++) Crawl("The Ruins of Old Guk", 2, lv, 14, 2);
        for (int lv = 40; lv < 42; lv++) Crawl("Permafrost Keep", 1, lv, 34, 1);   // slow: no choice goes there but for the token
        for (int lv = 42; lv < 46; lv++) Crawl("Kedge Keep", 3, lv, 20, 6);
        for (int lv = 46; lv < 50; lv++) Crawl("Plane of Hate", 4, lv, 28, 12);
        at = 12 * 60 - 45;
        Reinc(["Ranger", "Enchanter", "Beastlord"], "RNG/ENC/BST", 35, "Kedge Keep");
        Crawl("Kedge Keep", 2, 35, 16, 3, firstOfRound: true);
        L("You have entered The Lake of Ill Omen.");   // out of the crawl, so its visit is closed and Home judges it
        L("[36 RNG/ENC/BST] Venun (Ogre) ZONE: The Lake of Ill Omen");
        foreach (var extra in after) { if (!extra.StartsWith('~')) at += 1; L(extra.TrimStart('~')); }   // a line starting with ~ shares the minute of the one before (a kill and its XP line)
        File.WriteAllLines(log, lines);
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            var options = new TrackerOptions { Expansions = [Expansions.All[0]] };
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", log, [log]), options, new FixedClock(Now));
            await svc.ImportHistoryAsync();
            svc.Start();
            await body(svc, options);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    private static readonly RoutePrefs BalancedUsed = new() { Choice = RoutePrefs.Balanced };

    private static double Num(JsonNode? n) => n?.GetValue<double>() ?? double.NaN;

    /// <summary>A stop as the player reads it: the place and difficulty, its levels, a token run or a leg, and its Major-eq to one place.</summary>
    private static string Stop(string place, int difficulty, int from, int to, bool run, double t5) =>
        $"{RouteShape.BaseName(place)} D{difficulty} {from}-{to}{(run ? " run" : "")} · {t5:0.0}";

    internal static List<string> AsksStops(JsonNode route) => route["legs"]!.AsArray().Select(l => Stop(
        (string)l!["place"]!, (int)l["difficulty"]!, (int)l["from"]!, (int)l["to"]!, (bool)l["run"]!, Num(l["t5"]))).ToList();

    internal static List<string> HomesStops(JsonNode toGo)
    {
        // Home's route ahead is the answer's stops in the order played, each with its own run flag (docs/specs/route-one-answer.md D5).
        return toGo["stops"]!.AsArray().Select(l => Stop((string)l!["place"]!, (int)l["difficulty"]!, (int)l["from"]!, (int)l["to"]!, (bool)l["run"]!, Num(l["t5"]))).ToList();
    }

    private static string Card(JsonNode route, string choice)
    {
        var c = route["choices"]!.AsArray().First(x => (string?)x!["choice"] == choice)!;
        return $"{choice} {Num(c["hours"]):0.00} h · {Num(c["t5"]):0.0} · {(string?)c["words"]}";
    }

    /// <summary>
    /// #31-#33: with Balanced used, Home's route ahead is Ask's route: the same stops in the same order (its token runs
    /// with them), each with the same Major-eq, and the same hours to go.
    /// </summary>
    [Fact]
    public Task UsedRouteReadsTheSameEverywhere() => WithTheReportsRelevel(async svc =>
    {
        var data = await svc.Query(s => RoutePreviewAndUseTests.Node(RoutePreviewAndUseTests.BetaPageData(s, BalancedUsed)));
        var route = data["route"]!;
        var toGo = data["reinc"]?["bandHome"]?["toGo"];
        Assert.NotNull(toGo);   // the case has a relevel open with a crawl on it: Home has a route ahead
        Assert.Contains(AsksStops(route), s => s.Contains(" run"));   // the case's point: Ask's route has token stops
        Assert.Equal(string.Join("\n", AsksStops(route)), string.Join("\n", HomesStops(toGo!)));
        Assert.Equal(Math.Round(Num(route["hours"]), 2), Math.Round(Num(toGo!["hours"]), 2));
    });

    /// <summary>
    /// #31: a card reads the same before a pick and after it. Ask's three cards are the same whichever choice is in force:
    /// the page data's with Balanced used against Most motes' preview, card by card.
    /// </summary>
    [Fact]
    public Task ACardReadsTheSameWhicheverChoiceIsPicked() => WithTheReportsRelevel(async svc =>
    {
        var balanced = await svc.Query(s => RoutePreviewAndUseTests.Node(s.RouteInForce(BalancedUsed)));
        var mostMotes = await svc.Query(s => RoutePreviewAndUseTests.Node(s.RoutePreview(new RoutePrefs { Choice = RoutePrefs.MostMotes })));
        foreach (var choice in new[] { RoutePrefs.MostMotes, RoutePrefs.Balanced, RoutePrefs.Fastest })
            Assert.Equal(Card(mostMotes, choice), Card(balanced, choice));
    });

    /// <summary>
    /// #31, the user's 11-25 call: a card is its route without the token's stops, and the token's cost is its own line.
    /// So a card's hours and the token's extra hours (the token card's "Fit the rest") are the hours its pick gives, for each of the three.
    /// </summary>
    [Fact]
    public Task ACardAndItsTokenLineAddUpToThePick() => WithTheReportsRelevel(async svc =>
    {
        var cards = await svc.Query(s => RoutePreviewAndUseTests.Node(s.RouteInForce(BalancedUsed)));
        foreach (var choice in new[] { RoutePrefs.MostMotes, RoutePrefs.Balanced, RoutePrefs.Fastest })
        {
            var pick = await svc.Query(s => RoutePreviewAndUseTests.Node(s.RoutePreview(new RoutePrefs { Choice = choice })));
            double extra = pick["token"]?["extraHours"] is { } e ? Num(e) : 0;
            if (choice == RoutePrefs.Balanced) Assert.True(extra > 0, "the case's token round costs Balanced time (a Permafrost run)");
            var card = cards["choices"]!.AsArray().First(x => (string?)x!["choice"] == choice)!;
            Assert.Equal(Math.Round(Num(pick["hours"]), 2), Math.Round(Num(card["hours"]) + extra, 2));
        }
    });

    /// <summary>
    /// The user's 11-25 call: no stored route. After Use the route is solved again from the saved choices, so the page
    /// data's route is the preview of the same choice, stop for stop (a guard: true today, and it must stay true).
    /// </summary>
    [Fact]
    public Task TheRouteAfterUseIsItsPreview() => WithTheReportsRelevel(async svc =>
    {
        var used = await svc.Query(s => RoutePreviewAndUseTests.Node(RoutePreviewAndUseTests.BetaPageData(s, BalancedUsed)));
        var preview = await svc.Query(s => RoutePreviewAndUseTests.Node(s.RoutePreview(BalancedUsed)));
        Assert.Equal(string.Join("\n", AsksStops(preview)), string.Join("\n", AsksStops(used["route"]!)));
        Assert.Equal(Math.Round(Num(preview["hours"]), 2), Math.Round(Num(used["route"]!["hours"]), 2));
        Assert.Equal(Math.Round(Num(preview["t5"]), 1), Math.Round(Num(used["route"]!["t5"]), 1));
    });

    /// <summary>"Fastest from here" saved for the open relevel: the page data's route is Fastest's, Home's route ahead is that route's stops, and the route is the saved one's with it (the overlay's Next reads the same answer: next test).</summary>
    [Fact]
    public Task FastestFromHereIsEveryonesRoute() => WithTheReportsRelevel(async (svc, options) =>
    {
        var saved = await svc.Query(s => new RoutePrefs { Choice = RoutePrefs.Balanced, FastestFor = s.FastestFromHere() });
        Assert.NotNull(saved.FastestFor);
        options.Routes = true;
        _ = await svc.Query(s => s.BuildSnapshot());   // cached before any route is used: the key must change when one is
        options.Route = saved;
        var data = await svc.Query(s => RoutePreviewAndUseTests.Node(RoutePreviewAndUseTests.BetaPageData(s, saved)));
        var route = data["route"]!;
        Assert.Equal(RoutePrefs.Fastest, (string?)route["choice"]);
        Assert.Equal(string.Join("\n", AsksStops(route)), string.Join("\n", HomesStops(data["reinc"]!["bandHome"]!["toGo"]!)));
        var snap = await svc.Query(s => s.BuildSnapshot());
        Assert.NotNull(snap.Next);
        Assert.Equal((string)route["legs"]![0]!["place"]!, snap.Next!.Options[0].Label);
    });

    /// <summary>The Next line between relevels is the route answer's: its minutes and Major-eq at the next run's XP, and a box's minutes for each box of the strip.</summary>
    [Fact]
    public Task TheNextLineIsTheRoutesAnswer() => WithTheReportsRelevel(async svc =>
    {
        var data = await svc.Query(s => RoutePreviewAndUseTests.Node(RoutePreviewAndUseTests.BetaPageData(s, BalancedUsed)));
        var route = data["route"]!;
        var next = data["reinc"]!["journeyRaces"]!["next"]!;
        double scale = Num(next["scale"]);
        Assert.Equal(Num(route["hours"]) * 60 * scale, Num(next["routeMinutes"]), 6);
        Assert.Equal(Num(route["t5"]) * scale, Num(next["routeT5"]), 6);
        var strip = route["strip"]!.AsArray();
        var boxes = next["legMinutes"]!.AsArray();
        Assert.Equal(strip.Count, boxes.Count);
        for (int i = 0; i < strip.Count; i++) Assert.Equal(Num(strip[i]!["hours"]) * 60 * scale, Num(boxes[i]), 6);
    });

    /// <summary>Home's route ahead has no sum of its own: its hours, Major-eq and strip are the route's, and its curve ends where the hours say.</summary>
    [Fact]
    public Task HomesToGoFieldsAreTheAnswersNotSums() => WithTheReportsRelevel(async svc =>
    {
        var data = await svc.Query(s => RoutePreviewAndUseTests.Node(RoutePreviewAndUseTests.BetaPageData(s, BalancedUsed)));
        var toGo = data["reinc"]!["bandHome"]!["toGo"]!.AsObject();
        Assert.Equal(Num(data["route"]!["hours"]), Num(toGo["hours"]), 6);
        Assert.Equal(Num(data["route"]!["t5"]), Num(toGo["t5"]), 6);
        Assert.Equal(data["route"]!["strip"]!.ToJsonString(), toGo["strip"]!.ToJsonString());
        var projection = toGo["projection"]!.AsArray();
        Assert.True(projection.Count > 1);
        Assert.Equal(Num(toGo["hours"]), Num(projection[^1]!["hours"]) - Num(projection[0]!["hours"]), 6);
    });
}
