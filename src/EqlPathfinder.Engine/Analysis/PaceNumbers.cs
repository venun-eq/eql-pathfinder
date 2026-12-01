using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// Kill speed summary and pre-formatted label: <paramref name="Word"/> ("On pace", "24% slow", "21% fast", or null
/// without a usual) and <paramref name="Tone"/> ("good" or "warn"). Computed by the engine; pages render only.
/// </summary>
public sealed record KillPace(double? Speed, int Runs, string? Word, string? Tone);

public static class KillSpeeds
{
    /// <summary>Each visit against its usual, weighted by its active minutes, counting only visits that had a usual.</summary>
    public static KillPace Over(IEnumerable<VisitStats> rows) => Over(rows, v => v.KillSpeed);

    /// <summary>The same by the speed <paramref name="of"/> reads from each row.</summary>
    public static KillPace Over(IEnumerable<VisitStats> rows, Func<VisitStats, double?> of)
    {
        double w = 0, s = 0;
        int runs = 0;
        foreach (var v in rows)
            if (of(v) is { } k) { runs++; w += v.ActiveMinutes; s += k * v.ActiveMinutes; }
        double? speed = w > 0 ? s / w : null;
        return new KillPace(speed, runs, Word(speed), Tone(speed));
    }

    /// <summary>A stop at or above this speed is near enough to its usual that its slow runs were the exception (the slow edge of <see cref="RunPace.NarrowBand"/>).</summary>
    public const double SlowEdge = 1 - RunPace.NarrowBand;

    /// <summary>Outside ±15% (<see cref="RunPace.NarrowBand"/>), one run's normal swing, it's slow or fast.</summary>
    public static string? Word(double? speed) =>
        speed is not { } k ? null
        : k < 1 - RunPace.NarrowBand ? $"{Math.Round((1 - k) * 100, MidpointRounding.AwayFromZero):0}% slow"
        : k > 1 + RunPace.NarrowBand ? $"{Math.Round((k - 1) * 100, MidpointRounding.AwayFromZero):0}% fast"
        : "On pace";

    public static string? Tone(double? speed) => speed is { } k ? (k < 1 - RunPace.NarrowBand ? "warn" : "good") : null;
}

/// <summary>Least-squares fits, one copy for every page.</summary>
public static class Fit
{
    /// <summary>The slope of y on x, or null under two points or with every x the same.</summary>
    public static double? Slope(IReadOnlyList<(double X, double Y)> pts)
    {
        if (pts.Count < 2) return null;
        double mx = pts.Average(p => p.X), my = pts.Average(p => p.Y);
        double sxx = pts.Sum(p => (p.X - mx) * (p.X - mx));
        return sxx > 0 ? pts.Sum(p => (p.X - mx) * (p.Y - my)) / sxx : null;
    }
}

/// <summary>
/// A run of History rows in time order that belong together: one relevel (<paramref name="Relevel"/> is its index among the
/// relevels by start), play at the cap, or leveling outside a relevel. A relevel's crawls with a rate give the old and new
/// levels/h and about what % a level it changed.
/// </summary>
public sealed record Stretch(int Id, int? Relevel, string Kind, KillPace KillPace, int Crawls, double? OldLevelsPerHour, double? NewLevelsPerHour,
    bool Fell, int? PerLevelPercent, string? Title = null, bool Done = false, int Rank = 0)
{
    /// <summary>A reincarnation played on more than one loadout: each loadout's own pace (a class on capped help is not the race alone); null for one loadout.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<LoadoutPace>? Loadouts { get; init; }
}

/// <summary>One loadout's share of a <see cref="Stretch"/>: <paramref name="Relevel"/> is its journey's index among the relevels by start; the rest are the stretch's own fields for its crawls only.</summary>
public sealed record LoadoutPace(string TrioKey, int Relevel, KillPace KillPace, int Crawls, double? OldLevelsPerHour, double? NewLevelsPerHour, bool Fell, int? PerLevelPercent);

