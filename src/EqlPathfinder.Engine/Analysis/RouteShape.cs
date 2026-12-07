using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

// docs/specs/routes-you-can-shape.md: the choice in force, Like you play, pins, the token's places, travel. Plain inputs and outputs, worked out when shown.

/// <summary>A dungeon the player wants on the route: the game's base zone name (<c>The Ruins of Old Paineel</c>) and a difficulty 0 to 4, or none (the cheapest one for the choice).</summary>
public sealed record RoutePin(string Place, int? Difficulty = null);

/// <summary>
/// A choice a relevel follows from here (docs/specs/route-state-per-relevel.md D3): the relevel's key (<see cref="Journeys.RelevelKey(string, DateTime)"/>), the word
/// (<see cref="RoutePrefs.Fastest"/> or <see cref="RoutePrefs.MostMotes"/>) and the level it was picked at (docs/specs/off-route-both-ways.md D5; null in an entry from before levels were saved, never filled in).
/// </summary>
public sealed record RouteFromHere(string Relevel, string Choice, int? Level = null);

/// <summary>
/// What a character saved (settings.json, <c>AppSettings.Routes</c>): the choice as a word, so a later version's word reads back here, pins, and the token switch.
/// No entry means the player never chose.
/// </summary>
public sealed record RoutePrefs
{
    /// <summary>Relevels with a saved "from here" choice at most (open relevels are a handful; a hand-edited file stays small).</summary>
    public const int MaxFromHere = 16;

    public const string LikeYouPlay = "likeYouPlay";
    public const string MostMotes = "mostMotes";
    public const string Balanced = "balanced";
    public const string Fastest = "fastest";
    /// <summary>A row of Ask's table: the hardest difficulty below <see cref="SwitchLevel"/>, then fastest.</summary>
    public const string Row = "row";
    /// <summary>See the world (docs/specs/routes-explore.md): Balanced's difficulties at the places you have been least. An older app reads it as Like you play.</summary>
    public const string SeeTheWorld = "seeTheWorld";

    /// <summary>Pins at most (each is a stop the solver must place among the token's places in about 50 levels).</summary>
    public const int MaxPins = 8;

    public string Choice { get; init; } = Fastest;
    public int? SwitchLevel { get; init; }
    public List<RoutePin> Pins { get; init; } = [];
    public bool FitToken { get; init; } = true;
    /// <summary>Try a place with few visits now and then (docs/specs/routes-explore.md): on unless the player turned it off. An older app ignores it.</summary>
    public bool Try { get; init; } = true;
    /// <summary>
    /// Fastest from here (docs/specs/route-one-answer.md D3): the key of the relevel it was picked on (<see cref="Journeys.RelevelKey"/>). It holds for that relevel only:
    /// any other key, or no relevel open, reads <see cref="Choice"/>. It holds a clock time, so it stays in settings.json and is never in a code or sent.
    /// </summary>
    public string? FastestFor { get; init; }
    /// <summary>
    /// One entry for each relevel that follows a choice from here (docs/specs/route-state-per-relevel.md): its key and the word. <see cref="FastestFor"/> is what older versions saved and is read only.
    /// An older app ignores this property. It holds clock times, so it stays in settings.json.
    /// </summary>
    public List<RouteFromHere> FromHere { get; init; } = [];

    /// <summary>The words that hold from here (docs/specs/off-route-both-ways.md D3, D4): the notice's two offers. Any other word in an entry reads as the saved choice.</summary>
    public static bool HoldsFromHere(string? word) => word is Fastest or MostMotes;

    /// <summary>
    /// The entry in force for the relevel: its entry in <see cref="FromHere"/> when its word holds, else Fastest with no level when <see cref="FastestFor"/> is its key or its old form
    /// (<paramref name="oldKey"/>); null for none (an entry with another word is kept as written and reads as the saved choice).
    /// </summary>
    public RouteFromHere? FromHereFor(string? key, string? oldKey)
    {
        if (key == null) return null;
        if ((FromHere ?? []).FirstOrDefault(e => e.Relevel == key) is { } entry) return HoldsFromHere(entry.Choice) ? entry : null;
        return FastestFor is { } f && (f == key || f == oldKey) ? new RouteFromHere(key, Fastest) : null;
    }

    /// <summary>The saved choice's word as the route reads it: a known word (a row with its level), else Fastest. <see cref="RouteStrategies.Resolve"/> says what that reads as.</summary>
    public static string SavedWord(RoutePrefs? saved) =>
        saved?.Choice is { } c && KnownChoice(c) && !(c == Row && saved.SwitchLevel == null) ? c : Fastest;

    public static bool KnownChoice(string? word) => RouteStrategies.Known(word);

    /// <summary>
    /// Whose entry a <c>routeChoice</c> or <c>route</c> setting changes: the character being tracked, or before there is one (a first run) the
    /// one the tour names. The tracked one wins, so a tour key left set never takes a later character's entry.
    /// </summary>
    public static string? Owner(string? tracked, string? tour) => tracked ?? tour;

    /// <summary>What <c>route</c> (Use this route) and <c>routeChoice</c> save: the engine's check, and a new choice ends Fastest from here (a page can't set one).</summary>
    public static RoutePrefs? ToSave(RoutePrefs? asked, int cap) => Check(asked, cap) is { } ok ? ok with { FastestFor = null, FromHere = [] } : null;

    /// <summary>The entry already there (or a new one, which counts as having chosen) with <paramref name="word"/> from <paramref name="level"/> for the relevel's key, in a new list that keeps the other relevels'; null with no key, a word that doesn't hold from here, or a level outside 1 to the cap.</summary>
    public static RoutePrefs? FromHereFrom(RoutePrefs? old, string? relevelKey, string? word, int? level, int cap) => relevelKey == null || !HoldsFromHere(word) ? null
        : Check((old ?? new RoutePrefs()) with { FromHere = (old?.FromHere ?? []).Where(e => e.Relevel != relevelKey).Append(new RouteFromHere(relevelKey, word!, level)).ToList() }, cap);

    /// <summary>Fastest from here with no level: 11-29's entry, which older tests build.</summary>
    public static RoutePrefs? FastestFrom(RoutePrefs? old, string? relevelKey, int cap) => FromHereFrom(old, relevelKey, Fastest, null, cap);

