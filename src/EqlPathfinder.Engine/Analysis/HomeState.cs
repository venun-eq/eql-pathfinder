using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// An open relevel as Home lists it: its place among every relevel by when it started, its loadout's level (from the roster),
/// and its journey's index in <c>reinc.journeys</c> (null when it hasn't been played).
/// </summary>
public sealed record HomeRelevel(string Trio, string TrioKey, string? Race, DateTime Reincarnated, int Number, int Level, int? JourneyIndex)
{
    /// <summary>The old cap, for a relevel that started by leveling past it with no reincarnation (Kunark day one: 50 → 55); null for a reincarnation's. It is never one of <see cref="Relevels.Of"/>'s, so Campaign counts no run for it.</summary>
    public int? PastCap { get; init; }
    /// <summary>The levels left to the cap, for a day-one relevel (the page only draws it); null for a reincarnation's.</summary>
    public int? ToGo { get; init; }
    /// <summary>The time of the reincarnation the log saw for it: <see cref="RelevelNumbers"/> numbers it by this. Engine only.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public DateTime? EventAt { get; init; }
}

/// <summary>
/// Which of Home's five states to show: "farming" (at the cap), "relevel" (below it, on a trio and race with a relevel
/// open), "leveling", "swapped" (below the cap, the loadout not known, a relevel open) and "nolevel" (no level line yet).
/// <see cref="Now"/> is the relevel on now; <see cref="Parked"/> the other open ones (all of them when none is on now);
/// <see cref="NextNumber"/> the number a relevel started next would have.
/// </summary>
public sealed record HomeNow(string Mode, int? Level, int Cap, HomeRelevel? Now, IReadOnlyList<HomeRelevel> Parked, int NextNumber)
{
    /// <summary>The loadout slot on and how it is known, when the game's files have named one (current-loadout).</summary>
    public LoadoutOn? Loadout { get; init; }
    /// <summary>Before the next cap's day: what Campaign does with the trio on now, and at the cap how full its bar is (<see cref="CapFills"/>); null otherwise.</summary>
    public CapFill? CapFill { get; init; }
    /// <summary>Kunark day one: the play past the old cap as one stretch (<see cref="Journeys.PastCap"/>), for the day-one relevel only; null when none was played.</summary>
    public Leveling? Leveling { get; init; }
}

public static class HomeState
{
    /// <summary>
    /// The same, knowing the loadout slot on: one no /who has named is "newloadout" (whatever relevels are open, and with the
    /// level only a ding gave), one whose classes changed is "classes" below the cap, and at the cap Home stays on "farming".
    /// </summary>
    public static HomeNow Of(int? level, string? trio, string? race, int cap, Roster roster, IReadOnlyList<Journey> journeys,
        LoadoutOn? loadout, IReadOnlyList<Expansion>? expansions)
    {
        var home = Of(level, trio, race, cap, roster, journeys, expansions);
        if (loadout == null || loadout.State == "known") return home with { Loadout = loadout };
        var open = home.Now != null ? home.Parked.Prepend(home.Now).ToList() : home.Parked;
        string mode = loadout.State == "new" ? "newloadout" : level is { } l && l >= cap ? "farming" : "classes";
        return mode == "farming" ? home with { Loadout = loadout } : home with { Mode = mode, Now = null, Parked = open, Loadout = loadout };
    }

    /// <summary>
    /// The trio on is not known (<see cref="TrioNow"/> "unknown": a class changed, a loadout no /who named, a level that jumped, the log's start): below the cap Home asks
    /// for a /who whatever relevel is open, on "classes" after a class change (through every swap until a /who), else "newloadout" or "swapped". At the cap Home stays on farming.
    /// </summary>
    public static HomeNow WithTrio(HomeNow home, TrioNow trio)
    {
        if (trio.State != "unknown" || home.Mode is "farming" or "nolevel") return home;
        string mode = trio.ClassChanged ? "classes" : home.Mode is "newloadout" or "classes" or "swapped" ? home.Mode : "swapped";
        if (mode == home.Mode) return home;
        return home with { Mode = mode, Now = null, Parked = home.Now != null ? home.Parked.Prepend(home.Now).ToList() : home.Parked };
    }

    /// <summary>
    /// Derives Home state from what the log reports about the active character. Never guesses a releveling state:
    /// only an open relevel matching the active trio and race counts (never the first open one or a level coincidence).
    /// When the race is unknown, a relevel counts only if it is the sole open relevel for that trio.
    /// </summary>
    public static HomeNow Of(int? level, string? trio, string? race, int cap, Roster roster, IReadOnlyList<Journey> journeys, IReadOnlyList<Expansion>? expansions)
    {
        var all = Relevels.Of(roster, journeys, cap);
        var open = all.Where(r => !r.Done).ToList();
        Relevel? now = null;
        if (level is { } lv && lv < cap && trio != null)
        {
            var same = open.Where(r => r.TrioKey == Model.ClassNames.TrioKey(trio)).ToList();
            var exact = race == null ? [] : same.Where(r => r.Race == race).ToList();
            now = exact.Count > 0 ? exact[^1] : same.Count == 1 && (race == null || same[0].Race == null) ? same[0] : null;
        }
        HomeRelevel Row(Relevel r) => new(r.Trio, r.TrioKey, r.Race, r.Reincarnated, r.Number, r.Level, r.JourneyIndex) { EventAt = r.EventAt };
        // Kunark day one: no relevel, and the trio is at the old cap or past it with a higher cap on: it levels on from the old cap, a relevel that started the cap's day.
        // From the player's own cap list, never the date: a player who has not bought the expansion has no higher cap, so no relevel.
        HomeRelevel? dayOne = now == null && level is { } dl && dl < cap && trio != null && open.Count(r => r.TrioKey == Model.ClassNames.TrioKey(trio)) == 0 && PastCapOf(expansions, cap) is var (oldCap, day) && dl >= oldCap
            ? new HomeRelevel(trio, Model.ClassNames.TrioKey(trio), race, day, 0, dl, null) { PastCap = oldCap, ToGo = cap - dl } : null;
        string mode = level is not { } l ? "nolevel" : l >= cap ? "farming" : now != null || dayOne != null ? "relevel"
            : trio == null && open.Count > 0 ? "swapped" : "leveling";
        return new HomeNow(mode, level, cap, now != null ? Row(now) : dayOne, open.Where(r => r != now).Select(Row).ToList(), (all.Count == 0 ? 0 : all.Max(r => r.Number)) + 1);
    }

    /// <summary>The cap before the one on and the day that one came, from the caps the player has (an expansion not owned is not in the list); null with no higher cap on.</summary>
    private static (int OldCap, DateTime Day)? PastCapOf(IReadOnlyList<Expansion>? expansions, int cap)
    {
        if (expansions == null) return null;
        for (int i = expansions.Count - 1; i > 0; i--)
            if (expansions[i].LevelCap == cap && expansions[i - 1].LevelCap < cap) return (expansions[i - 1].LevelCap, expansions[i].From);
        return null;
    }
}
