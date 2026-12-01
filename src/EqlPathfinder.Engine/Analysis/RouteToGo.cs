namespace EqlPathfinder.Engine.Analysis;

/// <summary>One box of a route's strip: a place in a row (legs at one place join) or a token run on its level's tick, with the hours it takes (travel to it included).</summary>
public sealed record StripBox(string Place, int From, int To, double Hours, bool Token, bool Run)
{
    /// <summary>A try: a place with few visits, put on the route to learn it (<see cref="RouteTry"/>).</summary>
    public bool Try { get; init; }
    /// <summary>How well you know it, on See the world only ("new to you", "been twice").</summary>
    public string? Know { get; init; }
}

/// <summary>
/// A route read from a relevel with some hours already played (docs/specs/route-one-answer.md D5): the answer's own hours, T5-eq, stops, strip and curve,
/// moved to the relevel's active hours. Home draws these fields and adds none up.
/// </summary>
public sealed record RouteToGo(string? Name, double Hours, double T5, IReadOnlyList<RouteStop> Stops, IReadOnlyList<StripBox> Strip, IReadOnlyList<CurvePoint> Projection,
    IReadOnlyList<RouteRun> Runs, int? NoHoursFrom, int? NoHoursTo, IReadOnlyList<int> SharedLevels, int Moves, double MinutesPerMove)
{
    /// <summary>The route's one try, read by Home's route line and the "to go" (i) (null: none).</summary>
    public RouteTry? Try { get; init; }
    /// <summary>See the world's route line ("See the world (Balanced's places for now)"), null on every other choice.</summary>
    public string? WorldLine { get; init; }
}

