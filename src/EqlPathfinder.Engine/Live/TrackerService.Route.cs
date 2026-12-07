using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Community;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Live;

// docs/specs/route-one-answer.md: the one place the route's inputs are built, and the one cache of its answers.
public sealed partial class TrackerService
{
    private const int RouteAnswersKept = 24;
    private readonly Dictionary<string, RouteAnswer> _routes = [];
    private (string Revision, IReadOnlyList<RouteCell> Cells) _routeCells = ("", []);

    /// <summary>The level a route starts at: where the trio is below the cap, else 1 (Ask's start with no relevel open). The one accessor for it.</summary>
    internal int RouteLevel() => NowAnswers.RouteLevel(LevelNow(), _engine.State.Level, CapNow);

    private NowAnswer? _now;

    /// <summary>The beta's page data for <see cref="NowAnswer"/>: the relevel on, its hours to go and the route's strip below the cap (what Up next reads before a first crawl).</summary>
    internal static object NowPage(NowAnswer now, int cap, LevelPlace? place) => new
    {
        on = now.On,
        level = now.Level,
        // The place inside the level, chest counted (the owner: Tracker.PlaceInLevel), for the relevel on when it is in the same level: a relevel with no crawl yet has no journey to carry it.
        place = place is { } p && p.Whole == now.Level ? new { level = p.Level, estimated = p.Estimated, chestPercent = p.ChestPercent } : null,
        name = now.Route?.Name,
        hours = now.Hours,
        reachesTo = now.HoursTo,
        more = now.Route?.MoreAfterFirst,
        first = now.Route is { } fr && fr.From < cap ? fr.First.Select(b => new { place = b.Place, from = b.From, to = b.To, hours = b.Hours, minutesPerLevel = b.MinutesPerLevel, token = b.Token, run = b.Run, @try = b.Try, know = b.Know, why = b.Why, nextBest = b.NextBest, count = b.Count, hunt = b.Hunt, guess = b.Guess, byOthers = b.ByOthers, sourceLine = b.SourceLine, runsLeft = b.RunsLeft }).ToList() : [],
        @try = now.Route?.Try?.Range,
        worldLine = now.Route?.World?.RouteLine,
        strip = now.Route is { } r && r.From < cap ? r.Strip.Select(b => new { place = b.Place, from = b.From, to = b.To, hours = b.Hours, minutesPerLevel = b.MinutesPerLevel, token = b.Token, run = b.Run, @try = b.Try, know = b.Know, count = b.Count, hunt = b.Hunt, guess = b.Guess, runsLow = b.RunsLow, runsHigh = b.RunsHigh, sourceLine = b.SourceLine }).ToList() : [],
    };

    /// <summary>
    /// The one answer for where you are (docs/specs/now-answer.md): kept while the journeys' key and the route's answer (its inputs' key and cells) are the same, else built once by <see cref="NowAnswers.Of"/>.
    /// <paramref name="routes"/> is the beta: off it the answer has no route, and Home's and Ask's own answers stand.
    /// </summary>
    public NowAnswer NowFor(RoutePrefs? saved, bool routes)
    {
        var journeys = Journeys();
        var route = routes ? RouteAnswerFor(saved) : null;
        var placed = journeys.FirstOrDefault(j => j.Place != null)?.Place;   // keyed by whole percent, the steps StartPercent takes: a kill inside one re-solves nothing
        var inputs = new NowInputs($"{_journeysKey}|{(placed == null ? "" : placed.Whole + "." + (int)Math.Round(placed.Percent))}", journeys, CapNow, route, RelevelOn(journeys));
        return _now is { } n && n.Key == NowAnswers.KeyOf(inputs) ? n : _now = NowAnswers.Of(inputs);
    }

    /// <summary>The key of the relevel you are on (<see cref="Analysis.Journeys.RelevelKey"/>), what "Fastest from here" is saved against; null with no relevel open or at the cap.</summary>
    public string? FastestFromHere() => KeyOf(RelevelOn(Journeys()));

    /// <summary>A relevel's key, <c>TrioKey@Reincarnated</c> (docs/specs/route-state-per-relevel.md D1): it has one before its first crawl.</summary>
    private static string? KeyOf(HomeRelevel? r) => r == null ? null : Analysis.Journeys.RelevelKey(r.TrioKey, r.Reincarnated);

