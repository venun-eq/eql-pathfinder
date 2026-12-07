using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>Where a class's climb is: climbing on the trio on now, set down below the cap (it stays parked until it climbs again), or at the cap of its day.</summary>
public enum ClimbState { Now, Parked, Capped }

/// <summary>One member's earning inside one trio's relevel: the levels it climbed there and its own active hours (the leveling hours it earned in, never the ones it waited through).</summary>
public sealed record ClimbStretch(string RelevelKey, string TrioKey, string Trio, int From, int To, double Hours, DateTime Start, DateTime End);

/// <summary>
/// One class's or the race's climb: from its reincarnation (or, <see cref="BeforeLog"/>, from where the log first saw it) to now or the cap.
/// <see cref="Hours"/> is its own active hours across the trios it earned in; <see cref="ToGo"/> is Home's hours to go, only on <see cref="ClimbState.Now"/>.
/// </summary>
public sealed record ClassClimb(string Member, bool IsRace, DateTime? Reincarnated, bool BeforeLog, int From, int To, double Hours, ClimbState State, double? ToGo, IReadOnlyList<ClimbStretch> Stretches)
{
    /// <summary>The level it is parked at; null unless <see cref="ClimbState.Parked"/>.</summary>
    public int? ParkedAt => State == ClimbState.Parked ? To : null;
}

/// <summary>One leveling inside a row: these members earned (together) from <see cref="From"/> to <see cref="To"/> in this trio's relevel, in <see cref="Hours"/> of active play.</summary>
public sealed record ClimbPart(TrioRelevel Relevel, IReadOnlyList<string> Members, int From, int To, double Hours, DateTime Start, DateTime End)
{
    public string TrioKey => Relevel.TrioKey;
    /// <summary>Where this leveling was played, for the strip's zone segments.</summary>
    public IReadOnlyList<JourneyLeg> Legs { get; init; } = [];
}

/// <summary>Members that sat out while others leveled (design rule 30): <see cref="Helpers"/> waited at <see cref="At"/> while <see cref="While"/> climbed <see cref="From"/> to <see cref="To"/>. Only where the engine knows the level.</summary>
public sealed record HelpMark(string RelevelKey, IReadOnlyList<string> Helpers, int At, IReadOnlyList<string> While, int From, int To, double Hours);

/// <summary>Members that went the same way inside one piece of a row, the parts they earned in there, and the level they stand at when the piece ends (a lane with no part is one set down).</summary>
public sealed record ClimbLane(IReadOnlyList<string> Members, IReadOnlyList<ClimbPart> Parts, int Level);

/// <summary>A run of a row's parts: <see cref="Together"/> where every member of the row earned in each, else apart, with a lane for each way the members went.</summary>
public sealed record ClimbPiece(bool Together, IReadOnlyList<ClimbPart> Parts, IReadOnlyList<ClimbLane> Lanes);

/// <summary>One trio's line in an opened row: the members that earned in its relevel, the levels they covered, and the hours of its parts in this row.</summary>
public sealed record ClimbTrio(TrioRelevel Relevel, IReadOnlyList<string> Members, int From, int To, double Hours);

/// <summary>Where a row sorts in Fastest: the one on now, rows where every class reached the cap, then the part-way ones.</summary>
public enum ClimbGroup { Now = 0, AtCap = 1, PartWay = 2 }

