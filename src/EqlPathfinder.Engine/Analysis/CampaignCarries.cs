using EqlPathfinder.Engine.Model;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>A loadout that holds two or more carries: the line that says why (null when it needs none), and whether a split that costs nothing exists.</summary>
public sealed record CarryShare(int Loadout, IReadOnlyList<string> Carries, string? Line, bool Free);

public static partial class Campaign
{
    private static bool ToPlay(CampaignRun r) => r.State is "next" or "planned";

    /// <summary>
    /// Each loadout still to play that holds two or more of <paramref name="roles"/>' carries, with the line that says why
    /// (docs/specs/carries-one-per-trio.md). Every way to split them is tried: a carry swapped with a class that isn't a carry,
    /// from another loadout still to play. Each split is judged with the planner's own pieces (<see cref="TradeBarred"/>,
    /// <c>CountBrokenRuns</c>, <see cref="MeasurePlanCost"/>); the line names the first check or cost the cheapest split would break,
    /// and <see cref="CarryShare.Free"/> is a split that breaks none.
    /// </summary>
    public static IReadOnlyList<CarryShare> CarryShares(CampaignPlan plan, CampaignView v, CampaignRoles roles, SurvivalCheck check,
        IReadOnlyDictionary<string, int> classRanks, IReadOnlyDictionary<string, int> raceRanks, IReadOnlyList<ReincarnationEvent> events,
        IReadOnlyList<Relevel>? relevels = null)
    {
        var ls = plan.Loadouts;
        var found = new List<CarryShare>();
        var order = roles.Carries.ToList();
        bool Open(int i) => i < v.Loadouts.Count && v.Loadouts[i].Done == 0;
        bool HasRunsLeft(int i) => v.Runs.Any(r => r.Loadout == i && ToPlay(r));
        int RunOf(CampaignView view, int loadout) => (view.Runs.FirstOrDefault(r => r.Loadout == loadout && ToPlay(r))?.N ?? 0) + view.Before;
        var combos = plan.Combos ?? [];
        int toPlay = v.Runs.Count(ToPlay);
        int carryRuns = v.Runs.Where(ToPlay).Sum(r => r.Classes.Count(roles.Carries.Contains));
        // Pairs that more carry runs than runs force; any more than that are the planner's choice.
        int extra = v.Runs.Where(ToPlay).Sum(r => Math.Max(0, r.Classes.Count(roles.Carries.Contains) - 1));
        var judge = new SplitJudge(plan, v, roles, check, classRanks, raceRanks, RunOf);
        for (int i = 0; i < ls.Count; i++)
        {
            var pair = ls[i].Classes.Where(roles.Carries.Contains).OrderBy(c => order.IndexOf(c)).ToList();
            if (pair.Count < 2 || i >= v.Loadouts.Count || !HasRunsLeft(i) || ls[i].Pinned) continue;
            if (combos.Any(c => c.Classes.Count(pair.Contains) >= 2)) continue;   // theirs: they chose it
            string names = pair.Count == 2 ? $"{pair[0]} and {pair[1]}" : $"{string.Join(", ", pair.Take(pair.Count - 1))} and {pair[^1]}";
            string head = $"{names} share this trio: ";
            if (!Open(i))
            {
                found.Add(new(i, pair, head + "part of it is played, so the runs left keep it.", false));
                continue;
            }
            if (carryRuns > toPlay && extra == carryRuns - toPlay)
            {
                found.Add(new(i, pair, head + $"your carries have {carryRuns} runs to play and only {toPlay} runs are left to play.", false));
                continue;
            }
            int worstAt = -1;
            string? worstLine = null;
            bool free = false, tried = false;
            foreach (var c in pair)
                for (int j = 0; j < ls.Count && !free; j++)
                {
                    if (j == i || !Open(j) || ls[j].Classes.Any(roles.Carries.Contains)) continue;   // a trio with a carry would only get a pair of its own
                    foreach (var y in ls[j].Classes.Where(y => !roles.Carries.Contains(y) && !ls[i].Classes.Contains(y)).ToList())
                    {
                        tried = true;
                        var p2 = CopyPlan(plan);
                        p2.Loadouts[i].Classes[p2.Loadouts[i].Classes.IndexOf(c)] = y;
                        p2.Loadouts[j].Classes[p2.Loadouts[j].Classes.IndexOf(y)] = c;
                        var (at, line) = judge.FirstBroken(p2, i, j, c, y, Evaluate(p2, classRanks, raceRanks, events, relevels));
                        if (line == null) { free = true; break; }
                        if (at > worstAt) { worstAt = at; worstLine = line; }
                    }
                }
            if (!tried) found.Add(new(i, pair, head + "no other trio you haven't started is without a carry.", false));
            else found.Add(new(i, pair, free || worstLine == null ? null : head + worstLine, free));
        }
        return found;
    }

