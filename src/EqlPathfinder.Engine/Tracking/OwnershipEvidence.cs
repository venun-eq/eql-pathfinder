namespace EqlPathfinder.Engine.Tracking;

/// <summary>One kill as the evidence reads it: its level and whether the game printed an XP line for it. No clock time.</summary>
public readonly record struct DayKill(int Level, bool Xp);

/// <summary>One character's play on one day, for <see cref="OwnershipEvidence.Of"/>: the highest level seen, the zones, the kills in order. Per day, never a clock time (rule 8).</summary>
public sealed record OwnershipDay(DateTime Day, int TopLevel, IReadOnlyList<string> Zones, IReadOnlyList<DayKill> Kills);

/// <summary>A character's days, oldest first, and whether any kill of it ever had an XP line (an XP line turned off in the game says nothing about a full bar).</summary>
public sealed record OwnershipFacts(IReadOnlyList<OwnershipDay> Days, bool XpLinesSeen)
{
    /// <summary>The facts from stored rows. <paramref name="kills"/> may be only the kills at or above the first cap (and any in an expansion's zones): <paramref name="xpLinesSeen"/> then says whether the rest had lines.</summary>
    public static OwnershipFacts From(IEnumerable<KillRecord> kills, IEnumerable<LevelRecord> levels, bool? xpLinesSeen = null)
    {
        var ks = kills.OrderBy(k => k.Time).ToList();
        static bool HasXp(KillRecord k) => k.XpUnknown || k.Percent > 0;
        var days = new SortedDictionary<DateTime, (int Top, List<string> Zones, List<DayKill> Kills)>();
        (int, List<string>, List<DayKill>) Day(DateTime t) => days.TryGetValue(t.Date, out var d) ? d : (days[t.Date] = (0, [], []));
        foreach (var k in ks)
        {
            var (top, zones, list) = Day(k.Time);
            if (k.Zone != null && !zones.Contains(k.Zone)) zones.Add(k.Zone);
            list.Add(new DayKill(k.Level ?? 0, HasXp(k)));
            days[k.Time.Date] = (Math.Max(top, k.Level ?? 0), zones, list);
        }
        foreach (var l in levels.Where(l => l.Kind == "ding" && l.Level != null))
        {
            var (top, zones, list) = Day(l.Time);
            days[l.Time.Date] = (Math.Max(top, l.Level!.Value), zones, list);
        }
        return new([.. days.Select(d => new OwnershipDay(d.Key, d.Value.Top, d.Value.Zones, d.Value.Kills))], xpLinesSeen ?? ks.Any(HasXp));
    }
}

/// <summary>What one character's log showed about an expansion (docs/specs/kunark-owned-detect.md). Pure: the same days give the same answer anywhere.</summary>
/// <param name="AfterSilence">A proof that came on or after a silent run at the old cap: the log showed it not owned first, so it is owned from the proof's day, not the launch (the user, 11-30).</param>
public sealed record OwnershipEvidence(string Expansion, bool Proof, DateTime Day, bool AfterSilence = false)
{
    /// <summary>Kills at the old cap with no XP line, in a row, that read as a full bar (a few grey mobs do not).</summary>
    public const int SilentRun = 10;

    /// <summary>
    /// Proof the expansion is owned, else a hint it is not, else null. Proof: a level past <paramref name="fromCap"/>, a kill or
    /// ding in the expansion's zones (an XP line at the old cap only ends a silent run). Hint: from the day after the
    /// expansion's day, a silent run at the old cap, on a character whose XP lines were seen at some level (from the expansion's day).
    /// </summary>
    public static OwnershipEvidence? Of(OwnershipFacts facts, Expansion e, int fromCap)
    {
        DateTime? proof = null;
        void Prove(DateTime d) { if (proof is not { } p || d < p) proof = d; }
        var silentFrom = e.From.Date.AddDays(1);   // per-day facts keep no clock time, so the expansion's day (the switch's hour unknown) says nothing
        int run = 0;
        bool silent = false;
        DateTime? silentDay = null;
        foreach (var day in facts.Days)
        {
            if (day.TopLevel > fromCap) Prove(day.Day);
            if (e.Zones != null && day.Zones.Any(e.Zones.Contains)) Prove(day.Day);
            if (day.Day < silentFrom || !facts.XpLinesSeen) continue;
            foreach (var k in day.Kills.Where(k => k.Level == fromCap))
            {
                if (!k.Xp) { if (++run >= SilentRun && !silent) { silent = true; silentDay = day.Day; } }
                else run = 0;   // an XP line at the old cap is no proof: a relevel, or a swap to a loadout whose bar isn't full, earns them again
            }
        }
        if (proof is { } d2) return new(e.Name, true, d2, silentDay is { } s && s <= d2);
        return silent ? new(e.Name, false, e.From) : null;
    }
}
