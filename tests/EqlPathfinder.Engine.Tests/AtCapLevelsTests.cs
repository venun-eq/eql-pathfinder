using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// at-cap-levels: at the cap a visit fills the bar, kept toward the next cap, and gains no levels; a crawl's completion XP is
/// an estimate of a fifth of its kills' XP in raw XP (each kill's percent times its level's bar, docs/specs/reward-xp-findings.md)
/// until a ding sizes it; a dinging visit's levels an hour stop at the ding (docs/specs/at-cap-levels.md).
/// </summary>
public class AtCapLevelsTests
{
    private static string L(string hms, string body, string day = "Sun Nov 15") => $"[{day} {hms} 2026] {body}";

    private static string[] Kill(string hms, string xp, string day = "Sun Nov 15") =>
        [L(hms, $"You gain experience! ({xp}%)", day), L(hms, "You have slain a ghoul!", day)];

    /// <summary>Kills one a minute from 10:<paramref name="from"/>:00.</summary>
    private static string[] Kills(int from, int n, string xp, string day = "Sun Nov 15") =>
        [.. Enumerable.Range(from, n).SelectMany(i => Kill($"10:{i:00}:00", xp, day))];

    private static string[] Done(string hms) =>
        [L(hms, "You have completed the Dungeon Crawl and earned reward loot!"), L(hms, "You gained reward experience from the Dungeon Crawl!")];

    private static string[] Crawl(int level, params string[] lines) =>
    [
        L("09:59:00", $"You have gained a level! Welcome to level {level}!"),
        L("10:00:00", "You have entered Nektropos Castle 4 (Refined)."),
        .. lines,
        L("11:00:00", "You have entered Nektropos Castle."),
    ];

    private static (PathfinderEngine e, TrackerTests.Sink s) Feed(PathfinderEngine? e, TrackerTests.Sink? s, IEnumerable<string> lines)
    {
        s ??= new TrackerTests.Sink();
        e ??= new PathfinderEngine("Standin", new TrackerOptions(), s);
        foreach (var l in lines) e.ProcessLine(l);
        e.Flush();
        return (e, s);
    }

    private static VisitStats Stats(Visit v) => VisitStats.From(v, v.EndTime, new TrackerOptions());

    [Fact]
    public void AHandInAtTheCapFillsTheBarAndGainsNoLevels()
    {
        // An XP line with no slain line is a quest or task reward (docs/log-formats.md); at 50 it fills the bar like a kill's.
        var (_, s) = Feed(null, null, Crawl(50, [.. Kills(1, 8, "2.000"), L("10:20:00", "You gain experience! (5.000%)")]));
        var st = Stats(Assert.Single(s.Closed));
        Assert.Equal(0, st.LevelsGained, 6);   // today 0.05: the hand-in's percent read as levels
        Assert.Equal(21, st.CapBar, 6);        // 8 kills x 2% + the hand-in's 5%
    }

    [Fact]
    public void ACrawlsCompletionXpAtTheCapIsAFifthOfTheBarItFilled()
    {
        var (_, s) = Feed(null, null, Crawl(50, [.. Kills(1, 8, "2.000"), .. Done("10:09:00")]));
        var st = Stats(Assert.Single(s.Closed));
        Assert.False(st.RewardSizing);         // no ding is coming at the cap to size it: never "+R?"
        Assert.True(st.RewardEstimated);       // so the bar's reward part stays "≈" (the user, 11-25)
        Assert.Equal(0, st.LevelsGained, 6);
        // Every kill is in 50's bar, so raw XP and percents agree: 16% from kills, and a fifth of that from the reward.
        Assert.Equal(16 * 1.2, st.CapBar, 6);
    }

    [Fact]
    public void ACrawlsCompletionXpIsAFifthOfTheCrawlsXpUntilTheDingSizesIt()
    {
        var (e, s) = Feed(null, null, Crawl(30, [.. Kills(1, 8, "5.000"), .. Done("10:09:00")]));
        var v = Assert.Single(s.Closed);
        var before = Stats(v);
        Assert.True(before.RewardSizing);      // the page marks it "≈" until the ding
        // Every kill is in 30's bar and the reward lands there too, so a fifth of the raw XP is a fifth of the 40%.
        Assert.Equal(0.40 * 0.2, before.RewardLevels, 6);   // today 0: "+R?"

        // Outside the crawl: a kill of 10%, then the ding. The reward is the bar's remainder: 100 - 40 - 10 = 50%.
        Feed(e, s, [.. Kill("11:05:00", "10.000"), L("11:10:00", "You have gained a level! Welcome to level 31!")]);
        var after = Stats(v);
        Assert.False(after.RewardSizing);
        Assert.Equal(0.50, after.RewardLevels, 6);
    }

