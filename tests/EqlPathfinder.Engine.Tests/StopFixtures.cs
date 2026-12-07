using System.Text.Json;
using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Pages;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Page data for docs/specs/stops-read-in-runs.md in the shape part 2 (route-from-runs) sends: the fields are the names part 2 agreed
/// (count, guess, hunt, byOthers, hours, runsLeft, runsLow, runsHigh, plus sourceLine and countInfo). The words are <see cref="StopWords"/>' real output.
/// </summary>
internal static class StopFixtures
{
    private static CrawlCount Count(CrawlSource s, int? low, int? high, double? minutes, int crawls, int? from, int? to, int? d = null, bool off = false) =>
        new(s, low, high, minutes, minutes is { } m ? (int)(m * 0.9) : null, minutes is { } m2 ? (int)(m2 * 1.1) : null, [], [], crawls, from, to, d, off);

    private static JsonNode? Node(object? o) => o == null ? null : JsonSerializer.SerializeToNode(o, PageJson.Options);

    /// <summary>A stop as the page data carries it: today's fields, then the ones part 2 adds and part 3 prints.</summary>
    internal static JsonObject Leg(string place, int difficulty, int from, int to, double hours, CrawlCount? count, bool guess = false, bool hunt = false,
        string? sourceLine = null, string? why = null, bool token = false, bool run = false, bool tryLeg = false)
    {
        var name = hunt ? $"{place} · open world" : $"{place} D{difficulty}";
        var leg = new JsonObject
        {
            ["place"] = name,
            ["name"] = name,
            ["difficulty"] = difficulty,
            ["from"] = from,
            ["to"] = to,
            ["hours"] = hours,
            ["t5"] = 40.0,
            ["levelsPerHour"] = 8.8,
            ["t5PerHour"] = 41.0,
            ["source"] = "yours",
            ["pinned"] = false,
            ["token"] = token,
            ["run"] = run,
            ["whole"] = false,
            ["levelsPlayed"] = to - from,
            ["share"] = false,
            ["words"] = "one run at 44",
            ["ding"] = false,
            ["at"] = null,
            ["try"] = tryLeg,
            ["ratesRough"] = false,
            ["tryWords"] = null,
            ["price"] = null,
            ["know"] = null,
            ["note"] = null,
            ["why"] = why,
            ["nextBest"] = null,
            ["count"] = Node(count),
            ["fromAt"] = from,
            ["reachesAt"] = to,
            ["hunt"] = hunt,
            ["guess"] = guess,
            ["byOthers"] = false,
            ["sourceLine"] = sourceLine ?? (hunt ? StopWords.Hunt(null, null, null, why) : StopWords.Source(count, false, why)),
            ["countInfo"] = count is { Low: not null } c ? StopWords.Long(c, place, from) : null,
        };
        return leg;
    }

    /// <summary>Every kind of row Ask's Your route can have, in the order the spec's pictures show them.</summary>
    internal static JsonArray Sources() => new(
        Leg("Befallen", 4, 10, 20, 1.1, Count(CrawlSource.Here, 4, 5, 66, 9, 9, 15, 4)),
        Leg("Estate of Unrest", 0, 20, 24, 0.4, Count(CrawlSource.OneRun, 4, 4, 24, 1, 12, 12, 0), guess: true),
        Leg("Crushbone", 4, 24, 28, 0.5, Count(CrawlSource.OtherDifficulty, 3, 5, 30, 6, 9, 14, 1, off: true), guess: true),
        Leg("Mistmoore", 4, 28, 32, 0.6, Count(CrawlSource.PerLevel, null, null, null, 0, null, null, 4), why: "players who share, 7 min a level"),
        Leg("Lake Rathetear", 0, 32, 34, 0.4, null, hunt: true, why: "your hunts here: 25 min for 2 levels"));

    /// <summary>Ask's data message with the route's stops and token chips replaced by <paramref name="legs"/> and <paramref name="chips"/>.</summary>
    internal static async Task<JsonObject> Ask(JsonArray legs, JsonArray? chips = null)
    {
        var m = await PageMessage.WithRoute();
        m.With("route.legs", legs);
        if (chips != null) m.With("route.token.chips", chips);
        return m;
    }

    /// <summary>Ask's data with no stop and no gap and part 2's <c>route.noCrawls</c> flag: nothing of the player's and no community file.</summary>
    internal static async Task<JsonObject> AskNoCrawls()
    {
        var m = await Ask(new JsonArray());
        m["route"]!["gaps"] = new JsonArray();
        m["route"]!["noCrawls"] = true;
        return m;
    }

