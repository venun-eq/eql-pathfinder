using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// One range of the table under History's race: levels <see cref="From"/> to <see cref="To"/> at <see cref="Way"/> (the difficulty the raced relevel played them at),
/// its hours there, the typical's and the best's (null where under 3 relevels played a level in it, or the best never played it), and the relevels at its thinnest level.
/// </summary>
public sealed record LevelRaceRow(int From, int To, string Way, double? You, double? Typical, double? Best, int? TypicalFrom);

/// <summary>
/// The best played this way: one real relevel that played every level from the raced one's first to where it is now, at the same difficulties, never pieced together.
/// <see cref="Curve"/> is timed from its own <see cref="From"/> and re-figured to the raced relevel's XP, and goes on to <see cref="To"/>;
/// <see cref="HoursAtNow"/> is its hours at the level the raced relevel has reached, <see cref="HoursAsPlayed"/> the same as it played them, at its own <see cref="Rank"/>.
/// <see cref="Ways"/> is how it went over those levels (<see cref="RelevelStretches"/>); <see cref="Climbers"/> the classes that climbed when not all three did ("DRU" for a DRU 1→10).
/// </summary>
public sealed record LevelRaceBest(string Trio, string? Race, int From, int To, string? Ways, double HoursAsPlayed, int Rank, IReadOnlyList<CurvePoint> Curve, double? HoursAtNow, string? Climbers = null);

