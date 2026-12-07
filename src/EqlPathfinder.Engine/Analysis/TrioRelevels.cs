using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>Why a relevel stopped: still going, its climbers reached the cap of the day, another trio earned XP, one of its four reincarnated between two sessions, or XP was earned with no trio known.</summary>
public enum RelevelEnd { Open, Cap, OtherTrio, Reincarnated, UnknownTrio }

/// <summary>One member that earned in a relevel: the race or a class, the level it started earning at and the level it reached.</summary>
public sealed record ClimberSpan(string Member, bool IsRace, int From, int To);

/// <summary>
/// A relevel: one trio's unbroken leveling (design rule 30, docs/specs/relevel-model.md). <see cref="From"/> is its lowest climber's
/// level at the start, <see cref="To"/> the trio's level reached (its lowest climber's).
/// </summary>
public sealed record TrioRelevel(string Trio, string TrioKey, string? Race, DateTime Start, DateTime End, int From, int To, bool Done, RelevelEnd Ended)
{
    /// <summary>Every member that earned XP in it, race first.</summary>
    public IReadOnlyList<ClimberSpan> Climbers { get; init; } = [];
    /// <summary>Members below the cap that earned nothing in the whole relevel, at their level.</summary>
    public IReadOnlyList<Wait> Helping { get; init; } = [];
    /// <summary>Who earned when, by rule 30: a new leveling where the earners change.</summary>
    public IReadOnlyList<Leveling> Levelings { get; init; } = [];
    public IReadOnlyList<string> CrawlIds { get; init; } = [];
    public double ActiveHours { get; init; }
    /// <summary>The trio's count at <see cref="From"/> when it started (its highest class, helpers included): each relevel its own penalty.</summary>
    public int Rank { get; init; }
    /// <summary>The cap of the day it ended (or of today while open).</summary>
    public int Cap { get; init; }
    /// <summary>Its climbers were already climbing when the log began (case 22).</summary>
    public bool BeforeLog { get; init; }

    // What a later view shows, each from the function Journey's comes from (decision 11): no view sums or re-solves.
    public int Kills { get; init; }
    public double Levels { get; init; }
    /// <summary>Whether a crawl in it was finished: the rule for a rate (<see cref="Rates"/>).</summary>
    public bool Finished { get; init; }
    public double T5 { get; init; }
    public int Deaths { get; init; }
    public IReadOnlyList<JourneyLeg> Legs { get; init; } = [];
    public IReadOnlyList<CurvePoint> Curve { get; init; } = [];
    /// <summary>Levels an hour over all of it; null until a crawl is done or <see cref="Rates.MinKills"/> kills are in.</summary>
    public double? LevelsPerHour => Rates.PerHour(Levels, ActiveHours * 60, Finished, Kills);
    /// <summary>The count at the bar of a level as of <see cref="Start"/> (<see cref="Roster.TrioRankAt"/>); null: <see cref="Rank"/> at every level.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public Func<int, int>? RankAtLevel { get; init; }
    public double XpAt(int level) => Planner.XpMultiplier(RankAtLevel?.Invoke(level) ?? Rank);
    /// <summary>What a route choice and a comparison are saved against: the trio and the time it started (<see cref="Journeys.RelevelKey(string, DateTime)"/>). Stays on this PC.</summary>
    public string Key => Journeys.RelevelKey(TrioKey, Start);
}

/// <summary>
/// One class or race the log knows, as the pages draw it beside the relevels (decision 11): its level now (null: the log never placed it), its rank, whether the log
/// pins that rank, when it last reincarnated, and the trio and time it last earned XP on (null: not leveled since it reincarnated).
/// </summary>
public sealed record MemberState(string Member, bool IsRace, int? Level, int Rank, bool Sure, DateTime? Reincarnated, string? LastTrio, DateTime? LastEarned);

