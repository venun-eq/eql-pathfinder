using System.Text.RegularExpressions;
using EqlPathfinder.Engine.Model;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// One level at one difficulty: its best place, at rank 0 (no XP penalty), and how much of it is yours. Level 7 is the step
/// from 7 to 8. <see cref="OwnWeight"/> is 1 with no shared cell and 0 with none of yours.
/// </summary>
public sealed record RouteCell(int Level, int Difficulty, string Place, double HoursPerLevel, double T5PerHour, int OwnVisits, int SharedVisits, double OwnWeight)
{
    public double T5PerLevel => HoursPerLevel * T5PerHour;

    /// <summary>The median finished crawl here near this level (docs/specs/token-runs.md): its hours, and the XP it gave in levels of the bar at rank 0. Null: no finished crawl to read it from.</summary>
    public double? RunHours { get; init; }
    public double? RunLevels { get; init; }
}

/// <summary>One finished crawl on a route, played at the tick of <see cref="Level"/> (after the ding when <see cref="Ding"/>): its time, T5-eq, and its XP as levels of the bar now (<see cref="Levels"/>).</summary>
public sealed record RouteCrawl(string Place, int Difficulty, int Level, double Hours, double T5, double Levels, string Source, bool Ding = false);

/// <summary>A level on a route: its cell, and the hours and T5-eq at that level's own XP penalty.</summary>
/// <remarks><see cref="Share"/> is the part of the level still played: less than 1 where a run just before it gave some of its XP.</remarks>
public sealed record RouteStep(int Level, RouteCell Cell, double Hours, double T5, double Share = 1);

/// <summary>Levels <see cref="From"/> to <see cref="To"/> (the level reached) in one place; <see cref="Source"/> says whose numbers its time rests on (words for the page).</summary>
public sealed record RouteLeg(string Place, int Difficulty, int From, int To, double Hours, double T5, string Source = "")
{
    /// <summary>The levels really played: <c>To - From</c> less what the runs before its levels gave.</summary>
    public double LevelsPlayed { get; init; } = To - From;
}

/// <summary>A route: a step for each level that has a number, and the levels that have none (<see cref="Gaps"/>, never counted as 0 hours).</summary>
public sealed record RoutePlan(IReadOnlyList<RouteStep> Steps, IReadOnlyList<int> Gaps)
{
    /// <summary>The finished crawls played on the way (their hours are not in <see cref="Hours"/>); a leg never runs across one.</summary>
    public IReadOnlyList<RouteCrawl> Runs { get; init; } = [];

    public double Hours => Steps.Sum(s => s.Hours);
    public double T5 => Steps.Sum(s => s.T5);
    /// <summary>T5-eq per relevel hour over the levels that have a number; null with none.</summary>
    public double? T5PerHour => Hours > 0 ? T5 / Hours : null;

    /// <summary>Consecutive levels in one place, as one leg.</summary>
    public IReadOnlyList<RouteLeg> Legs
    {
        get
        {
            var legs = new List<RouteLeg>();
            var flags = new List<(bool Own, bool Shared)>();
            foreach (var s in Steps)
            {
                bool own = s.Cell.OwnVisits > 0, shared = s.Cell.OwnVisits == 0 || s.Cell.SharedVisits > 0;
                if (legs.Count > 0 && legs[^1] is { } l && l.To == s.Level && l.Place == s.Cell.Place && l.Difficulty == s.Cell.Difficulty && !Runs.Any(r => r.Level == s.Level))
                {
                    legs[^1] = l with { To = s.Level + 1, Hours = l.Hours + s.Hours, T5 = l.T5 + s.T5, LevelsPlayed = l.LevelsPlayed + s.Share };
                    flags[^1] = (flags[^1].Own || own, flags[^1].Shared || shared);
                }
                else { legs.Add(new RouteLeg(s.Cell.Place, s.Cell.Difficulty, s.Level, s.Level + 1, s.Hours, s.T5) { LevelsPlayed = s.Share }); flags.Add((own, shared)); }
            }
            for (int i = 0; i < legs.Count; i++)
                legs[i] = legs[i] with { Source = flags[i] switch { (true, true) => "your visits and players who share", (true, false) => "your visits", _ => "players who share" } };
            return legs;
        }
    }
}

/// <summary>"D4 below <see cref="SwitchLevel"/>, then fastest": its hours and T5-eq, and the T5-eq given up for each hour saved against the row before it (null on the first).</summary>
public sealed record RouteRow(int SwitchLevel, int HighDifficulty, double Hours, double T5, double? LostPerHourSaved);

