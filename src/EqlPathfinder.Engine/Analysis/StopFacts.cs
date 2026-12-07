namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// The one owner of a stop's facts for one answer (docs/specs/stop-says-why.md): its reason (<see cref="WhyOf"/>) and its next best way (<see cref="NextBestFor"/>), by the
/// levels it covers, so a stop and a strip box that joins stops read the same function. The next best is solved when first asked and kept with the answer.
/// </summary>
internal sealed class StopFacts(RouteModel model, RouteAsk ask, ShapedRoute route, int to)
{
    private readonly Dictionary<(int From, int To, string Place), NextBest?> _kept = [];
    private IReadOnlyList<RouteStop> _stops = [];
    private Dictionary<int, RouteStep>? _mine;
    private Dictionary<int, RouteStep> Mine => _mine ??= route.Plan.Steps.ToDictionary(s => s.Level);
    public void Stops(IReadOnlyList<RouteStop> stops) => _stops = stops;

    /// <summary>The level the hours reach: where the route's first gap is, else its end. A next best never goes past it.</summary>
    private int Reaches => route.Plan.Gaps.Count > 0 ? route.Plan.Gaps.Min() : to;

    private static string Plural(int n, string one, string many) => $"{n} {(n == 1 ? one : many)}";

    private IEnumerable<RouteStep> Played(int from, int upTo) => Enumerable.Range(from, Math.Max(0, upTo - from)).Where(Mine.ContainsKey).Select(l => Mine[l]);

    /// <summary>Levels of the span that no zone other than <paramref name="place"/> has a number at.</summary>
    private IEnumerable<int> OnlyLevels(string place, int from, int upTo) =>
        Played(from, upTo).Select(s => s.Level).Where(l => model.CellsAt(l).All(c => RouteShape.SamePlace(RouteShape.BaseName(c.Place), RouteShape.BaseName(place))));

    /// <summary>The reason for the levels <paramref name="from"/> to <paramref name="upTo"/> at <paramref name="place"/>, from the cells the route plays there; null when none of them is played.</summary>
    public StopWhy? WhyOf(string place, int from, int upTo)
    {
        var steps = Played(from, upTo).ToList();
        if (steps.Count == 0) return null;
        int own = steps.Max(s => s.Cell.OwnVisits);
        // The runs at the stop's first level that has any, counted at that level alone (never the window around it).
        var first = (steps.FirstOrDefault(s => s.Cell.SharedAt > 0) ?? steps[0]).Cell;
        int runs = first.SharedAt, solo = first.SoloAt;
        var parts = new List<string>();
        if (own > 0) parts.Add($"your {Plural(own, "visit", "visits")} here");
        int? mostFrom = null, mostTo = null;
        if (runs > 0)
        {
            string shared = $"players who share: {Plural(runs, "run", "runs")} at level {first.Level}";
            if (own == 0)
            {
                shared += ", " + (solo == runs ? (runs == 1 ? "solo" : runs == 2 ? "both solo" : "all solo")
                    : solo == 0 ? (runs == 1 ? "in a group" : runs == 2 ? "both in groups" : "all in groups") : $"{solo} solo");
                var busiest = steps.MaxBy(s => s.Cell.SharedAt)!.Cell;
                if (busiest.SharedAt >= 2 * runs)
                {
                    int a = busiest.Level, b = busiest.Level;
                    bool Near(int l) => Mine.TryGetValue(l, out var st) && st.Cell.SharedAt >= busiest.SharedAt * 0.75 && l >= steps[0].Level && l <= steps[^1].Level;
                    while (Near(a - 1)) a--;
                    while (Near(b + 1)) b++;
                    (mostFrom, mostTo) = (a, b + 1);
                    shared += $" · most at {a}–{b + 1}";
                }
            }
            parts.Add(shared);
        }
        string shortWords = own > 0 ? $"your {Plural(own, "visit", "visits")}" : $"players who share: {Plural(runs, "run", "runs")} at {first.Level}";
        var only = OnlyLevels(place, from, upTo).ToList();
        int? onlyFrom = only.Count > 0 ? only.Min() : null, onlyTo = only.Count > 0 ? only.Max() + 1 : null;
        if (onlyFrom != null) parts.Add($"the only place with numbers at {onlyFrom}–{onlyTo}");
        return new StopWhy(string.Join(" · ", parts), shortWords, own, runs, solo, mostFrom, mostTo, onlyFrom, onlyTo);
    }

    /// <summary>The next best way through the levels <paramref name="from"/> to <paramref name="upTo"/> (kept): null when it doesn't apply or can't be made.</summary>
    public NextBest? NextBestFor(int from, int upTo)
    {
        var span = _stops.Where(s => !s.Run && s.From < upTo && from < s.To).ToList();
        if (span.Count == 0) return null;
        var key = (from, upTo, span[0].Place);
        lock (_kept)
        {
            if (!_kept.TryGetValue(key, out var best)) _kept[key] = best = Solve(span, from, upTo);
            return best;
        }
    }

    private NextBest? Solve(List<RouteStop> span, int from, int upTo)
    {
        if (span.Any(s => s.Pinned || s.Try)) return null;
        var steps = Played(from, upTo).ToList();
        int reaches = Reaches;
        if (steps.Count == 0 || from >= reaches || steps.Any(s => s.Cell.OwnVisits > 0)) return null;
        if (OnlyLevels(span[0].Place, from, upTo).Any()) return null;
        var held = new Dictionary<int, RouteCell>(ask.Held ?? new Dictionary<int, RouteCell>());
        foreach (var l in Enumerable.Range(from, upTo - from)) held.Remove(l);
        foreach (var s in route.Plan.Steps.Where(s => s.Level < from || s.Level >= upTo)) held[s.Level] = s.Cell;
        var alt = model.Shape(ask with { Held = held, Without = new RouteWithout(RouteShape.BaseName(span[0].Place), from, upTo) });
        var places = new List<NextBestPlace>();
        foreach (var l in alt.Plan.Legs)
        {
            int a = Math.Max(l.From, from), b = Math.Min(Math.Min(l.To, upTo), reaches);
            if (b > a) places.Add(new NextBestPlace($"{RouteShape.BaseName(l.Place)} D{l.Difficulty}", a, b, l.To > upTo));
        }
        if (places.Count == 0) return null;
        double hours = alt.Hours - route.Hours, t5 = alt.T5 - route.T5;
        var shown = places.Take(3).ToList();
        int more = places.Count - shown.Count;
        string words = string.Join(", then ", shown.Select(p => p.Carries ? $"{p.Name} from {p.From}" : $"{p.Name} {p.From}–{p.To}"))
            + (more > 0 ? $", and {Plural(more, "more place", "more places")}" : "");
        return new NextBest(shown, more, hours, t5, RouteExplore.PriceWords(hours, ask.Choice != RouteChoice.Fastest ? t5 : null), words);
    }
}