    /// <summary>
    /// The engine's one check for what the page sends (<c>routeChoice</c>, <c>route</c>): a known word, a switch level inside the cap (a row needs one),
    /// at most <see cref="MaxPins"/> pins with a place and a difficulty 0 to 4 or none, one pin a place (a second replaces the first). Null: refused.
    /// </summary>
    public static RoutePrefs? Check(RoutePrefs? p, int cap)
    {
        if (p == null || !KnownChoice(p.Choice)) return null;
        if (p.SwitchLevel is { } s && (s < 2 || s > cap)) return null;
        if (p.Choice == Row && p.SwitchLevel == null) return null;
        var pins = new List<RoutePin>();
        foreach (var pin in p.Pins ?? [])
        {
            if (string.IsNullOrWhiteSpace(pin?.Place) || pin.Difficulty is < 0 or > 4) return null;
            var place = pin.Place.Trim();
            pins.RemoveAll(x => RouteShape.SamePlace(x.Place, place));
            pins.Add(pin with { Place = place });
        }
        if (pins.Count > MaxPins) return null;
        if (p.FastestFor is { } f && (f.Length < 1 || f.Length > 80)) return null;
        if (p.FromHere is not { } from || from.Count > MaxFromHere || from.Any(e => e == null || e.Relevel is not { Length: >= 1 and <= 80 } || e.Choice is not { Length: >= 1 and <= 20 } || e.Level is < 1 || e.Level > cap)) return null;
        return p with { Pins = pins, FromHere = from.GroupBy(e => e.Relevel).Select(g => g.Last()).ToList(), SwitchLevel = p.Choice == Row ? p.SwitchLevel : null };
    }
}

/// <summary>A route question: the choice and everything that shapes it.</summary>
public sealed record RouteAsk(RouteChoice Choice, double FarmRate, int From, int To)
{
    public IReadOnlyList<RoutePin> Pins { get; init; } = [];
    /// <summary>The reinc token's listed places not yet done this round, and how many more the token needs (0: don't fit any).</summary>
    public IReadOnlyList<string> TokenPlaces { get; init; } = [];
    public int TokenStillNeeded { get; init; }
    public double MinutesPerMove { get; init; }
    /// <summary>Like you play: each level's difficulty (<see cref="RouteShape.LikeYouPlay"/>); a level it has no entry for takes any option.</summary>
    public IReadOnlyDictionary<int, int>? Played { get; init; }
    /// <summary>Levels held to one cell before the solve: a try's place, or See the world's picks (<see cref="RouteExplore"/>). A level it has no entry for is solved.</summary>
    public IReadOnlyDictionary<int, RouteCell>? Held { get; init; }
    /// <summary>A row: levels below this keep the hardest difficulty up to <see cref="HighDifficulty"/>, the rest follow <see cref="Choice"/>.</summary>
    public int? SwitchLevel { get; init; }
    public int HighDifficulty { get; init; } = 4;
    /// <summary>The trio levels on past the cap (Campaign's plan): a run after the ding then saves the levels its XP is banked toward. Else its XP counts for nothing.</summary>
    public bool BanksPastCap { get; init; }
    /// <summary>A place left out of levels <c>From</c> up to <c>To</c> (the next best way round a stop, <see cref="RouteAnswers"/>); every other level is held with <see cref="Held"/>.</summary>
    public RouteWithout? Without { get; init; }
}

/// <summary>A zone (any difficulty) a solve may not use at levels <see cref="From"/> up to <see cref="To"/>.</summary>
public sealed record RouteWithout(string Place, int From, int To);

/// <summary>Where a pin landed: its difficulty and levels, and the hours it adds (0: already on the route). Null levels: no numbers yet.</summary>
public sealed record PinPlace(RoutePin Pin, int? Difficulty, int? From, int? To, double? ExtraHours)
{
    /// <summary>Played as one finished crawl at the tick of <see cref="RunLevel"/> (<see cref="From"/> and <see cref="To"/> are that level and the next).</summary>
    public bool Run { get; init; }
    public int? RunLevel { get; init; }
    public bool Ding { get; init; }
    public string? Words => Run && RunLevel is { } l ? RouteShape.RunAtWords(l, Ding) : null;
}

/// <summary>A token place the route fits: what it added when fitted (0: it was already on the route), and the run it is played as, if it is one.</summary>
public sealed record TokenFit(string Place, double ExtraHours, RouteCrawl? Run);

/// <summary>A shaped route: the plan, its moves between places and their hours, the pins, the token places it visits and what fitting them costs.</summary>
public sealed record ShapedRoute(RoutePlan Plan, int Moves, double TravelHours, IReadOnlyList<PinPlace> Pins, IReadOnlyList<string> TokenPlaces, double? TokenExtraHours)
{
    public IReadOnlyList<TokenFit> TokenFits { get; init; } = [];
    public double Hours => Plan.Hours + Plan.Runs.Sum(r => r.Hours) + TravelHours;
    public double T5 => Plan.T5 + Plan.Runs.Sum(r => r.T5);

    /// <summary>The level the hours reach: the first gap (a level with no numbers), else <paramref name="to"/>, where the route ends.</summary>
    public int ReachesTo(int to) => Plan.Gaps.Count > 0 ? Plan.Gaps.Min() : to;

    /// <summary>The hours to <see cref="ReachesTo"/>: a level past a gap (it has numbers, the solve goes on) is never added in, nor the move to a place that starts past it.</summary>
    public double HoursReaching(int to)
    {
        int reach = ReachesTo(to);
        if (Plan.Gaps.Count == 0) return Hours;
        return Plan.Steps.Where(s => s.Level < reach).Sum(s => s.Hours) + Plan.Runs.Where(r => r.Level < reach).Sum(r => r.Hours) + TravelHoursReaching(to);
    }

    /// <summary>The Major-eq to <see cref="ReachesTo"/>, counted as <see cref="HoursReaching"/> counts the hours.</summary>
    public double T5Reaching(int to)
    {
        int reach = ReachesTo(to);
        return Plan.Gaps.Count == 0 ? T5 : Plan.Steps.Where(s => s.Level < reach).Sum(s => s.T5) + Plan.Runs.Where(r => r.Level < reach).Sum(r => r.T5);
    }

    /// <summary>The moves between places that start below <see cref="ReachesTo"/>: the places played in order (a run at a level before its step), each change of place one move.</summary>
    public int MovesReaching(int to)
    {
        int reach = ReachesTo(to);
        if (Plan.Gaps.Count == 0 || Moves == 0) return Moves;
        var played = Plan.Runs.Where(r => r.Level < reach).Select(r => (r.Level, Order: 0, Place: RouteShape.PlaceKey(r.Place)))
            .Concat(Plan.Steps.Where(s => s.Level < reach).Select(s => (s.Level, Order: 1, Place: RouteShape.PlaceKey(s.Cell.Place))))
            .OrderBy(x => x.Level).ThenBy(x => x.Order).Select(x => x.Place).ToList();
        int below = 0;
        for (int i = 1; i < played.Count; i++) if (played[i] != played[i - 1]) below++;
        return Math.Min(below, Moves);
    }

    /// <summary>The hours of <see cref="MovesReaching"/>.</summary>
    public double TravelHoursReaching(int to) => Moves == 0 ? 0 : MovesReaching(to) * TravelHours / Moves;
}

