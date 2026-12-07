namespace EqlPathfinder.Engine.Tracking;

/// <summary>
/// One class's own place in its level (docs/specs/per-character-xp.md): the level it is at and the percent of that level's bar since its own ding.
/// <see cref="Percent"/> null: the level is known and the place isn't. <see cref="Sure"/>: set by a ding or a full bar in a segment a /who named, with
/// nothing since that rests on a trio only guessed.
/// </summary>
public sealed class ClassXp
{
    public int Level { get; set; }
    public double? Percent { get; set; }
    public bool Sure { get; set; }
    /// <summary>
    /// What the Reward Chests since the last ding add to it, in percent of its level's bar: each a fifth of its crawl's kill XP, counted at the line that completed the crawl.
    /// Kept apart from <see cref="Percent"/>, the kills', so a ding can size the chests: kills plus chests past 100 is what spills into the next level. The next ding or a
    /// full bar replaces it. What a page shows is <see cref="Shown"/>.
    /// </summary>
    public double Chest { get; set; }

    /// <summary>An estimate is held this far short of the level's end: no ding means the chests were smaller than estimated.</summary>
    public const double HeldAt = 95;

    /// <summary>The place with the chests in it: held at <see cref="HeldAt"/> below the cap (kills already past it add no chest), at most full at the cap; null with no place.</summary>
    public double? Shown(bool atCap) => Percent is not { } p ? null : atCap ? Math.Min(100, p + Chest) : p >= HeldAt ? p : Math.Min(p + Chest, HeldAt);

    /// <summary>
    /// The place is what the log saw, not the bar's whole: the ding to this level was before the log, so the XP and chests read since are a lower bound (one-xp-model).
    /// Begins only at the cap, for a class with no place; a ding, a full bar or a reincarnation ends it. Stays through a cap rise until the next ding.
    /// </summary>
    public bool Floor { get; set; }
    /// <summary>When this bar began (the ding that started it); null for a floor, or a place no ding the log saw gave. The strip's window starts here.</summary>
    public DateTime? From { get; set; }

    public ClassXp Copy() => new() { Level = Level, Percent = Percent, Sure = Sure, Chest = Chest, Floor = Floor, From = From };

    public static Dictionary<string, ClassXp> CopyOf(IReadOnlyDictionary<string, ClassXp> from) => from.ToDictionary(x => x.Key, x => x.Value.Copy(), StringComparer.OrdinalIgnoreCase);
}

/// <summary>What was read in a segment, kept in order and merged, so a /who that names the trio later can credit it: XP (a percent), a ding (a level), a full bar at the cap, or a class's reincarnation.</summary>
public sealed class XpStep
{
    /// <summary>"xp", "ding", "full", "reinc", "chest" (a Reward Chest below the cap, held short of the level's end) or "capchest" (one at the cap, in the cap's bar).</summary>
    public string Kind { get; set; } = "xp";
    /// <summary>"xp": the kill's percent; "chest" and "capchest": the chest's estimate; "ding": what a chest that made the ding spills into the new level's bar.</summary>
    public double Percent { get; set; }
    /// <summary>The level it was read at (a ding: the level reached; the cap for "full"); 0 when no level was known yet.</summary>
    public int Level { get; set; }
    /// <summary>"reinc": the class.</summary>
    public string? Class { get; set; }
    /// <summary>"ding": when it was read, so a /who that replays it can say when the bar began.</summary>
    public DateTime? Time { get; set; }
}

/// <summary>
/// The play between two entries into a swap zone (<see cref="SwapZones"/>). <see cref="Known"/>: "who" (a /who or a three-class reincarnation named the trio in it),
/// "carried" (the trio of the segment before), "slot" (a slot's last /who) or "unknown". <see cref="Base"/> is every class's place when it began.
/// </summary>
public sealed class XpSegment
{
    public int Id { get; set; }
    public DateTime From { get; set; }
    public string Known { get; set; } = "unknown";
    public Dictionary<string, ClassXp> Base { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<XpStep> Steps { get; set; } = new();
    /// <summary>The XP and chests since the last ding that earlier unknown segments read: for sizing a chest only, never replayed by a /who.</summary>
    public List<XpStep> Carried { get; set; } = new();
}

/// <summary>
/// The zones a trio can be changed in: the starting cities and the newbie zone outside each (the user, 12-04: "trios are swapped only in a starting city or the
/// newbie zone right outside one"). Names as the zone line writes them ("You have entered X."). Seen in the logs: all but East and West Cabilis and The Field of
/// Bone, which no log held. Nektropos Castle is not one; its Undercrofts and Lake Nerius (the half dark elf start) are. A zone too many only shortens how far a
/// /who reaches back; one missing lets it reach too far.
/// </summary>
public static class SwapZones
{
    public static readonly IReadOnlySet<string> Names = new HashSet<string>(StringComparer.Ordinal)
    {
        // starting cities
        "New Sebilis Expedition", "North Qeynos", "South Qeynos", "Surefall Glade", "East Freeport", "West Freeport", "North Freeport", "Oggok", "Paineel", "Erudin",
        "Neriak - Foreign Quarter", "Neriak - Commons", "Neriak - Third Gate", "Northern Felwithe", "Southern Felwithe", "Halas", "Rivervale", "Grobb",
        "North Kaladim", "South Kaladim", "Ak'Anon", "East Cabilis", "West Cabilis", "Nektropos Undercrofts",
        // the newbie zone outside each
        "Lake Nerius", "Qeynos Hills", "Everfrost Peaks", "East Commonlands", "The Northern Desert of Ro", "Misty Thicket", "Toxxulia Forest", "Nektulos Forest",
        "Innothule Swamp", "The Feerrott", "Butcherblock Mountains", "The Greater Faydark", "The Steamfont Mountains", "The Field of Bone",
    };

    public static bool Is(string? zone) => zone != null && Names.Contains(zone);
}
