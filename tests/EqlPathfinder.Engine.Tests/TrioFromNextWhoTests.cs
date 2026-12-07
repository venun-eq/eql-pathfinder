using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Combat;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Sharing;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/trio-from-next-who.md (report #49): a relevel starts where it started, even when /who comes later. The pages and the meter
/// read the fill-back (<c>PlayFacts.From(..., forPages: true)</c>); what is sent reads the default and stays exactly as it was. Visits are
/// built by hand as the tracker opens them: a loadout no /who named is "unmet" (the class change right after a reincarnation marks it so).
/// </summary>
public sealed class TrioFromNextWhoTests
{
    static readonly DateTime Day = new(2026, 12, 1);
    static readonly DateTime Born = Day.AddHours(2).AddMinutes(45).AddSeconds(31);
    static int _id;
    const string Trio = "PAL/ROG/BER";

    static DateTime At(int h, int m = 0) => Day.AddHours(h).AddMinutes(m);

    static Visit V(DateTime start, int from, int to, string? trio = null, bool unmet = true, int slot = 3, bool openWorld = false) => new()
    {
        Id = $"t-{++_id}",
        Zone = openWorld ? "West Commonlands" : "Befallen 1 (Awakened)",
        BaseZone = openWorld ? "West Commonlands" : "Befallen",
        Difficulty = openWorld ? null : 1,
        OpenWorld = openWorld,
        Start = start,
        ActiveSeconds = 600,
        Closed = true,
        Completed = !openWorld,
        Trio = trio,
        TrioConfirmed = trio != null && !unmet,
        TrioFrom = unmet ? "unmet" : null,
        Race = trio != null ? "High Elf" : null,
        Slot = slot,
        LevelStart = from,
        LevelEnd = to,
        Kills = 60,
    };

    /// <summary>High Elf PAL/ROG/BER reincarnate at 02:45:31 in slot 3 (named by the lines), the class change 3 s later.</summary>
    static EngineState Reincarnated(params LoadoutStint[] more)
    {
        var r = new Roster();
        r.Race("High Elf").Seen.Add(Born.AddSeconds(-1));
        foreach (var c in new[] { "PAL", "ROG", "BER" }) { var i = r.Class(c); i.Seen.Add(Born); i.Level = 18; }
        var s = new EngineState { Roster = r };
        s.Stints.Add(new LoadoutStint(Born, 3, Trio));
        s.Stints.Add(new LoadoutStint(Born.AddSeconds(3), 3, null));
        s.Stints.AddRange(more);
        return s;
    }

    /// <summary>Report #49: crawls 1 to 15 with no /who, the /who at 15, on to 18.</summary>
    static List<Visit> Report49() =>
    [
        V(At(14, 24), 1, 5), V(At(14, 34), 5, 7), V(At(14, 41), 7, 7, openWorld: true), V(At(14, 46), 7, 12), V(At(15, 1), 12, 15),
        V(At(15, 24), 15, 17, Trio, unmet: false), V(At(15, 35), 17, 18, Trio, unmet: false),
    ];

    static PlayFacts Pages(List<Visit> visits, EngineState s) => PlayFacts.From(visits, s, null, null, forPages: true);

    static string? KeyOf(PlayFacts f, Visit v) => f.Trio(v.Id).Trio is { } t ? ClassNames.TrioKey(t) : null;

    // ---- the pages

    [Fact]
    public void HistoryEveryRelevelStartsAtOne()
    {
        var s = Reincarnated();
        var visits = Report49();
        var o = new TrackerOptions();
        var today = TrioRelevels.Of(PlayFacts.From(visits, s), s, o);
        var now = TrioRelevels.Of(Pages(visits, s), s, o);
        Assert.DoesNotContain(today, r => r.From == 1 && r.TrioKey == ClassNames.TrioKey(Trio));   // the cause: today it starts at 15
        var row = Assert.Single(now, r => r.TrioKey == ClassNames.TrioKey(Trio));
        Assert.Equal((1, 18), (row.From, row.To));
        Assert.Equal(visits.Select(v => v.Id), row.CrawlIds.Concat(visits.Where(v => v.OpenWorld).Select(v => v.Id)).OrderBy(id => visits.FindIndex(v => v.Id == id)));
        Assert.True(row.ActiveHours > 0.5);   // the hours before the /who count
    }

    [Fact]
    public void HomesVerdictRunsFromTheFirstLevel()
    {
        var s = Reincarnated();
        var visits = Report49();
        var j = Assert.Single(Journeys.Build(Pages(visits, s), s, new TrackerOptions()), j => j.TrioKey == ClassNames.TrioKey(Trio));
        Assert.Equal((1, 18), (j.LevelFrom, j.LevelNow));
        var home = HomeState.Of(18, Trio, "High Elf", 50, s.Roster, [j], []);
        Assert.Equal(Trio, home.Now?.Trio);
    }

    [Fact]
    public void PlanLevelingStartsAtOne()
    {
        var s = Reincarnated();
        var visits = Report49();
        var o = new TrackerOptions();
        var facts = Pages(visits, s);
        var data = RelevelWords.Of(new PlanMade(1, 48, "going"), 50, Trio, TrioRelevels.Of(facts, s, o), TrioRelevels.Members(facts, s, o), s.Roster);
        var line = Assert.Single(data.Trios, l => ClassNames.TrioKey(l.Trio) == ClassNames.TrioKey(Trio));
        var before = TrioRelevels.Of(PlayFacts.From(visits, s), s, o);
        Assert.Equal(1, Assert.Single(TrioRelevels.Of(facts, s, o), r => r.TrioKey == ClassNames.TrioKey(Trio)).From);
        Assert.NotEqual(1, before.Where(r => r.TrioKey == ClassNames.TrioKey(Trio)).Select(r => r.From).DefaultIfEmpty(0).Min());
        Assert.True(line.Now);
    }

    // ---- the meter

    [Fact]
    public void TheMeterKnowsTheLoadoutBetweenAFullReincarnationAndTheFirstWho()
    {
        var s = Reincarnated();
        var visits = new List<Visit> { V(At(14, 24), 1, 5), V(At(14, 34), 5, 7) };   // no /who yet
        var ctx = new FightContext { Timeline = Pages(visits, s).Timeline(s.Stints) };
        Assert.False(ctx.NotKnownAt(At(14, 30)));
        Assert.True(new FightContext { Timeline = PlayFacts.From(visits, s).Timeline(s.Stints) }.NotKnownAt(At(14, 30)));   // sent/old answer: not known
    }

    [Fact]
    public void TheMeterStaysNotKnownAfterASwapUntilAWho()
    {
        var s = Reincarnated(new LoadoutStint(At(16), 5, null));   // swapped to slot 5, never met
        var visits = new List<Visit> { V(At(16, 5), 1, 3, slot: 5), V(At(16, 20), 3, 4, slot: 5) };
        var ctx = new FightContext { Timeline = Pages(visits, s).Timeline(s.Stints) };
        Assert.True(ctx.NotKnownAt(At(16, 10)));
        Assert.All(visits, v => Assert.Null(Pages(visits, s).Trio(v.Id).Trio));
    }

    // ---- never across a swap

    [Fact]
    public void ASwapAndThenAWhoNamesOneRelevelFromTheSwapOn()
    {
        var s = Reincarnated(new LoadoutStint(At(16), 5, null), new LoadoutStint(At(17, 30), 5, "CLR/MNK/ROG"));
        s.Roster.Race("Erudite").Seen.Add(At(15));
        foreach (var c in new[] { "CLR", "MNK" }) { var i = s.Roster.Class(c); i.Seen.Add(At(15)); i.Level = 1; }
        s.Roster.Class("ROG").Seen.Add(At(15));
        var visits = new List<Visit>
        {
            V(At(16, 5), 1, 3, slot: 5), V(At(16, 40), 3, 5, slot: 5), V(At(17, 31), 5, 7, "CLR/MNK/ROG", unmet: false, slot: 5),
        };
        var o = new TrackerOptions();
        var key = ClassNames.TrioKey("CLR/MNK/ROG");
        var rows = TrioRelevels.Of(Pages(visits, s), s, o).Where(r => r.TrioKey == key).ToList();
        Assert.Equal(1, Assert.Single(rows).From);
        Assert.Equal(5, Assert.Single(TrioRelevels.Of(PlayFacts.From(visits, s), s, o), r => r.TrioKey == key).From);   // today it starts at the /who
    }

    [Fact]
    public void ASwapBetweenTwoUnmetStretchesStopsTheFillBack()
    {
        var s = Reincarnated(new LoadoutStint(At(16), 5, null), new LoadoutStint(At(17), 6, null), new LoadoutStint(At(18, 30), 6, "CLR/MNK/ROG"));
        var first = V(At(16, 5), 1, 3, slot: 5);
        var second = V(At(17, 5), 3, 5, slot: 6);
        var third = V(At(18, 31), 5, 7, "CLR/MNK/ROG", unmet: false, slot: 6);
        var f = Pages([first, second, third], s);
        Assert.Null(f.Trio(first.Id).Trio);   // the earlier stretch does not cross the swap to the /who of the later one
        Assert.Equal(ClassNames.TrioKey("CLR/MNK/ROG"), KeyOf(f, second));
    }

    [Fact]
    public void ALoadoutChangedAgainBeforeTheWhoIsNotFilled()
    {
        // The same slot, its classes changed again after the first stretch: the /who is the new classes'.
        var s = Reincarnated(new LoadoutStint(At(16), 5, null), new LoadoutStint(At(17), 5, null), new LoadoutStint(At(18, 30), 5, "CLR/MNK/ROG"));
        var first = V(At(16, 5), 1, 3, slot: 5);
        var second = V(At(17, 5), 3, 5, slot: 5);
        var third = V(At(18, 31), 5, 7, "CLR/MNK/ROG", unmet: false, slot: 5);
        var f = Pages([first, second, third], s);
        Assert.Null(f.Trio(first.Id).Trio);
        Assert.Equal(ClassNames.TrioKey("CLR/MNK/ROG"), KeyOf(f, second));
    }

    [Fact]
    public void AGapInTheLevelsStopsTheFillBack()
    {
        var s = Reincarnated(new LoadoutStint(At(16), 5, null), new LoadoutStint(At(17, 30), 5, "CLR/MNK/ROG"));
        var jump = V(At(16, 5), 1, 3, slot: 5);
        var who = V(At(17, 31), 9, 10, "CLR/MNK/ROG", unmet: false, slot: 5);
        Assert.Null(Pages([jump, who], s).Trio(jump.Id).Trio);
        // No gap is allowed: one level skipped (3 to 5) stops it too.
        var near = V(At(16, 6), 1, 3, slot: 5);
        var oneOff = V(At(17, 32), 5, 6, "CLR/MNK/ROG", unmet: false, slot: 5);
        Assert.Null(Pages([near, oneOff], s).Trio(near.Id).Trio);
    }

    [Fact]
    public void AnOpenWorldVisitWithAGapBetweenStopsTheFillBack()
    {
        _id = 0;
        // No burst in the roster: only the next /who can name these visits, so only the run of levels decides.
        var noBurst = new EngineState { Roster = new Roster() };
        noBurst.Stints.Add(new LoadoutStint(Born.AddSeconds(3), 3, null));
        var visits = Report49();
        Assert.Equal(Trio, Pages(visits, noBurst).Trio(visits[0].Id).Trio);   // the 7 to 7 open-world visit runs on
        var gap = Report49();
        var ow = gap.Single(v => v.OpenWorld);
        ow.LevelStart = 8; ow.LevelEnd = 9;   // a ding the instance pass cannot see: 7 to 8 is a gap
        Assert.Null(Pages(gap, noBurst).Trio(gap[0].Id).Trio);
    }

    /// <summary>
    /// What is sent reads SentFacts, through a TrackerService: crawls before the /who still go as source "none" while the pages fill them in.
    /// </summary>
    [Fact]
    public async Task SharePayloadSendsTheReportShapeAsItWas()
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-trio-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "eqlog_Venun_oggok.txt");
        var t = new DateTime(2026, 12, 1, 14, 0, 0);
        var lines = new List<string>();
        void L(string text) => lines.Add($"[{t.ToString("ddd MMM dd HH:mm:ss yyyy", System.Globalization.CultureInfo.InvariantCulture)}] {text}");
        L("You have gained the ability \"Race Reincarnation: High Elf\" at a cost of 0 ability points.");
        foreach (var c in new[] { "Paladin", "Rogue", "Berserker" }) L($"You have gained the ability \"Class Reincarnation: {c}\" at a cost of 0 ability points.");
        var born = t;
        t = t.AddMinutes(1);
        for (int lv = 1; lv < 15; lv++)
        {
            L("You have entered Befallen 1 (Awakened)."); t = t.AddMinutes(1);
            for (int k = 0; k < 6; k++) { L("You gain experience! (10.000%)"); L("You have slain a skeleton!"); t = t.AddMinutes(1); }
            L($"You have gained a level! Welcome to level {lv + 1}!"); t = t.AddMinutes(1);
            L("You have completed the Dungeon Crawl and earned reward loot!"); t = t.AddMinutes(1);
            L("You have entered Befallen."); t = t.AddMinutes(1);
        }
        L("[15 PAL/ROG/BER] Venun (High Elf) ZONE: Befallen"); t = t.AddMinutes(1);
        for (int lv = 15; lv < 17; lv++)
        {
            L("You have entered Befallen 1 (Awakened)."); t = t.AddMinutes(1);
            for (int k = 0; k < 6; k++) { L("You gain experience! (10.000%)"); L("You have slain a skeleton!"); t = t.AddMinutes(1); }
            L($"You have gained a level! Welcome to level {lv + 1}!"); t = t.AddMinutes(1);
            L("You have completed the Dungeon Crawl and earned reward loot!"); t = t.AddMinutes(1);
        }
        File.WriteAllLines(file, lines);
        try
        {
            using var store = new EqlPathfinder.Engine.Storage.PathfinderStore(Path.Combine(dir, "t.db"));
            store.AddLoadoutEvent("Venun_oggok", born.AddMinutes(-1), "swap", 3);
            store.AddLoadoutEvent("Venun_oggok", born.AddSeconds(3), "classes", 3);
            using var svc = new EqlPathfinder.Engine.Live.TrackerService(store, new EqlPathfinder.Engine.IO.CharacterLogs("Venun", "oggok", file, [file]), new TrackerOptions(), new FixedClock(t.AddMinutes(3)));
            await svc.ImportHistoryAsync();
            svc.Start();
            var p = await svc.Query(s => s.SharePayload("test", new byte[16]));
            var before = p.Crawls.Where(c => c.Trio == null).ToList();
            Assert.NotEmpty(before);
            Assert.All(before, c => Assert.Equal("none", c.TrioSource));
            var relevel = Assert.Single(p.Relevels, r => r.Trio == ClassNames.TrioKey(Trio));
            Assert.Equal(15, relevel.LevelFrom);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    static SharePayload Sent(List<Visit> visits, EngineState s) =>
        ShareBuilder.Build("1.0", "oggok", "Venun_oggok", new byte[16], visits, Journeys.Build(PlayFacts.From(visits, s), s, new TrackerOptions()), [], [], s, new TrackerOptions());

    static string Units(SharePayload p)
    {
        return string.Join("\n", ShareUnits.From(p).Select(u => u.Kind + ":" + u.Id + ":" + u.Hash));
    }

    const string Report49Units = """
reincarnation:923d2880a83af07285da:474d2dc72eb461178cf7133a
reincarnation:fc8502ff1770198c70b3:8154460290c7e51270d2055f
reincarnation:7720e673e4b7f0950583:66df4ddcd2a46f279328a682
reincarnation:cc009fe05981dd217174:91d749f26f15795be505172e
crawl:8da4e79566bf9e24ce98:43b2ae01a8ce34f2f585364f
crawl:3a20e254b14c77fe2cb7:7ad3586d906ecf682289401f
crawl:a55979317ddd3eba5a87:2fc027e3a30ef464bfdc2a10
crawl:288ba4fe7888383713e4:6320859d56fc6ba64b200449
crawl:1bbd8ff6bbfc5bec1688:c88664e844e38b94333ed3b6
crawl:11b1517aa7f22e1e12ee:f306182051795562b32acee3
relevel:ad969574baa1a78d8bfe:eeb31c3b9e84b8023ae86a13
""";
    const string SwapUnits = """
reincarnation:923d2880a83af07285da:474d2dc72eb461178cf7133a
reincarnation:fc8502ff1770198c70b3:8154460290c7e51270d2055f
reincarnation:7720e673e4b7f0950583:66df4ddcd2a46f279328a682
reincarnation:cc009fe05981dd217174:91d749f26f15795be505172e
crawl:b232b8598f2627b9a6bb:80a22ba8fd939d272fedce96
crawl:8f564ed161921466cbc0:f234eda81c4541dcb50d3680
crawl:40d5c56e3094879267de:b2060af3c6c9afb3ab7d44ab
""";
}
