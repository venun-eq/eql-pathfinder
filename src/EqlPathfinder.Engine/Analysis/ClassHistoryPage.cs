using System.Globalization;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>Where the strip draws one stretch of a lane or block: the levels it covers and the places played there (the page's stops).</summary>
public sealed record HistoryStretch(int From, int To, IReadOnlyList<JourneyLeg> Route);

/// <summary>A label on a lane or block, at a level.</summary>
public sealed record HistoryLabel(int At, string Text);

/// <summary>One lane of a piece (a block is one lane drawn the height of the row): its stretches, labels and the levels where a member waited on it.</summary>
public sealed record HistoryLane(IReadOnlyList<HistoryStretch> Stretches, IReadOnlyList<HistoryLabel> Labels, IReadOnlyList<int> Waits, int? ParkedAt);

/// <summary>Lanes where the classes went apart, or one block where all of them earned together.</summary>
public sealed record HistoryPiece(bool Together, IReadOnlyList<HistoryLane> Lanes);

/// <summary>A line of the Active column: <paramref name="Who"/> is a class, a few, "each" or none (one lane), <paramref name="ToGo"/> Home's hours to go (null off the trio on now).</summary>
public sealed record HistoryAmount(string? Who, string Hours, string? ToGo, string Title);

/// <summary>The words of a trio's race against your usual (<see cref="BandCompare"/>): minutes ahead (negative: behind), its hours and your usual's over the levels that have one.</summary>
public sealed record TrioVerdict(string? Way, double? AheadMinutes, double? Hours, double? UsualHours, IReadOnlyList<CurvePoint> Usual);

/// <summary>One trio's line in an opened row: what it leveled, over which levels, in what hours, how that went against your usual. <paramref name="Header"/> is Visits' header for its relevel: `trio · who span · race`.</summary>
public sealed record HistoryTrio(string Trio, string Leveled, int From, int To, double Hours, double? LevelsPerHour, int Rank, bool TooShort, string? Way, double? AheadMinutes,
    double? RaceHours, double? UsualHours, IReadOnlyList<CurvePoint> Curve, IReadOnlyList<CurvePoint> Usual, string TrioKey, DateTime Start, DateTime End, string Header, string Name);

/// <summary>A row of History → Relevels as the page draws it: every word is the engine's.</summary>
public sealed record HistoryRow(string Key, string Classes, string Span, string Race, DateTime First, bool Now, bool Best, int Group, string State, int Trios, bool BeforeLog,
    IReadOnlyList<HistoryAmount> Active, KillPace? KillPace, double T5, int Deaths, IReadOnlyList<HistoryPiece> Strip, string Words, string? Help, string HelpTitle,
    string Heading, IReadOnlyList<HistoryTrio> Lines, int Selected, bool InPlan)
{
    /// <summary>The row's latest relevel against your usual then (the answer Home gave it, <see cref="LevelRace.Verdict"/>): the word and the minutes ahead (negative: behind); null with no usual.</summary>
    public string? ThenWay { get; init; }
    public double? ThenMinutes { get; init; }

    /// <summary>It began before the 11-10 patch: it was raced by the relevels before it, and the list says so once.</summary>
    public bool BeforePatch { get; init; }
}

/// <summary>A reincarnation between rows (Newest only).</summary>
public sealed record HistoryEvent(DateTime At, string Race, string Classes);

/// <summary>Newest's list: a row by its key, or a reincarnation.</summary>
public sealed record HistoryEntry(string? Row, HistoryEvent? Event);

/// <summary>History → Relevels' rows, in Newest and Fastest order (the beta). The page draws it and adds nothing up.</summary>
public sealed record HistoryPage(IReadOnlyList<HistoryRow> Rows, IReadOnlyList<HistoryEntry> Newest, IReadOnlyList<string> Fastest)
{
    /// <summary>The 11-10 patch's date as the divider says it (<see cref="RouteAnalysis.FarmPatch"/>).</summary>
    public string PatchWords => RouteAnalysis.FarmPatch.ToString("MM-dd", CultureInfo.InvariantCulture);
}

/// <summary>
/// <see cref="ClassHistory"/> as words and pieces for the page (docs/specs/relevel-history.md): the engine decides what each line says,
/// so a test reaches it; the page lays it out.
/// </summary>
public static class ClassHistoryPage
{
    private static readonly Dictionary<string, string> RaceAbbr = new(StringComparer.Ordinal)
    {
        ["Human"] = "HUM",
        ["Barbarian"] = "BAR",
        ["Erudite"] = "ERU",
        ["Wood Elf"] = "ELF",
        ["High Elf"] = "HIE",
        ["Dark Elf"] = "DEF",
        ["Half Elf"] = "HEF",
        ["Dwarf"] = "DWF",
        ["Troll"] = "TRL",
        ["Ogre"] = "OGR",
        ["Halfling"] = "HFL",
        ["Gnome"] = "GNM",
        ["Iksar"] = "IKS",
        ["Kerran"] = "KRN",
        ["Froglok"] = "FRG",
        ["Half Dark Elf"] = "HDE",
    };

    public const string HelpTitle = "It earned nothing then: XP goes to the lowest in the group first.";

    private static string H(double h) => h.ToString("0.0", CultureInfo.InvariantCulture) + " h";
    private static string And(IReadOnlyList<string> m) => m.Count <= 1 ? string.Join("", m) : string.Join(", ", m.Take(m.Count - 1)) + " and " + m[^1];
    private static string Count(int n) => n switch { 2 => "two", 3 => "three", 4 => "four", 5 => "five", _ => n.ToString(CultureInfo.InvariantCulture) };

    /// <param name="killPace">A relevel's kill speed over its own crawls.</param>
    /// <param name="verdict">A trio's relevel against your usual, null when it has none (too short, no usual).</param>
    /// <param name="planAt">When each reincarnation Plan holds was made: the row's reincarnation among them is the one `In your plan` goes to.</param>
    public static HistoryPage Of(ClassHistory h, Func<TrioRelevel, KillPace?> killPace, Func<TrioRelevel, TrioVerdict?> verdict, IReadOnlyList<DateTime> planAt)
    {
        var fast = ClassClimbs.Fastest(h.Rows);
        var best = fast.FirstOrDefault(r => r.Group == ClimbGroup.AtCap);
        var rows = h.Rows.Select(r => Row(r, killPace, verdict, planAt, ReferenceEquals(r, best))).ToList();
        var entries = h.Rows.Select(r => (At: r.FirstDay, Entry: new HistoryEntry(r.Key, null), Order: 0))
            .Concat(h.Events.Select(e => (At: e.At, Entry: new HistoryEntry(null, new HistoryEvent(e.At, e.Race, string.Join(", ", e.Classes))), Order: 1)))
            .OrderByDescending(x => x.At).ThenBy(x => x.Order).Select(x => x.Entry).ToList();
        return new HistoryPage(rows, entries, fast.Select(r => r.Key).ToList());
    }

    /// <summary>The name of a trio's line as like-for-like and where the hours went say it (`WAR/DRU/BRD · HUM, BRD 1→25`): the line of the same trio that played over the same time, null when none did.</summary>
    public static string? NameOf(HistoryPage page, string trioKey, DateTime start, DateTime end) =>
        page.Rows.SelectMany(r => r.Lines).Where(l => l.TrioKey == trioKey && l.Start <= end && l.End >= start)
            .OrderByDescending(l => (Math.Min(l.End.Ticks, end.Ticks) - Math.Max(l.Start.Ticks, start.Ticks))).Select(l => l.Name).FirstOrDefault();

    private static HistoryRow Row(ClimbRow r, Func<TrioRelevel, KillPace?> killPace, Func<TrioRelevel, TrioVerdict?> verdict, IReadOnlyList<DateTime> planAt, bool best)
    {
        string D(string m) => r.Climbs.Any(c => c.IsRace && c.Member == m) ? RaceAbbr.GetValueOrDefault(m) ?? m[..Math.Min(3, m.Length)].ToUpperInvariant() : m;
        string Ds(IEnumerable<string> m) => string.Join(", ", m.Select(D));

        var state = r.State switch
        {
            ClimbState.Now => $"now, level {r.Level}",
            ClimbState.Parked => r.Level is { } l ? $"parked at {l}" : "parked",
            _ => "",
        };

        var strip = Strip(r, D, Ds);
        var (words, help) = (Words(r, D, Ds), Help(r, D));
        var active = Active(r, D);
        var trios = r.Trios.Select(t => Trio(r, t, verdict, D)).ToList();
        int sel = Math.Max(0, r.Trios.ToList().FindIndex(t => t.Relevel.Key == r.LatestRelevel.Key));
        bool inPlan = r.Reincarnated is { } at && planAt.Any(p => (p - at).Duration() < TimeSpan.FromMinutes(10));
        string span = $"{r.From}→{r.To}";
        string trioWord = r.TrioCount == 1 ? "1 trio" : $"{r.TrioCount} trios";
        string heading = $"{Ds(r.Climbs.Select(c => c.Member))} · {span}: " + active.Heading + $", on {trioWord}.";
        return new HistoryRow(r.Key, Ds(r.Climbs.Select(c => c.Member)), span, r.Climbs.FirstOrDefault(c => c.IsRace)?.Member ?? "", r.FirstDay, r.State == ClimbState.Now, best, (int)r.Group, state,
            r.TrioCount, r.BeforeLog, active.Lines, killPace(r.LatestRelevel), r.T5, r.Deaths, strip, words, help, HelpTitle, heading, trios, sel, inPlan)
        {
            ThenWay = verdict(r.LatestRelevel)?.Way,
            ThenMinutes = verdict(r.LatestRelevel)?.AheadMinutes,
            BeforePatch = r.FirstDay < RouteAnalysis.FarmPatch,
        };
    }

    /// <summary>Each class's own hours: one line, or one for each group of classes with equal hours.</summary>
    private static (List<HistoryAmount> Lines, string Heading) Active(ClimbRow r, Func<string, string> D)
    {
        var classes = r.Climbs.Where(c => !c.IsRace).ToList();
        if (classes.Count == 0) classes = r.Climbs.ToList();
        string Title(ClassClimb c)
        {
            string trios = c.Stretches.Select(s => s.RelevelKey).Distinct().Count() is var n && n == 1 ? "1 trio" : $"{n} trios";
            var helped = r.Marks.Where(m => m.Helpers.Contains(c.Member)).Select(m => m.At).Distinct().ToList();
            return $"{D(c.Member)}'s active hours from {c.From} to {c.To}, on {trios}." + (helped.Count > 0 ? $" The hours it helped at {string.Join(" and ", helped)} aren't counted." : "");
        }
        double Key(ClassClimb c) => Math.Round(c.Hours, 1);
        var lines = new List<HistoryAmount>();
        bool allEqual = classes.Select(Key).Distinct().Count() == 1;
        if (classes.Count == 1 || (allEqual && r.TogetherFromStart))
        {
            var c = classes[0];
            lines.Add(new HistoryAmount(null, H(c.Hours), c.ToGo is { } g ? g.ToString("0.0", CultureInfo.InvariantCulture) : null, Title(c)));
            return (lines, $"{H(c.Hours)}");
        }
        if (allEqual)
        {
            lines.Add(new HistoryAmount("each", H(classes[0].Hours), classes[0].ToGo is { } g ? g.ToString("0.0", CultureInfo.InvariantCulture) : null, Title(classes[0])));
            return (lines, $"{H(classes[0].Hours)} each");
        }
        foreach (var g in classes.GroupBy(c => (Key(c), c.ToGo)))
        {
            var first = g.First();
            lines.Add(new HistoryAmount(string.Join(", ", g.Select(c => D(c.Member))), H(first.Hours), first.ToGo is { } t ? t.ToString("0.0", CultureInfo.InvariantCulture) : null, Title(first)));
        }
        return (lines, string.Join(", ", classes.Select(c => $"{D(c.Member)} {H(c.Hours)}")));
    }

    private static HistoryTrio Trio(ClimbRow r, ClimbTrio t, Func<TrioRelevel, TrioVerdict?> verdict, Func<string, string> D)
    {
        string leveled = t.Members.Count == r.Climbs.Count && r.Climbs.Count > 1 ? $"all {Count(r.Climbs.Count)}" : string.Join(", ", t.Members.Select(D));
        var v = verdict(t.Relevel);
        double? lph = t.Relevel.LevelsPerHour;
        // Who climbed how far in this trio: `SHM 10→38, HUM and BRD 25→38`.
        var spans = r.Climbs.SelectMany(c => c.Stretches.Where(s => s.RelevelKey == t.Relevel.Key).Select(s => (c.Member, s.From, s.To)))
            .GroupBy(x => (x.From, x.To)).OrderBy(g => g.Key.From).ThenBy(g => g.Key.To)
            .Select(g => $"{And(g.Select(x => D(x.Member)).ToList())} {g.Key.From}→{g.Key.To}");
        string race = r.Climbs.FirstOrDefault(c => c.IsRace)?.Member ?? "";
        string name = string.Join(" · ", new[] { t.Relevel.Trio, string.Join(", ", spans) }.Where(x => x.Length > 0));
        string header = string.Join(" · ", new[] { name, race }.Where(x => x.Length > 0));
        return new HistoryTrio(t.Relevel.Trio, leveled, t.From, t.To, t.Hours, lph, t.Relevel.Rank, lph == null, v?.Way, v?.AheadMinutes, v?.Hours, v?.UsualHours, t.Relevel.Curve, v?.Usual ?? [],
            t.Relevel.TrioKey, t.Relevel.Start, t.Relevel.End, header, name);
    }

    private static List<HistoryPiece> Strip(ClimbRow r, Func<string, string> D, Func<IEnumerable<string>, string> Ds)
    {
        var pieces = new List<HistoryPiece>();
        bool many = r.Pieces.Count > 1;
        foreach (var piece in r.Pieces)
        {
            var lanes = new List<HistoryLane>();
            foreach (var lane in piece.Lanes)
            {
                var stretches = lane.Parts.Select(p => new HistoryStretch(p.From, p.To, p.Legs)).ToList();
                var labels = new List<HistoryLabel>();
                if (piece.Together)
                {
                    if (many)
                    {
                        var first = lane.Parts[0];
                        bool last = ReferenceEquals(piece, r.Pieces[^1]);
                        labels.Add(new HistoryLabel(first.From, last ? $"together from {first.From} on {first.Relevel.Trio}" : $"together {first.From}→{lane.Parts[^1].To} on {first.Relevel.Trio}"));
                        foreach (var p in lane.Parts.Skip(1).Where((p, i) => p.TrioKey != lane.Parts[i].TrioKey)) labels.Add(new HistoryLabel(p.From, p.Relevel.Trio));
                    }
                }
                else if (lane.Parts.Count == 0)
                    labels.Add(new HistoryLabel(lane.Level, $"{Ds(lane.Members)} · parked at {lane.Level}"));
                else
                {
                    labels.Add(new HistoryLabel(lane.Parts[0].From, $"{Ds(lane.Members)} · {lane.Parts[0].Relevel.Trio}"));
                    for (int i = 1; i < lane.Parts.Count; i++)
                        if (lane.Parts[i].TrioKey != lane.Parts[i - 1].TrioKey) labels.Add(new HistoryLabel(lane.Parts[i].From, lane.Parts[i].Relevel.Trio));
                }
                // A mark sits on the lane of a helper that went on to the level where it waited.
                var waits = piece.Together ? [] : r.Marks.Where(m => m.Helpers.Any(lane.Members.Contains) && lane.Parts.Any(p => p.From <= m.At && m.At <= p.To)).Select(m => m.At).Distinct().ToList();
                lanes.Add(new HistoryLane(stretches, labels, waits, lane.Parts.Count == 0 ? lane.Level : null));
            }
            pieces.Add(new HistoryPiece(piece.Together, lanes));
        }
        return pieces;
    }

    private static string PartWords(ClimbPart p, bool trio) => $"{p.From}→{p.To}" + (trio ? $" on {p.Relevel.Trio}" : "") + $", {H(p.Hours)}";

    private static string Words(ClimbRow r, Func<string, string> D, Func<IEnumerable<string>, string> Ds)
    {
        var named = new HashSet<string>(StringComparer.Ordinal);
        string Part(ClimbPart p) { bool show = named.Add(p.Relevel.Key); return PartWords(p, show); }
        var bits = new List<string>();
        foreach (var piece in r.Pieces)
        {
            string then = bits.Count > 0 && !piece.Together ? "then " : "";
            if (piece.Together)
            {
                var ps = piece.Parts;
                bits.Add($"together {string.Join(", ", ps.Select(Part))}");
                continue;
            }
            var lanes = piece.Lanes;
            var withParts = lanes.Where(l => l.Parts.Count > 0).ToList();
            bool uniform = lanes.Count > 1 && withParts.Count == lanes.Count && lanes.All(l => l.Parts.Count == 1)
                && lanes.Select(l => (l.Parts[0].From, l.Parts[0].To, Math.Round(l.Parts[0].Hours, 1))).Distinct().Count() == 1;
            if (uniform)
            {
                var p0 = lanes[0].Parts[0];
                bits.Add($"{then}Apart {p0.From}→{p0.To}: " + string.Join(", ", lanes.Select(l => { named.Add(l.Parts[0].Relevel.Key); return $"{Ds(l.Members)} on {l.Parts[0].Relevel.Trio}"; })) + $", {H(p0.Hours)} each");
                continue;
            }
            bool firstLane = true;
            foreach (var l in lanes)
            {
                string lead = firstLane ? then : "";
                firstLane = false;
                bits.Add(l.Parts.Count == 0 ? $"{lead}{Ds(l.Members)} parked at {l.Level}" : $"{lead}{Ds(l.Members)} " + string.Join(", ", l.Parts.Select(Part)));
            }
        }
        return string.Join(" · ", bits);
    }

    /// <summary>One sentence for each climb that was helped: who helped at a level while which classes leveled over which levels (the helpers of one climb are named once, whatever trios it ran in).</summary>
    private static string? Help(ClimbRow r, Func<string, string> D)
    {
        int Order(string m) => r.Climbs.ToList().FindIndex(c => c.Member == m);
        var marks = r.Marks.GroupBy(m => (m.At, m.From, m.To)).OrderBy(g => g.Key.From).ThenBy(g => g.Key.At).ThenBy(g => g.Key.To).Select(g => (g.Key.At, g.Key.From, g.Key.To,
            Helpers: g.SelectMany(m => m.Helpers).Distinct().OrderBy(Order).ToList(),
            While: g.SelectMany(m => m.While).Distinct().OrderBy(Order).ToList())).ToList();
        if (marks.Count == 0) return null;
        return string.Join("; ", marks.Select(m => $"{And(m.Helpers.Select(D).ToList())} helped at {m.At} while {And(m.While.Select(D).ToList())} leveled {m.From}→{m.To} (not in their hours)"));
    }
}
