namespace EqlPathfinder.Engine.Tracking;

/// <summary>
/// How big each level's XP bar is against the one before, and what a crawl's completion XP comes to in a bar (docs/specs/at-cap-levels.md).
/// The game has no XP table in its files, so this is the working one, fitted from 191 crawls (docs/specs/reward-xp-findings.md,
/// "Fitted bar growth"): a refit changes this file and nothing stored. The rule it serves: completion XP = 0.20 x the sum of each
/// kill's percent times its level's bar, in raw XP, at every difficulty and rank.
/// </summary>
public static class XpBars
{
    /// <summary>What a level with no entry grows by: rx.mjs's own stand-in (same-mob growth, the findings' "smooth" bars).</summary>
    private const double Stand = 1.10;

    /// <summary>
    /// Level 50's growth, counted in kills: each kill at 50 matched to the same mob, place and difficulty killed at 49 in the same relevel
    /// (docs/specs/reward-xp-findings.md, "Level 50's bar, counted in kills"; bars.mjs). Counted that way 30/35/40/45 are not bigger
    /// than their neighbours (1.09 to 1.18), so 50 is no "hell level"; the table's x2 there is the chest's, not the bar's. A fit needs a
    /// reward sized inside 50's bar, which no log has before a ding to 51 (12-08).
    /// </summary>
    private const double Level50 = 1.12;   // measured 11-25: pooled 1.110 (19 mobs, 337 kills at 50), that trio's whole stay at 50 1.121 (243 kills; its fill alone 1.166), five relevels' median 1.166 (1.074 to 1.196)

    // The findings' table, level 2 to 49 (the row is the tens, the column the units).
    private static readonly double[] Fitted =
    [
        0, 0, 0.81, 1.46, 1.76, 2.03, 0.79, 1.39, 1.34, 1.25,           // 0-9 (level 1 has no growth)
        1.24, 1.33, 1.35, 0.76, 1.52, 1.15, 1.07, 1.19, 1.13, 1.09,     // 10-19
        1.14, 1.14, 1.08, 1.15, 1.16, 1.13, 1.02, 1.04, 1.14, 1.05,     // 20-29
        1.96, 0.62, 1.08, 1.12, 1.07, 2.12, 0.63, 1.10, 1.08, 1.07,     // 30-39
        2.26, 0.58, 1.12, 1.32, 1.08, 2.02, 0.72, 1.06, 1.01, 1.10,     // 40-49
    ];

    /// <summary>bar(level) / bar(level - 1).</summary>
    public static double Growth(int level) =>
        level <= 1 ? 1 : level < Fitted.Length ? Fitted[level] : level == 50 ? Level50 : Stand;

    /// <summary>The bar of a level in units of level 1's.</summary>
    public static double Bar(int level)
    {
        double b = 1;
        for (int l = 2; l <= level; l++) b *= Growth(l);
        return b;
    }

    /// <summary>A completion XP as the view shows it: percent of the bars its level and the next one hold, and whether it's an estimate.</summary>
    /// <param name="Percent">Percent of the landing level's bar, plus what spilled into the next level's bar when it dinged below the cap.</param>
    /// <param name="CapPercent">Percent of the cap's bar: the whole of a reward read at the cap, the part past the ding to the cap.</param>
    /// <param name="Has">False when the kills gave no XP to estimate from.</param>
    public readonly record struct Completion(double Percent, double CapPercent, bool Has);

    /// <summary>A fifth of the kills' XP, in the landing level's bar: each level's percent is converted to raw XP by its bar, the fifth back into the bar it lands in.</summary>
    public static double Fifth(IReadOnlyDictionary<int, double> killPercentByLevel, int level) => FifthRaw(killPercentByLevel, Bar) * 100 / Bar(level);

    /// <summary>A fifth of the kills' XP as raw XP: each level's percent at <paramref name="bar"/> (a level's raw XP, penalty included when the caller's bar has it).</summary>
    public static double FifthRaw(IReadOnlyDictionary<int, double> killPercentByLevel, Func<int, double> bar)
    {
        double raw = 0;
        foreach (var (l, p) in killPercentByLevel) raw += p / 100 * bar(l);
        return 0.2 * raw;
    }

    /// <summary>
    /// A level's raw XP with the trio's penalty in it (<see cref="XpBars.Bar"/> times <see cref="Analysis.Planner.XpMultiplier"/> of its count at that bar, as it stood
    /// at <paramref name="time"/>); null when there is no roster or trio, which <see cref="Reward"/> reads as no penalty.
    /// </summary>
    public static Func<int, double>? PenalisedBar(Roster? roster, string? trio, DateTime time, TrackerOptions o)
    {
        if (roster == null || string.IsNullOrEmpty(trio)) return null;
        var classes = trio.Split('/');
        return l => Bar(l) * Analysis.Planner.XpMultiplier(roster.TrioRankAt(classes, l, o.BaseCap, time));
    }

    /// <summary>
    /// The completion XP's estimate, worked out from plain values so the community job can call it too.
    /// <paramref name="measured"/> is what dings sized (percent of the landing bar); <paramref name="sizing"/> is a reward still open (it spilled
    /// into the next level when <paramref name="measured"/> is above 0), <paramref name="dingedCap"/> a closed one whose ding was the cap's, and
    /// <paramref name="split"/> one of two in one level (its share is an even split, so it shows its own estimate). <paramref name="barStart"/>
    /// is where the level's bar stood when the line was read, null when not known.
    /// </summary>
    public static Completion Reward(IReadOnlyDictionary<int, double> killPercentByLevel, int level, int cap, double? barStart,
        double measured, bool sizing, bool dingedCap, bool split, bool unknown, Func<int, double>? bar = null)
    {
        double e = Fifth(killPercentByLevel, level);
        if (e <= 0) return new(measured, 0, false);
        double room = barStart is { } b ? Math.Max(0, 100 - b) : double.PositiveInfinity;
        // At the cap the kills' fifth is priced in the cap's own bar, the kills at their own penalty (bar: null is no penalty, as Fifth).
        double Cap(double measuredAtLevel)
        {
            Func<int, double> b = bar ?? Bar;
            return Math.Max(0, FifthRaw(killPercentByLevel, b) - measuredAtLevel / 100 * b(level)) * 100 / b(level + 1);
        }
        if (level >= cap) return new(0, FifthRaw(killPercentByLevel, bar ?? Bar) * 100 / (bar ?? Bar)(level), true);   // no ding can size it
        if (sizing)
            return measured > 0
                ? new(measured + Math.Max(0, e - measured) / Growth(level + 1), 0, true)   // it dinged: the rest is in the next bar
                : new(Math.Min(e, room), 0, true);                                  // no ding within its second: held below the remainder
        if (dingedCap) return new(measured, Cap(measured), true);
        if (split || (unknown && measured <= 0)) return new(Math.Min(e, room), 0, true);
        return new(measured, 0, false);                                              // sized by a ding: the measured one stands
    }
}
