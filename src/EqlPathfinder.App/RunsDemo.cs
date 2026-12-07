using System.Text.Json;
using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Pages;

namespace EqlPathfinder.App;

/// <summary>
/// Made-up stops read in runs (docs/specs/stops-read-in-runs.md) for DevSnapshots' shots: a stop's count, time and words are the engine's own
/// (<see cref="StopWords"/> over a made-up <see cref="CrawlCount"/>), put on the demo route's fields as part 2 sends them. Never real logs.
/// </summary>
internal static class RunsDemo
{
    private static CrawlCount Count(CrawlSource s, int? low, int? high, double? minutes, int crawls, int? from, int? to, int? d = null, bool off = false) =>
        new(s, low, high, minutes, minutes is { } m ? (int)(m * 0.9) : null, minutes is { } m2 ? (int)(m2 * 1.1) : null, [], [], crawls, from, to, d, off);

    private static JsonNode? Node(object? o) => o == null ? null : JsonSerializer.SerializeToNode(o, PageJson.Options);

    private static JsonObject Leg(string place, int difficulty, int from, int to, double hours, CrawlCount? count, bool guess = false, bool hunt = false, string? why = null, bool token = false, bool run = false) => new()
    {
        ["place"] = place,
        ["name"] = place,
        ["difficulty"] = difficulty,
        ["from"] = from,
        ["to"] = to,
        ["hours"] = hours,
        ["t5"] = 40.0,
        ["levelsPerHour"] = (to - from) / hours,
        ["t5PerHour"] = 40.0 / hours,
        ["source"] = "yours",
        ["pinned"] = false,
        ["token"] = token,
        ["run"] = run,
        ["whole"] = false,
        ["levelsPlayed"] = to - from,
        ["share"] = false,
        ["words"] = $"one run at {from}",
        ["ding"] = false,
        ["at"] = null,
        ["try"] = false,
        ["ratesRough"] = false,
        ["tryWords"] = null,
        ["price"] = null,
        ["know"] = null,
        ["note"] = null,
        ["why"] = null,
        ["nextBest"] = null,
        ["count"] = Node(count),
        ["fromAt"] = from,
        ["reachesAt"] = to,
        ["hunt"] = hunt,
        ["guess"] = guess,
        ["byOthers"] = false,
        ["sourceLine"] = hunt ? StopWords.Hunt(null, null, null, why) : StopWords.Source(count, false, why),
        ["countInfo"] = count is { Source: not CrawlSource.PerLevel } c ? StopWords.Long(c, place.Split(" D")[0], from) : null,
    };

    /// <summary>A route of counted stops, 35 to 50: a range of runs, a token run, a hunt, a guess. <paramref name="firstName"/> is the first stop's place (the longest name in the narrow shot).</summary>
    internal static string Runs(string firstName = "Befallen D4") => new JsonArray(
        Leg(firstName, 4, 35, 38, 1.1, Count(CrawlSource.Here, 4, 5, 66, 9, 34, 40, 4)),
        Leg("Castle of Mistmoore D4", 4, 38, 42, 0.9, Count(CrawlSource.Here, 2, 2, 54, 6, 36, 44, 4)),
        Leg("Ruins of Old Guk D1", 1, 42, 43, 0.64, Count(CrawlSource.Here, 1, 1, 38, 3, 41, 46, 1), token: true, run: true),
        Leg("Lake Rathetear · open world", 0, 43, 45, 0.4, null, hunt: true, why: "your hunts here: 25 min for 2 levels"),
        Leg("Kedge Keep D2", 2, 45, 50, 2.2, Count(CrawlSource.OneRun, 4, 4, 132, 1, 44, 44, 2), guess: true)).ToJsonString();

    /// <summary>Every kind of source a row can read: a range, a one-run guess, another difficulty, a far clear, per-level numbers and a hunt.</summary>
    internal static string Sources() => new JsonArray(
        Leg("Befallen D4", 4, 10, 20, 1.1, Count(CrawlSource.Here, 4, 5, 66, 9, 9, 15, 4)),
        Leg("Estate of Unrest D0", 0, 20, 24, 0.4, Count(CrawlSource.OneRun, 4, 4, 24, 1, 12, 12, 0), guess: true),
        Leg("Crushbone D4", 4, 24, 28, 0.5, Count(CrawlSource.OtherDifficulty, 3, 5, 30, 6, 9, 14, 1, off: true), guess: true),
        Leg("Kedge Keep D4", 4, 28, 30, 0.5, Count(CrawlSource.FarClear, 3, 3, 30, 1, 32, 32, 4), guess: true),
        Leg("Castle of Mistmoore D4", 4, 30, 32, 0.6, Count(CrawlSource.PerLevel, null, null, null, 0, null, null, 4), why: "players who share, 7 min a level"),
        Leg("Lake Rathetear · open world", 0, 32, 34, 0.4, null, hunt: true, why: "your hunts here: 25 min for 2 levels")).ToJsonString();

    /// <summary>The Guk token chip as part 2 sends it: its leg's count and hours, and the source line.</summary>
    internal static string GukChip()
    {
        var c = Count(CrawlSource.Here, 1, 1, 38, 3, 41, 46, 1);
        return new JsonObject { ["count"] = Node(c), ["guess"] = false, ["hours"] = 0.64, ["extraHours"] = 0.38, ["from"] = 42, ["to"] = 43, ["run"] = true, ["sourceLine"] = StopWords.Source(c) }.ToJsonString();
    }

