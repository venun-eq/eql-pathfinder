using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Community;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Sharing;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;
using HK = EqlPathfinder.Engine.Tests.HistoryKeptTests;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// kunark-rehearsal (docs/specs/kunark-rehearsal.md): 12-08's night on this PC. Made-up shared crawls at 50–54 go through the
/// community job's own build (the place threshold: 2 players, 5 crawls, no player over 20%), the file every app reads, and a
/// tracker at 50 on 12-09. Below the threshold Home, Ask's route and the overlay name no place past 50; once a place passes it,
/// each names that place.
/// </summary>
public class KunarkRehearsalTests
{
    const string Place = "Plane of Fear D4";
    static readonly DateTime Played = new(2026, 12, 8, 20, 0, 0);
    static readonly RoutePrefs Balanced = new() { Choice = RoutePrefs.Balanced };

    /// <summary>A shared crawl as an app sends it: 20 kills over 30 minutes at <paramref name="level"/>, one level gained.</summary>
    static SharedCrawl Shared(int level) =>
        new("c" + Guid.NewGuid().ToString("N")[..8], "2026-12-08", 1, "crawl", "Plane of Fear", 4, "WIZ/ENC/CLR", true, "who", "Ogre", 0, level,
            level + 1, 30 * 60, true, false, null,
            Enumerable.Range(0, 20).Select(i => new CompactRow(FormattableString.Invariant($"[{i * 90},5,0,8,{level}]"))).ToList(), [], [], [],
            new SharedDamage(1000, 900, 0, new Dictionary<string, long>(), new Dictionary<string, long> { ["Fireball"] = 1000 }), new Dictionary<string, int>(),
            new SharedLoot(new Dictionary<int, int> { [5] = 4 }, new Dictionary<int, int>(), new Dictionary<int, int>(), new Dictionary<int, int>()),
            End: 0);

    /// <summary>The community file the job writes when <paramref name="players"/> each share <paramref name="each"/> crawls at every level 50–54, with the owner's rules.</summary>
    static CommunityFile FileOf(int players, int each)
    {
        var crawls = new List<PlayerCrawl>();
        for (int p = 0; p < players; p++)
            for (int L = 50; L < 55; L++)
                for (int i = 0; i < each; i++) crawls.Add(new PlayerCrawl("p" + p, Shared(L)));
        return CommunityBuilder.Build(crawls, new CommunityRules(), new DateTime(2026, 12, 9, 0, 10, 0));
    }

    static CommunityData Read(CommunityFile f) => CommunityData.Parse(JsonSerializer.Serialize(f, CommunityBuilder.Json))!;

    /// <summary>One player alone, and two with 4 crawls between them at a level, are under the threshold; two with 6 pass it.</summary>
    public static TheoryData<int, int, bool> Pools => new() { { 1, 10, false }, { 2, 2, false }, { 2, 3, true } };

    [Theory, MemberData(nameof(Pools))]
    public void TheJobPublishesAPlacePast50OnlyOnceItPassesTheThreshold(int players, int each, bool named)
    {
        var c = Read(FileOf(players, each));
        for (int L = 50; L < 55; L++)
            Assert.Equal(named, c.MinutesAt(Place, L, L + 1) != null);
    }