/// <summary>
/// A row of History: the classes (and race) that leveled together, as the user defined it (docs/specs/relevel-history.md). Climbs are connected when they earned in
/// one leveling; <see cref="Pieces"/> are the strip (lanes, then a block where all earned together, lanes again when they part).
/// </summary>
public sealed record ClimbRow(string Key, IReadOnlyList<ClassClimb> Climbs, IReadOnlyList<ClimbPart> Parts, IReadOnlyList<ClimbPiece> Pieces, IReadOnlyList<ClimbTrio> Trios,
    IReadOnlyList<HelpMark> Marks, int From, int To, DateTime FirstDay, DateTime? Reincarnated, bool BeforeLog, ClimbState State, int? Level, TrioRelevel LatestRelevel, double T5, int Deaths)
{
    /// <summary>The first piece is all of them together (one lane and no block when it is the whole row).</summary>
    public bool TogetherFromStart => Pieces.Count > 0 && Pieces[0].Together;
    public int TrioCount => Trios.Select(t => t.Relevel.TrioKey).Distinct().Count();
    public bool Done => Climbs.All(c => c.State == ClimbState.Capped);
    public double SlowestHours => Climbs.Max(c => c.Hours);
    public ClimbGroup Group => State == ClimbState.Now ? ClimbGroup.Now : Done ? ClimbGroup.AtCap : ClimbGroup.PartWay;
}

/// <summary>Every row, oldest first, and the reincarnations (events between rows, Newest only).</summary>
public sealed record ClassHistory(IReadOnlyList<ClimbRow> Rows, IReadOnlyList<ReincarnationEvent> Events);

/// <summary>
/// "Classes relevel; trios are how" (docs/specs/relevel-history.md): one pure pass over <see cref="TrioRelevels"/>'s records, worked out when shown, nothing stored.
/// </summary>
public static class ClassClimbs
{
    private readonly record struct Id(string Member, DateTime? At);

    private sealed class P(ClimbPart part, Leveling level, List<Id> ids)
    {
        public ClimbPart Part { get; } = part;
        public Leveling Level { get; } = level;
        public List<Id> Ids { get; } = ids;
    }

    /// <summary>
    /// The rows from the relevels (<see cref="TrioRelevels.Of"/>) and the roster's reincarnation times. <paramref name="trioNow"/> is the key of the trio on now (null: none) and
    /// <paramref name="hoursToGo"/> Home's hours to go for it (<c>NowAnswer.Hours</c>), put on each class on that trio and never worked out here (rule 14).
    /// A climb is a class's or the race's earning since one reincarnation; two climbs that earned in one leveling are one row, whatever else joins them.
    /// </summary>
    public static ClassHistory Of(IReadOnlyList<TrioRelevel> relevels, Roster roster, string? trioNow, double? hoursToGo)
    {
        var times = new Dictionary<string, List<DateTime>>(StringComparer.Ordinal);
        foreach (var i in roster.Classes.Values) times[ClassNames.Abbrev(i.Name)] = Journeys.Times(i).Order().ToList();
        foreach (var i in roster.Races.Values) times[i.Name] = Journeys.Times(i).Order().ToList();
        Id IdOf(string member, DateTime at) =>
            new(member, times.TryGetValue(member, out var ts) ? ts.Where(t => t <= at).Select(t => (DateTime?)t).LastOrDefault() : null);

        var byKey = relevels.ToDictionary(r => r.Key);
        var ps = new List<P>();
        var stretches = new Dictionary<Id, List<ClimbStretch>>();
        foreach (var r in relevels)
        {
            var races = r.Climbers.Where(c => c.IsRace).Select(c => c.Member).ToHashSet(StringComparer.Ordinal);
            foreach (var l in r.Levelings.Where(l => l.Members.Count > 0))
            {
                var members = l.Members.OrderBy(m => races.Contains(m) ? 0 : 1).ThenBy(m => m, StringComparer.Ordinal).ToList();
                ps.Add(new P(new ClimbPart(r, members, l.From, l.To, l.ActiveHours, l.Start, l.End) { Legs = l.Legs }, l, members.Select(m => IdOf(m, l.Start)).ToList()));
            }
            // Keyed by each leveling's own climb, as the parts are: a reincarnation the roster puts inside the relevel splits the class's stretch there (report #59).
            foreach (var byMember in r.Levelings.SelectMany(l => l.Members.Select(m => (m, l))).GroupBy(x => x.m))
            {
                var climbs = byMember.GroupBy(x => IdOf(x.m, x.l.Start)).ToList();
                var span = climbs.Count == 1 ? r.Climbers.FirstOrDefault(c => c.Member == byMember.Key) : null;
                foreach (var g in climbs)
                {
                    var ls = g.Select(x => x.l).ToList();
                    var s = new ClimbStretch(r.Key, r.TrioKey, r.Trio, span?.From ?? ls.Min(l => l.From), span?.To ?? ls.Max(l => l.To), ls.Sum(l => l.ActiveHours), ls.Min(l => l.Start), ls.Max(l => l.End));
                    (stretches.TryGetValue(g.Key, out var list) ? list : stretches[g.Key] = []).Add(s);
                }
            }
        }

        // Rows are the connected groups of climbs: two that earned in one leveling are joined.
        var parent = stretches.Keys.ToDictionary(k => k, k => k);
        Id Find(Id x) { while (parent[x] != x) x = parent[x] = parent[parent[x]]; return x; }
        foreach (var p in ps) foreach (var id in p.Ids.Skip(1)) parent[Find(id)] = Find(p.Ids[0]);

        var rows = new List<ClimbRow>();
        foreach (var group in ps.GroupBy(p => Find(p.Ids[0])))
            rows.Add(Row(group.OrderBy(p => p.Part.Start).ToList(), stretches, byKey, times, trioNow, hoursToGo));
        return new ClassHistory(rows.OrderBy(r => r.FirstDay).ToList(), Campaign.Events(roster));
    }

