using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Sharing;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;
using EqlPathfinder.Engine.Upgrades;

namespace EqlPathfinder.Engine.Live;

public sealed partial class TrackerService
{
    private List<Journey>? _journeys;
    private string? _journeysKey;
    private DateTime _journeysBuilt;
    private (List<TrioRelevel> Relevels, List<MemberState> Members)? _trio;
    private string? _trioKey;
    private DateTime _trioBuilt;
    private (string? Key, List<LevelingSegment>? Segments, int LeftOut, int OpenLeftOut, int BonusLeftOut, List<(string Reason, LevelingSegment Segment)>? Out) _askCache;
    private (string? Key, PlayFacts? Facts) _facts;
    private (string? Key, PlayFacts? Facts) _sentFacts;
    private (PlayFacts? Facts, TrioTimeline? Timeline) _timeline;

    /// <summary>The game's spell → classes table, once the background read has finished (null until then, or without the file).</summary>
    private IReadOnlyDictionary<string, int>? SpellClasses =>
        _spellClasses.IsCompletedSuccessfully && _spellClasses.Result.Count > 0 ? _spellClasses.Result : null;

    /// <summary>
    /// Journeys, recomputed when a crawl closes, the level, loadout or crawl changes (a ding outside an
    /// instance counts), and every 30 s while the current crawl's hours move.
    /// </summary>
    public List<Journey> Journeys()
    {
        var s = _engine.State;
        var key = PlayKey();
        if (_journeys == null || _journeysKey != key || (DateTime.Now - _journeysBuilt).TotalSeconds >= 30)
        {
            _journeys = WithLoadoutLevel(Analysis.Journeys.Build(Facts(), s, _options), s);
            _journeysKey = key;
            _journeysBuilt = DateTime.Now;
        }
        return WithPlace(_journeys);
    }

    /// <summary>What <see cref="Journeys"/> and <see cref="TrioRelevels"/> are cached under: a crawl closing, the level, the loadout, the roster's ranks, the settings.</summary>
    private string PlayKey()
    {
        int n;
        lock (_historyLock) n = _history.Count;
        var s = _engine.State;
        return $"{n}|{s.Level}|{s.Trio}|{s.Loadout}|{s.Stints.Count}|{s.Roster.RanksKey}|{s.Race}|{s.Current?.Id}|{SpellClasses != null}|{SettingsKey()}";
    }

    private (List<TrioRelevel> Relevels, List<MemberState> Members) TrioState()
    {
        var key = PlayKey();
        if (_trio == null || _trioKey != key || (DateTime.Now - _trioBuilt).TotalSeconds >= 30)
        {
            _trio = Analysis.TrioRelevels.Both(Facts(), _engine.State, _options);
            _trioKey = key;
            _trioBuilt = DateTime.Now;
        }
        return _trio.Value;
    }

    /// <summary>Every relevel as the user defined it (one trio's unbroken leveling, <see cref="Analysis.TrioRelevels"/>), oldest first: one answer under <see cref="Journeys"/>'s key, on the tracker's thread. Branches 2 to 4 draw it; nothing reads it yet.</summary>
    public List<TrioRelevel> TrioRelevels() => TrioState().Relevels;

    /// <summary>
    /// History's rows: the classes that leveled together, each class's own hours, its state and the reincarnations between (<see cref="Analysis.ClassClimbs"/>), made from <see cref="TrioRelevels"/>
    /// when asked and never stored. The hours to go on the trio on now are Home's (<see cref="NowFor"/>), so <paramref name="saved"/> and <paramref name="routes"/> are Home's own; off the beta they are none.
    /// Nothing reads it yet: the page and relevel-words do.
    /// </summary>
    public ClassHistory ClassHistory(RoutePrefs? saved, bool routes)
    {
        var s = _engine.State;
        return Analysis.ClassClimbs.Of(TrioRelevels(), s.Roster, s.Trio is { } t ? ClassNames.TrioKey(t) : null, NowFor(saved, routes).Hours);
    }

    /// <summary>Every class and race the log knows, with its level, rank and the trio it last earned on, from the same pass as <see cref="TrioRelevels"/>.</summary>
    public List<MemberState> TrioMembers() => TrioState().Members;

    /// <summary>Kunark day one: the play past the old cap as one leveling, with the levels the route has no hours for (the beta's route answer, else Ask's route).</summary>
    private Leveling? PastCapLeveling(HomeNow home, int level, RouteAnswer? route, AskAnswer ask)
    {
        if (home.Now is not { PastCap: { } oldCap } r) return null;
        if (Analysis.Journeys.PastCap(Facts(), _options, r.TrioKey, r.Reincarnated, oldCap) is not { } lv) return null;
        var covered = route != null ? route.Strip.Select(b => (b.From, b.To)) : ask.Route.Legs.Select(l => (l.From, l.To));
        return lv.WithNoUsual(covered, level, CapNow);
    }