    /// <summary>The older form of a relevel's key, which needs its journey (null before the first crawl).</summary>
    private static string? OldKeyOf(HomeRelevel? r, List<Journey> journeys) => r?.JourneyIndex is { } i && i < journeys.Count ? Analysis.Journeys.OldRelevelKey(journeys[i]) : null;

    /// <summary>
    /// What the Fastest from here click saves (docs/specs/route-state-per-relevel.md D3): the saved entry with the relevel on's pick added, each open relevel's pick kept
    /// (a finished one's dropped), and the older single <c>FastestFor</c> moved into the list when it is an open relevel's. Null with no relevel on.
    /// </summary>
    public RoutePrefs? FastestFromHereToSave(RoutePrefs? saved) => FromHereToSave(saved, RoutePrefs.Fastest);

    /// <summary>The saved entry with each open relevel's pick kept (a finished one's dropped) and the older single <c>FastestFor</c> moved into the list when it is an open relevel's. Null with no relevel on.</summary>
    private (RoutePrefs Prefs, string Key)? KeptFromHere(RoutePrefs? saved)
    {
        var journeys = Journeys();
        var home = HomeOn(journeys);
        if (home.Now == null) return null;
        var open = home.Parked.Prepend(home.Now).ToList();
        var kept = (saved?.FromHere ?? []).Where(e => open.Any(r => KeyOf(r) == e.Relevel)).ToList();
        if (saved?.FastestFor is { } f && open.FirstOrDefault(r => f == KeyOf(r) || f == OldKeyOf(r, journeys)) is { } was && kept.All(e => e.Relevel != KeyOf(was)))
            kept.Add(new RouteFromHere(KeyOf(was)!, RoutePrefs.Fastest));
        return ((saved ?? new RoutePrefs()) with { FromHere = kept, FastestFor = null }, KeyOf(home.Now)!);
    }

    /// <summary>
    /// What the notice's click saves (docs/specs/off-route-both-ways.md D2, D3): <paramref name="choice"/> (<c>fastest</c> or <c>mostMotes</c>; any other word saves nothing) from here for the relevel on,
    /// at the level the engine's own notice says the run began (else the level now), beside the picks of the other open relevels. Null with no relevel on.
    /// </summary>
    public RoutePrefs? FromHereToSave(RoutePrefs? saved, string? choice)
    {
        if (!RoutePrefs.HoldsFromHere(choice) || KeptFromHere(saved) is not { } kept) return null;
        var journeys = Journeys();
        var level = BandHomeFor(journeys, HomeOn(journeys), RouteAnswerFor(saved), saved)?.OffRoute?.SinceLevel ?? RouteLevel();
        return RoutePrefs.FromHereFrom(kept.Prefs, kept.Key, choice, level, CapNow);
    }

    /// <summary>What "Back to" saves (docs/specs/off-route-both-ways.md D3): the relevel on's "from here" ended, the others' kept. Null with no relevel on.</summary>
    public RoutePrefs? FromHereEndToSave(RoutePrefs? saved) => KeptFromHere(saved) is { } kept
        ? RoutePrefs.Check(kept.Prefs with { FromHere = kept.Prefs.FromHere.Where(e => e.Relevel != kept.Key).ToList() }, CapNow) : null;

    /// <summary>The relevel on's "from here" in force (<see cref="RoutePrefs.FromHereFor"/>): the one reading for the inputs' word and the page data, so the two can't disagree.</summary>
    private RouteFromHere? FromHereIn(RoutePrefs? saved, HomeRelevel? on, List<Journey> journeys) => saved?.FromHereFor(KeyOf(on), OldKeyOf(on, journeys));

