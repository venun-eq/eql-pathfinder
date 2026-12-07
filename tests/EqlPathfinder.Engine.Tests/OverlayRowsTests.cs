using System.Globalization;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Live;

namespace EqlPathfinder.Engine.Tests;

/// <summary>The overlay's rows, penalty words, levels/h verdict and route words are decided once, in the engine (docs/specs/overlay-rows.md).</summary>
public class OverlayRowsTests
{
    private static FarmPace Farm(string? levels) => new("early", null, null, 1, 0.25, null, "") { Levels = levels };

    private static RunPace Pace(string verdict, double ks = 1, double expected = 4, int runs = 5, OthersHere? others = null) =>
        new(verdict, ks, 4, runs, 0.15, 0.9, 0.9, "normal", expected) { Others = others };

    [Fact]
    public void BelowTheCapEveryRowSetHasLevelsAndTheCapsHasNone()
    {
        var d4 = OverlayRows.Plan(false, VisitKinds.Farming, Farm("levels 18–22"));
        Assert.Equal([OverlayRow.Levels, OverlayRow.T5, OverlayRow.Kills], d4.Crawl);   // Levels/h first on every crawl card
        Assert.Equal([OverlayRow.Levels, OverlayRow.T5], d4.Done);
        var grouped = OverlayRows.Plan(false, VisitKinds.Grouped, null);
        Assert.Contains(OverlayRow.Levels, grouped.Crawl);
        Assert.Contains(OverlayRow.Levels, grouped.Done);
        var d0 = OverlayRows.Plan(false, VisitKinds.Leveling, null);
        Assert.Equal([OverlayRow.Levels], d0.Crawl);   // D0-D2: Levels/h alone, the why line says the rest
        Assert.Equal([OverlayRow.Levels], d0.Done);
        var cap = OverlayRows.Plan(true, VisitKinds.Farming, Farm(null));
        Assert.DoesNotContain(OverlayRow.Levels, cap.Crawl);
        Assert.DoesNotContain(OverlayRow.Levels, cap.Done);
        var raid = OverlayRows.Plan(false, VisitKinds.Raid, null);
        Assert.DoesNotContain(OverlayRow.Levels, raid.Crawl);
    }

    [Fact]
    public void ACardAtTheCapFarmedWithNoLevelsBandHasNoLevelsRow()
    {
        // A farm verdict with no "levels 18-22" band is a visit at the cap: Major-eq/h alone, on both cards.
        var p = OverlayRows.Plan(false, VisitKinds.Farming, Farm(null));
        Assert.Equal([OverlayRow.T5, OverlayRow.Kills], p.Crawl);
        Assert.Equal([OverlayRow.T5], p.Done);
    }

    [Theory]
    [InlineData(1.2, "+20% XP to level")]
    [InlineData(2.0, "+100% XP to level")]
    [InlineData(1.0, null)]
    [InlineData(null, null)]
    public void ThePenaltyHasOneWording(double? multiplier, string? words) => Assert.Equal(words, OverlayRows.Penalty(multiplier));

    [Fact]
    public void LevelsHIsJudgedAgainstItsOwnTickWithShortWordsOffRoutes()
    {
        var slow = OverlayRows.Levels(3.0, Pace("slow", 0.8), false);
        Assert.Equal(("25% slower", Tone.Warn, 4.0, true), (slow.Word, slow.Tone, slow.Tick!.Value, slow.Judged));   // 3.0 against 4.0, whatever the kill speed said
        var fast = OverlayRows.Levels(5, Pace("fast", 1.12), false);
        Assert.Equal(("25% faster", Tone.Good), (fast.Word, fast.Tone));
        Assert.Equal(("on pace", Tone.None), (OverlayRows.Levels(4, Pace("pace"), false).Word, OverlayRows.Levels(4, Pace("pace"), false).Tone));
        var early = OverlayRows.Levels(1, Pace("early"), false);
        Assert.Equal("warming up", early.Word);
        Assert.True(early.Judged);
        var none = OverlayRows.Levels(1, Pace("none"), false);
        Assert.Equal("no usual yet", none.Word);
        Assert.Null(none.Tick);
        Assert.False(none.Judged);
        Assert.False(OverlayRows.Levels(1, null, false).Judged);
    }

    [Fact]
    public void LevelsHSaysFivePercentFiveNotTheKillSpeedsSix()
    {
        // after-d4: 4.2 against a 4.0 tick is 5%, inside the 15% band, whatever the kill speed (1.06) says.
        var j = OverlayRows.Levels(4.2, Pace("fast", 1.06, 4.0), false);
        Assert.Equal(("on pace", Tone.None), (j.Word, j.Tone));
        var out5 = OverlayRows.Levels(4.8, Pace("fast", 1.06, 4.0), false);   // 20% over
        Assert.Equal("20% faster", out5.Word);
    }