internal static class RouteShape
{
    /// <summary>
    /// The choice in force for a saved route and the number of finished relevels: what was saved; Fastest is the default and what a word this version
    /// doesn't know reads as; Like you play needs a finished relevel, else Fastest; a row needs its level.
    /// </summary>
    public static string InForce(RoutePrefs? prefs, int finishedRelevels)
    {
        string word = prefs?.Choice ?? RoutePrefs.Fastest;
        if (word is RoutePrefs.MostMotes or RoutePrefs.Balanced or RoutePrefs.Fastest or RoutePrefs.SeeTheWorld) return word;
        if (word == RoutePrefs.Row && prefs?.SwitchLevel != null) return word;
        return word == RoutePrefs.LikeYouPlay && finishedRelevels > 0 ? RoutePrefs.LikeYouPlay : RoutePrefs.Fastest;
    }

    /// <summary>The engine's choice for a saved word: a row is Fastest around its switch level, and any word it doesn't know is Balanced.</summary>
    public static RouteChoice ChoiceOf(string word) => word switch { RoutePrefs.MostMotes => RouteChoice.MostMotes, RoutePrefs.Fastest or RoutePrefs.Row => RouteChoice.Fastest, _ => RouteChoice.Balanced };

    /// <summary>The ask for a choice in force (<see cref="InForce"/>) with the saved pins, the player's own legs (Like you play) or switch level (a row): one wiring for Ask's route and Home's.</summary>
    public static RouteAsk AskFor(string choice, RoutePrefs? prefs, IReadOnlyList<IReadOnlyDictionary<int, int>> finished, double farmRate, int from, int cap) =>
        new(ChoiceOf(choice), farmRate, from, cap)
        {
            Pins = prefs?.Pins ?? [],
            Played = choice == RoutePrefs.LikeYouPlay ? LikeYouPlay(finished) : null,
            SwitchLevel = choice == RoutePrefs.Row ? prefs?.SwitchLevel : null,
        };

    /// <summary>Like you play: each level's difficulty from the last three finished relevels (newest first), the one played most there; a tie goes to the newest. Null with none.</summary>
    public static IReadOnlyDictionary<int, int>? LikeYouPlay(IReadOnlyList<IReadOnlyDictionary<int, int>> finishedNewestFirst)
    {
        var last = finishedNewestFirst.Take(3).ToList();
        if (last.Count == 0) return null;
        var route = new Dictionary<int, int>();
        var open = new List<int>();
        foreach (var level in last.SelectMany(r => r.Keys).Distinct())
        {
            var votes = last.Select((r, i) => (Has: r.TryGetValue(level, out var d) && d != NoVote, D: d, I: i)).Where(x => x.Has).ToList();
            if (votes.Count == 0) { open.Add(level); continue; }
            var best = votes
                .GroupBy(x => x.D).OrderByDescending(g => g.Count()).ThenBy(g => g.Min(x => x.I)).First();
            route[level] = best.Key;
        }
        var smooth = SmoothFlips(route);
        // a level only a token run covered takes the nearest level that has a difficulty (the earlier on a tie)
        if (smooth.Count == 0) return null;
        var had = smooth.ToList();                  // search what was played, never what this loop has filled
        foreach (var level in open)
            smooth[level] = had.OrderBy(kv => Math.Abs(kv.Key - level)).ThenBy(kv => kv.Key).First().Value;
        return smooth;
    }

    /// <summary>
    /// A stretch of one or two levels takes the longer neighbour's difficulty (the earlier on a tie; the first or last stretch has only one neighbour),
    /// shortest first, so a mixed history holds one difficulty until your relevels really switch for three levels or more.
    /// </summary>
    private static Dictionary<int, int> SmoothFlips(Dictionary<int, int> route)
    {
        var runs = new List<(int D, List<int> Levels)>();
        foreach (var level in route.Keys.OrderBy(L => L))
            if (runs.Count > 0 && runs[^1].D == route[level]) runs[^1].Levels.Add(level);
            else runs.Add((route[level], [level]));
        while (true)
        {
            int at = -1;
            for (int i = 0; runs.Count > 1 && i < runs.Count; i++)
                if (runs[i].Levels.Count <= 2 && (at < 0 || runs[i].Levels.Count < runs[at].Levels.Count)) at = i;
            if (at < 0) break;
            int into = at == 0 ? 1 : at == runs.Count - 1 ? at - 1 : runs[at + 1].Levels.Count > runs[at - 1].Levels.Count ? at + 1 : at - 1;
            runs[into].Levels.AddRange(runs[at].Levels);
            runs.RemoveAt(at);
            // equal neighbours now touch: one stretch
            if (at < runs.Count && at > 0 && runs[at - 1].D == runs[at].D)
            {
                runs[at - 1].Levels.AddRange(runs[at].Levels);
                runs.RemoveAt(at);
            }
        }
        return runs.SelectMany(r => r.Levels.Select(L => (L, r.D))).ToDictionary(x => x.L, x => x.D);
    }

    /// <summary>
    /// The difficulty a finished relevel played each level at: its crawl legs, a level to the difficulty of the leg that gained it.
    /// A single crawl at a place the token listed that day is a token run, not a choice of difficulty: its levels read <see cref="NoVote"/>.
    /// </summary>
    public static IReadOnlyDictionary<int, int> PlayedBy(Journey j, IReadOnlyList<Expansion>? expansions = null)
    {
        var map = new Dictionary<int, int>();
        var listed = ReincToken.ListOn(j.Start, expansions);
        foreach (var leg in j.Route)
            if (leg is { Kind: "crawl", Difficulty: { } d, LevelFrom: { } a, LevelTo: { } b })
            {
                bool tokenRun = leg.Crawls == 1 && listed.Any(p => SamePlace(p, leg.BaseZone));
                for (int L = a; L < b; L++) map.TryAdd(L, tokenRun ? NoVote : d);
            }
        return map;
    }

    /// <summary>What <see cref="PlayedBy"/> reads for a level a token run gained: it votes for no difficulty.</summary>
    public const int NoVote = -1;

    /// <summary>Two zone names are one place: the game's base name with or without "The", any case.</summary>
    public static bool SamePlace(string a, string b) =>
        string.Equals(LevelingSegment.ZoneName(a.Trim()), LevelingSegment.ZoneName(b.Trim()), StringComparison.OrdinalIgnoreCase);

    /// <summary>A choice's words for where it switches: "D4 to 40, then fastest", "D4 all the way", "fastest all the way" (no D4 at all).</summary>
    public static string SwitchWords(int? switchLevel, int from, int to) =>
        switchLevel is not { } s || s <= from ? "fastest all the way" : s >= to ? "D4 all the way" : $"D4 to {s}, then fastest";

