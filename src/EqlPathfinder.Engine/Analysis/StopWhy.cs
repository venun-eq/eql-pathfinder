namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// What a stop rests on (docs/specs/stop-says-why.md), in counts: your visits that played any of its levels, and the runs of players who share at its first level
/// (and how many were solo). <see cref="Long"/> is Ask's and Home's grey line, <see cref="Short"/> the card's "then" and the overlay's dim line.
/// <see cref="MostFrom"/> to <see cref="MostTo"/> (the stop's own way of writing a range) is where most of the shared runs were, when the busiest level has twice the first's.
/// <see cref="OnlyFrom"/> to <see cref="OnlyTo"/> are the levels no other place has numbers at (<see cref="Long"/> then ends by saying so).
/// </summary>
public sealed record StopWhy(string Long, string Short, int OwnVisits, int SharedRuns, int Solo, int? MostFrom, int? MostTo, int? OnlyFrom, int? OnlyTo);

/// <summary>One place of the next best way: its name with difficulty, the levels it covers within the stop, and whether it carries on into the next stop (the words say "from 21").</summary>
public sealed record NextBestPlace(string Name, int From, int To, bool Carries);

/// <summary>
/// The best way through a stop's levels without its place (up to three places, then <see cref="More"/>), and what it costs against the whole route:
/// <see cref="Hours"/> and <see cref="T5"/> signed, <see cref="Price"/> in the player's words, <see cref="Line"/> the whole of "Next best: ..." after the label.
/// </summary>
public sealed record NextBest(IReadOnlyList<NextBestPlace> Places, int More, double Hours, double T5, string Price, string Words)
{
    public string Line => $"{Words} · {Price}";
}
