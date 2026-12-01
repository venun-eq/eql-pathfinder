using System.Globalization;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>One stop of a route as played: a leg of levels or a token run (one finished crawl), with the rates a page draws as they are.</summary>
public sealed record RouteStop(string Place, string Name, int Difficulty, int From, int To, double Hours, double T5, double? LevelsPerHour, double? T5PerHour,
    bool Run, bool Token, bool Pinned, string Source, double LevelsPlayed, string Share, string Words, bool Ding, string? At)
{
    /// <summary>A try (<see cref="RouteTry"/>): "a try: 1 visit so far (players who share)" is <see cref="TryWords"/>, its price "≈ +6 min" <see cref="Price"/>.</summary>
    public bool Try { get; init; }
    public string? TryWords { get; init; }
    /// <summary>A try's price ("≈ +6 min"), or See the world's against Balanced's place ("+8 min against New Sebilis"); null when it adds nothing.</summary>
    public string? Price { get; init; }
    /// <summary>See the world: how well you know the place ("new to you", "been once", "been twice", "been 9 times"); null on every other choice.</summary>
    public string? Know { get; init; }
    /// <summary>See the world, a stretch where you know every place with numbers: "nothing newer to you has numbers here".</summary>
    public string? Note { get; init; }
    /// <summary>A try's levels/h and T5-eq/h are a rough guess: shown with "≈", as its time is.</summary>
    public bool RatesRough { get; init; }
}

/// <summary>What the token's stops add to a route: its hours and T5-eq (signed; hours negative when a stop beats the leg it replaces) and the words for a card.</summary>
public sealed record TokenCost(double Hours, double T5, string Line);

/// <summary>
/// The one answer for a set of <see cref="RouteInputs"/> (docs/specs/route-one-answer.md D5): the route with the token's stops (<see cref="Route"/>) and
/// without them (<see cref="Card"/>, what Ask's card shows), the stops in the order played, and what the token costs. Every page reads this.
/// </summary>
public sealed record RouteAnswer(string Key, string Code, string Choice, string Name, bool FastestFromHere, int From, int To, RouteInputs Inputs, RouteAsk Ask,
    ShapedRoute Route, ShapedRoute Card, IReadOnlyList<RouteStop> Stops, TokenCost? Token, string? SwitchWords)
{
    internal RouteModel Model { get; init; } = null!;
    /// <summary>The one try on the route (null: the switch is off, none was worth drawing, or this is See the world); every page reads this one.</summary>
    public RouteTry? Try { get; init; }
    /// <summary>See the world's facts (null on every other choice).</summary>
    public RouteWorld? World { get; init; }
    public double Hours => Route.Hours;
    public double T5 => Route.T5;
    /// <summary>The level after the last one played at D4 or above, in the route without the token's stops: where a row of Ask's table switches.</summary>
    public int? CardHighTo => Card.Plan.Steps.Where(st => st.Cell.Difficulty >= 4).Select(st => (int?)st.Level).Max() + 1;
    public string CardWords => RouteShape.RouteWords(Card.Plan.Steps, From, To);

    /// <summary>A box for each place in a row, in the order played (a leg that changes only the difficulty joins the one before it; a token run is a box on its tick); the travel is shared by the boxes after the first, so the boxes add up to <see cref="Hours"/>.</summary>
    public IReadOnlyList<StripBox> Strip
    {
        get
        {
            var boxes = new List<StripBox>();
            foreach (var s in Stops)
            {
                if (!s.Run && !s.Try && boxes.Count > 0 && boxes[^1] is { Run: false, Try: false } last && RouteShape.SamePlace(RouteShape.BaseName(last.Place), RouteShape.BaseName(s.Place)))
                    boxes[^1] = last with { To = s.To, Hours = last.Hours + s.Hours, Token = last.Token || s.Token };
                else boxes.Add(new StripBox(s.Place, s.From, s.To, s.Hours, s.Token, s.Run) { Try = s.Try, Know = s.Know });
            }
            if (boxes.Count > 1)
                for (int i = 1; i < boxes.Count; i++) boxes[i] = boxes[i] with { Hours = boxes[i].Hours + Route.TravelHours / (boxes.Count - 1) };
            return boxes;
        }
    }

    /// <summary>The route as a curve of hours from now and level, from <c>(0, From)</c>: one point after each box.</summary>
    public IReadOnlyList<CurvePoint> Curve
    {
        get
        {
            var points = new List<CurvePoint> { new(0, From) };
            double h = 0;
            foreach (var b in Strip) { h += b.Hours; points.Add(new CurvePoint(Math.Round(h, 6), b.Run ? b.From : b.To)); }
            return points;
        }
    }

    /// <summary>The route ahead of a relevel that has played <paramref name="activeHours"/> so far.</summary>
    public RouteToGo Ahead(double activeHours)
    {
        var legs = Route.Plan.Legs;
        var runs = new List<RouteRun>();
        foreach (var l in legs)
            if (runs.Count > 0 && runs[^1].Difficulty == l.Difficulty && runs[^1].To == l.From) runs[^1] = runs[^1] with { To = l.To };
            else runs.Add(new RouteRun(l.Difficulty, l.From, l.To));
        var gaps = Route.Plan.Gaps;
        return new RouteToGo(Choice == RoutePrefs.Row ? null : Name, Hours, T5, Stops, Strip, Curve.Select(p => p with { Hours = activeHours + p.Hours }).ToList(), runs,
            gaps.Count > 0 ? gaps.Min() + 1 : null, gaps.Count > 0 ? gaps.Max() + 1 : null,
            Route.Plan.Steps.Where(s => s.Cell.OwnVisits == 0).Select(s => s.Level).ToList(), Route.Moves, Inputs.TravelMinutes)
        { Try = Try, WorldLine = World?.RouteLine };
    }
}

