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
/// owned-facts-agree (docs/specs/owned-facts-agree.md): a fact the player reads in two places is one value. Two made-up evenings go
/// through the code the app runs (the tracker, <see cref="TrackerService.BuildSnapshot"/>, <see cref="PageData.Build"/>), and for each
/// fact every place that shows or uses it is read and compared exactly. A fact another row is fixing is in <see cref="Known"/>
/// with that row's name: it is expected to disagree, and the test fails when it starts to agree, so that row turns it on.
/// How to add a fact: docs/model.md, "One test for every fact".
/// </summary>
public class OwnedFactsAgreeTests
{
    /// <summary>One place a fact is read: where, and the value as written (a number to its exact digits, or a word).</summary>
    internal sealed record Reading(string Where, string? Value);

    /// <summary>What an evening gives: the page data as the window builds it on the beta, and the overlay's snapshot, both as JSON.</summary>
    internal sealed class Evening(JsonNode data, JsonNode snap)
    {
        public JsonNode Data { get; } = data;
        public JsonNode Snap { get; } = snap;
        /// <summary>Every relevel as <see cref="TrioRelevels"/> works it out (the History rows' source), read straight off the tracker.</summary>
        public IReadOnlyList<TrioRelevel> Relevels { get; init; } = [];
        /// <summary>What the trio on is as the tracker works it out (<c>Tracker.TrioState()</c>): sure, bestEffort or unknown.</summary>
        public string TrioState { get; init; } = "";
        /// <summary>A value off the page data (<c>d:</c>) or the overlay's snapshot (<c>s:</c>), by path: dots, and [i] into a list ([-1] the last).</summary>
        public Reading At(string where) => new(where, Read(where.StartsWith("s:") ? Snap : Data, where[2..]));
    }

    internal static string? Read(JsonNode root, string path)
    {
        JsonNode? n = root;
        foreach (var part in path.Replace("[", ".[").Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            if (n == null) return null;
            if (part[0] == '[')
            {
                int i = int.Parse(part.Trim('[', ']'), CultureInfo.InvariantCulture);
                var a = n as JsonArray;
                if (a == null || a.Count == 0) return null;
                n = i < a.Count ? a[i < 0 ? a.Count + i : i] : null;
            }
            else n = (n as JsonObject)?[part];
        }
        return n switch
        {
            null => null,
            JsonValue v when v.TryGetValue<double>(out var d) => d.ToString("R", CultureInfo.InvariantCulture),
            JsonValue v when v.TryGetValue<string>(out var s) => s,
            _ => n.ToJsonString(),
        };
    }

    // ------------------------------------------------------------------ the evenings

    private static readonly RoutePrefs Balanced = new() { Choice = RoutePrefs.Balanced };
    private static readonly DateTime KunarkNight = new(2026, 12, 9, 9, 0, 0);

    private static async Task<Evening> Build(TrackerService svc)
    {
        // One query: the loop's first turn (QueueLoadoutRows, ApplyQueued, Tick) runs before or after separate queries, so three of them could read two states.
        return await svc.Query(s =>
        {
            var snap = s.BuildSnapshot();
            var data = RoutePreviewAndUseTests.Node(PageData.Build(s, snap, new CampaignPlan(),
                PageDataTests.Settings() with { Beta = true, OnBetaBuild = true }, null, t => t.RouteInForce(Balanced), Balanced));
            return new Evening(data, JsonSerializer.SerializeToNode(snap, PageJson.Options)!) { Relevels = s.TrioRelevels(), TrioState = s.TrioNow.State };
        });
    }

    /// <summary>
    /// Evening one: route-one-answer's relevel (RNG/ENC/BST at 36 after crawls with a Reward Chest, a token round begun, so the route
    /// has runs for it), then a swap to the main and back, and a crawl at 37 with a fight in it, finished half way in with its chest.
    /// </summary>
    internal static Task Evening1(Func<Evening, Task> body) => RouteOneAnswerTests.WithTheReportsRelevel(async (svc, options) =>
    {
        options.Routes = true;
        options.Route = Balanced;
        await body(await Build(svc));
    }, EveningOneAfter());

