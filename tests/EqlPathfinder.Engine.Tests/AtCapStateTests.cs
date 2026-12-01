using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>at-cap-levels: the row's one state word, the idle rule up to a ding, and two rewards in one level (docs/specs/at-cap-levels.md).</summary>
public class AtCapStateTests
{
    private static string L(string hms, string body) => $"[Sun Nov 15 {hms} 2026] {body}";
    private static string[] Kills(int from, int n, string xp) =>
        [.. Enumerable.Range(from, n).SelectMany(i => new[] { L($"10:{i:00}:00", $"You gain experience! ({xp}%)"), L($"10:{i:00}:00", "You have slain a ghoul!") })];
    private static string[] Done(string hms) =>
        [L(hms, "You have completed the Dungeon Crawl and earned reward loot!"), L(hms, "You gained reward experience from the Dungeon Crawl!")];

    private static Visit Run(params string[] lines)
    {
        var s = new TrackerTests.Sink();
        var e = new PathfinderEngine("Standin", new TrackerOptions(), s);
        foreach (var l in lines) e.ProcessLine(l);
        e.Flush();
        return Assert.Single(s.Closed);
    }

    private static string[] Crawl(int level, params string[] lines) =>
        [L("09:59:00", $"You have gained a level! Welcome to level {level}!"), L("10:00:00", "You have entered Nektropos Castle 4 (Refined)."), .. lines, L("11:00:00", "You have entered Nektropos Castle.")];

    private static VisitStats Stats(Visit v) => VisitStats.From(v, v.EndTime, new TrackerOptions());

    [Fact]
    public void ASizedCrawlReadsLevelsAndAnUnsizedOneAnEstimate()
    {
        Assert.Equal("estimate", Stats(Run(Crawl(30, [.. Kills(1, 8, "5.000"), .. Done("10:09:00")]))).Gain);
        Assert.Equal("unsized", Stats(Run(Crawl(30, [.. Kills(1, 8, "0"), .. Done("10:09:00")]))).Gain);   // no kill XP known
        Assert.Equal("levels", Stats(Run(Crawl(30, Kills(1, 8, "5.000")))).Gain);
    }

    [Fact]
    public void AtTheCapItReadsTheBarAndADingingVisitBothAndTheCapRiseCarriesIt()
    {
        var atCap = Run(Crawl(50, Kills(1, 8, "2.000")));
        Assert.Equal("bar", Stats(atCap).Gain);
        Assert.Equal("carried", VisitStats.From(atCap, new DateTime(2026, 12, 9), new TrackerOptions()).Gain);   // Kunark's cap, 12-08
        var dings = Run(Crawl(49, [.. Kills(1, 8, "12.500"), L("10:08:00", "You have gained a level! Welcome to level 50!"), .. Kills(9, 5, "1.000")]));
        Assert.Equal("ding", Stats(dings).Gain);
        Assert.Equal("lost", Stats(atCap).WithLost(new DateTime(2026, 11, 16)).Gain);
    }

    [Fact]
    public void LevelsAnHourToTheDingUnderMinKillsIsNoRate()
    {
        var v = Run(Crawl(49, [.. Kills(1, 5, "20.000"), L("10:06:00", "You have gained a level! Welcome to level 50!"), .. Kills(7, 8, "1.000")]));
        Assert.Null(Stats(v).LevelsPerHour);   // 5 kills before the ding: the visit's own 13 kills don't vouch for them
    }

    [Fact]
    public void MinutesToTheEndOfAVisitAreItsActiveMinutes()
    {
        var v = Run(Crawl(49, [.. Kills(1, 8, "12.500"), L("10:08:00", "You have gained a level! Welcome to level 50!"), .. Kills(9, 30, "1.000"),
            L("10:38:30", "You have completed the Dungeon Crawl and earned reward loot!")]));
        var o = new TrackerOptions();
        Assert.Equal(ActiveTime.Minutes(v, o.IdleThresholdSeconds, v.EndTime), ActiveTime.MinutesTo(v, o.IdleThresholdSeconds, v.EndTime, v.EndTime.AddHours(1)), 6);
        Assert.InRange(ActiveTime.MinutesTo(v, o.IdleThresholdSeconds, v.EndTime, v.CapDingAt!.Value), 7.9, 8.1);
    }

