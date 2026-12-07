namespace EqlPathfinder.Engine.Analysis;

/// <summary>One box of a route's strip: a place in a row (legs at one place join) or a token run on its level's tick, with the hours it takes (travel to it included).</summary>
public sealed record StripBox(string Place, int From, int To, double Hours, bool Token, bool Run)
{
    /// <summary>A try: a place with few visits, put on the route to learn it (<see cref="RouteTry"/>).</summary>
    public bool Try { get; init; }
    /// <summary>How well you know it, on See the world only ("new to you", "been twice").</summary>
    public string? Know { get; init; }
    /// <summary>Minutes a level at this place (its own hours over its levels, rounded to a whole minute); null for a token run, which has no levels. The card's "18 min a level": a page draws it, never divides.</summary>
    public int? MinutesPerLevel => !Run && To > From ? (int)Math.Round(Hours * 60 / Math.Max(Levels ?? To - From, 1e-9), MidpointRounding.AwayFromZero) : null;
    /// <summary>The levels the box plays: less than its span where the level the route starts in is part-way (the place with a chest in it) or a run before it played some. Null: all of them.</summary>
    public double? Levels { get; init; }
    /// <summary>What the box rests on (<see cref="StopWhy"/>) and its next best way (<see cref="NextBest"/>): the answer's own, never worked out by a page.</summary>
    public StopWhy? Why { get; init; }
    public NextBest? NextBest => NextBestOf?.Invoke();
    internal Func<NextBest?>? NextBestOf { get; init; }
    /// <summary>The box's stop's count; null on a box joined from two stops, a hunt and where there is none.</summary>
    public CrawlCount? Count { get; init; }
    public bool Hunt { get; init; }
    public bool Guess { get; init; }
    public bool ByOthers { get; init; }
    /// <summary>The box's second line from <see cref="StopWords"/> (a hunt box has no hunts here: its why); null on a joined box and where there is no count.</summary>
    public string? SourceLine => Hunt ? Why?.Long : StopWords.Source(Count, ByOthers, Why?.Long);
    /// <summary>The joined stops' low and high runs summed (the one sum of counts); null when any has no runs.</summary>
    public int? RunsLow { get; init; }
    public int? RunsHigh { get; init; }
    /// <summary>Runs left on the first box only (<see cref="RouteAnswer.RunsLeftNow"/>, the one owner); null on every other box.</summary>
    public CrawlCount? RunsLeft { get; init; }
}

/// <summary>
/// A route read from a relevel with some hours already played (docs/specs/route-one-answer.md D5): the answer's own hours, Major-eq, stops, strip and curve,
/// moved to the relevel's active hours. Home draws these fields and adds none up.
/// </summary>
public sealed record RouteToGo(string? Name, double Hours, double T5, IReadOnlyList<RouteStop> Stops, IReadOnlyList<StripBox> Strip, IReadOnlyList<CurvePoint> Projection,
    IReadOnlyList<RouteRun> Runs, int? NoHoursFrom, int? NoHoursTo, IReadOnlyList<int> SharedLevels, int Moves, double MinutesPerMove)
{
    /// <summary>The route's one try, read by Home's route line and the "to go" (i) (null: none).</summary>
    public RouteTry? Try { get; init; }
    /// <summary>The first two stops, unjoined (<see cref="RouteAnswer.First"/>): the card's place and its "then"; the strip keeps its boxes.</summary>
    public IReadOnlyList<StripBox> First { get; init; } = [];
    /// <summary>The level the hours reach (<see cref="RouteAnswer.ReachesTo"/>): the card's "≈ 3.1 h to 45" and Up next's "36 → 45".</summary>
    public int ReachesTo { get; init; }
    /// <summary>The places after <see cref="First"/> (<see cref="RouteAnswer.MoreAfterFirst"/>).</summary>
    public int More { get; init; }
    /// <summary>See the world's route line ("See the world (Balanced's places for now)"), null on every other choice.</summary>
    public string? WorldLine { get; init; }
}