    /// <summary>The trio a visit is shown and priced under: the inferred one (<see cref="Trios"/>) when there is one, else the visit's own. The one rule for History, Home and Next.</summary>
    private static string? TrioOf(Visit v, IReadOnlyDictionary<string, TrioCall> trios) => trios.GetValueOrDefault(v.Id)?.Trio ?? v.Trio;

    public List<VisitStats> History(int limit)
    {
        List<Visit> visits;
        lock (_historyLock) visits = _history.TakeLast(limit).ToList();
        var now = Now;
        var trios = Trios();
        var judged = Judged();
        var rows = visits.AsEnumerable().Reverse().Select(v =>
        {
            trios.TryGetValue(v.Id, out var c);
            var st = VisitStats.From(v, now, _options, roster: _engine.State.Roster, trio: TrioOf(v, trios));
            if (c != null) st = st with { Trio = c.Trio, Race = c.Race, TrioSource = c.Source };
            st = Verdicts.Apply(st, judged.GetValueOrDefault(v.Id)).WithLost(CapBank.LostAt(v, _engine.State.Roster, _options)) with { LostClasses = CapBank.LostClasses(v, _engine.State.Roster, _options) };
            return WithFightUsual(v, st);
        }).ToList();
        Verdicts.AssignStops(rows);
        Stretches.Assign(rows, Journeys(), CapNow);   // each row's stretch and its stop's kill pace, for the pages to draw
        return rows;
    }

    /// <summary>The row with your usual Fight DPS at its place (<see cref="Analysis.FightUsual"/>): none for a visit with no Fight DPS or the older count.</summary>
    private VisitStats WithFightUsual(Visit v, VisitStats st)
    {
        if (st.FightDps == null || st.FightOldCount || st.OpenWorld) return st;
        var (_, byId, byPlace) = PaceData();
        var run = byId.GetValueOrDefault(v.Id) ?? LevelingSegment.From(st, 0, Facts().PartyShare(v.Id));
        return Analysis.FightUsual.For(run, byPlace.GetValueOrDefault(run.Place) ?? []) is { } u
            ? st.WithUsual(u.Dps, u.Runs, u.Levels) : st;
    }

    public List<HighTierDrop> HighTierHistory(int limit)
    {
        lock (_storeLock) return _store.HighTierDrops(_logs.Key, limit);
    }

    /// <summary>Every fragment and every drop above Major, newest first.</summary>
    public List<HighTierDrop> NotableDrops(int limit)
    {
        lock (_storeLock) return _store.NotableDrops(_logs.Key, limit);
    }

    /// <summary>Every mote and fragment pickup, newest first, in a compact shape for the Loot page's charts and filters.</summary>
    public object AllLootCompact()
    {
        List<PathfinderStore.LootRow> rows;
        lock (_storeLock) rows = _store.AllLoot(_logs.Key);
        return rows.Select(x => new
        {
            t = x.Time,
            k = (int)x.Kind,
            r = (int)x.Tier,
            n = x.Count,
            c = x.Chest ? 1 : 0,
            s = x.Source,
            p = x.Place,
            i = x.InInstance ? 1 : 0,
            v = Valuation.T5(x.Tier, x.Count, x.Kind == LootKind.Fragment, FragmentValue),
        }).ToList();
    }

    /// <summary>Loot's tiles, tier table and places for a filter, and when the logs began (the ledger's date). Runs on the tracker's turn.</summary>
    public object LootTilesFor(LootFilter filter)
    {
        List<PathfinderStore.LootRow> rows;
        DateTime? since;
        lock (_storeLock) { rows = _store.AllLoot(_logs.Key); (_, since) = _store.LootTotals(_logs.Key); }
        return new { tiles = LootTiles.Of(rows, History(5000), FragmentValue, filter, Now), loggedSince = since };
    }

    /// <summary>Visits' tiles over the visits the page shows, by id. Runs on the tracker's turn.</summary>
    public CrawlTilesAnswer CrawlTilesFor(IReadOnlyCollection<string> ids)
    {
        var shown = ids.ToHashSet();
        return CrawlTiles.Of(History(5000).Where(v => shown.Contains(v.Id)));
    }

    /// <summary>Pickups and condense offers after a moment, for the mote bank on the Upgrades page.</summary>
    public List<BankEvent> BankEventsAfter(DateTime after)
    {
        lock (_storeLock) return _store.BankEventsAfter(_logs.Key, after);
    }

