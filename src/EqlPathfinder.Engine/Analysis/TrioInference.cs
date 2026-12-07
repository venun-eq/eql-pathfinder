using System.Numerics;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <param name="Source">
/// "who" (a /who during the visit), "spells" (carried or inferred, and the spells cast fit it),
/// "partial" (inferred from spells, but other trios fit as well: <see cref="Known"/> holds the classes they all share),
/// "carried" (from the last /who or reincarnation, no spells to check it against) or "none".
/// </param>
public sealed record TrioCall(string? Trio, string? Race, string Source, IReadOnlyList<string> Known);

/// <summary>
/// Which trio played a visit when nobody typed /who. The log never says a loadout changed (a level that jumps is the only
/// hint), so a trio carried from the last /who can be wrong for days. Every spell and song belongs to certain classes
/// (spells_us.txt), so the spells cast in a visit either fit the carried trio or show it changed, and then say which
/// three classes it changed to. /who stays the authority; spells check and fill everything between.
/// </summary>
public static class TrioInference
{
    /// <summary>
    /// A spell counts as evidence once it was cast this many times in the visit. Only casts count ("You begin casting"):
    /// damage lines also come from procs, and reincarnation passives proc class spells (a PAL/MNK/ENC relevel right after
    /// SHD and WIZ reincarnated showed Lifedraw and Ignite damage with no cast). Twice keeps a one-off item click out.
    /// </summary>
    public const int MinCasts = 2;

    private static readonly string[] Abbrevs = ClassNames.All.Select(c => c.Abbrev).ToArray();
    private static readonly int[] Combos = BuildCombos();

    private static int[] BuildCombos()
    {
        var list = new List<int>();
        int n = Abbrevs.Length;
        for (int a = 0; a < n; a++) for (int b = a + 1; b < n; b++) for (int c = b + 1; c < n; c++) list.Add((1 << a) | (1 << b) | (1 << c));
        return list.ToArray();
    }

    public static int Mask(string? trio)
    {
        int m = 0;
        foreach (var c in trio?.Split('/') ?? [])
        {
            int i = Array.IndexOf(Abbrevs, c);
            if (i >= 0) m |= 1 << i;
        }
        return m;
    }

    public static string Trio(int mask) => string.Join('/', Enumerable.Range(0, Abbrevs.Length).Where(i => (mask & (1 << i)) != 0).Select(i => Abbrevs[i]));

    /// <summary>A trio is kept, or accepted, when the classes in it can cast at least this share of the visit's casts.</summary>
    public const double Explains = 0.85;
    /// <summary>Trios within this share of the best fit are equally good: the classes they share are known, the rest isn't.</summary>
    public const double Tie = 0.03;
    /// <summary>A /who this soon after a visit whose spells fit its trio says that's the loadout you'd swapped to.</summary>
    public static readonly TimeSpan SoonAfter = TimeSpan.FromHours(6);
    /// <summary>A spell most classes can cast (Rampage, Earthquake: abilities anyone gets) says nothing about the trio.</summary>
    private const int MaxClasses = 9;
    /// <summary>
    /// Spells that come from an item's click, not a class: the log's line is the same as a cast ("You begin casting"), so they're
    /// named here and count as no evidence. Bramblecoat is the Spiky Splintmail (Exaltation)'s clicky, cast by every class that wears it.
    /// </summary>
    public static readonly IReadOnlySet<string> Clickies = new HashSet<string> { "Bramblecoat" };

    /// <summary>
    /// The spells cast at least <see cref="MinCasts"/> times in a visit, as (class mask, casts). Spells the file doesn't
    /// know, and ones nearly every class can cast, are left out.
    /// </summary>
    public static List<(int Mask, int Casts)> Evidence(Visit v, IReadOnlyDictionary<string, int> spellClasses)
    {
        var result = new List<(int Mask, int Casts)>();
        foreach (var (spell, casts) in v.Casts)
        {
            if (casts < MinCasts || Clickies.Contains(spell) || !spellClasses.TryGetValue(spell, out int mask) || mask == 0 || Bits(mask) > MaxClasses) continue;
            result.Add((mask, casts));
        }
        return result;
    }

    /// <summary>The share of the casts a trio's classes can cast (1 when there's nothing to judge by).</summary>
    public static double Score(int trio, IReadOnlyList<(int Mask, int Casts)> evidence)
    {
        double all = 0, fit = 0;
        foreach (var (mask, casts) in evidence) { all += casts; if ((mask & trio) != 0) fit += casts; }
        return all > 0 ? fit / all : 1;
    }