    private static CampaignPlan CopyPlan(CampaignPlan p) => new()
    {
        Classes = p.Classes,
        Races = p.Races,
        Locked = p.Locked,
        First = p.First,
        Since = p.Since,
        Prefer = p.Prefer,
        Combos = p.Combos,
        ClassOrder = p.ClassOrder,
        RaceOrder = p.RaceOrder,
        Zones = p.Zones,
        Loadouts = [.. p.Loadouts.Select(l => l.Copy())],
    };

    private static string Pct(double xp) => $"+{Math.Round((xp - 1) * 100)}%";

    /// <summary>Judges a split by the planner's own order: <see cref="Improve"/>'s checks, then the fields of <see cref="Cost"/> in the order <see cref="Cost.BetterThan"/> reads them.</summary>
    private sealed class SplitJudge
    {
        private readonly CampaignPlan _plan;
        private readonly CampaignView _v;
        private readonly CampaignRoles _roles;
        private readonly SurvivalCheck _check;
        private readonly IReadOnlyDictionary<string, int> _classRanks;
        private readonly Func<CampaignView, int, int> _runOf;
        private readonly int[] _startC, _startR;
        private readonly (int I, int T)[] _goals;
        private readonly List<CampaignCombo> _wanted;
        private readonly Func<string[], double> _quality;
        private readonly HashSet<string> _stay;
        private readonly int[] _skip;
        private readonly Cost _cost;
        private readonly int _broke;

        public SplitJudge(CampaignPlan plan, CampaignView v, CampaignRoles roles, SurvivalCheck check, IReadOnlyDictionary<string, int> classRanks,
            IReadOnlyDictionary<string, int> raceRanks, Func<CampaignView, int, int> runOf)
        {
            (_plan, _v, _roles, _check, _classRanks, _runOf) = (plan, v, roles, check, classRanks, runOf);
            _startC = Abbrevs.Select(c => classRanks.GetValueOrDefault(c)).ToArray();
            _startR = ClassNames.Races.Select(r => raceRanks.GetValueOrDefault(r)).ToArray();
            _goals = plan.Classes.Select(kv => (I: ClassIndex[kv.Key], T: kv.Value)).ToArray();
            _wanted = (plan.Combos ?? []).Where(c => !c.Apart).ToList();
            var rq = RolesQuality(roles, check.Checks);
            _quality = t => rq(t);
            _stay = StayPut(plan);
            _skip = plan.Loadouts.Select((l, k) => k < v.Loadouts.Count ? Math.Min(l.Times, v.Loadouts[k].Done) : 0).ToArray();
            _cost = CostOf(plan);
            _broke = Broken(plan);
        }

        private Cost CostOf(CampaignPlan p) => MeasurePlanCost(p.Loadouts, 0, _skip, _startC, _startR, _goals, _wanted, _quality, p.Zones ?? RankZones.Single);
        private int Broken(CampaignPlan p) => ComboPlacement.CountBrokenRuns(p.Combos ?? [], p.Loadouts, _skip, _startC, ClassIndex);

