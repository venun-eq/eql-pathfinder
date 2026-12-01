using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>at-cap-levels, part 1: the facts a visit and its rewards keep (docs/specs/at-cap-levels.md "Decisions").</summary>
public class AtCapFactsTests
{
    private static string L(string hms, string body) => $"[Sun Nov 15 {hms} 2026] {body}";
    private static string[] Kill(string hms, string xp) =>
        [L(hms, $"You gain experience! ({xp}%)"), L(hms, "You have slain a ghoul!")];
    private static string[] Done(string hms) =>
        [L(hms, "You have completed the Dungeon Crawl and earned reward loot!"), L(hms, "You gained reward experience from the Dungeon Crawl!")];

    private static (PathfinderEngine e, TrackerTests.Sink s) Feed(int level, params string[] lines)
    {
        var s = new TrackerTests.Sink();
        var e = new PathfinderEngine("Standin", new TrackerOptions(), s);
        foreach (var l in new[] { L("09:59:00", $"You have gained a level! Welcome to level {level}!"), L("10:00:00", "You have entered Nektropos Castle 4 (Refined).") }
                     .Concat(lines).Append(L("11:00:00", "You have entered Nektropos Castle.")))
            e.ProcessLine(l);
        e.Flush();
        return (e, s);
    }

    [Fact]
    public void KillsAreKeptByTheLevelTheirXpLineWasReadAt()
    {
        var (_, s) = Feed(48, [.. Kill("10:01:00", "40.000"), L("10:02:00", "You have gained a level! Welcome to level 49!"),
            .. Kill("10:03:00", "30.000"), L("10:04:00", "You have gained a level! Welcome to level 50!"),
            .. Kill("10:05:00", "2.000"), .. Kill("10:06:00", "3.000")]);
        var v = Assert.Single(s.Closed);
        Assert.Equal(40, v.KillPercentByLevel[48], 6);
        Assert.Equal(30, v.KillPercentByLevel[49], 6);
        Assert.Equal(5, v.KillPercentByLevel[50], 6);   // the cap's level too
        Assert.Equal(v.KillPercent, v.KillPercentByLevel.Where(p => p.Key < 50).Sum(p => p.Value), 6);
        Assert.Equal(5, v.CapPercent, 6);
    }

    [Fact]
    public void TheDingToTheCapIsKeptInTheVisit()
    {
        var (_, s) = Feed(49, [.. Kill("10:01:00", "50.000"), L("10:08:00", "You have gained a level! Welcome to level 50!")]);
        Assert.Equal(new DateTime(2026, 11, 15, 10, 8, 0), Assert.Single(s.Closed).CapDingAt);
        var (_, below) = Feed(30, [.. Kill("10:01:00", "50.000"), L("10:08:00", "You have gained a level! Welcome to level 31!")]);
        Assert.Null(Assert.Single(below.Closed).CapDingAt);
    }

    [Fact]
    public void ARewardKeepsItsLevelItsBarAndTheKillsToThatLine()
    {
        var (_, s) = Feed(30, [.. Kill("10:01:00", "20.000"), .. Kill("10:02:00", "10.000"), .. Done("10:03:00"), .. Kill("10:04:00", "5.000")]);
        var v = Assert.Single(s.Closed);
        var r = Assert.Single(v.Rewards);
        Assert.Equal(30, r.Level);
        Assert.Equal(30, r.BarStart!.Value, 6);
        Assert.Equal(30, r.KillPercentByLevel[30], 6);   // the straggler after the line isn't in the copy
        Assert.Equal(35, v.KillPercentByLevel[30], 6);
    }

    [Fact]
    public void ARewardWhoseLevelStartIsUnknownHasNoBarStart()
    {
        var s = new TrackerTests.Sink();
        var e = new PathfinderEngine("Standin", new TrackerOptions(), s);
        foreach (var l in (string[])[L("10:00:00", "You have entered Nektropos Castle 4 (Refined)."), .. Kill("10:01:00", "20.000"), .. Done("10:03:00"), L("11:00:00", "You have entered Nektropos Castle.")])
            e.ProcessLine(l);
        e.Flush();
        Assert.Null(Assert.Single(Assert.Single(s.Closed).Rewards).BarStart);
    }

    [Fact]
    public void ARewardReadAtTheCapIsClosedAtOnce()
    {
        var (e, s) = Feed(50, [.. Kill("10:01:00", "2.000"), .. Done("10:03:00")]);
        var v = Assert.Single(s.Closed);
        var r = Assert.Single(v.Rewards);
        Assert.False(r.Sizing);
        Assert.Equal(0, r.Share);
        Assert.False(v.RewardSizing);
        Assert.Empty(e.State.OpenLevelRewards);
        Assert.Empty(e.State.AwaitingReward);
        Assert.Equal(50, r.Level);
    }

    [Fact]
    public void ARewardThatDingsTheCapKeepsThePartToTheDingAndCloses()
    {
        var (e, s) = Feed(49, [.. Kill("10:01:00", "90.000"), .. Done("10:03:00"), L("10:03:00", "You have gained a level! Welcome to level 50!")]);
        var v = Assert.Single(s.Closed);
        var r = Assert.Single(v.Rewards);
        Assert.False(r.Sizing);
        Assert.Equal(10, r.Share, 6);
        Assert.Empty(e.State.OpenLevelRewards);
    }

    [Fact]
    public void AHandInAtTheCapIsTheBarNotARewardRow()
    {
        var (_, s) = Feed(50, [.. Kill("10:01:00", "2.000"), L("10:20:00", "You gain experience! (5.000%)")]);
        var v = Assert.Single(s.Closed);
        Assert.Empty(v.Rewards);
        Assert.Equal(7, v.CapPercent, 6);
        Assert.Equal(2, v.KillPercentByLevel[50], 6);   // kills only
    }

    [Fact]
    public void TwoRewardsInOneLevelKeepTodaysEvenSplitInShare()
    {
        // Two completion rewards in 30's bar with 40% from kills: the ding's 60% remainder splits evenly, flagged Estimated. The estimate
        // (a fifth of the kills' XP, from the table) is worked out when shown and never stored, so Share doesn't depend on it.
        var (_, s) = Feed(30, [.. Kill("10:01:00", "40.000"), .. Done("10:03:00"), .. Done("10:04:00"), L("10:10:00", "You have gained a level! Welcome to level 31!")]);
        var v = Assert.Single(s.Closed);
        Assert.Equal(2, v.Rewards.Count);
        Assert.All(v.Rewards, r =>
        {
            Assert.Equal(30, r.Share, 6);
            Assert.True(r.Estimated);
            Assert.False(r.Sizing);
        });
        Assert.Equal(60, v.RewardPercent, 6);
    }
}
