using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// A relevel's levelings by design rule 30 (docs/specs/relevel-levelings.md): a kill's XP goes to the lowest-level member or members
/// of the loadout that can earn it. A reincarnation's four members (the race and three classes, <see cref="Journeys.BurstOf"/>) all
/// start at 1; a member's level is then the highest it was played to, up to the cap, and a member never seen is not guessed (a
/// loadout member outside the burst is capped help). Each journey of the burst gets its own <see cref="Journey.Levelings"/> and
/// the burst's four <see cref="MemberLife"/>s (<see cref="Journey.Lives"/>), each with its earlier lives.
/// </summary>
internal static class RelevelLevelings
{
    internal sealed record Seg(DateTime Start, Visit? V, FieldStretch? F, int At, VisitStats? S = null);
    internal sealed record Who(IReadOnlyList<string> Earners, IReadOnlyList<string> On, IReadOnlyList<Wait> Waits, int? Level, int? LevelEnd, int At);

    public static void Apply(List<(Journey j, List<Visit> visits, List<FieldStretch> hunts, List<VisitStats> stats)> built,
        IReadOnlyDictionary<string, (string? Trio, string? Race)> who, Roster roster, TrackerOptions o)
    {
        var lives = new List<MemberLife>();
        var perBurst = new List<(DateTime Burst, List<int> At)>();
        foreach (var g in built.Select((b, i) => (b, i)).GroupBy(x => x.b.j.Reincarnated))
        {
            var at = g.Select(x => x.i).ToList();
            perBurst.Add((g.Key, at));
            Burst(built, at, g.Key, who, roster, o, lives);
        }
        // Each member's lives with hours, newest first, are its earlier ones for every later life.
        var snapshot = lives.ToList();
        foreach (var life in snapshot)
        {
            var earlier = snapshot.Where(x => x.Member == life.Member && x.IsRace == life.IsRace && x.Reincarnated < life.Reincarnated && x.Hours > 0)
                .OrderByDescending(x => x.Reincarnated).ToList();
            if (earlier.Count == 0) continue;
            int k = lives.IndexOf(life);
            lives[k] = life with { Earlier = earlier };
        }
        foreach (var (burst, at) in perBurst)
        {
            var mine = lives.Where(l => l.Reincarnated == burst).ToList();
            foreach (int i in at) built[i] = (built[i].j with { Lives = mine }, built[i].visits, built[i].hunts, built[i].stats);
        }
    }

    private static void Burst(List<(Journey j, List<Visit> visits, List<FieldStretch> hunts, List<VisitStats> stats)> built, List<int> at, DateTime since,
        IReadOnlyDictionary<string, (string? Trio, string? Race)> who, Roster roster, TrackerOptions o, List<MemberLife> lives)
    {
        var classes = roster.Classes.Values.Where(i => Journeys.Times(i).Any(t => (t - since).Duration() <= Roster.Burst))
            .Select(i => ClassNames.Abbrev(i.Name)).Distinct().OrderBy(c => c, StringComparer.Ordinal).ToList();
        string? race = at.Select(i => built[i].j.Race).FirstOrDefault(r => r != null);
        var members = (race != null ? [race] : Enumerable.Empty<string>()).Concat(classes).ToList();
        var lv = members.ToDictionary(m => m, _ => 1);

        // Every crawl and hunt of the burst in time order, whichever loadout it was played on.
        var segs = at.SelectMany(i => built[i].visits.Select((v, k) => new Seg(v.Start, v, null, i, built[i].stats[k]))
            .Concat(built[i].hunts.Select(f => new Seg(f.Start, null, f, i)))).OrderBy(s => s.Start).ToList();
        var by = new Dictionary<Seg, Who>(ReferenceEqualityComparer.Instance);
        Who? prev = null;
        foreach (var s in segs)
        {
            var (trio, raceNow) = s.V != null ? who.GetValueOrDefault(s.V.Id) : (built[s.At].j.Trio, built[s.At].j.Race);
            var loadout = (trio ?? "").Split('/', StringSplitOptions.RemoveEmptyEntries).Select(ClassNames.Abbrev).ToList();
            int? level = s.V?.LevelStart ?? s.F?.Level;
            int? levelEnd = s.V != null ? s.V.LevelEnd ?? s.V.LevelStart : s.F?.LevelEnd ?? s.F?.Level;
            int cap = o.CapOn(s.Start);
            var lb = loadout.Where(classes.Contains).Concat(raceNow != null && raceNow == race ? [raceNow] : []).ToList();
            var (earners, open) = Lowest(lb, lv, cap, levelEnd ?? level, prev is { } p && p.At == s.At ? p.Earners : Array.Empty<string>());
            var on = loadout.Concat(raceNow != null ? [raceNow] : []).Distinct().Where(m => !earners.Contains(m) && !open.Contains(m)).Order(StringComparer.Ordinal).ToList();
            var waits = open.Where(m => !earners.Contains(m)).OrderBy(m => m, StringComparer.Ordinal).Select(m => new Wait(m, lv[m])).ToList();
            prev = new Who(Ordered(earners, race), on, waits, level, levelEnd, s.At);
            by[s] = prev;
            if ((levelEnd ?? level) is { } up)
                foreach (var m in prev.Earners) lv[m] = Math.Max(lv[m], Math.Min(cap, up));
        }

        // One leveling for each run of a journey's segments with the same members earning and the same help.
        var made = new Dictionary<string, List<Leveling>>();   // member -> its levelings
        foreach (int i in at)
        {
            var levelings = new List<Leveling>();
            var mine = segs.Where(s => s.At == i).ToList();
            for (int a = 0; a < mine.Count;)
            {
                var first = by[mine[a]];
                int b = a + 1;
                while (b < mine.Count && Same(by[mine[b]], first)) b++;
                levelings.Add(One(built[i].j.TrioKey, built[i].j.LevelFrom, mine.GetRange(a, b - a), first, o));
                a = b;
            }
            built[i] = (built[i].j with { Levelings = levelings }, built[i].visits, built[i].hunts, built[i].stats);
            foreach (var l in levelings) foreach (var m in l.Members) (made.TryGetValue(m, out var list) ? list : made[m] = []).Add(l);
        }
        foreach (var m in members)
        {
            var ls = made.GetValueOrDefault(m) ?? [];
            lives.Add(new MemberLife(m, m == race, since, lv[m], ls.Sum(l => l.ActiveHours), ls));
        }
    }

