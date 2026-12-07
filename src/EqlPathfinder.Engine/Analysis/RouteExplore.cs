using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// A try (docs/specs/routes-explore.md): one stretch of the route put at a place with few visits, at the difficulty the route already plays there, to learn it.
/// Every word is ready to show; a page adds nothing up.
/// </summary>
/// <param name="Place">The cell's place with its difficulty ("Kurn's Tower D4").</param>
/// <param name="Name">The same, as a stop is named ("Kurn's Tower D4").</param>
/// <param name="From">The level it starts at, and <paramref name="To"/> the level reached.</param>
/// <param name="Visits">Yours and players who share, counted together.</param>
/// <param name="ExtraHours">The time it adds against the place it replaced (negative: it is quicker); the route's own hours differ by this.</param>
public sealed record RouteTry(string Place, string Name, int Difficulty, int From, int To, int Visits, string Source, double ExtraHours)
{
    /// <summary>"21–24".</summary>
    public string Range => $"{From}–{To}";
    /// <summary>"a try: 1 visit so far (players who share)".</summary>
    public string Words => $"a try: {Visits} visit{(Visits == 1 ? "" : "s")} so far ({Source})";
    /// <summary>"≈ +6 min" when it costs a minute or more (or "≈ −2 min" when it saves that), else null: a try that costs nothing shows no price.</summary>
    public string? Price => RouteExplore.PriceWords(ExtraHours);
    /// <summary>The switch's price: "+6 min this relevel".</summary>
    public string? SwitchPrice => RouteExplore.PriceWords(ExtraHours) is { } p ? p.Replace("≈ ", "") + " this relevel" : null;
    /// <summary>For "to go"'s (i): "Kurn's Tower D4 (21–24) is a try: 1 visit so far, so its time is a rough guess."</summary>
    /// <summary>The overlay's foot in the try's crawl.</summary>
    public string Foot => $"A try: {Visits} visit{(Visits == 1 ? "" : "s")} here before this one. This crawl gives your route its numbers.";
    public string Rough => $"{Name} ({Range}) is a try: {Visits} visit{(Visits == 1 ? "" : "s")} so far, so its time is a rough guess.";
}

/// <summary>A closed crawl of the relevel, as the levels it earned XP at: <paramref name="From"/> up to (not including) <paramref name="To"/>.</summary>
public sealed record PlayedCrawl(string Place, int From, int To);

/// <summary>A try that has been played, kept showing for the rest of its levels: its place (with difficulty), the levels it was drawn for, and the visits it had before the relevel.</summary>
public sealed record RouteTryHeld(string Place, int Difficulty, int From, int To, int Visits, string Source);

/// <summary>A stretch See the world chose over: levels <paramref name="From"/> to <paramref name="To"/> (reached) at one difficulty, and whether every place with numbers there is already known to you (3 or more of your visits).</summary>
public sealed record WorldStretch(int From, int To, bool Known);

/// <summary>
/// See the world's facts for a route: <see cref="Kind"/> is "mix" (places you have been least), "known" (you know every place with numbers, so Balanced's route) or "new"
/// (nothing is yours yet, so Balanced's route for now). The words are the designer's, ready to show.
/// </summary>
public sealed record RouteWorld(string Kind, string CardWords, string? Why, string RouteLine, string VsBalanced, double HoursVsBalanced, double T5VsBalanced, IReadOnlyList<WorldStretch> Stretches);

/// <summary>Tries and See the world (docs/specs/routes-explore.md): what each picks, and the words for it. Pure, from the route model and the plain route.</summary>
internal static class RouteExplore
{
    /// <summary>A try costs at most this many minutes on Fastest, and on every other choice.</summary>
    public const double TryMinutesFastest = 5, TryMinutes = 15;
    /// <summary>A place with this many visits of yours is known: See the world has nothing newer to offer there.</summary>
    public const int KnownVisits = 3;
    /// <summary>See the world takes a place no longer than this many times the quickest; its stretches are at least <see cref="MinStretch"/> levels, cut at about <see cref="BlockLevels"/>.</summary>
    public const double WorldWithin = 1.5;
    public const int MinStretch = 3, BlockLevels = 5;


