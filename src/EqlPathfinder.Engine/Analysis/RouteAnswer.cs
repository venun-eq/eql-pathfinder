using System.Globalization;
using EqlPathfinder.Engine.Model;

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
    /// <summary>A try's levels/h and Major-eq/h are a rough guess: shown with "≈", as its time is.</summary>
    public bool RatesRough { get; init; }
    /// <summary>A run worth its whole level: it plays that level (<see cref="To"/> is the next), and a strip draws it over the level like a leg.</summary>
    public bool Whole { get; init; }
    /// <summary>What the stop rests on, in counts (null on a token run and a try, which keep their own words).</summary>
    public StopWhy? Why { get; init; }
    /// <summary>The best way through this stop's levels without its place (null: your visits back it, it is pinned, a try or a run, or no other place has numbers).</summary>
    public NextBest? NextBest => NextBestOf?.Invoke();
    internal Func<NextBest?>? NextBestOf { get; init; }
    /// <summary>The matrix's own answer for this stop (<see cref="CrawlMatrix.For"/>; a token run's is its one run); null on a hunt and where it gives none.</summary>
    public CrawlCount? Count { get; init; }
    /// <summary>Where the stop starts: the bar's own fraction on the first stop, else the last stop's <see cref="ReachesAt"/>.</summary>
    public double FromAt { get; init; }
    /// <summary>Where the stop's count may safely end (<c>Count.ReachesMost[High - 1]</c>); <see cref="To"/> on a hunt and where there is no count.</summary>
    public double ReachesAt { get; init; }
    /// <summary>An open-world stop: no count, a time.</summary>
    public bool Hunt { get; init; }
    /// <summary>The count is shown with "≈": other difficulty, one run, shared or far clear.</summary>
    public bool Guess { get; init; }
    /// <summary>The counted crawls are none of them the asked trio's.</summary>
    public bool ByOthers { get; init; }
    /// <summary>The stop's second line, worked out by <see cref="StopWords"/> from its own fields (a hunt: its hunts, else its why); null where it has no count and is no hunt.</summary>
    public string? SourceLine => Hunt ? StopWords.Hunt(Hunts?.Count, Hunts?.FromLevel, Hunts?.ToLevel, Why?.Long) : StopWords.Source(Count, ByOthers, Why?.Long);
    /// <summary>The count's (i) text (<see cref="StopWords.Long"/>); null where there is no count or only per-level numbers (nothing was counted to explain).</summary>
    public string? CountInfo => Count is { Low: not null } c ? StopWords.Long(c, RouteShape.BaseName(Place), From) : null;
    /// <summary>A hunt: the player's own open-world hunts in the zone its per-level time was made from, and the levels they were at; null on every other stop.</summary>
    public HuntFacts? Hunts { get; init; }
}

/// <summary>The hunts a hunt stop's per-level time rests on: how many of the player's own, and the lowest and highest level they were at.</summary>
public sealed record HuntFacts(int Count, int FromLevel, int ToLevel);