    /// <summary>
    /// Design rule 30 for one kill, the one place it is written (this and <see cref="TrioRelevels"/> call it): the lowest-level open members of a loadout earn its XP
    /// (<paramref name="whenNoneOpen"/> when none is open), and a member who catches up with the level <paramref name="reached"/> earns on with them: everyone open below it too.
    /// </summary>
    internal static (List<string> Earners, List<string> Open) Lowest(IEnumerable<string> loadout, IReadOnlyDictionary<string, int> lv, int cap, int? reached, IEnumerable<string> whenNoneOpen)
    {
        var open = loadout.Where(m => lv[m] < cap).ToList();
        var earners = open.Count > 0 ? open.Where(m => lv[m] == open.Min(x => lv[x])).ToList() : whenNoneOpen.ToList();
        if (reached is { } r)
            foreach (var m in open.Where(m => !earners.Contains(m) && lv[m] < Math.Min(cap, r))) earners.Add(m);
        return (earners, open);
    }

    internal static IReadOnlyList<string> Ordered(List<string> earners, string? race) =>
        earners.OrderBy(m => m == race ? 0 : 1).ThenBy(m => m, StringComparer.Ordinal).ToList();

    internal static bool Same(Who a, Who b) => a.Earners.SequenceEqual(b.Earners) && a.On.SequenceEqual(b.On);

    internal static Leveling One(string trioKey, int fallbackFrom, List<Seg> segs, Who who, TrackerOptions o)
    {
        var vs = segs.Where(s => s.V != null).Select(s => s.V!).ToList();
        var hunts = segs.Where(s => s.F != null).Select(s => s.F!).ToList();
        var stats = segs.Where(s => s.V != null).Select(s => s.S!).ToList();
        int from = vs.Where(v => v.LevelStart != null).Select(v => v.LevelStart!.Value).Concat(hunts.Where(f => f.Level != null).Select(f => f.Level!.Value))
            .DefaultIfEmpty(who.Level ?? fallbackFrom).Min();
        int to = Math.Max(from, vs.Select(v => v.LevelEnd ?? v.LevelStart ?? from).Concat(hunts.Select(f => f.LevelEnd ?? f.Level ?? from)).Max());
        double minutes = stats.Sum(s => s.ActiveMinutes) + hunts.Sum(f => f.Minutes);
        var starts = vs.Select(v => v.Start).Concat(hunts.Select(f => f.Start)).ToList();
        var ends = vs.Select(v => v.EndTime).Concat(hunts.Select(f => f.End)).ToList();
        return new Leveling(trioKey, who.Earners, from, to, starts.Min(), ends.Max(), minutes / 60, Journeys.Legs(vs, stats, hunts), Journeys.Curve(vs, stats, hunts, from, to, false, o))
        {
            CrawlIds = vs.Select(v => v.Id).ToList(),
            Kills = vs.Sum(v => v.Kills) + hunts.Sum(f => f.Kills),
            Finished = vs.Any(v => v.Completed),
            Levels = stats.Sum(s => s.LevelsGained) + hunts.Sum(f => f.Levels),
            On = who.On,
            Waits = who.Waits,
        };
    }
}
