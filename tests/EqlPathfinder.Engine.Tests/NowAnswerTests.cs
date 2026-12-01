using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Community;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// One answer for where you are (docs/specs/now-answer.md): the relevel on, its level, the route, the hours to go and Next's stops are
/// <see cref="NowAnswer"/>'s, and Home, Campaign and the overlay read it. The cases: route-one-answer's relevel (RNG/ENC/BST at 36 after one
/// crawl), and a relevel just reincarnated into with no crawl yet.
/// </summary>
public class NowAnswerTests
{
    private static readonly RoutePrefs Balanced = new() { Choice = RoutePrefs.Balanced };
    private static readonly DateTime Day = new(2026, 11, 25, 12, 0, 0);

    private static double Num(JsonNode? n) => n?.GetValue<double>() ?? double.NaN;

    private static Task OnTheBeta(Func<TrackerService, TrackerOptions, Task> body) =>
        RouteOneAnswerTests.WithTheReportsRelevel(async (svc, options) =>
        {
            options.Routes = true;
            options.Route = Balanced;
            await body(svc, options);
        });

    private static Task<JsonNode> PageOf(TrackerService svc) =>
        svc.Query(s => (JsonNode)RoutePreviewAndUseTests.Node(PageData.Build(s, null, new CampaignPlan(), PageDataTests.Settings() with { Beta = true, OnBetaBuild = true }, null, t => t.RouteInForce(Balanced), Balanced)));

    private static CommunityPlace Place(string name, double minutes)
    {
        var m = new double?[49]; var t5 = new double[49]; var crawls = new int[49]; var p = new int[49]; var last = new DateTime?[49];
        for (int L = 35; L < 50; L++) (m[L - 1], t5[L - 1], crawls[L - 1], p[L - 1], last[L - 1]) = (minutes, 40, 6, 3, Day);
        return new CommunityPlace(name, m, t5, crawls, p, last);
    }

    private static CommunityData Community(double kedgeMinutes, double hateMinutes = 12) => CommunityData.Parse(JsonSerializer.Serialize(new CommunityFile(1, Day, 2, 799, 3,
        new CommunityRules(), [Place("Kedge Keep D2", kedgeMinutes), Place("Plane of Hate D4", hateMinutes)],
        [new CommunityBand("50", "Plane of Hate D4", false, 10, 2, 8.9, 0, 17.1, 1, 9, 0.2, 2, 136, Day)],
        [new CommunityCompare("Kedge Keep", 41, 45, [new CommunityColumn(1, 6, 2, 4, 2, 0, 4, Day), new CommunityColumn(4, 7, 3, 2.5, 30, 0.1, 1.5, Day)])]),
        CommunityBuilder.Json))!;

    private static bool SamePlace(string a, string b) => RouteShape.SamePlace(RouteShape.BaseName(a), RouteShape.BaseName(b));

    /// <summary>Home, Campaign (both read the page's journeys) and the overlay say one relevel, one level, one hours to go and one Next for one state.</summary>
    [Fact]
    public Task HomeCampaignAndTheOverlayReadOneAnswer() => OnTheBeta(async (svc, _) =>
    {
        var now = await svc.Query(s => s.NowFor(Balanced, true));
        Assert.True(now.On);
        var data = await PageOf(svc);
        var reinc = data["reinc"]!;
        int at = (int)reinc["homeNow"]!["now"]!["journeyIndex"]!;
        Assert.Equal(now.JourneyIndex, at);                                          // the relevel on
        Assert.Equal(now.Level, (int)reinc["now"]!["level"]!);                       // its level
        Assert.Equal(now.Level, (int)reinc["journeys"]![at]!["level"]!);
        Assert.Equal(now.Hours!.Value, Num(reinc["now"]!["hours"]), 6);              // its hours to go: Home's page,
        Assert.Equal(now.Hours.Value, Num(reinc["journeys"]![at]!["etaHours"]), 6);  // the journeys Campaign reads,
        var snap = await svc.Query(s => s.BuildSnapshot());
        Assert.Equal(now.Level, snap.Journey!.Level);                                // and the overlay
        Assert.Equal(now.Hours.Value, snap.Journey.EtaHours!.Value, 6);
        var raw = await svc.Query(s => s.Journeys());
        Assert.NotEqual(now.Hours, raw[at].EtaHours);                                // the journey keeps the model's hours: the answer lays its own on
        Assert.Equal(now.Hours, now.WithHours(raw)[at].EtaHours);
        Assert.NotEmpty(snap.Next!.Options);                                         // Next starts with the answer's first stop
        Assert.True(SamePlace(now.Next[0].Place, snap.Next.Options[0].Label));
    });

