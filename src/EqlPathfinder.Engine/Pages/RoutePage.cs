using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Pages;

/// <summary>The page data's <c>route</c> field and Ask's <c>routePreview</c> answer: the engine's answer copied field for field. It works nothing out (docs/specs/route-one-answer.md D2).</summary>
/// <summary>This relevel's "from here" as the page data carries it (docs/specs/off-route-both-ways.md D4): the word, the level it was picked at (null from before levels were saved) and the engine's words (<c>Most motes from 41</c>).</summary>
public sealed record RouteFromHereView(string Choice, int? Level, string Words);

public static class RoutePage
{
    /// <param name="savedChoice">What <c>choice</c> would be with no "from here"; <paramref name="savedName"/> its name; <paramref name="fromHere"/> this relevel's "from here", or null.</param>
    public static object Of(RouteAnswer a, RouteCards cards, bool neverChose, object? capLegs = null, string? savedChoice = null, string? savedName = null, RouteFromHereView? fromHere = null, int? savedSwitchLevel = null)
    {
        var i = a.Inputs;
        var route = a.Route;
        var noNumbers = ReincToken.NoNumbers(i.TokenMissing, i.Cells, a.From, a.To, Math.Max(0, i.TokenNeeded - i.TokenDone));
        var chips = i.TokenDonePlaces.Select(p => (Place: p, Done: true)).Concat(i.TokenMissing.Select(p => (Place: p, Done: false))).Select(c =>
        {
            var leg = c.Done ? null : route.Plan.Legs.FirstOrDefault(l => RouteShape.SamePlace(c.Place, RouteShape.BaseName(l.Place)));
            var fit = c.Done ? null : route.TokenFits.FirstOrDefault(f => RouteShape.SamePlace(f.Place, c.Place));
            var stop = c.Done ? null : a.Stops.Where(s => s.Token && RouteShape.SamePlace(c.Place, RouteShape.BaseName(s.Place))).OrderBy(s => s.Run ? 0 : 1).FirstOrDefault();
            var crawl = fit?.Run ?? (c.Done ? null : route.Plan.Runs.FirstOrDefault(r => RouteShape.SamePlace(c.Place, RouteShape.BaseName(r.Place))));
            return new
            {
                place = c.Place,
                @short = ReincToken.ShortName(c.Place),
                done = c.Done,
                pinned = !c.Done && i.Pins.Any(p => RouteShape.SamePlace(p.Place, c.Place)),
                noNumbers = noNumbers.Contains(c.Place),
                from = crawl == null ? leg?.From : null,
                to = crawl == null ? leg?.To : null,
                run = crawl != null,
                runWords = crawl == null ? null : RouteShape.RunAtWords(crawl.Level, crawl.Ding),
                count = stop?.Count,
                hours = stop?.Hours,
                sourceLine = stop?.SourceLine,
                extraHours = fit == null ? null : a.TokenChipHours(fit),
            };
        }).ToList();
        var (threshold, balancedWords) = RouteShape.BalancedPrice(i.FarmRate);
        return new
        {
            choice = a.Choice,
            name = a.Name,
            neverChose,
            switchLevel = i.SwitchLevel,
            finishedRelevels = i.FinishedCount,
            rank = i.Rank,
            capLegs,   // the leg past the ding for each choice (docs/specs/route-past-ding.md); null off a cap fill
            xpExtra = i.XpByLevel.Count > 0 ? (int)Math.Round((i.XpByLevel[0] - 1) * 100) : 0,
            from = a.From,
            to = a.To,
            hours = a.Hours,
            reachesTo = a.ReachesTo,
            t5 = a.T5,
            moves = route.MovesReaching(a.To),   // only the moves below the level the hours reach, as the hours are
            travelHours = route.TravelHoursReaching(a.To),
            savedChoice = savedChoice ?? a.Choice,
            savedName = savedName ?? a.Name,
            savedSwitchLevel = savedChoice == null ? i.SwitchLevel : savedSwitchLevel,
            fromHere,
            card = new { hours = a.CardHours, t5 = a.CardT5, token = a.Token?.Line },
            choices = cards.Cards.Select(c => new
            {
                choice = c.Choice,
                hours = c.ReachesTo > a.From ? c.Answer.CardHoursReaching(a.To) : (double?)null,   // no numbers at the first level ahead: no hours
                reachesTo = c.ReachesTo,
                t5 = c.Answer.CardT5Reaching(a.To),
                moves = c.Answer.Card.Moves,
                highTo = c.HighTo,
                words = c.Words,
                token = c.Answer.Token == null ? null : new { line = c.Answer.Token.Line, hours = c.Answer.Token.Hours, t5 = c.Answer.Token.T5 },
                less = c.Less,
            }).ToList(),
            rows = cards.Rows.Select(r => new
            {
                r.SwitchLevel,
                r.HighDifficulty,
                r.Hours,
                r.T5,
                r.LostPerHourSaved,
                name = RouteShape.RowName(r.SwitchLevel, a.From, a.To),
                choice = cards.Tags.TryGetValue(r.SwitchLevel, out var tag) ? tag : r.SwitchLevel >= a.To ? RoutePrefs.MostMotes : r.SwitchLevel <= a.From ? RoutePrefs.Fastest : null,
            }).ToList(),
            like = cards.Like is { } l ? new { choice = RoutePrefs.LikeYouPlay, hours = l.ReachesTo > a.From ? l.Hours : (double?)null, reachesTo = l.ReachesTo, t5 = l.T5, price = l.Price } : null,
            world = cards.World is { } w ? new
            {
                choice = w.Choice,
                hours = w.ReachesTo > a.From ? w.ShownHoursReaching : (double?)null,
                reachesTo = w.ReachesTo,
                t5 = w.ShownAnswer.CardT5Reaching(a.To),
                words = w.Words,
                less = w.Less,
                kind = w.Answer.World!.Kind,
            } : null,
            tryOn = i.Try,
            @try = a.Try == null ? null : new { a.Try.Place, a.Try.Name, a.Try.Range, a.Try.Words, a.Try.Price, a.Try.SwitchPrice, a.Try.Rough, a.Try.Visits },
            tryPrice = a.Try?.SwitchPrice,
            worldNow = a.World == null ? null : new { a.World.Kind, a.World.Why, a.World.RouteLine, a.World.VsBalanced },
            balanced = new { threshold, words = balancedWords },
            help = new { example = RouteHelp.Example(a.Model, cards, i.FarmRate) },
            maxPins = RoutePrefs.MaxPins,
            pinOptions = i.Cells.Where(c => !c.ClearOnly).GroupBy(c => RouteShape.BaseName(c.Place), StringComparer.OrdinalIgnoreCase).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
                .Select(g => new { place = g.Key, difficulties = g.Select(c => c.Difficulty).Distinct().Order().ToList() }).ToList(),
            farmRate = i.FarmRate,
            legs = a.Stops.Select(s => new
            {
                s.Place,
                s.Name,
                s.Difficulty,
                s.From,
                s.To,
                s.Hours,
                s.T5,
                s.LevelsPerHour,
                s.T5PerHour,
                s.Source,
                pinned = s.Pinned,
                token = s.Token,
                run = s.Run,
                whole = s.Whole,
                levelsPlayed = s.LevelsPlayed,
                share = s.Share,
                words = s.Words,
                ding = s.Ding,
                at = s.At,
                @try = s.Try,
                ratesRough = s.RatesRough,
                tryWords = s.TryWords,
                price = s.Price,
                know = s.Know,
                note = s.Note,
                why = s.Why?.Long,
                nextBest = s.NextBest?.Line,
                count = s.Count,
                fromAt = s.FromAt,
                reachesAt = s.ReachesAt,
                hunt = s.Hunt,
                guess = s.Guess,
                byOthers = s.ByOthers,
                sourceLine = s.SourceLine,
                countInfo = s.CountInfo,
                hunts = s.Hunts,
            }).ToList(),
            noCrawls = a.NoCrawls,
            strip = a.Strip,
            gaps = route.Plan.Gaps,
            pins = route.Pins,
            travel = new { minutes = i.TravelMinutes, moves = i.TravelMoves, yours = i.TravelYours },
            token = new
            {
                done = i.TokenDone,
                needed = i.TokenNeeded,
                donePlaces = i.TokenDonePlaces,
                missing = i.TokenMissing,
                chips,
                noNumbers,
                fit = i.FitToken,
                fitted = route.TokenPlaces,
                extraHours = a.Token?.Hours,
                line = a.Token?.Line,
                switchWords = a.SwitchWords,
            },
        };
    }
}