    /// <summary>Motes and fragments looted per tier since the logs began, for the Loot page.</summary>
    public object LootLedger()
    {
        List<PathfinderStore.LootTotal> totals;
        DateTime? since;
        lock (_storeLock) (totals, since) = _store.LootTotals(_logs.Key);
        var tiers = Enum.GetValues<MoteTier>().Where(t => (int)t >= 1)
            .Select(t => new
            {
                tier = (int)t,
                name = t.ToString(),
                t5Value = MoteTiers.T5Value(t),
                motes = totals.Where(x => x.Tier == t && x.Kind == LootKind.Mote).Sum(x => x.Count),
                fragments = totals.Where(x => x.Tier == t && x.Kind == LootKind.Fragment).Sum(x => x.Count),
                chestMotes = totals.Where(x => x.Tier == t && x.Kind == LootKind.Mote).Sum(x => x.FromChests),
                chestFragments = totals.Where(x => x.Tier == t && x.Kind == LootKind.Fragment).Sum(x => x.FromChests),
            })
            .Where(x => x.motes + x.fragments > 0).ToList();
        return new { since, tiers };
    }

    /// <summary>Re-applies the entered counts in Options.EnteredCounts (after you change them). Runs on the tracker thread.</summary>
    public Task ApplyEnteredCounts() => Query(s =>
    {
        s._engine.State.Roster.Apply(s._options.EnteredCounts);
        s._journeys = null;
        s._trio = null;
        s._nextCache = default;
        s._revision++;
        s._dirty = true;
        s._publishNow = true;
        return true;
    });

    /// <summary>Each class and race: what the log saw, what you entered, and the count Pathfinder uses.</summary>
    public object RosterCounts()
    {
        var r = _engine.State.Roster;
        var entered = _options.EnteredCounts;
        object Row(bool race, string key, string name)
        {
            var i = race ? r.Races.GetValueOrDefault(key) : r.Classes.GetValueOrDefault(key);
            var e = entered.GetValueOrDefault(Roster.Key(race, key));
            return new
            {
                key,
                name,
                logged = i?.Seen.Count ?? 0,
                rank = i?.Rank ?? e?.Count ?? 0,
                entered = e?.Count,
                enteredAt = e?.AsOf,
                lastSeen = i?.Seen.Count > 0 ? i.Seen[^1] : (DateTime?)null,
            };
        }
        return new
        {
            classes = ClassNames.All.Select(c => Row(false, c.Abbrev, c.Name)).ToList(),
            races = ClassNames.Races.Select(x => Row(true, x, x)).ToList(),
            logStart = _engine.State.FirstTime,
            logEnd = _engine.State.LastTime,
        };
    }

    /// <summary>Everything the Reincarnations and Route tabs need, and Plan → Campaign for <paramref name="campaign"/> (yours, from settings).</summary>
    /// <param name="history">History as it is sent (<see cref="History"/>), so the stretches and kill paces here are over the rows the page has.</param>
    public object ReincarnationData(CampaignPlan? campaign = null, IReadOnlyList<VisitStats>? history = null, PlannerInput? planner = null, bool routes = false, RoutePrefs? route = null)
    {
        NoteCampaign(campaign, planner);
        var s = _engine.State;
        var o = _options;
        var farm = FarmInfo();
        double farmRate = RouteAnalysis.EffectiveFarmRate(farm, o);
        // Precompute kill pace across relevel crawls and History stretches so pages render without math.
        var rows = (history ?? History(5000)).ToList();
        var where = NowFor(route, routes);   // the one answer for where you are: Home, Campaign and the overlay read it
        var routeAnswer = where.Route;      // the beta: the one route every page reads
        var unnumbered = where.WithHours(Journeys());
        // One number for one relevel, Campaign's: counted here once, from the plan played out over the relevels, and read by every page.
        planner ??= new(new CampaignRoles(ClassRoles.DefaultCarries, true), false);
        var campaignView = CampaignData(campaign ?? new CampaignPlan(), unnumbered, planner.Roles) with
        {
            NewPlanner = NewPlannerView.Of(planner, SurvivalCheck.Of(unnumbered, o.FarmDifficulties), o.FarmDifficulties.Order().ToList()),
        };
        var relevels = Relevels.Of(s.Roster, unnumbered, CapNow, t => o.CapOn(t));
        var numbers = RelevelNumbers.Of(campaignView, relevels);
        var built = numbers.Apply(unnumbered, relevels);
        var stretches = Stretches.Describe(rows, built, CapNow);   // the ids History already put on the rows
        var byStart = built.OrderBy(j => j.Start).ToList();
        var visitsOf = Stretches.VisitsOfEach(rows, built);
        var journeys = built.Select((j, i) => j with { KillPace = stretches.FirstOrDefault(st => st.Relevel == byStart.FindIndex(x => ReferenceEquals(x, j)))?.KillPace, VisitIds = visitsOf[i].Select(v => v.Id).ToList() }).ToList();
        var classes = BuildClassRosterRows(s.Roster, o.EnteredCounts);
        var races = BuildRaceRosterRows(s.Roster, o.EnteredCounts, journeys);
        var era = RouteAnalysis.EraStart(s);