/// <summary>
/// Your usual over levels <see cref="From"/> to <see cref="To"/> (reached) at one difficulty, at your XP penalty per level. Rates are null
/// when no level has a number; <see cref="Missing"/> levels add nothing; <see cref="SharedOnly"/> levels rest on players who share alone.
/// </summary>
public sealed record StretchEstimate(int From, int To, int Difficulty, double Hours, double T5, double? LevelsPerHour, double? T5PerHour,
    IReadOnlyList<int> Missing, IReadOnlyList<int> SharedOnly);

/// <summary>What an hour is worth to the player: nothing (Most motes), twice the farm rate (Balanced), or all of it (Fastest).</summary>
public enum RouteChoice { MostMotes, Balanced, Fastest }

/// <summary>
/// Your usual at each level and difficulty (yours blended with players who share), and the route a choice picks from it
/// (docs/specs/route-model.md, docs/specs/routes-design.md "How the numbers are worked out"). Plain inputs and outputs, worked out when shown.
/// </summary>
internal sealed class RouteModel
{
    /// <summary>The 3-visit rule: your visits weigh against at most this many of the pool's.</summary>
    public const int PriorVisits = 3;
    /// <summary>Balanced keeps a harder difficulty while each extra hour earns this many times the farm rate.</summary>
    public const double BalancedTimesFarmRate = 2;

    private static readonly Regex DifficultySuffix = new(@" D(\d)$", RegexOptions.Compiled);
    private static readonly IReadOnlySet<int> DefaultFarmed = new HashSet<int> { 3, 4 };

    /// <summary>A place with fewer visits than this (yours plus shared) ranks after better-covered ones at its difficulty, as <see cref="Ask.ThinPenalty"/> does for Ask's route.</summary>
    public const int ThinVisits = 3;

    private readonly Dictionary<int, List<RouteCell>> _byLevel;
    private readonly Xp _xp;
    private readonly IReadOnlySet<int> _farmed;

    /// <param name="cells">From <see cref="Cells"/>: every place at a level, so pins and places a route must visit can filter and add to it.</param>
    /// <param name="xp">The XP a level's bar needs against the usual (+10% hours a reincarnation count, per level).</param>
    /// <param name="farmed">The difficulties whose place is the one with the most T5-eq an hour (D3 and D4 unless this says); the others take the fewest hours a level.</param>
    public RouteModel(IReadOnlyList<RouteCell> cells, Xp xp = default, IReadOnlySet<int>? farmed = null)
    {
        _byLevel = cells.GroupBy(c => c.Level).ToDictionary(g => g.Key, g => g.OrderBy(c => c.Difficulty).ToList());
        _xp = xp;
        _farmed = farmed ?? DefaultFarmed;
    }

    /// <summary>
    /// A cell for every place at every level that has a number: each place's yours and the shared one blended (<see cref="Blend"/>), both read
    /// around the level (<see cref="PlaceLevels.Window"/>) and only where the zone is open (<see cref="ZoneGates.Open"/>), as Ask reads them.
    /// Places with no "D<n>" (open world, instances) aren't leveling cells.
    /// </summary>
    public static IReadOnlyList<RouteCell> Cells(IEnumerable<PlaceLevels> own, IEnumerable<PlaceLevels> shared)
    {
        var mine = own.GroupBy(p => p.Place).ToDictionary(g => g.Key, g => g.First());
        var theirs = shared.GroupBy(p => p.Place).ToDictionary(g => g.Key, g => g.First());
        var cells = new List<RouteCell>();
        foreach (var name in mine.Keys.Union(theirs.Keys).Order(StringComparer.Ordinal))
        {
            if (DifficultySuffix.Match(name) is not { Success: true } m) continue;
            int d = int.Parse(m.Groups[1].Value);
            mine.TryGetValue(name, out var a);
            theirs.TryGetValue(name, out var b);
            int levels = Math.Max(a?.Minutes.Length ?? 0, b?.Minutes.Length ?? 0);
            for (int L = 1; L <= levels; L++)
                if (ZoneGates.Open(name, L) && Blend(L, d, name, a, b) is { } cell) cells.Add(cell);
        }
        return cells.OrderBy(c => c.Level).ThenBy(c => c.Difficulty).ToList();
    }