/// <summary>
/// Relevels as the user defined them (docs/specs/relevel-model.md, decisions 2 to 4): one trio's unbroken leveling, worked out in one pure pass over the
/// visits (<see cref="PlayFacts.Pairs"/> for the trio, never the loadout rows). Nothing is stored. Design rule 30 says who earns each kill's XP, kept
/// for each member across trios and reincarnations: the roster says when a member was at 1 or at the cap, and the pass's own play takes it between.
/// </summary>
public static class TrioRelevels
{
    /// <summary>Every relevel, oldest first.</summary>
    public static List<TrioRelevel> Of(PlayFacts facts, EngineState state, TrackerOptions o, IReadOnlyList<FieldStretch>? field = null) =>
        new Pass(facts, state.Roster, o, field).Run();

    /// <summary>Every class and race the log knows (classes by abbreviation, then the races), each as <see cref="MemberState"/>: the same pass as <see cref="Of"/>, so no view sums or re-solves.</summary>
    public static List<MemberState> Members(PlayFacts facts, EngineState state, TrackerOptions o, IReadOnlyList<FieldStretch>? field = null) =>
        Both(facts, state, o, field).Members;

    /// <summary>The relevels and the members out of one pass, for the service that keeps both under one key.</summary>
    public static (List<TrioRelevel> Relevels, List<MemberState> Members) Both(PlayFacts facts, EngineState state, TrackerOptions o, IReadOnlyList<FieldStretch>? field = null)
    {
        var pass = new Pass(facts, state.Roster, o, field);
        var relevels = pass.Run();
        return (relevels, pass.Members());
    }

    /// <summary>
    /// Decision 3's one rule for play at the cap, in one place so a change flips it here: a stretch that began at the cap of its day is farming. It earns
    /// nothing, joins no relevel and ends none, whatever trio played it (the user is to confirm that another trio's farming ends nothing).
    /// </summary>
    internal static bool IsFarming(int? level, int cap) => level is { } l && l >= cap;

    /// <summary>A visit earned XP when it began below the cap of its day, wasn't played on a loadout at the cap, and holds a kill with XP (a percent or an unknown amount) or levels gained.</summary>
    internal static bool Earned(Visit v, TrackerOptions o) =>
        !IsFarming(v.LevelStart, o.CapOn(v)) && !v.PlayedOnACapLoadout(o.CapOn(v))
        && (v.PercentKills > 0 || v.UnknownXpKills > 0 || v.LevelsGained > 0 || (v.LevelStart is { } a && v.LevelEnd is { } b && b > a));

    /// <summary>The same for an open-world hunt.</summary>
    internal static bool Earned(FieldStretch f, TrackerOptions o) =>
        !IsFarming(f.Level, o.CapOn(f.Start, f.Level)) && !f.PlayedOnACapLoadout(o.CapOn(f.Start, f.Level)) && (f.PercentKills > 0 || f.UnknownXpKills > 0 || f.Levels > 0);

    private sealed class Part
    {
        public required RelevelLevelings.Seg Seg { get; init; }
        public DateTime Start => Seg.Start;
        public DateTime End { get; init; }
        public string? Trio { get; init; }
        public string? TrioKey { get; init; }
        public string? Race { get; set; }
        public int? Level { get; init; }
        public int? LevelEnd { get; init; }
        public int Cap { get; init; }
    }

    private sealed class Open
    {
        public required string TrioKey { get; init; }
        public string Trio { get; set; } = "";
        public List<(Part Part, RelevelLevelings.Who Who)> Parts { get; } = [];
        public Dictionary<string, int> Climbers { get; } = new(StringComparer.Ordinal);
        public HashSet<string> Loadout { get; } = new(StringComparer.Ordinal);
        public HashSet<string> Races { get; } = new(StringComparer.Ordinal);
        public int? From { get; set; }
        public bool BeforeLog { get; set; }
        public DateTime LastEnd { get; set; }
    }

    private sealed record RosterEvent(DateTime T, int Order, string Member, bool Reset);

    private sealed class Pass(PlayFacts facts, Roster roster, TrackerOptions o, IReadOnlyList<FieldStretch>? field)
    {
        private readonly Dictionary<string, int> _lv = new(StringComparer.Ordinal);
        private readonly List<TrioRelevel> _done = [];
        private readonly Dictionary<string, (string Trio, DateTime At)> _last = new(StringComparer.Ordinal);
        private List<RosterEvent> _events = [];
        private int _next;
        private Open? _cur;

