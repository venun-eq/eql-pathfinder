using System.Text.Json.Serialization;
using EqlPathfinder.Engine.Model;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>Where an hour figure comes from: the trio's own pace at that level, the player's pace there on any trio, players who share, or Home's route for the trio on now.</summary>
public enum PaceSource { Trio, You, Shared, Home }

/// <summary>The hours the earners of a level take to gain it, with where the figure comes from. Per XP: at multiplier 1, the level's XP penalty is applied by the board (<see cref="BoardInput.Multiplier"/>).</summary>
public sealed record LevelPace(double Hours, PaceSource Source);

/// <summary>Hours to gain <paramref name="level"/> on <paramref name="trioKey"/>; null where nobody has leveled it.</summary>
public delegate LevelPace? PaceAt(string trioKey, int level);

/// <summary>
/// Per-level hours in three layers (decision 4, 12-01): a trio's own pace once it has played the level, else the player's pace at that level on any trio
/// (from at least <c>MinRelevels</c> relevels there), else players who share. Arrays are indexed by level; a missing level is null.
/// </summary>
public sealed class PaceTable(IReadOnlyDictionary<string, double?[]> byTrio, double?[] You, int[] YouRelevels, double?[] Shared, int minRelevels = 3)
{
    private static double? At(double?[]? a, int l) => a != null && l >= 0 && l < a.Length ? a[l] : null;

    public LevelPace? At(string trioKey, int level)
    {
        if (At(byTrio.GetValueOrDefault(trioKey), level) is { } own) return new(own, PaceSource.Trio);
        if (At(You, level) is { } you && level >= 0 && level < YouRelevels.Length && YouRelevels[level] >= minRelevels) return new(you, PaceSource.You);
        return At(Shared, level) is { } sh ? new(sh, PaceSource.Shared) : null;
    }
}

/// <summary>
/// Everything the board is worked out from. <c>Pace</c> is hours per level at XP multiplier 1 and <c>Multiplier</c> each trio's XP multiplier at a level
/// (as <c>Planner.XpMultiplier</c> of the trio's rank there); <c>FullBars</c> names the members whose bar at <c>FullBarLevel</c> (the cap before Kunark) is full;
/// <c>OnlyRaceNow</c> keeps of the races only <c>RaceNow</c> (none known, none): an old race is Roster's. <c>HoursToGo</c> is the trio on now's hours to go, the one Home shows, and <c>HoursToGoSource</c> where those hours come from (the row's sources then name it, not the simulation's); <c>HoursPerDay</c> is null until a week of play.
/// </summary>
public sealed record BoardInput(int Cap, IReadOnlyList<MemberState> Members, string? NowTrio, PaceAt? Pace, DateOnly Today, double? HoursPerDay = null,
    DateOnly? KunarkDay = null, IReadOnlySet<string>? FullBars = null, Func<string, int, double>? Multiplier = null, double? HoursToGo = null, int FullBarLevel = 50, PaceSource? HoursToGoSource = null,
    BoardEdits? Edits = null, bool OnlyRaceNow = false, string? RaceNow = null);

/// <summary>The trio the player put <paramref name="Class"/> on, with the class's level and reincarnation count then: it gives way by levels, never by a clock time (rule 15).</summary>
public sealed record TrioChoice(string Class, string Trio, int Level, int Rank);

/// <summary>
/// What the player chose on Plan → Leveling, kept with the plan (docs/specs/trio-edits-engine.md, decisions 1-3): the trio keys in their order
/// (null: they moved no row) and the trios they put classes on. Choices only: no time, no hours, no name. Treat it as immutable.
/// </summary>
public sealed record BoardEdits
{
    public const int Current = 1;
    public int V { get; init; } = Current;
    public List<string>? Order { get; init; }
    public List<TrioChoice> Trios { get; init; } = [];

    /// <summary>Every field in stored order, as text: a cache key now, a code later.</summary>
    [JsonIgnore]
    public string Key => $"{V}|{string.Join(",", Order ?? [])}|{string.Join(",", Trios.Select(t => $"{t.Class}:{t.Trio}:{t.Level}:{t.Rank}"))}";
}

/// <summary>A class that earned on <c>EarnedOn</c>, so it left the trio the player changed it to, <c>Left</c>.</summary>
public sealed record LeftEdit(string Member, string EarnedOn, string Left);

/// <summary>Change…'s preview: the board with the picked trio, its row, the classes it takes from other rows, the rows that leave, the order's hours before and after, what Save keeps, and whether the changed row itself leaves the order.</summary>
public sealed record ChangePreview(BoardData Board, BoardRow? Row, IReadOnlyList<(string Member, int FromNumber)> Moves, IReadOnlyList<string> Gone,
    double? HoursBefore, double? HoursAfter, BoardEdits? Edits, bool RowLeaves = false);

/// <summary>A class or the race on the board: its code, level, and the trio that levels it with that trio's place in the order (null: none yet, or nothing to level).</summary>
public sealed record BoardTile(string Code, bool IsRace, int Level, bool AtCap, bool FullBar, string? Trio, int? Number, bool Now, bool NoTrio, string? Name = null);