    private static string[] EveningOneAfter()
    {
        var after = new List<string>
        {
            "[50 PAL/MNK/SHM] Venun (Froglok) ZONE: The Lake of Ill Omen",   // the swap to the main
            // and back, with no /who: the next crawl begins on the main's line, and its trio shows only in the /who inside it
            "You have gained a level! Welcome to level 37!",   // a ding outside a crawl: the bar is known again
            "You have entered Kedge Keep 2 (Refined).",
        };
        for (int k = 0; k < 10; k++)
        {
            if (k == 2) after.Add("[37 RNG/ENC/BST] Venun (Ogre) ZONE: Kedge Keep");   // the /who that says who is playing
            after.Add("You crush a dread guard for 50 points of damage.");   // the meter's fight, and the tracker's damage
            after.Add("You gain experience! (5.000%)");
            after.Add("~You have slain a dread guard!");   // the same second as its XP line, as the game writes it
        }
        after.Add("You have completed the Dungeon Crawl and earned reward loot!");
        after.Add("You looted 3 Mote of Major Potential from Reward Chest and stored it in your currency");   // the chest's XP is 20% of the crawl's kills
        after.Add("~You gained reward experience from the Dungeon Crawl!");   // its XP line: the place counts it, an estimate until a ding sizes it
        after.Add("You have entered The Lake of Ill Omen.");
        return [.. after];
    }

