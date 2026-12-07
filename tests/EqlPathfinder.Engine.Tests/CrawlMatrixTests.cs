using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>crawl-matrix, part 1 of routes that count crawls (docs/specs/crawl-matrix.md): made-up crawls, nobody's log.</summary>
public class CrawlMatrixTests
{
    private static readonly DateTime T0 = new(2026, 11, 1);
    private static double Bar(int l) => XpBars.Bar(l);

    /// <summary>A finished solo crawl at The Pit D1 that gave <paramref name="levels"/> of the bar it started in, in <paramref name="minutes"/>.</summary>
    private static CrawlFact Crawl(int start, double levels, double minutes = 10, int d = 1, bool finished = true, bool grouped = false, string place = "The Pit") =>
        new(place, d, start, start, finished, grouped, levels * Bar(start), minutes, "WAR/CLR/DRU", T0);

    private static CrawlAsk Ask(double from, int to, Func<int, int>? rank = null, int cap = 50, bool perLevel = false, int d = 1) =>
        new("The Pit", d, from, to, cap, rank ?? (_ => 0), PerLevelKnown: perLevel);

    private sealed class Sharers(params CrawlFact[] facts) : ICrawlSource
    {
        public IReadOnlyList<CrawlFact> Crawls(CrawlAsk ask) => facts;
    }

    [Fact]
    public void RunsAreTheFewestAndMostTheCrawlsTherePointTo()
    {
        // Half a level and a quarter of a level a run: two runs at best, four at worst, to climb one level.
        var n = CrawlMatrix.Of([Crawl(10, 0.5), Crawl(10, 0.25)]).For(Ask(10, 11))!;
        Assert.Equal(CrawlSource.Here, n.Source);
        Assert.Equal((2, 4), (n.Low, n.High));
        Assert.Equal([10.5, 11], n.ReachesFewest);
        Assert.Equal([10.25, 10.5, 10.75, 11], n.ReachesMost);
        Assert.Equal((2, (int?)10, (int?)10), (n.Crawls, n.FromLevel, n.ToLevel));
        Assert.False(n.TimeMayBeOff);
    }

    [Fact]
    public void MinutesAreOneGuessWithTheRangeOfTheCrawlsTimes()
    {
        var n = CrawlMatrix.Of([Crawl(10, 0.5, 10), Crawl(10, 0.25, 20)]).For(Ask(10, 11))!;
        Assert.Equal(3 * 15, n.Minutes!.Value, 6);   // the middle of 2 and 4 runs, times the median crawl
        Assert.Equal((2 * 10, 4 * 20), (n.MinutesLow, n.MinutesHigh));
    }

    [Fact]
    public void ARunStartingPartWayThroughALevelNeedsLess()
    {
        var n = CrawlMatrix.Of([Crawl(10, 0.5), Crawl(10, 0.25)]).For(Ask(10.5, 11))!;
        Assert.Equal((1, 2), (n.Low, n.High));
    }

    [Fact]
    public void ARunThatFillsMoreThanTheLevelCarriesIntoTheNextOnesBar()
    {
        // 1.5 levels' worth of level 10's bar is less than a level of 11's (11's bar is bigger): the second level takes more than one run.
        var n = CrawlMatrix.Of([Crawl(10, 1.5), Crawl(10, 1.5)]).For(Ask(10, 12))!;
        Assert.Equal(2, n.Low);
        Assert.Equal(n.Low, n.High);
    }

    [Fact]
    public void ARelevelGivesAnotherCountFromTheSameCrawls()
    {
        var m = CrawlMatrix.Of([Crawl(10, 0.5), Crawl(10, 0.25)]);
        var plain = m.For(Ask(10, 11))!;
        var tenth = m.For(Ask(10, 11, _ => 10))!;   // rank 10: a bar twice as big
        Assert.Equal((2, 4), (plain.Low, plain.High));
        Assert.Equal((4, 8), (tenth.Low, tenth.High));
    }

    [Fact]
    public void CrawlsMoreThanFiveLevelsAwayDoNotCount()
    {
        var n = CrawlMatrix.Of([Crawl(10, 0.5), Crawl(10, 0.25), Crawl(16, 5)]).For(Ask(10, 11))!;
        Assert.Equal(2, n.Crawls);
        Assert.Equal((2, 4), (n.Low, n.High));
        var near = CrawlMatrix.Of([Crawl(15, 0.5), Crawl(10, 0.25)]).For(Ask(10, 11))!;
        Assert.Equal(2, near.Crawls);   // five levels away is in
    }

