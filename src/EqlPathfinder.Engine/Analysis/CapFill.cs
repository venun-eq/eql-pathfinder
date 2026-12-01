using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// What Campaign does with a trio before the next cap's day, and how full the cap's bar is (docs/specs/fill-cap-bar-before-kunark.md).
/// <paramref name="Plan"/>: "levelsOn" (no run left for it), "next" (Campaign's next run), "later" or "none" (no campaign).
/// <paramref name="Run"/>: that run's number as pages show it. <paramref name="Cap"/> and <paramref name="Day"/>: the cap now and the day of the next one.
/// </summary>
public sealed record CapFill(string Plan, int? Run, int Cap, string Expansion, string? Day)
{
    /// <summary>Whether the player owns the next cap's expansion (kunark-owned-answer); with <see cref="Owning.NotOwned"/> the expansion is still named and <c>Day</c> is null.</summary>
    public Owning Owning { get; init; }
    /// <summary>Percent of the cap's bar filled since the trio's ding, at most 100; null when nothing was seen.</summary>
    public double? Bar { get; init; }
    /// <summary>The bar as the page shows it: "64%", "<1%", never "100%" (see <see cref="Full"/>); null with no bar.</summary>
    public string? BarWords { get; init; }
    /// <summary>The bar is full: more XP at the cap adds nothing to it.</summary>
    public bool Full { get; init; }
    /// <summary>The bar holds a completion XP no ding has sized.</summary>
    public bool Estimated { get; init; }
    /// <summary>The ding wasn't in the log: <see cref="Bar"/> is what the log saw, a floor.</summary>
    public bool Floor { get; init; }
    /// <summary>The route past the ding (<see cref="CapRoutes"/>): a trio still being played at the cap, or a levelling run's whole bar; null with none.</summary>
    public CapLeg? Leg { get; init; }
}

/// <summary>One History row as the bar needs it.</summary>
public sealed record CapBarRow(string? Trio, string Gain, double CapBar, bool Estimated, DateTime Start, DateTime? LostAt, DateTime? End = null)
{
    /// <summary>Where it was played, "Kedge Keep D0"; with its active minutes after the ding (a dinging visit counts only what followed it), its trio's XP multiplier then and its T5-eq: what the bar's route reads.</summary>
    public string? Place { get; init; }
    public string? Zone { get; init; }
    public int Difficulty { get; init; }
    public double Minutes { get; init; }
    public double Penalty { get; init; } = 1;
    public double T5 { get; init; }
}

public static class CapFills
{
    /// <summary>The first expansion after <paramref name="now"/> that raises the cap; null from its day, or when the list has none.</summary>
    public static Expansion? NextCap(IReadOnlyList<Expansion> list, DateTime now, int cap) =>
        list.Where(e => e.From > now && e.LevelCap > cap).OrderBy(e => e.From).FirstOrDefault();

    /// <summary>The plan's word for a trio, from the runs still to reincarnate; <paramref name="before"/> is added to run numbers.</summary>
    public static (string Plan, int? Run) PlanFor(string trioKey, IReadOnlyList<CampaignRun> runs, int before)
    {
        if (runs.Count == 0) return ("none", null);
        var mine = runs.Where(r => r.State is "next" or "planned" && ClassNames.TrioKey(r.Classes) == trioKey).OrderBy(r => r.N).ToList();
        if (mine.Count == 0) return ("levelsOn", null);
        var first = mine[0];
        return (first.State == "next" ? "next" : "later", first.N + before);
    }

    /// <summary>The trio's answer without a bar (a leveling run, Home's relevel); null with no next cap.</summary>
    public static CapFill? For(string trioKey, IReadOnlyList<CampaignRun> runs, int before, int cap, IReadOnlyList<Expansion> list, DateTime now)
    {
        if (NextCap(list, now, cap) is not { } next) return null;
        var (plan, run) = PlanFor(trioKey, runs, before);
        return new CapFill(plan, run, cap, next.Name, next.Owning == Owning.NotOwned ? null : next.From.ToString("yyyy-MM-dd")) { Owning = next.Owning };
    }

    /// <summary>The answer with its bar worked out: the words a page shows and whether it is full.</summary>
    public static CapFill WithBar(CapFill fill, (double? Bar, bool Estimated, bool Floor) b) => b.Bar is not { } bar ? fill
        : fill with { Bar = bar, Estimated = b.Estimated, Floor = b.Floor, Full = bar >= 100, BarWords = bar >= 100 ? "100%" : bar < 0.5 ? "<1%" : Math.Min(99, (int)Math.Round(bar, MidpointRounding.AwayFromZero)) + "%" };

    /// <summary>
    /// The bar the trio filled at the cap since its latest ding: kept rows that start at or after it, at most 100, null with nothing seen.
    /// The latest ding is the newest "ding" row, or a later done journey's end (<paramref name="dingsRead"/>); with neither, the log began
    /// after the ding and what it saw is a floor.
    /// </summary>
    public static (double? Bar, bool Estimated, bool Floor) Bar(IEnumerable<CapBarRow> rows, string trioKey, IEnumerable<DateTime> dingsRead)
    {
        var kept = Kept(rows, trioKey, dingsRead, out bool floor);
        if (kept.Count == 0) return (null, false, false);
        return (Math.Min(100, kept.Sum(r => r.CapBar)), kept.Any(r => r.Estimated), floor);
    }

    /// <summary>What the trio filled since its latest ding, by place in order: the strip's solid part, with the crawls and active hours behind it.</summary>
    public static CapSince Since(IEnumerable<CapBarRow> rows, string trioKey, IEnumerable<DateTime> dingsRead)
    {
        var kept = Kept(rows, trioKey, dingsRead, out _).OrderBy(r => r.Start).ToList();
        var parts = new List<CapPart>();
        foreach (var r in kept)
        {
            string place = r.Place ?? "?";
            if (parts.Count > 0 && parts[^1].Place == place) parts[^1] = parts[^1] with { Percent = parts[^1].Percent + r.CapBar, Crawls = parts[^1].Crawls + 1 };
            else parts.Add(new CapPart(place, r.CapBar, 1) { Zone = r.Zone ?? place, Difficulty = r.Difficulty });
        }
        return new CapSince(parts, kept.Count, kept.Sum(r => r.Minutes) / 60);
    }

    private static List<CapBarRow> Kept(IEnumerable<CapBarRow> rows, string trioKey, IEnumerable<DateTime> dingsRead, out bool floor)
    {
        var mine = rows.Where(r => r.Trio != null && ClassNames.TrioKey(r.Trio) == trioKey).ToList();
        var dingRow = mine.Where(r => r.Gain == "ding" && r.LostAt == null).OrderByDescending(r => r.Start).FirstOrDefault();
        var journeys = dingsRead.ToList();
        DateTime? journeyEnd = journeys.Count > 0 ? journeys.Max() : null;
        // A journey that ended inside the ding row's own visit is that ding; a later one is a newer ding the rows didn't see.
        DateTime? cutoff = dingRow != null && (journeyEnd == null || journeyEnd <= (dingRow.End ?? dingRow.Start)) ? dingRow.Start : journeyEnd;
        var kept = mine.Where(r => r.LostAt == null && r.Gain is "bar" or "ding" && r.CapBar > 0 && (cutoff == null || r.Start >= cutoff)).ToList();
        floor = cutoff == null;
        return kept;
    }
}
