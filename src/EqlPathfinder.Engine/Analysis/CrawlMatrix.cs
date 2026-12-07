using System.Text.Json.Serialization;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>Where a <see cref="CrawlCount"/> was counted from, best first (docs/specs/crawl-matrix.md).</summary>
public enum CrawlSource { Here, OtherDifficulty, OneRun, Shared, PerLevel, FarClear }

/// <summary>
/// One crawl as the matrix reads it: where, how hard, the levels it started and ended at, and what it gave in raw XP (the level-1 bar's
/// units, <see cref="Tracking.XpBars"/>, at the XP penalty the crawl was played at: the penalty is a bigger bar, so a crawl's raw XP is the same
/// whatever the rank). <see cref="Trio"/> stays so a later part can ask for one trio's crawls without a new field.
/// </summary>
public sealed record CrawlFact(string Place, int Difficulty, int LevelStart, int LevelEnd, bool Finished, bool Grouped,
    double RawXp, double Minutes, string? Trio, DateTime Start);

/// <summary>
/// What a route stop asks: from <paramref name="From"/> (a fractional level: where the bar stands) to <paramref name="To"/> (held at
/// <paramref name="Cap"/>), at the asked trio's own XP penalty at each level (<paramref name="RankByLevel"/>, <see cref="PlayFacts.RankByLevel"/>).
/// <paramref name="BaseCap"/> is the first expansion's cap: below it only crawls started below it count, past it only those started past it.
/// <paramref name="PerLevelKnown"/>: the place has per-level numbers, the matrix's last source (they stay with their own owner).
/// </summary>
public sealed record CrawlAsk(string Place, int Difficulty, double From, int To, int Cap, Func<int, int> RankByLevel,
    int BaseCap = 50, bool PerLevelKnown = false)
{
    /// <summary>The ask as a value: the same key, the same answer for the same facts.</summary>
    public string Key => $"{Place}|{Difficulty}|{From:0.###}|{To}|{Cap}|{BaseCap}|{PerLevelKnown}|" +
        string.Join(",", Enumerable.Range((int)Math.Floor(From), Math.Max(0, Math.Min(To, Cap) - (int)Math.Floor(From) + 1)).Select(RankByLevel));
}

/// <summary>Rule B: each run read at the cell of the level it starts from. Beside the answer as its check, never shown.</summary>
public sealed record CrawlCheck(int Low, int High, int MinutesLow, int MinutesHigh);

/// <summary>
/// The matrix's answer for one stop. <see cref="Low"/> and <see cref="High"/> are runs (null on <see cref="CrawlSource.PerLevel"/>, which is a time
/// the stop keeps from its own owner); <see cref="Minutes"/> is one guess with its range; <see cref="ReachesFewest"/> and <see cref="ReachesMost"/> are the
/// level after each run at the pool's most and least XP. No words and no trios: the stop copies this whole, and a page says it.
/// </summary>
public sealed record CrawlCount(CrawlSource Source, int? Low, int? High, double? Minutes, int? MinutesLow, int? MinutesHigh,
    IReadOnlyList<double> ReachesFewest, IReadOnlyList<double> ReachesMost, int Crawls, int? FromLevel, int? ToLevel,
    int? Difficulty, bool TimeMayBeOff)
{
    [JsonIgnore] public CrawlCheck? Check { get; init; }
    /// <summary>The count is read with "≈": it is not counted from the player's runs at this difficulty (other difficulty, one run, shared or far clear). The one owner of a stop's <c>guess</c>.</summary>
    public bool Guess => Source is not (CrawlSource.Here or CrawlSource.PerLevel);
}

/// <summary>
/// One run of a place for a token (docs/specs/route-from-runs.md): <see cref="Count"/> is one run (<c>Low</c> = <c>High</c> = 1, the median crawl's minutes, its reach at the
/// pool's most and least XP), <see cref="RawXp"/> the median crawl's XP and <see cref="Levels"/> what that is in levels of the bar at rank 0 from the level asked.
/// </summary>
public sealed record CrawlRun(CrawlCount Count, double RawXp, double Levels);

/// <summary>Other players' crawls for a place (an empty seam until shared-runs-detail fills it).</summary>
public interface ICrawlSource
{
    IReadOnlyList<CrawlFact> Crawls(CrawlAsk ask);
}

/// <summary>
/// How many runs a place takes, counted from the player's own finished crawls there. Rule C: the least and most raw XP of the crawls started within
/// <see cref="Window"/> levels, turned into levels at the asked trio's own bar, so a relevel gives a different answer from the same crawls.
/// Pure: built from <see cref="CrawlFact"/>s and asked with a <see cref="CrawlAsk"/>; nothing is kept across asks.
/// </summary>
public sealed class CrawlMatrix
{
    public const int Window = 5;
    private const double Slack = 1e-9;
    private const int MostRuns = 200;   // a pool whose least XP is 0 never ends: stop counting here
    private readonly ILookup<string, CrawlFact> _byPlace;
    private readonly ICrawlSource? _shared;