        public List<TrioRelevel> Run()
        {
            var events = _events = RosterEvents();
            var lastRace = new Dictionary<string, string?>();
            foreach (var p in Parts())
            {
                if (_cur != null)
                {
                    if (p.TrioKey == null) Close(RelevelEnd.UnknownTrio);
                    else if (p.TrioKey != _cur.TrioKey) Close(RelevelEnd.OtherTrio);
                    else if (ReincarnatedBetween(_cur, p)) Close(RelevelEnd.Reincarnated);
                }
                for (; _next < events.Count && events[_next].T <= p.Start; _next++) Apply(events[_next]);
                if (p.TrioKey == null) continue;
                p.Race ??= lastRace.GetValueOrDefault(p.TrioKey);
                lastRace[p.TrioKey] = p.Race;

                var loadout = p.TrioKey.Split('/').Concat(p.Race != null ? [p.Race] : []).ToList();
                var tookShownLevel = Place(loadout, p);
                var c = _cur ??= new Open { TrioKey = p.TrioKey };
                c.Trio = p.Trio ?? c.Trio;
                foreach (var m in loadout) c.Loadout.Add(m);
                if (p.Race != null) c.Races.Add(p.Race);

                // Rule 30: who earned this stretch's XP.
                var (earners, open) = RelevelLevelings.Lowest(loadout, _lv, p.Cap, p.LevelEnd ?? p.Level, Array.Empty<string>());
                var on = loadout.Where(m => !earners.Contains(m) && !open.Contains(m)).Order(StringComparer.Ordinal).ToList();
                var waits = open.Where(m => !earners.Contains(m)).OrderBy(m => m, StringComparer.Ordinal).Select(m => new Wait(m, _lv[m])).ToList();
                c.From ??= earners.Count > 0 ? earners.Min(m => _lv[m]) : p.Level ?? 1;
                if (c.Parts.Count == 0 && earners.Any(tookShownLevel.Contains)) c.BeforeLog = true;
                foreach (var m in earners)
                {
                    c.Climbers.TryAdd(m, _lv[m]);
                    _last[m] = (p.TrioKey, p.End);
                    if ((p.LevelEnd ?? p.Level) is { } up) _lv[m] = Math.Max(_lv[m], Math.Min(p.Cap, up));
                }
                c.Parts.Add((p, new RelevelLevelings.Who(RelevelLevelings.Ordered(earners, p.Race), on, waits, p.Level, p.LevelEnd, 0)));
                c.LastEnd = p.End;
                // Its climbers reached the cap of the day: done, and it never reopens (Kunark's 50 to 55 is a new relevel).
                if (c.Climbers.Count > 0 && c.Climbers.Keys.All(m => _lv[m] >= p.Cap)) Close(RelevelEnd.Cap);
            }
            if (_cur != null) Close(RelevelEnd.Open);
            return _done;
        }

        /// <summary>After <see cref="Run"/>: every roster member, the roster's later events applied (a reincarnation after the last earning puts it at 1 and clears where it last earned).</summary>
        public List<MemberState> Members()
        {
            for (; _next < _events.Count; _next++) Apply(_events[_next]);
            MemberState Of(string member, bool isRace, Incarnation i)
            {
                var last = _last.TryGetValue(member, out var l) ? l : ((string Trio, DateTime At)?)null;
                int? level = _lv.TryGetValue(member, out int at) ? at : i.Level;
                return new MemberState(member, isRace, level, i.Rank, i.Sure, Journeys.Times(i).Cast<DateTime?>().LastOrDefault(), last?.Trio, last?.At);
            }
            return roster.Classes.Values.Select(i => (Name: ClassNames.Abbrev(i.Name), I: i)).OrderBy(x => x.Name, StringComparer.Ordinal).Select(x => Of(x.Name, false, x.I))
                .Concat(roster.Races.Values.OrderBy(i => i.Name, StringComparer.Ordinal).Select(i => Of(i.Name, true, i))).ToList();
        }