    /// <summary>
    /// What a route does, read from every level it plays (not its last D4), by one rule: D4 at every level is "D4 all the way"; one or two levels
    /// off D4 are "D4 all but 40"; D4 from the start up to a level is "D4 to 40, then D3"; otherwise the D4 ranges, "D4 at 39–43, 46–50 · D1–D3 elsewhere"
    /// (more than three ranges: "D4 at 30 of 49 levels · ..."). The others are named by what the route really plays there, never a guess.
    /// With no D4 it names those: "D3 all the way", "D0–D2 all the way". A level with no numbers is skipped.
    /// </summary>
    public static string RouteWords(IReadOnlyList<RouteStep> steps, int from, int to, int? end = null)
    {
        // "all the way" only when the hours reach the route's end (<paramref name="end"/>, default <paramref name="to"/>); short of it they stop at "to".
        string rest = end is { } e && to < e ? $"to {to}" : "all the way";
        var all = steps.OrderBy(s => s.Level).Select(s => (s.Level, D: s.Cell.Difficulty)).ToList();
        if (all.Count == 0) return "no levels on the way";
        var low = all.Where(x => x.D < 4).ToList();
        if (low.Count == all.Count) return $"{Diffs(low.Select(x => x.D))} {rest}";
        if (low.Count == 0) return $"D4 {rest}";
        string others = Diffs(low.Select(x => x.D));
        int prefix = all.TakeWhile(x => x.D >= 4).Count();
        if (prefix > 0 && low.Count == all.Count - prefix) return $"D4 to {all[prefix - 1].Level + 1}, then {others}";
        if (low.Count <= 2) return $"D4 all but {string.Join(" and ", low.Select(x => x.Level))}";
        var ranges = Ranges(all.Select(x => (x.Level, x.D >= 4)).ToList());
        return ranges.Count > 3
            ? $"D4 at {all.Count - low.Count} of {all.Count} levels · {others} elsewhere"
            : $"D4 at {string.Join(", ", ranges)} · {others} elsewhere";
    }

    /// <summary>A route whose words equal another's but whose places differ: add where, "D4 all the way, quicker places 39–50" (nowhere: the words as they were).</summary>
    public static string WordsWhereItDiffers(string words, IReadOnlyList<RouteStep> steps, IReadOnlyList<RouteStep> other)
    {
        var theirs = other.ToDictionary(s => s.Level, s => s.Cell.Place);
        var marks = steps.OrderBy(s => s.Level).Select(s => (s.Level, theirs.TryGetValue(s.Level, out var p) && !string.Equals(p, s.Cell.Place, StringComparison.OrdinalIgnoreCase))).ToList();
        var ranges = Ranges(marks);
        return ranges.Count == 0 ? words : $"{words}, quicker places {string.Join(", ", ranges)}";
    }

    /// <summary>The runs of consecutive marked levels as "from–to" (to: the level after the last).</summary>
    private static List<string> Ranges(IReadOnlyList<(int Level, bool On)> levels)
    {
        var ranges = new List<string>();
        for (int i = 0; i < levels.Count;)
        {
            if (!levels[i].On) { i++; continue; }
            int j = i;
            while (j + 1 < levels.Count && levels[j + 1].On) j++;
            ranges.Add($"{levels[i].Level}–{levels[j].Level + 1}");
            i = j + 1;
        }
        return ranges;
    }

    private static string Diffs(IEnumerable<int> ds)
    {
        int lo = ds.Min(), hi = ds.Max();
        return lo == hi ? $"D{lo}" : $"D{lo}–D{hi}";
    }

    /// <summary>A row of the switch-level table by its words: the whole range fastest reads with its levels.</summary>
    public static string RowName(int switchLevel, int from, int to) =>
        switchLevel <= from ? $"Fastest {from}–{to}" : SwitchWords(switchLevel, from, to);

    /// <summary>
    /// Balanced's price of an hour in words for the page: the Major-eq an extra hour of D4 has to earn, and where the farm rate it is a multiple of comes from.
    /// The rate stays the app's default, 50 Major-eq/h, until your own is known (the user decided 11-25).
    /// </summary>
    public static (double Threshold, string Words) BalancedPrice(double farmRate) =>
        (RouteModel.BalancedTimesFarmRate * farmRate,
         $"{(RouteModel.BalancedTimesFarmRate == 2 ? "twice" : RouteModel.BalancedTimesFarmRate + " times")} the {Math.Round(farmRate)} Major-eq/h a trio farming motes usually earns");

    /// <summary>Where a run is played, lower case for a chip or a pin row: "one run at 46", "one run at 50, after the ding".</summary>
    public static string RunAtWords(int level, bool ding) => ding ? $"one run at {level}, after the ding" : $"one run at {level}";

    /// <summary>A run's leg line: "One run at 46 · 70% of a level"; after the ding "One run at 50, after the ding", with its XP filling the cap's bar when the trio levels on.</summary>
    public static string RunLegWords(RouteCrawl run, bool banked, int cap) =>
        run.Ding ? $"One run at {run.Level}, after the ding" + (banked ? $" · its XP fills {cap}'s bar" : "")
        : run.Reaches > run.Level ? $"One run at {run.Level} · reaches {run.Reaches}" + (run.Past && banked ? $" · the rest is banked in {cap}'s bar" : "")
        : $"One run at {run.Level} · {ShareWords(run.Levels)}";

    /// <summary>A run's XP under a level as the game's bar shows it, to the nearest 10% and at most 90%: a run that doesn't ding never reads as a whole level.</summary>
    public static string ShareWords(double levels) =>
        Math.Min(90, Math.Max(10, (int)Math.Round(levels * 10, MidpointRounding.AwayFromZero) * 10)) + "% of a level";

    /// <summary>A cell's place without its " D4".</summary>
    public static string BaseName(string place) => BaseOf(place);

    private static string BaseOf(string place) =>
        place.Length > 3 && place[^3] == ' ' && place[^2] == 'D' && char.IsDigit(place[^1]) ? place[..^3] : place;

    internal static string PlaceKey(string place) => Key(place);

    private static string Key(string place) => LevelingSegment.ZoneName(BaseOf(place)).ToLowerInvariant();

    // ---- the solver: one place and difficulty per level; a move between places costs its minutes, and so does a change of difficulty; a crawl is played at the tick of a level, before it

    /// <summary>
    /// <see cref="Credit"/> is hours the XP of a run after the ding is worth (only for a trio that levels on): it counts in the choice, never in the hours shown.
    /// <see cref="Crawls"/> are the runs played just before this level's step; <see cref="Ding"/> the ones after the last (on the last node only).
    /// </summary>
    private sealed record Node(RouteStep Step, string Place, string Key, Node? Prev, double Hours, double T5, int Moves, IReadOnlyList<RouteCrawl> Crawls, double LevelHours,
        IReadOnlyList<RouteCrawl> Ding, double Credit = 0);
    private sealed record Run(Node? End, List<int> Gaps, IReadOnlyDictionary<RouteCrawl, (int Start, int Reaches, bool Past)> Reach);

    private static double Eff(Node n) => n.Hours - n.Credit;
    private static double Score(Node n, double? v) => v is { } value ? n.T5 - value * Eff(n) : -Eff(n);