/// <summary>A column of the board: its label, the levels it covers, and its tiles. <c>Slim</c>: empty, so it takes little width.</summary>
public sealed record BoardColumn(string Label, int From, int To, bool AtCap, IReadOnlyList<BoardTile> Tiles, bool Slim);

/// <summary>Who levels from where to where: one stretch of a row.</summary>
public sealed record RowStretch(IReadOnlyList<string> Who, int From, int To);

/// <summary>One trio in the order. <c>Hours</c> null: some level has no hours. <c>Date</c>: the day its classes are back at the cap, counting the rows above it.</summary>
public sealed record BoardRow(int Number, string Trio, IReadOnlyList<RowStretch> Stretches, IReadOnlyList<string> Helpers, int From, int To, double? Hours,
    IReadOnlyList<PaceSource> Sources, DateOnly? Date, bool Now)
{
    /// <summary>The hours ▲ / ▼ add to the order (less when negative); null when even, unknown or there is no move.</summary>
    public double? MoveUp { get; init; }
    public double? MoveDown { get; init; }
}

public enum NextNote { None, RaceFirst, FullBars, NowUnknown, Moved }

/// <summary>The board, one answer: columns, the order, the totals, the Next card's reason.</summary>
public sealed record BoardData(int Cap, IReadOnlyList<BoardColumn> Columns, IReadOnlyList<BoardRow> Rows, int? NowNumber, NextNote Note,
    int ClassesBelow, int ClassesAtCap, bool RaceBelow, int ClassLevels, int RaceLevels, double? Hours,
    IReadOnlyList<PaceSource> Sources, DateOnly? BackAt, bool? BeforeKunark)
{
    /// <summary>The hours this board costs over Pathfinder's (no edits); null when even or unknown.</summary>
    public double? ExtraHours { get; init; }
    /// <summary>No edit of the player's is in force.</summary>
    public bool PathfindersOrder { get; init; }
    /// <summary>The classes play took off the player's changed trios (onto a row the board shows).</summary>
    public IReadOnlyList<LeftEdit> Left { get; init; } = [];
    /// <summary>With <see cref="NextNote.Moved"/>, the race climbing alone first is why it costs more.</summary>
    public bool MovedByRace { get; init; }
    /// <summary>With <see cref="NextNote.Moved"/>, the trio Pathfinder's order of the same trios plays first, and the hours the player's order costs over it.</summary>
    public string? PathfindersFirst { get; init; }
    public double? MovedHours { get; init; }
}

public static class LevelingBoard
{
    private const double Tol = 1e-9;

    /// <summary>The members the board is made from: every class, and of the races only the one on now (an old race is Roster's); none known, none.</summary>
    public static List<MemberState> RaceNowOnly(IEnumerable<MemberState> members, string? raceNow) =>
        members.Where(m => !m.IsRace || (raceNow != null && string.Equals(m.Member, raceNow, StringComparison.OrdinalIgnoreCase))).ToList();

    private sealed record Earner(string Code, bool IsRace, int Level);

    /// <summary>One trio's climb in a given order: its stretches, the hours (null where some level has none), the levels it took, and who earned on it.</summary>
    private sealed record Run(string Key, List<RowStretch> Stretches, List<string> Helpers, int From, double? Hours, int Steps, SortedSet<PaceSource> Sources, bool RaceEarned);

    private sealed record Eval(List<Run> Runs)
    {
        public double? Hours => Runs.Any(r => r.Hours == null) ? null : Runs.Sum(r => r.Hours!.Value);
    }

    /// <summary>A move that costs under 30 s is even (rule 27).</summary>
    private const double Even = 30.0 / 3600;

    /// <summary>
    /// Which trio each class levels on: the player's choice while it holds, else the one it last earned on, else its reincarnation's own. A choice gives way by
    /// level and count (decision 2): another count or a lower level is an earlier climb and does nothing; a higher level last earned elsewhere gave way (<c>Gave</c>).
    /// </summary>
    private static (Dictionary<string, string?> Keys, List<TrioChoice> Holding, List<(string Code, string EarnedOn, string Left)> Gave) TriosOf(BoardInput i, IReadOnlyList<MemberState> known)
    {
        var keys = new Dictionary<string, string?>();
        var holding = new List<TrioChoice>();
        var gave = new List<(string, string, string)>();
        var edits = i.Edits is { } e && e.V <= BoardEdits.Current ? e : null;
        foreach (var m in known.Where(m => !m.IsRace))
        {
            keys[m.Member] = RelevelWords.DefaultTrio(known, m);
            string code = ClassNames.Abbrev(m.Member);
            var c = edits?.Trios.FirstOrDefault(t => t.Class == code);
            if (c == null || m.Rank != c.Rank || m.Level < c.Level || m.Level >= i.Cap) continue;
            if (m.Level > c.Level && m.LastTrio != null && m.LastTrio != c.Trio) { gave.Add((code, m.LastTrio, c.Trio)); continue; }
            keys[m.Member] = c.Trio;
            holding.Add(c);
        }
        return (keys, holding, gave);
    }

