using EqlPathfinder.Engine.Community;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>How a visit is judged (<see cref="VisitKinds"/>): its kind, and the verdict that kind gets.</summary>
public sealed record Verdict(string Kind, RunPace? Pace, PlaceCheck? Place, FarmPace? Farm, string? NotClear = null, LevelsToo? Levels = null);

/// <summary>The leveling verdict a farmed or grouped visit below the cap carries beside its Major-eq/h one (rule 19, beta): kept apart from <see cref="Verdict.Pace"/>, so the Kill speed tile and a relevel's own pace read what they always did.</summary>
public sealed record LevelsToo(RunPace Pace, PlaceCheck? Place);

/// <summary>
/// The step that combines the pure numbers into the verdicts players read, with plain inputs and no service: a leveling visit
/// like for like (<see cref="RunPace"/>) and whether another place at its difficulty was clearly better; a farming or grouped
/// one by Major-eq an hour (<see cref="FarmPace"/>); a raid by its boss; and a stop of consecutive farming visits whole.
/// <c>TrackerService</c> keeps the thread, the store and the caches and calls these.
/// </summary>
public static class Verdicts
{
    /// <summary>One visit's segment judged against the segments at its place and (for the place check) Ask's instance visits <paramref name="instances"/>. <paramref name="community"/> gives the shared view for solo or group (true), asked only when the visit has no usual of its own.</summary>
    public static Verdict Judge(LevelingSegment run, IReadOnlyList<LevelingSegment> instances, IReadOnlyList<LevelingSegment> here, IReadOnlyCollection<int> farmed, int cap,
        Func<bool, CommunityView?>? community = null) => Judge(run, instances, here, farmed, (_, _) => cap, community, false);

    /// <summary>The same, each visit read against the cap of its own day. <paramref name="levelsToo"/> forces the levels verdict beside Major-eq/h below the cap on or off; null follows the routes beta (History's rows). The live overlay asks for it always.</summary>
    public static Verdict Judge(LevelingSegment run, IReadOnlyList<LevelingSegment> instances, IReadOnlyList<LevelingSegment> here, IReadOnlyCollection<int> farmed, Tracking.TrackerOptions o,
        Func<bool, CommunityView?>? community = null, bool? levelsToo = null) => Judge(run, instances, here, farmed, o.CapOn, community, levelsToo ?? o.Routes);

    private static Verdict Judge(LevelingSegment run, IReadOnlyList<LevelingSegment> instances, IReadOnlyList<LevelingSegment> here, IReadOnlyCollection<int> farmed, Func<DateTime, int?, int> cap,
        Func<bool, CommunityView?>? community, bool levelsToo)
    {
        string kind = VisitKinds.Of(run, farmed, cap);
        if (VisitKinds.ByMotes(kind))
        {
            var farm = FarmPace.For(run, here.ToList(), farmed, cap);
            if (!levelsToo || run.Type == "open world" || run.LevelStart is not { } at || at >= cap(run.Start, at)) return new(kind, null, null, farm);
            // Below the cap the visit is also judged by levels an hour, against your usual at the same place and difficulty, whatever kind those visits were.
            var (p, pl, _) = LevelsOf(run, instances, here.Where(h => (h.LevelStart ?? 1) < cap(h.Start, h.LevelStart)).ToList(), community);
            return new(kind, null, null, farm, null, new LevelsToo(p, pl));
        }
        var (pace, place, notClear) = LevelsOf(run, instances, here.Where(h => VisitKinds.Of(h, farmed, cap) == VisitKinds.Leveling).ToList(), community);
        // Places compare at a difficulty: the open world is judged by its own visits to the zone, with no better-place chip.
        if (run.Type == "open world") (place, notClear) = (null, null);
        return new(kind, pace, place, null, notClear);
    }