    [Fact]
    public void TwoRewardsInOneLevelKeepTheEvenSplitAndEachShowsItsOwnEstimate()
    {
        var v = Run(Crawl(30, [.. Kills(1, 4, "5.000"), .. Done("10:05:00"), .. Kills(6, 4, "10.000"), .. Done("10:10:00"),
            L("10:15:00", "You have gained a level! Welcome to level 31!")]));
        // 60% of the bar was kills when it dinged: the remainder 40% splits evenly, flagged, and each shows a fifth of what its kills gave.
        Assert.All(v.Rewards, r => { Assert.Equal(20, r.Share, 6); Assert.True(r.Estimated); });
        var st = Stats(v);
        Assert.True(st.RewardEstimated);
        Assert.Equal((0.2 * 20 + 0.2 * 60) / 100, st.RewardLevels, 6);
    }

    private static string[] DingingVisit(string who) =>
    [
        L("09:59:00", "You have gained a level! Welcome to level 49!"),
        L("10:00:00", "You have entered Nektropos Castle 4 (Refined)."),
        L("10:00:30", who),
        .. Kills(1, 8, "12.500"), L("10:08:00", "You have gained a level! Welcome to level 50!"), .. Kills(9, 5, "1.000"),
        L("11:00:00", "You have entered Nektropos Castle."),
    ];

    private static string[] Reincarnation(string day) =>
    [
        $"[{day} 17:12:00 2026] You have gained the ability \"Race Reincarnation: Human\" at a cost of 0 ability points.",
        $"[{day} 17:12:00 2026] You have gained the ability \"Class Reincarnation: Shadow Knight\" at a cost of 0 ability points.",
        $"[{day} 17:12:00 2026] You have gained the ability \"Class Reincarnation: Shaman\" at a cost of 0 ability points.",
        $"[{day} 17:12:00 2026] You have gained the ability \"Class Reincarnation: Wizard\" at a cost of 0 ability points.",
        $"[{day} 17:26:00 2026] [3 SHD/SHM/WIZ] Standin (Human) ZONE: Nektropos Castle",
    ];

    [Fact]
    public void ADingingVisitKeepsItsDingDrawingWhenItsTrioReincarnatesAndOnlyTheBarIsLost()
    {
        var s = new TrackerTests.Sink();
        var o = new TrackerOptions();
        var e = new PathfinderEngine("Standin", o, s);
        foreach (var l in DingingVisit("[49 SHD/SHM/WIZ] Standin (Human) ZONE: Nektropos Castle").Concat(Reincarnation("Mon Nov 16"))) e.ProcessLine(l);
        e.Flush();
        var v = Assert.Single(s.Closed);
        var st = VisitStats.From(v, v.EndTime, o).WithLost(CapBank.LostAt(v, e.State.Roster, o));
        Assert.Equal("ding", st.Gain);   // its levels and "to ding" still draw: only the bar part is lost
        Assert.NotNull(st.LostAt);
        Assert.False(st.CapRose);
    }

    [Fact]
    public void ADingingVisitIsCarriedWhenTheCapRises()
    {
        var v = Run([.. DingingVisit("[49 SHD/SHM/WIZ] Standin (Human) ZONE: Nektropos Castle")]);
        var st = VisitStats.From(v, new DateTime(2026, 12, 9), new TrackerOptions());   // Kunark's cap, 12-08
        Assert.Equal("ding", st.Gain);
        Assert.True(st.CapRose);
        Assert.False(Stats(v).CapRose);
    }

    [Fact]
    public void ARewardThatDingsTheCapWithTheLevelStartUnknownStillBanksTheRestInTheCapsBar()
    {
        // A /who at 49 mid-level: the bar's position is unknown, so the ding can't size the reward, but it came in the reward's second.
        var v = Run([L("10:00:00", "You have entered Nektropos Castle 4 (Refined)."), L("10:00:10", "[49 SHD/SHM/WIZ] Standin (Human) ZONE: Nektropos Castle"),
            .. Kills(1, 8, "2.000"), .. Done("10:09:00"), L("10:09:00", "You have gained a level! Welcome to level 50!"),
            L("11:00:00", "You have entered Nektropos Castle.")]);
        Assert.True(Assert.Single(v.Rewards).Unknown);
        Assert.True(Stats(v).CapBar > 0);
    }
}
