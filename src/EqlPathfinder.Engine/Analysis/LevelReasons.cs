using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

public static partial class LevelRaces
{
    /// <summary>A kill-speed stretch shows when kills a minute are this far off your usual there (a tenth).</summary>
    public const double ReasonFrom = 0.10;

    /// <summary>A kill-speed range is cut at every tenth level, and at most this many show.</summary>
    private const int KillStretchesShown = 2;

    /// <summary>
    /// The reason line's numbers (docs/specs/typical-like-for-like.md): kill speed over the relevel's own kills and minutes, by leg, so a D4 level below the cap counts as leveling like any other
    /// (no visit verdicts: the farmed visits' missing kill speed is not read); and for each D3 or D4 stretch its hours beside your fast relevels' there.
    /// <paramref name="members"/> is, per level from <paramref name="from"/>, the relevels that made its usual (null where it has none).
    /// </summary>
    private static LevelReasons ReasonsOf(Info me, List<Info> pool, int from, int now, Func<Info, int, double> scale, List<Info>?[] members)
    {
        int? Diff(int level) => me.Ways[level - from] is { } w && w.Lo == w.Hi && w.Lo >= 0 ? w.Lo : null;
        double? UsualRate(int level)
        {
            var rates = (members[level - from] ?? []).Select(o => (k: o.Kills[level - o.From], m: o.Minutes[level - o.From])).Where(x => x.m > 0 && x.k > 0).Select(x => x.k / x.m).Order().ToList();
            return rates.Count >= MinRelevels ? Quantile(rates, 0.5) : null;
        }
        (double Dev, double Weight)? Dev(List<int> levels)
        {
            double kills = levels.Sum(l => me.Kills[l - from]), expected = levels.Where(l => UsualRate(l) != null).Sum(l => me.Minutes[l - from] * UsualRate(l)!.Value);
            return expected > 0 && kills >= Rates.MinKills ? (kills / expected - 1, levels.Count) : null;
        }

        // Pieces: a run at one exact difficulty, cut at every tenth level; neighbours at one difficulty that run the same way join.
        var pieces = new List<(int D, List<int> Levels)>();
        for (int level = from; level < now; level++)
        {
            if (Diff(level) is not { } d) continue;
            if (pieces.Count > 0 && pieces[^1].D == d && pieces[^1].Levels[^1] == level - 1 && level % 10 != 0) pieces[^1].Levels.Add(level);
            else pieces.Add((d, [level]));
        }
        var joined = new List<(int D, List<int> Levels, double Dev)>();
        foreach (var p in pieces)
        {
            if (Dev(p.Levels) is not { } x || Math.Abs(x.Dev) < ReasonFrom) { joined.Add((p.D, p.Levels, 0)); continue; }
            if (joined.Count > 0 && joined[^1] is var q && q.D == p.D && q.Dev != 0 && Math.Sign(q.Dev) == Math.Sign(x.Dev) && q.Levels[^1] == p.Levels[0] - 1)
            {
                var all = q.Levels.Concat(p.Levels).ToList();
                joined[^1] = (p.D, all, Dev(all)!.Value.Dev);
            }
            else joined.Add((p.D, p.Levels, x.Dev));
        }
        var killSpeed = joined.Where(j => Math.Abs(j.Dev) >= ReasonFrom).OrderByDescending(j => Math.Abs(j.Dev) * j.Levels.Count).Take(KillStretchesShown)
            .OrderBy(j => j.Levels[0]).Select(j => new KillStretch(j.Levels[0], j.Levels[^1] + 1, j.D, Math.Round(j.Dev * 100, MidpointRounding.AwayFromZero))).ToList();

        // The difficulty fact: each D3 or D4 stretch that took 10% more than your fast relevels over the same levels (null where under 3 played one of them).
        double? Hours(IEnumerable<int> levels, int group, bool grouped)
        {
            double sum = 0;
            foreach (int level in levels)
            {
                var hs = pool.Where(o => o.Covers(level) && o.GroupAt(level) == group && o.GroupedAt(level) == grouped).Take(Window).Select(o => LevelRaces.Hours(o, level) * scale(o, level)).Order().ToList();
                if (hs.Count < MinRelevels) return null;
                sum += Quantile(hs, 0.5);
            }
            return sum;
        }
        var facts = new List<DifficultyFact>();
        for (int level = from; level < now;)
        {
            int end = level + 1;
            if (Diff(level) is not { } d || d < 3) { level = end; continue; }
            while (end < now && Diff(end) == d) end++;
            var levels = Enumerable.Range(level, end - level).ToList();
            double mine = levels.Sum(me.Step);
            bool grouped = me.GroupedAt(level);
            var fast = Hours(levels, 0, grouped);
            var d4 = d == 3 ? Hours(levels, 4, grouped) : null;
            if (fast is { } f ? mine >= f * (1 + ReasonFrom) : d4 != null)   // D3 with no fast relevels to set beside it says its D4 hours alone
                facts.Add(new DifficultyFact(level, end, d, mine, fast, d4));
            level = end;
        }
        return new LevelReasons(killSpeed, facts);
    }
}