    /// <summary>
    /// Plays the trios in this order (rule 30: the lowest-level members earn, together; the race rides every trio it is below the cap on). One level per
    /// member across every row: a class that climbed on a row above starts the next at that level, or helps from the cap. Each level costs the pace at
    /// that level times the trio's XP multiplier there; a level nobody has leveled makes the row's hours unknown; a step whose bar is full is free.
    /// </summary>
    private static Eval Play(BoardInput i, IReadOnlyList<string> order, Dictionary<string, List<MemberState>> groups, Dictionary<string, int> levelOf, string raceCode)
    {
        var level = new Dictionary<string, int>(levelOf);
        var runs = new List<Run>();
        foreach (var key in order)
        {
            var codes = key.Split('/').Concat(groups[key].Select(c => ClassNames.Abbrev(c.Member))).Distinct().Where(level.ContainsKey).ToList();
            var ms = codes.Select(c => new Earner(c, c == raceCode && raceCode != "", level[c])).ToList();
            if (raceCode != "" && !codes.Contains(raceCode) && level.ContainsKey(raceCode)) ms.Add(new Earner(raceCode, true, level[raceCode]));
            var lv = ms.Select(m => m.Level).ToArray();
            var stretches = new List<RowStretch>();
            var sources = new SortedSet<PaceSource>();
            double hours = 0;
            bool unknown = false, raceEarned = false;
            int steps = 0, from = lv.Where(l => l < i.Cap).DefaultIfEmpty(i.Cap).Min();
            while (true)
            {
                int low = int.MaxValue;
                for (int k = 0; k < lv.Length; k++) if (lv[k] < i.Cap && lv[k] < low) low = lv[k];
                if (low == int.MaxValue) break;
                var who = Enumerable.Range(0, lv.Length).Where(k => lv[k] == low).ToList();
                var names = who.OrderBy(k => ms[k].IsRace ? 0 : 1).ThenBy(k => ms[k].Code, StringComparer.Ordinal).Select(k => ms[k].Code).ToList();
                bool free = low == i.FullBarLevel && names.All(n => i.FullBars?.Contains(n) == true);
                if (free) { }
                else if (i.Pace?.Invoke(key, low) is { } p) { hours += p.Hours * (i.Multiplier?.Invoke(key, low) ?? 1); sources.Add(p.Source); }
                else unknown = true;
                if (stretches.Count > 0 && stretches[^1].To == low && stretches[^1].Who.SequenceEqual(names)) stretches[^1] = stretches[^1] with { To = low + 1 };
                else stretches.Add(new RowStretch(names, low, low + 1));
                raceEarned |= who.Any(k => ms[k].IsRace);
                foreach (int k in who) lv[k]++;
                steps++;
            }
            for (int k = 0; k < lv.Length; k++) level[ms[k].Code] = lv[k];
            var climbers = stretches.SelectMany(x => x.Who).ToHashSet();
            var helpers = codes.Where(c => !climbers.Contains(c) && c != raceCode).ToList();
            if (steps > 0) runs.Add(new Run(key, stretches, helpers, from, unknown ? null : hours, steps, sources, raceEarned));
        }
        return new Eval(runs);
    }

    /// <summary>The cost an order is judged by: hours, or levels where some row's hours are unknown (one scale for every order).</summary>
    private static (double Total, double[] Cum) Score(Eval e)
    {
        bool hours = e.Runs.All(r => r.Hours != null);
        double acc = 0;
        var cum = e.Runs.Select(r => acc += hours ? r.Hours!.Value : r.Steps).ToArray();
        return (acc, cum);
    }

    private static bool Better((double Total, double[] Cum) a, (double Total, double[] Cum) b)
    {
        if (Math.Abs(a.Total - b.Total) > Tol) return a.Total < b.Total;
        for (int k = 0; k < Math.Min(a.Cum.Length, b.Cum.Length); k++)
            if (Math.Abs(a.Cum[k] - b.Cum[k]) > Tol) return a.Cum[k] < b.Cum[k];
        return false;
    }

