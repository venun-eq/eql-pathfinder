using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Community;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Live;

public sealed partial class TrackerService
{
    /// <summary>The verdicts of the relevels History's rows judged, with what they were made from (the visits, the settings, the community file): replaced whole, never written to while a page builds.</summary>
    private (string? Stamp, IReadOnlyDictionary<string, TrioVerdict?> Verdicts) _trioVerdicts;

    /// <summary>
    /// History → Relevels' rows for the page, the beta's only (null off it): <see cref="ClassHistory"/> as words and pieces, with each relevel's kill speed over its own crawls
    /// and its race against your usual (docs/specs/relevel-history.md). Hours to go on the trio on now are Home's.
    /// </summary>
    private HistoryPage? ClassHistoryFor(IReadOnlyList<VisitStats> rows, IReadOnlyList<CampaignRun> runs, RoutePrefs? saved, bool routes)
    {
        if (!routes) return null;
        var h = ClassHistory(saved, routes);
        var byId = rows.GroupBy(r => r.Id).ToDictionary(g => g.Key, g => g.First());
        var relevels = TrioState().Relevels;
        _ = AskSegments();   // brings _askCache.Key up to date
        string stamp = $"{_askCache.Key}|{SettingsKey()}|{relevels.Count}";
        var made = _trioVerdicts.Stamp == stamp && _trioVerdicts.Verdicts.Count <= 400 ? new Dictionary<string, TrioVerdict?>(_trioVerdicts.Verdicts, StringComparer.Ordinal) : new Dictionary<string, TrioVerdict?>(StringComparer.Ordinal);
        TrioVerdict? Verdict(TrioRelevel r) => TrioVerdictOf(r, relevels, made);
        KillPace? Pace(TrioRelevel r) => KillSpeeds.Over(r.CrawlIds.Select(id => byId.GetValueOrDefault(id)).OfType<VisitStats>().ToList());
        var page = ClassHistoryPage.Of(h, Pace, Verdict, runs.Where(r => r.At != null).Select(r => r.At!.Value).ToList());
        _trioVerdicts = (stamp, made);
        return page;
    }

    /// <summary>
    /// One trio's relevel judged as Home judges the one on now: <see cref="LevelRaces.Of"/>'s <see cref="LevelRace.Verdict"/> against your usual from the relevels before it (docs/specs/typical-like-for-like.md),
    /// the one verdict Home's legend and History's race card say too. A finished relevel's answer is kept in <paramref name="made"/> until the visits or settings change; null when it has not climbed a level or no level it played has a usual.
    /// </summary>
    private TrioVerdict? TrioVerdictOf(TrioRelevel r, IReadOnlyList<TrioRelevel> relevels, Dictionary<string, TrioVerdict?> made)
    {
        var key = $"{r.Key}|{r.End.Ticks}|{r.CrawlIds.Count}|{r.To}";
        if (made.TryGetValue(key, out var kept)) return kept;
        TrioVerdict? answer = null;
        int index = relevels.ToList().FindIndex(x => x.Key == r.Key);
        if (index >= 0 && LevelRaces.Of(relevels, index, CapNow) is { Verdict: { } v } race)
        {
            // The blue line stops where it breaks: this chart draws one line, and never over a level that has no usual.
            var usual = race.Breaks.Count == 0 ? race.Typical : race.Typical.Where(p => p.Level <= race.Breaks[0].From).ToList();
            answer = new TrioVerdict(v.Way, v.AheadMinutes, v.Hours, v.UsualHours, usual);
        }
        made[key] = answer;
        return answer;
    }
}