/// <summary>The solve a player sees: pure, from <see cref="RouteInputs"/> alone. The only caller of <see cref="RouteModel"/>'s shaping for a route that is shown.</summary>
public static class RouteAnswers
{
    public static RouteAnswer RouteFor(RouteInputs inputs, string? key = null)
    {
        var strategy = RouteStrategies.Resolve(inputs);
        var model = new RouteModel(inputs.Cells, inputs.XpValues(), inputs.Farmed.ToHashSet());
        var ask = strategy.Ask(inputs);
        RouteTry? tried = null;
        RouteWorld? world = null;
        ShapedRoute? balanced = null;
        if (strategy.Word == RoutePrefs.SeeTheWorld)
        {
            balanced = model.Shape(ask);
            var (held, stretches) = RouteExplore.PickWorld(model, balanced, inputs);
            ask = ask with { Held = held };
            world = RouteExplore.WorldOf(model.Shape(ask), balanced, stretches, inputs.From, inputs.To);
        }
        else if (inputs.Try && inputs.TryHeld is { } h && inputs.From < inputs.To)
        {
            if (RouteExplore.HoldTry(model, h, inputs.From, inputs.To) is { } kept)
            {
                var withTry = ask with { Held = kept.Held };
                ask = withTry;
                tried = kept.Try with { ExtraHours = model.Shape(withTry).Hours - model.Shape(ask with { Held = null }).Hours };
            }
        }
        else if (inputs.Try && !inputs.TryPlayed && inputs.From < inputs.To)
        {
            var plain = model.Shape(ask);
            if (RouteExplore.DrawTry(model, ask, plain, inputs) is { } drawn)
            {
                var withTry = ask with { Held = drawn.Held };
                double extra = model.Shape(withTry).Hours - plain.Hours;
                double limit = (ask.Choice == RouteChoice.Fastest ? RouteExplore.TryMinutesFastest : RouteExplore.TryMinutes) / 60;
                if (extra <= limit + 1e-9) { ask = withTry; tried = drawn.Try with { ExtraHours = extra }; }
            }
        }
        var card = model.Shape(ask);
        int needed = inputs.FitToken ? Math.Max(0, inputs.TokenNeeded - inputs.TokenDone) : 0;
        var route = needed > 0 ? model.Shape(ask with { TokenStillNeeded = needed }) : card;
        TokenCost? token = null;
        string? switchWords = null;
        if (needed > 0 && inputs.TokenMissing.Count > 0)
        {
            double dh = route.Hours - card.Hours, dt = route.T5 - card.T5;
            switchWords = RouteWords.SwitchWords(dh);
            if (RouteWords.TokenLine(dh, dt) is { } line) token = new TokenCost(dh, dt, line);
        }
        var code = RouteCode.Encode(new RoutePrefs
        {
            Choice = inputs.FastestFromHere ? RoutePrefs.Fastest : inputs.Choice,
            SwitchLevel = inputs.SwitchLevel,
            Pins = inputs.Pins.ToList(),
            FitToken = inputs.FitToken,
            Try = inputs.Try,
        });
        string name = strategy.Word == RoutePrefs.Row ? RouteShape.SwitchWords(inputs.SwitchLevel, inputs.From, inputs.To) : strategy.Name;
        return new RouteAnswer(key ?? inputs.Key, code, strategy.Word, name, inputs.FastestFromHere, inputs.From, inputs.To, inputs, ask, route, card,
            StopsOf(route, inputs, ask, tried, balanced, world), token, switchWords)
        { Model = model, Try = tried, World = world };
    }