    /// <summary>
    /// The one builder of a route's inputs (docs/specs/route-one-answer.md D1): Ask's level, this trio's XP by level, the default farm rate, every place with this
    /// relevel's crawls, the difficulties farmed, travel and the token's round. The saved choice reads as Fastest while the relevel on's own entry in <c>FromHere</c> (or an older <c>FastestFor</c>) says so.
    /// </summary>
    internal RouteInputs RouteInputsFor(RoutePrefs? saved, (int From, int To)? range = null)
    {
        var s = _engine.State;
        int cap = CapNow;
        int from = range?.From ?? RouteLevel();
        int to = range?.To ?? cap;   // a range's end replaces the cap, so hours stop at the ding to it
        var finished = Journeys().Where(j => j.Done).OrderByDescending(j => j.Start).ToList();
        var visits = AllVisits().Where(v => v.Closed).ToList();
        var travel = Travel.Of(visits);
        var token = ReincToken.Of(visits, s.TokenLines, Now, _options.Expansions);
        var community = CommunityForYou();
        var trio = s.Trio?.Split('/');
        var xp = Xp.Of(L => s.Roster.TrioRankAt(trio, L, _options.BaseCap));
        var journeysNow = Journeys();
        var on = RelevelOn(journeysNow);
        var relevelKey = KeyOf(on);
        var fromHere = FromHereIn(saved, on, journeysNow);
        bool here = fromHere?.Choice == RoutePrefs.Fastest;
        string word = fromHere?.Choice ?? RoutePrefs.SavedWord(saved);
        string revision = RouteCellsFor(community, out var cells);
        if (_routeCrawls.Revision != revision) _routeCrawls = (revision, CrawlFacts.Of(Facts(), _options));   // your crawls: what every stop's runs are counted from, kept as long as the cells
        // The inputs for a start level, cells and try state: the answer's own, and the draw the held try is read back from (TryStateFor).   The draw runs to the cap, never to a look's shorter end.
        // The place inside the level, chest counted: the route's first level is what is left of it. Only the route from the level you are in starts part way.
        int startPercent = range == null && PlaceInLevel() is { } place && place.Whole == from && from < cap ? (int)Math.Round(place.Percent) : 0;
        RouteInputs Draw(int lv, int upTo, IReadOnlyList<RouteCell> cs, string cellsRevision, bool tryPlayed, RouteTryHeld? tryHeld) => new()
        {
            From = lv,
            StartPercent = lv == from ? startPercent : 0,
            To = upTo,
            XpByLevel = Enumerable.Range(lv, Math.Max(0, upTo - lv)).Select(xp.At).ToList(),
            RankByLevel = Enumerable.Range(lv, Math.Max(0, upTo - lv)).Select(L => s.Roster.TrioRankAt(trio, L, _options.BaseCap)).ToList(),
            BaseCap = _options.BaseCap,
            Crawls = _routeCrawls.Crawls ?? [],
            OwnHunts = AskData().Places.Where(p => p.Place.EndsWith(" · open world", StringComparison.Ordinal)).ToList(),
            SharedHunts = community?.For("open", "either", _options.FragmentValue)?.Ask.Places.Where(p => p.Place.EndsWith(" · open world", StringComparison.Ordinal)).ToList() ?? [],
            FarmRate = TrackerOptions.DefaultFarmRate,
            Farmed = _options.FarmDifficulties.Order().ToList(),
            CellsRevision = cellsRevision,
            Cells = cs,
            Choice = word,
            SwitchLevel = word == RoutePrefs.Row ? saved?.SwitchLevel : null,
            Pins = saved?.Pins ?? [],
            FitToken = saved?.FitToken ?? true,
            Try = saved?.Try ?? true,
            TrySeed = relevelKey ?? "",
            TryPlayed = tryPlayed,
            TryHeld = tryHeld,
            FastestFromHere = here,
            Finished = finished.Take(3).Select(j => (IReadOnlyDictionary<int, int>)RouteShape.PlayedBy(j, _options.Expansions).OrderBy(kv => kv.Key).ToDictionary(kv => kv.Key, kv => kv.Value)).ToList(),
            FinishedCount = finished.Count,
            BanksPastCap = _levelsOnNow,
            TokenNeeded = token.Needed,
            TokenDone = token.Done,
            TokenMissing = token.Missing,
            TokenDonePlaces = token.DonePlaces,
            TravelMinutes = travel.Minutes,
            TravelMoves = travel.Moves,
            TravelYours = travel.Yours,
            Trio = s.Trio ?? "",
            Rank = (trio ?? []).Select(x => s.Roster.Classes.GetValueOrDefault(x)?.Rank ?? 0).DefaultIfEmpty(0).Max(),
        };
        // The try's read-back is the crawls' own draw: the place inside the level never enters it, or each whole percent would draw every closed crawl again.
        var (played, held) = TryStateFor(revision, community, (Draw(from, to, cells, revision, false, null) with { StartPercent = 0 }).Key, (lv, cs) => Draw(lv, cap, cs, revision + "|before", false, null) with { StartPercent = 0 });
        return Draw(from, to, cells, revision, played, held is { } hd && from < hd.To ? hd : null);
    }