    /// <summary>
    /// The trio per visit: the existing attribution (/who, carried, filled back from the next /who), checked against the
    /// spells cast. A carried trio that explains at least <see cref="Explains"/> of the casts stands (a stray click or an
    /// odd ability doesn't overturn it). Otherwise the trio that explains the most, over this visit and the ones that carry
    /// on from it, replaces it; that trio then carries forward in place of the old one. Spells often fit several trios
    /// equally (a monk casts next to nothing), so among those the trio a /who shows within <see cref="SoonAfter"/> wins,
    /// then the one the last /who showed, then a loadout a /who has ever shown (one you have, not one nobody ever saw),
    /// then the one that changes the fewest classes. Without the spell file this is the plain attribution.
    /// </summary>
    public static Dictionary<string, TrioCall> Attribute(IReadOnlyList<Visit> visits, IReadOnlyDictionary<string, int>? spellClasses, Roster? roster = null,
        IReadOnlyList<LoadoutStint>? stints = null, IReadOnlyList<Visit>? allVisits = null, IReadOnlyDictionary<int, string>? segmentTrios = null)
    {
        var basic = Journeys.Attribute(visits);
        var ordered = visits.OrderBy(v => v.Start).ToList();
        var result = new Dictionary<string, TrioCall>();
        // Only the pages ask for this (stints given): what is sent keeps its answer (docs/specs/trio-from-next-who.md).
        var filled = stints != null ? FillUnmet(ordered, allVisits ?? ordered, roster, stints, segmentTrios) : null;
        if (spellClasses is not { Count: > 0 })
        {
            foreach (var v in ordered)
            {
                if (filled != null && filled.TryGetValue(v.Id, out var fc)) { result[v.Id] = fc; continue; }
                var (t, r) = basic.GetValueOrDefault(v.Id);
                result[v.Id] = new TrioCall(t, r, SourceOf(v, t), t?.Split('/') ?? []);
            }
            return result;
        }

        var evidence = ordered.Select(v => Evidence(v, spellClasses)).ToList();
        // Loadouts confirmed by /who, with timestamp and race. Prefer nearby confirmed loadouts over carrying
        // an earlier trio when spells match multiple candidates; play frequency only breaks final ties.
        var shown = ordered.Where(v => v.Trio != null).GroupBy(v => Mask(v.Trio))
            .ToDictionary(g => g.Key, g => g.Select(v => (v.Start, v.Race)).ToList());
        string? RaceShown(int trio, DateTime t) => shown.GetValueOrDefault(trio)?.Where(x => x.Race != null)
            .OrderBy(x => Math.Abs((x.Start - t).TotalSeconds)).Select(x => x.Race).FirstOrDefault();
        string? replacedTrio = null;
        (int Mask, string? Race)? replacement = null;
        for (int i = 0; i < ordered.Count; i++)
        {
            var v = ordered[i];
            var (basicTrio, race) = basic.GetValueOrDefault(v.Id);
            var trio = basicTrio;
            if (v.TrioKnown && trio != null)
            {
                replacedTrio = null; replacement = null;
                result[v.Id] = new TrioCall(trio, race, v.TrioConfirmed ? "who" : "slot", trio.Split('/'));
                continue;
            }
            // Unmet loadout (no /who yet): do not carry a previous trio or guess one from spells.
            if (v.TrioFrom == "unmet" && !v.TrioConfirmed)
            {
                if (filled != null && filled.TryGetValue(v.Id, out var fc)) { result[v.Id] = fc; continue; }
                result[v.Id] = new TrioCall(null, v.Race, "unmet", []);
                continue;
            }
            // The trio the log saw reincarnate stands over a spell guess until a /who or swap says otherwise (relevel-phantoms).
            if (trio != null && roster != null && ReincarnatedInto(roster, trio, v.Start) is { } born
                && !ordered.Take(i).Any(p => p.Start > born && p.TrioKnown && p.Trio != null && Mask(p.Trio) != Mask(trio)))
            {
                result[v.Id] = new TrioCall(trio, race, "carried", trio.Split('/'));
                continue;
            }
            if (replacement is { } rep && basicTrio == replacedTrio) (trio, race) = (Trio(rep.Mask), rep.Race);
            int carried = Mask(trio);
            var ev = evidence[i];
            if (ev.Count == 0 || (Bits(carried) == 3 && Score(carried, ev) >= Explains))
            {
                result[v.Id] = new TrioCall(trio, race, ev.Count > 0 ? "spells" : trio != null ? "carried" : "none", trio?.Split('/') ?? []);
                continue;
            }

            // Judge by this visit and the ones that carry on from it under the same carried trio (more casts, a clearer fit).
            var window = new List<(int Mask, int Casts)>(ev);
            int? expect = v.LevelEnd;
            for (int j = i + 1; j < ordered.Count && j <= i + 5; j++)
            {
                var n = ordered[j];
                if (n.TrioKnown || basic.GetValueOrDefault(n.Id).Trio != basicTrio) break;
                if (n.LevelStart is not { } ns || expect is not { } e || ns < e - 1 || ns > e + 1) break;
                window.AddRange(evidence[j]);
                expect = n.LevelEnd;
            }
            var scored = Combos.Select(c => (Mask: c, Score: Score(c, window))).ToList();
            double best = scored.Max(x => x.Score);
            if (best < Explains)
            {
                // No three classes cast most of this (a swap inside the visit, or spells the file assigns oddly): leave it.
                result[v.Id] = new TrioCall(trio, race, trio != null ? "carried" : "none", trio?.Split('/') ?? []);
                continue;
            }
            var near = scored.Where(x => x.Score >= best - Tie).Select(x => x.Mask).ToList();
            var nextWho = ordered.Skip(i + 1).FirstOrDefault(n => n.TrioKnown && n.Trio != null);
            int next = Mask(nextWho?.Trio);
            int soon = nextWho != null && nextWho.Start - v.Start <= SoonAfter ? next : 0;
            // The trio /who gave this visit (the last one, or the next before any), when an earlier visit's spells had swapped
            // it out but these fit it again (10-05: ranger spells after a guessed CLR/BRD/SHM went back to the RNG/BRD/ROG the
            // /who showed, not a made-up CLR/RNG/BRD).
            int lastWho = Mask(basicTrio);
            int pick = near.OrderByDescending(c => c == soon).ThenByDescending(c => c == lastWho).ThenByDescending(shown.ContainsKey)
                .ThenByDescending(c => Bits(c & carried)).ThenByDescending(c => Bits(c & next))
                .ThenByDescending(c => shown.GetValueOrDefault(c)?.Count ?? 0).ThenByDescending(c => Score(c, window)).ThenBy(c => c).First();
            int known = near.Aggregate(~0, (k, c) => k & c);
            // A different loadout can have a different race: the one its own /who showed nearest this visit, if any.
            var callRace = Bits(pick & carried) >= 2 ? race : RaceShown(pick, v.Start);
            result[v.Id] = new TrioCall(Trio(pick), callRace, near.Count == 1 ? "spells" : "partial",
                Trio(known).Split('/', StringSplitOptions.RemoveEmptyEntries));
            if (Trio(pick) != trio) { replacedTrio = basicTrio; replacement = (pick, callRace); }
        }
        return result;
    }