    /// <summary>
    /// Evening two: Kunark's first night. The cap is 55; PAL/MNK/SHM at 50 plays a crawl (the bar it keeps), dings to 51 and starts another,
    /// with no community numbers yet.
    /// </summary>
    internal static async Task Evening2(Func<Evening, Task> body)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-owned-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "eqlog_Venun_oggok.txt");
        var lines = new List<string>();
        double at = 0;
        void L(string text) => lines.Add($"[{KunarkNight.AddMinutes(at).ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {text}");
        L("[50 PAL/MNK/SHM] Venun (Froglok) ZONE: The Lake of Ill Omen"); at += 1;
        L("You have entered The Ruins of Old Guk 2 (Refined).");
        for (int k = 0; k < 20; k++) { at += 0.7; L("You gain experience! (5.000%)"); L("You have slain a dread guard!"); }
        L("You have gained a level! Welcome to level 51!"); at += 0.5;
        L("You have completed the Dungeon Crawl and earned reward loot!"); at += 2;
        L("You have entered The Lake of Ill Omen."); at += 1;
        L("[51 PAL/MNK/SHM] Venun (Froglok) ZONE: The Lake of Ill Omen"); at += 1;
        L("You have entered The Ruins of Old Guk 2 (Refined).");
        for (int k = 0; k < 6; k++) { at += 0.7; L("You gain experience! (5.000%)"); L("You have slain a dread guard!"); }
        File.WriteAllLines(file, lines);
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            var options = new TrackerOptions { Expansions = Expansions.All, Routes = true, Route = Balanced };
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", file, [file]), options, new FixedClock(KunarkNight.AddMinutes(at + 1)));
            await svc.ImportHistoryAsync();
            svc.Start();
            await body(await Build(svc));
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    /// <summary>
    /// Evening three (report #49): a reincarnation (High Elf PAL/ROG/BER), a class change 3 s later with no /who, 14 crawls, and only then the first /who
    /// (at 15), then two more crawls. Where the relevel starts, and which trio played the crawls before the /who, is read in every place.
    /// </summary>
    internal static async Task Evening3(Func<Evening, Task> body)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-owned-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "eqlog_Venun_oggok.txt");
        var t = new DateTime(2026, 12, 1, 14, 0, 0);
        var lines = new List<string>();
        void L(string text) => lines.Add($"[{t.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {text}");
        L("You have gained the ability \"Race Reincarnation: High Elf\" at a cost of 0 ability points.");
        foreach (var c in new[] { "Paladin", "Rogue", "Berserker" }) L($"You have gained the ability \"Class Reincarnation: {c}\" at a cost of 0 ability points.");
        var born = t;
        t = t.AddMinutes(1);
        void Crawl(int lv)
        {
            L("You have entered Befallen 1 (Awakened)."); t = t.AddMinutes(1);
            for (int k = 0; k < 6; k++) { L("You gain experience! (10.000%)"); L("You have slain a skeleton!"); t = t.AddMinutes(1); }
            L($"You have gained a level! Welcome to level {lv + 1}!"); t = t.AddMinutes(1);
            L("You have completed the Dungeon Crawl and earned reward loot!"); t = t.AddMinutes(1);
            L("You have entered Befallen."); t = t.AddMinutes(1);
        }
        for (int lv = 1; lv < 15; lv++) Crawl(lv);
        L("[15 PAL/ROG/BER] Venun (High Elf) ZONE: Befallen"); t = t.AddMinutes(1);
        for (int lv = 15; lv < 17; lv++) Crawl(lv);
        File.WriteAllLines(file, lines);
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            store.AddLoadoutEvent("Venun_oggok", born.AddMinutes(-1), "swap", 3);
            store.AddLoadoutEvent("Venun_oggok", born.AddSeconds(3), "classes", 3);
            var options = new TrackerOptions { Routes = true, Route = Balanced };
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", file, [file]), options, new FixedClock(t.AddMinutes(3)));
            await svc.ImportHistoryAsync();
            svc.Start();
            await body(await Build(svc));
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    /// <summary>
    /// Evening four (one-xp-model): the day before Kunark, a /who at 50 with no ding in the log (the bar is a floor), then a crawl and its chest in progress.
    /// Level 50's bar is read in every place.
    /// </summary>
    internal static async Task Evening4(Func<Evening, Task> body)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-owned-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "eqlog_Venun_oggok.txt");
        var day = new DateTime(2026, 12, 5, 9, 0, 0);
        var lines = new List<string>();
        double at = 0;
        void L(string text) => lines.Add($"[{day.AddMinutes(at).ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {text}");
        L("[50 PAL/MNK/SHM] Venun (Froglok) ZONE: The Lake of Ill Omen"); at += 1;
        L("You have entered The Ruins of Old Guk 2 (Refined).");
        for (int k = 0; k < 8; k++) { at += 0.7; L("You gain experience! (2.000%)"); L("You have slain a dread guard!"); }
        L("You have completed the Dungeon Crawl and earned reward loot!"); at += 0.2;
        L("You gained reward experience from the Dungeon Crawl!"); at += 2;
        L("You have entered The Lake of Ill Omen."); at += 1;
        L("You have entered The Ruins of Old Guk 2 (Refined).");
        for (int k = 0; k < 3; k++) { at += 0.7; L("You gain experience! (2.000%)"); L("You have slain a dread guard!"); }
        File.WriteAllLines(file, lines);
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            var options = new TrackerOptions { Expansions = Expansions.All, Routes = true, Route = Balanced };
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", file, [file]), options, new FixedClock(day.AddMinutes(at + 1)));
            await svc.ImportHistoryAsync();
            svc.Start();
            await body(await Build(svc));
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    // ------------------------------------------------------------------ the facts

    [Flags]
    public enum On { One = 1, Two = 2, Both = 3, Three = 4, Four = 8 }

    /// <summary>A fact's readers, and the evenings it is read on (a reader that shows nothing on an evening is left out of that evening's comparison).</summary>
    internal sealed record Fact(string Name, On On, Func<Evening, IEnumerable<Reading>> ReadAt);

    /// <summary>A level and what is gained in it (a percent, or levels when <paramref name="per"/> is 1) as one place.</summary>
    private static string? Place(JsonNode root, string levelPath, string gainPath, double per = 100) =>
        Read(root, levelPath) is { } l && Read(root, gainPath) is { } p
            ? (double.Parse(l, CultureInfo.InvariantCulture) + double.Parse(p, CultureInfo.InvariantCulture) / per).ToString("R", CultureInfo.InvariantCulture) : null;

    /// <summary>The trio of the journey a visit falls in, as Journeys worked it out: the latest reincarnation at or before the visit's start.</summary>
    private static Reading JourneyTrioOf(Evening e, int visit)
    {
        var at = DateTime.Parse(Read(e.Data, $"history[{visit}].start")!, CultureInfo.InvariantCulture);
        var j = e.Data["reinc"]!["journeys"]!.AsArray().Where(x => DateTime.Parse((string)x!["reincarnated"]!, CultureInfo.InvariantCulture) <= at)
            .OrderByDescending(x => DateTime.Parse((string)x!["reincarnated"]!, CultureInfo.InvariantCulture)).FirstOrDefault();
        return new("d:reinc.journeys[the one holding the visit].trio", (string?)j?["trio"]);
    }

    /// <summary>A visit's trio, "(none)" when the visit has none: a visit with no trio is a different answer from the journey that holds it.</summary>
    private static Reading TrioOf(Evening e, string where) => e.At(where) is { Value: null } r ? r with { Value = "(none)" } : e.At(where);

    private static string Legs(JsonNode? legs) =>
        string.Join(" / ", (legs?.AsArray() ?? []).Select(l => $"{l!["place"]} {l["from"]}-{l["to"]} run:{l["run"]}"));

    private static string? Oldest(JsonNode root, string field) => Read(root, $"history[-1].{field}");

    internal static readonly Fact[] Facts =
    [
        // Report #49: the crawls between a reincarnation and the first /who. The oldest visit (history[-1]) is the relevel's first crawl, at level 1.
        new("where the relevel starts (its first level)", On.Three, e => [
            e.At("d:reinc.journeys[0].levelFrom"), e.At("d:history[-1].levelStart"),
            new("TrioRelevels.From", e.Relevels.OrderBy(r => r.Start).FirstOrDefault()?.From.ToString(CultureInfo.InvariantCulture)),
            new("TrioRelevels.Levelings[0].From", e.Relevels.OrderBy(r => r.Start).FirstOrDefault()?.Curve.FirstOrDefault()?.Level.ToString("R", CultureInfo.InvariantCulture)),
        ]),
        new("which trio played the crawls before the first /who", On.Three, e => [
            TrioOf(e, "d:history[-1].trio"), TrioOf(e, "d:history[-2].trio"), TrioOf(e, $"d:history[{e.Snap["recent"]!.AsArray().Count - 1}].trio"), TrioOf(e, "s:recent[-1].trio"), JourneyTrioOf(e, -1),
            new("TrioRelevels.Trio", e.Relevels.OrderBy(r => r.Start).FirstOrDefault()?.Trio),
        ]),
        new("when the relevel starts", On.Three, e => [
            new("d:reinc.journeys[0].start", Read(e.Data, "reinc.journeys[0].start")),
            new("TrioRelevels.Start", e.Relevels.OrderBy(r => r.Start).FirstOrDefault()?.Start.ToString("s", CultureInfo.InvariantCulture)),
            new("d:history[-1].start", Read(e.Data, "history[-1].start")),
        ]),
        new("the place inside the level", On.Both, e => [
            e.At("d:reinc.journeyRaces.now.now.level"), e.At("d:reinc.journeys[0].curve[-1].level"),
            new("s:level + levelPercent / 100", Place(e.Snap, "level", "levelPercent")),
            new("d:snapshot.level + levelPercent / 100", Place(e.Data, "snapshot.level", "snapshot.levelPercent")),
        ]),
        // The made-up log: the crawl at 37 is 10 kills of 5% (0.5), then its Reward Chest, which is 20% of the crawl's kill XP (0.1 of a level),
        // opened before any ding: the game's bar is at 60%. The place and the visit's levels both count the chest (chest-xp-in-the-level).
        new("the place after a Reward Chest", On.One, e => [
            new("s:level + levelPercent / 100", Place(e.Snap, "level", "levelPercent")),
            new("d:snapshot.level + levelPercent / 100", Place(e.Data, "snapshot.level", "snapshot.levelPercent")),
            new("d:history[0].levelStart + levelsGained", Place(e.Data, "history[0].levelStart", "history[0].levelsGained", 1)),
            e.At("d:reinc.journeyRaces.now.now.level"), e.At("d:reinc.journeys[0].curve[-1].level"),
            new("reference: 37 + 50% of kills + the chest's 20% of them", "37.6"),
        ]),
        new("the levels the last visit gained", On.One, e => [
            e.At("s:next.last.levelsGained"), e.At("s:recent[0].levelsGained"), e.At("d:history[0].levelsGained"), e.At("d:snapshot.recent[0].levelsGained"),
            new("reference: 50% of kills + the chest's 20% of them", "0.6"),
        ]),
        // Each relevel's last crawl (49): the visit's own trio, the overlay's list of recent visits, and the journey that holds it.
        new("which trio played the last crawl of the MNK/DRU/SHM relevel", On.One, e => [
            TrioOf(e, "d:history[2].trio"), TrioOf(e, "s:recent[2].trio"), JourneyTrioOf(e, 2),
        ]),
        new("which trio played the last crawl of the WAR/CLR/PAL relevel", On.One, e => [
            TrioOf(e, "d:history[17].trio"), JourneyTrioOf(e, 17),
        ]),
        new("the route's first place", On.Both, e => [
            e.At("d:route.legs[0].place"), e.At("d:reinc.bandHome.toGo.stops[0].place"), e.At("d:reinc.now.first[0].place"),
            e.At("d:reinc.now.strip[0].place"), e.At("s:ahead[0].place"),
        ]),
        new("the route's then", On.One, e => [
            e.At("d:route.legs[1].place"), e.At("d:reinc.bandHome.toGo.stops[1].place"), e.At("d:reinc.now.strip[1].place"), e.At("s:ahead[1].place"),
        ]),
        new("the route's legs (place, levels, run)", On.One, e => [
            new("d:route.legs", Legs(e.Data["route"]?["legs"])),
            new("d:reinc.bandHome.toGo.stops", Legs(e.Data["reinc"]?["bandHome"]?["toGo"]?["stops"])),
        ]),
        new("the hours to the cap", On.Both, e => [
            e.At("d:route.hours"), e.At("d:reinc.bandHome.toGo.hours"), e.At("d:reinc.now.hours"),
            e.At("d:reinc.journeys[0].etaHours"), e.At("s:journey.etaHours"),
        ]),
        new("the level cap", On.Both, e => [
            e.At("d:reinc.levelCap"), e.At("d:reinc.homeNow.cap"), e.At("d:route.to"), e.At("s:journey.cap"), e.At("d:reinc.home.levelCap"),
        ]),
        // The usual kill speed and its runs are not here: d:snapshot.* is the s: snapshot itself, so they had one reader (meter-usual-this-trio).
        // Per-character XP: the page's and the overlay's number says "≈" or asks for a /who by this one state.
        new("whether the trio on is sure, a best guess or unknown", On.Three | On.Both, e => [
            e.At("d:reinc.trioNow.state"), e.At("s:trioNow.state"), new("Tracker.TrioState().State", e.TrioState),
        ]),
        // one-xp-model: at the cap Home's card, the overlay's level row and the page's copy of the snapshot all read the model's one bar.
        new("level 50's bar", On.Four, e => [
            e.At("d:reinc.homeNow.capFill.bar"), e.At("s:levelPercent"), e.At("d:snapshot.levelPercent"),
        ]),
        new("which trio played", On.Both, e => [
            e.At("s:trio"), e.At("s:journey.trio"), e.At("s:current.trio"), e.At("s:next.last.trio"), e.At("d:reinc.currentTrio"), e.At("d:reinc.homeNow.now.trio"),
            e.At("d:reinc.journeys[0].trio"), e.At("d:history[0].trio"), e.At("d:snapshot.trio"), e.At("d:reinc.home.trio"), e.At("d:reinc.homeKind.trio"),
        ]),
    ];

    /// <summary>
    /// The reader (its <see cref="Reading.Where"/>) of a fact that is expected to differ from the others today, by evening and fact, with the row that fixes it.
    /// Every other reader of the fact must still agree, and the listed one must still differ; the test fails when it does not ("remove it from the list"
    /// is that row's step). A new disagreement this test finds goes here with the reason "found by owned-facts-agree, unowned".
    /// </summary>
    internal static readonly Dictionary<(On, string, string), string> Known = new()
    {
        // History and the overlay's list give the relevel's last crawl no trio; Journeys puts it inside the relevel's trio.
        [(On.One, "which trio played the last crawl of the MNK/DRU/SHM relevel", "d:reinc.journeys[the one holding the visit].trio")] = "one-trio-timeline",
        [(On.One, "which trio played the last crawl of the WAR/CLR/PAL relevel", "d:reinc.journeys[the one holding the visit].trio")] = "one-trio-timeline",
        // Two readers of one visit's trio: the overlay's recent list reads the stored Visit.Trio (TrackerService.Snapshots.cs:72); History reads the
        // page-time trio (Queries.cs:102), as do Journeys and TrioRelevels. A crawl before the first /who has the trio on History and none on the overlay.
        [(On.Three, "which trio played the crawls before the first /who", "s:recent[-1].trio")] = "one-trio-timeline",
    };

    public static TheoryData<On, string> Pairs()
    {
        var d = new TheoryData<On, string>();
        foreach (var f in Facts)
            foreach (var n in new[] { On.One, On.Two, On.Three, On.Four })
                if (f.On.HasFlag(n)) d.Add(n, f.Name);
        return d;
    }

    private static Task AtEvening(On n, Func<Evening, Task> body) => n == On.One ? Evening1(body) : n == On.Two ? Evening2(body) : n == On.Four ? Evening4(body) : Evening3(body);

    /// <summary>
    /// What a fact's readings say: null when they are right, else the sentence the test fails with. A reader that shows nothing is left out, and at
    /// least two must show the fact. The readers not in <paramref name="listed"/> (reader to owner row) must all agree; each listed reader must still differ from them.
    /// </summary>
    internal static string? Verdict(string fact, string evening, IReadOnlyList<Reading> readings, IReadOnlyDictionary<string, string>? listed = null)
    {
        listed ??= new Dictionary<string, string>();
        var shown = readings.Where(r => !string.IsNullOrEmpty(r.Value)).ToList();
        var all = string.Join("\n", readings.Select(r => $"  {r.Where} = {r.Value ?? "(nothing)"}"));
        if (shown.Count < 2) return $"{fact} on evening {evening} is shown in fewer than two places: fix the readers or the evening\n{all}";
        var unknown = listed.Keys.FirstOrDefault(k => readings.All(r => r.Where != k));
        if (unknown != null) return $"{fact} on evening {evening}: Known lists a reader that does not exist: {unknown}\n{all}";
        var rest = shown.Where(r => !listed.ContainsKey(r.Where)).ToList();
        if (rest.Count == 0) return $"{fact} on evening {evening}: every reader that shows it is listed in Known, none is left to agree\n{all}";
        if (rest.Select(r => r.Value).Distinct().Count() > 1) return $"{fact} on evening {evening} is read as different values{(listed.Count > 0 ? " (among the readers that are not in Known)" : "")}\n{all}";
        var agreed = rest[0].Value;
        foreach (var r in shown.Where(r => listed.ContainsKey(r.Where) && r.Value == agreed))
            return $"{fact} on evening {evening} agrees now at {r.Where}: remove it from Known, {listed[r.Where]} turned it on\n{all}";
        return null;
    }

    /// <summary>One value for one fact wherever it is read, on each evening (a fact in <see cref="Known"/> must still differ).</summary>
    [Theory, MemberData(nameof(Pairs))]
    public Task EveryPlaceThatShowsAFactShowsOneValue(On evening, string fact) => AtEvening(evening, e =>
    {
        var f = Facts.Single(x => x.Name == fact);
        var listed = Known.Where(k => k.Key.Item1 == evening && k.Key.Item2 == fact).ToDictionary(k => k.Key.Item3, k => k.Value);
        var said = Verdict(fact, evening.ToString(), f.ReadAt(e).ToList(), listed); if (said != null) throw new Xunit.Sdk.XunitException(said);
        return Task.CompletedTask;
    });

    /// <summary>The list is strict: a listed fact that agrees fails with "remove it from Known", a disagreement that is not listed fails, and a fact read in one place only fails.</summary>
    [Fact]
    public void AListedFactThatStartsToAgreeFailsAndAnUnlistedDisagreementFails()
    {
        Reading[] same = [new("a", "1"), new("b", "1")], differ = [new("a", "1"), new("b", "2")], three = [new("a", "1"), new("b", "1"), new("c", "2")];
        IReadOnlyDictionary<string, string> b = new Dictionary<string, string> { ["b"] = "some-row" }, c = new Dictionary<string, string> { ["c"] = "some-row" };
        Assert.Null(Verdict("f", "One", same));
        Assert.Null(Verdict("f", "One", differ, b));
        Assert.Contains("remove it from Known, some-row", Verdict("f", "One", same, b));
        Assert.Contains("read as different values", Verdict("f", "One", differ));
        Assert.Null(Verdict("f", "One", three, c));
        Assert.Contains("read as different values", Verdict("f", "One", three, b));   // a listed reader does not hide a disagreement among the others
        Assert.Contains("does not exist", Verdict("f", "One", three, new Dictionary<string, string> { ["z"] = "some-row" }));
        Assert.Contains("fewer than two", Verdict("f", "One", [new("a", "1"), new("b", null)]));
        Assert.All(Known.Keys, k => Assert.Contains(Facts, f => f.Name == k.Item2 && f.On.HasFlag(k.Item1)));   // a listed fact exists
    }

    /// <summary>
    /// #46: no leg of the route is a leftover of nothing. A token run at the level that ends the route is a stop with its levels (from the run's level
    /// to the next), and the route's legs and Home's stops hold the same ones. Checked on main with token-run-at-the-end (2648385a, d3ec8b42): agrees.
    /// </summary>
    [Fact]
    public Task NoLegIsALeftoverOfNothing() => Evening1(e =>
    {
        foreach (var path in new[] { "route.legs", "reinc.bandHome.toGo.stops" })
        {
            var legs = (path.Split('.').Aggregate((JsonNode?)e.Data, (n, k) => n?[k]) ?? throw new Xunit.Sdk.XunitException(path + " is missing")).AsArray();
            Assert.NotEmpty(legs);
            // A run that plays a share of a level (or after the ding) sits on its level's tick, from == to, and its words say the share; every other stop has levels.
            Assert.All(legs, l => Assert.True((bool?)l!["run"] == true && (bool?)l["whole"] == false ? (double)l["to"]! == (double)l["from"]! : (double)l["to"]! > (double)l["from"]!, $"{path}: {l!.ToJsonString()} is a leg of nothing"));
        }
        return Task.CompletedTask;
    });

    /// <summary>
    /// A page's own script runs over the engine's data (not a fixture's, not values set by hand): Kunark's first night as PageData.Build wrote it goes
    /// to Home, and Home draws the route's first place. So home.js's past-cap decisions (the chip, "no route", the Kunark card's picks) can be
    /// tested on this evening: send it, click, read.
    /// </summary>
    [Fact]
    public async Task HomesScriptDrawsKunarksFirstNightFromTheEnginesOwnData()
    {
        JsonNode? data = null;
        await Evening2(e => { data = e.Data.DeepClone(); return Task.CompletedTask; });
        var run = (await PageRuns.AtOnce(h => h.Run("home", PageStep.Send(data!), PageStep.Read("home")))).Runs[0].At("home");
        Assert.Contains("Ruins of Old Guk", run.Text("homeHero"));
    }
}
