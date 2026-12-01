using EqlPathfinder.Engine.Tracking;
namespace EqlPathfinder.Engine.Analysis;

/// <summary>One crawl of the open relevel: where, at what difficulty, the levels it covered and its active minutes. <paramref name="DingMinutes"/>: the minutes up to the ding when the crawl crossed the cap (null when unknown).</summary>
public sealed record BandCrawl(string Place, int Difficulty, int LevelFrom, int LevelTo, double Minutes, DateTime Start, double? DingMinutes = null);

/// <summary>
/// The levels one run at one place and difficulty gained (<see cref="Levels"/>, 37 = 37 to 38; a level no crawl of the stretch gained is not in it),
/// the hours played, your usual's hours over the levels that have one, and the minutes ahead of it (negative: behind). Both are null when no level has a usual;
/// <see cref="NoUsual"/> lists the levels that have none; <see cref="Shared"/> says the usual rests on players who share for some level.
/// <see cref="JudgedHours"/> is the hours held to the levels that have a usual.
/// </summary>
public sealed record BandStretch(string Place, int Difficulty, int From, int To, double Hours, double? UsualHours, double? AheadMinutes, bool Shared, IReadOnlyList<int> NoUsual,
    IReadOnlyList<int> Levels, double JudgedHours)
{
    /// <summary>"ahead", "behind" or "even" (<see cref="Rates.Way"/>), null with no usual.</summary>
    public string? Way => Rates.Way(AheadMinutes);
}

/// <summary>
/// The relevel so far, stretch by stretch. <see cref="AheadMinutes"/>, <see cref="Hours"/> and <see cref="UsualHours"/> are over the levels that have a usual
/// (null with none): the page draws them and adds nothing up.
/// </summary>
public sealed record BandVerdict(IReadOnlyList<BandStretch> Stretches, double? AheadMinutes, IReadOnlyList<int> NoUsual, double? Hours, double? UsualHours)
{
    /// <summary>"ahead", "behind" or "even" (<see cref="Rates.Way"/>), null with no usual.</summary>
    public string? Way => Rates.Way(AheadMinutes);
}

/// <summary>Consecutive levels of the route at one difficulty (<see cref="To"/> is the level reached).</summary>
public sealed record RouteRun(int Difficulty, int From, int To);

/// <summary>
/// The route ahead: its hours (travel included: <see cref="Moves"/> moves at <see cref="MinutesPerMove"/>, added to the leg each move starts), legs, the
/// difficulty runs they make, the levels (<see cref="NoHoursFrom"/> to <see cref="NoHoursTo"/>, reached) nobody has numbers for, and the levels that rest on players who share alone.
/// </summary>
public sealed record RouteAhead(double Hours, IReadOnlyList<RouteLeg> Legs, int? NoHoursFrom, int? NoHoursTo, IReadOnlyList<int> SharedLevels, IReadOnlyList<RouteRun> Runs, int Moves, double MinutesPerMove);

/// <summary>
/// Play that has left the route (docs/specs/off-route-both-ways.md D1): the level the new run began at, its crawls and minutes off the route, the difficulty it played most,
/// and, read from the level reached: the difficulty the route has there, the level where it changes class, and its words. <see cref="Offer"/> is the choice the notice offers.
/// </summary>
public sealed record OffRoute(int SinceLevel, int Crawls, double Minutes, int Difficulty, int? RouteSwitchLevel, int? RouteDifficulty = null)
{
    /// <summary>The choice the notice offers from here: <see cref="RoutePrefs.MostMotes"/> when play went harder than the route, else <see cref="RoutePrefs.Fastest"/>.</summary>
    public string Offer { get; init; } = RoutePrefs.Fastest;
    /// <summary>The route's own words the notice ends with, from the level reached: <c>D2 to 50</c>, <c>D0–D2 to 50</c>.</summary>
    public string? RouteWords { get; init; }
}

/// <summary>
/// Home judges a relevel stretch by stretch against your usual at that difficulty (<see cref="RouteModel.Usual"/>), whatever the rest of the
/// relevel was (docs/specs/compare-by-band.md). Plain inputs and outputs.
/// </summary>
internal static class BandCompare
{
    private sealed class Piece(string place, int d, int from, int to, double min)
    {
        public readonly string Place = place;
        public readonly int D = d;
        public readonly SortedSet<int> Levels = [.. Enumerable.Range(from, Math.Max(0, to - from))];
        public double Min = min;
    }