/// <summary>What the token's stops add to a route: its hours and Major-eq (signed; hours negative when a stop beats the leg it replaces) and the words for a card.</summary>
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
    /// <summary>The stops' hours (each a count's minutes / 60 where there is a count) and the travel between places: the one sum every page reads.</summary>
    public double Hours => Stops.Sum(s => s.Hours) + Route.TravelHours;
    internal CrawlMatrix? Matrix { get; init; }
    /// <summary>The route is empty because you have no finished crawl at any place and no shared or per-level source gives a stop.</summary>
    public bool NoCrawls => Stops.Count == 0 && !Inputs.Crawls.Any(f => f.Finished);
    /// <summary>The stops of <see cref="Card"/> (the route without the token's runs), counted as <see cref="Stops"/> are; the same list when there is no token.</summary>
    internal IReadOnlyList<RouteStop> CardStops { get; init; } = [];
    /// <summary>The card's hours: its stops' hours (a count's minutes / 60 where there is a count) and its travel.</summary>
    public double CardHours => CardStops.Sum(s => s.Hours) + Card.TravelHours;
    /// <summary>The card's hours to <see cref="CardReachesTo"/>, counted as <see cref="HoursToReach"/> counts the route's.</summary>
    public double CardHoursReaching(int to) => CardStops.Where(s => s.From < Card.ReachesTo(to) || Card.ReachesTo(to) >= to).Sum(s => s.Hours) + Card.TravelHoursReaching(to);
    /// <summary>The stops' Major-eq (a hunt that replaces a stop, or a stop dropped, changes it): the one sum every page reads.</summary>
    public double T5 => Stops.Sum(s => s.T5);
    /// <summary>The card's Major-eq, from its stops as <see cref="CardHours"/> is.</summary>
    public double CardT5 => CardStops.Sum(s => s.T5);
    /// <summary>A token chip's "+N min": its share of the counted token line (<see cref="Token"/>'s hours), in the solver's proportions between the places that cost time; null when the token costs no time. The chips add up to the card's token line.</summary>
    public double? TokenChipHours(TokenFit fit)
    {
        if (Token is not { Hours: > 0 } t) return null;
        var costly = Route.TokenFits.Where(f => f.ExtraHours > 0).ToList();
        if (costly.Count > 0) return fit.ExtraHours > 0 ? t.Hours * fit.ExtraHours / costly.Sum(f => f.ExtraHours) : null;
        var placed = Route.TokenFits.Where(f => f.Run != null).ToList();
        return placed.Contains(fit) ? t.Hours / placed.Count : null;
    }
    /// <summary>The card's Major-eq to <see cref="CardReachesTo"/>, counted as <see cref="CardHoursReaching"/> counts its hours.</summary>
    public double CardT5Reaching(int to) => CardStops.Where(s => s.From < Card.ReachesTo(to) || Card.ReachesTo(to) >= to).Sum(s => s.T5);
    /// <summary>The level after the last one played at D4 or above, in the route without the token's stops: where a row of Ask's table switches.</summary>
    public int? CardHighTo => Card.Plan.Steps.Where(st => st.Cell.Difficulty >= 4).Select(st => (int?)st.Level).Max() + 1;
    public string CardWords => RouteShape.RouteWords(Card.Plan.Steps, From, CardReachesTo, To);
    /// <summary>The level the card's hours (the route without the token's stops) reach.</summary>
    public int CardReachesTo => Card.ReachesTo(To);
    /// <summary>The route's hours to <see cref="ReachesTo"/>: what Home's "≈ 8 min to 25" says.</summary>
    public double HoursToReach => Stops.Where(s => s.From < ReachesTo || ReachesTo >= To).Sum(s => s.Hours) + Route.TravelHoursReaching(To);   // with no gap every stop counts, a token run at the cap included

    /// <summary>
    /// Runs left on the first stop, the one answer every page prints (count, minutes, <see cref="CrawlCount.Guess"/>): the matrix asked again from where the player stands (the bar);
    /// a token run's own one run; the stop's own count where the matrix has none from there. Null on a hunt, with no count, or with per-level numbers only.
    /// </summary>
    internal CrawlCount? RunsLeftNow()
    {
        if (Stops.FirstOrDefault() is not { Hunt: false, Count: { Source: not CrawlSource.PerLevel } own } s) return null;
        if (s.Run || Matrix == null) return own;
        var c = Matrix.For(new CrawlAsk(RouteAnswers.FactPlace(Inputs, s.Place), s.Difficulty, Inputs.From + Inputs.StartPercent / 100.0, s.To, Inputs.To, Inputs.RankFn(), Inputs.BaseCap, true));
        return c is { Source: not CrawlSource.PerLevel } ? c : own;
    }

    /// <summary>A box for each place in a row, in the order played (a leg that changes only the difficulty joins the one before it; a token run is a box on its tick, over its level when it plays that level whole); the travel is shared by the boxes after the first, so the boxes add up to <see cref="Hours"/>.</summary>
    public IReadOnlyList<StripBox> Strip
    {
        get
        {
            var boxes = new List<StripBox>();
            foreach (var s in Stops)
            {
                if (!s.Run && !s.Try && boxes.Count > 0 && boxes[^1] is { Run: false, Try: false } last && RouteShape.SamePlace(RouteShape.BaseName(last.Place), RouteShape.BaseName(s.Place)))
                    boxes[^1] = last with
                    {
                        To = s.To,
                        Hours = last.Hours + s.Hours,
                        Token = last.Token || s.Token,
                        Levels = (last.Levels ?? last.To - last.From) + s.LevelsPlayed,
                        Count = null,
                        Guess = last.Guess || s.Guess,
                        ByOthers = last.ByOthers || s.ByOthers,
                        RunsLow = last.RunsLow is { } lowA && s.Count?.Low is { } lowB ? lowA + lowB : null,
                        RunsHigh = last.RunsHigh is { } highA && s.Count?.High is { } highB ? highA + highB : null
                    };
                else boxes.Add(new StripBox(s.Place, s.From, s.To, s.Hours, s.Token, s.Run)
                {
                    Try = s.Try,
                    Know = s.Know,
                    Levels = s.Run ? null : s.LevelsPlayed,
                    Count = s.Count,
                    Hunt = s.Hunt,
                    Guess = s.Guess,
                    ByOthers = s.ByOthers,
                    RunsLow = s.Count?.Low,
                    RunsHigh = s.Count?.High
                });
                if (boxes[^1] is { Run: false, Try: false } b) boxes[^1] = Facted(b);
            }
            if (boxes.Count > 1)
                for (int i = 1; i < boxes.Count; i++) boxes[i] = boxes[i] with { Hours = boxes[i].Hours + Route.TravelHours / (boxes.Count - 1) };
            return boxes;
        }
    }

    /// <summary>
    /// The first two stops as played, none joined (the strip joins a place's difficulty change into one box): the moves the player makes first, each with its own minutes a level.
    /// Home's card, the overlay's Next and its waiting words read these; the second stop takes its share of the travel when it is at another place.
    /// </summary>
    public IReadOnlyList<StripBox> First
    {
        get
        {
            var strip = Strip;
            double travel = strip.Count > 1 ? Route.TravelHours / (strip.Count - 1) : 0;
            return Stops.Take(2).Select((s, i) => new StripBox(s.Place, s.From, s.To, s.Hours + (i == 1 && !RouteShape.SamePlace(RouteShape.BaseName(Stops[0].Place), RouteShape.BaseName(s.Place)) ? travel : 0), s.Token, s.Run)
            {
                Try = s.Try,
                Know = s.Know,
                Levels = s.Run ? null : s.LevelsPlayed,
                Why = s.Why,
                NextBestOf = s.NextBestOf,
                Count = s.Count,
                Hunt = s.Hunt,
                Guess = s.Guess,
                ByOthers = s.ByOthers,
                RunsLow = s.Count?.Low,
                RunsHigh = s.Count?.High,
                RunsLeft = i == 0 ? RunsLeftNow() : null
            }).ToList();
        }
    }

    internal StopFacts Facts { get; init; } = null!;

    /// <summary>A strip box with the reason and next best of the levels it covers, from the same facts as a stop.</summary>
    private StripBox Facted(StripBox b) => b with { Why = Facts?.WhyOf(b.Place, b.From, b.To), NextBestOf = () => Facts?.NextBestFor(b.From, b.To) };

    /// <summary>The strip's boxes after the places <see cref="First"/> names: the card's "and 1 more place".</summary>
    public int MoreAfterFirst => First.Count == 0 ? 0 : Strip.Count(b => b.From >= First[^1].To);

    /// <summary>The level the route's hours reach: the first level whose step up has no numbers yet (where the legs end), else where the route ends; "no hours yet" starts here too. <see cref="Hours"/> are the hours to here; every page that names the hours says "to" this.</summary>
    public int ReachesTo => Route.ReachesTo(To);

    /// <summary>The route as a curve of hours from now and level, from <c>(0, From)</c>: one point after each box.</summary>
    public IReadOnlyList<CurvePoint> Curve
    {
        get
        {
            var points = new List<CurvePoint> { new(0, From) };
            double h = 0;
            foreach (var b in Strip) { h += b.Hours; points.Add(new CurvePoint(Math.Round(h, 6), b.To)); }
            return points;
        }
    }

    /// <summary>The route ahead of a relevel that has played <paramref name="activeHours"/> so far.</summary>
    public RouteToGo Ahead(double activeHours)
    {
        var runs = new List<RouteRun>();
        foreach (var l in Stops.Where(s => s.To > s.From))   // the legs, and a run that plays its level whole
            if (runs.Count > 0 && runs[^1].Difficulty == l.Difficulty && runs[^1].To == l.From) runs[^1] = runs[^1] with { To = l.To };
            else runs.Add(new RouteRun(l.Difficulty, l.From, l.To));
        var gaps = Route.Plan.Gaps;
        return new RouteToGo(Choice == RoutePrefs.Row ? null : Name, Hours, T5, Stops, Strip, Curve.Select(p => p with { Hours = activeHours + p.Hours }).ToList(), runs,
            gaps.Count > 0 ? ReachesTo : null, gaps.Count > 0 ? gaps.Max() + 1 : null,
            Route.Plan.Steps.Where(s => s.Cell.OwnVisits == 0).Select(s => s.Level).ToList(), Route.MovesReaching(To), Inputs.TravelMinutes)
        { Try = Try, WorldLine = World?.RouteLine, First = First, ReachesTo = ReachesTo, More = MoreAfterFirst };
    }
}

