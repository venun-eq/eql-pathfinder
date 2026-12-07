using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Sharing;
using EqlPathfinder.Engine.Tracking;
using static EqlPathfinder.Engine.Tests.RotationRelevelTests;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/community-pool-clean.md: a shared relevel summary says only what its own trio's play saw. In the pool
/// (12-05), summaries read 1 to 50 in 0.45 h and 0.56 h while the same player's crawls on those trios covered 1 to 10:
/// the classes went on to 50 on another trio, and the summary took their level from there with none of the hours.
/// </summary>
public class RelevelSummaryShareTests
{
    /// <summary>The last trio of the rotation, already at 10, climbs on to 50 in one long crawl, three minutes a level.</summary>
    private static IEnumerable<string> ClimbToFifty(int day, int h)
    {
        var t = new DateTime(2026, 11, day, h, 0, 0);
        string At(DateTime x) => x.ToString("HH:mm:ss");
        yield return L(day, At(t), "[10 SHD/SHM/WIZ] Standin (Iksar) ZONE: Cabilis East (cabeast)");
        t = t.AddMinutes(1);
        yield return L(day, At(t), "You have entered New Sebilis Expedition 4 (Refined).");
        for (int level = 11; level <= 50; level++)
        {
            t = t.AddSeconds(90);
            yield return L(day, At(t), "You gain experience! (50.000%)");
            yield return L(day, At(t), "You have slain a froglok krup knight!");
            t = t.AddSeconds(90);
            yield return L(day, At(t), "You gain experience! (50.000%)");
            yield return L(day, At(t), "You have slain a froglok krup knight!");
            yield return L(day, At(t), $"You have gained a level! Welcome to level {level}!");
        }
        t = t.AddMinutes(1);
        yield return L(day, At(t), "You have completed the Dungeon Crawl and earned reward loot!");
        t = t.AddMinutes(1);
        yield return L(day, At(t), "You have entered Cabilis East.");
    }

    private static SharePayload Shared()
    {
        var (e, visits) = Play(Before().Concat(Rotation()).Concat(ClimbToFifty(20, 17)));
        var o = new TrackerOptions();
        var js = Journeys.Build(visits, e.State, o);
        return ShareBuilder.Build("1.0", "oggok", "Standin", [1, 2, 3], visits, js, [], [], e.State, o);
    }

    [Fact]
    public void ARelevelWhoseClassesWentOnToFiftyOnAnotherTrioSharesOnlyTheLevelsItsOwnTrioPlayed()
    {
        // SHD/CLR/ROG played SHD from 1 to 10 (28 minutes); SHD reached 50 later on SHD/SHM/WIZ.
        var p = Shared();
        var r = Assert.Single(p.Relevels, x => x.Trio == "CLR/ROG/SHD");
        Assert.Equal(1, r.LevelFrom);
        Assert.Equal(10, r.LevelTo);
        Assert.False(r.Finished);
        Assert.InRange(r.Hours, 0.4, 0.55);
    }

    [Fact]
    public void NoSharedRelevelClaimsLevelsFasterThanItsOwnCrawlsGaveThem()
    {
        // Every crawl here gives a level in 3 minutes, so no summary can claim more than 20 levels an hour.
        var p = Shared();
        Assert.NotEmpty(p.Relevels);
        foreach (var r in p.Relevels.Where(x => x.Hours > 0))
            Assert.True((r.LevelTo - r.LevelFrom) / r.Hours <= 21, $"{r.Trio}: {r.LevelFrom} to {r.LevelTo} in {r.Hours} h");
    }

    [Fact]
    public void TheTrioThatClimbedToFiftySharesItsWholeClimb()
    {
        var p = Shared();
        var r = Assert.Single(p.Relevels, x => x.Trio == "SHD/SHM/WIZ");
        Assert.Equal(50, r.LevelTo);
        Assert.True(r.Finished);
        Assert.InRange(r.Hours, 2.3, 2.6);   // 28 minutes for 1 to 10, then 122 for 10 to 50
    }
}