    [Fact]
    public void UnfinishedAndGroupedCrawlsNeverCount()
    {
        var n = CrawlMatrix.Of([Crawl(10, 0.5), Crawl(10, 0.25), Crawl(10, 0.9, finished: false), Crawl(10, 0.9, grouped: true)]).For(Ask(10, 11))!;
        Assert.Equal(2, n.Crawls);
        Assert.Equal((2, 4), (n.Low, n.High));
    }

    [Fact]
    public void OneCrawlHereIsOneRunWithNoSpread()
    {
        var n = CrawlMatrix.Of([Crawl(10, 0.5)]).For(Ask(10, 11))!;
        Assert.Equal(CrawlSource.OneRun, n.Source);
        Assert.Equal((2, 2, 1), (n.Low, n.High, n.Crawls));
    }

    [Fact]
    public void AnotherDifficultyIsTheNextSourceAndItsTimeMayBeOff()
    {
        var n = CrawlMatrix.Of([Crawl(10, 0.5, d: 3), Crawl(10, 0.25, d: 3), Crawl(10, 0.1, d: 6), Crawl(10, 0.2, d: 6)]).For(Ask(10, 11))!;
        Assert.Equal(CrawlSource.OtherDifficulty, n.Source);
        Assert.Equal(3, n.Difficulty);   // the nearest
        Assert.True(n.TimeMayBeOff);
        Assert.Equal((2, 4), (n.Low, n.High));
    }

    [Fact]
    public void TheNearestOtherDifficultyTiesGoToTheLower()
    {
        var n = CrawlMatrix.Of([Crawl(10, 0.5, d: 2), Crawl(10, 0.25, d: 2), Crawl(10, 0.1, d: 4), Crawl(10, 0.2, d: 4)]).For(Ask(10, 11, d: 3))!;
        Assert.Equal(2, n.Difficulty);
    }

    [Fact]
    public void WhenHereHasTwoItBeatsAnotherDifficultyWithMore()
    {
        var n = CrawlMatrix.Of([Crawl(10, 0.5), Crawl(10, 0.25), Crawl(10, 0.1, d: 2), Crawl(10, 0.2, d: 2), Crawl(10, 0.3, d: 2)]).For(Ask(10, 11))!;
        Assert.Equal((CrawlSource.Here, 1), (n.Source, n.Difficulty));
    }

    [Fact]
    public void OneRunAtAnotherDifficultyIsAnswerEnoughWhenNothingIsHere()
    {
        var n = CrawlMatrix.Of([Crawl(10, 0.5, d: 4)]).For(Ask(10, 11))!;
        Assert.Equal(CrawlSource.OneRun, n.Source);
        Assert.True(n.TimeMayBeOff);
    }

    [Fact]
    public void PlayersWhoShareComeAfterYourOwnAndCountLikeYours()
    {
        Assert.Equal(CrawlSource.Shared, CrawlMatrix.Of([], new Sharers(Crawl(10, 0.5), Crawl(10, 0.25))).For(Ask(10, 11))!.Source);
        Assert.Equal(CrawlSource.Here, CrawlMatrix.Of([Crawl(10, 0.5), Crawl(10, 0.25)], new Sharers(Crawl(10, 0.1))).For(Ask(10, 11))!.Source);
    }

    [Fact]
    public void WithNoCrawlsAtAllTheLevelNumbersAreAllThereIsAndNeverACount()
    {
        var m = CrawlMatrix.Of([Crawl(10, 0.5, place: "Elsewhere")]);
        var n = m.For(Ask(10, 11, perLevel: true))!;
        Assert.Equal(CrawlSource.PerLevel, n.Source);
        Assert.Null(n.Low);
        Assert.Null(n.High);
        Assert.Null(n.Minutes);
        Assert.Null(m.For(Ask(10, 11)));
    }

    [Fact]
    public void PastTheFirstCapOnlyCrawlsStartedPastItCount()
    {
        var facts = new[] { Crawl(49, 0.1), Crawl(50, 0.1), Crawl(51, 0.5), Crawl(52, 0.25) };
        var n = CrawlMatrix.Of(facts).For(Ask(51, 52, cap: 55))!;
        Assert.Equal((2, (int?)51, (int?)52), (n.Crawls, n.FromLevel, n.ToLevel));
        Assert.Equal((2, 4), (n.Low, n.High));
        var below = CrawlMatrix.Of(facts).For(Ask(48, 49))!;   // below 50 the crawls at 51 and up stay out, and so do the ones at 50
        Assert.Equal(1, below.Crawls);
    }