        /// <summary>The first thing that swapping carry <paramref name="c"/> of loadout i with <paramref name="y"/> of loadout j breaks: its place in the order and the words (null words: nothing).</summary>
        public (int At, string? Line) FirstBroken(CampaignPlan p2, int i, int j, string c, string y, CampaignView v2)
        {
            var v = _v;
            var ls = _plan.Loadouts;
            var combos = _plan.Combos ?? [];
            bool Has(CampaignLoadout l, CampaignCombo k) => k.Classes.All(l.Classes.Contains);
            string Named(CampaignCombo k) => string.Join(" / ", k.Classes);
            // A Must, Unlock now or Never combo
            foreach (var k in combos.Where(k => k.IsHeld()))
            {
                bool was = k.Apart ? ls.Any(l => k.Classes.Count(l.Classes.Contains) >= 2) : ls.Any(l => Has(l, k));
                bool now = k.Apart ? p2.Loadouts.Any(l => k.Classes.Count(l.Classes.Contains) >= 2) : p2.Loadouts.Any(l => Has(l, k));
                if (k.Apart ? !was && now : was && !now) return (1, $"splitting them breaks your combo {Named(k)}.");
            }
            // A run you pinned (a run you change by hand is pinned)
            if (ls[j].Pinned) return (2, $"run {_runOf(v, j)} is pinned.");
            // What you want first: the planner never trades a class you want first later (or an Unlock now class at all)
            bool barred = i < j ? TradeBarred(_plan, _stay, c, y) : TradeBarred(_plan, _stay, y, c);
            if (barred) return (3, "splitting them changes the order you set in What you want first.");
            // A combo whose runs together drop with the split: the one a line names
            bool KeptDrops(CampaignCombo k) => p2.Loadouts.Where(l => Has(l, k)).Sum(l => l.Times) < ls.Where(l => Has(l, k)).Sum(l => l.Times);
            // A combo broken in more of its runs
            if (Broken(p2) > _broke)
            {
                var k = combos.FirstOrDefault(k => k.Apart
                    ? p2.Loadouts.Count(l => k.Classes.Count(l.Classes.Contains) >= 2) > ls.Count(l => k.Classes.Count(l.Classes.Contains) >= 2)
                    : KeptDrops(k));
                return (4, k != null ? $"splitting them breaks your combo {Named(k)}." : "splitting them breaks one of your combos.");
            }
            var c2 = CostOf(p2);
            // Every class goal met, with no more runs
            if (v2.Left > v.Left)
            {
                int more = v2.Left - v.Left;
                return (5, $"splitting them costs +{more} run{(more == 1 ? "" : "s")}: {v2.Left + v.Before}, not {v.Left + v.Before}.");
            }
            if (_cost.Met != c2.Met)
            {
                if (c2.Met) return (int.MaxValue, null);
                var short1 = v2.Goals.FirstOrDefault(g => g.AtEnd < g.Target && v.Goals.Any(o => o.Key == g.Key && o.AtEnd >= o.Target));
                return (5, short1 != null ? $"splitting them leaves {short1.Key} short of your goal." : "splitting them leaves a class short of your goal.");
            }
            // The planner's order from here: XP to level, class ranks sooner, combos kept, preference
            if (Math.Abs(c2.Xp - _cost.Xp) > 1e-9)
            {
                if (c2.Xp < _cost.Xp) return (int.MaxValue, null);
                var a = v.Runs.Where(ToPlay).ToList();
                var b = v2.Runs.Where(ToPlay).ToList();
                for (int k = 0; k < Math.Min(a.Count, b.Count); k++)
                    if (b[k].Xp > a[k].Xp + 1e-9) return (6, $"splitting them makes run {b[k].N + v2.Before} need {Pct(b[k].Xp)} XP to level, not {Pct(a[k].Xp)}.");
            }
            if (Math.Abs(c2.ClassSoon - _cost.ClassSoon) > 1e-9)
            {
                if (c2.ClassSoon > _cost.ClassSoon) return (int.MaxValue, null);
                return (7, ClassesLater(v, v2));
            }
            if (Math.Abs(c2.Kept - _cost.Kept) > 1e-9)
            {
                if (c2.Kept > _cost.Kept) return (int.MaxValue, null);
                var k = combos.FirstOrDefault(k => !k.Apart && !k.IsHeld() && k.Classes.Count > 1 && KeptDrops(k));
                return (8, k != null ? $"splitting them breaks your combo {Named(k)}." : "splitting them breaks one of your combos.");
            }
            if (Math.Abs(c2.Prefer - _cost.Prefer) > 1e-9)
            {
                if (c2.Prefer > _cost.Prefer) return (int.MaxValue, null);
                return (9, RolesLost(p2, i, j));
            }
            return (int.MaxValue, null);
        }