    /// <summary>A leg or a run, one stop each in the order played: a run sits on the tick of its level, before the leg that starts there (after the last leg at the ding).</summary>
    private static List<RouteStop> StopsOf(ShapedRoute route, RouteInputs inputs, RouteAsk ask, RouteTry? tried, ShapedRoute? balanced, RouteWorld? world)
    {
        var balancedAt = balanced?.Plan.Steps.ToDictionary(s => s.Level);
        var mineAt = route.Plan.Steps.ToDictionary(s => s.Level);
        RouteStop Explore(RouteStop s)
        {
            if (tried != null && s.Place == tried.Place && s.From < tried.To && tried.From < s.To)
                return s with { Try = true, TryWords = tried.Words, Price = tried.Price, RatesRough = true };
            if (world == null || balancedAt == null) return s;
            var levels = Enumerable.Range(s.From, s.To - s.From).ToList();
            string? price = null;
            if (levels.All(balancedAt.ContainsKey) && balancedAt[s.From].Cell.Place != s.Place)
            {
                long m = (long)Math.Round((levels.Sum(l => mineAt[l].Hours) - levels.Sum(l => balancedAt[l].Hours)) * 60);
                if (m != 0) price = $"{(m > 0 ? "+" : "−")}{Math.Abs(m)} min against {RouteShape.BaseName(balancedAt[s.From].Cell.Place)}";
            }
            return s with
            {
                Know = RouteExplore.KnowWords(levels.Max(l => mineAt[l].Cell.OwnVisits)),
                Price = price,
                Note = world.Stretches.Any(t => t.Known && t.From <= s.From && s.From < t.To) ? "nothing newer to you has numbers here" : null,
            };
        }
        var landed = route.Pins.Where(p => p.From != null && !p.Run).ToList();
        bool Token(string place) => inputs.TokenMissing.Any(m => RouteShape.SamePlace(m, RouteShape.BaseName(place)));
        double? PerHour(double v, double hours) => hours > 0 ? v / hours : null;
        RouteStop Leg(RouteLeg l) => new(l.Place, $"{RouteShape.BaseName(l.Place)} D{l.Difficulty}", l.Difficulty, l.From, l.To, l.Hours, l.T5,
            PerHour(l.LevelsPlayed, l.Hours), PerHour(l.T5, l.Hours), false, Token(l.Place), landed.Any(p => p.From == l.From && p.To == l.To), l.Source, l.LevelsPlayed, "", "", false, null);
        RouteStop Run(RouteCrawl r) => new(r.Place, $"{RouteShape.BaseName(r.Place)} D{r.Difficulty}", r.Difficulty, r.Level, r.Level, r.Hours, r.T5,
            r.Ding ? null : PerHour(r.Levels, r.Hours), PerHour(r.T5, r.Hours), true, Token(r.Place),
            route.Pins.Any(p => p.Run && RouteShape.SamePlace(p.Pin.Place, RouteShape.BaseName(r.Place))), r.Source, r.Levels, RouteShape.ShareWords(r.Levels),
            RouteShape.RunLegWords(r, ask.BanksPastCap, inputs.To), r.Ding, RouteShape.RunAtWords(r.Level, r.Ding));
        var stops = new List<RouteStop>();
        var waiting = route.Plan.Runs.OrderBy(r => r.Level).ToList();
        foreach (var l in route.Plan.Legs)
        {
            foreach (var r in waiting.Where(r => r.Level <= l.From).ToList()) { stops.Add(Run(r)); waiting.Remove(r); }
            stops.Add(Explore(Leg(l)));
        }
        stops.AddRange(waiting.Select(Run));
        return stops;
    }
}