/// <summary>The solve a player sees: pure, from <see cref="RouteInputs"/> alone. The only caller of <see cref="RouteModel"/>'s shaping for a route that is shown.</summary>
public static class RouteAnswers
{
    public static RouteAnswer RouteFor(RouteInputs inputs, string? key = null)
    {
        var strategy = RouteStrategies.Resolve(inputs);
        var matrix = CrawlMatrix.Of(inputs.Crawls);
        var model = new RouteModel(RouteModel.Repriced(inputs.Cells, matrix, inputs), inputs.XpValues(), inputs.Farmed.ToHashSet(), (inputs.From, inputs.StartPercent));
        var ask = strategy.Ask(inputs);
        RouteTry? tried = null;
        RouteWorld? world = null;
        ShapedRoute? balanced = null;
        RouteAsk? balancedAsk = null;
        // The solver weighs levels, the card shows counted runs: Fastest and Balanced count the other two ways' routes too (with this way's ask) and keep the best on this way's own measure (its own on a tie).
        // Every shown comparison (the card, a try's cost, See the world's Balanced) is made from this one choice.
        (ShapedRoute Shape, RouteAsk Used) Best(RouteAsk a)
        {
            var own = model.Shape(a);
            if (strategy.Word is not (RoutePrefs.Fastest or RoutePrefs.Balanced or RoutePrefs.SeeTheWorld)) return (own, a);
            double? v = RouteShape.ValueOfHour(a);
            double Measure(ShapedRoute r)
            {
                var (h, t5) = Counted(r, inputs, a, matrix, model);
                return v is { } value ? t5 - value * h : -h;
            }
            var kept = (Shape: own, Used: a);
            double best = Measure(own);
            foreach (var other in Enum.GetValues<RouteChoice>().Where(c => c != a.Choice))
            {
                var alt = a with { Choice = other };
                var shaped = model.Shape(alt);
                double m = Measure(shaped);
                if (m > best + 1e-9) { best = m; kept = (shaped, alt); }
            }
            return kept;
        }
        if (strategy.Word == RoutePrefs.SeeTheWorld)
        {
            balanced = Best(ask).Shape;
            balancedAsk = ask;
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
        var (card, shapedAsk) = world != null ? (model.Shape(ask), ask) : Best(ask);
        // A try's cost and See the world's difference are what the stops show (counted), however the solver weighed them; the try's draw limit stays the solver's decision.
        if (tried != null)
            tried = tried with { ExtraHours = Counted(card, inputs, ask, matrix, model).Hours - Counted(Best(ask with { Held = null }).Shape, inputs, ask with { Held = null }, matrix, model).Hours };
        if (world != null && balanced != null)
        {
            var (wh, wt) = Counted(card, inputs, ask, matrix, model);
            var (bh, bt) = Counted(balanced, inputs, balancedAsk!, matrix, model);
            world = world with { HoursVsBalanced = wh - bh, T5VsBalanced = wt - bt, VsBalanced = RouteExplore.VsWords(wh - bh, wt - bt) };
        }
        int needed = inputs.FitToken ? Math.Max(0, inputs.TokenNeeded - inputs.TokenDone) : 0;
        var route = needed > 0 ? model.Shape(shapedAsk with { TokenStillNeeded = needed }) : card;
        var code = RouteCode.Encode(new RoutePrefs
        {
            Choice = inputs.FastestFromHere ? RoutePrefs.Fastest : inputs.Choice,
            SwitchLevel = inputs.SwitchLevel,
            Pins = inputs.Pins.ToList(),
            FitToken = inputs.FitToken,
            Try = inputs.Try,
        });
        var facts = new StopFacts(model, ask, route, inputs.To);
        var stops = StopsOf(route, inputs, ask, tried, balanced, world, facts, matrix, model);
        // The card's own stops, counted the same way: its hours are the route's without the token's runs, from the one owner (Counted).
        var cardStops = needed > 0 ? StopsOf(card, inputs, ask, tried, balanced, world, null, matrix, model) : stops;
        TokenCost? token = null;
        string? switchWords = null;
        if (needed > 0 && inputs.TokenMissing.Count > 0)
        {
            double dh = stops.Sum(s => s.Hours) + route.TravelHours - (cardStops.Sum(s => s.Hours) + card.TravelHours), dt = stops.Sum(s => s.T5) - cardStops.Sum(s => s.T5);
            switchWords = RouteWords.SwitchWords(dh);
            if (RouteWords.TokenLine(dh, dt) is { } line) token = new TokenCost(dh, dt, line);
        }
        string name = strategy.Word == RoutePrefs.Row ? RouteShape.SwitchWords(inputs.SwitchLevel, inputs.From, inputs.To) : strategy.Name;
        return new RouteAnswer(key ?? inputs.Key, code, strategy.Word, name, inputs.FastestFromHere, inputs.From, inputs.To, inputs, ask, route, card,
            stops, token, switchWords)
        { Model = model, CardStops = cardStops, Try = tried, World = world, Facts = facts, Matrix = matrix };
    }

    /// <summary>A route's hours (travel included) and Major-eq as its stops show them: the one count every shown difference is made from.</summary>
    private static (double Hours, double T5) Counted(ShapedRoute r, RouteInputs inputs, RouteAsk ask, CrawlMatrix matrix, RouteModel model)
    {
        var st = StopsOf(r, inputs, ask, null, null, null, null, matrix, model);
        return (st.Sum(x => x.Hours) + r.TravelHours, st.Sum(x => x.T5));
    }

    /// <summary>A leg or a run, one stop each in the order played: a run sits on the tick of its level, before the leg that starts there (after the last leg at the ding).</summary>
    private static List<RouteStop> StopsOf(ShapedRoute route, RouteInputs inputs, RouteAsk ask, RouteTry? tried, ShapedRoute? balanced, RouteWorld? world, StopFacts? facts, CrawlMatrix matrix, RouteModel model)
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
        // A run that reaches a later level plays the levels up to it (the solve leaves their steps no share): its stop runs to the level it reaches, as a leg would.
        bool Whole(RouteCrawl r) => !r.Ding && r.Reaches > r.Level;
        RouteStop Run(RouteCrawl r) => new(r.Place, $"{RouteShape.BaseName(r.Place)} D{r.Difficulty}", r.Difficulty, r.Level, Whole(r) ? r.Reaches : r.Level, r.Hours, r.T5,
            r.Ding ? null : PerHour(r.Levels, r.Hours), PerHour(r.T5, r.Hours), true, Token(r.Place),
            route.Pins.Any(p => p.Run && RouteShape.SamePlace(p.Pin.Place, RouteShape.BaseName(r.Place))), r.Source, r.Levels, Whole(r) ? "" : RouteShape.ShareWords(r.Levels),
            RouteShape.RunLegWords(r, ask.BanksPastCap, inputs.To), r.Ding, RouteShape.RunAtWords(r.Level, r.Ding))
        { Count = r.Count, Whole = Whole(r), RatesRough = r.Source.StartsWith(RouteModel.BorrowedSource, StringComparison.Ordinal) };
        var stops = new List<RouteStop>();
        var waiting = route.Plan.Runs.OrderBy(r => r.Level).ToList();
        foreach (var l in route.Plan.Legs)
        {
            foreach (var r in waiting.Where(r => r.Level <= l.From).ToList()) { stops.Add(Run(r)); waiting.Remove(r); }
            stops.Add(Explore(Leg(l)));
        }
        stops.AddRange(waiting.Select(Run));
        // Each leg's reason and next best come from the one owner (StopFacts); a run and a try keep their own words.
        for (int i = 0; i < stops.Count; i++)
        {
            var st = stops[i];
            if (st.Run || st.Try) continue;
            if (facts != null) stops[i] = st with { Why = facts.WhyOf(st.Place, st.From, st.To), NextBestOf = () => facts.NextBestFor(st.From, st.To) };
        }
        Counted(stops, inputs, matrix, ask, model);
        facts?.Stops(stops);
        return stops;
    }