        // Home's answer for where you are, from Ask (one model for every "where" question): the route to the cap while
        // leveling, the best farm at the cap.
        int lvl = LevelNow() ?? 1;
        var (kindOf, kindSource) = DifficultyMix.HomeKind(journeys, s.Trio);
        var homeKind = kindOf == null ? null : new { source = kindSource, trio = kindOf.Trio, trioKey = kindOf.TrioKey, mostly = kindOf.Mostly, farmed = kindOf.Farmed };
        var home = AskPage(lvl < CapNow
            ? new AskQuery("level", lvl, CapNow, kindOf?.Farmed == true ? "motes" : "fast", null, null, null)
            : new AskQuery("farm", null, null, null, CapNow, "patch", null));

        // Precompute race curves for the open relevel, Home's comparison kind, and the campaign's next run.
        HomeRelevel Numbered(HomeRelevel h) => h.PastCap != null ? h : h with { Number = numbers.For(h.EventAt, h.Number) };
        var homeNow = HomeOn(journeys);
        homeNow = homeNow with { Now = homeNow.Now is { } hn ? Numbered(hn) : null, Parked = homeNow.Parked.Select(Numbered).ToList(), NextNumber = numbers.Next };
        // Before the next cap's day: what Campaign does with the trio on now (and its bar at the cap) and with each leveling run's trio.
        var capRuns = campaignView.Runs;
        homeNow = homeNow with { CapFill = CapFillNow(homeNow, rows, capRuns, campaignView.Before, routeAnswer), Leveling = PastCapLeveling(homeNow, lvl, routeAnswer, home) };
        var (allRelevels, memberStates) = TrioState();   // relevel-words: the same pass History and Home's loadout read
        campaignView = campaignView with
        {
            Runs = RelevelWords.Annotate(capRuns.Select(r => r.State != "leveling" ? r
                : r with { CapFill = CapFills.For(ClassNames.TrioKey(r.Classes), capRuns, campaignView.Before, CapNow, _options.Expansions, Now) }).ToList(), memberStates, s.Roster),
        };
        var trioRelevels = routeAnswer == null ? null : allRelevels;
        campaignView = campaignView with
        {
            CapDeadline = CapDeadlines.Of(_options.Expansions, Now, CapNow, campaignView.Runs, journeys, s.FirstTime,
            trioRelevels == null ? null : () => LevelRaces.Between(trioRelevels, CapNow, _ => 1.0, _ => null).Hours)
        };
        int curRank = s.Roster.TrioRank(s.Trio?.Split('/'));
        var strip = routeAnswer?.Strip;
        // Past the first cap each bar has its own count: the trio's now, and the next run's (every class one more; the race never counts).
        var nextRun = campaignView.Runs.FirstOrDefault(x => x.State == "next");
        var nowClasses = s.Trio?.Split('/');
        var racePast = CapNow > _options.BaseCap
            ? new RacePast(_options.BaseCap,
                nextRun == null ? null : L => Planner.NextRunXpAt(s.Roster, nextRun.Classes, L, _options.BaseCap, nextRun.Xp),
                L => _options.XpAt(s.Roster, nowClasses, L),
                routeAnswer != null ? strip!.Select(b => (b.From, b.To)).ToList() : home.Route.Legs.Select(l => (l.From, l.To)).ToList())
            : null;
        var journeyRaces = JourneyRace.For(journeys, CapNow, homeNow.Now?.JourneyIndex, kindOf?.Mostly, curRank, nextRun?.Xp,
            routeAnswer != null ? (strip!.Count > 0 ? routeAnswer.Hours * 60 : null) : home.Route.Legs.Count > 0 ? home.Route.Minutes : null,
            routeAnswer != null ? (strip!.Count > 0 ? routeAnswer.T5 : null) : home.Route.Legs.Count > 0 ? home.Route.T5 : null,
            routeAnswer != null ? strip!.Select(b => b.Hours * 60).ToList() : home.Route.Legs.Select(l => l.Minutes).ToList(), racePast);
        // The race by levels (the beta; docs/specs/relevel-race-by-levels.md): the relevel on now, else the latest, from its first level; and the typical relevel between relevels.
        var racedIndex = trioRelevels == null ? -1 : RacedRelevel(trioRelevels, s.Trio);
        var levelRace = racedIndex < 0 ? null : LevelRaces.Of(trioRelevels!, racedIndex, CapNow);
        var levelRaceHome = LevelRaces.HomeRace(levelRace, homeNow.Now?.JourneyIndex is { } hj ? journeys[hj] : null);
        var levelRaceBetween = trioRelevels == null ? null : LevelRaces.Between(trioRelevels, CapNow,
            L => racePast?.NextAt?.Invoke(L) ?? nextRun?.Xp ?? JourneyRace.XpOf(curRank),
            L => routeAnswer!.Stops.FirstOrDefault(x => x.From <= L && L < x.To)?.Difficulty);
        var classHistory = ClassHistoryFor(rows, campaignView.Runs, route, routes);   // the beta's rows of classes that leveled together (docs/specs/relevel-history.md)
        return new
        {
            levelCap = CapNow,
            newLevels = NewLevels(),
            historyBelowCap = VisitStats.NewestBelowCap(rows),   // which side of the cap History's Columns start on
            capNotOwned = CapNotOwned,   // the name of the next cap's expansion when the player has not bought it: pages without a capFill pick its words
            kunark = KunarkNow(lvl),   // the choice's page data: the answer, its proof, and whether Home asks (kunark-owned-choice)
            xpByRank = Planner.XpByRank,
            farmRate,
            farm,
            farmRateMode = o.FarmRateMode,
            farmRateManual = o.FarmRateManual,
            farmSource = RouteAnalysis.FarmSource(farm, o),   // where the rate comes from: every page that uses it says so
            completionist = Passives.GetValueOrDefault("Completionist")?.Description,
            stretches,
            usualRuns = RunPace.MinRuns,
            classes,
            races,
            journeys,
            home,
            homeKind,
            homeNow,
            trioNow = TrioNow,   // sure, best effort or unknown, and what makes it exact: the bar's "≈", its (i) and the /who cards read it
            currentTrio = s.Trio,
            trioRank = curRank,   // the trio's count: Home's XP chip reads it
            currentLevel = s.Level,
            era,
            logStart = s.FirstTime,
            paces = PacesNow(RelevelPaceData(journeys), homeNow.Now?.JourneyIndex is { } nowAt && nowAt < journeys.Count ? journeys[nowAt] : null, classHistory),
            classHistory,   // the beta's rows of classes that leveled together (docs/specs/relevel-history.md)
            campaign = campaignView,
            relevelWords = RelevelWords.Of(RelevelWords.Made(campaignView.Before, campaignView.Done, campaignView.Runs.Count, campaignView.Leveling), CapNow, s.Trio, allRelevels, memberStates, s.Roster, nextRun?.Classes, Now, nextRun?.RankAfter),
            journeyRaces,
            levelRace,
            levelRaceHome,   // Home's: the open relevel's race when the journey Home draws started at the same level (else null)
            levelRaceBetween,
            levelingBoard = routes ? LevelingBoardFor(where, journeys, memberStates, homeNow.CapFill, numbers.Next, campaignView.Done + campaignView.Before > 0, planner.Leveling) : null,   // Plan → Leveling's board, the beta only (docs/specs/plan-leveling-board.md)
            now = routeAnswer == null ? null : NowPage(where, CapNow, PlaceInLevel()),   // the beta: where you are, as the answer says it
            bandHome = routeAnswer == null ? null : BandHomeFor(journeys, homeNow, routeAnswer, route),   // the beta's routes (docs/specs/compare-by-band.md)
        };
    }