    [Fact]
    public void ARewardThatDingsTheCapStopsSizingAndBanksTheRest()
    {
        // 90% from kills at 49; the crawl's reward dings 50 in its second. Its levels are the 10% it took to the ding; the rest
        // of its fifth (18% - 10% = 8% of 49's bar, in raw XP) lands in 50's bar, converted by the table, beside a straggler's
        // 3% after the ding.
        var (_, s) = Feed(null, null, Crawl(49, [
            .. Kills(1, 9, "10.000"), .. Done("10:10:00"),
            L("10:10:00", "You have gained a level! Welcome to level 50!"),
            .. Kill("10:12:00", "3.000")]));
        var st = Stats(Assert.Single(s.Closed));
        Assert.False(st.RewardSizing);         // today it keeps sizing toward a ding that never comes
        Assert.True(st.RewardEstimated);       // the part in 50's bar no ding will size: "≈"
        Assert.Equal(0.90, st.KillLevels, 6);
        Assert.Equal(0.10, st.RewardLevels, 6);
        Assert.Equal(3 + 8 / XpBars.Growth(50), st.CapBar, 6);
    }

    [Fact]
    public void ACrawlSpanningLevelsEstimatesItsCompletionXpInRawXp()
    {
        // 11 to 14: a whole bar at each of 11, 12 and 13, then 40% of 14's. By the fitted table 12's bar is x1.35 of 11's, 13's
        // x0.76 of 12's and 14's x1.52 of 13's: in 11's bars the kills gave 1 + 1.35 + 1.026 + 0.4 x 1.5595 = 4.000. A fifth of
        // that is 0.800 of 11's bar, 0.513 of 14's, where the reward lands. A fifth of the percents summed would read 0.68.
        var (_, s) = Feed(null, null, Crawl(11, [
            .. Kills(1, 4, "25.000"), L("10:04:30", "You have gained a level! Welcome to level 12!"),
            .. Kills(5, 4, "25.000"), L("10:08:30", "You have gained a level! Welcome to level 13!"),
            .. Kills(9, 4, "25.000"), L("10:12:30", "You have gained a level! Welcome to level 14!"),
            .. Kills(13, 2, "20.000"), .. Done("10:15:00")]));
        var st = Stats(Assert.Single(s.Closed));
        Assert.True(st.RewardSizing);          // "≈" until the ding to 15
        Assert.Equal(3.4, st.KillLevels, 6);
        Assert.Equal(0.513, st.RewardLevels, 2);   // today 0: "+R?"
    }

    [Fact]
    public void ACompletionXpThatDingsSpillsIntoTheNextBarByTheTable()
    {
        // 90% from kills at 39; the reward dings 40 in its second. 10% took it to the ding; the rest of its fifth (18% - 10% = 8%
        // of 39's bar) lands in 40's bar, which the table makes 2.26 times 39's: 3.5% of level 40, not 8%.
        var (_, s) = Feed(null, null, Crawl(39, [
            .. Kills(1, 9, "10.000"), .. Done("10:10:00"),
            L("10:10:00", "You have gained a level! Welcome to level 40!")]));
        var st = Stats(Assert.Single(s.Closed));
        Assert.True(st.RewardSizing);          // the part in 40 is "≈" until the ding to 41
        Assert.Equal(0.10 + 0.08 / 2.26, st.RewardLevels, 3);   // today 0.10: the part past the ding reads 0 until 41
    }

    [Theory]
    [InlineData(13, 0.76)]
    [InlineData(30, 1.96)]
    [InlineData(31, 0.62)]
    [InlineData(35, 2.12)]
    [InlineData(40, 2.26)]
    [InlineData(41, 0.58)]
    [InlineData(45, 2.02)]
    [InlineData(49, 1.10)]
    public void EachLevelsBarIsTheFittedOne(int level, double growth) =>
        Assert.Equal(growth, XpBars.Growth(level), 2);   // bar(level) / bar(level - 1), docs/specs/reward-xp-findings.md

    [Fact]
    public void ADingingVisitsLevelsAnHourStopAtTheDing()
    {
        // 8 kills at 12.5% from 10:01 ding 50 at 10:08; 30 kills at 1% at the cap follow until 10:38, then the crawl completes.
        var (_, s) = Feed(null, null, Crawl(49, [
            .. Kills(1, 8, "12.500"),
            L("10:08:00", "You have gained a level! Welcome to level 50!"),
            .. Kills(9, 30, "1.000"),
            L("10:38:30", "You have completed the Dungeon Crawl and earned reward loot!")]));
        var st = Stats(Assert.Single(s.Closed));
        Assert.Equal(1.0, st.LevelsGained, 6);
        // One level in the 8 minutes to the ding is 7.5 an hour; over the whole 38 minutes it read 1.6.
        Assert.InRange(st.LevelsPerHour!.Value, 6.0, 9.0);
        Assert.Equal(30, st.CapBar, 6);
    }

