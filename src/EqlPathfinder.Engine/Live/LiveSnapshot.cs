using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Live;

/// <summary>A place to go next: a zone and difficulty with your medians there; FromLevel when it's for the next level band.</summary>
public sealed record NextOption(string Label, double LevelsPerHour, double T5PerHour, double? Cost, int Crawls, int? FromLevel, bool Again,
    double HighTierPerHour = 0, string? Note = null);

/// <summary>The suggestion shown between crawls: the crawl that just ended, how it ranked, and where to go next.</summary>
public sealed record NextStep
{
    public VisitStats? Last { get; init; }
    /// <summary>Leveling: the last crawl's kill speed and XP per kill like for like, and whether another place was clearly better.</summary>
    public RunPace? LastPace { get; init; }
    public PlaceCheck? LastPlace { get; init; }
    /// <summary>A faster place that the same check found not clearly faster (the overlay says why nothing is flagged); null when there was none.</summary>
    public string? LastNotClear { get; init; }
    /// <summary>How the last visit was judged (<see cref="VisitKinds"/>), its Major-eq an hour verdict when by motes, and a raid's boss.</summary>
    public string? LastKind { get; init; }
    public FarmPace? LastFarm { get; init; }
    /// <summary>The last crawl's levels an hour verdict beside its Major-eq/h one, below the cap (<see cref="LevelsToo"/>).</summary>
    public LevelsToo? LastLevels { get; init; }
    /// <summary>The places below are the route's own stops (the routes beta): the heading says so.</summary>
    public bool OnRoute { get; init; }
    public string? LastBoss { get; init; }
    public int? Place { get; init; }
    public int? Of { get; init; }
    public IReadOnlyList<NextOption> Options { get; init; } = [];
}

/// <summary>The active relevel, for the overlay header.</summary>
public sealed record JourneyView(string Trio, string? Race, int Level, int Cap, double ActiveHours, double? EtaHours, string? EtaNote);

/// <summary>What the overlay shows. Immutable; built on the tracker thread.</summary>
public sealed record LiveSnapshot(
    string Character, int? Level, string? Trio, string? Race, string? Zone,
    DateTime? LogTime, bool LogQuiet, bool Importing, double ImportPercent,
    string Mode, VisitStats? Current, double? CostPerLevel, PaceCheck? Pace, double? LevelPercent, double? NextLevelMinutes,
    NextStep? Next, JourneyView? Journey,
    SessionStats Session, IReadOnlyList<HighTierDrop> SessionHighTier, IReadOnlyList<VisitStats> Recent,
    IReadOnlyList<HighTierDrop> HighTier, double LootedT5, double LootedHighTierT5, double FragmentValue,
    LoadoutOn? Loadout = null, RouteTry? Try = null)
{
    /// <summary>The next cap's expansion is one the player has not bought (kunark-owned-words), by name: the done card says "if you buy" for the bar.</summary>
    public string? CapNotOwned { get; init; }

    /// <summary>A Reward Chest's estimate is in <see cref="LevelPercent"/> (and so in the minutes): the overlay marks them with "≈" until a ding sizes the chest.</summary>
    public bool LevelEstimated { get; init; }

    /// <summary>At the cap, <see cref="LevelPercent"/> is what the log saw, a floor (the ding was before it): pages say "at least", as Home does.</summary>
    public bool LevelFloor { get; init; }

    /// <summary>What the trio on is (<see cref="Tracking.TrioNow"/>): "unknown" has no <see cref="LevelPercent"/>, and the overlay's level row asks for a /who.</summary>
    public Tracking.TrioNow? TrioNow { get; init; }

    /// <summary>The routes beta's route is in force (the now-answer has one): the overlay says "on route" and judges by the players who share where it has no usual of yours. Never true off the beta.</summary>
    public bool OnRoute { get; init; }

    /// <summary>The route's first two places ahead, for the overlay's words before the first kill (<see cref="OverlayRows.Waiting"/>): empty off the beta, at the cap, on a loadout not known, or with no route.</summary>
    public IReadOnlyList<NowStop> Ahead { get; init; } = [];

    /// <summary>The loadout on is one the app hasn't met, or its classes changed: <see cref="Pace"/> and the done card's verdicts are left empty, as another loadout's usual would judge it.</summary>
    public bool NotKnown => LoadoutOn.IsNotKnown(Loadout);

    /// <summary>The drops above Major from the crawl on (<see cref="DropBanner.InCrawl"/>); none with no crawl.</summary>
    public IReadOnlyList<HighTierDrop> CrawlHighTier => Current == null ? [] : DropBanner.InCrawl(SessionHighTier, Current.Start);
}