    /// <summary>
    /// Yours shrunk toward the shared by visit counts: your weight is n ÷ (n + the pool's visits, at most <see cref="PriorVisits"/>), so at
    /// your 3rd visit against a well-covered cell the two count equally, and a pool of one visit weighs as one.
    /// </summary>
    private static RouteCell? Blend(int level, int difficulty, string place, PlaceLevels? own, PlaceLevels? shared)
    {
        static (double Hours, double T5, int Visits)? Read(PlaceLevels? p, int L) =>
            p?.Window(L) is { Minutes: > 0 } w ? (w.Minutes / 60, w.T5PerHour, w.Visits) : null;
        var a = Read(own, level);
        var b = Read(shared, level);
        if (a == null && b == null) return null;
        double w = a == null ? 0 : b == null ? 1 : a.Value.Visits / (double)(a.Value.Visits + Math.Min(b.Value.Visits, PriorVisits));
        double hours = (a?.Hours ?? 0) * w + (b?.Hours ?? 0) * (1 - w);
        double t5 = (a?.T5 ?? 0) * w + (b?.T5 ?? 0) * (1 - w);
        var run = own?.RunNear(level) ?? shared?.RunNear(level);
        return new RouteCell(level, difficulty, place, hours, t5, a?.Visits ?? 0, b?.Visits ?? 0, w) { RunHours = run?.Minutes / 60, RunLevels = run?.Levels };
    }

    /// <summary>A cell's finished crawl as a run played at <paramref name="tick"/>: its time, T5-eq at the cell's rate, and its XP in levels of the bar at the penalty now; null with no crawl to read it from.</summary>
    internal RouteCrawl? CrawlOf(RouteCell c, int tick) => c is { RunHours: > 0, RunLevels: { } lv }
        ? new RouteCrawl(c.Place, c.Difficulty, tick, c.RunHours.Value, c.RunHours.Value * c.T5PerHour, lv / Penalty(c.Level), SourceOf(c.OwnVisits, c.SharedVisits))
        : null;

    internal static string SourceOf(int own, int shared) =>
        (own > 0, own == 0 || shared > 0) switch { (true, true) => "your visits and players who share", (true, false) => "your visits", _ => "players who share" };

    private double Penalty(int level) => _xp.At(level);
    /// <summary>Every cell a level has, thin ones too (the solve leaves a thin one aside while a better-covered place has the difficulty).</summary>
    internal IReadOnlyList<RouteCell> CellsAt(int level) => _byLevel.GetValueOrDefault(level) ?? [];

    /// <summary>A cell as a step of its level, at that level's XP penalty.</summary>
    internal RouteStep StepOf(RouteCell c) => Step(c);

    private RouteStep Step(RouteCell c) => new(c.Level, c, c.HoursPerLevel * Penalty(c.Level), c.T5PerLevel * Penalty(c.Level));

    /// <summary>A level's options for a route to pick from: every place, but at each difficulty a thin one (under <see cref="ThinVisits"/> visits) stands aside for a better-covered one.</summary>
    private IEnumerable<RouteCell> Options(int level) =>
        (_byLevel.GetValueOrDefault(level) ?? []).GroupBy(c => c.Difficulty)
            .SelectMany(g => g.Any(c => !Thin(c)) ? g.Where(c => !Thin(c)) : g);

    private static bool Thin(RouteCell c) => c.OwnVisits + c.SharedVisits < ThinVisits;

    /// <summary>The place a level has at a difficulty: the most T5-eq an hour at a farmed difficulty, the fewest hours a level at the others; null with none.</summary>
    public RouteCell? Best(int level, int difficulty)
    {
        var at = Options(level).Where(c => c.Difficulty == difficulty).ToList();
        if (at.Count == 0) return null;
        return _farmed.Contains(difficulty)
            ? at.OrderByDescending(c => c.T5PerHour).ThenBy(c => c.HoursPerLevel).First()
            : at.OrderBy(c => c.HoursPerLevel).First();
    }

    /// <summary>Every option at a level (<see cref="Options"/>) with its hours and T5-eq at that level's XP penalty: what <see cref="RouteShape"/> picks from.</summary>
    internal IReadOnlyList<RouteStep> StepsAt(int level) => Options(level).Select(Step).ToList();

    private IEnumerable<RouteCell> PerDifficulty(int level) =>
        Options(level).Select(c => c.Difficulty).Distinct().Select(d => Best(level, d)!);

    /// <summary>
    /// The route for a choice over levels <paramref name="from"/> up to <paramref name="to"/> (the cap, never fixed here). A level keeps the option that
    /// earns the most T5-eq after charging each hour at k × <paramref name="farmRate"/> (k 0 for Most motes, 2 for Balanced), the fewest hours for Fastest;
    /// ties go to fewer hours. The test is the same level by level, so one pass is exact.
    /// </summary>
    public RoutePlan Solve(RouteChoice choice, double farmRate, int from, int to) => choice switch
    {
        RouteChoice.Fastest => Pick(from, to, null),
        RouteChoice.MostMotes => Pick(from, to, 0),
        _ => Pick(from, to, BalancedTimesFarmRate * farmRate),
    };