    /// <summary>
    /// An open-world stop for the levels of a dungeon stop, only where a zone's own per-level time there beats the stop (counted) on the way's measure (fewer hours for Fastest, more Major-eq for Most motes, the
    /// trade for Balanced); null with no zone that has numbers at every one of the levels, and for a pin, a try or a token place. Its hours are the zone's own minutes a level (your hunts within
    /// <see cref="PlaceLevels.Window"/> levels, else players who share) at the penalty, over the levels from <paramref name="start"/> to the stop's end; it ends on a whole level.
    /// </summary>
    private static RouteStop? HuntOver(RouteStop s, double start, RouteInputs inputs, RouteAsk ask, RouteModel model)
    {
        if (s.Try || s.Pinned || s.Token || s.Run || inputs.OwnHunts.Count + inputs.SharedHunts.Count == 0) return null;
        double? v = RouteShape.ValueOfHour(ask);
        double Score(double hours, double t5) => v is { } value ? t5 - value * hours : -hours;
        double best = Score(s.Hours, s.T5);
        RouteStop? found = null;
        int first = (int)Math.Floor(start + 1e-9);
        foreach (var zone in inputs.OwnHunts.Concat(inputs.SharedHunts).Select(z => z.Place).Distinct())
        {
            var own = inputs.OwnHunts.FirstOrDefault(z => z.Place == zone);
            var shared = inputs.SharedHunts.FirstOrDefault(z => z.Place == zone);
            double hours = 0, t5 = 0;
            bool ok = true, mine = false;
            int count = 0, lo = int.MaxValue, hi = 0;
            for (int L = first; L < s.To && ok; L++)
            {
                var own1 = ZoneGates.Open(zone, L) ? own?.Window(L) : null;
                var w = own1 ?? (ZoneGates.Open(zone, L) ? shared?.Window(L) : null);
                if (w is null) { ok = false; break; }
                double h = w.Minutes / 60 * model.PenaltyAt(L) * (L == first ? 1 - (start - first) : 1);
                hours += h; t5 += h * w.T5PerHour;
                if (own1 != null) { mine = true; count = Math.Max(count, own1.Visits); lo = Math.Min(lo, L); hi = Math.Max(hi, L); }
            }
            if (!ok || hours <= 0 || Score(hours, t5) <= best + 1e-12) continue;
            best = Score(hours, t5);
            double played = s.To - start;
            found = s with
            {
                Name = zone,
                Difficulty = 0,
                Hours = hours,
                T5 = t5,
                LevelsPerHour = played / hours,
                T5PerHour = t5 / hours,
                Source = mine ? "your hunts" : "players who share",
                LevelsPlayed = played,
                Share = "",
                Words = "",
                Why = null,
                NextBestOf = null,
                Count = null,
                Hunt = true,
                FromAt = start,
                ReachesAt = s.To,
                Guess = false,
                ByOthers = false,
                Hunts = new HuntFacts(mine ? count : 0, mine ? lo : first, mine ? hi : s.To),
            } with
            { Place = zone };
        }
        return found;
    }