    public static string? PriceWords(double hours)
    {
        long m = (long)Math.Round(hours * 60);
        return m == 0 ? null : $"≈ {(m > 0 ? "+" : "−")}{Math.Abs(m)} min";
    }

    /// <summary>
    /// A next best way's price, plain text: "+20 min", and with <paramref name="t5"/> (Most motes and Balanced) "+20 min · −6 Major-eq";
    /// "about the same" when both round to nothing. <see cref="PriceWords(double)"/> is a try's.
    /// </summary>
    public static string PriceWords(double hours, double? t5)
    {
        int m = (int)Math.Round(hours * 60), q = (int)Math.Round(t5 ?? 0);
        string time = m == 0 ? "" : (m > 0 ? "+" : "−") + RouteWords.Minutes(Math.Abs(m));
        string eq = q != 0 ? $"{(q > 0 ? "+" : "−")}{Math.Abs(q)} Major-eq" : "";
        return time == "" && eq == "" ? "about the same" : string.Join(" · ", new[] { time, eq }.Where(x => x != ""));
    }

    public static string KnowWords(int ownVisits) => ownVisits switch { 0 => "new to you", 1 => "been once", 2 => "been twice", _ => $"been {ownVisits} times" };

    private static bool Thin(RouteCell c) => c.OwnVisits + c.SharedVisits is >= 1 and < RouteModel.ThinVisits;

    private static uint Rank(string seed, string place, int difficulty) => BitConverter.ToUInt32(SHA256.HashData(Encoding.UTF8.GetBytes($"{seed}|{place}|{difficulty}")));

    /// <summary>
    /// A try already played this relevel, from facts: a closed crawl of it (levels <see cref="PlayedCrawl.From"/> up to <see cref="PlayedCrawl.To"/>) at a place that had under
    /// <see cref="RouteModel.ThinVisits"/> visits at each of those levels before the relevel (<paramref name="before"/>: the cells as of the relevel's start).
    /// The relevel has the one try, so none is drawn after it, and <c>Held</c> keeps it showing for the rest of its levels: the draw's own end (<paramref name="rangeEnd"/>, the place and its start) or the crawl's.
    /// </summary>
    public static (bool Played, RouteTryHeld? Held) TryOf(IEnumerable<PlayedCrawl> closed, IReadOnlyList<RouteCell> before, Func<string, int, int?> rangeEnd)
    {
        foreach (var c in closed)
        {
            // Thin where it began; at the later levels of the draw (up to its end, else the crawl's) thin or no cell at all (0 visits). Levels past the draw's end are the player's own.
            int end = rangeEnd(c.Place, c.From) ?? c.To;
            var cells = Enumerable.Range(c.From, Math.Max(1, Math.Min(c.To, end) - c.From)).Select(l => before.FirstOrDefault(x => !x.ClearOnly && x.Level == l && x.Place == c.Place)).ToList();
            if (cells[0] == null || !Thin(cells[0]!) || cells.Skip(1).Any(x => x != null && !Thin(x))) continue;
            var least = cells.Where(x => x != null).MinBy(x => x!.OwnVisits + x.SharedVisits)!;
            return (true, new RouteTryHeld(c.Place, least!.Difficulty, c.From, Math.Max(c.To, end), least.OwnVisits + least.SharedVisits, RouteModel.SourceOf(least.OwnVisits, least.SharedVisits)));
        }
        return (false, null);
    }

    /// <summary>The try held after its crawl, shown with the visits it had before the relevel; null when none of its levels has a cell now.</summary>
    public static (Dictionary<int, RouteCell> Held, RouteTry Try)? HoldTry(RouteModel model, RouteTryHeld h, int from, int to)
    {
        var held = new Dictionary<int, RouteCell>();
        for (int l = Math.Max(from, h.From); l < Math.Min(to, h.To); l++)
            if (model.CellsAt(l).FirstOrDefault(c => c.Place == h.Place && c.Difficulty == h.Difficulty) is { } cell) held[l] = cell;
        if (held.Count == 0) return null;
        var least = held.Values.MinBy(c => c.OwnVisits + c.SharedVisits)!;   // the visits now; the count from before was for the thin check
        return (held, new RouteTry(h.Place, $"{RouteShape.BaseName(h.Place)} D{h.Difficulty}", h.Difficulty, h.From, h.To, least.OwnVisits + least.SharedVisits, RouteModel.SourceOf(least.OwnVisits, least.SharedVisits), 0));
    }