    /// <summary>The cells and what they were made from: kept until the segments, the community file or the hour changes (the clock's hour in the key is queue live-cache-keys).</summary>
    private (string? Revision, IReadOnlyList<CrawlFact>? Crawls) _routeCrawls;

    private string RouteCellsFor(CommunityData? community, out IReadOnlyList<RouteCell> cells)
    {
        _ = AskSegments();   // brings _askCache.Key up to date
        string revision = $"{_askCache.Key}|{System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(community)}|{Now:yyyyMMddHH}";
        if (_routeCells.Revision != revision)
            _routeCells = (revision, RouteModel.Cells(AskData().Places, community?.For("instances", "either", _options.FragmentValue)?.Ask.Places ?? [], community?.For("instances", "solo", _options.FragmentValue)?.Ask.Places ?? []));
        cells = _routeCells.Cells;
        return revision;
    }

    private (string Key, bool Played, RouteTryHeld? Held) _tryState = ("", false, null);
    internal string TryStateKey => _tryState.Key;

    /// <summary>
    /// The relevel on's try, from facts (docs/specs/routes-explore.md): its closed crawls only (the open one is not counted), each against the place's visits as of the relevel's start,
    /// level by level (<see cref="RouteExplore.TryOf"/>). The try's own end is read back by drawing again as it was drawn (the saved choice, the cells before, from the crawl's first level),
    /// so a restart finds the same. Kept while the cells, the journeys and the choice are the same.
    /// Known and accepted: other players' visits made since the relevel began can lift a played try's place to 3 visits, and the try is then no longer recognised (rare).
    /// </summary>
    private (bool Played, RouteTryHeld? Held) TryStateFor(string revision, CommunityData? community, string drawKey, Func<int, IReadOnlyList<RouteCell>, RouteInputs> drawAt)
    {
        var journeys = Journeys();
        // The relevel's trio and start: its journey's, or (a day-one relevel has no journey) the HomeRelevel's own.
        string trioKey; DateTime start, began;
        if (journeys.FirstOrDefault(j => j.LoadoutLevel != null) is { } on) (trioKey, start, began) = (on.TrioKey, on.Start, on.Reincarnated);
        else if (RelevelOn(journeys) is { PastCap: not null } d) (trioKey, start, began) = (d.TrioKey, d.Reincarnated, d.Reincarnated);
        else return (false, null);
        string key = $"{revision}|{start:O}|{_journeysKey}|{drawKey}";
        if (_tryState.Key != key)
        {
            var segs = AskSegments().Segments;
            var before = RouteModel.Cells(Analysis.AskData.PlacesAsOf(segs, start, _ => true).Places, community?.For("instances", "either", _options.FragmentValue)?.Ask.Places ?? []);
            var closed = segs.Where(v => v.Type == "crawl" && v.Difficulty != null && v.LevelStart is { } && OfJourney(trioKey, began, v.Trio, v.Start)).OrderBy(v => v.Start)
                .Select(v => new PlayedCrawl(v.Place, v.LevelStart!.Value, v.LevelStart.Value + Math.Max(1, (int)Math.Ceiling(v.Levels - 0.001)))).ToList();
            var (played, held) = RouteExplore.TryOf(closed, before, (place, from) => RouteAnswers.RouteFor(drawAt(from, before)).Try is { } drawn && drawn.Place == place ? drawn.To : null);
            _tryState = (key, played, held);
        }
        return (_tryState.Played, _tryState.Held);
    }