    /// <summary>The relevel the race follows: the last one still going on the trio that is on now, else the latest; -1 with none.</summary>
    internal static int RacedRelevel(IReadOnlyList<TrioRelevel> relevels, string? trio)
    {
        var key = trio == null ? null : ClassNames.TrioKey(trio);
        for (int i = relevels.Count - 1; i >= 0; i--)
            if (relevels[i].Ended == RelevelEnd.Open && relevels[i].TrioKey == key) return i;
        return relevels.Count - 1;
    }

    /// <summary>Home's <see cref="CapFill"/>: the farming trio's with its bar (a loadout a /who named), or the open relevel's trio's without one.</summary>
    private CapFill? CapFillNow(HomeNow home, IReadOnlyList<VisitStats> rows, IReadOnlyList<CampaignRun> runs, int before, RouteAnswer? route)
    {
        var s = _engine.State;
        _capLegInputs = null;
        if (home.Mode == "relevel" && home.Now != null)
        {
            var open = CapFills.For(home.Now.TrioKey, runs, before, CapNow, _options.Expansions, Now);
            if (open == null || route == null) return open;
            var (c0, f0, m0) = LegAsk(route);
            var li = new CapLegInputs(open, "relevel", CapRatesFrom(rows), _options.XpAt(s.Roster, home.Now.TrioKey.Split('/'), CapNow), null);
            _capLegInputs = li;
            return open with { Leg = LegFor(li, c0, f0, m0) };
        }
        if (home.Mode != "farming" || s.Trio == null || TrioNow.State == "unknown") return null;   // no trio, no bar: the held XP is the hero's line
        var key = ClassNames.TrioKey(s.Trio);
        if (CapFills.For(key, runs, before, CapNow, _options.Expansions, Now) is not { } fill) return null;
        // The bar is the model's (Tracker.PlaceInLevel, the overlay's number too); the strip's places are crawls' gains in its window.
        if (PlaceInLevel() is not { } place || place.Whole < CapNow) return fill;
        var barRows = rows.Select(CapRowOf).ToList();
        // The crawl in progress is a place on the strip too: History holds a visit only once it closes. Rates stay on finished crawls (CapRatesFrom(rows) below).
        if (s.Current is { } cur && rows.All(r => r.Id != cur.Id))
            barRows.Insert(0, CapRowOf(VisitStats.From(cur, Now, _options, isCurrent: true, roster: s.Roster, trio: TrioOf(cur, Trios()))));   // newest first, as History lists them
        double bar = place.Full ? 100 : place.Percent;
        var withBar = CapFills.WithBar(fill, (bar, place.ChestHeld && !place.Full, place.Floor));
        if (route == null) return withBar;
        var (c, f, m) = LegAsk(route);
        var inputs = new CapLegInputs(withBar, "farming", CapRatesFrom(rows), _options.XpAt(s.Roster, s.Trio.Split('/'), CapNow), CapFills.Since(barRows, place.Setter ?? "", place.From, place.Floor, bar));
        _capLegInputs = inputs;
        return withBar with { Leg = LegFor(inputs, c, f, m) };
    }

