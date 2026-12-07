using System.Globalization;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>Help's worked example for routes (docs/specs/routes-help.md): Balanced's own test at the level where it turns, in the player's numbers.</summary>
internal static class RouteHelp
{
    /// <summary>No place has two difficulties in the levels ahead (a new character): nothing to compare yet.</summary>
    public const string NoDataYet = "No example yet: it needs a few crawls at two difficulties for the levels ahead.";
    /// <summary>There are two difficulties, but none is both harder and richer than the other: no trade to weigh.</summary>
    public const string NoTrade = "No example for the levels ahead: none has a harder difficulty that takes longer but earns more, so there's no trade to weigh.";
    /// <summary>There is a trade, but pins, token places, travel or a try shape Balanced's route more than it does: no level where the test and the card agree.</summary>
    public const string NoSimple = "Your pins, token places and travel shape this route more than the trade does, so there's no simple example.";

    /// <summary>
    /// "D4 at 40 earns 95 more Major-eq than D2 for each extra hour it takes. Balanced keeps D4 while that beats twice the farm rate (2 × 50 Major-eq/h = 100), so Balanced leaves D4 at 40."
    /// Balanced's route is the card's (<see cref="RouteCards"/>: its pins, token places, travel and try already in it): it leaves D4 at the level after its last
    /// step at D4 or above (<see cref="RouteAnswer.CardHighTo"/>), keeps it to the cap when that is the cap, or never uses it. The other difficulty is Balanced's pick at
    /// that level, else the quickest option there. Always a sentence: <see cref="NoDataYet"/>, <see cref="NoTrade"/> or <see cref="NoSimple"/> when there is nothing to say that is true.
    /// </summary>
    public static string Example(RouteModel model, RouteCards cards, double farmRate)
    {
        var bal = cards.Cards.FirstOrDefault(c => c.Choice == RoutePrefs.Balanced);
        if (bal == null) return NoDataYet;
        int from = bal.Answer.From, to = bal.Answer.To;
        var picks = bal.Answer.Card.Plan.Steps.ToDictionary(s => s.Level);
        if (from >= to || !picks.Keys.Any(l => model.StepsAt(l).Select(s => s.Cell.Difficulty).Distinct().Count() > 1)) return NoDataYet;
        RouteStep? High(int level) => model.StepsAt(level).Where(s => s.Cell.Difficulty == 4).OrderByDescending(s => s.T5).FirstOrDefault();
        var levels = picks.Keys.Order().ToList();
        bool leaves = bal.HighTo is { } h && h < to, keeps = bal.HighTo != null && !leaves;
        int preferred = leaves ? bal.HighTo!.Value : keeps ? levels[^1] : levels[0];
        double k = RouteModel.BalancedTimesFarmRate, exact = k * farmRate;
        bool sawTrade = false;
        // The level the route turns at first, then the nearest others: a sentence is only said where the test and the card agree.
        foreach (int level in levels.OrderBy(l => Math.Abs(l - preferred)).ThenBy(l => l))
        {
            if (High(level) is not { } high) continue;
            var card = picks[level];
            bool plays = card.Cell.Difficulty == high.Cell.Difficulty;
            var other = plays ? model.StepsAt(level).Where(s => s.Cell.Difficulty != high.Cell.Difficulty).OrderBy(s => s.Hours).FirstOrDefault() : card;
            if (other == null || high.Hours - other.Hours <= 1e-9 || high.T5 - other.T5 <= 1e-9) continue;
            sawTrade = true;
            double ratio = (high.T5 - other.T5) / (high.Hours - other.Hours);
            if (plays != ratio > exact) continue;
            string d = "D" + high.Cell.Difficulty, o = "D" + other.Cell.Difficulty;
            string times = k == 2 ? "twice" : k.ToString(CultureInfo.InvariantCulture) + " times";
            // Rounded numbers must read the way the test went: when they would not (or tie), ratio, rate and threshold show a decimal.
            double r = Math.Round(ratio), t = Math.Round(exact);
            bool decimals = plays ? r <= t : r >= t;
            string F(double v) => v.ToString(decimals ? "0.#" : "0", CultureInfo.InvariantCulture);
            string earns = decimals ? ratio.ToString("0.0", CultureInfo.InvariantCulture) : F(ratio);
            string end = level == preferred && keeps ? $"Balanced keeps {d} up to the cap"
                : level == preferred && leaves ? $"Balanced leaves {d} at {level}"
                : plays ? $"Balanced plays {d} at {level}" : $"at {level} Balanced plays {o} instead";
            string rate = F(decimals ? farmRate : Math.Round(farmRate)), shown = F(decimals ? exact : k * Math.Round(farmRate));
            return $"{d} at {level} earns {earns} more Major-eq than {o} for each extra hour it takes. Balanced keeps {d} while that beats {times} the farm rate ({k:0} × {rate} Major-eq/h = {shown}), so {end}.";
        }
        return sawTrade ? NoSimple : NoTrade;
    }
}