    private static bool Better(Node a, Node b, double? v)
    {
        double sa = Score(a, v), sb = Score(b, v);
        if (sa > sb + 1e-12) return true;
        if (sa < sb - 1e-12) return false;
        if (v == null) return a.T5 > b.T5 + 1e-12 || (Math.Abs(a.T5 - b.T5) <= 1e-12 && a.Moves < b.Moves);
        return Eff(a) < Eff(b) - 1e-12 || (Math.Abs(Eff(a) - Eff(b)) <= 1e-12 && a.Moves < b.Moves);
    }

    private static bool BetterRun(Run a, Run b, double? v) => a.End != null && (b.End == null || Better(a.End, b.End, v));

    internal static double? ValueOfHour(RouteAsk ask) => ask.Choice switch
    {
        RouteChoice.Fastest => null,
        RouteChoice.MostMotes => 0,
        _ => RouteModel.BalancedTimesFarmRate * ask.FarmRate,
    };

    private static readonly IReadOnlyList<RouteCrawl> NoCrawls = [];

    /// <summary>Plays <paramref name="crawls"/> from the place the route is at (<paramref name="at"/>): their hours and Major-eq, and a move into each place that isn't it.</summary>
    private static (double Hours, double T5, int Moves, string? At) Play(IEnumerable<RouteCrawl> crawls, string? at, double travel)
    {
        double h = 0, t5 = 0;
        int moves = 0;
        foreach (var c in crawls)
        {
            string ck = Key(c.Place);
            if (at != null && at != ck) { h += travel; moves++; }
            at = ck;
            h += c.Hours; t5 += c.T5;
        }
        return (h, t5, moves, at);
    }

    /// <summary>
    /// A move between places and a change of difficulty at the same place each cost one move's minutes in the solve, so the route switches difficulty only where
    /// the switch pays (a repeat of the same difficulty is a fresh instance too, so this is a steadiness cost, not time spent). Only a move between places counts
    /// in <c>Moves</c> and the hours shown. Each level keeps the best state per (place, difficulty) and the best two overall: an option's best predecessor is
    /// its own key (no cost), a state of its place (the switching cost), or the best other state (a move). A level that holds runs tries every state, because
    /// a run's move depends on where the route was.
    /// </summary>
    private static Run Solve(RouteAsk ask, Func<int, IReadOnlyList<RouteStep>> options, IReadOnlyDictionary<int, RouteStep> forced, IReadOnlyDictionary<int, List<RouteCrawl>> crawls, Func<int, double> penalty)
    {
        double? v = ValueOfHour(ask);
        var (covered, reach) = Cover(ask, options, forced, crawls, penalty);
        double cost = ask.MinutesPerMove / 60;
        var states = new Dictionary<string, Node>();
        var gaps = new List<int>();
        for (int L = ask.From; L < ask.To; L++)
        {
            IReadOnlyList<RouteStep> opts = forced.TryGetValue(L, out var f) ? [f] : options(L);
            if (opts.Count == 0)
            {
                if (!reach.Values.Any(r => r.Start <= L && L < r.Reaches)) gaps.Add(L);   // a run that crosses a level plays it: it is no gap
                continue;
            }
            IReadOnlyList<RouteCrawl> here = crawls.TryGetValue(L, out var cs) ? cs : NoCrawls;
            double save = covered.GetValueOrDefault(L);      // what the runs' XP gives of this level's bar, carried on from the levels before it
            Node? top1 = null, top2 = null;
            foreach (var s in states.Values)
            {
                if (top1 == null || Better(s, top1, v)) (top1, top2) = (s, top1);
                else if (top2 == null || Better(s, top2, v)) top2 = s;
            }
            var next = new Dictionary<string, Node>();
            foreach (var o in opts)
            {
                string place = Key(o.Cell.Place), key = place + " D" + o.Cell.Difficulty;
                // a run's XP saves levels, taken off the part of the level still to play (the start level's rest, else the whole of it)
                double share = Math.Max(0, o.Share - save), kept = o.Share > 1e-9 ? share / o.Share : 0;
                var step = save > 0 ? o with { Hours = o.Hours * kept, T5 = o.T5 * kept, Share = share } : o;
                Node? best = null;
                void Try(Node? prev)
                {
                    var (h, t5, runMoves, at) = Play(here, prev?.Place, cost);
                    bool move = at != null && at != place, switched = !move && here.Count == 0 && prev != null && prev.Key != key;
                    var n = new Node(step, place, key, prev, (prev?.Hours ?? 0) + h + step.Hours + (move || switched ? cost : 0), (prev?.T5 ?? 0) + t5 + step.T5,
                        (prev?.Moves ?? 0) + runMoves + (move ? 1 : 0), here, o.Hours, NoCrawls);
                    if (best == null || Better(n, best, v)) best = n;
                }
                if (states.Count == 0) Try(null);
                else
                {
                    if (here.Count > 0) foreach (var s in states.Values) Try(s);   // a run's move depends on where the route was: every state
                    else
                    {
                        if (states.TryGetValue(key, out var same)) Try(same);
                        foreach (var s in states.Values) if (s.Place == place && s.Key != key) Try(s);   // at most one per difficulty
                        if (top1 != null && top1.Key != key) Try(top1);
                        else if (top2 != null) Try(top2);
                    }
                }
                if (!next.TryGetValue(key, out var old) || Better(best!, old, v)) next[key] = best!;
            }
            states = next;
        }
        Node? end = null;
        var ding = crawls.TryGetValue(ask.To, out var dc) ? dc : NoCrawls;
        foreach (var n0 in states.Values)
        {
            var n = n0;
            if (ding.Count > 0)
            {
                var (h, t5, moves, _) = Play(ding, n0.Place, cost);
                n = n0 with { Hours = n0.Hours + h, T5 = n0.T5 + t5, Moves = n0.Moves + moves, Ding = ding, Credit = ask.BanksPastCap ? Math.Min(1, ding.Sum(c => c.Levels)) * n0.LevelHours : 0 };
            }
            if (end == null || Better(n, end, v)) end = n;
        }
        return new Run(end, gaps, reach);
    }

