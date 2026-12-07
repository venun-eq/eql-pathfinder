using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Live;

// docs/specs/level-one-answer.md: the open relevel's one level and its one hours to go, set where the journeys are made, so no page works out its own.
public sealed partial class TrackerService
{
    /// <summary>
    /// The journeys with the loadout's level on the open relevel it plays: the one HomeState picks (its <c>Now</c>, loadout override included, so a loadout
    /// no /who has named plays none). A ding outside an instance shows in the loadout first, and every page reads <see cref="Journey.Level"/>.
    /// The pick doesn't depend on the level it sets, so it is made once, here (docs/specs/relevel-on.md).
    /// </summary>
    private List<Journey> WithLoadoutLevel(List<Journey> journeys, EngineState s) => WithLoadoutLevel(journeys, s.Level, s.Trio, s.Race, CapNow, s.Roster, s.Loadout, _options.Expansions);

    internal static List<Journey> WithLoadoutLevel(List<Journey> journeys, int? level, string? trio, string? race, int cap, Roster roster, LoadoutOn? loadout, IReadOnlyList<Expansion>? expansions)
    {
        if (level is not { } lv) return journeys;
        if (HomeState.Of(level, trio, race, cap, roster, journeys, loadout, expansions).Now?.JourneyIndex is not { } at || at >= journeys.Count) return journeys;
        var list = journeys.ToList();
        list[at] = list[at] with { LoadoutLevel = lv };
        return list;
    }


    /// <summary>The place inside the level, chest counted: the one answer (<see cref="Tracker.PlaceInLevel"/>) every page, the overlay and the route read.</summary>
    public LevelPlace? PlaceInLevel() => _engine.Tracker.PlaceInLevel(CapNow);

    /// <summary>What the trio on is (<see cref="Tracker.TrioState"/>), the one answer Home's bar, its (i) and the overlay's level row read: sure, best effort or unknown.</summary>
    public TrioNow TrioNow => _engine.Tracker.TrioState();

    /// <summary>The journeys with the place inside the level on the relevel the loadout plays (set every call: the place moves with each kill, the journeys are kept).</summary>
    private List<Journey> WithPlace(List<Journey> journeys)
    {
        if (PlaceInLevel() is not { } place) return journeys;
        int at = journeys.FindIndex(j => j.LoadoutLevel == place.Whole);
        if (at < 0) return journeys;
        var list = journeys.ToList();
        list[at] = list[at] with { Place = place };
        return list;
    }

    /// <summary>The relevel on now, HomeState's pick (one with no crawl yet included).</summary>
    private HomeNow HomeOn(List<Journey> journeys) { var s = _engine.State; return HomeState.WithTrio(HomeState.Of(s.Level, s.Trio, s.Race, CapNow, s.Roster, journeys, s.Loadout, _options.Expansions), TrioNow); }
    private HomeRelevel? RelevelOn(List<Journey> journeys) => HomeOn(journeys).Now;

    /// <summary>The level the open relevel is at (a relevel not played yet: the one HomeState gives it), else the loadout's: where Ask and the route start.</summary>
    internal int? LevelNow()
    {
        if (_engine.State.Level is not { } lv) return null;
        var journeys = Journeys();
        return NowAnswers.LevelOn(journeys, RelevelOn(journeys), lv);
    }
}
