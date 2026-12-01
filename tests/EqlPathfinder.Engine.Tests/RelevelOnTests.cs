using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>The relevel you're on is one pick (docs/specs/relevel-on.md): HomeState's, with its loadout override, set once where the journeys are built.</summary>
public class RelevelOnTests
{
    private static Journey Open(string race, int daysIn) =>
        new("RNG/ENC/BST", "BST/ENC/RNG", race, new DateTime(2026, 11, 1).AddDays(daysIn), new DateTime(2026, 11, 1).AddDays(daysIn), new DateTime(2026, 11, 2).AddDays(daysIn), 1, 33, false, 10, 12, 3, 100, 0, 0, 0, 0,
            [], null, null, null, []);

    /// <summary>Two open relevels of a trio, the parked Ogre newer than the Troll you are on: the journey the loadout's level is on is the Troll's, and so is HomeState's relevel on, which Fastest from here's key is made from.</summary>
    [Fact]
    public void FastestFromHereIsTheRelevelYouAreOn()
    {
        List<Journey> journeys = [Open("Ogre", 2), Open("Troll", 1)];   // newest first
        var on = TrackerService.WithLoadoutLevel(journeys, 37, "RNG/ENC/BST", "Troll", 50, new Roster(), new LoadoutOn(1, "known"), []);
        var picked = Assert.Single(on, j => j.LoadoutLevel != null);
        Assert.Equal(Analysis.Journeys.RelevelKey(journeys[1]), Analysis.Journeys.RelevelKey(picked));
        Assert.NotEqual(Analysis.Journeys.RelevelKey(journeys[0]), Analysis.Journeys.RelevelKey(picked));

        // The saved key: HomeState's relevel on (trio and reincarnation time), the Troll's, not the newer parked Ogre's.
        var home = HomeState.Of(37, "RNG/ENC/BST", "Troll", 50, new Roster(), journeys, new LoadoutOn(1, "known"), []);
        Assert.Equal(Analysis.Journeys.RelevelKey(journeys[1]), Analysis.Journeys.RelevelKey(home.Now!.TrioKey, home.Now.Reincarnated));
        Assert.NotEqual(Analysis.Journeys.RelevelKey(journeys[0]), Analysis.Journeys.RelevelKey(home.Now.TrioKey, home.Now.Reincarnated));
    }

    /// <summary>A loadout no /who has named, or whose classes changed, plays no relevel: Home says so, and so does everything reading the journeys.</summary>
    [Theory]
    [InlineData("new")]
    [InlineData("classes")]
    public void ANotKnownLoadoutPlaysNoRelevel(string state)
    {
        List<Journey> journeys = [Open("Troll", 1)];
        var loadout = new LoadoutOn(2, state);
        Assert.Null(HomeState.Of(37, "RNG/ENC/BST", "Troll", 50, new Roster(), journeys, loadout, []).Now);
        var on = TrackerService.WithLoadoutLevel(journeys, 37, "RNG/ENC/BST", "Troll", 50, new Roster(), loadout, []);
        Assert.All(on, j => Assert.Null(j.LoadoutLevel));
    }
}
