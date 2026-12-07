namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// The board's <see cref="PaceTable"/> from real data (docs/specs/plan-leveling-board.md, decision 4): each relevel's hours at each level from its curve, per XP
/// (divided by that level's multiplier in that relevel), medians for a trio's own and for yours across trios, and players who share as the last layer.
/// </summary>
public static class BoardPace
{
    /// <summary>Your pace at a level is your last this many relevels there: the page's (i) says "from your last 5 relevels".</summary>
    public const int YourLast = 5;

    /// <summary>The active hours at a (possibly fractional) level along a relevel's curve.</summary>
    internal static double HoursAt(IReadOnlyList<CurvePoint> curve, double level)
    {
        int k = 0;
        while (k < curve.Count && curve[k].Level < level) k++;
        if (k == 0) return curve[0].Hours;
        if (k >= curve.Count) return curve[^1].Hours;
        var a = curve[k - 1];
        var b = curve[k];
        return b.Level - a.Level < 1e-9 ? b.Hours : a.Hours + (b.Hours - a.Hours) * (level - a.Level) / (b.Level - a.Level);
    }

    /// <summary>One relevel's hours per XP at each level it played whole, from its first to the one its curve reaches.</summary>
    internal static IEnumerable<(int Level, double Hours)> PerLevel(Journey j)
    {
        var c = j.Curve;
        if (c.Count < 2) yield break;
        int top = (int)Math.Floor(c[^1].Level + 1e-9);
        for (int l = Math.Max(1, j.LevelFrom); l < top; l++)
        {
            double h = HoursAt(c, l + 1) - HoursAt(c, l);
            if (h > 1e-6) yield return (l, h / j.XpAt(l));
        }
    }

    /// <param name="shared">Players who share: hours per level at multiplier 1, indexed by level (null where none); may be null.</param>
    public static PaceTable Of(IReadOnlyList<Journey> journeys, IReadOnlyList<double?>? shared, int maxLevel)
    {
        var all = new List<double>[maxLevel + 1];
        for (int l = 0; l <= maxLevel; l++) all[l] = [];
        var byKey = new Dictionary<string, List<double>[]>();
        foreach (var j in journeys.OrderByDescending(j => j.Start))
        {
            var own = byKey.TryGetValue(j.TrioKey, out var a) ? a : byKey[j.TrioKey] = Enumerable.Range(0, maxLevel + 1).Select(_ => new List<double>()).ToArray();
            foreach (var (l, h) in PerLevel(j).Where(x => x.Level <= maxLevel)) { if (all[l].Count < YourLast) all[l].Add(h); own[l].Add(h); }
        }
        double?[] Med(List<double>[] a) => a.Select(x => x.Count > 0 ? (double?)RouteAnalysis.Median(x) : null).ToArray();
        return new PaceTable(byKey.ToDictionary(x => x.Key, x => Med(x.Value)), Med(all), all.Select(x => x.Count).ToArray(),
            Enumerable.Range(0, maxLevel + 1).Select(l => shared != null && l < shared.Count ? shared[l] : null).ToArray());
    }
}