    /// <summary>
    /// The levels the expansion in force raised the cap by, while pages have no numbers for them: its name, day, the old cap and the new, and the
    /// trio's reincarnation count at the first new level (its XP to level there). Null before the expansion's day and for the first one.
    /// </summary>
    private object? NewLevels()
    {
        var list = _options.Expansions;
        int at = -1;
        for (int i = 0; i < list.Count; i++) if (list[i].From <= Now) at = i;
        if (at < 1 || list[at].LevelCap <= list[at - 1].LevelCap) return null;
        var from = list[at - 1].LevelCap;
        var rank = _engine.State.Roster.TrioRankAt(_engine.State.Trio?.Split('/'), from + 1, _options.BaseCap);
        return new { expansion = list[at].Name, day = list[at].From.ToString("yyyy-MM-dd"), from, to = list[at].LevelCap, rank };
    }

    private List<object> BuildClassRosterRows(Roster roster, IReadOnlyDictionary<string, EnteredCount> enteredCounts) =>
        ClassNames.All.Select(c =>
        {
            var i = roster.Classes.GetValueOrDefault(c.Abbrev);
            var p = Passives.GetValueOrDefault(c.Abbrev);
            var e = enteredCounts.GetValueOrDefault(Roster.Key(false, c.Abbrev));
            return (object)new
            {
                key = c.Abbrev,
                name = c.Name,
                rank = i?.Rank ?? 0,
                logged = i?.Seen.Count ?? 0,
                entered = e?.Count,
                enteredAt = e?.AsOf,
                level = i?.Level,
                reincarnated = i?.Reincarnated,
                reachedCap = i?.ReachedCap,
                lastActive = i?.LastActive,
                traits = c.Traits.ToString(),
                note = c.Note,
                carry = ClassNames.Carries.GetValueOrDefault(c.Abbrev),
                healer = ClassNames.IsHealer(c.Abbrev),
                passive = p?.Description,
                ability = p?.Ability,
            };
        }).ToList();

    private List<object> BuildRaceRosterRows(Roster roster, IReadOnlyDictionary<string, EnteredCount> enteredCounts, IReadOnlyList<Journey> journeys)
    {
        // A race's level as journeys saw it (its /who may have shown an illusion instead).
        int RaceLevel(string race, Incarnation? i) =>
            Math.Max(i?.Level ?? 0, journeys.Where(j => j.Race == race).Select(j => j.Level).DefaultIfEmpty(0).Max());

        return ClassNames.Races.Select(r =>
        {
            var i = roster.Races.GetValueOrDefault(r);
            var p = Passives.GetValueOrDefault(r);
            var e = enteredCounts.GetValueOrDefault(Roster.Key(true, r));
            int lv = RaceLevel(r, i);
            return (object)new
            {
                key = r,
                name = r,
                rank = i?.Rank ?? 0,
                logged = i?.Seen.Count ?? 0,
                entered = e?.Count,
                enteredAt = e?.AsOf,
                level = lv > 0 ? lv : (int?)null,
                reincarnated = i?.Reincarnated,
                passive = p?.Description,
            };
        }).ToList();
    }

