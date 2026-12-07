using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>campaign-cap-deadline: how many of Campaign's runs fit before the next cap's day, and the hours a day behind it.</summary>
public sealed class CapDeadlineTests
{
    static readonly DateTime Now = new(2026, 11, 30, 12, 0, 0);   // 7.5 days to Kunark's 12-08
    static readonly DateTime LogStart = new(2026, 11, 1);
    static readonly IReadOnlyList<Expansion> List = Expansions.All;

    static Journey Relevel(string start, string end, double hours, bool done = true) =>
        new("AAA", "AAA", "Human", DateTime.Parse(start), DateTime.Parse(start), DateTime.Parse(end), 1, 50, done,
            hours, hours + 2, 3, 500, 0, 100, 49, 0, [], null, null, null, [new CurvePoint(0, 1), new CurvePoint(hours, 50)]);

    static CampaignRun Run(int n, string state, double? eta = null) =>
        new(n, 1, "Human", ["BER", "ENC", "DRU"], state, 0, 1.0, [], []);

    static CampaignRun Leveling(int n, double eta) => Run(n, "leveling") with { EtaHours = eta };

    // 20 relevel hours in the 14 days: 1.43 h a day, 10.7 h to spend before 12-08
    static readonly Journey[] Played = [Relevel("2026-11-18", "2026-11-20", 10), Relevel("2026-11-25", "2026-11-27", 10)];

    [Fact]
    public void TheLevelingRunsHoursFirstThenEachRunAtTheTypicalRelevelAgainstTheRateTimesTheDays()
    {
        var runs = new[] { Leveling(12, 4), Run(13, "next"), Run(14, "planned"), Run(15, "planned") };
        var d = CapDeadlines.Of(List, Now, 50, runs, Played, LogStart)!;
        Assert.Equal(("count", 1), (d.State, d.Count));   // 4 h fits, 4 + 10 h does not
        Assert.Equal(("Kunark", "2026-12-08", 50), (d.Expansion, d.Day, d.OldCap));
        Assert.Equal(20.0 / 14, d.Rate!.Value, 6);
        Assert.Equal(14, d.Days);
        Assert.Equal((10.0, 4.0), (d.RunHours!.Value, d.LevelingHours!.Value));
        // a leveling run with no hours counts as a whole run; none fits, and the count is 0
        var none = CapDeadlines.Of(List, Now, 50, [Run(12, "leveling"), Run(13, "next")], [Relevel("2026-11-20", "2026-11-21", 12)], LogStart)!;
        Assert.Equal(("count", 0), (none.State, none.Count));
    }

    [Fact]
    public void EachRunIsPricedAtItsOwnXpToLevelAndTheLastRunThatFitsIsNamed()
    {
        static CampaignRun Xp(int n, string state, double xp) => Run(n, state) with { Xp = xp };
        // 10.7 h to spend, 10 h a run at XP 1.0: runs at 0.5, 0.5 and 2.0 cost 5, 5 and 20 h. A flat first.Xp price would fit all three
        var d = CapDeadlines.Of(List, Now, 50, [Xp(13, "next", 0.5), Xp(14, "planned", 0.5), Xp(15, "planned", 2.0)], Played, LogStart)!;
        Assert.Equal((2, 14), (d.Count, d.LastRun));
        Assert.Equal(5.0, d.RunHours!.Value, 6);
    }

    [Fact]
    public void ARateThatRoundsToZeroIsNoRate()
    {
        var runs = new[] { Leveling(12, 4), Run(13, "next"), Run(14, "planned") };
        var tiny = new[] { Relevel("2026-11-25", "2026-11-26", 0.5), Relevel("2026-10-01", "2026-10-03", 10) };
        Assert.Equal("norate", CapDeadlines.Of(List, Now, 50, runs, tiny, LogStart)!.State);
    }

