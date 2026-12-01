using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// The levels a run is costed over, cut where the count of reincarnations changes: from 1 to the first cap, then from each next cap
/// up to the cap now (counts only change at the caps, <see cref="Incarnation.SeenLevels"/>). <see cref="Weights"/> is each zone's share of the
/// XP of the bars (<see cref="XpBars.Bar"/>); the offsets are each class's and race's count in a zone less its count to the first cap, so
/// a reincarnation planned at the cap now adds one to every zone. One zone (<see cref="Single"/>) is today's run cost. Never stored.
/// </summary>
public sealed class RankZones
{
    public IReadOnlyList<double> Weights { get; }
    /// <summary>Count in the zone less <see cref="Incarnation.Rank"/>, by zone then by <see cref="ClassNames.All"/> index.</summary>
    internal int[][] ClassOff { get; }
    /// <summary>The same by zone then by <see cref="ClassNames.Races"/> index. Only <see cref="Key"/> reads it: the race never counts toward a run's cost, but a different race history is a different roster.</summary>
    internal int[][] RaceOff { get; }
    public int Count => Weights.Count;

    public RankZones(IReadOnlyList<double> weights, int[][] classOff, int[][] raceOff)
    {
        Weights = weights;
        ClassOff = classOff;
        RaceOff = raceOff;
    }

    /// <summary>One zone, no offsets: every bar at the count to the first cap.</summary>
    public static RankZones Single { get; } = new([1.0], [new int[ClassNames.All.Count]], [new int[ClassNames.Races.Count]]);

    /// <summary>What the cache of a plan built over these zones is keyed on.</summary>
    public string Key => string.Join(",", Weights.Select(w => Math.Round(w, 6))) + "|" + string.Join(";", ClassOff.Select(z => string.Join(",", z))) + "|" + string.Join(";", RaceOff.Select(z => string.Join(",", z)));

    /// <summary>The zones for the bars 1 to <paramref name="capNow"/> - 1; one zone while the cap now is the first expansion's cap or less.</summary>
    public static RankZones Of(Roster roster, IReadOnlyList<Expansion> expansions, int capNow, int baseCap)
    {
        var starts = new List<int> { 1 };
        starts.AddRange(expansions.Select(e => e.LevelCap).Distinct().Where(c => c >= baseCap && c < capNow).Order());
        if (starts.Count == 1) return Single;
        var weights = new List<double>();
        for (int z = 0; z < starts.Count; z++)
        {
            int end = z + 1 < starts.Count ? starts[z + 1] : capNow;
            weights.Add(Enumerable.Range(starts[z], end - starts[z]).Sum(XpBars.Bar));
        }
        double total = weights.Sum();
        var classOff = starts.Select(s => ClassNames.All.Select(c => Off(roster.Classes.GetValueOrDefault(c.Abbrev), s, baseCap)).ToArray()).ToArray();
        var raceOff = starts.Select(s => ClassNames.Races.Select(r => Off(roster.Races.GetValueOrDefault(r), s, baseCap)).ToArray()).ToArray();
        return new RankZones(weights.Select(w => w / total).ToList(), classOff, raceOff);
    }

    private static int Off(Incarnation? i, int level, int baseCap) => i == null ? 0 : i.RankAt(level, baseCap) - i.Rank;
}