        /// <summary>Every earning stretch in time order: visits, and open-world hunts under the trio of the crawl nearest them.</summary>
        private List<Part> Parts()
        {
            var who = facts.Pairs;
            var parts = new List<Part>();
            foreach (var v in facts.Visits.Where(v => TrioRelevels.Earned(v, o)))
            {
                var (trio, race) = who.GetValueOrDefault(v.Id);
                parts.Add(new Part
                {
                    Seg = new RelevelLevelings.Seg(v.Start, v, null, 0, VisitStats.From(v, v.EndTime, o)),
                    End = v.EndTime,
                    Trio = trio,
                    TrioKey = trio != null ? ClassNames.TrioKey(trio) : null,
                    Race = race,
                    Level = v.LevelStart,
                    LevelEnd = v.LevelEnd ?? v.LevelStart,
                    Cap = o.CapOn(v.Start, v.LevelStart),
                });
            }
            foreach (var (key, hunts) in Journeys.FieldByTrio(facts.Visits, who, field, o))
                foreach (var f in hunts.Where(f => TrioRelevels.Earned(f, o)))
                    parts.Add(new Part
                    {
                        Seg = new RelevelLevelings.Seg(f.Start, null, f, 0),
                        End = f.End,
                        Trio = key,
                        TrioKey = key,
                        Level = f.Level,
                        LevelEnd = f.LevelEnd ?? f.Level,
                        Cap = o.CapOn(f.Start, f.Level),
                    });
            return parts.OrderBy(p => p.Start).ToList();
        }

        /// <summary>Each time a member was at 1 (a reincarnation) or seen at the cap; a sighting at the cap sorts before a reincarnation the same second.</summary>
        private List<RosterEvent> RosterEvents()
        {
            var events = new List<RosterEvent>();
            foreach (var i in roster.Classes.Values) Add(events, ClassNames.Abbrev(i.Name), i);
            foreach (var i in roster.Races.Values) Add(events, i.Name, i);
            return events.OrderBy(e => e.T).ThenBy(e => e.Order).ToList();
        }

        private static void Add(List<RosterEvent> events, string member, Incarnation i)
        {
            events.AddRange(Journeys.Times(i).Select(t => new RosterEvent(t, 1, member, true)));
            events.AddRange(i.CapSeen.Select(t => new RosterEvent(t, 0, member, false)));
        }

        private void Apply(RosterEvent e)
        {
            _lv[e.Member] = e.Reset ? 1 : o.CapOn(e.T);
            if (e.Reset) _last.Remove(e.Member);
        }

        /// <summary>
        /// Puts the loadout's members at a level before a stretch. The shown level is the lowest member's, so it is a floor for everyone placed.
        /// A member not placed yet takes the shown level when no placed member is at it; when one is, the shown level is explained and the other is capped help.
        /// When every member is above the shown level, the lowest drop to it. Returns the members that took the shown level.
        /// </summary>
        private HashSet<string> Place(List<string> loadout, Part p)
        {
            var took = new HashSet<string>(StringComparer.Ordinal);
            var unplaced = loadout.Where(m => !_lv.ContainsKey(m)).Distinct().ToList();
            if (p.Level is { } shown)
            {
                bool explained = loadout.Any(m => _lv.TryGetValue(m, out int at) && at == shown);
                foreach (var m in loadout.Where(m => _lv.TryGetValue(m, out int at) && at < shown).ToList()) _lv[m] = shown;
                foreach (var m in unplaced)
                {
                    _lv[m] = explained ? p.Cap : shown;
                    if (!explained) took.Add(m);
                }
                // Every member already above the shown level: a reincarnation the log couldn't count (a loadout swapped away before its next /who).
                // The shown level is what the game says, so the lowest members drop to it and climb from there.
                if (!loadout.Any(m => _lv[m] <= shown))
                {
                    int lowest = loadout.Min(m => _lv[m]);
                    foreach (var m in loadout.Where(m => _lv[m] == lowest)) _lv[m] = shown;
                }
            }
            else foreach (var m in unplaced) _lv[m] = p.Cap;
            return took;
        }