    /// <summary>
    /// What sharing sends for this character: all play in the logs, or only from <paramref name="since"/> on. The Settings
    /// preview and the uploads both use it. Runs on the tracker thread.
    /// </summary>
    public SharePayload SharePayload(string appVersion, byte[] salt, DateTime? since = null)
    {
        // What is sent keeps its trios as they were: not the pages' fill-back (docs/specs/trio-from-next-who.md).
        var sent = SentFacts();
        var journeys = WithLoadoutLevel(Analysis.Journeys.Build(sent, _engine.State, _options), _engine.State);
        var from = since ?? DateTime.MinValue;
        // Rows still in the batch reach the store at the next checkpoint (a few seconds).
        List<KillRecord> kills;
        List<LevelRecord> events;
        lock (_storeLock)
        {
            kills = _store.KillsSince(_logs.Key, from);
            events = _store.LevelEventsSince(_logs.Key, from);
        }
        return ShareBuilder.Build(appVersion, _logs.Server, _logs.Key, salt, AllVisits(), journeys,
            kills, events, _engine.State, _options, since, sent, _checkpoint.KeptFrom);
    }

    /// <summary>
    /// <see cref="SharePayload"/> and whether it can be trusted to say what the app no longer builds, read together on the
    /// tracker thread: false while a history read is going, the checkpoint is from an older engine, or no history was read
    /// (docs/specs/share-without-derived.md).
    /// </summary>
    public ShareRead ShareRead(string appVersion, byte[] salt, DateTime? since = null) =>
        new(SharePayload(appVersion, salt, since), HasHistory && !Importing && !NeedsRebuild && !_importFailed);

    /// <summary>The Ask page's tables from every source, solo and grouped together.</summary>
    public AskData AskData()
    {
        var (segments, _, _, _, outs) = AskSegments();
        return Analysis.AskData.From(segments, RouteAnalysis.FarmPatch, Now, onlyWithRate: true, clears: outs.Where(o => o.Reason == "ddd" && o.Segment.Completed).Select(o => o.Segment));
    }

    /// <summary>
    /// Every stretch of leveling the Ask page answers from: closed instance visits (crawls and others) and open-world hunts,
    /// each with its trio, its reincarnation rank then (times compare at rank 0) and how much of it was grouped. Left out under
    /// the DDD rule: visits from before the nerf where DDD did most of the damage, and open-world hunts from before it
    /// played on a bard trio or an unknown one (damage isn't kept outside instances, so a bard's DDD can't be ruled out there).
    /// Rebuilt when a visit closes, a hunt grows, a reincarnation lands, or the hour turns (the fade moves on).
    /// </summary>
    internal (List<LevelingSegment> Segments, int LeftOut, int OpenLeftOut, int BonusLeftOut, List<(string Reason, LevelingSegment Segment)> Out) AskSegments()
    {
        int n;
        lock (_historyLock) n = _history.Count;
        var s = _engine.State;
        string key = $"{n}|{s.Current?.Kills}|{s.Roster.RanksKey}|{SpellClasses != null}|{SettingsKey()}|{Now:yyyyMMddHH}";
        if (_askCache.Segments != null && _askCache.Key == key) return (_askCache.Segments, _askCache.LeftOut, _askCache.OpenLeftOut, _askCache.BonusLeftOut, _askCache.Out!);

        var outs = new List<(string Reason, LevelingSegment Segment)>();
        // The open world is visits now: each hunt, its loot and its deaths are on its visit (docs/specs/open-world-visits.md).
        var (segments, leftOut, openLeftOut, bonusLeftOut) = Facts().Segments([], [], [], _options, outs);
        _askCache = (key, segments, leftOut, openLeftOut, bonusLeftOut, outs);
        return (segments, leftOut, openLeftOut, bonusLeftOut, outs);
    }

    /// <summary>The Ask page's answer to one question (<see cref="Pages.AskPage.Build"/>), from your play and the players who share.</summary>
    public AskAnswer AskPage(AskQuery query)
    {
        var (segments, leftOut, openLeftOut, bonusLeftOut, outs) = AskSegments();
        var st = _engine.State;
        // The trio you're on: its most-reincarnated class sets the XP every answer is for.
        int rank = st.Roster.TrioRank(st.Trio?.Split('/'));
        return Pages.AskPage.Build(query, new AskInputs(segments, leftOut, openLeftOut, _options, LevelNow() ?? 1, st.Trio, rank,
            CommunityForYou(), Now, bonusLeftOut, FarmRate: FarmRateNow(), LeftOutSegments: outs,
            RankAtLevel: L => st.Roster.TrioRankAt(st.Trio?.Split('/'), L, _options.BaseCap)));
    }