    private static (RunPace Pace, PlaceCheck? Place, string? NotClear) LevelsOf(LevelingSegment run, IReadOnlyList<LevelingSegment> instances, List<LevelingSegment> usual, Func<bool, CommunityView?>? community)
    {
        int level = run.LevelStart ?? 1;
        var pace = RunPace.For(run, usual);
        // No usual of your own: what players who share do here, as context (solo against solo, group against group).
        if (pace.Verdict == "none" && community?.Invoke(run.Grouped) is { } view)
            pace = pace with { Others = OthersHere.At(view, run.Place, level, run.XpMultiplier) };
        // The place check is as of this visit's start: the places as the visits before it left them, so it never changes once the visit is over.
        var (place, notClear) = PlaceCheck.Of(AskData.PlacesAsOf(instances, run.Start, p => PlaceCheck.Alike(p, run.Place)), run.Place, level, run.XpMultiplier, ZoneGates.Open);
        return (pace, place, notClear);
    }

    /// <summary>Every closed crawl with a level judged, by visit id (History's).</summary>
    public static Dictionary<string, Verdict> JudgeAll(IEnumerable<LevelingSegment> segments, IReadOnlyList<LevelingSegment> instances,
        IReadOnlyDictionary<string, List<LevelingSegment>> byPlace, IReadOnlyCollection<int> farmed, Tracking.TrackerOptions o)
    {
        var map = new Dictionary<string, Verdict>();
        foreach (var run in segments)
            if (run.VisitId != null && (run.Type == "crawl" || IsKnownOpenWorld(run)) && run.LevelStart != null)
                map[run.VisitId] = Judge(run, instances, byPlace[run.Place], farmed, o);
        return map;
    }

    /// <summary>An open-world visit in a zone the log named: the unknown zone (a log turned on mid-hunt) is compared with nothing.</summary>
    public static bool IsKnownOpenWorld(LevelingSegment run) => run.Type == "open world" && run.Place != LevelingSegment.OpenPlace("");

    /// <summary>A visit's row with its verdict written in: a raid by its boss, otherwise the kind and what the kind carries.</summary>
    public static VisitStats Apply(VisitStats st, Verdict? j)
    {
        if (st.Raid) return st with { Kind = VisitKinds.Raid };
        if (j == null) return st;
        st = st with { Kind = j.Kind };
        if (j.Pace is { } p) st = st with
        {
            Pace = p.Verdict is "early" ? "none" : p.Verdict,
            KillSpeed = p.KillSpeed,
            XpVerdict = p.Xp,
            PlaceVerdict = j.Place?.Kind,
            BetterPlace = j.Place?.Better
        };
        if (j.Levels is { } l) st = st with { Leveled = new(l.Pace.Verdict is "early" ? "none" : l.Pace.Verdict, l.Pace.KillSpeed, l.Pace.Xp, l.Place?.Kind, l.Place?.Better) };
        if (j.Farm is { } f) st = st with { FarmVerdict = f.Verdict, FarmPct = f.Pct, FarmUsual = f.Usual, FarmRuns = f.Runs, FarmBasis = f.Basis, FarmLevels = f.Levels, FarmBand = f.Band };
        return st;
    }

    /// <summary>
    /// A stop is judged whole: consecutive visits (in time order) at one place and difficulty that were judged by motes, as one
    /// against the same usual. <paramref name="rows"/> are newest first, as History sends them; each row of a stop gets its <c>StopFarm</c>.
    /// </summary>
    public static void AssignStops(List<VisitStats> rows)
    {
        for (int i = rows.Count - 1; i >= 0;)
        {
            if (!(rows[i].Kind is { } k && VisitKinds.ByMotes(k))) { i--; continue; }
            int j = i;
            while (j - 1 >= 0 && rows[j - 1].Kind is { } k2 && VisitKinds.ByMotes(k2) && rows[j - 1].BaseZone == rows[i].BaseZone && rows[j - 1].Difficulty == rows[i].Difficulty) j--;
            var stop = FarmPace.ForStop(rows.GetRange(j, i - j + 1));
            for (int n = j; n <= i; n++) rows[n] = rows[n] with { StopFarm = stop };
            i = j - 1;
        }
    }
}