    [Fact]
    public void OnRoutesLevelsHUsesTheSameShortWordsOutsideTheBand()
    {
        Assert.Equal("25% faster", OverlayRows.Levels(5, Pace("pace", 1.0, 4.0), true).Word);
        Assert.Equal("25% slower", OverlayRows.Levels(3, Pace("pace", 0.95, 4.0), true).Word);
        Assert.Equal("on pace", OverlayRows.Levels(4.24, Pace("pace", 1.0, 4.0), true).Word);   // inside the band, on routes too
    }

    [Theory]
    [InlineData(3.5, Tone.None)]    // 12.5% under: inside the 15% band
    [InlineData(3.3, Tone.Warn)]    // 17.5% under
    [InlineData(4.2, Tone.None)]    // 5% over: inside
    [InlineData(4.5, Tone.None)]    // 12.5% over
    [InlineData(4.7, Tone.Good)]    // 17.5% over
    public void OneToneRuleForBothYardsticksOnAndOffRoutes(double now, Tone tone)
    {
        Assert.Equal(tone, OverlayRows.Levels(now, Pace("pace", 1.0, 4.0), true).Tone);
        Assert.Equal(tone, OverlayRows.Levels(now, Pace("pace", 1.0, 4.0), false).Tone);
        Assert.Equal(tone, OverlayRows.Levels(now, Pace("none", runs: 1, others: new OthersHere(5, 4.0, 4.0)), true).Tone);
    }

    [Fact]
    public void WithNoUsualOfYoursPlayersWhoShareAreTheYardstickOnRoutesOnly()
    {
        var others = new OthersHere(5, 4.0, 4.0);
        var on = OverlayRows.Levels(4.2, Pace("none", runs: 1, others: others), true);
        Assert.Equal(4.0, on.Tick);
        Assert.Equal("on pace", on.Word);
        Assert.True(on.Judged);
        Assert.Equal("Against 5 players who share. Yours counts from your 3rd visit; this is your 2nd.", on.Foot);
        Assert.Equal("25% faster", OverlayRows.Levels(5, Pace("none", runs: 1, others: others), true).Word);
        var off = OverlayRows.Levels(4.2, Pace("none", runs: 1, others: others), false);
        Assert.Null(off.Tick);
        Assert.Null(off.Foot);
        Assert.Equal("no usual yet", off.Word);
        Assert.False(OverlayRows.Levels(4.2, Pace("none", runs: 1), true).Judged);
        Assert.Equal("no usual yet", OverlayRows.Levels(4.2, Pace("none", runs: 1), true).Word);   // under 3 players: nobody to judge by
    }

    [Fact]
    public void TheLevelRowSaysOnRouteOnlyWhenTheSnapshotIsOnRoute()
    {
        var j = new JourneyView("t", null, 35, 50, 2, 3.74, "25% slower than your finished trios at these levels");
        Assert.Equal("≈ 3.7 h to 50 on route", OverlayRows.Eta(j, true));
        Assert.Equal("≈ 3.7 h to 50", OverlayRows.Eta(j, false));   // the model's long note is never drawn
        Assert.Null(OverlayRows.Eta(new JourneyView("t", null, 35, 50, 2, null, null), true));
    }

    private static CrawlCount C(CrawlSource s, int? lo, int? hi) => new(s, lo, hi, 60, 47, 103, [], [], 4, 9, 15, 0, false);

    [Fact]
    public void WaitingReadsInRunsFromWhereThePlayerStands()
    {
        var kedge = new NowStop("Kedge Keep D0", 41, 43) { Count = C(CrawlSource.Here, 2, 2), RunsLeft = C(CrawlSource.Here, 1, 1) };
        var fear = new NowStop("Plane of Fear D0", 43, 49) { Count = C(CrawlSource.OneRun, 2, 2), Guess = true };
        var words = OverlayRows.Waiting([kedge, fear])!;
        Assert.Equal(("Kedge Keep D0", "1 run to 43", "then Plane of Fear D0 · ≈ 2 runs to 49"), (words.Place, words.Right, words.Then));
        Assert.Equal("a try · 2 to 3 runs to 24", OverlayRows.Waiting([new NowStop("Guk D1", 20, 24, Try: true) { Count = C(CrawlSource.Here, 2, 3), RunsLeft = C(CrawlSource.Here, 2, 3) }])!.Right);
        Assert.Equal("to 24 · 9 min a level", OverlayRows.Waiting([new NowStop("Guk D1", 20, 24) { Count = C(CrawlSource.Here, 2, 3), MinutesPerLevel = 9 }])!.Right);   // no runs left from the engine: no count, no fallback to the stop's own
    }