    /// <summary>
    /// The route with the most T5-eq per hour of relevel, by Dinkelbach's method: guess the rate λ, take each level's best at T5-eq − λ × hours,
    /// recompute λ from that route, and repeat until it stops rising (exact, and a handful of steps).
    /// </summary>
    public RoutePlan BestRate(int from, int to)
    {
        var plan = Pick(from, to, 0);
        for (int i = 0; i < 100; i++)
        {
            double lambda = plan.T5PerHour ?? 0;
            var next = Pick(from, to, lambda);
            if ((next.T5PerHour ?? 0) <= lambda + 1e-12) break;
            plan = next;
        }
        return plan;
    }

    /// <param name="valueOfHour">What an hour is worth in T5-eq; null: only the hours count.</param>
    private RoutePlan Pick(int from, int to, double? valueOfHour)
    {
        var steps = new List<RouteStep>();
        var gaps = new List<int>();
        for (int L = from; L < to; L++)
        {
            var options = Options(L).ToList();
            if (options.Count == 0) { gaps.Add(L); continue; }
            var best = options.Select(Step).Aggregate((x, y) => Beats(y, x, valueOfHour) ? y : x);
            steps.Add(best);
        }
        return new RoutePlan(steps, gaps);
    }

    private static bool Beats(RouteStep x, RouteStep y, double? v)
    {
        if (v is not { } value) return x.Hours < y.Hours || (x.Hours == y.Hours && x.T5 > y.T5);
        double sx = x.T5 - value * x.Hours, sy = y.T5 - value * y.Hours;
        return sx > sy + 1e-12 || (Math.Abs(sx - sy) <= 1e-12 && x.Hours < y.Hours);
    }

    /// <summary>Your usual over a stretch at one difficulty: its hours and T5-eq at your penalty, the levels with no number, the levels only players who share cover.</summary>
    public StretchEstimate Usual(int from, int to, int difficulty)
    {
        var steps = new List<RouteStep>();
        var missing = new List<int>();
        var sharedOnly = new List<int>();
        for (int L = from; L < to; L++)
        {
            var cell = Best(L, difficulty);
            if (cell == null) { missing.Add(L); continue; }
            if (cell.OwnVisits == 0) sharedOnly.Add(L);
            steps.Add(Step(cell));
        }
        double hours = steps.Sum(s => s.Hours), t5 = steps.Sum(s => s.T5);
        return new StretchEstimate(from, to, difficulty, hours, t5, hours > 0 ? steps.Count / hours : null, hours > 0 ? t5 / hours : null, missing, sharedOnly);
    }

    /// <summary>
    /// The table of switch levels: the harder difficulty (<paramref name="highDifficulty"/>, or the hardest a level has below it) up to a level, then the
    /// fastest. Never switching first, then every <paramref name="step"/>th level down, then fastest from <paramref name="from"/>.
    /// </summary>
    public IReadOnlyList<RouteRow> Rows(int from, int to, int highDifficulty = 4, int step = 5, IEnumerable<int>? also = null)
    {
        var switches = new List<int> { to };
        for (int s = (to - 1) / step * step; s > from; s -= step) if (s < to) switches.Add(s);
        if (from < to) switches.Add(from);
        foreach (var a in also ?? []) if (a > from && a < to) switches.Add(a);   // a level a choice switches at that isn't on a step
        var rows = new List<RouteRow>();
        foreach (var s in switches.Distinct().OrderByDescending(x => x))
        {
            double hours = 0, t5 = 0;
            for (int L = from; L < to; L++)
            {
                var steps = PerDifficulty(L).Select(Step).ToList();
                if (steps.Count == 0) continue;
                var fast = steps.Aggregate((x, y) => Beats(y, x, null) ? y : x);
                var high = L < s ? steps.Where(x => x.Cell.Difficulty <= highDifficulty).OrderByDescending(x => x.Cell.Difficulty).FirstOrDefault() ?? fast : fast;
                hours += high.Hours; t5 += high.T5;
            }
            double? lost = rows.Count > 0 && rows[^1].Hours - hours > 1e-12 ? (rows[^1].T5 - t5) / (rows[^1].Hours - hours) : null;
            rows.Add(new RouteRow(s, highDifficulty, hours, t5, lost));
        }
        return rows;
    }
}
