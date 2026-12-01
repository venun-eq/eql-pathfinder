using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Live;

// docs/specs/route-past-ding.md: the route's leg past the ding. Worked out with Home's cap fill, kept for Ask's route (whose choice a draft changes).
public sealed partial class TrackerService
{
    /// <summary>What a leg is worked out from, as of the last page data: the fill (null off the beta or when nothing is answered), its mode and your rates at the cap.</summary>
    private sealed record CapLegInputs(CapFill Fill, string Mode, IReadOnlyList<CapRate> Rates, double Penalty, CapSince? Since);

    private CapLegInputs? _capLegInputs;

    /// <summary>The next cap's expansion is one the player has not bought (the answer's list says so): its name; null otherwise.</summary>
    private string? CapNotOwned => CapFills.NextCap(_options.Expansions, Now, CapNow) is { Owning: Owning.NotOwned } e ? e.Name : null;
    private bool _levelsOnNow;

    /// <summary>Whether Campaign plays the trio on now no more before the next cap's day, from the player's campaign: read by every route (<see cref="RouteAsk.BanksPastCap"/>), so every page prices a token run after the ding alike.</summary>
    private void NoteCampaign(CampaignPlan? campaign, PlannerInput? planner)
    {
        var s = _engine.State;
        _levelsOnNow = false;
        if (s.Trio == null) return;
        var view = CampaignData(campaign ?? new CampaignPlan(), Journeys(), (planner?.Roles) ?? new CampaignRoles(ClassRoles.DefaultCarries, true));
        _levelsOnNow = CapRoutes.BanksPastCap(CapFills.For(ClassNames.TrioKey(s.Trio), view.Runs, view.Before, CapNow, _options.Expansions, Now));
    }

    private static CapBarRow CapRowOf(VisitStats v) =>
        new(v.Trio, v.Gain, v.CapBar, v.RewardEstimated, v.Start, v.LostAt, v.End)
        {
            Place = LevelingSegment.PlaceName(v.BaseZone, v.Difficulty),
            Zone = v.BaseZone,
            Difficulty = v.Difficulty ?? 0,
            Minutes = Math.Max(0, v.ActiveMinutes - (v.Gain == "ding" ? v.DingMinutes ?? 0 : 0)),
            T5 = v.T5,
        };

    /// <summary>Your visits at the cap as rates: each visit's bar at rank 0 (its trio's count then).</summary>
    private IReadOnlyList<CapRate> CapRatesFrom(IEnumerable<VisitStats> rows)
    {
        var s = _engine.State;
        return CapRoutes.Rates(rows.Where(v => v.AtCap && v.Gain is "bar" or "lost" && v.Difficulty != null && v.Trio != null && Rates.Has(v.Completed, v.Kills)).Select(v =>
            new CapVisit(LevelingSegment.PlaceName(v.BaseZone, v.Difficulty), v.ActiveMinutes, v.CapBar, _options.XpAt(s.Roster, v.Trio!.Split('/'), CapNow, v.Start), v.T5) { Zone = v.BaseZone, Difficulty = v.Difficulty!.Value }));
    }

    private (RouteChoice Choice, double FarmRate, double Minutes) LegAsk(RouteAnswer a) => (a.Ask.Choice, a.Inputs.FarmRate, a.Inputs.TravelMinutes);

    private CapLeg? LegFor(CapLegInputs i, RouteChoice choice, double farmRate, double minutes) => i.Mode == "relevel"
        ? CapRoutes.Relevel(i.Fill, choice, farmRate, i.Rates, i.Penalty, minutes)
        : CapRoutes.Leg(i.Fill, choice, farmRate, i.Rates, i.Penalty, minutes) is { } l ? l with { Since = i.Since } : null;

    /// <summary>Ask's legs for the three choices, from the last page data's fill: the page picks the draft's.</summary>
    private object? CapLegsFor(RouteAnswer a)
    {
        if (_capLegInputs is not { } i) return null;
        CapLeg? At(RouteChoice c) => LegFor(i, c, a.Inputs.FarmRate, a.Inputs.TravelMinutes);
        return new { fastest = At(RouteChoice.Fastest), balanced = At(RouteChoice.Balanced), mostMotes = At(RouteChoice.MostMotes) };
    }
}