        private string ClassesLater(CampaignView v, CampaignView v2)
        {
            if (v.ClassesDoneAt is { } ca && (v2.ClassesDoneAt == null || v2.ClassesDoneAt > ca))
                return v2.ClassesDoneAt is { } c2 ? $"splitting them finishes your classes at run {c2 + v.Before}, not {ca + v.Before}." : "splitting them never finishes your classes.";
            for (int rank = 1; rank <= ClassNames.MaxPassiveRank; rank++)
            {
                var r1 = CompletionistAt(v, _classRanks, rank);
                var r2 = CompletionistAt(v2, _classRanks, rank);
                if (r1 is { } x1 && (r2 == null || r2 > x1))
                    return r2 is { } x2 ? $"splitting them brings Completionist {rank} at run {x2 + v.Before}, not {x1 + v.Before}." : $"splitting them never brings Completionist {rank}.";
            }
            return "splitting them brings some of your class ranks later.";
        }

        /// <summary>What the Class roles score lost: the slow check, the survival check, haste, else the order of your carries.</summary>
        private string RolesLost(CampaignPlan p2, int i, int j)
        {
            var after = new[] { p2.Loadouts[i], p2.Loadouts[j] };
            var before = new[] { _plan.Loadouts[i], _plan.Loadouts[j] };
            static bool Both(CampaignLoadout l) => l.Classes.Contains("SHM") && l.Classes.Contains("ENC");
            if (_roles.OneStrongSlow && after.Any(Both) && !before.Any(Both))
                return "splitting them puts SHM with ENC (One strong slow per trio, in Class roles).";
            if (_check.Checks)
                for (int k = 0; k < 2; k++)
                    if (ClassRoles.HoldsUp(before[k].Classes) && !ClassRoles.HoldsUp(after[k].Classes))
                        return $"splitting them leaves run {_runOf(_v, k == 0 ? i : j)} a trio that doesn't hold up{(_check.Difficulty is { } d ? $" at D{d}" : "")}.";
            for (int k = 0; k < 2; k++)
            {
                bool Hasted(CampaignLoadout l) => l.Classes.Any(ClassRoles.HasteGivers.Contains) && l.Classes.Any(ClassRoles.HitWithWeapons.Contains);
                if (Hasted(before[k]) && after[k].Classes.Any(ClassRoles.HitWithWeapons.Contains) && !after[k].Classes.Any(ClassRoles.HasteGivers.Contains))
                    return $"splitting them takes haste from run {_runOf(_v, k == 0 ? i : j)}, which hits with weapons.";
            }
            return "splitting them lowers how well these trios fit your Class roles.";
        }
    }

    /// <summary>The plan's run (its own numbering) at which the lowest class rank first reaches <paramref name="rank"/>: 0 when it has, null when the plan never does.</summary>
    private static int? CompletionistAt(CampaignView v, IReadOnlyDictionary<string, int> classRanks, int rank)
    {
        var pc = ClassNames.All.ToDictionary(c => c.Abbrev, c => classRanks.GetValueOrDefault(c.Abbrev));
        if (pc.Values.Min() >= rank) return 0;
        foreach (var r in v.Runs.Where(ToPlay))
        {
            foreach (var c in r.Classes) pc[c]++;
            if (pc.Values.Min() >= rank) return r.N;
        }
        return null;
    }
}