public static class Stretches
{
    /// <summary>A finished relevel's crawls run to five minutes past its end (the last crawl may close after the level-up).</summary>
    private static readonly TimeSpan Grace = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Gives each row its <see cref="VisitStats.Stretch"/> and <see cref="VisitStats.StopPace"/>, and returns the stretches in time order.
    /// <paramref name="newestFirst"/> is History's order; the rows are replaced in place.
    /// </summary>
    public static List<Stretch> Assign(List<VisitStats> newestFirst, IReadOnlyList<Journey> journeys, int cap)
    {
        var js = journeys.OrderBy(j => j.Start).ToList();
        var groups = new List<(string Key, List<int> At)>();   // indexes into newestFirst, oldest first
        var locate = Locator(js);
        for (int i = newestFirst.Count - 1; i >= 0; i--)
        {
            var v = newestFirst[i];
            // One header for a reincarnation: its journeys (a loadout played apart each) share the key of the first.
            string key = locate(v) is var r and >= 0 ? "j" + js.FindIndex(x => x.Reincarnated == js[r].Reincarnated) : (v.AtCap || (v.LevelStart ?? 0) >= cap) ? "cap" : "lvl";
            if (groups.Count > 0 && groups[^1].Key == key) groups[^1].At.Add(i); else groups.Add((key, [i]));
        }
        for (int id = 0; id < groups.Count; id++)
        {
            var at = groups[id].At;
            // A stop: consecutive crawls here at one place and difficulty. Rows without a difficulty aren't crawls and are skipped,
            // as the Relevels page's legs skip them (race.js journeyVisits), so a stop and a leg are the same visits.
            var run = new List<int>();
            void Close()
            {
                var pace = KillSpeeds.Over(run.Select(i => newestFirst[i]));
                var levelPace = run.Any(i => newestFirst[i].Leveled?.KillSpeed != null) ? KillSpeeds.Over(run.Select(i => newestFirst[i]), v => v.Leveled?.KillSpeed) : null;
                // The slow runs the note counts, when the stop's pace is near enough to usual that they were the exception.
                int levelSlow = levelPace?.Speed >= KillSpeeds.SlowEdge ? run.Count(i => newestFirst[i].Leveled?.Pace == "slow") : 0;
                foreach (var i in run) newestFirst[i] = newestFirst[i] with { StopPace = pace, StopLevelPace = levelPace, StopLevelSlow = levelSlow };
                run.Clear();
            }
            foreach (var i in at)
            {
                var v = newestFirst[i];
                if (v.Difficulty == null) continue;
                if (run.Count > 0 && (newestFirst[run[0]].BaseZone != v.BaseZone || newestFirst[run[0]].Difficulty != v.Difficulty || locate(newestFirst[run[0]]) != locate(v))) Close();
                run.Add(i);
            }
            if (run.Count > 0) Close();
            foreach (var i in at) newestFirst[i] = newestFirst[i] with { Stretch = id };
        }
        return Describe(newestFirst, journeys, cap);
    }

    /// <summary>The crawl visits of <paramref name="journey"/>, in the order of <paramref name="rows"/>: the rule the stretches use (a finished relevel runs five minutes past its end). A visit with no difficulty is not a crawl.</summary>
    public static List<VisitStats> VisitsOf(IReadOnlyList<VisitStats> rows, IReadOnlyList<Journey> journeys, Journey journey)
    {
        var js = journeys.OrderBy(j => j.Start).ToList();
        int at = js.FindIndex(j => j.Start == journey.Start && j.TrioKey == journey.TrioKey);
        var locate = Locator(js);
        return at < 0 ? [] : rows.Where(v => v.Difficulty != null && locate(v) == at).ToList();
    }

    /// <summary>The visits of every journey in one pass, aligned to <paramref name="journeys"/>: each crawl is given its relevel once, then the ids are grouped (the same rule as <see cref="VisitsOf"/>).</summary>
    public static List<List<VisitStats>> VisitsOfEach(IReadOnlyList<VisitStats> rows, IReadOnlyList<Journey> journeys)
    {
        var js = journeys.OrderBy(j => j.Start).ToList();
        var locate = Locator(js);
        var byRelevel = rows.Where(v => v.Difficulty != null).GroupBy(v => locate(v)).ToDictionary(g => g.Key, g => g.ToList());
        return journeys.Select(j =>
        {
            int at = js.FindIndex(x => x.Start == j.Start && x.TrioKey == j.TrioKey);
            return at >= 0 && byRelevel.TryGetValue(at, out var list) ? list : [];
        }).ToList();
    }

    /// <summary>
    /// The journey (index, oldest first) a row sits under, or -1: the one whose own crawls (<see cref=Journey.CrawlIds/>, the visits
    /// <see cref=Journeys.Build/> put in it) hold the row. A row in no journey (no trio, a swap no /who followed) takes the newest
    /// journey that started before it and is still open (an open-world row in none stays in none: only the relevel whose members earned its XP holds it) (a finished one runs five minutes past its end).
    /// </summary>
    private static Func<VisitStats, int> Locator(List<Journey> oldestFirst)
    {
        var own = new Dictionary<string, int>();
        for (int k = 0; k < oldestFirst.Count; k++) foreach (var id in oldestFirst[k].CrawlIds) own.TryAdd(id, k);
        return v => own.TryGetValue(v.Id, out int k) ? k : v.OpenWorld ? -1 : oldestFirst.FindLastIndex(j => v.Start >= j.Start && (!j.Done || v.Start <= j.End + Grace));
    }

