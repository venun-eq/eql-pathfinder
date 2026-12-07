using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Community;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Live;

/// <summary>What Home draws for the open relevel in the beta: each stretch against your usual, the route ahead, and whether play left the route.</summary>
public sealed record BandHome(int Level, int Cap, string Choice, BandVerdict Verdict, RouteToGo ToGo, OffRoute? OffRoute, IReadOnlyList<CurvePoint> UsualCurve);

public sealed partial class TrackerService
{
    /// <summary>
    /// The open relevel judged by <see cref="BandCompare"/> (docs/specs/compare-by-band.md): its closed crawls at the difficulty played, against
    /// your usual from every trio but this relevel's own crawls, blended with players who share, at this relevel's XP per level. 
    /// the answer for the choice in force (<see cref="RouteAnswer.Ahead"/>). Null with no open relevel or no crawl yet.
    /// </summary>
    /// <summary>Whether play with <paramref name="trio"/> at <paramref name="start"/> is the journey's own: its trio, from its reincarnation (30 s of slack). The one rule for Home's band and the try.</summary>
    private static bool OfJourney(Journey j, string? trio, DateTime start) => OfJourney(j.TrioKey, j.Reincarnated, trio, start);
    private static bool OfJourney(string trioKey, DateTime reincarnated, string? trio, DateTime start) => trio != null && ClassNames.TrioKey(trio) == trioKey && start >= reincarnated.AddSeconds(-30);

    /// <summary>
    /// The one judging of a relevel's crawls (docs/specs/one-relevel-number.md): against your usual from every trio but the relevel's own crawls (<paramref name="mine"/>), blended with
    /// players who share, at the relevel's XP per level. Home's open relevel and each History row call it, so the two can't say different things.
    /// </summary>
    private (BandVerdict Verdict, RouteModel Usual) JudgeAgainstUsual(IReadOnlyList<BandCrawl> crawls, Func<string?, DateTime, bool> mine, Xp xp, CommunityData? community)
    {
        var others = AskSegments().Segments.Where(x => !mine(x.Trio, x.Start));
        var own = Analysis.AskData.From(LevelingSegment.Filter(others, "instances", null), RouteAnalysis.FarmPatch, Now, onlyWithRate: true).PlacesSincePatch;
        var shared = community?.For("instances", "either", _options.FragmentValue)?.Ask.Places ?? [];
        var model = new RouteModel(RouteModel.Cells(own, shared), xp, _options.FarmDifficulties.ToHashSet());
        return (BandCompare.Judge(crawls, model, CapNow), model);
    }

    private BandHome? BandHomeFor(IReadOnlyList<Journey> journeys, HomeNow home, RouteAnswer answer, RoutePrefs? saved)
    {
        if (home.Now?.JourneyIndex is not { } ji || ji >= journeys.Count) return null;
        var j = journeys[ji];
        var o = _options;
        var pairs = Facts().Pairs;
        bool Mine(string? trio, DateTime start) => OfJourney(j, trio, start);
        var crawls = AllVisits().Where(v => v.Closed && v.Difficulty is not null && v.LevelStart is not null && v.LevelEnd is not null
                && Mine(pairs.GetValueOrDefault(v.Id).Trio, v.Start) && !v.PlayedOnACapLoadout(o.CapOn(v)))
            .OrderBy(v => v.Start)
            .Select(v => new BandCrawl(Short(v.BaseZone) + $" D{v.Difficulty}", v.Difficulty!.Value, v.LevelStart!.Value, v.LevelEnd!.Value,
                VisitStats.From(v, v.EndTime, o).ActiveMinutes, v.Start)).ToList();
        if (crawls.Count == 0) return null;

        var (verdict, model) = JudgeAgainstUsual(crawls, Mine, new Xp(L => j.XpAt(L)), CommunityForYou());
        var farmed = _options.FarmDifficulties.ToHashSet();

        int level = j.Level;
        // The route ahead and the difficulty the detector judges play against are the answer's (docs/specs/route-one-answer.md D5): Home sums nothing of its own.
        var byLevel = answer.Route.Plan.Steps.ToDictionary(s => s.Level, s => s.Cell.Difficulty);
        // Behind the level now (off-route-both-ways D1): the choice in force solved from the relevel's first crawl, through the answers' cache; it says what the choice says about those levels.
        int lowest = crawls.Min(c => c.LevelFrom);
        if (lowest < answer.From && lowest < answer.To)
            foreach (var step in AnswerOf(RouteInputsFor(saved, (lowest, answer.To))).Route.Plan.Steps.Where(s => s.Level < answer.From))
                byLevel.TryAdd(step.Level, step.Cell.Difficulty);
        return new BandHome(level, CapNow, answer.Choice, verdict, answer.Ahead(j.ActiveHours),
            SwitchDetector.Find(crawls, L => byLevel.TryGetValue(L, out var d) ? d : null, farmed), BandCompare.UsualCurve(verdict, model));
    }

}