    /// <summary>
    /// The one try for a relevel, or none: among the legs of the plain route, a place with 1 or 2 visits at every level of the leg and the leg's own difficulty
    /// (never one the leg already uses, a pin or a token place) that costs at most 5 minutes (Fastest) or 15. The draw is by <see cref="RouteInputs.TrySeed"/>,
    /// the same for the same relevel, whatever the level or the other candidates. The cell of each level it holds is in <c>Held</c>.
    /// </summary>
    public static (Dictionary<int, RouteCell> Held, RouteTry Try)? DrawTry(RouteModel model, RouteAsk ask, ShapedRoute plain, RouteInputs inputs)
    {
        double limit = (ask.Choice == RouteChoice.Fastest ? TryMinutesFastest : TryMinutes) / 60;
        var steps = plain.Plan.Steps.ToDictionary(s => s.Level);
        var found = new List<(int From, string Place, Dictionary<int, RouteCell> Held, RouteLeg Leg, double Extra)>();
        foreach (var leg in plain.Plan.Legs)
        {
            var levels = Enumerable.Range(leg.From, leg.To - leg.From).ToList();
            if (levels.Any(l => !steps.ContainsKey(l))) continue;
            string baseName = RouteShape.BaseName(leg.Place);
            if (ask.Pins.Any(p => RouteShape.SamePlace(p.Place, baseName)) || ask.TokenPlaces.Any(t => RouteShape.SamePlace(t, baseName))) continue;
            foreach (var cand in model.CellsAt(leg.From).Where(c => c.Difficulty == leg.Difficulty && c.Place != leg.Place).Select(c => c.Place).Distinct())
            {
                var held = new Dictionary<int, RouteCell>();
                foreach (var l in levels)
                {
                    var cell = model.CellsAt(l).FirstOrDefault(c => c.Place == cand && c.Difficulty == leg.Difficulty);
                    if (cell == null || !Thin(cell)) { held = null!; break; }
                    held[l] = cell;
                }
                if (held == null) continue;
                double extra = held.Sum(kv => model.StepOf(kv.Value).Hours) - levels.Sum(l => steps[l].Hours);
                if (extra <= limit + 1e-9) found.Add((leg.From, cand, held, leg, extra));
            }
        }
        if (found.Count == 0) return null;
        // The lowest hash of (seed, place, difficulty): the pick does not move with the list's order or count, or with the level the route starts at.
        var pick = found.OrderBy(f => Rank(inputs.TrySeed, f.Place, f.Leg.Difficulty)).ThenBy(f => f.From).ThenBy(f => f.Place, StringComparer.Ordinal).First();
        var least = pick.Held.Values.MinBy(c => c.OwnVisits + c.SharedVisits)!;   // the fewest across its levels
        return (pick.Held, new RouteTry(pick.Place, $"{RouteShape.BaseName(pick.Place)} D{least.Difficulty}", least.Difficulty, pick.Leg.From, pick.Leg.To,
            least.OwnVisits + least.SharedVisits, RouteModel.SourceOf(least.OwnVisits, least.SharedVisits), pick.Extra));
    }

