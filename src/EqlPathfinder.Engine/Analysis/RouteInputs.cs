using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// Everything one route is worked out from (docs/specs/route-one-answer.md D1, D2): plain values, no service, store or clock. The same inputs give the
/// same <see cref="RouteAnswer"/>, so every page that shows a route asks <see cref="RouteAnswers.RouteFor"/> with these. <see cref="Key"/> is a hash of
/// every property but <see cref="Cells"/>, which <see cref="CellsRevision"/> stands for. A property added here moves the key
/// (<c>RouteInputsTests.EveryFieldMovesTheKey</c> fails on one that doesn't), so a field added is a field keyed.
/// </summary>
public sealed record RouteInputs
{
    /// <summary>The level the route starts at, and the one it ends at (the ding to the cap, or a look's range).</summary>
    public int From { get; init; } = 1;
    public int To { get; init; } = 50;
    /// <summary>Whole percent of the level <see cref="From"/> already filled, a Reward Chest's estimate counted (<see cref="Tracking.LevelPlace"/>): the route is the rest of that level and the levels after.</summary>
    public int StartPercent { get; init; }
    /// <summary>The bar's XP multiplier at each level From..To-1 (<see cref="Xp.Of"/> of the trio's count there).</summary>
    public IReadOnlyList<double> XpByLevel { get; init; } = [];
    public double FarmRate { get; init; }
    /// <summary>The difficulties played for motes (the setting), sorted.</summary>
    public IReadOnlyList<int> Farmed { get; init; } = [];
    /// <summary>What the cells were made from: the segments' key, the community file's identity, the hour.</summary>
    public string CellsRevision { get; init; } = "";
    /// <summary>Every place at every level (<see cref="RouteModel.Cells"/>). Left out of the key: <see cref="CellsRevision"/> stands for it.</summary>
    [JsonIgnore] public IReadOnlyList<RouteCell> Cells { get; init; } = [];

    /// <summary>The choice in force as saved (a word; <see cref="RouteStrategies.Resolve"/> says what it reads as), its row, pins and Fit the token.</summary>
    public string Choice { get; init; } = RoutePrefs.Balanced;
    public int? SwitchLevel { get; init; }
    public IReadOnlyList<RoutePin> Pins { get; init; } = [];
    public bool FitToken { get; init; } = true;
    /// <summary>Try a place with few visits now and then (the saved switch; off here until the caller says, so a route without it needs nothing set). See the world never tries.</summary>
    public bool Try { get; init; }
    /// <summary>What a try is drawn by: the relevel's key, so the draw holds still for the relevel.</summary>
    public string TrySeed { get; init; } = "";
    /// <summary>This relevel has already played its try: a closed crawl of it at a place that had under 3 visits before the relevel (<see cref="RouteExplore.TryOf"/>). The relevel has the one, so none is drawn ahead.</summary>
    public bool TryPlayed { get; init; }
    /// <summary>The played try, while its levels are not done: it keeps showing (Ask, Home, Next and the overlay) though the place now has more visits.</summary>
    public RouteTryHeld? TryHeld { get; init; }
    /// <summary>Fastest from here applies (<see cref="Choice"/> is then Fastest). Whether the player never chose is the page's (<c>RoutePage.Of</c>), from the entry it passed.</summary>
    public bool FastestFromHere { get; init; }
    /// <summary>The newest three finished relevels' difficulty by level (<see cref="RouteShape.PlayedBy"/>) and how many there are.</summary>
    public IReadOnlyList<IReadOnlyDictionary<int, int>> Finished { get; init; } = [];
    public int FinishedCount { get; init; }
    /// <summary>The trio levels on past the cap (Campaign plays it no more): a token run after the ding is priced as the bar it fills (<see cref="RouteAsk.BanksPastCap"/>).</summary>
    public bool BanksPastCap { get; init; }

    /// <summary>The token round: places still to do, how many of the round are done and needed, the places done.</summary>
    public int TokenNeeded { get; init; }
    public int TokenDone { get; init; }
    public IReadOnlyList<string> TokenMissing { get; init; } = [];
    public IReadOnlyList<string> TokenDonePlaces { get; init; } = [];
    public double TravelMinutes { get; init; }
    public int TravelMoves { get; init; }
    public bool TravelYours { get; init; }
    /// <summary>The trio and its highest class count: what Ask's header says ("+20% XP to level").</summary>
    public string Trio { get; init; } = "";
    public int Rank { get; init; }

    /// <summary>The trio's XP penalty (its count of ranks) at each level From..To-1 (<see cref="PlayFacts.RankByLevel"/>), what <see cref="CrawlMatrix"/> turns a crawl's XP into levels by.</summary>
    public IReadOnlyList<int> RankByLevel { get; init; } = [];
    /// <summary>The first expansion's cap: below it only crawls started below it count (<see cref="CrawlAsk.BaseCap"/>).</summary>
    public int BaseCap { get; init; } = 50;
    /// <summary>Your crawls (<see cref="CrawlFacts.Of"/>): what every stop's runs, and a token run's length, are counted from. Left out of the key: <see cref="CellsRevision"/> stands for it.</summary>
    [JsonIgnore] public IReadOnlyList<CrawlFact> Crawls { get; init; } = [];

    /// <summary>The open-world zones' per-level times: yours and players who share (<see cref="PlaceLevels"/> named "Zone · open world"), what a hunt stop is worked out from. Left out of the key: <see cref="CellsRevision"/> stands for them.</summary>
    [JsonIgnore] public IReadOnlyList<PlaceLevels> OwnHunts { get; init; } = [];
    [JsonIgnore] public IReadOnlyList<PlaceLevels> SharedHunts { get; init; } = [];

    /// <summary>The XP penalty rank at a level, as the matrix asks it; a level outside the list takes the nearest.</summary>
    public Func<int, int> RankFn() { var r = RankByLevel; int from = From; return r.Count == 0 ? _ => 0 : L => r[Math.Clamp(L - from, 0, r.Count - 1)]; }

    private static readonly JsonSerializerOptions KeyJson = new() { DefaultIgnoreCondition = JsonIgnoreCondition.Never };

    /// <summary>The hash of every property but <see cref="Cells"/>: the same inputs, the same key.</summary>
    [JsonIgnore]
    public string Key => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(this, KeyJson))))[..24];

    /// <summary>The XP by level as the solver reads it; a level outside the list takes the nearest.</summary>
    public Xp XpValues() => XpByLevel.Count == 0 ? new Xp(null, 1) : new Xp(L => XpByLevel[Math.Clamp(L - From, 0, XpByLevel.Count - 1)]);
}
