using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;

namespace EqlPathfinder.Engine.Tracking;

/// <summary>
/// What a visit's bar at the cap is worth (docs/specs/at-cap-levels.md). The bar is kept toward the next cap, and lost when the trio
/// that filled it reincarnates before the cap rises. Never stored: it is hindsight, and changes when a later reincarnation is read.
/// </summary>
public static class CapBank
{
    /// <summary>True when a reincarnation clearly on this visit's loadout followed it before the cap rose: the bar it filled is lost.</summary>
    public static bool Lost(Visit visit, Roster roster, TrackerOptions o) => LostAt(visit, roster, o) != null;

    /// <summary>
    /// When that reincarnation was, else null. Clear means: the visit filled the bar (at the cap, or dinged it), its trio is named by a /who inside
    /// it (a slot's memory is not enough), all three classes reincarnated together after it (<see cref="Campaign.Events"/>, the one grouping
    /// <see cref="Relevels.Of"/> uses), and no expansion raised the cap in between.
    /// </summary>
    public static DateTime? LostAt(Visit v, Roster roster, TrackerOptions o)
    {
        if (!v.TrioConfirmed || string.IsNullOrEmpty(v.Trio)) return null;
        int cap = o.CapOn(v);
        if (!(v.LevelStart is { } ls && ls >= cap) && v.CapDingAt == null) return null;
        var end = v.EndTime > v.Start ? v.EndTime : v.Start;
        var classes = v.Trio.Split('/').Select(c => c.Trim()).Where(c => c.Length > 0).Order(StringComparer.OrdinalIgnoreCase).ToList();
        foreach (var e in Campaign.Events(roster))
        {
            if (e.At <= end) continue;
            if (!e.Classes.Order(StringComparer.OrdinalIgnoreCase).SequenceEqual(classes, StringComparer.OrdinalIgnoreCase)) continue;
            // The cap rose before it: the bar was carried into the new cap, not lost.
            if (o.CapOn(e.At) > cap) return null;
            return e.At;
        }
        return null;
    }

    /// <summary>
    /// The classes of the visit's trio that lost its bar: each one's own reincarnation after the visit, before the cap rose (per-character-xp). The other classes keep theirs.
    /// Same visit rules as <see cref="LostAt"/>: it filled the bar, and its trio is named by a /who inside it.
    /// </summary>
    public static IReadOnlySet<string> LostClasses(Visit v, Roster roster, TrackerOptions o)
    {
        var lost = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!v.TrioConfirmed || string.IsNullOrEmpty(v.Trio)) return lost;
        int cap = o.CapOn(v);
        if (!(v.LevelStart is { } ls && ls >= cap) && v.CapDingAt == null) return lost;
        var end = v.EndTime > v.Start ? v.EndTime : v.Start;
        foreach (var c in v.Trio.Split('/').Select(x => ClassNames.Abbrev(x)))
            if (roster.Classes.TryGetValue(c, out var inc) && inc.Seen.Where(t => t > end).OrderBy(t => t).Cast<DateTime?>().FirstOrDefault() is { } first && o.CapOn(first) <= cap) lost.Add(c);
        return lost;
    }
}
