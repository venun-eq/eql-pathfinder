using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>A member held back by design rule 30: <paramref name="Member"/> sat at level <paramref name="At"/> while others leveled.</summary>
public sealed record Wait(string Member, int At);

/// <summary>
/// The play of a trio past the old cap with no reincarnation (Kunark day one: 50 → 55), grouped as one stretch: where it was
/// played, the hours and the levels it gave. Not a <see cref="Journey"/>: Campaign, History and sharing never see it.
/// <see cref="From"/> is the lowest level played (50, or 51 for a trio that filled 50's bar before the day), <see cref="To"/> the highest reached.
/// </summary>
public sealed record Leveling(string TrioKey, IReadOnlyList<string> Members, int From, int To, DateTime Start, DateTime End,
    double ActiveHours, IReadOnlyList<JourneyLeg> Legs, IReadOnlyList<CurvePoint> Curve)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<string> CrawlIds { get; init; } = [];
    public int Kills { get; init; }
    /// <summary>Whether a crawl in it was finished: the rule for a rate (<see cref="Rates"/>).</summary>
    public bool Finished { get; init; }
    public double Levels { get; init; }
    /// <summary>Levels an hour over all of it; null until a crawl is done or <see cref="Rates.MinKills"/> kills are in.</summary>
    public double? LevelsPerHour => Rates.PerHour(Levels, ActiveHours * 60, Finished, Kills);
    /// <summary>The levels nobody has numbers for, from the first to the cap (the route's reach decides); null when none lack.</summary>
    public int? NoUsualFrom { get; init; }
    public int? NoUsualTo { get; init; }
    /// <summary>Who was at the cap beside the members and earned nothing: capped help (a class at 50 on the loadout). Engine only for now.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<string> On { get; init; } = [];
    /// <summary>Members of the relevel on the loadout who were below the cap and earned nothing: the rule held them back. Engine only for now.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<Wait> Waits { get; init; } = [];

    /// <summary>The same with the levels the route has no numbers for: from where its hours stop (reaching on from <paramref name="level"/>) to <paramref name="cap"/>.</summary>
    public Leveling WithNoUsual(IEnumerable<(int From, int To)> covered, int level, int cap)
    {
        int reach = level;
        var spans = covered.OrderBy(c => c.From).ToList();
        foreach (var (f, t) in spans) if (f <= reach && t > reach) reach = t;
        return reach < cap ? this with { NoUsualFrom = reach, NoUsualTo = cap } : this with { NoUsualFrom = null, NoUsualTo = null };
    }
}
