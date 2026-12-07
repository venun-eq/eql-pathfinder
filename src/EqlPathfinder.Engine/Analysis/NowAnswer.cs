namespace EqlPathfinder.Engine.Analysis;

/// <summary>A stop of the route ahead as the overlay's Next reads it: where, and the level it starts at.</summary>
public sealed record NowStop(string Place, int From, int To = 0, bool Try = false, string? Know = null, string? Price = null, int? MinutesPerLevel = null, string? Why = null)
{
    public CrawlCount? Count { get; init; }
    public bool Hunt { get; init; }
    public bool Guess { get; init; }
    public bool ByOthers { get; init; }
    /// <summary>The stop's second line from <see cref="StopWords"/> (a hunt: its why); null where it has no count and is no hunt.</summary>
    public string? SourceLine => Hunt ? Why : StopWords.Source(Count, ByOthers, Why);
    /// <summary>The stop's hours (travel included): the overlay's "Hunt to 26 · ≈ 25 min".</summary>
    public double? Hours { get; init; }
    /// <summary>Runs left on the first stop: the matrix again from where the player stands; null on the rest, a hunt, and where there is none or only per-level numbers.</summary>
    public CrawlCount? RunsLeft { get; init; }
}

/// <summary>What <see cref="NowAnswers.Of"/> reads: the journeys and their key (the loadout's level already on the relevel you are on), HomeState's relevel on (one with no crawl yet has no journey) and the route answer (null off the beta).</summary>
public sealed record NowInputs(string JourneysKey, IReadOnlyList<Journey> Journeys, int Cap, RouteAnswer? Route, HomeRelevel? Relevel = null);

/// <summary>
/// The one answer for "where am I now" (docs/specs/now-answer.md): the relevel on, its level, the route answer, the hours to go and Next's first stops.
/// Home, Campaign and the overlay all read it; a page adds nothing of its own. <see cref="Key"/> moves with the journeys, the route's inputs and the cells they were made from.
/// </summary>
public sealed record NowAnswer(string Key, int? JourneyIndex, int? Level, RouteAnswer? Route, double? Hours, int? HoursTo, string? HoursNote, IReadOnlyList<NowStop> Next, RouteTry? Try = null)
{
    /// <summary>The same for the crawl you are in: by the level it started at, so a ding in the crawl does not take the tag away.</summary>
    public RouteTry? TryForCrawl(string baseZone, int? difficulty, int? crawlStart, int? level) => TryFor(baseZone, difficulty, crawlStart ?? level);

    /// <summary>The try when the crawl at <paramref name="baseZone"/> and <paramref name="difficulty"/> at <paramref name="level"/> is it (the place, its difficulty, and a level from the try's start up to where it ends); else null.</summary>
    public RouteTry? TryFor(string baseZone, int? difficulty, int? level) =>
        Try is { } t && difficulty == t.Difficulty && level is { } l && l >= t.From && l < t.To && RouteShape.SamePlace(RouteShape.BaseName(t.Place), baseZone) ? t : null;

    /// <summary>Is a relevel on now?</summary>
    public bool On => Level != null;

    /// <summary>The journeys with the route's hours to go on the relevel on (none changes with no route stops left): the one place the model's hours are replaced.</summary>
    public List<Journey> WithHours(IReadOnlyList<Journey> journeys) =>
        Hours is not { } h ? journeys.ToList()
            : journeys.Select((j, i) => i == JourneyIndex ? j with { EtaHours = h, EtaTo = HoursTo, EtaNote = HoursNote } : j).ToList();
}

public static class NowAnswers
{
    /// <summary>The relevel on is the journey (a relevel with no crawl yet has none: its level is HomeState's, docs/engineering.md rule 12) the loadout's level was set on (<c>WithLoadoutLevel</c>, HomeState's pick); the hours are the route's, up to the cap.</summary>
    internal static NowAnswer Of(NowInputs i)
    {
        int at = OnIndex(i.Journeys);
        var route = i.Route;
        bool hours = route != null && route.Strip.Count > 0 && route.ReachesTo > route.From;   // no numbers at the first level ahead: no hours, never "to 24"
        return new NowAnswer(KeyOf(i), at >= 0 ? at : null, LevelOn(i.Journeys, i.Relevel, null), route,
            hours ? route!.HoursToReach : null, hours ? route.ReachesTo : null, hours ? "on your route" : null,
            route?.First.Select((b, i) => new NowStop(b.Place, b.From, b.To, b.Try, b.Know, route.Stops.FirstOrDefault(s => s.From == b.From && s.Place == b.Place)?.Price, b.MinutesPerLevel, b.Why?.Short)
            { Count = b.Count, Hunt = b.Hunt, Guess = b.Guess, ByOthers = b.ByOthers, Hours = b.Hours, RunsLeft = b.RunsLeft }).ToList() ?? [], route?.Try);
    }

    private static int OnIndex(IReadOnlyList<Journey> journeys)
    {
        for (int k = 0; k < journeys.Count; k++) if (journeys[k].LoadoutLevel != null) return k;
        return -1;
    }

    /// <summary>The one rule for the level the relevel on is at: its journey's (the loadout's level set on it), else the relevel's own (one not played yet has no journey: HomeState's level), else <paramref name="characterLevel"/>.</summary>
    internal static int? LevelOn(IReadOnlyList<Journey> journeys, HomeRelevel? relevel, int? characterLevel)
    {
        int at = OnIndex(journeys);
        return at >= 0 ? journeys[at].Level : relevel?.Level ?? characterLevel;
    }

    internal static string KeyOf(NowInputs i) =>
        $"{i.JourneysKey}|{i.Cap}|{i.Route?.Key}|{i.Route?.Inputs.CellsRevision}|{i.Relevel?.Level}";

    /// <summary>
    /// The level a route starts at: where the relevel is while it is below the cap, else where the character is while that is below it, else 1 (a route from the start).
    /// The relevel's curve can reach the cap before the character does: the route then starts at the character's level, not at 1.
    /// </summary>
    public static int RouteLevel(int? levelNow, int? characterLevel, int cap) =>
        levelNow is { } lv && lv < cap ? lv : characterLevel is { } c && c < cap ? c : 1;
}