    /// <summary>
    /// What every visit was (the live one too): its trio (/who, or carried and checked against the spells cast), rank,
    /// the DDD rule, how grouped it was. Every page reads these. Rebuilt when a visit closes, a reincarnation lands, the
    /// spell file arrives, or the live visit's casts grow by ten.
    /// </summary>
    public PlayFacts Facts()
    {
        int n;
        lock (_historyLock) n = _history.Count;
        var s = _engine.State;
        var key = $"{n}|{SpellClasses != null}|{s.Trio}|{s.Loadout}|{s.Stints.Count}|{s.Roster.RanksKey}|{s.Current?.Id}|{(s.Current?.Casts.Values.Sum() ?? 0) / 10}";
        if (_facts.Facts == null || _facts.Key != key)
        {
            Dictionary<string, (int Kills, int Party)> party;
            lock (_historyLock) party = new(_party);
            _facts = (key, PlayFacts.From(AllVisits(), s, SpellClasses, party, forPages: true));
        }
        return _facts.Facts;
    }

    /// <summary><see cref="Facts"/> as sharing sends them: the trios without the pages' fill-back, cached under the same key.</summary>
    private PlayFacts SentFacts()
    {
        Facts();
        var key = _facts.Key;
        if (_sentFacts.Facts == null || _sentFacts.Key != key)
        {
            Dictionary<string, (int Kills, int Party)> party;
            lock (_historyLock) party = new(_party);
            _sentFacts = (key, PlayFacts.From(AllVisits(), _engine.State, SpellClasses, party));
        }
        return _sentFacts.Facts;
    }

    /// <summary>
    /// Which trio was playing when (<see cref="Facts"/>), for the fight meter's "usual". The same object until the facts
    /// change, so a caller can tell when there's a new one.
    /// </summary>
    public TrioTimeline TrioTimeline()
    {
        var facts = Facts();
        if (_timeline.Facts != facts || _timeline.Timeline == null)
            _timeline = (facts, facts.Timeline(_engine.State.Stints));
        return _timeline.Timeline;
    }

    /// <summary>The trio behind every visit and how it's known (<see cref="Facts"/>).</summary>
    public IReadOnlyDictionary<string, TrioCall> Trios() => Facts().Calls;

    /// <summary>Each closed visit's most-cast spells ("Ward Undead ×12"): why it got the trio it did.</summary>
    public Dictionary<string, string[]> CastSummary() => AllVisits().Where(v => v.Closed).ToDictionary(v => v.Id,
        v => v.Casts.OrderByDescending(c => c.Value).Take(5).Select(c => $"{c.Key} ×{c.Value}").ToArray());

    /// <summary>Waits for the spell file (read in the background) so the Plan can say what each class did. False on timeout.</summary>
    public bool WaitForGameData(TimeSpan timeout)
    {
        try { return _spellClasses.Wait(timeout); }
        catch (AggregateException) { return false; }
    }

    /// <summary>
    /// The beta's words on like-for-like and where the hours went: the line of the relevel the trio on now is playing (so one set down never says "leveling now"),
    /// and each line named as History's trio lines are (<paramref name="names"/>, null off the beta).
    /// </summary>
    internal static RelevelPaceResult PacesNow(RelevelPaceResult paces, Journey? now, HistoryPage? names)
    {
        if (now == null && names == null) return paces;
        var lines = paces.Paces.Select(p => p with
        {
            Now = now != null && p.TrioKey == now.TrioKey && p.Number == now.Number,
            Name = names == null ? null : ClassHistoryPage.NameOf(names, p.TrioKey, p.Start, p.End) ?? p.Trio,
        }).ToList();
        var detours = names == null ? paces.Detours : paces.Detours.Select(d => d with
        {
            Line = lines.FirstOrDefault(p => p.TrioKey == d.TrioKey && p.Number == d.Number)?.Name is { } n ? $"{n}: {d.Rest}" : null,
        }).ToList();
        return paces with { Paces = lines, Detours = detours };
    }

    /// <summary>History → Relevels: each relevel's pace against your others in the same places, and where the hours went.</summary>
    public RelevelPaceResult RelevelPaceData(List<Journey>? journeys = null) =>
        RelevelPaces.Build(Facts(), journeys ?? Journeys(), _options);
}