    private static ClimbRow Row(List<P> ps, Dictionary<Id, List<ClimbStretch>> stretches, Dictionary<string, TrioRelevel> byKey,
        Dictionary<string, List<DateTime>> times, string? trioNow, double? hoursToGo)
    {
        var ids = ps.SelectMany(p => p.Ids).Distinct().ToList();
        var races = ps.SelectMany(p => p.Part.Relevel.Climbers).Where(c => c.IsRace).Select(c => c.Member).ToHashSet(StringComparer.Ordinal);
        var climbs = ids.OrderBy(i => races.Contains(i.Member) ? 0 : 1).ThenBy(i => i.Member, StringComparer.Ordinal).Select(id =>
        {
            var st = stretches[id].OrderBy(s => s.Start).ToList();
            var last = byKey[st[^1].RelevelKey];
            int from = st.Min(s => s.From), to = st.Max(s => s.To);
            bool current = !times.TryGetValue(id.Member, out var ts) || ts.Count == 0 || ts[^1] == id.At;
            var state = to >= last.Cap ? ClimbState.Capped
                : current && last.Ended == RelevelEnd.Open && trioNow != null && last.TrioKey == trioNow ? ClimbState.Now : ClimbState.Parked;
            bool before = id.At == null && byKey[st[0].RelevelKey].BeforeLog && from > 1;
            return new ClassClimb(id.Member, races.Contains(id.Member), id.At, before, from, to, st.Sum(s => s.Hours), state, state == ClimbState.Now ? hoursToGo : null, st);
        }).ToList();
        var names = climbs.Select(c => c.Member).ToList();
        var parts = ps.Select(p => p.Part).ToList();

        var marks = new List<HelpMark>();
        foreach (var p in ps)
            foreach (var w in p.Level.Waits.Where(w => names.Contains(w.Member)).GroupBy(w => w.At).OrderBy(g => g.Key))
                marks.Add(new HelpMark(p.Part.Relevel.Key, w.Select(x => x.Member).OrderBy(m => names.IndexOf(m)).ToList(), w.Key, p.Part.Members, p.Part.From, p.Part.To, p.Part.Hours));

        var trios = parts.GroupBy(p => p.Relevel.Key).Select(g => new ClimbTrio(g.First().Relevel,
            g.SelectMany(p => p.Members).Distinct().OrderBy(m => names.IndexOf(m)).ToList(), g.Min(p => p.From), g.Max(p => p.To), g.Sum(p => p.Hours))).ToList();

        var state = climbs.Any(c => c.State == ClimbState.Now) ? ClimbState.Now : climbs.All(c => c.State == ClimbState.Capped) ? ClimbState.Capped : ClimbState.Parked;
        int? level = state switch
        {
            ClimbState.Now => climbs.Where(c => c.State == ClimbState.Now).Min(c => c.To),
            ClimbState.Capped => climbs.Max(c => c.To),
            _ => climbs.Where(c => c.State == ClimbState.Parked).Select(c => c.To).Distinct().ToList() is [var one] ? one : null,
        };
        var latest = (parts.LastOrDefault(p => p.Members.Count == climbs.Count) ?? parts[^1]).Relevel;
        var relevelsIn = parts.Select(p => p.Relevel).DistinctBy(r => r.Key).ToList();
        var first = parts.Min(p => p.Start);
        int lowest = climbs.Min(c => c.From);
        return new ClimbRow(string.Join(",", names) + "@" + first.Ticks, climbs, parts, Pieces(parts, names), trios, marks, lowest, climbs.Max(c => c.To), first,
            climbs.Select(c => c.Reincarnated).FirstOrDefault(t => t != null), climbs.Any(c => c.BeforeLog && c.From == lowest), state, level, latest,
            relevelsIn.Sum(r => r.T5), relevelsIn.Sum(r => r.Deaths));
    }

