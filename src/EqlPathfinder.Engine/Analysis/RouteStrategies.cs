namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// One way to choose a route (docs/specs/route-one-answer.md D2): its saved word, its name, whether it is one of the cards always shown side by side,
/// whether the inputs let it be (<see cref="Ready"/>) and the question it asks the solver. A fourth choice is one entry here and its test: the solver,
/// the cards and the names read this list and switch on no word.
/// </summary>
public sealed record RouteStrategy(string Word, string Name, bool Card, Func<RouteInputs, bool> Ready, Func<RouteInputs, RouteAsk> Ask);

public static class RouteStrategies
{
    private static RouteAsk Plain(RouteInputs i, RouteChoice choice) => new(choice, i.FarmRate, i.From, i.To)
    {
        Pins = i.Pins,
        TokenPlaces = i.TokenMissing,
        MinutesPerMove = i.TravelMinutes,
        BanksPastCap = i.BanksPastCap,
    };

    public static readonly IReadOnlyList<RouteStrategy> All =
    [
        new(RoutePrefs.Fastest, "Fastest", true, _ => true, i => Plain(i, RouteChoice.Fastest)),
        new(RoutePrefs.Balanced, "Balanced", true, _ => true, i => Plain(i, RouteChoice.Balanced)),
        new(RoutePrefs.MostMotes, "Most motes", true, _ => true, i => Plain(i, RouteChoice.MostMotes)),
        new(RoutePrefs.LikeYouPlay, "Like you play", false, i => i.FinishedCount > 0,
            i => Plain(i, RouteChoice.Balanced) with { Played = RouteShape.LikeYouPlay(i.Finished) }),
        new(RoutePrefs.SeeTheWorld, "See the world", false, _ => true, i => Plain(i, RouteChoice.Balanced)),
        new(RoutePrefs.Row, "", false, i => i.SwitchLevel != null,
            i => Plain(i, RouteChoice.Fastest) with { SwitchLevel = i.SwitchLevel }),
    ];

    public static bool Known(string? word) => All.Any(s => s.Word == word);

    /// <summary>See the world: not one of the three cards (it is the fifth, priced against Balanced), asked of the same inputs.</summary>
    public static RouteStrategy World => All.First(s => s.Word == RoutePrefs.SeeTheWorld);

    /// <summary>The three cards always shown, in the order they are shown (Fastest, Balanced, Most motes).</summary>
    public static IEnumerable<RouteStrategy> Cards => All.Where(s => s.Card);

    /// <summary>The strategy a saved word reads as: its own when it is ready, else (and for a word this version doesn't know) Fastest.</summary>
    public static RouteStrategy Resolve(RouteInputs inputs) =>
        All.FirstOrDefault(s => s.Word == inputs.Choice && s.Ready(inputs)) ?? All.First(s => s.Word == RoutePrefs.Fastest);
}