    /// <summary>The game's name the crawls were kept under for a stop's place ("The Pit D1" -> "The Pit").</summary>
    internal static string FactPlace(RouteInputs inputs, string place) =>
        inputs.Crawls.Select(f => f.Place).FirstOrDefault(n => RouteShape.SamePlace(n, RouteShape.BaseName(place))) ?? RouteShape.BaseName(place);

    /// <summary>
    /// Each dungeon stop is the matrix's own answer for its place, difficulty and levels (<see cref="CrawlMatrix.For"/>), asked from where the stop before it ends: its hours are the count's
    /// minutes / 60, its reach the least-XP path's level after the High-th run. A token run's count is its one run. A stop that starts at or past its own end is dropped, never drawn as 0 runs.
    /// </summary>
    private static void Counted(List<RouteStop> stops, RouteInputs inputs, CrawlMatrix matrix, RouteAsk ask, RouteModel model)
    {
        var rank = inputs.RankFn();
        double at = inputs.From + inputs.StartPercent / 100.0;
        bool Own(CrawlCount c, string place) => !inputs.Crawls.Any(f => f.Finished && !f.Grouped && RouteShape.SamePlace(f.Place, RouteShape.BaseName(place)) && f.Difficulty == c.Difficulty
            && f.LevelStart >= c.FromLevel && f.LevelStart <= c.ToLevel && f.Trio == inputs.Trio);
        RouteStop With(RouteStop s, CrawlCount? c, double start, double hours, double reaches)
        {
            bool guess = c is { Guess: true };
            return s with
            {
                Count = c,
                FromAt = start,
                ReachesAt = reaches,
                Hours = hours,
                Guess = guess,
                ByOthers = c is { Difficulty: not null } && Own(c, s.Place),
                LevelsPerHour = s.Run ? s.LevelsPerHour : hours > 0 ? s.LevelsPlayed / hours : null,
                T5PerHour = hours > 0 ? s.T5 / hours : null,
            };
        }
        for (int i = 0; i < stops.Count; i++)
        {
            var s = stops[i];
            double start = Math.Max(at, s.From);
            if (s.Run)
            {
                double reach = s.Count is { ReachesMost.Count: > 0 } rc ? Math.Max(start, rc.ReachesMost[^1]) : start;
                stops[i] = With(s, s.Count, start, s.Count?.Minutes is { } m ? m / 60 : s.Hours, Math.Max(reach, s.Whole ? s.To : 0));
                at = stops[i].ReachesAt;
                continue;
            }
            if (Math.Floor(start + 1e-9) >= s.To) { stops.RemoveAt(i--); continue; }
            var c = matrix.For(new CrawlAsk(FactPlace(inputs, s.Place), s.Difficulty, start, s.To, inputs.To, rank, inputs.BaseCap, PerLevelKnown: true));
            double reaches = c is { High: > 0 } h && c.ReachesMost.Count >= h.High ? c.ReachesMost[h.High.Value - 1] : s.To;
            stops[i] = With(s, c, start, c?.Minutes is { } min ? min / 60 : s.Hours, reaches);
            if (HuntOver(stops[i], start, inputs, ask, model) is { } hunt) { stops[i] = hunt; reaches = hunt.ReachesAt; }
            at = reaches;
        }
    }
}