    /// <summary>
    /// The crawls in time order, one stretch for each run at one place and difficulty (a crawl that gained no level goes with the stretch before it, or the
    /// one after when it is first), each against your usual over the levels its crawls gained. A stretch judged on only some of its levels is held to its share of the minutes.
    /// </summary>
    public static BandVerdict Judge(IReadOnlyList<BandCrawl> crawls, RouteModel usual, int? cap = null)
    {
        var pieces = new List<Piece>();
        double carry = 0;
        foreach (var c0 in crawls.OrderBy(c => c.Start))
        {
            // A relevel ends at the ding to the cap (docs/pace.md, "The bar at the cap"): a crawl from the cap counts for nothing; one across it counts to the cap
            // and, with the ding's time known, only to the ding (design.md rule 25).
            if (cap is { } cp && c0.LevelFrom >= cp) continue;
            var c = cap is { } cp2 && c0.LevelTo >= cp2 ? c0 with { LevelTo = cp2, Minutes = c0.DingMinutes is { } dm ? Math.Min(c0.Minutes, dm) : c0.Minutes } : c0;
            if (c.LevelTo <= c.LevelFrom)
            {
                if (pieces.Count > 0) pieces[^1].Min += c.Minutes; else carry += c.Minutes;
            }
            else if (pieces.Count > 0 && pieces[^1].D == c.Difficulty && pieces[^1].Place == c.Place)
            {
                for (int L = c.LevelFrom; L < c.LevelTo; L++) pieces[^1].Levels.Add(L);
                pieces[^1].Min += c.Minutes;
            }
            else
            {
                pieces.Add(new Piece(c.Place, c.Difficulty, c.LevelFrom, c.LevelTo, c.Minutes + carry));
                carry = 0;
            }
        }
        var stretches = pieces.Select(p =>
        {
            double uh = 0;
            var missing = new List<int>();
            bool shared = false;
            foreach (var L in p.Levels)
            {
                var u = usual.Usual(L, L + 1, p.D);
                uh += u.Hours;
                missing.AddRange(u.Missing);
                shared |= u.SharedOnly.Count > 0;
            }
            int covered = p.Levels.Count - missing.Count;
            double hours = p.Min / 60, judged = hours * covered / p.Levels.Count;
            return new BandStretch(p.Place, p.D, p.Levels.Min, p.Levels.Max + 1, hours, covered > 0 ? uh : null, covered > 0 ? (uh - judged) * 60 : null, shared, missing, p.Levels.ToList(), judged);
        }).ToList();
        var js = stretches.Where(s => s.AheadMinutes != null).ToList();
        return new BandVerdict(stretches, js.Count > 0 ? js.Sum(s => s.AheadMinutes!.Value) : null, stretches.SelectMany(s => s.NoUsual).ToList(),
            js.Count > 0 ? js.Sum(s => s.JudgedHours) : null, js.Count > 0 ? js.Sum(s => s.UsualHours!.Value) : null);
    }

    /// <summary>
    /// The race's blue line: the hours your usual takes to reach each level, at the difficulty each stretch was played. It starts at the first
    /// stretch's first level at 0 h and stops before the first level with no usual (the line never jumps over a gap).
    /// </summary>
    public static IReadOnlyList<CurvePoint> UsualCurve(BandVerdict verdict, RouteModel usual)
    {
        var points = new List<CurvePoint>();
        double h = 0;
        foreach (var s in verdict.Stretches)
            foreach (int L in s.Levels)
            {
                var u = usual.Usual(L, L + 1, s.Difficulty);
                if (u.Missing.Count > 0) return points;
                if (points.Count == 0) points.Add(new CurvePoint(0, L));
                h += u.Hours;
                points.Add(new CurvePoint(Math.Round(h, 4), L + 1));
            }
        return points;
    }

    /// <summary>Your usual along the route a choice picks from <paramref name="level"/> to <paramref name="cap"/>, at your XP (the model's) per level.</summary>
    public static RouteAhead Ahead(RouteModel model, RouteChoice choice, double farmRate, int level, int cap)
    {
        return Ahead(model.Solve(choice, farmRate, level, cap));
    }