    /// <summary>
    /// What a run's XP gives of each level's bar, and the level each run reaches. The XP of a whole clear is in rank-0 bars (levels times that level's penalty): it takes
    /// what is left of the level it is played at, then each level after it at that level's own penalty (the bigger bar of this relevel, never the levels the old crawl
    /// gained). Runs follow one another; none is worth anything after the ding. Independent of the places picked, so the solve reads it once.
    /// </summary>
    private static (Dictionary<int, double> Save, Dictionary<RouteCrawl, (int Start, int Reaches, bool Past)> Reach) Cover(RouteAsk ask, Func<int, IReadOnlyList<RouteStep>> options,
        IReadOnlyDictionary<int, RouteStep> forced, IReadOnlyDictionary<int, List<RouteCrawl>> crawls, Func<int, double> penalty)
    {
        var save = new Dictionary<int, double>();
        var reach = new Dictionary<RouteCrawl, (int, int, bool)>();
        double ShareOf(int level) => level != ask.From ? 1 : (forced.TryGetValue(level, out var f) ? f : options(level).FirstOrDefault())?.Share ?? 1;
        int at = ask.From;
        double left = ShareOf(at);   // of the bar at `at`
        foreach (var c in crawls.Values.SelectMany(x => x).Where(c => !c.Ding && c.Level < ask.To).OrderBy(c => c.Level))
        {
            if (c.Level > at) { at = c.Level; left = ShareOf(at); }
            int start = at;   // a run inside the one before it starts where that one stops
            double xp = c.Levels * penalty(c.Level);
            while (xp > 1e-9 && at < ask.To)
            {
                double take = Math.Min(xp, left * penalty(at));
                save[at] = save.GetValueOrDefault(at) + take / penalty(at);
                xp -= take;
                left -= take / penalty(at);
                if (left > 1e-9) break;
                at++;
                left = 1;
            }
            reach[c] = (Math.Min(start, ask.To), Math.Min(at, ask.To), at >= ask.To && xp > 1e-9);
        }
        return (save, reach);
    }

    private static (RoutePlan Plan, int Moves) PlanOf(Run run)
    {
        var steps = new List<RouteStep>();
        var crawls = new List<RouteCrawl>();
        for (var n = run.End; n != null; n = n.Prev) { steps.Add(n.Step); crawls.InsertRange(0, n.Crawls); }
        steps.Reverse();
        crawls.AddRange(run.End?.Ding ?? NoCrawls);
        crawls = crawls.Select(c => run.Reach.TryGetValue(c, out var r) ? c with { Level = r.Start, Reaches = r.Reaches, Past = r.Past } : c).ToList();
        return (new RoutePlan(steps, run.Gaps) { Runs = crawls }, run.End?.Moves ?? 0);
    }

    private static double HoursOf(Run run, double minutesPerMove)
    {
        var (plan, moves) = PlanOf(run);
        return plan.Hours + plan.Runs.Sum(r => r.Hours) + moves * minutesPerMove / 60;
    }

    private sealed record Placed(Run Run, RouteStep? Step, RouteCrawl? Crawl);