    /// <summary>Runs of parts where all of the row's members earned, and runs where they did not: a lane for each way the members went in the second.</summary>
    private static List<ClimbPiece> Pieces(List<ClimbPart> parts, List<string> names)
    {
        var pieces = new List<ClimbPiece>();
        int FirstOf(string m) => parts.FindIndex(p => p.Members.Contains(m));
        for (int a = 0; a < parts.Count;)
        {
            bool together = parts[a].Members.Count == names.Count;
            int b = a + 1;
            while (b < parts.Count && (parts[b].Members.Count == names.Count) == together) b++;
            var run = parts.GetRange(a, b - a);
            var lanes = new List<(int Order, ClimbLane Lane)>();
            if (together) lanes.Add((0, new ClimbLane(names, run, run.Max(p => p.To))));
            else
            {
                // Each member's way through the run: the parts it earned in, or (set down) the level it stopped at.
                var ways = names.Where(m => FirstOf(m) < b).Select(m =>
                {
                    var seq = Enumerable.Range(a, b - a).Where(k => parts[k].Members.Contains(m)).ToList();
                    return (Member: m, Seq: seq, Stopped: seq.Count > 0 ? 0 : parts.Take(a).Where(p => p.Members.Contains(m)).Max(p => p.To));
                });
                foreach (var g in ways.GroupBy(w => (string.Join(",", w.Seq), w.Stopped)))
                {
                    var mine = g.First().Seq.Select(k => parts[k]).ToList();
                    lanes.Add((mine.Count > 0 ? g.First().Seq[0] : int.MaxValue, new ClimbLane(g.Select(w => w.Member).ToList(), mine, mine.Count > 0 ? mine.Max(p => p.To) : g.Key.Stopped)));
                }
            }
            pieces.Add(new ClimbPiece(together, run, lanes.OrderBy(l => l.Order).ThenBy(l => names.IndexOf(l.Lane.Members[0])).Select(l => l.Lane).ToList()));
            a = b;
        }
        return pieces;
    }

    /// <summary>Newest first: each row's first day, the date its line shows.</summary>
    public static List<ClimbRow> Newest(IEnumerable<ClimbRow> rows) => rows.OrderByDescending(r => r.FirstDay).ToList();

    /// <summary>The row on now, then the rows where every class reached the cap by their slowest class's hours, then the part-way ones newest first.</summary>
    public static List<ClimbRow> Fastest(IEnumerable<ClimbRow> rows) =>
        rows.OrderBy(r => r.Group).ThenBy(r => r.Group == ClimbGroup.AtCap ? r.SlowestHours : 0).ThenByDescending(r => r.FirstDay).ToList();
}