/// <summary>One of Ask's cards: its route without the token's stops, what it reads like and how it compares with Most motes.</summary>
public sealed record RouteCard(string Choice, RouteAnswer Answer, int? HighTo, string Words, string? Less)
{
    /// <summary>The route the card shows: its own, or for See the world reading as Balanced's route, the Balanced card shown (its try kept).</summary>
    public ShapedRoute Shown { get; init; } = Answer.Card;
}

/// <summary>The three cards side by side and the rows of the switch-level table, from the cards' answers (the same inputs, each choice's own): what compares them is worked out here.</summary>
public sealed record RouteCards(IReadOnlyList<RouteCard> Cards, IReadOnlyList<RouteRow> Rows, IReadOnlyDictionary<int, string> Tags)
{
    /// <summary>The fifth card, See the world, measured against Balanced (null when no answer was given for it).</summary>
    public RouteCard? World { get; init; }

    public static RouteCards Of(IReadOnlyList<RouteAnswer> three, RouteAnswer? world = null)
    {
        var by = three.ToDictionary(a => a.Choice);
        var most = by[RoutePrefs.MostMotes];
        var balanced = by[RoutePrefs.Balanced];
        var words = three.ToDictionary(a => a.Choice, a => a.CardWords);
        // Balanced reading the same as Most motes (D4 throughout at other places): say where it plays quicker places.
        if (words[RoutePrefs.Balanced] == words[RoutePrefs.MostMotes])
            words[RoutePrefs.Balanced] = RouteShape.WordsWhereItDiffers(words[RoutePrefs.Balanced], balanced.Card.Plan.Steps, most.Card.Plan.Steps);
        string? Less(RouteAnswer a)
        {
            double h = most.Card.Hours - a.Card.Hours;
            return a.Choice == RoutePrefs.MostMotes || h <= 0.05 ? null
                : $"{h.ToString("0.0", CultureInfo.InvariantCulture)} h and {Math.Round(most.Card.T5 - a.Card.T5)} T5-eq less than Most motes";
        }
        var cards = three.Select(a => new RouteCard(a.Choice, a, a.CardHighTo, words[a.Choice], Less(a))).ToList();
        // Each row of the switch-level table says which choice it is (the one that switches there); Balanced's own level gets a row when it isn't on a step of 5.
        var tags = new Dictionary<int, string>();
        foreach (var c in cards) tags[c.HighTo ?? balanced.From] = c.Choice;
        var rows = balanced.Model.Rows(balanced.From, balanced.To, also: balanced.CardHighTo is { } bal ? [bal] : null);
        var worldCard = world?.World is { } w
            ? new RouteCard(world.Choice, world, null, w.CardWords, w.Kind == "mix" ? RouteExplore.VsWords(world.Card.Hours - balanced.Card.Hours, world.Card.T5 - balanced.Card.T5) : null)
            { Shown = w.Kind == "mix" ? world.Card : balanced.Card }
            : null;
        return new RouteCards(cards, rows, tags) { World = worldCard };
    }
}
