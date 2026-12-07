using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// Your usual Fight DPS at a place (docs/design.md rule 43): the median over your earlier runs there, at that difficulty, within
/// <see cref="FarmPace.LevelWindow"/> levels, any trio, solo and grouped apart, once <see cref="RunPace.MinRuns"/> have one. A visit counted the older way
/// (its logs gone) is in no one's usual. Never a verdict: History draws it as a tick.
/// </summary>
/// <param name="Dps">The usual; null while fewer than <see cref="RunPace.MinRuns"/> earlier runs have one.</param>
/// <param name="Runs">The earlier runs it is made of.</param>
/// <param name="Levels">The window it covers ("levels 36–40"), for the hover.</param>
public sealed record FightUsual(double? Dps, int Runs, string Levels)
{
    public static FightUsual? For(LevelingSegment run, IEnumerable<LevelingSegment> history)
    {
        if (run.LevelStart is not { } level) return null;
        var near = RunPace.SameEarlier(run, history).Where(h => h.FightDps != null && Math.Abs(h.LevelStart!.Value - level) <= FarmPace.LevelWindow).ToList();
        return new(near.Count >= RunPace.MinRuns ? RouteAnalysis.Median(near.Select(h => h.FightDps!.Value)) : null, near.Count, FarmPace.LevelsOf(level));
    }
}