/// <summary>One of Ask's cards: its route without the token's stops, what it reads like and how it compares with Most motes.</summary>
public sealed record RouteCard(string Choice, RouteAnswer Answer, int? HighTo, string Words, string? Less)
{
    /// <summary>The route the card shows: its own, or for See the world reading as Balanced's route, the Balanced card shown (its try kept).</summary>
    public RouteAnswer ShownAnswer { get; init; } = Answer;
    public ShapedRoute Shown => ShownAnswer.Card;
    /// <summary>The shown route's counted hours to the level they reach.</summary>
    public double ShownHoursReaching => ShownAnswer.CardHoursReaching(Answer.To);
    /// <summary>The level the shown hours reach (the answer's end when numbers go all the way).</summary>
    public int ReachesTo => Shown.ReachesTo(Answer.To);
}

/// <summary>Like you play beside the cards: its hours and Major-eq, and "+1.5 h" over Fastest (null when it rounds to even or is quicker).</summary>
public sealed record RouteLike(double Hours, double T5, string? Price)
{
    /// <summary>The level its hours reach (null: the answer's end).</summary>
    public int? ReachesTo { get; init; }
}

/// <summary>The three cards side by side and the rows of the switch-level table, from the cards' answers (the same inputs, each choice's own): what compares them is worked out here.</summary>
public sealed record RouteCards(IReadOnlyList<RouteCard> Cards, IReadOnlyList<RouteRow> Rows, IReadOnlyDictionary<int, string> Tags)
{
    /// <summary>The fifth card, See the world, measured against Balanced (null when no answer was given for it).</summary>
    public RouteCard? World { get; init; }
    /// <summary>Like you play (null with no finished relevel): its card's hours and Major-eq and its price over Fastest, worked out here so no page subtracts.</summary>
    public RouteLike? Like { get; init; }