    [Fact]
    public void WaitingReadsAHuntAndPerLevelByTheirTime()
    {
        var hunt = new NowStop("Lake Rathetear", 24, 26) { Hunt = true, Hours = 25 / 60.0 };
        var perLevel = new NowStop("Befallen D4", 10, 20) { Count = C(CrawlSource.PerLevel, null, null), Hours = 1.1 };
        Assert.Equal("hunt to 26 · ≈ 25 min", OverlayRows.Waiting([hunt])!.Right);
        Assert.Equal("to 20 · ≈ 1.1 h", OverlayRows.Waiting([perLevel])!.Right);
        Assert.Equal("then Befallen D4 · to 20 · ≈ 1.1 h", OverlayRows.Waiting([hunt, perLevel])!.Then);
    }

    [Fact]
    public void TheLevelRowDropsNextMinutesOnTheRouteButNotOnAHuntOrOff()
    {
        var j = new JourneyView("t", null, 35, 50, 2, 2.9, null);
        Assert.Equal("≈ 2.9 h to 50 on route", OverlayRows.LevelRow(7, true, j, true, false, 1.2));
        Assert.Equal("", OverlayRows.LevelRow(7, true, null, true, false, 1.2));
        Assert.Equal("+20% XP to level", OverlayRows.LevelRow(7, true, null, true, true, 1.2));
        Assert.Equal("next 7 min", OverlayRows.LevelRow(7, true, null, true, true, 1.0, hunt: true));
        Assert.Equal("next 7 min", OverlayRows.LevelRow(7, true, null, false, true, 1.0));
    }

    [Fact]
    public void NextFollowsTheRouteOrNamesItsUnitAndPenalty()
    {
        Assert.Equal("NEXT ON YOUR ROUTE", OverlayRows.NextHeading(true, "Levels/h", "+20% XP to level"));
        Assert.Equal("NEXT · estimated Levels/h at +20% XP to level", OverlayRows.NextHeading(false, "Levels/h", "+20% XP to level"));
        Assert.Equal("NEXT · estimated Major-eq/h", OverlayRows.NextHeading(false, "Major-eq/h", null));
    }

    [Fact]
    public void BelowTheCapBothJudgedRowsShowBeforeAnyDrop()
    {
        // A first visit below the cap: no drop, no usual. Levels/h leads, and Major-eq/h keeps its row and its word.
        Assert.True(OverlayRows.Shows(0, OverlayRow.Levels, true, null, null));
        Assert.True(OverlayRows.Shows(1, OverlayRow.T5, true, null, null));
        Assert.False(OverlayRows.Shows(2, OverlayRow.Kills, true, null, null));
        // At the cap the lead alone stays when empty.
        Assert.True(OverlayRows.Shows(0, OverlayRow.T5, false, null, null));
        Assert.False(OverlayRows.Shows(1, OverlayRow.Kills, false, null, null));
        Assert.True(OverlayRows.Shows(1, OverlayRow.Kills, false, 2.0, null));
    }

    [Fact]
    public void WithAVerdictButNoTickLevelsHHasNoVerdictNotTheKillSpeeds()
    {
        var j = OverlayRows.Levels(3.0, Pace("slow", 0.8, expected: 0), false);
        Assert.Equal(("no usual yet", Tone.None, false), (j.Word, j.Tone, j.Judged));
        Assert.Null(j.Tick);
    }

    [Fact]
    public void TheFootNamesTheYardstickOnceInVisits()
    {
        Assert.Equal("Against your usual here: your 5 visits.", OverlayRows.Levels(3.0, Pace("slow", 0.8, runs: 5), false).Foot);
        Assert.Equal("Against your usual here: your 14 visits.", OverlayRows.Levels(4.0, Pace("pace", 1.0, runs: 14), true).Foot);
        Assert.Null(OverlayRows.Levels(3.0, Pace("early"), false).Foot);   // nothing to judge, nothing to name
        Assert.Null(OverlayRows.Levels(3.0, Pace("none", runs: 1), false).Foot);
    }

    [Fact]
    public void TheWhyLineSpeaksOnlyWhenLevelsHIsOffItsTick()
    {
        var slow = new RunPace("slow", 3.1 / 4.1, 4.1, 5, 0.15, 0.9, 0.9, "normal", 4.0);
        var off = OverlayRows.Levels(2.1, slow, false);
        Assert.Equal("Slow kills: 3.1 a minute, your usual here 4.1. XP per kill normal here.", OverlayRows.Why(slow, off));
        Assert.Equal("Slow kills: 3.1 a minute, your usual here 4.1. XP per kill low for here.", OverlayRows.Why(slow with { Xp = "low" }, off));
        var lowXp = Pace("pace", 1.0, 4.0) with { Xp = "low" };
        Assert.Equal("XP per kill low for here.", OverlayRows.Why(lowXp, OverlayRows.Levels(2.1, lowXp, false)));
        Assert.Null(OverlayRows.Why(slow, OverlayRows.Levels(4.0, slow, false)));   // levels on pace: all is well, no sentence
        Assert.Null(OverlayRows.Why(slow, OverlayRows.Levels(2.1, Pace("early"), false)));
    }

