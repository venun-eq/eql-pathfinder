namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// One number for one relevel, everywhere, and it is Campaign's (docs/specs/relevels-how-it-went.md, feedback #37): the runs your ranks hold
/// that the log never saw come first (counts set on Roster), then every reincarnation the log saw in the order Campaign lists them.
/// A reincarnation played on several loadouts is one relevel and keeps one number on each of its journeys. Counted here once:
/// Home, History and every engine sentence read it and count nothing themselves.
/// </summary>
public sealed class RelevelNumbers
{
    private readonly Dictionary<DateTime, int> _byEvent = [];
    private readonly int _unseen;

    private RelevelNumbers(int unseen, int next) { _unseen = unseen; Next = next; }

    /// <summary>The number the run to reincarnate next has in Campaign (its place after every run done or leveling).</summary>
    public int Next { get; }

    /// <summary>Numbers from the plan as <paramref name="view"/> has it played out: the runs before the plan (<see cref="CampaignView.Played"/>) and the done and leveling runs of the plan itself, each by the time of its reincarnation.</summary>
    public static RelevelNumbers Of(CampaignView view, IReadOnlyList<Relevel> relevels)
    {
        int next = view.Runs.FirstOrDefault(r => r.State is "next" or "planned") is { } n ? view.Before + n.N : view.Before + view.Runs.Count + 1;
        var numbers = new RelevelNumbers(view.Unseen, next);
        foreach (var p in view.Played ?? []) numbers._byEvent.TryAdd(p.At, p.N);
        foreach (var r in view.Runs.Where(r => r.At != null)) numbers._byEvent.TryAdd(r.At!.Value, view.Before + r.N);
        return numbers;
    }

    /// <summary>This relevel's number: its reincarnation's place in Campaign. One with no reincarnation in the log (an older state) follows the runs your ranks hold unseen.</summary>
    public int For(Relevel r) => For(r.EventAt, r.Number);

    /// <summary>The same by the time of the reincarnation, with <paramref name="fallback"/> (the relevel's place by time) when the log has none.</summary>
    public int For(DateTime? eventAt, int fallback) => eventAt is { } at && _byEvent.TryGetValue(at, out int n) ? n : _unseen + fallback;

    /// <summary>The journeys with their <see cref="Journey.Number"/>, in the order given.</summary>
    public List<Journey> Apply(IReadOnlyList<Journey> journeys, IReadOnlyList<Relevel> relevels)
    {
        var byJourney = new Dictionary<int, int>();
        foreach (var r in relevels) if (r.JourneyIndex is { } i) byJourney[i] = For(r);
        return journeys.Select((j, i) => byJourney.TryGetValue(i, out int n) ? j with { Number = n } : j).ToList();
    }
}