    /// <summary>
    /// See the world's picks over Balanced's plain route: at each stretch (3 or more levels at one difficulty, about 5 each) the place with the fewest of your visits among those
    /// with numbers at that difficulty and no more than half as long again as the quickest, ties to the quicker. A stretch where every place has 3 or more of your visits
    /// keeps what Balanced does there.
    /// </summary>
    public static (Dictionary<int, RouteCell> Held, List<WorldStretch> Stretches) PickWorld(RouteModel model, ShapedRoute balanced, RouteInputs inputs)
    {
        var held = new Dictionary<int, RouteCell>();
        var stretches = new List<WorldStretch>();
        var run = new List<RouteStep>();
        void Flush()
        {
            if (run.Count >= MinStretch)
            {
                int blocks = Math.Max(1, run.Count / BlockLevels), at = 0;
                for (int b = 0; b < blocks; b++)
                {
                    int size = run.Count / blocks + (b < run.Count % blocks ? 1 : 0);
                    Stretch(run.Skip(at).Take(size).Select(s => s.Level).ToList(), run[0].Cell.Difficulty);
                    at += size;
                }
            }
            run.Clear();
        }
        void Stretch(List<int> levels, int difficulty)
        {
            var options = new List<(string Place, List<RouteCell> Cells, double Hours, int Own)>();
            foreach (var place in model.CellsAt(levels[0]).Where(c => c.Difficulty == difficulty).Select(c => c.Place).Distinct())
            {
                var cells = levels.Select(l => model.CellsAt(l).FirstOrDefault(c => c.Place == place && c.Difficulty == difficulty)).OfType<RouteCell>().ToList();
                if (cells.Count < levels.Count || cells.Any(c => c.OwnVisits + c.SharedVisits == 0)) continue;   // a place nobody has been has no numbers (rule 2)
                options.Add((place, cells, cells.Sum(c => model.StepOf(c).Hours), cells.Max(c => c.OwnVisits)));
            }
            if (options.Count == 0) return;
            double quickest = options.Min(o => o.Hours);
            bool known = options.All(o => o.Own >= KnownVisits);
            stretches.Add(new WorldStretch(levels[0], levels[^1] + 1, known));
            if (known) return;
            var pick = options.Where(o => o.Hours <= quickest * WorldWithin + 1e-12).OrderBy(o => o.Own).ThenBy(o => o.Hours).ThenBy(o => o.Place, StringComparer.Ordinal).First();
            for (int i = 0; i < levels.Count; i++) held[levels[i]] = pick.Cells[i];
        }
        foreach (var s in balanced.Plan.Steps)
        {
            if (run.Count > 0 && (s.Level != run[^1].Level + 1 || s.Cell.Difficulty != run[0].Cell.Difficulty)) Flush();
            run.Add(s);
        }
        Flush();
        return (held, stretches);
    }

    /// <summary>"0.7 h longer and 32 Major-eq less than Balanced": each number says its own way; "the same as Balanced" when both round to nothing.</summary>
    public static string VsWords(double dh, double dt)
    {
        double h = Math.Round(Math.Abs(dh), 1, MidpointRounding.AwayFromZero), t = Math.Round(Math.Abs(dt), MidpointRounding.AwayFromZero);
        return h == 0 && t == 0 ? "the same as Balanced"
            : $"{h.ToString("0.0", CultureInfo.InvariantCulture)} h {(dh < 0 ? "quicker" : "longer")} and {t} Major-eq {(dt <= 0 ? "less" : "more")} than Balanced";
    }

    /// <summary>The words for See the world's route against Balanced's: the same route, or places you've been least.</summary>
    public static RouteWorld WorldOf(ShapedRoute route, ShapedRoute balanced, IReadOnlyList<WorldStretch> stretches, int from, int to)
    {
        var mine = route.Plan.Steps.ToDictionary(s => s.Level, s => s.Cell);
        bool same = balanced.Plan.Steps.Count == route.Plan.Steps.Count && balanced.Plan.Steps.All(s => mine.TryGetValue(s.Level, out var c) && c == s.Cell);
        bool noneOwn = route.Plan.Steps.All(s => s.Cell.OwnVisits == 0);
        string kind = same && noneOwn ? "new" : same && stretches.Count > 0 && stretches.All(s => s.Known) ? "known" : "mix";
        double dh = route.HoursReaching(to) - balanced.HoursReaching(to), dt = route.T5Reaching(to) - balanced.T5Reaching(to);   // the hours both routes reach, as the card words them
        string vs = VsWords(dh, dt);
        return kind switch
        {
            "new" => new RouteWorld(kind, "Everywhere is new to you yet: Balanced's route for now",
                "Every place with numbers at these levels is new to you, so this is Balanced's route for now. It changes as you play and as players who share bring their numbers.",
                "See the world (Balanced's places for now)", vs, dh, dt, stretches),
            "known" => new RouteWorld(kind, $"You know every place with numbers at {from}–{to}: Balanced's route",
                "Every place with numbers at these levels has 3 or more of your visits, so this is Balanced's route. New places join it as players who share bring their numbers.",
                "See the world (Balanced's places for now)", vs, dh, dt, stretches),
            _ => new RouteWorld(kind, "Places you've been least, at Balanced's difficulties", null, "See the world", vs, dh, dt, stretches),
        };
    }
}
