using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// The matrix's facts, one per instance crawl, the one builder (docs/specs/crawl-matrix.md): the kills' percents turned into raw XP by
/// <see cref="XpBars"/> at the crawl's own XP penalty, plus its Reward Chest (measured when sized, else <see cref="XpBars.Fifth"/>'s estimate), and the
/// active minutes <see cref="ActiveTime"/> gives. Unfinished crawls are facts too (the matrix leaves them out), so a count of attempts can read them.
/// </summary>
public static class CrawlFacts
{
    public static List<CrawlFact> Of(PlayFacts facts, TrackerOptions o)
    {
        var all = new List<CrawlFact>();
        foreach (var v in facts.Visits)
        {
            if (v.OpenWorld || v.Difficulty is not { } d || v.LevelStart is not { } start || (v.Trio ?? facts.Trio(v.Id).Trio) is not { Length: > 0 } trio) continue;
            var rank = facts.RankByLevel(trio, v.Start, o);
            double Bar(int level) => XpBars.Bar(level) * Planner.XpMultiplier(rank(level));
            double raw = v.KillPercentByLevel.Sum(kv => kv.Value / 100 * Bar(kv.Key));
            int landing = v.LevelEnd ?? start;
            bool measured = v.Rewards.Count > 0 && v.Rewards.All(r => !r.Sizing && !r.Estimated && !r.Unknown && r.Share > 0);
            if (measured) raw += VisitStats.RewardsRaw(v, o, Bar, landing);
            else if (v.Completed) raw += XpBars.FifthRaw(v.KillPercentByLevel, Bar);
            all.Add(new CrawlFact(v.BaseZone, d, start, landing, v.Completed, PlayFacts.IsGrouped(facts.PartyShare(v.Id)), raw,
                ActiveTime.Minutes(v, o.IdleThresholdSeconds, v.EndTime), trio, v.Start));
        }
        return all;
    }
}