    /// <summary>
    /// The route for a question, with pins, token places and travel (exact for the choice and travel; each pin, then each token place, goes greedily where it adds least).
    /// A pin or token place is at least one run (docs/specs/token-runs.md): one finished crawl at the tick of a level, priced at its time less what its XP saves on
    /// that level, or after the ding; it holds levels only where leveling there beats that. A place with no run time is placed on a whole level.
    /// </summary>
    public static ShapedRoute Shape(this RouteModel model, RouteAsk ask)
    {
        var all = new Dictionary<int, IReadOnlyList<RouteStep>>();
        IReadOnlyList<RouteStep> All(int L) => all.TryGetValue(L, out var s) ? s : all[L] = Without(model.StepsAt(L), L);
        // The next best way round a stop: its zone, at any difficulty, is not offered at the stop's levels.
        IReadOnlyList<RouteStep> Without(IReadOnlyList<RouteStep> steps, int L) =>
            ask.Without is { } w && L >= w.From && L < w.To ? steps.Where(x => !SamePlace(BaseOf(x.Cell.Place), w.Place)).ToList() : steps;
        // The step as the level offers it, before any run's saving: what a pin or token place keeps as its forced step (the solve takes the saving off once).
        RouteStep Full(RouteStep s) => All(s.Level).FirstOrDefault(x => x.Cell == s.Cell) ?? s;
        IReadOnlyList<RouteStep> Options(int L)
        {
            var steps = All(L);
            int? d = ask.Played != null && ask.Played.TryGetValue(L, out var pd) ? pd : null;
            if (ask.SwitchLevel is { } sw && L < sw)
                d = steps.Where(s => s.Cell.Difficulty <= ask.HighDifficulty).Select(s => (int?)s.Cell.Difficulty).Max() ?? d;
            if (d is not { } want || !steps.Any(s => s.Cell.Difficulty == want)) return steps;
            var cell = model.Best(L, want);
            if (cell != null && !steps.Any(s => s.Cell == cell))   // the best cell is the one left out: the next best way keeps the difficulty, any other zone
                return ask.Without != null ? steps.Where(s => s.Cell.Difficulty == want).ToList() : steps;
            return cell == null ? steps : steps.Where(s => s.Cell == cell).ToList();
        }

        double? v = ValueOfHour(ask);
        var forced = new Dictionary<int, RouteStep>();
        foreach (var (lv, cell) in ask.Held ?? new Dictionary<int, RouteCell>())
            if (lv >= ask.From && lv < ask.To) forced[lv] = model.StepOf(cell);
        var crawls = new Dictionary<int, List<RouteCrawl>>();
        void Keep(RouteCrawl c)
        {
            if (!crawls.TryGetValue(c.Level, out var list)) crawls[c.Level] = list = [];
            list.Add(c);
        }
        Run Solved(RouteStep? step = null, RouteCrawl? crawl = null)
        {
            var f = step == null ? forced : new Dictionary<int, RouteStep>(forced) { [step.Level] = step };
            var c = crawls;
            if (crawl != null)
            {
                c = crawls.ToDictionary(x => x.Key, x => x.Value.ToList());
                if (!c.TryGetValue(crawl.Level, out var list)) c[crawl.Level] = list = [];
                list.Add(crawl);
            }
            return Solve(ask, Options, f, c, model.PenaltyAt);
        }
        var cur = Solved();

        // Where a place goes: where the route already has it, else the level or run that costs least, at levels no earlier pin holds.
        // A token place (docs/specs/token-run-full-clear.md) is only ever a whole clear: what its levels on the route fall short of a clear, else nothing.
        double PlayedAt(Func<RouteCell, bool> match) => PlanOf(cur).Plan.Steps.Where(s => match(s.Cell)).Sum(s => s.Hours);
        Placed? Place(Func<RouteCell, bool> match, bool token = false, Func<Run, bool>? keeps = null)
        {
            var on = token ? null : PlanOf(cur).Plan.Steps.FirstOrDefault(s => match(s.Cell) && !forced.ContainsKey(s.Level));
            if (on != null) return new Placed(cur, on, null);
            double played = token ? PlayedAt(match) : 0;
            var had = crawls.Values.SelectMany(x => x).FirstOrDefault(c => match(new RouteCell(c.Level, c.Difficulty, c.Place, 0, 0, 0, 0, 0)));
            if (had != null) return new Placed(cur, null, had);
            Placed? best = null;
            void Try(Run trial, RouteStep? step, RouteCrawl? crawl)
            {
                if (keeps != null && !keeps(trial)) return;
                if (best == null || BetterRun(trial, best.Run, v)) best = new Placed(trial, step, crawl);
            }
            for (int L = ask.From; L <= ask.To; L++)
            {
                if (!token && L < ask.To && !forced.ContainsKey(L))
                    foreach (var s in All(L).Where(s => match(s.Cell))) Try(Solved(step: s), s, null);
                if (token)
                    foreach (var cell in model.ClearOnlyAt(Math.Min(L, ask.To - 1)).Where(match))
                        if (!(ask.Without is { } w && L >= w.From && L < w.To && SamePlace(BaseOf(cell.Place), w.Place)) && model.ClearOf(cell, L, Math.Min(1, (cell.ClearHours!.Value - played) / cell.ClearHours.Value)) is { } c)
                        { c = c with { Ding = L == ask.To }; Try(Solved(crawl: c), null, c); }
                foreach (var s in All(Math.Min(L, ask.To - 1)).Where(s => match(s.Cell)))
                    if ((token ? model.ClearOf(s.Cell, L, s.Cell.ClearHours is > 0 and var clear ? Math.Min(1, (clear - played) / clear) : 0) : model.CrawlOf(s.Cell, L)) is { } c) { c = c with { Ding = L == ask.To }; Try(Solved(crawl: c), null, c); }
            }
            return best;
        }

        var pins = new List<PinPlace>();
        foreach (var pin in ask.Pins)
        {
            var found = Place(c => SamePlace(BaseOf(c.Place), pin.Place) && (pin.Difficulty == null || c.Difficulty == pin.Difficulty));
            if (found == null) { pins.Add(new PinPlace(pin, null, null, null, null)); continue; }
            double extra = HoursOf(found.Run, ask.MinutesPerMove) - HoursOf(cur, ask.MinutesPerMove);
            if (Math.Abs(extra) < 1e-9) extra = 0;
            if (found.Crawl is { } c)
            {
                if (!crawls.Values.Any(l => l.Contains(c))) Keep(c);
                cur = found.Run;
                pins.Add(new PinPlace(pin, c.Difficulty, c.Level, c.Ding ? c.Level : c.Level + 1, extra) { Run = true, RunLevel = c.Level, Ding = c.Ding });
                continue;
            }
            cur = found.Run;
            var at = found.Step!;
            forced[at.Level] = Full(at);
            // A level an earlier run plays whole is no leg: the pin then holds that one level.
            var leg = PlanOf(cur).Plan.Legs.FirstOrDefault(l => l.From <= at.Level && at.Level < l.To);
            pins.Add(new PinPlace(pin, at.Cell.Difficulty, leg?.From ?? at.Level, leg?.To ?? at.Level + 1, extra));
        }

        var token = new List<string>();
        var fits = new List<TokenFit>();
        double? tokenExtra = null;
        if (ask.TokenStillNeeded > 0 && ask.TokenPlaces.Count > 0)
        {
            double before = HoursOf(cur, ask.MinutesPerMove);
            int need = ask.TokenStillNeeded;
            // The state a fill starts from and ends in, so a set can be tried and put back (the solve reads these three).
            var cur0 = cur;
            var forced0 = new Dictionary<int, RouteStep>(forced);
            var crawls0 = crawls.ToDictionary(x => x.Key, x => x.Value.ToList());
            void Restore(Run r, Dictionary<int, RouteStep> f, Dictionary<int, List<RouteCrawl>> c)
            {
                cur = r;
                forced.Clear(); foreach (var kv in f) forced[kv.Key] = kv.Value;
                crawls.Clear(); foreach (var kv in c) crawls[kv.Key] = kv.Value.ToList();
            }
            // Fills up to <count> of <left>: the places the route already plays whole, then the one that adds least, again and again.
            (List<string> Token, List<TokenFit> Fits) FillWith(List<string> left, int count)
            {
                var tok = new List<string>();
                var fit = new List<TokenFit>();
                // A place the route already levels a whole clear in stays a whole clear: a later run's XP, now carried over several levels, may not play it away.
                var counted = new List<(string Place, double Clear)>();
                bool Keeps(Run trial) => counted.All(k => PlanOf(trial).Plan.Steps.Where(s => SamePlace(BaseOf(s.Cell.Place), k.Place)).Sum(s => s.Hours) >= k.Clear - 1e-9);
                // A token place counts its levels on the route toward one clear: lock every one of them, so a later re-solve can't move them off and leave less than a clear.
                void LockAt(string place)
                {
                    foreach (var s in PlanOf(cur).Plan.Steps.Where(s => SamePlace(BaseOf(s.Cell.Place), place) && !forced.ContainsKey(s.Level)).ToList())
                        forced[s.Level] = Full(s);
                }
                foreach (var place in left.ToList())
                {
                    if (count <= 0) break;
                    if (PlanOf(cur).Plan.Steps.FirstOrDefault(s => SamePlace(BaseOf(s.Cell.Place), place) && !forced.ContainsKey(s.Level)) is { } on
                        && on.Cell.ClearHours is > 0 and var clear && PlayedAt(c => SamePlace(BaseOf(c.Place), place)) >= clear - 1e-9)
                    { LockAt(place); counted.Add((place, clear)); tok.Add(place); fit.Add(new TokenFit(place, 0, null)); left.Remove(place); count--; }
                    else if (crawls.Values.SelectMany(x => x).FirstOrDefault(c => SamePlace(BaseOf(c.Place), place)) is { } had)
                    { tok.Add(place); fit.Add(new TokenFit(place, 0, had)); left.Remove(place); count--; }
                }
                while (count > 0 && left.Count > 0)
                {
                    (string Place, Placed Found)? pick = null;
                    foreach (var place in left)
                    {
                        var allowed = model.TokenDifficulties(place);
                        if (Place(c => SamePlace(BaseOf(c.Place), place) && allowed.Contains(c.Difficulty), token: true, keeps: Keeps) is { } r && (pick == null || BetterRun(r.Run, pick.Value.Found.Run, v)))
                            pick = (place, r);
                    }
                    if (pick == null) break;
                    var (name, found) = pick.Value;
                    double extra = HoursOf(found.Run, ask.MinutesPerMove) - HoursOf(cur, ask.MinutesPerMove);
                    cur = found.Run;
                    if (found.Crawl is { } c) Keep(c);
                    else forced[found.Step!.Level] = Full(found.Step!);
                    // the levels the clear counted as played there stay put while later token places re-solve
                    LockAt(name);
                    tok.Add(name); fit.Add(new TokenFit(name, Math.Abs(extra) < 1e-9 ? 0 : extra, found.Crawl)); left.Remove(name); count--;
                }
                return (tok, fit);
            }
            var (greedy, greedyFits) = FillWith(ask.TokenPlaces.ToList(), need);
            var best = (Run: cur, Forced: new Dictionary<int, RouteStep>(forced), Crawls: crawls.ToDictionary(x => x.Key, x => x.Value.ToList()), Token: greedy, Fits: greedyFits);
            // Cheapest-first can lose as a set: a first run that carries the route to the end leaves the next one nothing to shorten. Try each placed place swapped for each one left out
            // (at most need x the places left out, one round) and keep the set that ends best on the way's own measure.
            if (greedy.Count == need)
                foreach (var g in greedyFits.Where(f => f.ExtraHours != 0 || f.Run != null).Select(f => f.Place).ToList())
                    foreach (var u in ask.TokenPlaces.Where(p => !greedy.Contains(p)).ToList())
                    {
                        Restore(cur0, forced0, crawls0);
                        var set = greedy.Where(x => x != g).Append(u).ToList();
                        var (t2, f2) = FillWith(set, set.Count);
                        if (t2.Count == need && BetterRun(cur, best.Run, v))
                            best = (cur, new Dictionary<int, RouteStep>(forced), crawls.ToDictionary(x => x.Key, x => x.Value.ToList()), t2, f2);
                    }
            Restore(best.Run, best.Forced, best.Crawls);
            token.AddRange(best.Token); fits.AddRange(best.Fits);
            double total = HoursOf(cur, ask.MinutesPerMove) - before;
            tokenExtra = Math.Abs(total) < 1e-9 ? 0 : total;
        }

        var (plan, moves) = PlanOf(cur);
        return new ShapedRoute(plan, moves, moves * ask.MinutesPerMove / 60, pins, token, tokenExtra) { TokenFits = fits.Select(f => f.Run is { } r ? f with { Run = plan.Runs.FirstOrDefault(x => x with { Level = r.Level, Reaches = 0, Past = false } == r) ?? r } : f).ToList() };
    }
}