    /// <summary>
    /// Scrubbed from the shape of 11-09 and 11-10: SHD/SHM/WIZ at 50 with a /who in its crawl, the main (CLR/BRD/SHM) swapped in
    /// with a /who, back to SHD/SHM/WIZ by a /who in town only, then SHD, SHM, WIZ and Half Dark Elf reincarnate in one second.
    /// </summary>
    private static (PathfinderEngine e, List<Visit> visits) SwapsThenAReincarnation()
    {
        const string mon = "Mon Nov 09", tue = "Tue Nov 10";
        string[] lines =
        [
            L("09:59:00", "You have gained a level! Welcome to level 50!", mon),
            L("10:00:00", "You have entered Nektropos Castle 4 (Refined).", mon),
            L("10:00:30", "[50 SHD/SHM/WIZ] Standin (Half Dark Elf) ZONE: Nektropos Castle", mon),
            .. Kills(1, 8, "2.000", mon),
            L("10:19:00", "You have completed the Dungeon Crawl and earned reward loot!", mon),
            L("10:20:00", "You have entered Nektropos Castle.", mon),
            L("10:30:00", "[50 CLR/BRD/SHM] Standin (Ogre) ZONE: Nektropos Castle", mon),
            L("10:31:00", "You have entered Nektropos Castle 4 (Refined).", mon),
            L("10:31:30", "[50 CLR/BRD/SHM] Standin (Ogre) ZONE: Nektropos Castle", mon),
            .. Kills(32, 8, "2.000", mon),
            L("10:44:00", "You have completed the Dungeon Crawl and earned reward loot!", mon),
            L("10:45:00", "You have entered Nektropos Castle.", mon),
            L("10:50:00", "[50 SHD/SHM/WIZ] Standin (Half Dark Elf) ZONE: Nektropos Castle", mon),
            L("10:51:00", "You have entered Nektropos Castle 4 (Refined).", mon),
            .. Kills(52, 8, "2.000", mon),
            L("11:04:00", "You have completed the Dungeon Crawl and earned reward loot!", mon),
            L("11:05:00", "You have entered Nektropos Castle.", mon),
            L("17:12:00", "You have gained the ability \"Race Reincarnation: Half Dark Elf\" at a cost of 0 ability points.", tue),
            L("17:12:00", "You have gained the ability \"Class Reincarnation: Shadow Knight\" at a cost of 0 ability points.", tue),
            L("17:12:00", "You have gained the ability \"Class Reincarnation: Shaman\" at a cost of 0 ability points.", tue),
            L("17:12:00", "You have gained the ability \"Class Reincarnation: Wizard\" at a cost of 0 ability points.", tue),
            L("17:26:00", "[3 SHD/SHM/WIZ] Standin (Half Dark Elf) ZONE: Nektropos Castle", tue),
        ];
        var (e, s) = Feed(null, null, lines);
        Assert.Equal(3, s.Closed.Count);
        return (e, s.Closed);
    }

    [Fact]
    public void AnAtCapVisitIsWorthNothingWhenItsOwnLoadoutReincarnates()
    {
        var (e, visits) = SwapsThenAReincarnation();
        Assert.Equal("SHD/SHM/WIZ", visits[0].Trio);
        Assert.True(CapBank.Lost(visits[0], e.State.Roster, new TrackerOptions()));   // its /who named the trio that reincarnated
    }

    [Fact]
    public void AnAtCapVisitKeepsItsBarWhenTheReincarnationIsNotClearlyItsLoadout()
    {
        var (e, visits) = SwapsThenAReincarnation();
        var o = new TrackerOptions();
        Assert.False(CapBank.Lost(visits[1], e.State.Roster, o));   // the main's: another trio
        Assert.False(CapBank.Lost(visits[2], e.State.Roster, o));   // no /who inside it: the trio is carried, so unclear
    }

    [Fact]
    public void AnAtCapVisitKeepsItsBarWhenTheCapRisesBeforeTheReincarnation()
    {
        // Filled at 50 on 12-05; Kunark raises the cap on 12-08, the trio levels to 55 on it, then reincarnates.
        const string sat = "Sat Dec 05", thu = "Thu Dec 10";
        string[] lines =
        [
            L("09:59:00", "You have gained a level! Welcome to level 50!", sat),
            L("10:00:00", "You have entered Nektropos Castle 4 (Refined).", sat),
            L("10:00:30", "[50 SHD/SHM/WIZ] Standin (Half Dark Elf) ZONE: Nektropos Castle", sat),
            .. Kills(1, 8, "2.000", sat),
            L("10:20:00", "You have entered Nektropos Castle.", sat),
            .. Enumerable.Range(51, 5).Select(n => L($"12:{n:00}:00", $"You have gained a level! Welcome to level {n}!", thu)),
            L("13:00:00", "You have gained the ability \"Race Reincarnation: Half Dark Elf\" at a cost of 0 ability points.", thu),
            L("13:00:00", "You have gained the ability \"Class Reincarnation: Shadow Knight\" at a cost of 0 ability points.", thu),
            L("13:00:00", "You have gained the ability \"Class Reincarnation: Shaman\" at a cost of 0 ability points.", thu),
            L("13:00:00", "You have gained the ability \"Class Reincarnation: Wizard\" at a cost of 0 ability points.", thu),
        ];
        var (e, s) = Feed(null, null, lines);
        Assert.False(CapBank.Lost(Assert.Single(s.Closed), e.State.Roster, new TrackerOptions()));
    }
}
