using EqlPathfinder.Engine.Analysis;
using Xunit;

namespace EqlPathfinder.Engine.Tests;

/// <summary>docs/specs/stops-read-in-runs.md: the stop's second line and the count's (i), from a CrawlCount alone.</summary>
public class StopWordsTests
{
    private static CrawlCount Count(CrawlSource s, int crawls, int from, int to, int? d = 4, bool off = false, int lo = 4, int hi = 5) =>
        new(s, lo, hi, 60, 47, 103, [], [], crawls, from, to, d, off);

    [Fact]
    public void HereCountsFromYourRunsAtASpanOfLevels() =>
        Assert.Equal("counted from your 9 runs here at levels 9–15", StopWords.Source(Count(CrawlSource.Here, 9, 9, 15)));

    [Fact]
    public void HereAtOneStartLevelSaysLevel() =>
        Assert.Equal("counted from your 3 runs here at level 12", StopWords.Source(Count(CrawlSource.Here, 3, 12, 12)));

    [Fact]
    public void OtherDifficultyIsAGuessWithItsCountsAndTheTimeMayBeOff() =>
        Assert.Equal("a guess from your 6 D1 runs here at levels 9–14 · the time may be off",
            StopWords.Source(Count(CrawlSource.OtherDifficulty, 6, 9, 14, d: 1, off: true)));

    [Fact]
    public void OneRunIsAGuessFromYourOneRun() =>
        Assert.Equal("a guess from your one run here at level 12", StopWords.Source(Count(CrawlSource.OneRun, 1, 12, 12)));

    [Fact]
    public void OneRunAtAnotherDifficultyNamesIt() =>
        Assert.Equal("a guess from your one D1 run here at level 12 · the time may be off",
            StopWords.Source(Count(CrawlSource.OneRun, 1, 12, 12, d: 1, off: true)));

    [Fact]
    public void SharedIsAGuessFromPlayersWhoShare() =>
        Assert.Equal("a guess from players who share: 11 runs at levels 8–16", StopWords.Source(Count(CrawlSource.Shared, 11, 8, 16)));

    [Fact]
    public void PerLevelSaysNoRunsAndKeepsItsReason() =>
        Assert.Equal("no runs counted here yet · players who share, 7 min a level",
            StopWords.Source(new CrawlCount(CrawlSource.PerLevel, null, null, null, null, null, [], [], 0, null, null, null, false), why: "players who share, 7 min a level"));

    [Fact]
    public void AHuntReadsItsWhy() =>
        Assert.Equal("the open world is quicker here", StopWords.Hunt(null, null, null, "the open world is quicker here"));

    [Fact]
    public void AHuntWithCountsReadsYourHunts() =>
        Assert.Equal("counted from your 3 hunts here at levels 22–27", StopWords.Hunt(3, 22, 27, "why"));

    [Fact] public void NoCountNoHuntIsNoLine() => Assert.Null(StopWords.Source(null));

    [Fact]
    public void FarClearReadsAGuessFromOneRunByOtherClasses()
    {
        var far = Count(CrawlSource.FarClear, 1, 32, 32, lo: 1, hi: 1);
        Assert.Equal("a guess from one D4 run here at level 32, by other classes", StopWords.Source(far, byOthers: true));
        Assert.Equal("a guess from one D4 run here at level 32", StopWords.Source(far));
    }

    private static RouteStop Stop(CrawlCount? count, bool hunt = false, bool byOthers = false, HuntFacts? hunts = null, StopWhy? why = null) =>
        new("Befallen", "Befallen D4", 4, 10, 20, 0.4, 60, null, null, false, false, false, "x", 10, "", "", false, null)
        { Count = count, Hunt = hunt, ByOthers = byOthers, Hunts = hunts, Why = why };

    [Fact]
    public void AStopWithoutACountHasNoSourceLineAndNoCountInfo()
    {
        var stop = Stop(null);
        Assert.Null(stop.SourceLine);
        Assert.Null(stop.CountInfo);
        var box = new StripBox("Befallen", 10, 20, 0.4, false, false);
        Assert.Null(box.SourceLine);
        Assert.Null(new NowStop("Befallen", 10, 20).SourceLine);
    }

    [Fact]
    public void APerLevelStopHasNoCountInfoAndAFarClearDoesNotSayItStartedNearby()
    {
        Assert.Null(Stop(new CrawlCount(CrawlSource.PerLevel, null, null, null, null, null, [], [], 0, null, null, 4, false)).CountInfo);
        var far = Count(CrawlSource.FarClear, 1, 32, 32, lo: 1, hi: 1);
        string info = Stop(far).CountInfo!;
        Assert.StartsWith("From your one finished run at Befallen D4 at level 32, the nearest you have there: ", info);
        Assert.DoesNotContain("started within", info);
        Assert.StartsWith("From your 9 finished runs at Befallen D4, started within 5 levels of 10", Stop(Count(CrawlSource.Here, 9, 9, 15)).CountInfo);
    }

    [Fact]
    public void AStopsWordsAreStopWordsOwnFromItsFields()
    {
        var c = Count(CrawlSource.Here, 9, 9, 15);
        var stop = Stop(c);
        Assert.Equal(StopWords.Source(c), stop.SourceLine);
        Assert.Equal(StopWords.Long(c, "Befallen", 10), stop.CountInfo);
        Assert.Equal(stop.SourceLine, new StripBox("Befallen", 10, 20, 0.4, false, false) { Count = c }.SourceLine);
        Assert.Equal(stop.SourceLine, new NowStop("Befallen", 10, 20) { Count = c }.SourceLine);
        Assert.EndsWith(", by other classes", Stop(Count(CrawlSource.FarClear, 1, 32, 32), byOthers: true).SourceLine);
    }

    [Fact]
    public void AHuntStopReadsItsHuntsElseItsWhy()
    {
        Assert.Equal("counted from your 3 hunts here at levels 22–27", Stop(null, hunt: true, hunts: new HuntFacts(3, 22, 27)).SourceLine);
        Assert.Equal("quicker here", new NowStop("Lake", 24, 26, Why: "quicker here") { Hunt = true }.SourceLine);
    }

    [Fact]
    public void TheLongFormNamesTheCrawlsTheWindowAndBothCounts() =>
        Assert.Equal("From your 9 finished runs at Befallen D4, started within 5 levels of 10: the least XP one gave and the most, at your bar today. " +
            "4 runs if each gives the most, 5 if each gives the least. ≈ 47–103 min.",
            StopWords.Long(Count(CrawlSource.Here, 9, 9, 15), "Befallen", 10));

    [Fact]
    public void TheLongFormOfAGuessSaysTheTimeMayBeOff() =>
        Assert.EndsWith("A different difficulty changes a run's length more than its XP, so the time may be off.",
            StopWords.Long(Count(CrawlSource.OtherDifficulty, 6, 9, 14, d: 1, off: true), "Befallen", 10));
}