    private CrawlMatrix(IEnumerable<CrawlFact> facts, ICrawlSource? shared) { _byPlace = facts.ToLookup(f => f.Place); _shared = shared; }

    public static CrawlMatrix Of(IEnumerable<CrawlFact> facts, ICrawlSource? shared = null) => new(facts, shared);

    /// <summary>The count for a stop, or null when nothing is known there (not even per-level numbers).</summary>
    public CrawlCount? For(CrawlAsk ask)
    {
        int to = Math.Min(ask.To, ask.Cap), level = Level(ask.From);
        if (level >= to) return null;
        var mine = _byPlace[ask.Place].ToList();

        IReadOnlyList<CrawlFact> Cell(IEnumerable<CrawlFact> from, int d, int lv) =>
            from.Where(f => f.Difficulty == d && Counts(f, lv, ask.BaseCap, ask.Cap)).ToList();
        var others = mine.Where(f => f.Difficulty != ask.Difficulty).Select(f => f.Difficulty).Distinct()
            .OrderBy(d => Math.Abs(d - ask.Difficulty)).ThenBy(d => d).ToList();   // a tie goes to the lower, as the script does

        if (Count(ask, to, lv => Cell(mine, ask.Difficulty, lv), CrawlSource.Here, false, one: false) is { } here) return here;
        foreach (var d in others)
            if (Count(ask, to, lv => Cell(mine, d, lv), CrawlSource.OtherDifficulty, true, one: false) is { } other) return other;
        if (Count(ask, to, lv => Cell(mine, ask.Difficulty, lv), CrawlSource.OneRun, false, one: true) is { } one) return one;
        foreach (var d in others)
            if (Count(ask, to, lv => Cell(mine, d, lv), CrawlSource.OneRun, true, one: true) is { } oneOther) return oneOther;
        var shared = _shared?.Crawls(ask) ?? [];
        if (shared.Count > 0)
            foreach (var one2 in new[] { false, true })
                if (Count(ask, to, lv => Cell(shared, ask.Difficulty, lv), CrawlSource.Shared, false, one2) is { } s) return s;
        return ask.PerLevelKnown ? new CrawlCount(CrawlSource.PerLevel, null, null, null, null, null, [], [], 0, null, null, null, false) : null;
    }

    /// <summary>
    /// One run at <paramref name="place"/> and <paramref name="difficulty"/> from the fractional level <paramref name="from"/>: the median of your finished crawls started within
    /// <see cref="Window"/> levels at that difficulty (<see cref="CrawlSource.Here"/>), else at the nearest other difficulty (<see cref="CrawlSource.OtherDifficulty"/>), and only when
    /// no difficulty has one there your nearest crawl at any level (<see cref="CrawlSource.FarClear"/>, a guess). Null: no finished crawl at the place. The one owner of a run's length.
    /// </summary>
    public CrawlRun? OneRun(string place, int difficulty, double from, int cap, Func<int, int> rankByLevel, int baseCap = 50)
    {
        int level = Level(from);
        var mine = _byPlace[place].Where(f => f.Finished && !f.Grouped && f.RawXp > 0).ToList();
        if (mine.Count == 0) return null;
        var ds = mine.Select(f => f.Difficulty).Distinct().OrderBy(d => d == difficulty ? 0 : 1).ThenBy(d => Math.Abs(d - difficulty)).ThenBy(d => d).ToList();
        foreach (var d in ds)
        {
            var pool = mine.Where(f => f.Difficulty == d && Counts(f, level, baseCap, cap)).ToList();
            if (pool.Count > 0) return Run(pool, d == difficulty ? CrawlSource.Here : CrawlSource.OtherDifficulty, d != difficulty, from, cap, rankByLevel);
        }
        var near = mine.OrderBy(f => Math.Abs(f.LevelStart - level)).ThenBy(f => Math.Abs(f.Difficulty - difficulty)).ThenBy(f => f.Difficulty).First();
        var far = mine.Where(f => f.Difficulty == near.Difficulty && f.LevelStart == near.LevelStart).ToList();
        return Run(far, CrawlSource.FarClear, true, from, cap, rankByLevel);
    }

    private static CrawlRun Run(IReadOnlyList<CrawlFact> pool, CrawlSource source, bool mayBeOff, double from, int cap, Func<int, int> rank)
    {
        double lo = pool.Min(f => f.RawXp), hi = pool.Max(f => f.RawXp), raw = Median(pool.Select(f => f.RawXp));
        var count = new CrawlCount(source, 1, 1, Median(pool.Select(f => f.Minutes)), Round(pool.Min(f => f.Minutes)), Round(pool.Max(f => f.Minutes)),
            [Advance(from, hi, rank, cap)], [Advance(from, lo, rank, cap)], pool.Count, pool.Min(f => f.LevelStart), pool.Max(f => f.LevelStart), pool[0].Difficulty, mayBeOff);
        return new CrawlRun(count, raw, Advance(from, raw, _ => 0, cap) - from);
    }