    public static RouteCards Of(IReadOnlyList<RouteAnswer> three, RouteAnswer? world = null, RouteAnswer? like = null)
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
            double h = most.CardHoursReaching(most.To) - a.CardHoursReaching(a.To);
            return a.Choice == RoutePrefs.MostMotes || h <= 0.05 ? null
                : $"{h.ToString("0.0", CultureInfo.InvariantCulture)} h and {Math.Round(most.CardT5Reaching(most.To) - a.CardT5Reaching(a.To))} Major-eq less than Most motes";
        }
        var cards = three.Select(a => new RouteCard(a.Choice, a, a.CardHighTo, words[a.Choice], Less(a))).ToList();
        // Each row of the switch-level table says which choice it is (the one that switches there); Balanced's own level gets a row when it isn't on a step of 5.
        var tags = new Dictionary<int, string>();
        foreach (var c in Enumerable.Reverse(cards)) tags[c.HighTo ?? balanced.From] = c.Choice;   // Fastest wins a shared level, then Balanced, then Most motes
        var rows = balanced.Model.Rows(balanced.From, balanced.To, also: balanced.CardHighTo is { } bal ? [bal] : null);
        var worldCard = world?.World is { } w
            ? new RouteCard(world.Choice, world, null, w.CardWords, w.Kind == "mix" ? RouteExplore.VsWords(world.CardHoursReaching(world.To) - balanced.CardHoursReaching(balanced.To), world.CardT5Reaching(world.To) - balanced.CardT5Reaching(balanced.To)) : null)
            { ShownAnswer = w.Kind == "mix" ? world : balanced }
            : null;
        RouteLike? likeCard = null;
        if (like != null)
        {
            double likeHours = like.CardHoursReaching(like.To), extra = likeHours - by[RoutePrefs.Fastest].CardHoursReaching(by[RoutePrefs.Fastest].To);
            int minutes = (int)Math.Round(extra * 60);
            likeCard = new RouteLike(likeHours, like.CardT5Reaching(like.To), minutes >= 1 ? "+" + RouteWords.Minutes(minutes) : null) { ReachesTo = like.CardReachesTo };
        }
        return new RouteCards(cards, rows, tags) { World = worldCard, Like = likeCard };
    }
}