    [Fact]
    public void NothingIsSaidWhenEveryRunFitsForANonBuyerWithNoRunsLeftNoNextCapOrFromItsDay()
    {
        Assert.Null(CapDeadlines.Of(List, Now, 50, [Leveling(12, 4)], Played, LogStart));   // all fit
        var runs = new[] { Leveling(12, 4), Run(13, "next"), Run(14, "planned") };
        Assert.NotNull(CapDeadlines.Of(List, Now, 50, runs, Played, LogStart));
        var notOwned = Ownership.ListFor(List, [new ExpansionAnswer("Kunark", Owning.NotOwned)]);
        Assert.Null(CapDeadlines.Of(notOwned, Now, 50, runs, Played, LogStart));
        Assert.Null(CapDeadlines.Of(List, Now, 50, [Run(1, "done")], Played, LogStart));
        Assert.Null(CapDeadlines.Of([List[0]], Now, 50, runs, Played, LogStart));
        Assert.Null(CapDeadlines.Of(List, new DateTime(2026, 12, 8), 50, runs, Played, LogStart));
    }

    [Fact]
    public void WithNoFinishedRelevelThereIsNoCountAndWithNoRateThereIsOnlyTheRunsHours()
    {
        var runs = new[] { Leveling(12, 4), Run(13, "next"), Run(14, "planned") };
        Assert.Equal("nohours", CapDeadlines.Of(List, Now, 50, runs, [Relevel("2026-11-25", "2026-11-27", 10, done: false)], LogStart)!.State);
        var old = CapDeadlines.Of(List, Now, 50, runs, [Relevel("2026-11-01", "2026-11-03", 9.7)], LogStart)!;
        Assert.Equal(("norate", null, 9.7), (old.State, old.Count, old.RunHours));
        var fresh = CapDeadlines.Of(List, Now, 50, runs, Played, Now.AddDays(-2))!;
        Assert.Equal("norate", fresh.State);
    }

    [Fact]
    public void TheRateIsRelevelingHoursInTheWindowOverThe14DaysOrTheLogsDaysAndNoneUnder3()
    {
        Assert.Equal(20.0 / 14, CapDeadlines.Rate(Played, LogStart, Now)!.Value.PerDay, 6);
        Assert.Equal(14, CapDeadlines.Rate(Played, LogStart, Now)!.Value.Days);
        // a relevel half inside the window counts half: 12 h from 11-12 to 11-20 has 3.5 days of 8 inside (the window opens 11-16 at noon)
        Assert.Equal(5.25 / 14, CapDeadlines.Rate([Relevel("2026-11-12", "2026-11-20", 12)], LogStart, Now)!.Value.PerDay, 6);
        // a log that began 5 days ago divides by 5
        Assert.Equal(20.0 / 5, CapDeadlines.Rate([Relevel("2026-11-26", "2026-11-28", 20)], Now.AddDays(-5), Now)!.Value.PerDay, 6);
        Assert.Equal(5, CapDeadlines.Rate([Relevel("2026-11-26", "2026-11-28", 20)], Now.AddDays(-5), Now)!.Value.Days);
        Assert.Null(CapDeadlines.Rate(Played, Now.AddDays(-2.9), Now));
        Assert.Null(CapDeadlines.Rate([Relevel("2026-11-01", "2026-11-03", 9)], LogStart, Now));
        Assert.Null(CapDeadlines.Rate([], LogStart, Now));
        Assert.Null(CapDeadlines.Rate(Played, null, Now));
    }

    [Fact]
    public void OnTheBetaTheTypicalRelevelIsTheSumOfTypicalAtEveryLevelNotTheOldWholeRelevelsTypical()
    {
        var runs = new[] { Leveling(12, 4), Run(13, "next"), Run(14, "planned"), Run(15, "planned") };
        var d = CapDeadlines.Of(List, Now, 50, runs, Played, LogStart, () => 5.0)!;
        Assert.Equal(5.0, d.RunHours!.Value, 6);   // today's would say 10
        Assert.Equal(2, d.Count);   // 10.7 h: 4 + 5 fit, 4 + 5 + 5 does not
        // under 3 relevels at some level the beta has no unit: no count, as with no finished relevel
        Assert.Equal("nohours", CapDeadlines.Of(List, Now, 50, runs, Played, LogStart, () => null)!.State);
    }
}
