namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// How a relevel went, in words: <c>D4 1–36 · D2 36–50</c>. Folded once here by the six steps of docs/specs/relevels-how-it-went.md;
/// pages show <see cref="Journey.StretchWords"/> as given and never fold it. Reads the journey's legs: a leg's levels are spread
/// evenly over the levels it covers, so each level takes the way that earned most of its bar.
/// </summary>
public static class RelevelStretches
{
    /// <summary>A way of playing: D<paramref name="Lo"/> to D<paramref name="Hi"/>, the open world (both -1), or an instance with no difficulty (both -2: a Solo or Group instance).</summary>
    private readonly record struct Way(int Lo, int Hi)
    {
        public static readonly Way OpenWorld = new(-1, -1), Instance = new(-2, -2);
        public bool Low => Lo >= 0 && Hi <= 2;
        public override string ToString() => Lo == -2 ? "instance" : Lo < 0 ? "open world" : Lo == Hi ? $"D{Lo}" : $"D{Lo}–D{Hi}";
    }

    private sealed class Stretch(Way way, int from, int to)
    {
        public Way Way = way;
        public int From = from, To = to;
        public int Levels => To - From;
    }

    /// <summary>The words for <paramref name="legs"/> from level <paramref name="from"/> up to (not including) <paramref name="end"/>; null when nothing was played.</summary>
    public static string? Of(IReadOnlyList<JourneyLeg> legs, int from, int end)
    {
        var ways = Ways(legs, from, end);
        if (ways.Length == 0 || ways[0] == null) return null;

        // Step 2: levels side by side with the same way are one stretch.
        var stretches = new List<Stretch>();
        for (int i = 0; i < ways.Length; i++) stretches.Add(new(ways[i]!.Value, from + i, from + i + 1));
        Settle(stretches, false);
        // Step 3: a stretch under 3 levels joins the neighbour it touches that has more levels (the one before, when equal).
        while (stretches.Count > 1 && stretches.Where(s => s.Levels < 3).MinBy(s => s.Levels) is { } small)
            Join(stretches, small, false);
        // Step 4: D0, D1 and D2 side by side join.
        Settle(stretches, true);
        // Step 5: at most three stretches: while there are more, the shortest joins its larger neighbour.
        while (stretches.Count > 3) Join(stretches, stretches.MinBy(s => s.Levels)!, true);
        return string.Join(" · ", stretches.Select(s => $"{s.Way} {s.From}–{s.To}"));
    }

    /// <summary>Step 1 and the fill: each level from <paramref name="from"/> up to <paramref name="end"/> takes the way that earned most of its XP; empty when nothing was played.</summary>
    private static Way?[] Ways(IReadOnlyList<JourneyLeg> legs, int from, int end)
    {
        if (end <= from || legs.Count == 0) return [];
        // Step 1: each level takes the way most of its XP was earned in.
        var xp = new Dictionary<Way, double>[end - from];
        foreach (var leg in legs)
        {
            if (leg.LevelFrom is not { } a || leg.Levels <= 0) continue;
            var way = leg.Kind == "open world" ? Way.OpenWorld : leg.Difficulty is { } d ? new Way(d, d) : Way.Instance;
            double b = leg.LevelTo is { } t && t > a ? t : a + 1;
            for (int level = Math.Max(a, from); level < Math.Min((int)Math.Ceiling(b), end); level++)
            {
                double share = leg.Levels * (Math.Min(level + 1, b) - Math.Max(level, a)) / (b - a);
                if (share <= 0) continue;
                var at = xp[level - from] ??= [];
                at[way] = at.GetValueOrDefault(way) + share;
            }
        }
        var ways = new Way?[end - from];
        for (int i = 0; i < ways.Length; i++)
            if (xp[i] is { Count: > 0 } at) ways[i] = at.OrderByDescending(x => x.Value).First().Key;
        // A level nobody has XP for takes the way before it (the first, the way after it).
        for (int i = 1; i < ways.Length; i++) ways[i] ??= ways[i - 1];
        for (int i = ways.Length - 2; i >= 0; i--) ways[i] ??= ways[i + 1];
        return ways;
    }

    /// <summary>
    /// The difficulty each level from <paramref name="from"/> up to <paramref name="end"/> was played at (<see cref="Of"/>'s step 1), as the race compares it:
    /// <c>Lo</c> to <c>Hi</c> (D0 to D2 are one <c>Group</c>, 0), -1 the open world, -2 an instance with no difficulty. Null where the legs say nothing.
    /// </summary>
    internal static (int Lo, int Hi, int Group)?[] WaysByLevel(IReadOnlyList<JourneyLeg> legs, int from, int end) =>
        Ways(legs, from, end).Select(w => w is { } x ? ((int, int, int)?)(x.Lo, x.Hi, x.Low ? 0 : x.Lo) : null).ToArray();

    /// <summary>The same way side by side is one stretch, and so are D0, D1 and D2 (step 4: named by the lowest and the highest).</summary>
    private static void Settle(List<Stretch> stretches, bool low)
    {
        for (int i = 1; i < stretches.Count;)
        {
            var (p, q) = (stretches[i - 1], stretches[i]);
            if (p.Way == q.Way || (low && p.Way.Low && q.Way.Low))
            {
                p.Way = new(Math.Min(p.Way.Lo, q.Way.Lo), Math.Max(p.Way.Hi, q.Way.Hi));
                p.To = q.To;
                stretches.RemoveAt(i);
            }
            else i++;
        }
    }

    /// <summary>The stretch takes its larger neighbour's way (the one before, when equal), and the neighbours settle again.</summary>
    private static void Join(List<Stretch> stretches, Stretch s, bool low)
    {
        int i = stretches.IndexOf(s);
        var before = i > 0 ? stretches[i - 1] : null;
        var after = i < stretches.Count - 1 ? stretches[i + 1] : null;
        s.Way = (before, after) switch
        {
            (null, { } n) => n.Way,
            ({ } n, null) => n.Way,
            ({ } b, { } a) => a.Levels > b.Levels ? a.Way : b.Way,
            _ => s.Way,
        };
        Settle(stretches, low);
    }
}