    /// <summary>The answer for saved choices (or a look's range): from the cache by the inputs' key, else solved once. Runs on the tracker thread.</summary>
    public RouteAnswer RouteAnswerFor(RoutePrefs? saved, (int From, int To)? range = null) => AnswerOf(RouteInputsFor(saved, range));

    private RouteAnswer AnswerOf(RouteInputs inputs)
    {
        string key = inputs.Key;
        if (_routes.TryGetValue(key, out var kept)) return kept;
        var answer = RouteAnswers.RouteFor(inputs, key);
        if (_routes.Count >= RouteAnswersKept) _routes.Clear();   // a page data reads up to 4 and a look as many: an old key never hits again
        _routes[key] = answer;
        return answer;
    }

    /// <summary>Ask's three cards, each the same inputs with its own choice: a card never moves with the pick (a pick or Use changes the choice, never the card).</summary>
    private IReadOnlyList<RouteAnswer> CardsFor(RouteInputs inputs) => RouteStrategies.Cards
        .Select(c => AnswerOf(inputs with { Choice = c.Word, SwitchLevel = null, FastestFromHere = false })).ToList();

    /// <summary>Ask's pick before Use: the route an unsaved choice would give, after the same engine check Use makes; null when it refuses.</summary>
    public object? RoutePreview(RoutePrefs? asked, int? from = null, int? to = null)
    {
        if (RoutePrefs.Check(asked, CapNow) is not { } ok) return null;
        if (from == null && to == null) return RouteInForce(ok);
        // A range is both ends, 1 <= from < to <= the cap; one alone or anything outside it is no route (the page goes back to its default).
        return from is { } f && to is { } t && f >= 1 && f < t && t <= CapNow ? RouteInForce(ok, (f, t)) : null;
    }

    /// <summary>
    /// The route in force (docs/specs/routes-you-can-shape.md), for the page data: the answer for the saved choice and Ask's three cards, as <see cref="RoutePage.Of"/> draws them.
    /// Beta only: the caller passes null off the beta.
    /// </summary>
    public object RouteInForce(RoutePrefs? prefs, (int From, int To)? range = null)
    {
        var answer = RouteAnswerFor(prefs, range);
        // The saved choice beside the one in force (off-route-both-ways D4): what they'd be with no "from here", and this relevel's "from here" with the engine's words. Kept out of the inputs: they don't shape the solve.
        var journeys = Journeys();
        var fromHere = FromHereIn(prefs, RelevelOn(journeys), journeys);
        var savedInputs = answer.Inputs with { Choice = RoutePrefs.SavedWord(prefs), SwitchLevel = prefs?.SwitchLevel, FastestFromHere = false };
        var savedStrategy = RouteStrategies.Resolve(savedInputs);
        // Like you play picked before a finished relevel reads as Fastest in force, but the saved word stays Like you play, so Ask and Settings show the click (time-first-default)
        bool likeAsked = RoutePrefs.SavedWord(prefs) == RoutePrefs.LikeYouPlay;
        string savedWord = likeAsked ? RoutePrefs.LikeYouPlay : savedStrategy.Word;
        string savedName = savedWord == RoutePrefs.Row ? RouteShape.SwitchWords(savedInputs.SwitchLevel, answer.From, answer.To) : likeAsked ? RouteStrategies.All.First(s => s.Word == RoutePrefs.LikeYouPlay).Name : savedStrategy.Name;
        var here = fromHere == null ? null : new RouteFromHereView(fromHere.Choice, fromHere.Level, $"{RouteStrategies.All.First(s => s.Word == fromHere.Choice).Name} from {(fromHere.Level is { } lv ? lv.ToString() : "here")}");
        return RoutePage.Of(answer, RouteCards.Of(CardsFor(answer.Inputs), AnswerOf(answer.Inputs with { Choice = RoutePrefs.SeeTheWorld, SwitchLevel = null, FastestFromHere = false }),
            answer.Inputs.FinishedCount > 0 ? AnswerOf(answer.Inputs with { Choice = RoutePrefs.LikeYouPlay, SwitchLevel = null, FastestFromHere = false }) : null), prefs == null, range == null ? CapLegsFor(answer) : null,
            savedWord, savedName, here, savedInputs.SwitchLevel);   // a moved range is another route: Ask reads as it does today
    }
}