/// <summary>Minutes a move between places takes: yours from your logs, or a default.</summary>
public sealed record TravelRate(double Minutes, int Moves, bool Yours);

public static class Travel
{
    /// <summary>A guess until the player's logs have <see cref="MinMoves"/> moves; worded as one.</summary>
    public const double DefaultMinutes = 5;
    public const int MinMoves = 5;
    /// <summary>A gap this long is a break, not a move.</summary>
    public const double BreakMinutes = 60;

    /// <summary>Your median minutes from a crawl's end to the next zone-in at another place, once there are <see cref="MinMoves"/> such moves; else the default, marked not yours.</summary>
    public static TravelRate Of(IEnumerable<Visit> visits)
    {
        var list = visits.OrderBy(v => v.Start).ToList();
        var gaps = new List<double>();
        for (int i = 1; i < list.Count; i++)
        {
            var prev = list[i - 1];
            if (!prev.Completed || prev.CompletedAt is not { } end || RouteShape.SamePlace(prev.BaseZone, list[i].BaseZone)) continue;
            double minutes = (list[i].Start - end).TotalMinutes;
            if (minutes >= 0 && minutes < BreakMinutes) gaps.Add(minutes);
        }
        if (gaps.Count < MinMoves) return new TravelRate(DefaultMinutes, gaps.Count, false);
        gaps.Sort();
        double median = gaps.Count % 2 == 1 ? gaps[gaps.Count / 2] : (gaps[gaps.Count / 2 - 1] + gaps[gaps.Count / 2]) / 2;
        return new TravelRate(median, gaps.Count, true);
    }
}

/// <summary>This round of the reinc token: places done (from the game's own lines), how many it needs, the listed places still missing.</summary>
public sealed record TokenProgress(int Done, int Needed, IReadOnlyList<string> DonePlaces, IReadOnlyList<string> Missing);

public static class ReincToken
{
    public const int Needed = 5;

    /// <summary>The listed places on a day (<see cref="Expansion.TokenPlaces"/>: configuration with a date, as the caps are); empty while an expansion's are unknown.</summary>
    public static IReadOnlyList<string> ListOn(DateTime day, IReadOnlyList<Expansion>? expansions = null) =>
        (expansions ?? Expansions.All).LastOrDefault(e => e.From <= day)?.TokenPlaces ?? [];

    /// <summary>A place's short name for a chip: Hole, Guk, Kedge, Fear, Sky, Hate, Permafrost, Nagafen's Lair.</summary>
    public static string ShortName(string place)
    {
        string p = place.Trim();
        if (p.StartsWith("The ", StringComparison.OrdinalIgnoreCase)) p = p[4..];
        if (p.Equals("Ruins of Old Paineel", StringComparison.OrdinalIgnoreCase)) return "Hole";
        // Kunark's "City of Mist" keeps its words: "Mist" alone reads as Mistmoore.
        foreach (var prefix in new[] { "Ruins of Old ", "Ruins of ", "Plane of ", "Mines of ", "Temple of " })
            if (p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) { p = p[prefix.Length..]; break; }
        return p.EndsWith(" Keep", StringComparison.OrdinalIgnoreCase) ? p[..^5] : p;
    }

    /// <summary>
    /// The missing places with no numbers between <paramref name="from"/> and <paramref name="to"/>, sent only when fewer of the missing have numbers than
    /// the token still needs (<paramref name="stillNeeded"/>): "not needed" and "no numbers" then look different on the card. Empty otherwise.
    /// </summary>
    public static IReadOnlyList<string> NoNumbers(IEnumerable<string> missing, IEnumerable<RouteCell> cells, int from, int to, int stillNeeded)
    {
        var list = missing.ToList();
        var none = list.Where(p => !cells.Any(c => c.ClearHours > 0 && c.Level >= from && c.Level < to && RouteShape.SamePlace(RouteShape.BaseName(c.Place), p))).ToList();
        return stillNeeded > 0 && list.Count - none.Count < stillNeeded ? none : [];
    }

    /// <summary>
    /// The round in progress, from the game's own lines (<see cref="EngineState.TokenLines"/>): a place counts when its crawl ended in a second that has an updated
    /// line, "assigned" starts a round at 0, a given token beside an updated line ends it. Never inferred from the list: a line with no crawl in its second counts for nothing.
    /// </summary>
    public static TokenProgress Of(IEnumerable<Visit> visits, IEnumerable<TokenSecond> lines, DateTime day, IReadOnlyList<Expansion>? expansions = null)
    {
        var crawls = visits.Where(v => v.Completed && v.CompletedAt != null).ToList();
        var list = ListOn(day, expansions);
        var done = new List<string>();
        foreach (var s in lines.OrderBy(l => l.Time))
        {
            if (s.Assigned) done.Clear();
            if (s.Updated > 0 && crawls.FirstOrDefault(v => v.CompletedAt!.Value.Ticks / TimeSpan.TicksPerSecond == s.Time.Ticks / TimeSpan.TicksPerSecond) is { } crawl)
            {
                string place = list.FirstOrDefault(p => RouteShape.SamePlace(p, crawl.BaseZone)) ?? crawl.BaseZone;
                if (!done.Any(d => RouteShape.SamePlace(d, place))) done.Add(place);
            }
            if (s.Given && s.Updated > 0) done.Clear();
        }
        return new TokenProgress(done.Count, Needed, done, list.Where(p => !done.Any(d => RouteShape.SamePlace(d, p))).ToList());
    }
}
