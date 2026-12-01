using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// The routes audit (docs/specs/routes-audit.md): the route's state by use case, as the log gives it. A case that passes guards what the
/// audit found fine; a skipped one is a draft's failing test, and its Skip names the draft. Made up: places, speeds and levels are chosen
/// so each case shows, not copied from a log.
/// </summary>
public class RoutesAuditTests
{
    private static readonly RoutePrefs Balanced = new() { Choice = RoutePrefs.Balanced };

    /// <summary>A log written line by line, minutes from its first line.</summary>
    private sealed class Log(DateTime t0)
    {
        public readonly List<string> Lines = [];
        public double At;
        public DateTime Time => t0.AddMinutes(At);
        public void L(string text) => Lines.Add($"[{Time.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {text}");
        public void Who(int level, string trio, string zone, string race = "Ogre") { L($"[{level} {trio}] Venun ({race}) ZONE: {zone}"); At += 1; }
        public void Reinc(string[] classes, string trio, int level, string zone)
        {
            foreach (var c in classes) L($"You have gained the ability \"Class Reincarnation: {c}\" at a cost of 0 ability points.");
            At += 1;
            Who(level, trio, zone);
        }
        /// <summary>One crawl of one level: 20 kills of 5%, the ding on the last, the chest.</summary>
        public void Crawl(string zone, int difficulty, int level, double minutes)
        {
            L($"You have entered {zone} {difficulty} (Refined).");
            for (int k = 0; k < 20; k++) { At += minutes / 20; L("You gain experience! (5.000%)"); L("You have slain a dread guard!"); }
            L($"You have gained a level! Welcome to level {level + 1}!");
            At += 0.5;
            L("You have completed the Dungeon Crawl and earned reward loot!");
            At += 2;
        }
        public void Out(int level, string trio, string race = "Ogre") { L("You have entered The Lake of Ill Omen."); At += 1; Who(level, trio, "The Lake of Ill Omen", race); }
    }

