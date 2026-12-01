using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// One relevel the log saw, played or not. <see cref="Level"/> is where its loadout is (the cap when it's done);
/// <see cref="Journey"/> is its crawls, hours and route, null until you've played it (a reincarnation with no visits
/// after it has no journey); <see cref="JourneyIndex"/> is that journey's place in the list given to <see cref="Relevels.Of"/>.
/// <see cref="Number"/> is its place among every relevel by when it started, finished or not. <see cref="EventAt"/> is the time of the reincarnation the log saw for it (null for a journey with none): a plan run is matched to its relevel by it.
/// </summary>
public sealed record Relevel(string Trio, string TrioKey, string? Race, DateTime Reincarnated, int Level, bool Done, Journey? Journey, int? JourneyIndex, int Number, DateTime? EventAt = null);

public static class Relevels
{
    /// <summary>How far apart a journey and a reincarnation event can be and still be one relevel; Campaign groups bursts by it too.</summary>
    public static readonly TimeSpan PairWindow = TimeSpan.FromSeconds(300);

    /// <summary>
    /// Every relevel, oldest first. They come from the reincarnations the log saw (a race with its three classes in one burst,
    /// <see cref="Campaign.Events"/>), each loadout's level from the roster, never a guess. A journey, when there is one, is the
    /// same relevel and adds its hours and route. A journey with no reincarnation event (an older state) still counts.
    /// </summary>
    public static List<Relevel> Of(Roster roster, IReadOnlyList<Journey> journeys, int cap, Func<DateTime, int>? capOn = null)
    {
        var used = new HashSet<int>();
        // GKey is the row's group: the rows of one reincarnation (a loadout played apart, one journey each) are one relevel and take one Number.
        var rows = new List<(string Trio, string Key, string? Race, DateTime At, int Level, bool Done, int? Index, DateTime? Ev, string GKey, DateTime Sub)>();
        // A journey is the event nearest it in time, within 300 s; the classes are not compared (a burst of reincarnations
        // minutes apart gives events other classes than the journeys have). A journey is its race's event first (a burst's journeys share one
        // time, so the nearest time alone can pair a journey with another race's reincarnation); the nearest pairs of each kind are made first.
        var events = Campaign.Events(roster);
        var pairs = new List<(int E, int J, double Gap, bool OtherRace)>();
        for (int k = 0; k < events.Count; k++)
            for (int i = 0; i < journeys.Count; i++)
            {
                double gap = (journeys[i].Reincarnated - events[k].At).Duration().TotalSeconds;
                if (gap <= PairWindow.TotalSeconds) pairs.Add((k, i, gap, journeys[i].Race != null && journeys[i].Race != events[k].Race));
            }
        var matched = new Dictionary<int, int>();
        var siblings = new Dictionary<int, List<int>>();
        foreach (var p in pairs.OrderBy(p => p.OtherRace).ThenBy(p => p.Gap).ThenBy(p => journeys[p.J].Start))
            if (!matched.ContainsKey(p.E) && used.Add(p.J))
            {
                matched[p.E] = p.J;
                // Every journey of the same reincarnation is the same relevel, played apart.
                siblings[p.E] = Enumerable.Range(0, journeys.Count).Where(i => i != p.J && journeys[i].Reincarnated == journeys[p.J].Reincarnated && (journeys[i].Race == null || journeys[p.J].Race == null || journeys[i].Race == journeys[p.J].Race) && used.Add(i)).ToList();
            }
        for (int k = 0; k < events.Count; k++)
        {
            var e = events[k];
            if (matched.TryGetValue(k, out int idx))
            {
                var j = journeys[idx];
                rows.Add((j.Trio, j.TrioKey, j.Race ?? e.Race, j.Reincarnated, j.Level, j.Done, idx, e.At, j.TrioKey, j.Start));
                foreach (int si in siblings.GetValueOrDefault(k) ?? [])
                    rows.Add((journeys[si].Trio, journeys[si].TrioKey, journeys[si].Race ?? e.Race, journeys[si].Reincarnated, journeys[si].Level, journeys[si].Done, si, e.At, j.TrioKey, journeys[si].Start));
                continue;
            }
            // Not played: a class reincarnated again since left it at the cap (reincarnating needs it), otherwise the lowest
            // of its classes' levels (a reincarnation sets it to 1).
            var incs = e.Classes.Select(c => roster.Classes.GetValueOrDefault(c)).ToList();
            bool left = incs.Any(i => i != null && i.Seen.Any(t => t > e.At.AddSeconds(30)));
            int level = left ? (capOn?.Invoke(incs.SelectMany(i => i?.Seen ?? new List<DateTime>()).Where(t => t > e.At.AddSeconds(30)).DefaultIfEmpty(e.At).Min()) ?? cap) : Math.Min(cap, incs.Select(i => i?.Level ?? 1).DefaultIfEmpty(1).Min());
            rows.Add((e.TrioKey, e.TrioKey, e.Race, Journeys.BurstOf(roster, e.At), level, left || level >= cap || (incs.Count > 0 && incs.All(i => i?.ReachedCap != null)), null, e.At, e.TrioKey, DateTime.MinValue));
        }
        for (int i = 0; i < journeys.Count; i++)
            if (!used.Contains(i)) rows.Add((journeys[i].Trio, journeys[i].TrioKey, journeys[i].Race, journeys[i].Reincarnated, journeys[i].Level, journeys[i].Done, i, null, journeys[i].TrioKey, journeys[i].Start));
        var ordered = rows.OrderBy(r => r.At).ThenBy(r => r.GKey, StringComparer.Ordinal).ThenBy(r => r.Sub).ThenBy(r => r.Key, StringComparer.Ordinal).ToList();
        int number = 0;
        string? lastGroup = null;
        DateTime lastAt = default;
        return ordered.Select(r =>
        {
            if (lastGroup != r.GKey || lastAt != r.At) number++;
            (lastGroup, lastAt) = (r.GKey, r.At);
            return new Relevel(r.Trio, r.Key, r.Race, r.At, r.Level, r.Done, r.Index is { } x ? journeys[x] : null, r.Index, number, r.Ev);
        }).ToList();
    }
}