    /// <summary>
    /// A relevel's header words: its number among the reincarnations played (each counted once, however many loadouts it was played
    /// on) and its trio. A reincarnation played apart adds its race and the classes reincarnated, which no one loadout names.
    /// </summary>
    private static string Title(List<Journey> oldestFirst, int rel)
    {
        var j = oldestFirst[rel];
        int number = j.Number > 0 ? j.Number : Journeys.RelevelNumbers(oldestFirst)[rel];
        var same = SameReincarnation(oldestFirst, rel);
        if (same.Count == 1) return $"Relevel {number} · {j.Trio}";
        // The game's order: the trio of the journey that holds every class reincarnated (the last swap), else the order they first appear in the trios.
        var members = same.SelectMany(x => x.Members).Distinct().ToList();
        var full = same.LastOrDefault(x => members.All(m => x.Trio.Split('/').Contains(m)));
        var classes = (full?.Trio.Split('/') ?? []).Concat(same.SelectMany(x => x.Trio.Split('/'))).Distinct().Where(members.Contains);
        return $"Relevel {number} · {(j.Race != null ? j.Race + " · " : "")}{string.Join("/", classes)}";
    }

    private static List<Journey> SameReincarnation(List<Journey> oldestFirst, int rel) =>
        oldestFirst.Where(x => x.Reincarnated == oldestFirst[rel].Reincarnated).ToList();

    /// <summary>The stretches of rows that already carry their <see cref="VisitStats.Stretch"/> (from <see cref="Assign"/>), in time order. Reads the ids, never reassigns them.</summary>
    public static List<Stretch> Describe(IReadOnlyList<VisitStats> newestFirst, IReadOnlyList<Journey> journeys, int cap)
    {
        var js = journeys.OrderBy(j => j.Start).ToList();
        var infos = new List<Stretch>();
        var locate = Locator(js);
        foreach (var g in newestFirst.GroupBy(v => v.Stretch).OrderBy(g => g.Key))
        {
            var rows = g.OrderBy(v => v.Start).ToList();
            int rel = locate(rows[0]);
            string kind = rel >= 0 ? "relevel" : (rows[0].AtCap || (rows[0].LevelStart ?? 0) >= cap) ? "cap" : "lvl";
            // A relevel's crawls with a rate: levels/h from the oldest to the newest, and the fit of its log against the level.
            // A reincarnation played on several loadouts is compared loadout by loadout, never across them (a class on capped help levels quicker).
            var loadouts = rel < 0 ? [] : rows.GroupBy(locate).Where(x => x.Key >= 0).OrderBy(x => x.Key).ToList();
            var own = loadouts.Count > 1 ? loadouts.Select(x => (x.Key, Pace: Pace(x.ToList(), cap))).ToList() : null;
            var (crawls, old, neu, perLevel) = own != null ? (own.Sum(x => x.Pace.Crawls), null, null, null) : rel < 0 ? (0, null, null, null) : Pace(rows, cap);
            infos.Add(new Stretch(g.Key, rel >= 0 ? rel : null, kind, KillSpeeds.Over(rows), crawls, old, neu, old != null && neu <= old, perLevel, rel >= 0 ? Title(js, rel) : null,
                rel >= 0 && SameReincarnation(js, rel).All(x => x.Done), rel >= 0 ? SameReincarnation(js, rel)[0].Rank : 0)
            {
                Loadouts = own?.Select(x => new LoadoutPace(js[x.Key].TrioKey, x.Key, KillSpeeds.Over(loadouts.First(l => l.Key == x.Key)), x.Pace.Crawls, x.Pace.Old, x.Pace.New,
                    x.Pace.Old != null && x.Pace.New <= x.Pace.Old, x.Pace.PerLevel)).ToList(),
            });
        }
        return infos;
    }

    /// <summary>The crawls of <paramref name="rows"/> with a rate (their count), the levels/h of the oldest and the newest, and the percent a level costs more (the fit of the log against the level).</summary>
    private static (int Crawls, double? Old, double? New, int? PerLevel) Pace(List<VisitStats> rows, int cap)
    {
        var crawls = rows.Where(v => v.Difficulty != null && v.LevelsPerHour > 0 && !v.AtCap && (v.LevelStart ?? 0) < cap).ToList();
        if (crawls.Count < 2) return (crawls.Count, null, null, null);
        int? perLevel = null;
        var pts = crawls.Select(v => ((double)v.LevelStart! + v.LevelsGained / 2, Math.Log(v.LevelsPerHour!.Value))).Where(q => double.IsFinite(q.Item2)).ToList();
        if (Fit.Slope(pts) is { } per && per < 0) perLevel = (int)Math.Round((1 - Math.Exp(per)) * 100, MidpointRounding.AwayFromZero);
        return (crawls.Count, crawls.MinBy(v => v.Start)!.LevelsPerHour, crawls.MaxBy(v => v.Start)!.LevelsPerHour, perLevel);
    }
}