    /// <summary>A finished solo crawl started within the window of the level, on the same side of the first cap (at the cap itself no crawl counts: its XP is bar, not levels; from the first cap once it has risen, those started there and up count).</summary>
    private static bool Counts(CrawlFact f, int level, int baseCap, int cap) =>
        f.Finished && !f.Grouped && Math.Abs(f.LevelStart - level) <= Window &&
        (level < baseCap ? f.LevelStart < baseCap : level > baseCap ? f.LevelStart > baseCap : cap > baseCap && f.LevelStart >= baseCap);

    private static int Level(double pos) => (int)Math.Floor(pos + Slack);

    /// <summary>The runs from <paramref name="cell"/> at the level the stop starts from; null when the pool is the wrong size or gives no XP.</summary>
    private static CrawlCount? Count(CrawlAsk ask, int to, Func<int, IReadOnlyList<CrawlFact>> cell, CrawlSource source, bool mayBeOff, bool one)
    {
        var pool = cell(Level(ask.From));
        if (!Spread(pool, one, f => f.RawXp, out double minXp, out double maxXp) || !(maxXp > 0)) return null;
        Spread(pool, one, f => f.Minutes, out double minMin, out double maxMin);
        var fewest = Path(ask, to, maxXp);
        var most = Path(ask, to, Math.Max(minXp, Slack));
        int lo = fewest.Count, hi = most.Count;
        var check = Check(ask, to, cell, one);
        return new CrawlCount(source, lo, hi, (lo + hi) / 2.0 * Median(pool.Select(f => f.Minutes)),
            Round(lo * Math.Max(0, minMin)), Round(hi * maxMin), fewest, most, pool.Count, pool.Min(f => f.LevelStart), pool.Max(f => f.LevelStart),
            pool[0].Difficulty, mayBeOff)
        { Check = check };
    }

    /// <summary>The least and most of a value over the pool: two or more crawls, or exactly one when <paramref name="one"/>.</summary>
    private static bool Spread(IReadOnlyList<CrawlFact> pool, bool one, Func<CrawlFact, double> of, out double min, out double max)
    {
        min = max = 0;
        if (one ? pool.Count != 1 : pool.Count < 2) return false;
        min = pool.Min(of); max = pool.Max(of);
        return true;
    }

    /// <summary>The level after each run of <paramref name="raw"/> XP, until <paramref name="to"/> is reached.</summary>
    private static List<double> Path(CrawlAsk ask, int to, double raw)
    {
        var path = new List<double>();
        double pos = ask.From;
        while (Level(pos) < to && path.Count < MostRuns) { pos = Advance(pos, raw, ask.RankByLevel, to); path.Add(pos); }
        return path;
    }

    /// <summary>One run of <paramref name="raw"/> XP from <paramref name="pos"/>: each level's bar is the level-1 bar times the trio's penalty there.</summary>
    private static double Advance(double pos, double raw, Func<int, int> rankByLevel, int to)
    {
        int lv = Level(pos);
        double f = Math.Max(0, pos - lv), left = raw;
        while (left > 0 && lv < to)
        {
            double need = (1 - f) * Tracking.XpBars.Bar(lv) * Planner.XpMultiplier(rankByLevel(lv));
            if (left >= need) { left -= need; lv++; f = 0; }
            else { f += left / (Tracking.XpBars.Bar(lv) * Planner.XpMultiplier(rankByLevel(lv))); left = 0; }
        }
        return lv + f;
    }

    /// <summary>Rule B: every run read at the cell of the level it starts from, on the pool's most XP (fewest runs) and its least.</summary>
    private static CrawlCheck? Check(CrawlAsk ask, int to, Func<int, IReadOnlyList<CrawlFact>> cell, bool one)
    {
        (int N, double Minutes)? Sim(bool most)
        {
            double pos = ask.From, mins = 0;
            int n = 0;
            while (Level(pos) < to && n < MostRuns)
            {
                var c = cell(Level(pos));
                if (!Spread(c, one, f => f.RawXp, out double minX, out double maxX) || !((most ? maxX : minX) > 0)) return null;
                Spread(c, one, f => f.Minutes, out double minM, out double maxM);
                pos = Advance(pos, most ? maxX : minX, ask.RankByLevel, to);
                n++;
                mins += Math.Max(0, most ? maxM : minM);
            }
            return (n, mins);
        }
        return Sim(true) is { } a && Sim(false) is { } b
            ? new CrawlCheck(a.N, b.N, Round(Math.Min(a.Minutes, b.Minutes)), Round(Math.Max(a.Minutes, b.Minutes))) : null;
    }

    private static int Round(double x) => (int)Math.Floor(x + 0.5);

    private static double Median(IEnumerable<double> values)
    {
        var s = values.OrderBy(x => x).ToList();
        double i = (s.Count - 1) * 0.5;
        int lo = (int)Math.Floor(i);
        return s[lo] + (s[Math.Min(lo + 1, s.Count - 1)] - s[lo]) * (i - lo);
    }
}