    /// <summary>Home's data with the route ahead empty and <c>route.noCrawls</c> set (<paramref name="noCrawls"/>), as the beta draws "No route yet at these levels".</summary>
    internal static JsonObject HomeNoRoute(JsonObject drawn, bool noCrawls)
    {
        var m = (JsonObject)drawn.DeepClone();
        var toGo = m["reinc"]!["bandHome"]!["toGo"]!.AsObject();
        toGo["strip"] = new JsonArray(); toGo["first"] = new JsonArray(); toGo["hours"] = 0.0;
        m["route"]!["noCrawls"] = noCrawls;
        return m;
    }

    /// <summary>A token chip as part 2 sends it: its leg's count and hours, and the source line.</summary>
    internal static JsonObject Chip(string place, string shortName, CrawlCount count, double hours, double extra, bool guess = false) => new()
    {
        ["place"] = place,
        ["short"] = shortName,
        ["done"] = false,
        ["pinned"] = false,
        ["noNumbers"] = false,
        ["from"] = null,
        ["to"] = null,
        ["run"] = true,
        ["runWords"] = "one run at 44",
        ["extraHours"] = extra,
        ["count"] = Node(count),
        ["guess"] = guess,
        ["hours"] = hours,
        ["sourceLine"] = StopWords.Source(count),
    };

    internal static CrawlCount OneRunHere() => Count(CrawlSource.Here, 1, 1, 38, 3, 41, 46, 1);

    /// <summary>Home's data as a stop with no engine words sends it: <c>sourceLine</c> null on every box ahead, so the page keeps today's words.</summary>
    internal static JsonObject HomeToday(JsonObject drawn)
    {
        var m = (JsonObject)drawn.DeepClone();
        var toGo = m["reinc"]!["bandHome"]!["toGo"]!.AsObject();
        foreach (var box in toGo["first"]!.AsArray().Concat(toGo["strip"]!.AsArray())) { box!["sourceLine"] = null; box["runsLow"] = null; box["runsHigh"] = null; box["runsLeft"] = null; }
        return m;
    }

    /// <summary>
    /// Home's route ahead (<c>reinc.bandHome.toGo</c>) with its first two stops read in runs: the first a dungeon stop counted from three runs (2 runs in all, 1 run left, 38 min),
    /// the second a guess of 2 runs, and in the strip the second a joined box of 4 to 5 runs (no count, no source line, as the engine sums it). Part 2's fields on the engine's own boxes.
    /// </summary>
    internal static JsonObject HomeInRuns(JsonObject drawn)
    {
        var m = (JsonObject)drawn.DeepClone();
        var toGo = m["reinc"]!["bandHome"]!["toGo"]!.AsObject();
        // The engine's shape: runsLeft is the whole CrawlCount (a token run's is its one run); a joined strip box has no count and no source line, only the sum of its stops' runs.
        void Stop(JsonObject box, CrawlCount count, int low, int high, CrawlCount? left)
        {
            box["count"] = Node(count); box["guess"] = count.Guess; box["hunt"] = false; box["runsLow"] = low; box["runsHigh"] = high; box["runsLeft"] = Node(left);
            box["sourceLine"] = StopWords.Source(count);
        }
        void Joined(JsonObject box, int low, int high)
        {
            box["count"] = null; box["guess"] = false; box["hunt"] = false; box["runsLow"] = low; box["runsHigh"] = high; box["runsLeft"] = null; box["sourceLine"] = null;
        }
        var oneRun = OneRunHere();
        var twoHere = Count(CrawlSource.Here, 2, 2, 76, 3, 41, 46, 1);   // the stop's own count is 2 runs; from the bar 1 is left, so a page that printed the count shows 2
        var two = Count(CrawlSource.OneRun, 2, 2, 50, 1, 12, 12, 2);
        var first = toGo["first"]!.AsArray();
        Stop(first[0]!.AsObject(), twoHere, 2, 2, oneRun);
        Stop(first[1]!.AsObject(), two, 2, 2, null);
        var strip = toGo["strip"]!.AsArray();
        Stop(strip[0]!.AsObject(), twoHere, 2, 2, oneRun);
        Joined(strip[1]!.AsObject(), 4, 5);
        return m;
    }
}