    [Fact]
    public void ARangeNeverReachesPastTheCap()
    {
        var n = CrawlMatrix.Of([Crawl(51, 0.5), Crawl(51, 0.25)]).For(Ask(51, 60, cap: 52))!;
        Assert.Equal((2, 4), (n.Low, n.High));   // one level to the cap, not nine
        Assert.Null(CrawlMatrix.Of([Crawl(51, 0.5)]).For(Ask(52, 60, cap: 52)));   // already there: nothing to count
    }

    [Fact]
    public void EachRunReadAtItsOwnLevelIsTheCheckBesideTheAnswer()
    {
        // The crawls at 6 are tiny, the ones at 12 big. From 10 the answer reads them all; the check reads level 12's cell once the runs get there.
        var m = CrawlMatrix.Of([Crawl(6, 0.2), Crawl(12, 0.9), Crawl(12, 0.7)]);
        var n = m.For(Ask(10, 14))!;
        Assert.NotNull(n.Check);
        Assert.NotEqual((n.Low, n.High), (n.Check!.Low, n.Check.High));
        Assert.Equal(CrawlSource.Here, n.Source);
    }

    [Fact]
    public void TheAnswerIsTheSameValueForTheSameAskAndFacts()
    {
        var m = CrawlMatrix.Of([Crawl(10, 0.5), Crawl(10, 0.25)]);
        Assert.Equal(Ask(10, 11).Key, Ask(10, 11, _ => 0).Key);
        Assert.NotEqual(Ask(10, 11).Key, Ask(10, 11, _ => 3).Key);
        Assert.Equal(m.For(Ask(10, 11))!.Low, m.For(Ask(10, 11))!.Low);
    }

    // ---- CrawlFacts.Of: the one builder from a visit ----

    private static Visit Played(string id, double killPct, bool completed, params VisitReward[] rewards) => new()
    {
        Id = id,
        Zone = "The Pit 1",
        BaseZone = "The Pit",
        Difficulty = 1,
        Start = T0,
        Closed = true,
        Completed = completed,
        Trio = "WAR/CLR/DRU",
        LevelStart = 10,
        LevelEnd = 10,
        ActiveSeconds = 600,
        KillPercentByLevel = new() { [10] = killPct },
        Rewards = [.. rewards],
    };

    private static List<CrawlFact> Built(IEnumerable<Visit> visits, Dictionary<string, (int, int)>? party = null)
    {
        var e = new PathfinderEngine("Standin", new TrackerOptions(), new TrackerTests.Sink());
        var pf = PlayFacts.From([.. visits], e.State, party: party);
        return CrawlFacts.Of(pf, new TrackerOptions());
    }

    [Fact]
    public void AFinishedCrawlWithNoSizedChestGetsAFifthOfItsKillsAsItsChest()
    {
        var f = Assert.Single(Built([Played("a", 50, true)]));
        Assert.Equal(0.6 * Bar(10), f.RawXp, 6);   // 50% of level 10's bar, plus the chest's fifth of it
        Assert.Equal(10, f.Minutes, 6);
        Assert.True(f.Finished);
        Assert.Equal("WAR/CLR/DRU", f.Trio);
    }

    [Fact]
    public void ASizedChestIsTakenAsMeasuredAndAnUnfinishedCrawlHasNone()
    {
        var chest = new VisitReward { Id = "r", Time = T0, Share = 20, Sizing = false, Level = 10, BarStart = 10, KillPercentByLevel = new() { [10] = 50 } };
        Assert.Equal(0.7 * Bar(10), Assert.Single(Built([Played("a", 50, true, chest)])).RawXp, 6);
        var left = Assert.Single(Built([Played("a", 50, false)]));
        Assert.Equal(0.5 * Bar(10), left.RawXp, 6);
        Assert.False(left.Finished);
    }

    [Fact]
    public void AChestThatDingsIsConvertedPartInItsOwnLevelAndPartInTheNext()
    {
        // 90% into level 10, a 30% chest: 10% fills level 10's bar, the other 20% lies in level 11's (the script's way), not 30% of level 11's.
        var chest = new VisitReward { Id = "r", Time = T0, Share = 30, Sizing = false, Level = 10, BarStart = 90, KillPercentByLevel = new() { [10] = 50 } };
        var v = Played("a", 50, true, chest);
        v.LevelEnd = 11;
        var f = Assert.Single(Built([v]));
        Assert.Equal(0.6 * Bar(10) + 0.2 * Bar(11), f.RawXp, 6);
    }

    private static List<CrawlFact> BuiltAtRank2(Visit v)
    {
        var e = new PathfinderEngine("Standin", new TrackerOptions(), new TrackerTests.Sink());
        e.State.Roster.Classes["WAR"] = new Incarnation { Name = "WAR", Rank = 2 };   // rank 2 below the cap, 0 at it
        return CrawlFacts.Of(PlayFacts.From([v], e.State), new TrackerOptions());
    }