    private static async Task With(Log log, Func<TrackerService, Task> body, bool kunark = false)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-audit-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "eqlog_Venun_oggok.txt");
        File.WriteAllLines(file, log.Lines);
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            var options = new TrackerOptions { Expansions = kunark ? Expansions.All : [Expansions.All[0]], Routes = true, Route = Balanced };
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", file, [file]), options, new FixedClock(log.Time.AddMinutes(3)));
            await svc.ImportHistoryAsync();
            svc.Start();
            await body(svc);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    /// <summary>
    /// Two finished relevels by other trios through The Ruins of Old Guk D2 (so Guk has 3 visits at 35-39 by the time A starts) and one Kedge Keep D1 crawl at 40
    /// (1 visit: a place a try could draw). Then MNK/DRU/SHM (B) reincarnated and played to 40, RNG/ENC/BST (A) reincarnated and played Guk at 35.
    /// <paramref name="swap"/>: the player swaps to B, plays Kedge Keep D1 at 40 on it, and swaps back to A.
    /// </summary>
    private static Log TwoRelevels(bool swap)
    {
        var log = new Log(new DateTime(2026, 11, 25, 0, 0, 0));
        foreach (var (classes, trio) in new[] { (new[] { "Warrior", "Cleric", "Paladin" }, "WAR/CLR/PAL"), (new[] { "Rogue", "Wizard", "Necromancer" }, "ROG/WIZ/NEC") })
        {
            log.Reinc(classes, trio, 35, "The Ruins of Old Guk");
            for (int lv = 35; lv < 50; lv++)
                if (lv == 40 && trio == "WAR/CLR/PAL") log.Crawl("Kedge Keep", 1, lv, 18);
                else log.Crawl("The Ruins of Old Guk", 2, lv, 14);
        }
        log.Reinc(["Monk", "Druid", "Shaman"], "MNK/DRU/SHM", 35, "The Ruins of Old Guk");
        for (int lv = 35; lv < 40; lv++) log.Crawl("The Ruins of Old Guk", 2, lv, 14);
        log.Reinc(["Ranger", "Enchanter", "Beastlord"], "RNG/ENC/BST", 35, "The Ruins of Old Guk");
        log.Crawl("The Ruins of Old Guk", 2, 35, 14);
        log.Out(36, "RNG/ENC/BST");
        if (swap)
        {
            log.Who(40, "MNK/DRU/SHM", "The Lake of Ill Omen");
            log.Crawl("Kedge Keep", 1, 40, 18);
            log.Out(41, "MNK/DRU/SHM");
            log.Who(36, "RNG/ENC/BST", "The Lake of Ill Omen");
        }
        return log;
    }

    private static string KeyOf(List<Journey> js, string trio) => Journeys.RelevelKey(js.First(j => j.Trio == trio && !j.Done));

    // ---- Cases that pass: what the audit found fine, kept as guards.

    /// <summary>A brand-new character: one /who at level 1, nothing played. The route is from 1, with no hours where nobody has numbers, and nothing throws.</summary>
    [Fact]
    public Task ANewCharacterWithNothingPlayedHasARouteFromOne()
    {
        var log = new Log(new DateTime(2026, 11, 25, 9, 0, 0));
        log.Who(1, "WAR/CLR/PAL", "Qeynos Hills");
        return With(log, async svc =>
        {
            var answer = await svc.Query(s => s.RouteAnswerFor(null));
            Assert.Equal(1, answer.From);
            Assert.Equal(50, answer.To);
            Assert.Empty(answer.Stops);
            Assert.Null(answer.Try);
            Assert.NotNull(await svc.Query(s => s.RouteInForce(null)));
            Assert.False((await svc.Query(s => s.NowFor(null, true))).On);
        });
    }

    /// <summary>A log with no /who yet (the log was turned on at character select): the route is from 1 and the page data still builds.</summary>
    [Fact]
    public Task ALogWithNoLevelYetHasARouteFromOne()
    {
        var log = new Log(new DateTime(2026, 11, 25, 9, 0, 0));
        log.L("You have entered Qeynos Hills.");
        return With(log, async svc =>
        {
            Assert.Equal(1, (await svc.Query(s => s.RouteAnswerFor(Balanced))).From);
            Assert.NotNull(await svc.Query(s => s.RouteInForce(Balanced)));
        });
    }

    /// <summary>Swapped away and back with nothing played between: the route on A is the one A had (the same key), and it starts at A's level.</summary>
    [Fact]
    public async Task SwappingAwayAndBackWithNoPlayKeepsTheRoute()
    {
        string? before = null;
        await With(TwoRelevels(false), async svc => before = (await svc.Query(s => s.RouteAnswerFor(Balanced))).Key);
        var log = TwoRelevels(false);
        log.Who(40, "MNK/DRU/SHM", "The Lake of Ill Omen");
        log.Who(36, "RNG/ENC/BST", "The Lake of Ill Omen");
        await With(log, async svc =>
        {
            var a = await svc.Query(s => s.RouteAnswerFor(Balanced));
            Assert.Equal(36, a.From);
            Assert.Equal(before, a.Key);
        });
    }

    /// <summary>A on to 40, then Kedge Keep D1 at 40 (1 visit before A began: WAR/CLR/PAL's), A's own try. <paramref name="open"/>: the log ends inside that crawl.</summary>
    private static Log AsOwnTry(bool open)
    {
        var log = TwoRelevels(false);
        log.Who(36, "RNG/ENC/BST", "The Ruins of Old Guk");
        for (int lv = 36; lv < 40; lv++) log.Crawl("The Ruins of Old Guk", 2, lv, 14);
        if (!open) { log.Crawl("Kedge Keep", 1, 40, 18); log.Out(41, "RNG/ENC/BST"); return log; }
        log.L("You have entered Kedge Keep 1 (Refined).");
        for (int k = 0; k < 10; k++) { log.At += 0.9; log.L("You gain experience! (5.000%)"); log.L("You have slain a dread guard!"); }
        return log;
    }

    /// <summary>The try played, then the choice switched (each of them): the relevel has had its try under every choice, so none is drawn after it. The state is from facts, so a restart reads the same.</summary>
    [Fact]
    public Task SwitchingTheChoiceAfterTheTryKeepsItPlayed() => With(AsOwnTry(false), async svc =>
    {
        foreach (var c in new[] { RoutePrefs.MostMotes, RoutePrefs.Balanced, RoutePrefs.Fastest, RoutePrefs.LikeYouPlay, RoutePrefs.SeeTheWorld })
            Assert.True((await svc.Query(s => s.RouteInputsFor(new RoutePrefs { Choice = c, Try = true }))).TryPlayed, c);
    });

    /// <summary>The app restarted inside a crawl: the route starts at the level now, and the open crawl is not yet the relevel's try.</summary>
    [Fact]
    public Task ARestartMidCrawlStartsAtTheLevelNowAndCountsNoTryYet() => With(AsOwnTry(true), async svc =>
    {
        var inputs = await svc.Query(s => s.RouteInputsFor(Balanced with { Try = true }));
        Assert.Equal(40, inputs.From);
        Assert.False(inputs.TryPlayed);
        Assert.NotNull(await svc.Query(s => s.RouteInForce(Balanced)));
    });

    /// <summary>
    /// Fastest from here and a pin saved on A; then a reincarnation into BRD/MAG/BER and its first crawl: the route starts at the new relevel's level, Fastest from
    /// here was A's only (the saved choice is back), and the pin carries on (routes-design: pins stay until changed).
    /// </summary>
    [Fact]
    public async Task ReincarnatingRestartsTheRouteKeepsPinsAndEndsFastestFromHere()
    {
        var pinned = Balanced with { Pins = [new RoutePin("Kedge Keep")] };
        RoutePrefs? saved = null;
        await With(TwoRelevels(false), async svc =>
        {
            saved = RoutePrefs.FastestFrom(pinned, await svc.Query(s => s.FastestFromHere()), 50);
            Assert.True((await svc.Query(s => s.RouteAnswerFor(saved))).FastestFromHere);
        });
        var log = TwoRelevels(false);
        log.Reinc(["Bard", "Magician", "Berserker"], "BRD/MAG/BER", 35, "The Ruins of Old Guk");
        log.Crawl("The Ruins of Old Guk", 2, 35, 14);
        log.Out(36, "BRD/MAG/BER");
        await With(log, async svc =>
        {
            var answer = await svc.Query(s => s.RouteAnswerFor(saved));
            Assert.Equal(36, answer.From);
            Assert.False(answer.FastestFromHere);
            Assert.Equal(RoutePrefs.Balanced, answer.Inputs.Choice);
            Assert.Equal("Kedge Keep", Assert.Single(answer.Route.Pins).Pin.Place);
        });
    }

    /// <summary>A relevel open on Kunark's day (A at 36, begun 11-25): on 12-09 its route runs to 55, and Fastest from here saved before the day still holds.</summary>
    [Fact]
    public async Task ARelevelOpenAcrossKunarksDayRunsTo55AndKeepsFastestFromHere()
    {
        RoutePrefs? saved = null;
        await With(TwoRelevels(false), async svc => saved = RoutePrefs.FastestFrom(Balanced, await svc.Query(s => s.FastestFromHere()), 50), kunark: true);
        var log = TwoRelevels(false);
        log.At = (new DateTime(2026, 12, 9, 9, 0, 0) - new DateTime(2026, 11, 25)).TotalMinutes;
        log.Who(36, "RNG/ENC/BST", "The Lake of Ill Omen");
        await With(log, async svc =>
        {
            var answer = await svc.Query(s => s.RouteAnswerFor(saved));
            Assert.Equal((36, 55), (answer.From, answer.To));
            Assert.True(answer.FastestFromHere);
        }, kunark: true);
    }

    // ---- Drafts' failing tests.

    /// <summary>
    /// A's relevel never went to Kedge Keep; B did, while A was parked. A's route must not count B's crawl as A's one try (it holds A to a try at 40-41
    /// it never drew, and stops A drawing its own).
    /// </summary>
    [Fact]
    public Task AnotherLoadoutsCrawlIsNotThisRelevelsTry() => With(TwoRelevels(true), async svc =>
    {
        var js = await svc.Query(s => s.Journeys());
        Assert.StartsWith("BST/ENC/RNG", await svc.Query(s => s.FastestFromHere()));   // the case: A is on again
        Assert.Contains(js, j => j.Trio == "MNK/DRU/SHM" && !j.Done && j.Level >= 41);   // and B played Kedge at 40
        var inputs = await svc.Query(s => s.RouteInputsFor(Balanced with { Try = true }));
        Assert.Null(inputs.TryHeld);
        Assert.False(inputs.TryPlayed);
    });

    /// <summary>
    /// Fastest from here picked on A, then on B after a swap: back on A, A's route is still Fastest from here (each relevel keeps its own, as the
    /// off-route notice promised: "this relevel only").
    /// </summary>
    [Fact]
    public Task FastestFromHereStaysWithEachRelevel() => With(TwoRelevels(true), async svc =>
    {
        var js = await svc.Query(s => s.Journeys());
        string a = KeyOf(js, "RNG/ENC/BST"), b = KeyOf(js, "MNK/DRU/SHM");
        var onA = RoutePrefs.FastestFrom(Balanced, a, 50);
        var thenB = RoutePrefs.FastestFrom(onA, b, 50);
        Assert.True((await svc.Query(s => s.RouteAnswerFor(onA))).FastestFromHere, "on A after picking on A");    // the case: A on, its pick holds
        Assert.True((await svc.Query(s => s.RouteAnswerFor(thenB))).FastestFromHere, "on A after picking on B too");  // and still holds after B's
    });

    /// <summary>
    /// A relevel just reincarnated into, no crawl yet: Up next and Ask show a try drawn by the relevel's seed. After the first crawl the seed must be
    /// the same, so the try the player was shown is still the one drawn (routes-explore: "the same for the same relevel"). The relevel's key, what
    /// Fastest from here is saved against, is the same one, so it can be saved before the first crawl and holds after it.
    /// </summary>
    [Fact]
    public async Task TheTrysSeedIsTheSameBeforeAndAfterTheFirstCrawl()
    {
        Log Start()
        {
            var log = TwoRelevels(false);
            log.L("You have gained the ability \"Race Reincarnation: Ogre\" at a cost of 0 ability points.");   // the game writes the race line first; an unplayed relevel exists only with it
            log.At += 1.0 / 60;
            log.Reinc(["Bard", "Magician", "Berserker"], "BRD/MAG/BER", 35, "The Lake of Ill Omen");
            return log;
        }
        string? before = null, after = null, keyBefore = null, keyAfter = null;
        await With(Start(), async svc =>
        {
            before = (await svc.Query(s => s.RouteInputsFor(Balanced with { Try = true }))).TrySeed;
            keyBefore = await svc.Query(s => s.FastestFromHere());
        });
        var played = Start();
        played.Crawl("The Ruins of Old Guk", 2, 35, 14);
        played.Out(36, "BRD/MAG/BER");
        await With(played, async svc =>
        {
            after = (await svc.Query(s => s.RouteInputsFor(Balanced with { Try = true }))).TrySeed;
            keyAfter = await svc.Query(s => s.FastestFromHere());
        });
        Assert.StartsWith("BER/BRD/MAG", after);   // the case: the relevel has its journey after the crawl
        Assert.Equal(after, before);
        Assert.Equal(keyAfter, keyBefore);         // Fastest from here saved before the first crawl holds after it
    }

    /// <summary>
    /// What the Fastest from here click writes to settings.json, on A with picks saved earlier for B (open, parked) and for WAR/CLR/PAL (finished): A's
    /// and B's keys are kept, the finished relevel's is dropped, and what is written reads back as A's Fastest from here.
    /// </summary>
    [Fact]
    public Task SavingFastestFromHereKeepsTheOpenRelevelsAndDropsFinishedOnes() => With(TwoRelevels(true), async svc =>
    {
        var js = await svc.Query(s => s.Journeys());
        string a = KeyOf(js, "RNG/ENC/BST"), b = KeyOf(js, "MNK/DRU/SHM"), done = Journeys.RelevelKey(js.First(j => j.Trio == "WAR/CLR/PAL" && j.Done));
        var old = RoutePrefs.FastestFrom(RoutePrefs.FastestFrom(Balanced, done, 50), b, 50);
        var saved = await svc.Query(s => s.FastestFromHereToSave(old));
        Assert.NotNull(saved);
        string json = JsonSerializer.Serialize(saved);   // as settings.json writes it (AppSettings: default names, indented)
        Assert.Contains(a, json);
        Assert.Contains(b, json);
        Assert.DoesNotContain(done, json);
        Assert.True((await svc.Query(s => s.RouteAnswerFor(JsonSerializer.Deserialize<RoutePrefs>(json)))).FastestFromHere);
    });

    /// <summary>The first click after the update: a parked relevel's pick saved the old way (one <c>FastestFor</c>, trio and first crawl's start) moves into the list, not dropped.</summary>
    [Fact]
    public Task AnOldSavedPickOnAParkedRelevelMovesIntoTheList() => With(TwoRelevels(true), async svc =>
    {
        var js = await svc.Query(s => s.Journeys());
        var parked = js.First(j => j.Trio == "MNK/DRU/SHM" && !j.Done);
        string a = KeyOf(js, "RNG/ENC/BST"), b = KeyOf(js, "MNK/DRU/SHM");
        var old = Balanced with { FastestFor = $"{parked.TrioKey}@{parked.Start:yyyyMMddTHHmmss}" };
        var saved = await svc.Query(s => s.FastestFromHereToSave(old));
        Assert.NotNull(saved);
        Assert.Contains(saved!.FromHere, e => e.Relevel == a);
        Assert.Contains(saved.FromHere, e => e.Relevel == b);   // B's new-form key, its pick kept
        Assert.Null(saved.FastestFor);
    });

    /// <summary>
    /// A settings.json written before this change: one <c>FastestFor</c> string, the open relevel's key as it was then (its trio and its first crawl's
    /// start). It still reads as Fastest from here for that relevel, so nobody's pick lapses with the update.
    /// </summary>
    [Fact]
    public Task AFastestFromHereSavedBeforeThisVersionStillHolds() => With(TwoRelevels(false), async svc =>
    {
        var js = await svc.Query(s => s.Journeys());
        var on = js.First(j => j.Trio == "RNG/ENC/BST" && !j.Done);
        string oldKey = $"{on.TrioKey}@{on.Start:yyyyMMddTHHmmss}";
        var saved = JsonSerializer.Deserialize<RoutePrefs>($$"""{"Choice":"balanced","FastestFor":"{{oldKey}}"}""");
        var answer = await svc.Query(s => s.RouteAnswerFor(saved));
        Assert.Equal(RoutePrefs.Balanced, saved!.Choice);   // the case: the old file read
        Assert.True(answer.FastestFromHere);
    });

    /// <summary>Today's shape of a saved route, as an app from before this change reads settings.json (AppSettings: default options, one FastestFor string).</summary>
    private sealed record OlderRoutePrefs(string Choice, int? SwitchLevel, List<RoutePin> Pins, bool FitToken, bool Try, string? FastestFor);

    /// <summary>
    /// An older app reading what this one wrote (a downgrade, or a second copy on an older version): settings.json still reads, so its other settings are
    /// kept (an unreadable file starts a new copy, AppSettings.Load). Its Fastest from here may lapse; nothing else does.
    /// </summary>
    [Fact]
    public Task AnOlderAppStillReadsTheSavedRoutes() => With(TwoRelevels(true), async svc =>
    {
        var js = await svc.Query(s => s.Journeys());
        var saved = await svc.Query(s => s.FastestFromHereToSave(RoutePrefs.FastestFrom(Balanced with { Pins = [new RoutePin("Kedge Keep")] }, KeyOf(js, "MNK/DRU/SHM"), 50)));
        var older = JsonSerializer.Deserialize<OlderRoutePrefs>(JsonSerializer.Serialize(saved));
        Assert.Equal((RoutePrefs.Balanced, "Kedge Keep"), (older!.Choice, Assert.Single(older.Pins).Place));
    });

    // ---- docs/specs/off-route-both-ways.md: the notice offers the way you went, and "from here" is this relevel's only.

    private static readonly RoutePrefs FastestSaved = new() { Choice = RoutePrefs.Fastest };

    /// <summary>A (RNG/ENC/BST) plays Guk D2 to 41, then four Kedge Keep D4 crawls of 20 minutes: back at D4 since 41 for 80 minutes, at 45 now.</summary>
    private static Log BackAtD4()
    {
        var log = TwoRelevels(false);
        log.Who(36, "RNG/ENC/BST", "The Ruins of Old Guk");
        for (int lv = 36; lv < 41; lv++) log.Crawl("The Ruins of Old Guk", 2, lv, 14);
        for (int lv = 41; lv < 45; lv++) log.Crawl("Kedge Keep", 4, lv, 20);
        log.Out(45, "RNG/ENC/BST");
        return log;
    }

    private static Task<JsonNode> RouteData(TrackerService svc, RoutePrefs? saved) => svc.Query(s => JsonSerializer.SerializeToNode(s.RouteInForce(saved), PageJson.Options)!);

    /// <summary>The designer's case: Fastest saved (Guk D2 to 50), back at D4 since 41 for over an hour. Home's notice offers Most motes, in the route's own words.</summary>
    [Fact]
    public Task BackAtD4OnAD2RouteTheNoticeOffersMostMotesFromHere() => With(BackAtD4(), async svc =>
    {
        var data = await svc.Query(s => JsonSerializer.SerializeToNode(s.ReincarnationData(routes: true, route: FastestSaved), PageJson.Options)!);
        var off = data["bandHome"]?["offRoute"];
        Assert.True(off != null, "no notice after 80 minutes at D4 from 41 on a D2 route");
        Assert.Equal(41, (int)off!["sinceLevel"]!);
        Assert.Equal(RoutePrefs.MostMotes, (string?)off["offer"]);
        Assert.Equal("D2 to 50", (string?)off["routeWords"]);
    });

    /// <summary>The notice's Most motes from here: saved for this relevel with the level the run began at (the notice's), the setting unchanged, and it reads back from settings.json.</summary>
    [Fact]
    public Task MostMotesFromHereIsSavedWithItsLevelAndReadsBack() => With(BackAtD4(), async svc =>
    {
        string a = KeyOf(await svc.Query(s => s.Journeys()), "RNG/ENC/BST");
        var saved = await svc.Query(s => s.FromHereToSave(FastestSaved, RoutePrefs.MostMotes));
        Assert.Equal(new RouteFromHere(a, RoutePrefs.MostMotes, 41), Assert.Single(saved!.FromHere));
        Assert.Equal(RoutePrefs.Fastest, saved.Choice);   // the setting doesn't change
        var read = JsonSerializer.Deserialize<RoutePrefs>(JsonSerializer.Serialize(saved));   // as settings.json writes and reads it
        Assert.Equal(RoutePrefs.MostMotes, (await svc.Query(s => s.RouteAnswerFor(read))).Choice);
    });

    /// <summary>Only the notice's two offers hold from here (D3, D4): the click with another word saves nothing, and an entry written with one reads as the saved choice.</summary>
    [Fact]
    public Task OnlyFastestAndMostMotesHoldFromHere() => With(TwoRelevels(false), async svc =>
    {
        Assert.Null(await svc.Query(s => s.FromHereToSave(FastestSaved, RoutePrefs.Balanced)));
        Assert.Null(await svc.Query(s => s.FromHereToSave(FastestSaved, "")));
        string a = KeyOf(await svc.Query(s => s.Journeys()), "RNG/ENC/BST");
        var route = await RouteData(svc, FastestSaved with { FromHere = [new(a, RoutePrefs.Balanced, 36)] });
        Assert.Equal((RoutePrefs.Fastest, RoutePrefs.Fastest), ((string?)route["choice"], (string?)route["savedChoice"]));
        Assert.Null(route["fromHere"]);
    });

    /// <summary>A saved row under a from-here: the page data carries the row's switch level beside the saved choice, so Ask and Settings read the row, not the word in force.</summary>
    [Fact]
    public Task ASavedRowUnderAFromHereKeepsItsSwitchLevel() => With(TwoRelevels(false), async svc =>
    {
        string a = KeyOf(await svc.Query(s => s.Journeys()), "RNG/ENC/BST");
        var route = await RouteData(svc, new RoutePrefs { Choice = RoutePrefs.Row, SwitchLevel = 30, FromHere = [new(a, RoutePrefs.Fastest, 36)] });
        Assert.Equal((RoutePrefs.Fastest, RoutePrefs.Row, 30), ((string?)route["choice"], (string?)route["savedChoice"], (int?)route["savedSwitchLevel"]));
    });

    /// <summary>The page data's route: the choice in force, the saved choice beside it, and this relevel's "from here" (none without one), so no page works it out.</summary>
    [Fact]
    public Task TheRouteDataCarriesTheSavedChoiceAndThisRelevelsFromHere() => With(TwoRelevels(false), async svc =>
    {
        string a = KeyOf(await svc.Query(s => s.Journeys()), "RNG/ENC/BST");
        var plain = await RouteData(svc, Balanced);
        Assert.Equal((RoutePrefs.Balanced, RoutePrefs.Balanced), ((string?)plain["choice"], (string?)plain["savedChoice"]));
        Assert.Null(plain["fromHere"]);
        var route = await RouteData(svc, Balanced with { FromHere = [new(a, RoutePrefs.MostMotes, 36)] });
        Assert.Equal(RoutePrefs.MostMotes, (string?)route["choice"]);        // in force: Home's route line
        Assert.Equal(RoutePrefs.Balanced, (string?)route["savedChoice"]);     // lit on Settings and Ask
        Assert.Equal(RoutePrefs.MostMotes, (string?)route["fromHere"]?["choice"]);
        Assert.Equal(36, (int?)route["fromHere"]?["level"]);
        // The words are the engine's (D4, rule 4): every page draws these and picks none of its own.
        Assert.Equal("Most motes from 36", (string?)route["fromHere"]?["words"]);
        Assert.Equal("Balanced", (string?)route["savedName"]);
        Assert.Null(route["fastestFromHere"]);   // one name for one fact: fromHere says it
    });

    /// <summary>What 11-29 wrote (an entry with no level) and what came before it (one FastestFor, the old key) still hold, as Fastest from here with no level.</summary>
    [Fact]
    public Task AFromHereSavedBeforeItHadALevelStillHolds() => With(TwoRelevels(false), async svc =>
    {
        var js = await svc.Query(s => s.Journeys());
        var on = js.First(j => j.Trio == "RNG/ENC/BST" && !j.Done);
        string a = KeyOf(js, "RNG/ENC/BST"), oldKey = $"{on.TrioKey}@{on.Start:yyyyMMddTHHmmss}";
        foreach (var json in new[] { $$"""{"Choice":"balanced","FromHere":[{"Relevel":"{{a}}","Choice":"fastest"}]}""", $$"""{"Choice":"balanced","FastestFor":"{{oldKey}}"}""" })
        {
            var route = await RouteData(svc, JsonSerializer.Deserialize<RoutePrefs>(json));
            Assert.Equal(RoutePrefs.Fastest, (string?)route["choice"]);
            Assert.Equal(RoutePrefs.Fastest, (string?)route["fromHere"]?["choice"]);
            Assert.Null((int?)route["fromHere"]!["level"]);
            Assert.Equal("Fastest from here", (string?)route["fromHere"]!["words"]);   // D5: no level was saved, so none is shown or guessed
        }
    });

    /// <summary>Back to Like you play (Home's route line, Settings): this relevel's "from here" ends at once, a parked relevel keeps its own, and the saved choice is as it was.</summary>
    [Fact]
    public Task BackToTheSavedChoiceEndsOnlyThisRelevelsFromHere() => With(TwoRelevels(true), async svc =>
    {
        var js = await svc.Query(s => s.Journeys());
        string a = KeyOf(js, "RNG/ENC/BST"), b = KeyOf(js, "MNK/DRU/SHM");
        var back = await svc.Query(s => s.FromHereEndToSave(Balanced with { FromHere = [new(a, RoutePrefs.Fastest, 36), new(b, RoutePrefs.MostMotes, 40)] }));
        Assert.Equal(new RouteFromHere(b, RoutePrefs.MostMotes, 40), Assert.Single(back!.FromHere));
        Assert.Equal(RoutePrefs.Balanced, back.Choice);
        Assert.Equal(RoutePrefs.Balanced, (await svc.Query(s => s.RouteAnswerFor(back))).Choice);
        Assert.Null((await svc.Query(s => s.FromHereEndToSave(Balanced with { FastestFor = a })))!.FastestFor);   // the older form ends too
    });

    /// <summary>Use this route (or a choice on Settings, the tour) is a new choice: it ends every relevel's "from here", Most motes and levels included.</summary>
    [Fact]
    public void UseThisRouteEndsEveryRelevelsFromHere()
    {
        var saved = Balanced with { FastestFor = "BST/ENC/RNG@20261125T093000", FromHere = [new("BST/ENC/RNG@20261125T093000", RoutePrefs.MostMotes, 41), new("DRU/MNK/SHM@20261125T080000", RoutePrefs.Fastest, 40)] };
        var used = RoutePrefs.ToSave(saved with { Choice = RoutePrefs.MostMotes }, 50);
        Assert.Equal(RoutePrefs.MostMotes, used!.Choice);
        Assert.Empty(used.FromHere);
        Assert.Null(used.FastestFor);
    }

    /// <summary>Most motes from here on A, then a reincarnation into BRD/MAG/BER: the new relevel follows the saved choice, with no "from here".</summary>
    [Fact]
    public async Task TheNextRelevelFollowsTheSavedChoiceNotMostMotesFromHere()
    {
        RoutePrefs? saved = null;
        await With(TwoRelevels(false), async svc =>
        {
            saved = Balanced with { FromHere = [new(KeyOf(await svc.Query(s => s.Journeys()), "RNG/ENC/BST"), RoutePrefs.MostMotes, 36)] };
            Assert.Equal(RoutePrefs.MostMotes, (await svc.Query(s => s.RouteAnswerFor(saved))).Choice);   // the case: A follows Most motes from here
        });
        var log = TwoRelevels(false);
        log.Reinc(["Bard", "Magician", "Berserker"], "BRD/MAG/BER", 35, "The Ruins of Old Guk");
        log.Crawl("The Ruins of Old Guk", 2, 35, 14);
        log.Out(36, "BRD/MAG/BER");
        await With(log, async svc =>
        {
            var route = await RouteData(svc, saved);
            Assert.Equal((RoutePrefs.Balanced, RoutePrefs.Balanced), ((string?)route["choice"], (string?)route["savedChoice"]));
            Assert.Null(route["fromHere"]);
        });
    }

    /// <summary>Most motes from here on B (parked), then Fastest from here on A: back on B, B's route is Most motes from 40, as it was.</summary>
    [Fact]
    public async Task EachOpenRelevelKeepsItsOwnFromHere()
    {
        RoutePrefs? saved = null;
        await With(TwoRelevels(true), async svc =>
        {
            var js = await svc.Query(s => s.Journeys());
            string b = KeyOf(js, "MNK/DRU/SHM");
            saved = await svc.Query(s => s.FromHereToSave(Balanced with { FromHere = [new(b, RoutePrefs.MostMotes, 40)] }, RoutePrefs.Fastest));   // clicked on A
            Assert.Contains(new RouteFromHere(b, RoutePrefs.MostMotes, 40), saved!.FromHere);
            Assert.Contains(new RouteFromHere(KeyOf(js, "RNG/ENC/BST"), RoutePrefs.Fastest, 36), saved.FromHere);   // D2: A has no notice up (one crawl), so the level is the level now
            Assert.Equal(RoutePrefs.Fastest, (await svc.Query(s => s.RouteAnswerFor(saved))).Choice);
        });
        var log = TwoRelevels(true);
        log.Who(41, "MNK/DRU/SHM", "The Lake of Ill Omen");   // swapped to B
        await With(log, async svc =>
        {
            var route = await RouteData(svc, saved);
            Assert.Equal(RoutePrefs.MostMotes, (string?)route["choice"]);
            Assert.Equal(40, (int?)route["fromHere"]?["level"]);
        });
    }

    /// <summary>The engine's check bounds what settings.json holds: a level inside 1 to the cap, or none (11-29's entries).</summary>
    [Fact]
    public void AFromHereLevelOutsideTheCapIsRefused()
    {
        static RoutePrefs One(RouteFromHere e) => Balanced with { FromHere = [e] };
        const string key = "BST/ENC/RNG@20261125T093000";
        Assert.NotNull(RoutePrefs.Check(One(new(key, RoutePrefs.MostMotes, 41)), 50));
        Assert.NotNull(RoutePrefs.Check(One(new(key, RoutePrefs.Fastest)), 50));
        Assert.Null(RoutePrefs.Check(One(new(key, RoutePrefs.MostMotes, 0)), 50));
        Assert.Null(RoutePrefs.Check(One(new(key, RoutePrefs.MostMotes, 51)), 50));
    }

    /// <summary>
    /// Kunark day one: PAL/MNK/SHM sat at 50 before 12-08 and levels 50 to 55 with no reincarnation (routes-design, "Day one, a trio with no relevel").
    /// Its route runs from its level, and the relevel it plays has a key, so Fastest from here can be saved and the try is counted as played.
    /// </summary>
    [Fact]
    public Task AKunarkDayOneTrioHasARelevelTheRouteCanKeep()
    {
        var log = new Log(new DateTime(2026, 12, 7, 9, 0, 0));
        log.Who(49, "PAL/MNK/SHM", "The Ruins of Old Guk", "Froglok");
        log.Crawl("The Ruins of Old Guk", 2, 49, 14);
        log.Out(50, "PAL/MNK/SHM", "Froglok");
        log.At += 2 * 24 * 60;   // 12-09: Kunark's cap is 55
        log.Who(50, "PAL/MNK/SHM", "The Ruins of Old Guk", "Froglok");
        log.Crawl("The Ruins of Old Guk", 2, 50, 14);
        log.Out(51, "PAL/MNK/SHM", "Froglok");
        return With(log, async svc =>
        {
            var answer = await svc.Query(s => s.RouteAnswerFor(Balanced));
            Assert.Equal((51, 55), (answer.From, answer.To));                 // the case: the route is 51 to 55
            Assert.True((await svc.Query(s => s.NowFor(Balanced, true))).On);  // Home's relevel is on
            var key = await svc.Query(s => s.FastestFromHere());
            Assert.NotNull(key);                                               // and it has a key to save Fastest from here and draw the try by
            var saved = await svc.Query(s => s.FastestFromHereToSave(RoutePrefs.FastestFrom(Balanced, key, 55)));
            Assert.True((await svc.Query(s => s.RouteAnswerFor(saved))).FastestFromHere);   // and it can be saved
            Assert.True((await svc.Query(s => s.RouteInputsFor(Balanced with { Try = true }))).TryPlayed);   // the crawl past 50 is its try: none is drawn after it
        }, kunark: true);
    }

    /// <summary>The day-one relevel is Home's, not Campaign's: no run is counted for it; and a player who hasn't bought Kunark (cap 50) has none.</summary>
    [Fact]
    public async Task ADayOneRelevelIsNotACampaignRunAndANonBuyerHasNone()
    {
        static Log Day()
        {
            var log = new Log(new DateTime(2026, 12, 9, 9, 0, 0));
            log.Who(50, "PAL/MNK/SHM", "The Ruins of Old Guk", "Froglok");
            log.Crawl("The Ruins of Old Guk", 2, 50, 14);
            log.Out(51, "PAL/MNK/SHM", "Froglok");
            return log;
        }
        await With(Day(), async svc =>
        {
            Assert.NotNull(await svc.Query(s => s.FastestFromHere()));
            var json = JsonNode.Parse(JsonSerializer.Serialize(await svc.Query(s => s.ReincarnationData()), PageJson.Options))!;
            Assert.Equal("relevel", (string?)json["homeNow"]!["mode"]);
            Assert.DoesNotContain(((JsonArray)json["campaign"]!["runs"]!), r => (string?)r!["state"] is "done" or "leveling");   // the case: no run for it
        }, kunark: true);
        await With(Day(), async svc => Assert.Null(await svc.Query(s => s.FastestFromHere())));   // not bought: the cap is 50
    }

    /// <summary>
    /// A pin the player has leveled past (Castle Mistmoore D4 has numbers at 28-34; the relevel is at 40): the answer says the pin's place is behind
    /// this relevel, so Ask doesn't promise "Placed once there are numbers." for numbers that are there.
    /// </summary>
    [Fact(Skip = "draft pin-behind-you: a pin with numbers only below the route's start reads as no numbers yet")]
    public void APinYouLeveledPastSaysItIsBehindYou()
    {
        RouteCell Cell(string place, int d, int lv, double h) => new(lv, d, place, h, 20, 3, 0, 1);
        var cells = Enumerable.Range(28, 22).Select(l => Cell("The Ruins of Old Guk D2", 2, l, 0.3))
            .Concat(Enumerable.Range(28, 7).Select(l => Cell("Castle Mistmoore D4", 4, l, 0.5))).ToList();
        var inputs = new RouteInputs
        {
            From = 40,
            To = 50,
            XpByLevel = Enumerable.Repeat(1.0, 10).ToList(),
            FarmRate = 100,
            Farmed = [3, 4],
            CellsRevision = "audit",
            Cells = cells,
            Choice = RoutePrefs.Balanced,
            Pins = [new RoutePin("Castle Mistmoore")],
            FitToken = false,
        };
        var answer = RouteAnswers.RouteFor(inputs);
        var pin = Assert.Single(answer.Route.Pins);
        Assert.Null(pin.From);   // the case: not placed, though the place has numbers (below 40)
        var json = JsonNode.Parse(JsonSerializer.Serialize(pin, PageJson.Options))!;
        Assert.Equal(34, (int?)json["behindTo"]);   // the last level it has numbers for, below the route: the page says "behind you (28-35)"
    }
}
