using EqlPathfinder.Engine.Analysis;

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
}
