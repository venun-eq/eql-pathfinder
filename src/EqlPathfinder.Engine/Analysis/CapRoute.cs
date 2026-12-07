using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>One of your visits at the cap: its place with difficulty ("Kedge Keep D0"), active minutes, the percent of the bar it filled at <paramref name="Penalty"/> (the trio's XP multiplier then), and its Major-eq.</summary>
public sealed record CapVisit(string Place, double Minutes, double Bar, double Penalty, double T5)
{
    /// <summary>The place without its difficulty ("Kedge Keep") and the difficulty: the page never parses <see cref="Place"/>.</summary>
    public string Zone { get; init; } = Place;
    public int Difficulty { get; init; }
}

/// <summary>A place's rate at the cap: hours to fill a whole bar at rank 0 (the trio's own is this times its multiplier), Major-eq an hour, and the crawls behind them. Yours only: the shared file has no XP at 50.</summary>
public sealed record CapRate(string Place, int Difficulty, int Crawls, double HoursPerBar, double T5PerHour)
{
    public string Zone { get; init; } = Place;
}

/// <summary>
/// The route's leg past the ding (docs/specs/route-past-ding.md): where the choice fills 50's bar from <see cref="From"/> percent (null: nothing seen, no mark) and for how long.
/// <see cref="Hours"/> is null with <see cref="NoNumbers"/>; <see cref="AtMost"/> when the bar now is a floor or unseen; <see cref="Moves"/> are between places (a one-place leg has none).
/// </summary>
public sealed record CapLeg(string Choice, string? Place, int? Difficulty, double? Hours, bool AtMost, bool NoNumbers, double? From, int Crawls, string Source, int Moves, double MinutesPerMove)
{
    /// <summary>What was filled since the ding, for the strip's solid part (null on a relevel, whose bar starts empty).</summary>
    public CapSince? Since { get; init; }

    /// <summary>The place without its difficulty ("Kedge Keep"); <see cref="Place"/> has it.</summary>
    public string? Zone { get; init; }
}

/// <summary>What was filled at the cap since the ding: parts in order by place, the crawls and active hours.</summary>
public sealed record CapSince(IReadOnlyList<CapPart> Parts, int Crawls, double Hours);

/// <summary>A run of crawls at one place and difficulty: the percent of the bar they filled.</summary>
public sealed record CapPart(string Place, double Percent, int Crawls)
{
    public string Zone { get; init; } = Place;
    public int Difficulty { get; init; }
}

public static class CapRoutes
{
    /// <summary>A visit's active minutes below this is no rate (<see cref="Samples.MinActiveMinutes"/>).</summary>
    public static IReadOnlyList<CapRate> Rates(IEnumerable<CapVisit> visits) =>
        visits.Where(v => v.Bar > 0 && v.Minutes >= Samples.MinActiveMinutes && v.Penalty > 0).GroupBy(v => v.Place).Select(g =>
        {
            double minutes = g.Sum(v => v.Minutes), bars = g.Sum(v => v.Bar / 100 * v.Penalty);
            return new CapRate(g.Key, g.First().Difficulty, g.Count(), 1 / Tracking.Rates.PerHour(bars, minutes)!.Value, Tracking.Rates.PerHour(g.Sum(v => v.T5), minutes)!.Value) { Zone = g.First().Zone };
        }).OrderBy(r => r.Place, StringComparer.Ordinal).ToList();

    /// <summary>A trio that levels on keeps what a run after the ding gives toward the next cap (design.md rule 25): the token run is priced as the bar it fills.</summary>
    public static bool BanksPastCap(CapFill? fill) => fill?.Plan == "levelsOn";

    private static string Word(RouteChoice c) => c switch { RouteChoice.Fastest => "fastest", RouteChoice.MostMotes => "mostMotes", _ => "balanced" };

    /// <summary>The leg for a trio on now: none reincarnated next, with a full bar, or with no <see cref="CapFill"/>. Its bar is the fill's.</summary>
    public static CapLeg? Leg(CapFill? fill, RouteChoice choice, double farmRate, IReadOnlyList<CapRate> rates, double penalty, double minutesPerMove)
    {
        if (fill == null || fill.Plan == "next" || fill.Full || fill.Owning == Owning.NotOwned) return null;   // a non-buyer has no route past the ding
        return Build(choice, farmRate, rates, penalty, minutesPerMove, fill.Bar ?? 0, fill.Bar == null || fill.Floor, fill.Bar);
    }

    /// <summary>A relevel's line: the whole bar, from the ding, for a trio that levels on only.</summary>
    public static CapLeg? Relevel(CapFill? fill, RouteChoice choice, double farmRate, IReadOnlyList<CapRate> rates, double penalty, double minutesPerMove) =>
        fill is { Plan: "levelsOn", Owning: not Owning.NotOwned } ? Build(choice, farmRate, rates, penalty, minutesPerMove, 0, false, 0) : null;

    private static CapLeg Build(RouteChoice choice, double farmRate, IReadOnlyList<CapRate> rates, double penalty, double minutesPerMove, double barNow, bool atMost, double? mark)
    {
        var pool = rates.Any(r => r.Crawls >= RouteModel.ThinVisits) ? rates.Where(r => r.Crawls >= RouteModel.ThinVisits).ToList() : rates.ToList();
        double v = RouteModel.BalancedTimesFarmRate * farmRate;
        // The solver's rule for a level, over the bar: Fastest the fewest hours; Most motes the richest farm; Balanced the most Major-eq after charging each hour.
        var best = choice switch
        {
            RouteChoice.Fastest => pool.OrderBy(r => r.HoursPerBar).ThenByDescending(r => r.T5PerHour),
            RouteChoice.MostMotes => pool.OrderByDescending(r => r.T5PerHour).ThenBy(r => r.HoursPerBar),
            _ => pool.OrderByDescending(r => r.HoursPerBar * (r.T5PerHour - v)).ThenBy(r => r.HoursPerBar),
        };
        if (best.FirstOrDefault() is not { } pick)
            return new CapLeg(Word(choice), null, null, null, atMost, true, mark, 0, "your visits", 0, minutesPerMove);
        double hours = Math.Max(0, 100 - barNow) / 100 * pick.HoursPerBar * penalty;
        return new CapLeg(Word(choice), pick.Place, pick.Difficulty, hours, atMost, false, mark, pick.Crawls, "your visits", 0, minutesPerMove) { Zone = pick.Zone };
    }
}