    /// <summary>What the player at 50 on 12-09 reads, from one tracker: the page data (Home's card, Ask's route) and the overlay.</summary>
    static async Task<(JsonNode Data, LiveSnapshot Snap)> At50(CommunityData? community)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-rehearsal-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "eqlog_Venun_oggok.txt");
        var t0 = new DateTime(2026, 12, 9, 9, 0, 0);
        string L(double min, string text) => $"[{t0.AddMinutes(min).ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {text}";
        File.WriteAllLines(file, [L(0, "[50 PAL/MNK/SHM] Venun (Froglok) ZONE: The Lake of Ill Omen")]);
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            var options = new TrackerOptions { Expansions = Expansions.All, Routes = true, Route = Balanced };
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", file, [file]), options, new FixedClock(t0.AddMinutes(3))) { Community = community };
            await svc.ImportHistoryAsync();
            svc.Start();
            var data = await svc.Query(s => (JsonNode)RoutePreviewAndUseTests.Node(PageData.Build(s, null, new CampaignPlan(),
                PageDataTests.Settings() with { Beta = true, OnBetaBuild = true }, null, t => t.RouteInForce(Balanced), Balanced)));
            var snap = await svc.Query(s => s.BuildSnapshot());
            return (data, snap);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    static bool Names(JsonNode? n) => n != null && n.ToJsonString().Contains("Plane of Fear");
    static bool OverlayNames(LiveSnapshot s) => s.Next?.Options.Any(o => o.Label.Contains("Plane of Fear")) == true;

    [Fact]
    public async Task BelowTheThresholdHomeAsksRouteAndTheOverlayNameNoPlacePast50()
    {
        var (data, snap) = await At50(Read(FileOf(2, 2)));
        Assert.Equal(55, (int)data["reinc"]!["levelCap"]!);                     // Kunark is on: the player is levelling towards 55
        Assert.NotNull(data["route"]);                                          // and the route is there to read
        Assert.False(Names(data["route"]!["legs"]), data["route"]!.ToJsonString());
        Assert.False(Names(data["reinc"]!["now"]), data["reinc"]!["now"]?.ToJsonString());   // Home draws the one answer, reinc.now (docs: engine model, pages are views)
        Assert.False(OverlayNames(snap));
    }

    [Fact]
    public async Task OnceAPlacePassesTheThresholdAsksRouteNamesItFrom50()
    {
        var (data, _) = await At50(Read(FileOf(2, 3)));
        var legs = data["route"]!["legs"]!.AsArray();
        Assert.True(legs.Count > 0, data["route"]!.ToJsonString());
        Assert.Equal(Place, (string?)legs[0]!["place"]);
        Assert.Equal(50, (int)legs[0]!["from"]!);
    }

    [Fact]
    public async Task OnceAPlacePassesTheThresholdHomesPast50CardNamesIt()
    {
        var (data, _) = await At50(Read(FileOf(2, 3)));
        Assert.Equal(Place, (string?)data["reinc"]!["now"]!["strip"]![0]!["place"]);   // Home draws the one answer, reinc.now: its first stop
    }

    [Fact]
    public async Task OnceAPlacePassesTheThresholdTheOverlayNamesIt()
    {
        var (_, snap) = await At50(Read(FileOf(2, 3)));
        Assert.True(OverlayNames(snap), JsonSerializer.Serialize(snap.Next, PageJson.Options));
    }

    // ------------------------------------------------------------------ a changed Kunark answer's re-read (history-kept, decision 8)
    // A capped player answers "not owned" to Home's question in Kunark week, which changes the caps the history was read with,
    // so the app reads the whole history again. Made-up logs only: history-kept's two finished relevels and a third begun.

    /// <summary>A day of Kunark's first week: Home asks a player at the old cap while the answer is assumed.</summary>
    static readonly DateTime KunarkWeek = Expansions.All[1].From.AddDays(1);

    /// <summary>
    /// One PC as the app runs it, on one store and one shared <see cref="TrackerOptions"/>: the saved answer (settings.json), the
    /// answer in force (App.ReapplyOwnership), a start that reads when the history is due (App.StartTracking: NeedsRebuild or no
    /// history), and a changed answer's rounds (SetKunarkChoice, RemakeForAnswerAsync, AnswerAfterRead). A loop is cut at three
    /// rounds, so it shows as three reads instead of a hung test.
    /// </summary>
    sealed class Pc(HK.Game g, PathfinderStore store) : IDisposable
    {
        public readonly TrackerOptions Options = new();
        public Dictionary<string, OwnedChoice>? Saved;
        public TrackerService? Service;
        /// <summary>Reads of the whole history started, and each progress report they gave with whether Home's line said "reading" then.</summary>
        public int Reads;
        public readonly List<(double Percent, bool Answering)> Progress = [];

        void Reapply() => Options.Expansions = TrackerService.OwnershipNow(Service, store, Saved);

        TrackerService Make() => new(store, LogDiscovery.FindCharacters(g.Logs).Single(), Options, new FixedClock(HK.Now));

        async Task ReadIfDueThenStart()
        {
            if (Service!.NeedsRebuild || !Service.HasHistory)
            {
                Reads++;
                await Service.ImportHistoryAsync(new HK.Sync(p => Progress.Add((p, Options.AnswerReading))));
            }
            Service.Start();
        }

        /// <summary>The app's start: the answer from the store and settings, a new service, and its read if one is due.</summary>
        public async Task StartAsync()
        {
            Service?.Dispose();
            Service = null;
            Reapply();
            Service = Make();
            await ReadIfDueThenStart();
        }

        /// <summary>The player answers on Home or in Settings.</summary>
        public async Task AnswerAsync(string word)
        {
            Saved = Ownership.Choose(Saved, Expansions.All[1].Name, word);
            Reapply();
            if (!Service!.NeedsRebuild) return;
            Options.AnswerReading = true;
            for (int round = 0; round < 3; round++)
            {
                Reapply();
                if (!Service.NeedsRebuild) break;
                Service.Dispose();
                Service = Make();
                await ReadIfDueThenStart();
            }
            Reapply();   // AnswerAfterRead: the line goes once nothing is due
            if (!Service.NeedsRebuild) Options.AnswerReading = false;
        }

        /// <summary>Home's Kunark question for this player at level 50 in Kunark's first week.</summary>
        public KunarkView Question => KunarkQuestion.Of(Expansions.All, Options.Expansions, KunarkWeek, 50, null, Options.AnswerReading)!;

        public void Dispose() => Service?.Dispose();
    }

    /// <summary>Read once with the answer assumed, <paramref name="tidy"/> done with Pathfinder closed, a start, then the answer "not owned".</summary>
    static async Task Rehearse(Action<HK.Game> tidy, Func<Pc, HK.Kept, Task> check)
    {
        using var g = new HK.Game();
        File.WriteAllLines(g.Live, HK.Played().Lines);
        using var store = new PathfinderStore(g.Db);
        using var pc = new Pc(g, store);
        await pc.StartAsync();
        var before = await HK.What(pc.Service!);
        Assert.True(pc.Question.Ask);   // assumed, at 50, in Kunark week: Home asks
        tidy(g);
        await pc.StartAsync();   // a start after the tidy-up and before the answer reads nothing
        Assert.Equal(1, pc.Reads);
        pc.Reads = 0;
        pc.Progress.Clear();
        await pc.AnswerAsync("notOwned");
        await check(pc, before);
    }

    /// <summary>After the answer: one read, the history as before, the question gone, nothing due; and the next start reads nothing.</summary>
    static async Task AssertAnsweredOnce(Pc pc, HK.Kept before)
    {
        Assert.Equal(1, pc.Reads);
        Assert.False(pc.Service!.NeedsRebuild);
        Assert.False(pc.Options.AnswerReading);
        Assert.False(pc.Question.Ask);
        Assert.Equal("notOwned", pc.Question.Answer);
        HK.AssertKept(before, await HK.What(pc.Service));
        pc.Reads = 0;
        await pc.StartAsync();
        Assert.Equal(0, pc.Reads);
        Assert.False(pc.Question.Ask);
        HK.AssertKept(before, await HK.What(pc.Service!));
    }

    [Fact]
    public async Task AChangedKunarkAnswerWithEveryLogInPlaceReadsTheLogsAgainOnceAndTheHistoryReadsAsBefore()
    {
        await Rehearse(_ => { }, async (pc, before) =>
        {
            Assert.True(pc.Progress.Count > 1, "the logs were read again (a kept history reports 100 once)");
            Assert.All(pc.Progress, p => Assert.True(p.Answering));   // Home's line says the answer is being read in
            Assert.Null(pc.Service!.KeptFrom);
            await AssertAnsweredOnce(pc, before);
        });
    }

    [Theory]
    [InlineData("deleted")]
    [InlineData("zipped")]
    public async Task AChangedKunarkAnswerAfterALogIsTidiedKeepsTheHistoryAndAsksAndReadsOnce(string tidied)
    {
        await Rehearse(g =>
        {
            if (tidied == "zipped")
                using (var zip = ZipFile.Open(Path.Combine(g.Logs, "eqlog_Venun_oggok.zip"), ZipArchiveMode.Create))
                    zip.CreateEntryFromFile(g.Live, "eqlog_Venun_oggok.txt");
            File.Delete(g.Live);
            HK.FreshLog(g);
        }, async (pc, before) =>
        {
            Assert.Equal([(100.0, true)], pc.Progress);   // kept as read: no line read again
            await AssertAnsweredOnce(pc, before);
        });
    }
}
