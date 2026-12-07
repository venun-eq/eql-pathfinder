using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// How many of Campaign's runs fit before the next cap's day (docs/specs/campaign-cap-deadline.md). <paramref name="State"/>:
/// "count" (<see cref="Count"/> runs fit at <see cref="Rate"/> hours a day), "nohours" (no relevel finished with the log on) or
/// "norate" (no releveling lately: <see cref="RunHours"/> is what the next run takes). <see cref="LevelingHours"/>: the hours left on the run leveling now.
/// <paramref name="Day"/> and <paramref name="OldCap"/>: the next cap's day and the cap before it.
/// </summary>
public sealed record CapDeadline(string State, string Expansion, string Day, int OldCap, int NewCap)
{
    public int? Count { get; init; }
    public double? Rate { get; init; }
    public double? RunHours { get; init; }
    public double? LevelingHours { get; init; }
    /// <summary>The days the rate looks back (<see cref="Samples.RateWindowDays"/>): the page says them, it never holds the number.</summary>
    public int Days { get; init; } = Samples.RateWindowDays;
    /// <summary>The number of the last run that fits (the leveling run counts as one); null when none fits.</summary>
    public int? LastRun { get; init; }
}

public static class CapDeadlines
{
    /// <summary>
    /// The count, or null when there is nothing to say: a non-buyer, no next cap or its day come, no run left, or every run left fits.
    /// Hours to spend = the rate × the days to the next cap's day; the runs are walked in order, the leveling one first.
    /// </summary>
    public static CapDeadline? Of(IReadOnlyList<Expansion> list, DateTime now, int cap, IReadOnlyList<CampaignRun> runs, IReadOnlyList<Journey> journeys, DateTime? logStart, Func<double?>? typicalUnit = null)
    {
        if (CapFills.NextCap(list, now, cap) is not { } next || next.Owning == Owning.NotOwned) return null;
        var left = runs.Where(r => r.State == "leveling" || r.ToPlay).OrderBy(r => r.State == "leveling" ? 0 : 1).ThenBy(r => r.N).ToList();
        if (left.Count == 0) return null;
        var day = next.From.ToString("yyyy-MM-dd");
        var head = new CapDeadline("nohours", next.Name, day, cap, next.LevelCap);
        // the typical relevel is linear in the XP to level: one race at 1.0, then each run's XP times it
        // on the beta the unit is the sum of typical at every level (relevel-race-by-levels), not the typical of whole relevels
        double? unit = typicalUnit != null ? typicalUnit() : JourneyRace.All(journeys, cap, 1.0).TypicalHours;
        double? Typical(CampaignRun r) => unit * r.Xp;
        if (unit is null) return head;
        var first = left.FirstOrDefault(r => r.State != "leveling") ?? left[0];
        if (Rate(journeys, logStart, now) is not { } used || Math.Round(used.PerDay, 1) <= 0) return head with { State = "norate", RunHours = Typical(first) };
        var rate = used.PerDay;
        double budget = rate * (next.From - now).TotalDays, spent = 0;
        int count = 0;
        foreach (var r in left)
        {
            spent += r.State == "leveling" && r.EtaHours is { } eta ? eta : Typical(r) ?? 0;
            if (spent > budget) break;
            count++;
        }
        if (count == left.Count) return null;
        return head with { State = "count", Count = count, Rate = rate, Days = used.Days, LastRun = count > 0 ? left[count - 1].N : null, RunHours = Typical(first), LevelingHours = left[0].State == "leveling" ? left[0].EtaHours : null };
    }

    /// <summary>
    /// Releveling hours a day: the active hours of the relevels inside the last <see cref="Samples.RateWindowDays"/> days (a relevel
    /// counts for the share of its days inside), over those days or the days since the log began when fewer. Farming at the cap isn't counted.
    /// Returns the rate and the days it was taken over, rounded. Null under <see cref="Samples.MinRateLogDays"/> days of log or with no releveling in the window.
    /// </summary>
    public static (double PerDay, int Days)? Rate(IReadOnlyList<Journey> journeys, DateTime? logStart, DateTime now)
    {
        double days = Math.Min(Samples.RateWindowDays, logStart is { } s ? (now - s).TotalDays : 0);
        if (days < Samples.MinRateLogDays) return null;
        var from = now.AddDays(-days);
        double hours = 0;
        foreach (var j in journeys)
        {
            double span = (j.End - j.Start).TotalHours;
            if (span <= 0) { if (j.Start >= from && j.Start <= now) hours += j.ActiveHours; continue; }
            double inside = (Min(j.End, now) - Max(j.Start, from)).TotalHours;
            if (inside > 0) hours += j.ActiveHours * Math.Min(1, inside / span);
        }
        return hours > 0 ? (hours / days, (int)Math.Round(days)) : null;
    }

    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;
}