    [Fact]
    public void AChestReadAtTheCapIsAFifthOfTheKillsAsTheyWerePenalisedNotAsTheCapBarPriced()
    {
        var chest = new VisitReward { Id = "r", Time = T0, Share = 7, Sizing = false, Level = 50, BarStart = 10, KillPercentByLevel = new() { [10] = 50 } };
        var f = Assert.Single(BuiltAtRank2(Played("a", 50, true, chest)));
        Assert.Equal(0.6 * Bar(10) * Planner.XpMultiplier(2), f.RawXp, 6);
    }

    [Fact]
    public void AChestThatDingsTheCapWithASpillBringsTheWholeFifthOfThePenalisedKills()
    {
        // 95% into 49 at rank 2, an 8% chest that dings the cap: 5% fills 49's bar, 3% spills into the cap's (rank 0). Measured and banked
        // together come to the fifth of the kills as played, however the spill's bar is priced.
        var chest = new VisitReward { Id = "r", Time = T0, Share = 8, Sizing = false, Level = 49, BarStart = 95, KillPercentByLevel = new() { [49] = 50 } };
        var v = Played("a", 50, true, chest);
        v.LevelStart = 49;
        v.LevelEnd = 50;
        v.KillPercentByLevel = new() { [49] = 50 };
        v.CapDingAt = T0;
        Assert.Equal(0.6 * Bar(49) * Planner.XpMultiplier(2), Assert.Single(BuiltAtRank2(v)).RawXp, 6);
    }

    [Fact]
    public void AnUnsizedChestOfACrawlEndedAtTheCapIsAFifthOfThePenalisedKillsToo()
    {
        var v = Played("a", 50, true);
        v.LevelEnd = 50;
        Assert.Equal(0.6 * Bar(10) * Planner.XpMultiplier(2), Assert.Single(BuiltAtRank2(v)).RawXp, 6);
    }

    [Fact]
    public void ACrawlsRawXpCarriesItsOwnPenaltyAndTheSameRankGivesItsLevelsBack()
    {
        var e = new PathfinderEngine("Standin", new TrackerOptions(), new TrackerTests.Sink());
        e.State.Roster.Classes["WAR"] = new Incarnation { Name = "WAR", Rank = 2 };
        var pf = PlayFacts.From([Played("a", 50, true), Played("b", 50, true)], e.State);
        var facts = CrawlFacts.Of(pf, new TrackerOptions());
        Assert.Equal(0.6 * Bar(10) * Planner.XpMultiplier(2), facts[0].RawXp, 6);
        var n = CrawlMatrix.Of(facts).For(Ask(10, 11, _ => 2))!;
        Assert.Equal(10.6, n.ReachesFewest[0], 6);   // 60% of the bar a run, as it was played
    }

    [Fact]
    public void AnAskFromTheFirstCapCountsCrawlsStartedThereWhenTheCapHasRisen()
    {
        var ask = new CrawlAsk("The Pit", 1, 50, 51, 55, _ => 0);
        var n = CrawlMatrix.Of([Crawl(50, 0.5), Crawl(50, 0.25)]).For(ask)!;
        Assert.Equal(CrawlSource.Here, n.Source);
        Assert.Equal((2, 4), (n.Low, n.High));
        Assert.Null(CrawlMatrix.Of([Crawl(50, 0.5), Crawl(50, 0.25)]).For(ask with { Cap = 50, To = 50 }));   // at the one cap: bar, not levels
    }

    [Fact]
    public void HalfOfTheKillsInAPartyIsGroupedAndLessIsNot()
    {
        Assert.True(Assert.Single(Built([Played("a", 50, true)], new() { ["a"] = (40, 20) })).Grouped);
        Assert.False(Assert.Single(Built([Played("a", 50, true)], new() { ["a"] = (40, 19) })).Grouped);
    }

    [Fact]
    public void AskCallsAVisitGroupedByTheSameRule()
    {
        // The one threshold (PlayFacts.GroupedFrom) behind Ask's segments and the matrix: exactly half is grouped, a kill fewer is not.
        Assert.True(PlayFacts.IsGrouped(0.5));
        Assert.False(PlayFacts.IsGrouped(0.499));
        Assert.True(new LevelingSegment("The Pit D1", "The Pit", 1, T0, 10, 10, 1, 0, 0, 0, 40, 0, 0, PartyShare: 0.5).Grouped);
        Assert.False(new LevelingSegment("The Pit D1", "The Pit", 1, T0, 10, 10, 1, 0, 0, 0, 40, 0, 0, PartyShare: 19 / 40.0).Grouped);
    }
}