    /// <summary>
    /// What the pages show for a visit that opened on a loadout no /who had named: the next /who's trio when the levels run on with no
    /// gap and no other loadout lies between, else the trio a reincarnation named (all three classes in one burst, no loadout change
    /// since but the class change right after it). Never across a swap. Not asked for what is sent.
    /// </summary>
    private static Dictionary<string, TrioCall> FillUnmet(List<Visit> ordered, IReadOnlyList<Visit> all, Roster? roster, IReadOnlyList<LoadoutStint> stints, IReadOnlyDictionary<int, string>? segmentTrios)
    {
        var result = new Dictionary<string, TrioCall>();
        for (int i = 0; i < ordered.Count; i++)
        {
            var v = ordered[i];
            // A visit with no /who of its own, begun on a loadout no /who had named (a carried trio is no answer), takes the trio a /who named for its segment (per-character-xp, decision 4).
            if (!v.TrioConfirmed && v.TrioFrom == "unmet" && v.Segment != 0 && segmentTrios?.GetValueOrDefault(v.Segment) is { } st)
            {
                result[v.Id] = new TrioCall(st, v.Race, "carried", st.Split('/'));
                continue;
            }
            if (v.TrioFrom != "unmet" || v.TrioConfirmed || v.Slot is not { } slot) continue;
            var cur = v;
            for (int j = i + 1; j < ordered.Count; j++)
            {
                var n = ordered[j];
                if (n.Slot != slot || !LevelsRunOn(cur, n, all)) break;
                // Another slot, or the classes changed again, between the two: the later /who is another loadout's.
                if (stints.Any(s => s.From > cur.Start && s.From <= n.Start && (s.Slot != slot || s.Trio == null))) break;
                if (n.TrioKnown && n.Trio != null)
                {
                    result[v.Id] = new TrioCall(n.Trio, n.Race, "carried", n.Trio.Split('/'));
                    break;
                }
                if (n.Trio != null || n.TrioConfirmed) break;
                cur = n;
            }
            if (result.ContainsKey(v.Id) || roster == null) continue;
            if (BurstTrio(roster, v.Start) is not { } b || BornSlotDiffers(stints, b.Born, slot)) continue;
            // The chain of unmet visits this one belongs to: the check for a swap starts at its first visit (a same-slot swap row between the reincarnation and it is the next login's).
            int first = i;
            while (first > 0 && ordered[first - 1] is { TrioFrom: "unmet", TrioConfirmed: false } p && p.Slot == slot && p.Start > b.Born) first--;
            var start = ordered[first].Start;
            if (stints.Any(s => s.From > start && s.From <= v.Start && (s.Slot != slot || s.Trio == null))) continue;
            if (stints.Any(s => s.From > b.Born.AddSeconds(30) && s.From <= start && s.Slot != slot)) continue;
            if (ordered.Take(i).Any(p => p.Start > b.Born && p.TrioKnown && p.Trio != null && Mask(p.Trio) != Mask(b.Trio))) continue;
            result[v.Id] = new TrioCall(b.Trio, b.Race, "carried", b.Trio.Split('/'));
        }
        return result;
    }

