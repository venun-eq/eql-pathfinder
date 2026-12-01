using EqlPathfinder.Engine.Parsing;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Play after a crawl completes (docs/specs/visit-after-complete.md). Lines from a real log (two Plane of Hate D0 crawls, 11-22
/// and 11-29), the character renamed, other players' lines left out and the clock moved to start at 12:00.
/// </summary>
public class VisitAfterCompleteTests
{
    private static (PathfinderEngine e, TrackerTests.Sink s) Run(params object[] steps)
    {
        var sink = new TrackerTests.Sink();
        var e = new PathfinderEngine("Standin", new TrackerOptions(), sink);
        long row = 0;
        foreach (var step in steps)
        {
            if (step is string line) e.ProcessLine(line);
            else e.Queue(++row, (LogEvent)step);
        }
        e.Flush();
        return (e, sink);
    }

    private static string L29(string hms, string body) => $"[Sun Nov 29 {hms} 2026] {body}";
    private static string L22(string hms, string body) => $"[Sun Nov 22 {hms} 2026] {body}";

    /// <summary>
    /// 11-29: the crawl completes, the player quits it 7 seconds later (the removal line) and lands in the open world of the same
    /// name, and keeps killing there to the ding to 50 before leaving (docs/specs/open-world-visits.md). The crawl keeps its row;
    /// the open world after it is a row of its own, zone line to zone line, with its kills and the ding. Today the crawl closes
    /// at the removal and the rest is on no row.
    /// </summary>
    [Fact]
    public void PlayInTheOpenWorldAfterTheGameRemovesYouFromACompletedCrawlIsARowOfItsOwn()
    {
        var (_, s) = Run(
            L29("12:00:00", "You have gained a level! Welcome to level 49!"),
            L29("12:02:00", "Player Standin creating instance The Plane of Hate 4304."),
            L29("12:02:19", "You have entered The Plane of Hate."),
            L29("12:20:00", "You gain experience (with a bonus)! (40.000%)"),
            L29("12:20:00", "You have slain a Knight of Innoruuk!"),
            L29("12:43:53", "You gain experience (with a bonus)! (1.276%)"),
            L29("12:43:53", "You have slain a Champion of Innoruuk!"),
            L29("12:43:53", "You have completed the Dungeon Crawl and earned reward loot!"),
            L29("12:43:53", "You gained reward experience from the Dungeon Crawl!"),
            L29("12:44:00", "Standin has been removed from The Plane of Hate."),
            L29("12:44:01", "LOADING, PLEASE WAIT..."),
            L29("12:44:09", "You have entered The Plane of Hate."),
            L29("12:49:40", "You gain experience (with a bonus)! (20.000%)"),
            L29("12:49:40", "You have slain an Agent of Innoruuk!"),
            L29("13:00:08", "You gain experience (with a bonus)! (30.000%)"),
            L29("13:00:08", "You have slain an Agent of Innoruuk!"),
            L29("13:00:08", "You have gained a level! Welcome to level 50!"),
            L29("13:00:43", "You have entered Dagnor's Cauldron."));
        Assert.Equal(2, s.Closed.Count);
        var crawl = Assert.Single(s.Closed, v => !v.OpenWorld);
        Assert.Equal((0, true, 2, 49, 49), (crawl.Difficulty, crawl.Completed, crawl.Kills, crawl.LevelStart, crawl.LevelEnd));
        var open = Assert.Single(s.Closed, v => v.OpenWorld);
        Assert.Equal(("The Plane of Hate", (int?)null, 2, 49, 50), (open.BaseZone, open.Difficulty, open.Kills, open.LevelStart, open.LevelEnd));
        Assert.Equal((L29Time("12:44:09"), L29Time("13:00:43")), (open.Start, open.ExitedAt!.Value));
        Assert.All(s.Kills.Where(k => k.Time > L29Time("12:44:09")), k => Assert.Equal(open.Id, k.VisitId));
    }

    private static DateTime L29Time(string hms) => new DateTime(2026, 11, 29) + TimeSpan.Parse(hms, System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// 11-22: a slot swap the game's files showed at login is held (login-swap). A /who inside the crawl confirms it, showing
    /// the trio and level the crawl already had, and that freezes the crawl's levels at 49: the ding to 50 inside it is lost.
    /// The completion is not the cause; the /who is.
    /// </summary>
    [Fact]
    public void AWhoThatConfirmsTheLoginSwapInsideACrawlKeepsItsLaterDing()
    {
        var day = new DateTime(2026, 11, 20);
        var (_, s) = Run(
            new LoadoutSwapped(day.AddHours(12), 6),
            "[Fri Nov 20 12:00:30 2026] [46 DRU/BRD/NEC] Standin (Barbarian) ZONE: The Feerrott",
            new LoadoutSwapped(new DateTime(2026, 11, 22, 11, 59, 45), 4),
            L22("12:00:00", "Welcome to EverQuest Legends!"),
            L22("12:00:00", "You have entered The Feerrott."),
            L22("12:00:53", "You have entered The Plane of Hate."),
            L22("12:02:12", "Player Standin creating instance The Plane of Hate 1932."),
            L22("12:02:31", "You have entered The Plane of Hate."),
            L22("12:09:55", "You gain experience! (60.000%)"),
            L22("12:09:55", "You have slain a Knight of Innoruuk!"),
            L22("12:09:55", "You have gained a level! Welcome to level 47!"),
            L22("12:25:00", "You gain experience! (10.000%)"),
            L22("12:25:00", "You have slain a Knight of Innoruuk!"),
            L22("12:41:01", "You gain experience! (60.000%)"),
            L22("12:41:01", "You have slain a Knight of Innoruuk!"),
            L22("12:41:01", "You have gained a level! Welcome to level 48!"),
            L22("12:50:00", "You gain experience! (60.000%)"),
            L22("12:50:00", "You have slain a Knight of Innoruuk!"),
            L22("12:50:00", "You have gained a level! Welcome to level 49!"),
            L22("12:58:33", "You have completed the Dungeon Crawl and earned reward loot!"),
            L22("12:58:33", "You gained reward experience from the Dungeon Crawl!"),
            L22("13:00:14", "[49 DRU/BRD/NEC] Standin (Ancient Wolf) ZONE: The Plane of Hate 1932 (hateplane)"),
            L22("13:05:39", "You gain experience! (50.000%)"),
            L22("13:05:39", "You have slain an Agent of Innoruuk!"),
            L22("13:05:39", "You have gained a level! Welcome to level 50!"),
            L22("13:06:20", "You have entered The Northern Desert of Ro."));
        var v = Assert.Single(s.Closed, x => x.BaseZone == "The Plane of Hate");
        Assert.Equal(("DRU/BRD/NEC", 46, 50), (v.Trio, v.LevelStart, v.LevelEnd));
    }

    /// <summary>
    /// 11-29: a charmed mob shares its name with the mob it fights. That mob hitting you reads as the charm broken, so the
    /// pet's kill of it isn't yours, and in the open world the kill and its XP land nowhere.
    /// </summary>
    [Fact]
    public void ACharmedPetsKillOfAMobWithItsOwnNameIsYourKill()
    {
        var (_, s) = Run(
            L29("12:44:09", "You have entered The Plane of Hate."),
            L29("12:45:01", "You begin casting Allure VII."),
            L29("12:45:05", "Innoruuk`s Chosen has been charmed."),
            L29("12:45:07", "Innoruuk`s Chosen told you, 'Attacking Innoruuk`s Chosen Master.'"),
            L29("12:45:20", "Innoruuk`s Chosen punches YOU for 118 points of damage."),
            L29("12:45:40", "Innoruuk`s Chosen kicks YOU for 95 points of damage."),
            L29("12:46:08", "You gain experience (with a bonus)! (1.198%)"),
            L29("12:46:08", "Innoruuk`s Chosen has been slain by Innoruuk`s Chosen!"));
        var k = Assert.Single(s.Kills);
        Assert.Equal(("Innoruuk`s Chosen", 1.198), (k.Mob, Math.Round(k.Percent, 3)));
    }
}