    [Fact]
    public void TheYardstickFootStaysOnPaceAndTheCompletionNoteJoinsItOnlyWhenRed()
    {
        var onPace = OverlayRows.Levels(4.0, Pace("pace", 1.0, 4.0), false);
        Assert.Equal("Against your usual here: your 5 visits.", OverlayRows.WithCompletion(onPace.Foot, onPace, true));
        var red = OverlayRows.Levels(3.0, Pace("slow", 0.8, 4.0), false);
        Assert.Equal("Against your usual here: your 5 visits. " + OverlayRows.CompletionNote, OverlayRows.WithCompletion(red.Foot, red, true));
        Assert.Equal(red.Foot, OverlayRows.WithCompletion(red.Foot, red, false));   // a finished crawl has its completion XP in
    }

    private static FarmPace FarmOf(string verdict, int runs, string basis = "crawls you finished, solo, levels 18–22") => new(verdict, 0.1, 40, runs, 0.25, 44, basis) { Levels = "levels 18–22" };

    [Fact]
    public void OneFootNamesTheBasisOnceWhenBothRowsShareItAndEachWhenTheyDiffer()
    {
        var own = OverlayRows.Levels(4.0, Pace("pace", 1.0, 4.0, runs: 5), false);
        Assert.Equal("Against your usual here: your 5 finished solo visits.", OverlayRows.Foot(own, FarmOf("more", 5)));
        Assert.Equal("Levels/h: your 5 visits. Major-eq/h: your 7 finished solo visits.", OverlayRows.Foot(own, FarmOf("more", 7)));
        var others = OverlayRows.Levels(4.2, Pace("none", runs: 3, others: new OthersHere(5, 4.0, 4.0)), true);
        Assert.Equal("Levels/h: 5 players who share. Major-eq/h: your 5 finished solo visits.", OverlayRows.Foot(others, FarmOf("less", 5)));
        Assert.Equal("Levels/h: 5 players who share. Major-eq/h has no usual here yet: 1 of 3 earlier visits like this one at levels 18–22.", OverlayRows.Foot(others, FarmOf("none", 1)));
        Assert.Equal(own.Foot, OverlayRows.Foot(own, null));
    }

    [Fact]
    public void TheWhyLineWritesItsNumbersTheSameInACommaCulture()
    {
        var was = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            var slow = new RunPace("slow", 3.1 / 4.1, 4.1, 5, 0.15, 0.9, 0.9, "normal", 4.0);
            Assert.Equal("Slow kills: 3.1 a minute, your usual here 4.1. XP per kill normal here.", OverlayRows.Why(slow, OverlayRows.Levels(2.1, slow, false)));
        }
        finally { CultureInfo.CurrentCulture = was; }
    }

    [Fact]
    public void TheLevelRowSaysAtLeastWhenTheBarIsAFloor()
    {
        Assert.Equal("at least 40%", OverlayRows.LevelRow(null, true, null, false, true, 1.0, floorPercent: 40));
        Assert.Equal("", OverlayRows.LevelRow(null, true, null, false, true, 1.0));
    }

    [Fact]
    public void TheLevelRowCarriesThePenaltyInCompactOnly()
    {
        var j = new JourneyView("t", null, 35, 50, 2, 1.6, null);
        Assert.Equal("next 7 min · +20% XP to level", OverlayRows.LevelRow(7, true, null, false, true, 1.2));
        Assert.Equal("next 7 min", OverlayRows.LevelRow(7, true, null, false, true, 1.0));   // none at +0%
        Assert.Equal("next 7 min · ≈ 1.6 h to 50", OverlayRows.LevelRow(7, true, j, false, false, 1.2));   // Standard has the penalty under the title
        Assert.Equal("% after the next ding", OverlayRows.LevelRow(null, false, null, false, false, null));
        Assert.Equal("% after a /who", OverlayRows.LevelRow(null, false, null, false, false, null, trioUnknown: true));   // no trio: a /who gives the place
        Assert.Equal("next 7 min", OverlayRows.LevelRow(7, true, null, false, true, 1.0, trioUnknown: true));   // a known place has nothing to ask
        Assert.Equal("next ≈ 21 min", OverlayRows.LevelRow(21, true, null, false, true, 1.0, estimated: true));   // a chest's estimate is in the place
    }
}