    /// <summary>Pathfinder's order: the fewest hours, the trio back at the cap soonest first among equals (every order tried up to seven trios, then greedy).</summary>
    private static List<string> Best(BoardInput i, List<string> keys, Dictionary<string, List<MemberState>> groups, Dictionary<string, int> levelOf, string raceCode)
    {
        // Change… and the page's answers ask for the same search again and again (the board, its baseline, the preview): the last few are kept.
        var key = (i.Pace, i.Multiplier, i.FullBars, i.FullBarLevel, i.Cap, raceCode,
            string.Join('|', keys.Order(StringComparer.Ordinal).Select(k => k + ":" + string.Join(',', groups[k].Select(c => ClassNames.Abbrev(c.Member) + c.Level).Order(StringComparer.Ordinal)))),
            string.Join(',', levelOf.OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key + x.Value)));
        lock (BestKept)
        {
            var hit = BestKept.FirstOrDefault(x => x.Key.Equals(key));
            if (hit.Order != null) return [.. hit.Order];
        }
        var order = Search(i, keys, groups, levelOf, raceCode);
        lock (BestKept)
        {
            BestKept.Add((key, order));
            if (BestKept.Count > 8) BestKept.RemoveAt(0);
        }
        return [.. order];
    }

    private static readonly List<((object?, object?, object?, int, int, string, string, string) Key, List<string> Order)> BestKept = [];

    private static List<string> Search(BoardInput i, List<string> keys, Dictionary<string, List<MemberState>> groups, Dictionary<string, int> levelOf, string raceCode)
    {
        Eval Ev(IReadOnlyList<string> o) => Play(i, o, groups, levelOf, raceCode);
        keys = keys.Order(StringComparer.Ordinal).ToList();
        // A fuse: seven trios are 5,040 orders, each a whole climb, and eight would be 40,320 for every page answer and Change… preview; past seven, greedy.
        if (keys.Count > 7)
        {
            var left = keys.ToList();
            var chosen = new List<string>();
            while (left.Count > 0)
            {
                var pick = left.OrderBy(k => Score(Ev([.. chosen, k])).Total).ThenBy(k => k, StringComparer.Ordinal).First();
                chosen.Add(pick);
                left.Remove(pick);
            }
            return chosen;
        }
        return Exhaust(i, keys, groups, levelOf, raceCode);
    }

    /// <summary>
    /// Every order of <paramref name="keys"/>, as <see cref="Play"/> would play it but without its stretches: one walk that shares each start between the orders
    /// that begin with it, each level's pace asked once, and a start dropped when its hours already pass the best whole order's. Same answer as scoring every
    /// <see cref="Play"/> with <see cref="Score"/> and <see cref="Better"/>, in a tenth of the time.
    /// </summary>
    private static List<string> Exhaust(BoardInput i, List<string> keys, Dictionary<string, List<MemberState>> groups, Dictionary<string, int> levelOf, string raceCode)
    {
        var codeIx = levelOf.Keys.ToDictionary(c => c, c => 0);
        int n = 0;
        foreach (var c in levelOf.Keys.ToList()) codeIx[c] = n++;
        var codeOf = codeIx.OrderBy(x => x.Value).Select(x => x.Key).ToArray();
        var start = new int[n];
        foreach (var (c, ix) in codeIx) start[ix] = levelOf[c];
        var members = keys.ToDictionary(k => k, k => k.Split('/').Concat(groups[k].Select(c => ClassNames.Abbrev(c.Member))).Distinct().Where(codeIx.ContainsKey).ToList());
        var memberIx = members.ToDictionary(x => x.Key, x => x.Value.Select(c => codeIx[c]).ToArray());
        int raceAt = raceCode != "" && codeIx.TryGetValue(raceCode, out var rx) ? rx : -1;
        // A key's rows ride the race when it is below the cap, even when it isn't one of the trio's classes.
        foreach (var k in keys) if (raceAt >= 0 && !memberIx[k].Contains(raceAt)) memberIx[k] = [.. memberIx[k], raceAt];
        var paced = new Dictionary<(string, int), double>();
        double Hours(string key, int low)
        {
            if (paced.TryGetValue((key, low), out var h)) return h;
            h = i.Pace?.Invoke(key, low) is { } p ? p.Hours * (i.Multiplier?.Invoke(key, low) ?? 1) : double.NaN;
            return paced[(key, low)] = h;
        }
        // One row at these levels: its hours (NaN where unknown), its steps, and the levels after.
        (double Hours, int Steps) Row(string key, int[] lv)
        {
            var ix = memberIx[key];
            double hours = 0;
            int steps = 0;
            while (true)
            {
                int low = int.MaxValue;
                foreach (int k in ix) if (lv[k] < i.Cap && lv[k] < low) low = lv[k];
                if (low == int.MaxValue) break;
                bool free = low == i.FullBarLevel && i.FullBars != null;
                if (free)
                    foreach (int k in ix) if (lv[k] == low && !i.FullBars!.Contains(codeOf[k])) { free = false; break; }
                if (!free) hours += Hours(key, low);
                foreach (int k in ix) if (lv[k] == low) lv[k]++;
                steps++;
            }
            return (hours, steps);
        }
        // A start is dropped for its hours only when no order can turn unknown (a row's hours are unknown where a level has no pace, and which levels a row
        // climbs depends on the order): an unknown order is judged in levels, which hours can't be set against.
        bool allPaced = n == 0 || keys.All(k => Enumerable.Range(start.Min(), Math.Max(0, i.Cap - start.Min())).All(l => !double.IsNaN(Hours(k, l))));
        List<string>? best = null;
        (double Total, double[] Cum) bestScore = default;
        bool bestKnown = false;
        var cur = new List<string>();
        var rowHours = new List<double>();
        var rowSteps = new List<int>();
        void Walk(int[] lv, List<string> left, double total, bool known)
        {
            if (left.Count == 0)
            {
                double acc = 0;
                var cum = new double[rowHours.Count];
                for (int r = 0; r < cum.Length; r++) cum[r] = acc += known ? rowHours[r] : rowSteps[r];
                var sc = (acc, cum);
                if (best == null || Better(sc, bestScore)) { best = [.. cur]; bestScore = sc; bestKnown = known; }
                return;
            }
            for (int k = 0; k < left.Count; k++)
            {
                var next = (int[])lv.Clone();
                var (h, steps) = Row(left[k], next);
                bool nowKnown = known;
                double t = total;
                if (steps > 0)
                {
                    if (double.IsNaN(h)) nowKnown = false; else t += h;
                    cur.Add(left[k]);
                    rowHours.Add(h);
                    rowSteps.Add(steps);
                }
                else cur.Add(left[k]);
                // Hours only add up: a start already dearer than the best whole order (counted in hours too) can't win.
                bool drop = allPaced && best != null && bestKnown && nowKnown && t > bestScore.Total + Tol;
                if (!drop)
                {
                    var rest = left.ToList();
                    rest.RemoveAt(k);
                    Walk(next, rest, t, nowKnown);
                }
                cur.RemoveAt(cur.Count - 1);
                if (steps > 0) { rowHours.RemoveAt(rowHours.Count - 1); rowSteps.RemoveAt(rowSteps.Count - 1); }
            }
        }
        Walk(start, keys, 0, true);
        return best ?? [];
    }

    private static List<(string Label, int From, int To, bool AtCap)> ColumnsOf(int cap)
    {
        var cols = new List<(string, int, int, bool)>();
        for (int low = 1; low < cap; low = low == 1 ? 10 : low + 10)
        {
            int high = Math.Min(low == 1 ? 9 : low + 9, cap - 1);
            cols.Add(($"{low}–{high}", low, high, false));
        }
        cols.Add(($"At {cap}", cap, cap, true));
        return cols;
    }
    /// <summary>Everything an order is played from, the player's choices applied: who is on which trio, the order the rows go in, and the play.</summary>
    private sealed record Laid(List<MemberState> Known, List<MemberState> Classes, MemberState? Race, string RaceCode, Dictionary<string, List<MemberState>> Groups,
        Dictionary<string, int> LevelOf, List<TrioChoice> Holding, List<(string Code, string EarnedOn, string Left)> Gave, string? NowKey,
        List<string> Order, bool PlayerOrder, Eval Play);

    /// <summary>
    /// The player's order when they set one (two or more of its trios level something): its keys as stored, each trio it doesn't name going in one at a
    /// time, in key order, where the order costs least (decision 3). Otherwise Pathfinder's.
    /// </summary>
    private static List<string> OrderOf(BoardInput i, Dictionary<string, List<MemberState>> groups, Dictionary<string, int> levelOf, string raceCode, out bool player)
    {
        var keys = groups.Keys.ToList();
        var stored = i.Edits is { } e && e.V <= BoardEdits.Current && e.Order != null ? e.Order.Where(keys.Contains).Distinct().ToList() : [];
        player = stored.Count >= 2;
        if (!player) return Best(i, keys, groups, levelOf, raceCode);
        foreach (var k in keys.Except(stored).Order(StringComparer.Ordinal).ToList())
        {
            List<string>? best = null;
            (double Total, double[] Cum) bestScore = default;
            for (int p = 0; p <= stored.Count; p++)
            {
                var cand = stored.ToList();
                cand.Insert(p, k);
                var sc = Score(Play(i, cand, groups, levelOf, raceCode));
                if (best == null || Better(sc, bestScore)) { best = cand; bestScore = sc; }
            }
            stored = best!;
        }
        return stored;
    }

    private static Laid Plan(BoardInput i)
    {
        var known = (i.OnlyRaceNow ? RaceNowOnly(i.Members, i.RaceNow) : i.Members).Where(m => m.Level != null).ToList();
        var classes = known.Where(m => !m.IsRace).ToList();
        var race = known.FirstOrDefault(m => m.IsRace);
        var (keyOf, holding, gave) = TriosOf(i, known);
        string? nowKey = i.NowTrio == null ? null : ClassNames.TrioKey(i.NowTrio);

        var groups = new Dictionary<string, List<MemberState>>();
        foreach (var c in classes.Where(c => c.Level < i.Cap))
            if (keyOf.GetValueOrDefault(c.Member) is { } k) (groups.TryGetValue(k, out var l) ? l : groups[k] = []).Add(c);
        int raceLevel = race?.Level ?? i.Cap;
        string raceCode = race == null ? "" : RelevelWords.RaceCode(race.Member);
        if (race != null && raceLevel < i.Cap && RelevelWords.DefaultTrio(known, race) is { } rk && !groups.ContainsKey(rk)) groups[rk] = [];
        var levelOf = classes.ToDictionary(c => ClassNames.Abbrev(c.Member), c => c.Level!.Value);
        if (race != null) levelOf[raceCode] = raceLevel;

        var order = OrderOf(i, groups, levelOf, raceCode, out bool player);
        return new(known, classes, race, raceCode, groups, levelOf, holding, gave, nowKey, order, player, Play(i, order, groups, levelOf, raceCode));
    }

    /// <summary>For the tests: <see cref="Exhaust"/>'s order for this board beside the one found by playing every order whole (<see cref="Play"/>, <see cref="Score"/>, <see cref="Better"/>).</summary>
    internal static (List<string> Exhaust, List<string> EveryOrder) Searches(BoardInput i)
    {
        var l = Plan(i with { Edits = null });
        var keys = l.Groups.Keys.Order(StringComparer.Ordinal).ToList();
        var every = new List<string>();
        (double Total, double[] Cum) bestScore = default;
        void Permute(List<string> chosen, List<string> left)
        {
            if (left.Count == 0)
            {
                var sc = Score(Play(i, chosen, l.Groups, l.LevelOf, l.RaceCode));
                if (every.Count == 0 || Better(sc, bestScore)) { every = [.. chosen]; bestScore = sc; }
                return;
            }
            foreach (var k in left.ToList())
            {
                var rest = left.ToList();
                rest.Remove(k);
                Permute([.. chosen, k], rest);
            }
        }
        Permute([], keys);
        return (Exhaust(i, keys, l.Groups, l.LevelOf, l.RaceCode), every);
    }

    /// <summary>What is kept: null when there is no order of two or more trios and no choice (rule 23).</summary>
    private static BoardEdits? Made(List<string>? order, List<TrioChoice> trios)
    {
        if (order is { Count: < 2 }) order = null;
        return order == null && trios.Count == 0 ? null : new BoardEdits { Order = order, Trios = trios };
    }

    /// <summary>
    /// The edits after ▲ (<paramref name="up"/>) or ▼ on row <paramref name="number"/>: the order as shown with two rows swapped, and the choices that still hold.
    /// Null when Pathfinder's order is all that's left (rule 23); a move that costs nothing is still the player's. A row with no neighbour keeps nothing new.
    /// </summary>
    public static BoardEdits? Move(BoardInput i, int number, bool up)
    {
        var l = Plan(i);
        var rows = l.Play.Runs.Select(r => r.Key).ToList();
        int a = number - 1, b = up ? a - 1 : a + 1;
        if (a < 0 || a >= rows.Count || b < 0 || b >= rows.Count) return i.Edits;
        List<string>? order = l.Order.ToList();
        int x = order.IndexOf(rows[a]), y = order.IndexOf(rows[b]);
        (order[x], order[y]) = (order[y], order[x]);
        if (order.SequenceEqual(Best(i, l.Groups.Keys.ToList(), l.Groups, l.LevelOf, l.RaceCode))) order = null;
        return Made(order, l.Holding);
    }

    /// <summary>What Save keeps for the row <paramref name="changedKey"/> changed to <paramref name="codes"/> (<paramref name="inRowsOrder"/>: in the rows' order as shown, so Pick prices a candidate without searching every order again): the picked classes on the picked trio, the old choices of the changed row gone, the picked trio in the row's place.</summary>
    private static BoardEdits? Changed(BoardInput i, Laid l, string changedKey, IReadOnlyList<string> codes, bool inRowsOrder = false)
    {
        string pickedKey = ClassNames.TrioKey(codes);
        var trios = l.Holding.Where(c => c.Trio != changedKey && !codes.Contains(c.Class)).ToList();
        foreach (var code in codes)
        {
            var m = l.Classes.First(c => ClassNames.Abbrev(c.Member) == code);
            if (m.Level >= i.Cap || RelevelWords.DefaultTrio(l.Known, m) == pickedKey) continue;
            trios.Add(new TrioChoice(code, pickedKey, m.Level!.Value, m.Rank));
        }
        List<string>? order = null;
        if (l.PlayerOrder || inRowsOrder)
        {
            order = l.Order.ToList();
            if (changedKey != pickedKey)
            {
                if (order.Contains(pickedKey)) order.Remove(changedKey);
                else order[order.IndexOf(changedKey)] = pickedKey;
            }
        }
        return Made(order, trios);
    }

    /// <summary>The picked classes as codes: three different classes, each one the log has seen earn; null otherwise.</summary>
    private static List<string>? Picked(Laid l, IReadOnlyList<string> picked)
    {
        var codes = picked.Select(p => ClassNames.Info(p)?.Abbrev).ToList();
        if (codes.Count != 3 || codes.Any(c => c == null) || codes.Distinct().Count() != 3) return null;
        var known = l.Classes.Select(c => ClassNames.Abbrev(c.Member)).ToHashSet();
        return codes.All(c => known.Contains(c!)) ? codes.Select(c => c!).ToList() : null;
    }

    /// <summary>
    /// The trio Change… opens on for row <paramref name="number"/>: of every three that keep the row's classes below the cap, the one that makes the order
    /// cheapest, when it saves more than even; null when all three are below the cap, the hours aren't known, or none is cheaper.
    /// </summary>
    public static string? Pick(BoardInput i, int number)
    {
        var l = Plan(i);
        if (number < 1 || number > l.Play.Runs.Count) return null;
        string key = l.Play.Runs[number - 1].Key;
        var keep = l.Groups.GetValueOrDefault(key)?.Select(c => ClassNames.Abbrev(c.Member)).Order(StringComparer.Ordinal).ToList() ?? [];
        if (HoursOf(i, l) is not { } now || keep.Count is 0 or >= 3) return null;
        var others = l.Classes.Select(c => ClassNames.Abbrev(c.Member)).Where(c => !keep.Contains(c)).Order(StringComparer.Ordinal).ToList();
        IEnumerable<List<string>> Candidates()
        {
            for (int a = 0; a < others.Count; a++)
                if (keep.Count == 2) yield return [.. keep, others[a]];
                else for (int b = a + 1; b < others.Count; b++) yield return [.. keep, others[a], others[b]];
        }
        string? best = null;
        double bestHours = now - Even;
        foreach (var codes in Candidates())
        {
            string cand = ClassNames.TrioKey(codes);
            if (cand == key) continue;
            if (HoursOf(i, Plan(i with { Edits = Changed(i, l, key, codes, inRowsOrder: true) })) is { } h && h < bestHours - 1e-12) { best = cand; bestHours = h; }
        }
        return best;
    }

    /// <summary>Change… on row <paramref name="number"/> with <paramref name="picked"/> (three class codes): the board after, the row, who moves here from where, the rows that leave and the hours.</summary>
    public static ChangePreview Change(BoardInput i, int number, IReadOnlyList<string> picked)
    {
        var before = Of(i);
        var l = Plan(i);
        if (Picked(l, picked) is not { } codes || number < 1 || number > before.Rows.Count)
            return new(before, null, [], [], before.Hours, before.Hours, i.Edits);
        string pickedKey = ClassNames.TrioKey(codes);
        var edits = Changed(i, l, before.Rows[number - 1].Trio, codes);
        var after = Of(i with { Edits = edits });
        var tiles = before.Columns.SelectMany(c => c.Tiles).Where(t => !t.IsRace).ToDictionary(t => t.Code);
        var moves = codes.Where(c => tiles.GetValueOrDefault(c) is { Number: { } n } && n != number).Select(c => (c, tiles[c].Number!.Value)).ToList();
        var gone = before.Rows.Select(r => r.Trio).Where(k => after.Rows.All(r => r.Trio != k)).ToList();
        // Whether the changed row itself leaves the order: the page says so only then (the classes the pick leaves out may keep it).
        return new(after, after.Rows.FirstOrDefault(r => r.Trio == pickedKey), moves, gone, before.Hours, after.Hours, edits, gone.Contains(before.Rows[number - 1].Trio));
    }

    /// <summary>The hours of these runs as the board shows them (the trio on now's are Home's); null when any row's are unknown.</summary>
    private static double? HoursOf(BoardInput i, Laid l, Eval play)
    {
        double sum = 0;
        foreach (var r in play.Runs)
        {
            var h = r.Key == l.NowKey && i.HoursToGo != null ? i.HoursToGo : r.Hours;
            if (h == null) return null;
            sum += h.Value;
        }
        return sum;
    }

    private static double? HoursOf(BoardInput i, Laid l) => HoursOf(i, l, l.Play);

    public static BoardData Of(BoardInput i) => Build(i, true);

    /// <summary><paramref name="full"/>: with what only the page reads (▲ ▼ prices, the total's price, the Moved note); Pick's and the baseline's boards skip it.</summary>
    private static BoardData Build(BoardInput i, bool full)
    {
        int cap = i.Cap;
        var l = Plan(i);
        var (classes, race, raceCode, play, nowKey) = (l.Classes, l.Race, l.RaceCode, l.Play, l.NowKey);
        int raceLevel = race?.Level ?? cap;

        // One answer per number (rule 14): the trio on now's hours are the ones Home shows.
        double? cum = 0;
        var rows = new List<BoardRow>();
        for (int n = 0; n < play.Runs.Count; n++)
        {
            var run = play.Runs[n];
            var h = run.Key == nowKey && i.HoursToGo != null ? i.HoursToGo : run.Hours;
            cum += h;
            DateOnly? date = cum != null && i.HoursPerDay is > 0 ? i.Today.AddDays((int)Math.Round(cum.Value / i.HoursPerDay.Value)) : null;
            var src = run.Key == nowKey && i.HoursToGo != null && i.HoursToGoSource is { } hs ? [hs] : run.Sources.ToList();
            rows.Add(new BoardRow(n + 1, run.Key, run.Stretches, run.Helpers, run.From, cap, h, src, date, run.Key == nowKey));
        }
        double? hours = rows.Any(r => r.Hours == null) ? null : rows.Sum(r => r.Hours!.Value);

        // What ▲ and ▼ cost: the order with the two rows swapped, less this one.
        if (full && hours != null)
            for (int n = 0; n < rows.Count; n++)
            {
                double? Swap(int other)
                {
                    var o = l.Order.ToList();
                    int x = o.IndexOf(rows[n].Trio), y = o.IndexOf(rows[other].Trio);
                    (o[x], o[y]) = (o[y], o[x]);
                    return HoursOf(i, l, Play(i, o, l.Groups, l.LevelOf, raceCode)) is { } sw && Math.Abs(sw - hours.Value) >= Even ? sw - hours.Value : null;
                }
                rows[n] = rows[n] with { MoveUp = n > 0 ? Swap(n - 1) : null, MoveDown = n < rows.Count - 1 ? Swap(n + 1) : null };
            }

        // A tile's trio is the first row its member earns on.
        (string Key, int Number)? RowOf(string code)
        {
            for (int n = 0; n < play.Runs.Count; n++) if (play.Runs[n].Stretches.Any(x => x.Who.Contains(code))) return (rows[n].Trio, n + 1);
            return null;
        }
        var tiles = new List<BoardTile>();
        foreach (var c in classes)
        {
            bool atCap = c.Level >= cap;
            string code = ClassNames.Abbrev(c.Member);
            var row = atCap ? null : RowOf(code);
            tiles.Add(new BoardTile(code, false, c.Level!.Value, atCap, i.FullBars?.Contains(code) == true, row?.Key, row?.Number, row?.Key == nowKey && row != null, !atCap && row == null));
        }
        if (race != null)
        {
            bool atCap = raceLevel >= cap;
            var row = atCap ? null : RowOf(raceCode);
            tiles.Add(new BoardTile(raceCode, true, raceLevel, atCap, i.FullBars?.Contains(raceCode) == true, row?.Key, row?.Number, row?.Key == nowKey && row != null, !atCap && row == null, race.Member));
        }
        var columns = ColumnsOf(cap).Select(c =>
        {
            var ts = tiles.Where(t => c.AtCap ? t.Level >= cap : t.Level >= c.From && t.Level <= c.To)
                .OrderBy(t => t.Number ?? int.MaxValue).ThenBy(t => t.IsRace ? 0 : 1).ThenBy(t => t.Level).ThenBy(t => t.Code, StringComparer.Ordinal).ToList();
            return new BoardColumn(c.Label, c.From, c.To, c.AtCap, ts, ts.Count == 0);
        }).ToList();

        var below = classes.Where(c => c.Level < cap).ToList();
        int classLevels = below.Sum(c => cap - c.Level!.Value), raceLevels = race != null && raceLevel < cap ? cap - raceLevel : 0;
        var sources = rows.SelectMany(x => x.Sources).Distinct().Order().ToList();
        var backAt = rows.Count > 0 ? rows[^1].Date : null;

        // The classes play took off a trio the player changed them to, when the board has them on another row.
        var left = l.Gave.Where(g => RowOf(g.Code) is { } r && r.Key != g.Left)
            .Select(g => new LeftEdit(g.Code, g.EarnedOn, g.Left)).OrderBy(x => x.Member, StringComparer.Ordinal).ThenBy(x => x.Left, StringComparer.Ordinal).ToList();

        // The player's first row, when it isn't Pathfinder's and costs more (decision 5: against Pathfinder's order of the same trios).
        bool moved = false, byRace = false;
        string? pfFirst = null;
        double? movedHours = null;
        if (full && l.PlayerOrder && play.Runs.Count > 1)
        {
            var best = Play(i, Best(i, l.Groups.Keys.ToList(), l.Groups, l.LevelOf, raceCode), l.Groups, l.LevelOf, raceCode);
            var bh = HoursOf(i, l, best);
            moved = best.Runs.Count > 0 && best.Runs[0].Key != play.Runs[0].Key && hours != null && bh != null && hours.Value - bh.Value >= Even;
            if (moved) { pfFirst = best.Runs[0].Key; movedHours = hours!.Value - bh!.Value; }
            byRace = moved && raceCode != "" && play.Runs[0].Stretches[0].Who.SequenceEqual([raceCode]);
        }

        var note = NextNote.None;
        if (rows.Count > 0)
        {
            var first = play.Runs[0];
            var firstWho = first.Stretches.SelectMany(x => x.Who).ToHashSet();
            if (moved) note = NextNote.Moved;
            else if (nowKey == null) note = NextNote.NowUnknown;
            else if (firstWho.Any(w => i.FullBars?.Contains(w) == true)) note = NextNote.FullBars;
            else if (rows.Count > 1 && race != null && first.RaceEarned && below.All(c => race.Level <= c.Level)) note = NextNote.RaceFirst;
        }

        double? extra = null;
        if (full && i.Edits != null && hours != null && Build(i with { Edits = null }, false).Hours is { } pf && Math.Abs(hours.Value - pf) >= Even) extra = hours.Value - pf;

        return new BoardData(cap, columns, rows, rows.FirstOrDefault(x => x.Now)?.Number, note, below.Count, classes.Count - below.Count, race != null && raceLevel < cap,
            classLevels, raceLevels, hours, sources, backAt, i.KunarkDay is { } kd && backAt is { } b ? b < kd : null)
        {
            ExtraHours = extra,
            PathfindersOrder = !l.PlayerOrder && l.Holding.Count == 0 && left.Count == 0,
            Left = left,
            MovedByRace = byRace,
            PathfindersFirst = pfFirst,
            MovedHours = movedHours,
        };
    }
}