        /// <summary>One of the relevel's four was reincarnated after its last stretch and before this one: its levels start again.</summary>
        private bool ReincarnatedBetween(Open c, Part p) =>
            c.Loadout.Where(m => !c.Races.Contains(m)).Select(m => roster.Classes.GetValueOrDefault(m))
                .Concat(c.Races.Select(r => roster.Races.GetValueOrDefault(r)))
                .Any(i => i != null && Journeys.Times(i).Any(t => t > c.LastEnd && t <= p.Start));

        private void Close(RelevelEnd end)
        {
            _done.Add(Build(_cur!, end));
            _cur = null;
        }

        private TrioRelevel Build(Open c, RelevelEnd end)
        {
            var parts = c.Parts.Select(x => x.Part).ToList();
            var vs = parts.Where(p => p.Seg.V != null).Select(p => p.Seg.V!).ToList();
            var stats = parts.Where(p => p.Seg.V != null).Select(p => p.Seg.S!).ToList();
            var hunts = parts.Where(p => p.Seg.F != null).Select(p => p.Seg.F!).ToList();
            int from = c.From ?? 1;
            var climbers = c.Climbers.OrderBy(x => c.Races.Contains(x.Key) ? 0 : 1).ThenBy(x => x.Key, StringComparer.Ordinal)
                .Select(x => new ClimberSpan(x.Key, c.Races.Contains(x.Key), x.Value, _lv[x.Key])).ToList();
            int to = Math.Max(from, climbers.Count > 0 ? climbers.Min(x => x.To) : parts.Max(p => p.LevelEnd ?? p.Level ?? from));
            var start = parts.Min(p => p.Start);
            var stop = parts.Max(p => p.End);
            int cap = o.CapOn(stop, to);
            var classes = c.TrioKey.Split('/');
            var segs = c.Parts.Select(x => x.Part.Seg).ToList();
            var levelings = new List<Leveling>();
            for (int a = 0; a < segs.Count;)
            {
                int b = a + 1;
                while (b < segs.Count && RelevelLevelings.Same(c.Parts[b].Who, c.Parts[a].Who)) b++;
                levelings.Add(RelevelLevelings.One(c.TrioKey, from, segs.GetRange(a, b - a), c.Parts[a].Who, o));
                a = b;
            }
            string? race = parts.Select(p => p.Race).Where(r => r != null).GroupBy(r => r).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
            return new TrioRelevel(c.Trio, c.TrioKey, race, start, stop, from, to, end == RelevelEnd.Cap, end)
            {
                Climbers = climbers,
                Helping = c.Loadout.Where(m => !c.Climbers.ContainsKey(m) && _lv[m] < cap).Order(StringComparer.Ordinal).Select(m => new Wait(m, _lv[m])).ToList(),
                Levelings = levelings,
                CrawlIds = vs.Select(v => v.Id).ToList(),
                ActiveHours = (stats.Sum(s => s.ActiveMinutes) + hunts.Sum(f => f.Minutes)) / 60,
                Rank = roster.TrioRankAt(classes, from, o.BaseCap, start),
                RankAtLevel = L => roster.TrioRankAt(classes, L, o.BaseCap, start),
                Cap = cap,
                BeforeLog = c.BeforeLog,
                Kills = vs.Sum(v => v.Kills) + hunts.Sum(f => f.Kills),
                Levels = stats.Sum(s => s.LevelsGained) + hunts.Sum(f => f.Levels),
                Finished = vs.Any(v => v.Completed),
                T5 = stats.Sum(s => s.T5),
                Deaths = vs.Sum(v => v.Deaths),
                Legs = Journeys.Legs(vs, stats, hunts, v => PlayFacts.IsGrouped(facts.PartyShare(v.Id))),
                Curve = Journeys.Curve(vs, stats, hunts, from, to, false, o),
            };
        }
    }
}