    /// <summary>
    /// JS that makes Home's whole route one made-up state (never the log's): the player at 41.7, Kedge Keep D0 (a token run, 1 left) to 43, then Plane of Fear D0 (a guess of 2) to 46 and on to 49 as one joined
    /// strip box of 4 to 5 runs, then Plane of Hate D4 to 50. <paramref name="firstName"/> renames the first stop; <paramref name="today"/> sends the stops with no source line, as <c>StopFixtures.HomeToday</c> does.
    /// </summary>
    internal static string HomeScript(string? firstName = null, bool today = false)
    {
        var one = Count(CrawlSource.Here, 1, 1, 38, 3, 40, 46, 0);
        var two = Count(CrawlSource.OneRun, 2, 2, 60, 1, 12, 12, 0);
        var hate = Count(CrawlSource.Here, 1, 1, 30, 2, 46, 48, 4);
        JsonObject Box(string place, double from, int to, double hours, CrawlCount? c, int low, int high, bool guess, bool token, bool left, bool joined = false) => today
            ? new() { ["place"] = place, ["name"] = place, ["from"] = from, ["to"] = to, ["hours"] = hours, ["token"] = token, ["run"] = token, ["count"] = Node(c), ["guess"] = guess, ["hunt"] = false, ["sourceLine"] = null, ["runsLow"] = null, ["runsHigh"] = null, ["runsLeft"] = null, ["minutesPerLevel"] = (int)Math.Round(hours * 60 / Math.Max(to - from, 1.0)), ["levels"] = to - from }
            : new() { ["place"] = place, ["name"] = place, ["from"] = from, ["to"] = to, ["hours"] = hours, ["token"] = token, ["run"] = token, ["count"] = joined ? null : Node(c), ["guess"] = guess, ["hunt"] = false, ["sourceLine"] = joined || c == null ? null : StopWords.Source(c), ["runsLow"] = low, ["runsHigh"] = high, ["runsLeft"] = left ? Node(c) : null, ["minutesPerLevel"] = null, ["levels"] = null };
        string Tg(string place) => firstName ?? place;
        var first0 = Box(Tg("Kedge Keep D0"), 41.7, 43, 0.63, one, 1, 1, false, true, true);
        var first1 = Box("Plane of Fear D0", 43, 46, 1.0, two, 2, 2, true, false, false);
        var strip0 = Box(Tg("Kedge Keep D0"), 41.7, 43, 0.63, one, 1, 1, false, true, true);
        var strip1 = Box("Plane of Fear D0", 43, 49, 2.2, null, 4, 5, true, false, false, joined: true);
        var strip2 = Box("Plane of Hate D4", 49, 50, 0.5, hate, 1, 1, false, false, false);
        if (!today) { first1["guess"] = true; }
        string Arr(params JsonObject[] a) => new JsonArray(a.Select(x => (JsonNode?)x.DeepClone()).ToArray()).ToJsonString();
        const string Verdict = "{ place: 'Kedge Keep D2', difficulty: 2, from: 35, to: 41, hours: 2.6, usualHours: 2.8, aheadMinutes: 12, shared: false, noUsual: [], levels: [35, 36, 37, 38, 39, 40], judgedHours: 2.6, way: 'ahead' }";
        return "{ const b = JSON.parse(JSON.stringify(window.bandDemo)); const base = b.toGo.strip[0], mk = o => Object.assign({}, base, o); " +
            "b.level = 41.7; b.verdict = { stretches: [" + Verdict + "], aheadMinutes: 12, noUsual: [], hours: 2.6, usualHours: 2.8, way: 'ahead' }; b.usualCurve = [{ hours: 0, level: 35 }, { hours: 2.8, level: 41.7 }]; " +
            $"b.toGo.first = {Arr(first0, first1)}.map(mk); b.toGo.strip = {Arr(strip0, strip1, strip2)}.map(mk); " +
            "Object.assign(b.toGo, { hours: 3.33, reachesTo: 50, more: 1, moves: 2, minutesPerMove: 2, noHoursFrom: null, noHoursTo: null, sharedLevels: [], try: null, worldLine: null, " +
            "runs: [{ difficulty: 0, from: 41, to: 49 }, { difficulty: 4, from: 49, to: 50 }], projection: [{ hours: 2.6, level: 41.7 }, { hours: 3.23, level: 43 }, { hours: 5.43, level: 49 }, { hours: 5.93, level: 50 }] }); " +
            "data.reinc.bandHome = b; data.reinc.levelRaceHome = null; " +
            "{ const a = activeJourney(); if (a) { a.level = 41.7; a.curve = [...a.curve.filter(p => p.level < 41.7), { hours: a.activeHours, level: 41.7 }]; for (const v of journeyVisits(a)) { if (v.levelEnd > 41) v.levelEnd = 41; if (v.levelStart > 41) v.levelStart = 41; } } const n = data.reinc.journeyRaces?.now?.now; if (n) n.level = 41.7; } " +
            (firstName != null ? "" : "") + "}";
    }

    /// <summary>The overlay's Next before a crawl: one run to 43, then a guess of two to 46 (or a hunt first).</summary>
    internal static IReadOnlyList<NowStop> Ahead(bool hunt)
    {
        var one = Count(CrawlSource.Here, 1, 1, 38, 3, 40, 46, 0);
        var two = Count(CrawlSource.OneRun, 2, 2, 60, 1, 12, 12, 0);
        return hunt
            ? [new NowStop("Lake Rathetear", 22, 26, Why: "your hunts here: 25 min for 2 levels") { Hunt = true, Hours = 25 / 60.0 }, new NowStop("Kedge Keep D2", 26, 31) { Count = two, Guess = true, Hours = 0.8 }]
            : [new NowStop("Kedge Keep D0", 41, 43) { Count = one, RunsLeft = one, Hours = 0.63 }, new NowStop("Plane of Fear D0", 43, 46) { Count = two, Guess = true, Hours = 1.0 }];
    }
}
