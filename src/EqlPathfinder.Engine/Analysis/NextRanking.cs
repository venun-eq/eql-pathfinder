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
    /// With stops, only they are offered (its first, and its second within 2 levels), never a runner-up place between them.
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
        // On a route the overlay draws each option as a "then" leg, so it holds the route's stops only: a runner-up place
        // between them read as a stop Home and Ask never had ("Kedge D0 then Kedge D4 then Fear D0", 12-01). A leg draws no
        // number, so a stop new to you (no row in Ask's tables) is still a leg, with its note (`new to you · to 45`).
        if (stops != null)
        {
            NextOption Leg((string Place, int From, string? Note) st, int lv, int? from) =>
                (d.Places.FirstOrDefault(p => Same(p.Place, st.Place)) is { } p && At(p, lv, from, minVisits: 1) is { } known
                    ? known
                    : new NextOption(st.Place, 0, 0, null, 0, from, from == null && Same(st.Place, lastLabel)))
                with
                { Note = st.Note };
            var legs = new List<NextOption>();
            if (stops.Count > 0) legs.Add(Leg(stops[0], level, null));
            if (stops.Count > 1 && stops[1].From - level <= 2) legs.Add(Leg(stops[1], stops[1].From, stops[1].From));
            return legs;
        }
        var here = d.Places.Select(p => At(p, level)).OfType<NextOption>()
            .OrderBy(x => motes ? x.Cost ?? double.MaxValue : -x.LevelsPerHour).ToList();
        // Off a route: the route Ask.Chain would take decides the first, then the next best place.
        var route = Ask.Chain(d, level, Math.Min(cap, level + 6), motes, farmRate, xp).Legs.Select(l => (l.Place, l.From)).ToList();
        if (route.Count > 0 && here.FindIndex(x => Same(x.Label, route[0].Place)) is var i and > 0) { var first = here[i]; here.RemoveAt(i); here.Insert(0, first); }
        var choices = here.Take(2).ToList();
        if (route.Count > 1 && route[1].From - level <= 2 && d.Places.FirstOrDefault(p => Same(p.Place, route[1].Place)) is { } nextPlace
            && At(nextPlace, route[1].From, route[1].From) is { } up)
            choices.Add(up);
        return choices;
    }
}
