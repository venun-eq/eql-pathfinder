using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Model;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// Which places the overlay offers between crawls, with plain inputs and no service: Ask's data (the instance tables), the
/// level, the rates in use and the label of the place just played. <c>TrackerService</c> judges the last crawl, holds the
/// cache and calls these. Ask, Home and the overlay read the same tables, so they give one answer.
/// </summary>
internal static class NextRanking
{
    /// <summary>
    /// Farming: the best two places since the patch (fragments arrived with it) with at least 3 crawls; with none, the best two
    /// from before it. Levels an hour is for the XP your trio needs (<paramref name="xp"/>).
    /// </summary>
    public static List<NextOption> Farms(AskData d, int cap, double xp, string lastLabel)
    {
        var opts = Ask.Farms(d, cap, sincePatch: true, cap).Where(x => x.Crawls >= 3).Take(2).ToList();
        if (opts.Count == 0) opts = Ask.Farms(d, cap, sincePatch: false, cap).Where(x => x.Crawls >= 3).Take(2).ToList();
        return opts.Select(x => new NextOption(x.Place, x.LevelsPerHour / xp, x.T5PerHour, null, x.Crawls, null, x.Place == lastLabel, x.HighTierPerHour)).ToList();
    }

    /// <summary>
    /// Leveling at <paramref name="level"/>: the two best places open here with at least two visits behind them, ranked by cost
    /// against farming when <paramref name="motes"/> (the player is playing for motes), else by speed; the route Ask would take
    /// decides the first (it weighs changing place too); and where that route goes next when it changes place within 2 levels.
    /// The route's own stops (<paramref name="stops"/>, the route answer's) are shown with one visit behind them: the route used them.
    /// </summary>
    public static List<NextOption> Leveling(AskData d, int level, int cap, bool motes, double farmRate, Xp xp, string lastLabel, IReadOnlyList<(string Place, int From, string? Note)>? stops = null)
    {
        // The same place and difficulty, whether or not one carries "The" (the route answer's places and Ask's tables spell a zone either way).
        static bool Same(string a, string b) => a == b || (a.Length > 2 && b.Length > 2 && a[^2..] == b[^2..] && RouteShape.SamePlace(RouteShape.BaseName(a), RouteShape.BaseName(b)));
        // Each place open at this level, read as Ask reads it (with the levels beside it).
        NextOption? At(PlaceLevels p, int lv, int? from = null, int minVisits = 2)
        {
            if (!ZoneGates.Open(p.Place, lv) || p.Window(lv) is not { } w || w.Visits < minVisits) return null;
            double lph = 60 / (w.Minutes * xp.At(lv)), t5 = w.T5PerHour;
            return new NextOption(p.Place, lph, t5, RouteAnalysis.CostPerLevel(farmRate, t5, lph), w.Visits, from, from == null && p.Place == lastLabel);
        }
        var here = d.Places.Select(p => At(p, level)).OfType<NextOption>()
            .OrderBy(x => motes ? x.Cost ?? double.MaxValue : -x.LevelsPerHour).ToList();
        // The route's first two stops (the route answer's, on the beta), else the route Ask.Chain would take.
        var route = stops ?? Ask.Chain(d, level, Math.Min(cap, level + 6), motes, farmRate, xp).Legs.Select(l => (l.Place, l.From, (string?)null)).ToList();
        if (route.Count > 0 && here.FindIndex(x => Same(x.Label, route[0].Place)) is var i and > 0) { var first = here[i]; here.RemoveAt(i); here.Insert(0, first); }
        else if (stops != null && route.Count > 0 && here.FindIndex(x => Same(x.Label, route[0].Place)) < 0
            && d.Places.FirstOrDefault(p => Same(p.Place, route[0].Place)) is { } lead && At(lead, level, minVisits: 1) is { } leadOption)
            here.Insert(0, leadOption);
        var choices = here.Take(2).ToList();
        // A try or a place new to you says so beside its name (the route answer's words, never worked out here).
        for (int k = 0; k < choices.Count && stops != null; k++)
            if (stops.FirstOrDefault(st => st.Note != null && Same(choices[k].Label, st.Place)).Note is { } note) choices[k] = choices[k] with { Note = note };
        if (route.Count > 1 && route[1].From - level <= 2 && d.Places.FirstOrDefault(p => Same(p.Place, route[1].Place)) is { } nextPlace
            && At(nextPlace, route[1].From, route[1].From, stops != null ? 1 : 2) is { } up)
            choices.Add(stops?.FirstOrDefault(st => st.Note != null && Same(up.Label, st.Place)).Note is { } upNote ? up with { Note = upNote } : up);
        return choices;
    }
}