    /// <summary>The same for a plan already shaped (Like you play, a switch-level row, pins).</summary>
    public static RouteAhead Ahead(RoutePlan plan)
    {
        // Each move to a new place costs travel, added to the leg it starts.
        double move = Ask.SwitchMinutes / 60;
        var legs = plan.Legs.Select((l, i) => i == 0 ? l : l with { Hours = l.Hours + move }).ToList();
        var runs = new List<RouteRun>();
        foreach (var l in legs)
            if (runs.Count > 0 && runs[^1].Difficulty == l.Difficulty && runs[^1].To == l.From) runs[^1] = runs[^1] with { To = l.To };
            else runs.Add(new RouteRun(l.Difficulty, l.From, l.To));
        return new RouteAhead(legs.Sum(l => l.Hours), legs, plan.Gaps.Count > 0 ? plan.Gaps.Min() + 1 : null, plan.Gaps.Count > 0 ? plan.Gaps.Max() + 1 : null,
            plan.Steps.Where(s => s.Cell.OwnVisits == 0).Select(s => s.Level).ToList(), runs, Math.Max(0, legs.Count - 1), Ask.SwitchMinutes);
    }
}

/// <summary>
/// Whether play has left the route (docs/specs/routes-design.md, "Off your route"): a change-point in the difficulty of the crawls, not a fixed
/// window, then an hour and at least two crawls in a difficulty the route doesn't have at those levels.
/// </summary>
public static class SwitchDetector
{
    private const double MinShift = 1.5;
    private const double MinStatistic = 6;
    public const int MinCrawls = 2;
    public const double MinMinutes = 60;

    /// <param name="routeDifficultyAt">The difficulty the route plays at a level; null where it has none.</param>
    /// <param name="farmed">Difficulties that count as "hard" (D3 and D4 unless this says); the others are "fast". A route is off when the class differs.</param>
    public static OffRoute? Find(IReadOnlyList<BandCrawl> crawls, Func<int, int?> routeDifficultyAt, IReadOnlySet<int>? farmed = null)
    {
        farmed ??= new HashSet<int> { 3, 4 };
        var cs = crawls.OrderBy(c => c.Start).ToList();
        if (cs.Count < MinCrawls + 1) return null;
        int at = LastChange(cs.Select(c => (double)c.Difficulty).ToArray(), 0, cs.Count);
        if (at < 0) return null;
        var run = cs.Skip(at).ToList();
        var off = run.Where(c => routeDifficultyAt(c.LevelFrom) is { } r && farmed.Contains(r) != farmed.Contains(c.Difficulty)).ToList();
        double minutes = off.Sum(c => c.Minutes);
        if (off.Count < MinCrawls || minutes < MinMinutes) return null;
        int since = run[0].LevelFrom;
        int played = off.GroupBy(c => c.Difficulty).OrderByDescending(g => g.Count()).First().Key;
        // The route from the level reached (D1): nothing to say when it plays the run's class there, or has no difficulty (the cap).
        int reached = cs[^1].LevelTo;
        if (routeDifficultyAt(reached) is not { } start || farmed.Contains(start) == farmed.Contains(played)) return null;
        int? routeSwitch = null;
        int lo = start, hi = start, end = reached + 1;
        for (int L = reached + 1; L <= reached + 100; L++)
        {
            if (routeDifficultyAt(L) is not { } d) { end = L; break; }
            if (farmed.Contains(d) != farmed.Contains(start)) { routeSwitch = L; end = L; break; }
            lo = Math.Min(lo, d); hi = Math.Max(hi, d);
            end = L + 1;
        }
        string words = $"D{(lo == hi ? lo.ToString() : $"{lo}–D{hi}")} to {end}";
        return new OffRoute(since, off.Count, minutes, played, routeSwitch, start) { Offer = farmed.Contains(played) ? RoutePrefs.MostMotes : RoutePrefs.Fastest, RouteWords = words };
    }

    /// <summary>
    /// The index where the last run of crawls begins, or -1 for none. CUSUM: the cumulative sum of each value's distance from the mean peaks
    /// where the mean shifts; the shift counts when it is big enough, and the tail is split again.
    /// </summary>
    private static int LastChange(double[] x, int lo, int hi)
    {
        int n = hi - lo;
        if (n < 2) return -1;
        double mean = 0;
        for (int i = lo; i < hi; i++) mean += x[i] / n;
        double sum = 0, peak = 0;
        int at = -1;
        for (int k = lo + 1; k < hi; k++)
        {
            sum += x[k - 1] - mean;
            if (Math.Abs(sum) > Math.Abs(peak) + 1e-12) { peak = sum; at = k; }
        }
        if (at < 0) return -1;
        int n1 = at - lo, n2 = hi - at;
        double m1 = x.Skip(lo).Take(n1).Average(), m2 = x.Skip(at).Take(n2).Average();
        if (Math.Abs(m2 - m1) < MinShift || (double)n1 * n2 / n * (m2 - m1) * (m2 - m1) < MinStatistic) return -1;
        var later = LastChange(x, at, hi);
        return later >= 0 ? later : at;
    }
}