    /// <summary>A community file that arrives between crawls moves the overlay's Next: its key is the answer's, which holds the route's cells.</summary>
    [Fact]
    public Task ACommunityFileMovesTheOverlaysNext() => OnTheBeta(async (svc, _) =>
    {
        svc.Community = Community(14);
        var before = await svc.Query(s => s.BuildSnapshot());
        Assert.NotNull(before.Next);
        var key = (await svc.Query(s => s.NowFor(Balanced, true))).Key;
        svc.Community = Community(200, 3);
        Assert.NotEqual(key, (await svc.Query(s => s.NowFor(Balanced, true))).Key);
        var after = await svc.Query(s => s.BuildSnapshot());
        // Next rebuilt on the new answer: the overlay's hours to go are the new route's, and Next is no longer the object cached under the old key.
        Assert.NotEqual(before.Journey!.EtaHours, after.Journey!.EtaHours);
        Assert.Equal((await svc.Query(s => s.NowFor(Balanced, true))).Hours!.Value, after.Journey.EtaHours!.Value, 6);
        Assert.NotSame(before.Next, after.Next);
    });

    /// <summary>The start of a relevel on the beta: Up next reads the route answer's strip, the same stops as Ask's route, with no Ask.Chain behind it.</summary>
    [Fact]
    public async Task ARelevelWithNoCrawlReadsTheRouteAnswer()
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-now-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var log = Path.Combine(dir, "eqlog_Venun_oggok.txt");
        string L(double min, string text) => $"[{Day.AddHours(-1).AddMinutes(min).ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {text}";
        File.WriteAllLines(log, [
            .. new[] { "Ranger", "Enchanter", "Beastlord" }.Select(c => L(0, $"You have gained the ability \"Class Reincarnation: {c}\" at a cost of 0 ability points.")),
            L(0, "You have gained the ability \"Race Reincarnation: Ogre\" at a cost of 0 ability points."),
            L(1, "[35 RNG/ENC/BST] Venun (Ogre) ZONE: Kedge Keep"),
            L(2, "You have gained a level! Welcome to level 36!"),
            L(3, "[36 RNG/ENC/BST] Venun (Ogre) ZONE: The Lake of Ill Omen")]);
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            var options = new TrackerOptions { Expansions = [Expansions.All[0]], Routes = true, Route = Balanced };
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", log, [log]), options, new FixedClock(Day)) { Community = Community(14) };
            await svc.ImportHistoryAsync();
            svc.Start();
            var data = await PageOf(svc);
            var reinc = data["reinc"]!;
            Assert.True(reinc["homeNow"]!["now"] != null, reinc["homeNow"]!.ToJsonString());                               // a relevel is on, no crawl yet
            Assert.Null(reinc["bandHome"]);
            var card = reinc["homeNow"]!["now"]!;
            Assert.True((bool)reinc["now"]!["on"]!);                                                                       // the answer knows the relevel with no crawl
            Assert.Null(card["journeyIndex"]);
            Assert.Equal((int)card["level"]!, (int)reinc["now"]!["level"]!);                                               // its level is the card's
            var strip = reinc["now"]!["strip"]!.AsArray();
            Assert.NotEmpty(strip);
            Assert.Equal((string)data["route"]!["legs"]![0]!["place"]!, (string)strip[0]!["place"]!);   // Up next's first stop is Ask's
            Assert.Equal((int)reinc["now"]!["level"]!, (int)strip[0]!["from"]!);                       // and starts where the answer's level is
            Assert.False(string.IsNullOrEmpty((string?)reinc["now"]!["name"]));                        // and the route has its name
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    /// <summary>The one rule for the level a relevel is at: its journey's, else its own (relevel 1 against character 42 is 1), else the character's.</summary>
    [Fact]
    public void ARelevelsLevelIsItsOwnNotTheCharacters()
    {
        var relevel = new HomeRelevel("RNG/ENC/BST", "BST/ENC/RNG", "Ogre", Day, 4, 1, null);
        Assert.Equal(1, NowAnswers.LevelOn([], relevel, 42));
        Assert.Equal(42, NowAnswers.LevelOn([], null, 42));
        Assert.Null(NowAnswers.LevelOn([], null, null));
    }

    /// <summary>A relevel on with no journey (no crawl yet) is on at its own level, the one HomeState gives it, whatever the character's level was.</summary>
    [Fact]
    public void ARelevelWithNoJourneyIsOnAtItsOwnLevel()
    {
        var relevel = new HomeRelevel("RNG/ENC/BST", "BST/ENC/RNG", "Ogre", Day, 4, 1, null);
        var now = NowAnswers.Of(new NowInputs("k", [], 50, null, relevel));
        Assert.True(now.On);
        Assert.Null(now.JourneyIndex);
        Assert.Equal(1, now.Level);
        Assert.Equal(1, NowAnswers.RouteLevel(now.Level, 42, 50));   // the route starts there, not at the 42 left in the loadout
        Assert.False(NowAnswers.Of(new NowInputs("k", [], 50, null)).On);
    }

    /// <summary>The curve's level can reach the cap before the character does: the route then starts where the character is, not at 1.</summary>
    [Theory]
    [InlineData(37, 37, 50, 37)]
    [InlineData(50, 49, 50, 49)]
    [InlineData(null, 40, 50, 40)]
    [InlineData(50, 50, 50, 1)]
    [InlineData(null, null, 50, 1)]
    public void ARouteStartsBelowTheCapWhereTheCharacterIs(int? curve, int? character, int cap, int expected) =>
        Assert.Equal(expected, NowAnswers.RouteLevel(curve, character, cap));
}