    /// <summary>
    /// The levels run on from <paramref name="a"/> to <paramref name="b"/> with no gap, through the open-world visits between them too
    /// (the instance pass leaves those out, and they can carry dings).
    /// </summary>
    private static bool LevelsRunOn(Visit a, Visit b, IReadOnlyList<Visit> all)
    {
        var path = new List<Visit> { a };
        path.AddRange(all.Where(v => v.OpenWorld && v.Start > a.Start && v.Start < b.Start && v.LevelStart != null && v.LevelEnd != null).OrderBy(v => v.Start));
        path.Add(b);
        for (int k = 0; k + 1 < path.Count; k++)
            if (path[k].LevelEnd is not { } e || path[k].LevelStart is not { } s || path[k + 1].LevelStart is not { } n || s > e || e != n) return false;
        return true;
    }

    /// <summary>The loadout the reincarnation named was in another slot than the visit's: the loadout row at the burst says which.</summary>
    private static bool BornSlotDiffers(IReadOnlyList<LoadoutStint> stints, DateTime born, int slot) =>
        stints.Where(s => (s.From - born).Duration() <= TimeSpan.FromSeconds(30)).Select(s => (int?)s.Slot).LastOrDefault() is { } at && at != slot;

    /// <summary>The trio of the burst of exactly three classes the log saw reincarnate last before <paramref name="t"/>, when it is one, with the race of that burst.</summary>
    private static (string Trio, DateTime Born, string? Race)? BurstTrio(Roster roster, DateTime t)
    {
        var last = new List<(string Name, DateTime Time)>();
        foreach (var (name, inc) in roster.Classes)
        {
            var times = Journeys.Times(inc).Where(x => x <= t).ToList();
            if (times.Count > 0) last.Add((name, times.Max()));
        }
        if (last.Count < 3) return null;
        var born = last.Max(x => x.Time);
        var burst = last.Where(x => born - x.Time <= Roster.Burst).ToList();
        if (burst.Count != 3) return null;
        var race = roster.Races.Values.Where(r => Journeys.Times(r).Any(rt => (rt - born).Duration() <= Roster.Burst)).Select(r => r.Name).FirstOrDefault();
        return (string.Join('/', burst.Select(x => x.Name)), born, race);
    }

    /// <summary>When the log saw all three classes of <paramref name="trio"/> reincarnate in one burst, the last time before <paramref name="t"/>; else null.</summary>
    private static DateTime? ReincarnatedInto(Roster roster, string trio, DateTime t)
    {
        var times = new List<DateTime>();
        foreach (var c in trio.Split('/'))
        {
            if (roster.Classes.GetValueOrDefault(c) is not { } inc) return null;
            var last = Journeys.Times(inc).Where(x => x <= t.AddSeconds(30)).DefaultIfEmpty().Max();
            if (last == default) return null;
            times.Add(last);
        }
        return times.Max() - times.Min() <= Roster.Burst && times.Max() <= t ? times.Max() : null;
    }

    /// <summary>How a trio is known when the spells aren't checked: a /who in the visit, the slot's last /who, a slot no /who named, or carried.</summary>
    private static string SourceOf(Visit v, string? trio) =>
        v.TrioConfirmed ? "who" : v.TrioFrom == "slot" ? "slot" : v.TrioFrom == "unmet" ? "unmet" : trio != null ? "carried" : "none";

    /// <summary><see cref="Attribute"/> as (trio, race) per visit, the shape <see cref="Journeys.Attribute"/> gives.</summary>
    public static Dictionary<string, (string? Trio, string? Race)> Pairs(IReadOnlyList<Visit> visits, IReadOnlyDictionary<string, int>? spellClasses) =>
        Attribute(visits, spellClasses).ToDictionary(x => x.Key, x => (x.Value.Trio, x.Value.Race));

    private static int Bits(int m) => BitOperations.PopCount((uint)m);
}