/// <summary>
/// A relevel raced by its levels (docs/specs/relevel-race-by-levels.md): from the level it started at, against the typical (the middle of your other relevels at each
/// level, at the difficulty this one played it, re-figured to this one's XP: <see cref="Typical"/> with its middle half <see cref="Lo"/> to <see cref="Hi"/>, as far as
/// <see cref="TypicalTo"/>) and your <see cref="Best"/>. <see cref="Level"/> is the whole level it has reached; <see cref="To"/> where the chart ends (the level it stopped at,
/// or the cap while it goes on). <see cref="Others"/> counts the relevels that played any of its levels this way, <see cref="TypicalFrom"/> the fewest at a level of the typical line.
/// <see cref="TypicalHours"/> is the typical's total to <see cref="End"/> (null unless the typical reaches it; the typical line itself may run on to <see cref="To"/>); <see cref="Gap"/> hours ahead of the best at <see cref="Level"/> (negative: behind).
/// <see cref="Rows"/> is empty when there is one range. <see cref="Climbers"/> names the classes that climbed when not all three did ("WAR" for a WAR 1→10), else null. <see cref="Way"/> is the difficulty it played (one range), <see cref="ThinWay"/> the one at the level the typical stops.
/// </summary>
public sealed record LevelRace(string Trio, string? Race, int From, double Level, int To, bool Done, double Xp, bool Refigured, IReadOnlyList<CurvePoint> You,
    IReadOnlyList<CurvePoint> Typical, IReadOnlyList<CurvePoint> Lo, IReadOnlyList<CurvePoint> Hi, int? TypicalTo, int Others, int? TypicalFrom,
    double Hours, double? TypicalHours, double? BestHours, LevelRaceBest? Best, IReadOnlyList<LevelRaceRow> Rows, double? Gap, string? Climbers, string Way, string ThinWay)
{
    /// <summary>The whole level the totals end at: where it is now (<see cref="Hours"/>, <see cref="TypicalHours"/> and <see cref="BestHours"/> are all from <see cref="From"/> to here); where it stopped when done.</summary>
    public int End => (int)Math.Floor(Level + 1e-9);

    /// <summary>"ahead", "behind" or "even" (<see cref="Rates.Way"/>) for <see cref="Gap"/>.</summary>
    public string? GapWay => Rates.Way(Gap * 60);

    /// <summary>The relevel's ahead or behind your usual, the one History's row and Home's verdict say (design rule 33): <see cref="Verdict"/>'s word and minutes (negative: behind); null where nothing has a usual yet. <see cref="Gap"/> is the chart's own line to your best, said as the best.</summary>
    public string? UsualWay => Verdict?.Way;

    /// <summary>Minutes ahead of your usual (negative: behind); see <see cref="UsualWay"/>.</summary>
    public double? UsualAheadMinutes => Verdict?.AheadMinutes;

    /// <summary>What the page says of the usual's rules, from their one owner: the relevels it takes the middle of, the fewest that make one, and the patch's date ("11-10").</summary>
    public int UsualWindow => LevelRaces.Window;
    public int UsualMin => LevelRaces.MinRelevels;
    public string PatchWords => RouteAnalysis.FarmPatch.ToString("MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>The stretches it played at their exact difficulties and levels, as <see cref="RelevelStretches"/> folds them ("D4 1–25", "D0 25–30 grouped"): the sub-line's words.</summary>
    public IReadOnlyList<string> StretchWords { get; init; } = [];

    /// <summary>Your usual at each level from <see cref="From"/> to <see cref="To"/> (kind, count, minutes), and where it breaks over the levels played.</summary>
    public IReadOnlyList<UsualLevel> Usual { get; init; } = [];
    public IReadOnlyList<UsualBreak> Breaks { get; init; } = [];
    /// <summary>The verdict over the levels played that have a usual; null with none. <see cref="UsualMissing"/> says why there is no usual at any level played.</summary>
    public UsualVerdict? Verdict { get; init; }
    public UsualMissing? UsualMissing { get; init; }
    public LevelReasons? Reasons { get; init; }

    /// <summary>The breaks the page draws as brackets: none when no level played has a usual and the sentence under the chart says why (few, new, prepatch), all of them otherwise ("kind" included).</summary>
    public IReadOnlyList<UsualBreak> ChartBreaks => UsualMissing is { Kind: "few" or "new" or "prepatch" } ? [] : Breaks;

    /// <summary>
    /// The usual's line in pieces of whole levels: each level from <see cref="From"/> to <see cref="TypicalTo"/> except those in a break, neighbours joined; the levels at or past
    /// <see cref="End"/> are their own faint pieces, the line on to the cap. The page cuts <see cref="Typical"/> at each piece's levels.
    /// </summary>
    public IReadOnlyList<UsualPiece> UsualPieces
    {
        get
        {
            var pieces = new List<UsualPiece>();
            for (int l = From; l < (TypicalTo ?? From); l++)
            {
                if (Breaks.Any(b => l >= b.From && l < b.To)) continue;
                bool faint = l >= End;
                if (pieces.Count > 0 && pieces[^1] is { } p && p.To == l && p.Faint == faint) pieces[^1] = p with { To = l + 1 };
                else pieces.Add(new UsualPiece(l, l + 1, faint));
            }
            return pieces;
        }
    }

    /// <summary>Where each kind's stretch of the usual starts on the levels played: its words at the first level, and again after a break or a change ("D3: your D4 relevels" when D3 borrowed D4's).</summary>
    public IReadOnlyList<UsualKindMark> KindMarks
    {
        get
        {
            var marks = new List<UsualKindMark>();
            string? prev = null;
            for (int l = From; l < End; l++)
            {
                if (Usual.FirstOrDefault(u => u.Level == l) is not { Minutes: not null } u) { prev = null; continue; }
                var text = u.Borrowed != null ? $"{u.Kind}: your {u.Borrowed} relevels" : u.Kind;
                if (text != prev && Typical.FirstOrDefault(q => q.Level == l) is { } pt) marks.Add(new UsualKindMark(l, pt.Hours, text));
                prev = text;
            }
            return marks;
        }
    }

    /// <summary>The usual's total over the levels played, History's Typical total and sub-line: the verdict's hours, only when it left none out (the line across a break is the relevel's own distance, not a usual).</summary>
    public double? UsualTotal => Verdict is { NotCounted.Count: 0 } v ? v.UsualHours : null;
}

/// <summary>Between relevels: the typical relevel from level 1 to the cap, the way the route goes. <see cref="Hours"/> is null when a level has under 3 relevels (<see cref="ThinFrom"/> is the first).</summary>
public sealed record BetweenTypical(double? Hours, int Relevels, int? ThinFrom, BetweenBest? Best = null);

/// <summary>Between relevels, the one to beat: a real relevel that played 1 to the cap the way the route goes, <see cref="Hours"/> re-figured to the next run's XP, <see cref="HoursAsPlayed"/> as it played them.</summary>
public sealed record BetweenBest(string Trio, string? Race, double Hours, double HoursAsPlayed)
{
    /// <summary>True when its hours at the next run's XP differ from the hours as played.</summary>
    public bool Refigured => Math.Abs(Hours - HoursAsPlayed) > 0.001;
}

/// <summary>
/// Every relevel counts for the levels it covered (the user, 12-01: "a partial relevel counts for the levels it covers"). A level step L is L to L+1; a relevel covers it
/// when its curve spans it, and plays it the way <see cref="RelevelStretches"/>' first step says (D0 to D2 are one). One pure function over <see cref="TrioRelevels"/>' answer,
/// nothing stored (docs/engineering.md rule 15).
/// </summary>
public static partial class LevelRaces
{
    /// <summary>Relevels needed at a level before a typical is said (Ask's "under 3 visits").</summary>
    public const int MinRelevels = 3;

    /// <summary>The usual is the middle of the last this many relevels, per level, since <see cref="RouteAnalysis.FarmPatch"/>.</summary>
    public const int Window = 10;

    /// <summary>Whether a D3 level with under <see cref="MinRelevels"/> D3 relevels takes the D4 typical, labelled (docs/specs/typical-like-for-like.md, "D3 against D4, measured"). Off: D3 stands alone.</summary>
    public const bool D3BorrowsD4 = false;

    private sealed class Info(TrioRelevel r)
    {
        public TrioRelevel R { get; } = r;
        public int From => R.From;
        /// <summary>The whole level its curve reaches.</summary>
        public int Last = r.Curve.Count > 0 ? (int)Math.Floor(r.Curve[^1].Level + 1e-9) : r.From;
        public (int Lo, int Hi, int Group)?[] Ways = [];
        public DateTime Start => R.Start;
        /// <summary>Per level from <see cref="From"/>: the kills and active minutes its legs spread over it (as <see cref="RelevelStretches"/> spreads their levels), and whether most of its XP came grouped.</summary>
        public double[] Kills = [], Minutes = [];
        public bool[] GroupedLevel = [];
        public bool GroupedAt(int level) => level - From is >= 0 and var i && i < GroupedLevel.Length && GroupedLevel[i];
        public bool Covers(int level) => R.Curve.Count > 1 && level >= From && level < Last;
        public int? GroupAt(int level) => level - From is >= 0 and var i && i < Ways.Length ? Ways[i]?.Group : null;
        public double Step(int level) => JourneyRace.HoursAt(R.Curve, level + 1)!.Value - JourneyRace.HoursAt(R.Curve, level)!.Value;
    }

    private static Info Make(TrioRelevel r)
    {
        var i = new Info(r);
        i.Ways = RelevelStretches.WaysByLevel(r.Legs, i.From, i.Last);
        int n = Math.Max(0, i.Last - i.From);
        i.Kills = new double[n];
        i.Minutes = new double[n];
        var xp = new double[n];
        var grouped = new double[n];
        foreach (var leg in r.Legs)
        {
            if (leg.LevelFrom is not { } a) continue;
            double b = leg.LevelTo is { } t && t > a ? t : a + 1;
            for (int level = Math.Max(a, i.From); level < Math.Min((int)Math.Ceiling(b), i.Last); level++)
            {
                double share = (Math.Min(level + 1, b) - Math.Max(level, a)) / (b - a);
                if (share <= 0) continue;
                int k = level - i.From;
                i.Kills[k] += leg.Kills * share;
                i.Minutes[k] += leg.ActiveMinutes * share;
                xp[k] += leg.Levels * share;
                if (leg.Grouped) grouped[k] += leg.Levels * share;
            }
        }
        i.GroupedLevel = Enumerable.Range(0, n).Select(k => xp[k] > 0 && grouped[k] * 2 >= xp[k]).ToArray();
        return i;
    }

    /// <summary>
    /// Home's race: the open relevel's, only when the journey Home draws (one trio since a reincarnation, across swaps) started at the same level, so the chart, the axis and the hours
    /// say the same span; otherwise null and Home stays as it was.
    /// </summary>
    public static LevelRace? HomeRace(LevelRace? race, Journey? journey) =>
        race is { Done: false } && journey != null && ClassNames.TrioKey(race.Trio) == journey.TrioKey && journey.LevelFrom == race.From ? race : null;

    /// <summary>The relevel <paramref name="index"/> raced; null when it has not climbed a whole level (nothing to race yet).</summary>
    public static LevelRace? Of(IReadOnlyList<TrioRelevel> relevels, int index, int cap, bool d3BorrowsD4 = D3BorrowsD4)
    {
        if (index < 0 || index >= relevels.Count) return null;
        var me = Make(relevels[index]);
        int from = me.From, now = me.Last;
        if (now <= from) return null;
        bool done = me.R.Ended != RelevelEnd.Open;
        int to = done ? now : Math.Max(now, cap);
        var others = relevels.Select((r, i) => (r, i)).Where(x => x.i != index).Select(x => Make(x.r)).ToList();
        // Your usual: the last Window of the relevels since the patch that started before this one, per level, the same way (kind, solo or grouped), 3 needed.
        // A relevel from before the patch is raced inside its own era (the relevels before it): History keeps every relevel, and each says what it said then.
        var patch = RouteAnalysis.FarmPatch;
        var floor = me.Start >= patch ? patch : DateTime.MinValue;
        var pool = others.Where(o => o.Start >= floor && o.Start < me.Start).OrderByDescending(o => o.Start).ToList();
        // The way it played each level it has; the levels it has not reached yet are played the way it played the last one.
        int? MyGroup(int level) => me.GroupAt(Math.Min(level, now - 1));
        bool MyGrouped(int level) => me.GroupedAt(Math.Min(level, now - 1));

        double Scale(Info o, int level) => me.R.XpAt(level) / o.R.XpAt(level);
        bool refigured = false;
        var typical = new List<CurvePoint> { new(0, from) };
        var lo = new List<CurvePoint> { new(0, from) };
        var hi = new List<CurvePoint> { new(0, from) };
        var counts = new int[to - from];
        var mid = new double?[to - from];
        var members = new List<Info>?[to - from];
        var usual = new List<UsualLevel>();
        var pending = new List<int>();   // played levels with no usual: the line carries on at the same distance once a later level has one
        double ct = 0, cl = 0, ch = 0;
        int? typicalTo = null;
        bool ended = false;
        for (int level = from; level < to; level++)
        {
            var g = MyGroup(level);
            var grp = MyGrouped(level);
            var (items, borrowed) = UsualAt(pool, g, grp, level, Scale, d3BorrowsD4);
            var hs = items.Select(x => x.H).Order().ToList();
            counts[level - from] = hs.Count;
            bool has = hs.Count >= MinRelevels;
            usual.Add(new UsualLevel(level, KindWords(g), grp, hs.Count, has ? Math.Round(Quantile(hs, 0.5) * 60, 6) : null, borrowed));
            if (!has) { if (level < now) pending.Add(level); else ended = true; continue; }
            if (ended) continue;
            foreach (int p in pending)
            {
                double step = me.Step(p);
                typical.Add(new(Math.Round(ct += step, 6), p + 1));
                lo.Add(new(Math.Round(cl += step, 6), p + 1));
                hi.Add(new(Math.Round(ch += step, 6), p + 1));
            }
            pending.Clear();
            members[level - from] = items.Select(x => x.O).ToList();
            mid[level - from] = Quantile(hs, 0.5);
            ct += mid[level - from]!.Value;
            cl += Quantile(hs, 0.25);
            ch += Quantile(hs, 0.75);
            typical.Add(new(Math.Round(ct, 6), level + 1));
            lo.Add(new(Math.Round(cl, 6), level + 1));
            hi.Add(new(Math.Round(ch, 6), level + 1));
            typicalTo = level + 1;
            if (hs.Any(h => h > 0) && items.Any(x => Math.Abs(Scale(x.O, level) - 1) > 1e-9)) refigured = true;
        }
        if (typicalTo == null) { typical = []; lo = []; hi = []; }
        // Played levels with no usual: its breaks, the verdict over the rest, and why when there is none at all.
        var breaks = new List<UsualBreak>();
        var notCounted = new List<LevelSpan>();
        double aheadMinutes = 0, youCounted = 0, usualCounted = 0;
        int? lastCounted = null;
        for (int level = from; level < now; level++)
        {
            if (mid[level - from] is { } m) { aheadMinutes += (m - me.Step(level)) * 60; youCounted += me.Step(level); usualCounted += m; lastCounted = level; continue; }
            var why = BreakWhy(usual[level - from]);
            if (breaks.Count > 0 && breaks[^1].To == level && breaks[^1].Why == why) breaks[^1] = breaks[^1] with { To = level + 1 };
            else breaks.Add(new UsualBreak(level, level + 1, why));
            if (notCounted.Count > 0 && notCounted[^1].To == level) notCounted[^1] = notCounted[^1] with { To = level + 1 };
            else notCounted.Add(new LevelSpan(level, level + 1));
        }
        var verdict = lastCounted is { } lc ? new UsualVerdict(Rates.Way(aheadMinutes)!, aheadMinutes, lc + 1, notCounted, Math.Round(youCounted, 6), Math.Round(usualCounted, 6)) : null;
        var missing = lastCounted == null ? Missing(others, me, from, now, patch) : null;

        // The best: one real relevel that played every level it has the same way; its steps re-figured to this one's XP.
        Info? bestOf = null;
        double bestNow = double.MaxValue;
        foreach (var o in others)
        {
            if (o.Last < now || o.From > from) continue;
            bool same = true;
            double h = 0;
            for (int level = from; level < now && same; level++)
            {
                same = o.Covers(level) && o.GroupAt(level) == MyGroup(level);
                if (same) h += Hours(o, level) * Scale(o, level);
            }
            if (same && h < bestNow) { bestNow = h; bestOf = o; }
        }
        LevelRaceBest? best = null;
        double? bestHours = null;
        double[]? bestSteps = null;
        if (bestOf != null)
        {
            int end = Math.Min(bestOf.Last, to);
            bestSteps = Enumerable.Range(from, end - from).Select(level => Hours(bestOf, level) * Scale(bestOf, level)).ToArray();
            var curve = new List<CurvePoint> { new(0, from) };
            double c = 0;
            for (int level = from; level < end; level++) curve.Add(new(Math.Round(c += bestSteps[level - from], 6), level + 1));
            double asPlayed = Enumerable.Range(from, now - from).Sum(level => Hours(bestOf, level));
            bestHours = Math.Round(bestNow, 6);
            best = new LevelRaceBest(bestOf.R.Trio, bestOf.R.Race, from, end, RelevelStretches.Of(bestOf.R.Legs, from, end), asPlayed, bestOf.R.Rank, curve, bestHours, ClimbersOf(bestOf.R));
            refigured |= Enumerable.Range(from, now - from).Any(level => Math.Abs(Scale(bestOf, level) - 1) > 1e-9);
        }

        double yours = JourneyRace.HoursAt(me.R.Curve, now) ?? me.R.Curve[^1].Hours;
        var rows = Rows(me, from, now, counts, mid, bestSteps, yoursAt: l => JourneyRace.HoursAt(me.R.Curve, l));
        double? typicalHours = typicalTo >= now ? typical.First(p => p.Level == now).Hours : null;   // to where this one is: the same span as its own hours
        var thinnest = typicalTo is { } tt ? Enumerable.Range(from, tt - from).Where(level => mid[level - from] != null).Min(level => counts[level - from]) : (int?)null;
        return new LevelRace(me.R.Trio, me.R.Race, from, me.R.Curve[^1].Level, to, done, me.R.XpAt(from), refigured,
            me.R.Curve, typical, lo, hi, typicalTo, others.Count(o => Enumerable.Range(from, now - from).Any(level => o.Covers(level) && o.GroupAt(level) == MyGroup(level))), thinnest,
            Math.Round(yours, 6), typicalHours, bestHours, best, rows, bestHours != null ? bestHours - yours : null, ClimbersOf(me.R), WayWords(me, from, now), WayWords(me, Math.Min(typicalTo ?? from, now - 1), Math.Min(typicalTo ?? from, now - 1) + 1))
        {
            Usual = usual,
            Breaks = breaks,
            Verdict = verdict,
            StretchWords = StretchWordsOf(me, from, now),
            UsualMissing = missing,
            Reasons = ReasonsOf(me, pool, from, now, Scale, members),
        };
    }

    /// <summary>The words of <see cref="RelevelStretches.Of"/>, each stretch that was played grouped in most of its levels saying so.</summary>
    private static List<string> StretchWordsOf(Info me, int from, int now) =>
        (RelevelStretches.Of(me.R.Legs, from, now)?.Split(" · ") ?? []).Select(w =>
        {
            var m = System.Text.RegularExpressions.Regex.Match(w, @"^(.*) (\d+)–(\d+)$");
            return m.Success && Enumerable.Range(int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value) - int.Parse(m.Groups[2].Value)).Count(me.GroupedAt) * 2 >= int.Parse(m.Groups[3].Value) - int.Parse(m.Groups[2].Value) ? w + " grouped" : w;
        }).ToList();

    /// <summary>The classes that earned XP in it, joined by "+", when fewer than three did; null when the whole trio climbed.</summary>
    private static string? ClimbersOf(TrioRelevel r)
    {
        var classes = r.Climbers.Where(c => !c.IsRace).Select(c => c.Member).ToList();
        return classes.Count is > 0 and < 3 ? string.Join("+", classes) : null;
    }

    /// <summary>The ranges of the table: the split levels inside the span, split again where the difficulty it played changes; none when there is one.</summary>
    private static List<LevelRaceRow> Rows(Info me, int from, int now, int[] counts, double?[] mid, double[]? bestSteps, Func<double, double?> yoursAt)
    {
        var cuts = new List<int> { from };
        for (int level = from + 1; level < now; level++)
            if (JourneyRace.Splits.Contains(level) || me.GroupAt(level) != me.GroupAt(level - 1)) cuts.Add(level);
        cuts.Add(now);
        if (cuts.Count <= 2) return [];
        var rows = new List<LevelRaceRow>();
        for (int k = 1; k < cuts.Count; k++)
        {
            int a = cuts[k - 1], b = cuts[k];
            var steps = Enumerable.Range(a, b - a).ToList();
            bool all = steps.All(l => mid[l - from] != null);
            int min = steps.Min(l => counts[l - from]);
            bool bestAll = bestSteps != null && b - from <= bestSteps.Length;
            rows.Add(new LevelRaceRow(a, b, WayWords(me, a, b), yoursAt(b) - yoursAt(a), all ? steps.Sum(l => mid[l - from]!.Value) : null,
                bestAll ? steps.Sum(l => bestSteps![l - from]) : null, min));
        }
        return rows;
    }

    /// <summary>The difficulty a range was played at: "D4", "D1–D2" when it changes inside one group, "open world" or "instance".</summary>
    private static string WayWords(Info me, int a, int b)
    {
        var ws = Enumerable.Range(a, b - a).Select(l => l - me.From < me.Ways.Length ? me.Ways[l - me.From] : null).Where(w => w != null).Select(w => w!.Value).ToList();
        if (ws.Count == 0) return "";
        int lo = ws.Min(w => w.Lo), hi = ws.Max(w => w.Hi);
        return lo == -1 ? "open world" : lo == -2 ? "instance" : lo == hi ? $"D{lo}" : $"D{lo}–D{hi}";
    }

    /// <summary>
    /// Between relevels: the typical relevel from level 1 to the cap, adding the middle of the relevels that covered each level the way <paramref name="way"/> says the route plays it
    /// (null: any way), each re-figured by <paramref name="xpAt"/>. <see cref="BetweenTypical.Relevels"/> counts those that covered any of it.
    /// </summary>
    public static BetweenTypical Between(IReadOnlyList<TrioRelevel> relevels, int cap, Func<int, double> xpAt, Func<int, int?> way)
    {
        var all = relevels.Select(Make).ToList();
        var pool = all.Where(o => o.Start >= RouteAnalysis.FarmPatch).OrderByDescending(o => o.Start).ToList();
        double sum = 0;
        int? thin = null;
        var used = new HashSet<Info>();
        var paths = new List<Info>(all.Where(o => o.From <= 1 && o.Last >= cap));
        for (int level = 1; level < cap; level++)
        {
            int? g = way(level) is { } d ? (d is >= 0 and <= 2 ? 0 : d) : null;
            // The route plays solo: your usual is the last Window of your solo relevels there since the patch.
            var at = pool.Where(o => o.Covers(level) && (g == null || (o.GroupAt(level) == g && !o.GroupedAt(level)))).Take(Window).ToList();
            foreach (var o in at) used.Add(o);
            paths.RemoveAll(o => g != null && o.GroupAt(level) != g);
            if (at.Count < MinRelevels) { thin ??= level; continue; }
            sum += Quantile(at.Select(o => Hours(o, level) * xpAt(level) / o.R.XpAt(level)).Order().ToList(), 0.5);
        }
        var best = paths.Select(o => (o, h: Enumerable.Range(1, cap - 1).Sum(level => Hours(o, level) * xpAt(level) / o.R.XpAt(level)))).OrderBy(x => x.h).Cast<(Info o, double h)?>().FirstOrDefault();
        return new BetweenTypical(thin == null ? Math.Round(sum, 6) : null, used.Count, thin,
            best is { } b ? new BetweenBest(b.o.R.Trio, b.o.R.Race, Math.Round(b.h, 6), Math.Round(Enumerable.Range(1, cap - 1).Sum(level => Hours(b.o, level)), 6)) : null);
    }

    private static double Hours(Info o, int level) => o.Step(level);

    /// <summary>
    /// The relevels that make your usual at <paramref name="level"/>: from <paramref name="pool"/> (newest first, since the patch, started before the raced one), the last <see cref="Window"/> that
    /// played it in kind <paramref name="g"/> (D0–D2 are 0) and solo or <paramref name="grouped"/>, each's hours re-figured by <paramref name="scale"/>. A D3 level with under 3 takes D4's when <paramref name="borrow"/> says so, and is labelled "D4".
    /// </summary>
    private static (List<(Info O, double H)> Items, string? Borrowed) UsualAt(List<Info> pool, int? g, bool grouped, int level, Func<Info, int, double> scale, bool borrow)
    {
        if (g is not { } kind) return ([], null);
        List<(Info O, double H)> At(int group) => pool.Where(o => o.Covers(level) && o.GroupAt(level) == group && o.GroupedAt(level) == grouped).Take(Window)
            .Select(o => (o, Hours(o, level) * scale(o, level))).ToList();
        var items = At(kind);
        if (items.Count < MinRelevels && borrow && kind == 3 && At(4) is { Count: >= MinRelevels } d4) return (d4, "D4");
        return (items, null);
    }

    private static string KindWords(int? g) => g switch { 0 => "D0–D2", -1 => "open world", -2 => "instance", { } k => $"D{k}", _ => "" };

    /// <summary>Why a played level has no usual, after "No usual at 12–25: " ("none" only for D3, which most players have never played; the spec's words).</summary>
    private static string BreakWhy(UsualLevel u) =>
        u.Grouped ? "under 3 of your relevels played them grouped"
        : $"{(u.Count == 0 && u.Kind == "D3" ? "none" : "under 3")} of your relevels played {(u.Kind == "open world" ? "the open world" : u.Kind == "instance" ? "instances" : u.Kind)} there";

    /// <summary>Why no level played has a usual: no earlier relevel ("new"), only ones from before the patch, under 3 since it ("few"), or 3 or more that never played these levels the same way ("kind").</summary>
    private static UsualMissing Missing(List<Info> others, Info me, int from, int now, DateTime patch)
    {
        bool Played(Info o) => o.Start < me.Start && Enumerable.Range(from, now - from).Any(o.Covers);
        int since = others.Count(o => o.Start >= patch && Played(o));
        int before = others.Count(o => o.Start < patch && Played(o));
        return since >= MinRelevels ? new("kind", since) : since == 0 ? new(before > 0 ? "prepatch" : "new", 0) : new("few", since);
    }

    private static double Quantile(List<double> sorted, double q)
    {
        var i = (sorted.Count - 1) * q;
        int lo = (int)Math.Floor(i), hi = (int)Math.Ceiling(i);
        return sorted[lo] + (sorted[hi] - sorted[lo]) * (i - lo);
    }
}
