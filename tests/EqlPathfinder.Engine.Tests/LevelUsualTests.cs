using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;
using Xunit;
using static EqlPathfinder.Engine.Tests.RotationRelevelTests;
using static EqlPathfinder.Engine.Tests.TrioRelevelTests;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Your usual by the like-for-like rules (docs/specs/typical-like-for-like.md): the last 10 relevels since the 11-10 patch that started before this one, per level, kind and
/// solo or grouped, 3 needed; breaks, the verdict and its "not counted", the reason line's numbers. Relevels are built as <see cref="LevelRaceTests.Rel"/> builds them.
/// </summary>
public class LevelUsualTests
{
    private static TrioRelevel Rel(int from, int to, int diff = 4, double hpl = 0.1, int day = 0, params (int From, int To, int Diff)[] ways) =>
        LevelRaceTests.Rel($"T{day}/X/Y", from, to, diff, hpl, 0, true, day, ways);

    private static TrioRelevel Grouped(TrioRelevel r) => r with { Legs = r.Legs.Select(l => l with { Grouped = true }).ToList() };

    /// <summary>Every leg kills <paramref name="perMinute"/> a minute.</summary>
    private static TrioRelevel Killing(TrioRelevel r, Func<JourneyLeg, double> perMinute) => r with { Legs = r.Legs.Select(l => l with { Kills = (int)Math.Round(l.ActiveMinutes * perMinute(l)) }).ToList() };

    private static List<TrioRelevel> Others(int n, int from, int to, int diff = 4, double hpl = 0.1, int firstDay = 1) =>
        Enumerable.Range(0, n).Select(i => Rel(from, to, diff, hpl, firstDay + i)).ToList();

    private static LevelRace Race(IEnumerable<TrioRelevel> others, TrioRelevel raced, bool borrow = false) =>
        LevelRaces.Of([.. others, raced], others.Count(), 50, borrow)!;

    [Fact]
    public void TheUsualIsTheMiddleOfTheLastTenSinceThePatchThatStartedBeforeThisOne()
    {
        // 12 relevels since the patch, the oldest two slow: the last 10 are 0.10, 0.11 ... 0.19 h a level; one from before the patch, one that started later
        var old = Enumerable.Range(0, 12).Select(i => Rel(1, 10, hpl: i < 2 ? 0.9 : 0.1 + 0.01 * (i - 2), day: 1 + i)).ToList();
        var before = Rel(1, 10, hpl: 0.9, day: -40);
        var later = Rel(1, 10, hpl: 0.9, day: 30);   // started after the raced one: left out, or it would move the middle
        var raced = Rel(1, 10, hpl: 0.2, day: 20);
        var r = LevelRaces.Of([before, .. old, later, raced], 14, 50)!;
        Assert.Equal(LevelRaces.Window, r.Usual[0].Count);
        Assert.Equal(0.145 * 60, r.Usual[0].Minutes!.Value, 3);   // the middle of 0.10 to 0.19
        Assert.Equal(10, LevelRaces.Window);
    }

    [Fact]
    public void RelevelsFromBeforeThePatchNeverCountAndSayWhyThereIsNoUsual()
    {
        var r = Race(Enumerable.Range(0, 4).Select(i => Rel(1, 10, day: -30 + i)), Rel(1, 10, day: 20));
        Assert.Empty(r.Typical);
        Assert.Null(r.Verdict);
        Assert.Equal(new UsualMissing("prepatch", 0), r.UsualMissing);
    }

    [Fact]
    public void UnderThreeSincePatchSaysHowManyYouHaveAndNoEarlierRelevelSaysNew()
    {
        var two = Race(Others(2, 1, 10), Rel(1, 10, day: 20));
        Assert.Null(two.Verdict);
        Assert.Empty(two.Typical);
        Assert.Equal(new UsualMissing("few", 2), two.UsualMissing);
        Assert.Equal(new UsualMissing("new", 0), Race([], Rel(1, 10, day: 20)).UsualMissing);
        Assert.Null(Race(Others(3, 1, 10), Rel(1, 10, day: 20)).UsualMissing);
    }

    [Fact]
    public void SoloAndGroupedRaceApart()
    {
        var solo = Others(3, 1, 10, hpl: 0.1);
        var grouped = Others(3, 1, 10, hpl: 0.05, firstDay: 5).Select(Grouped).ToList();
        var r = Race([.. solo, .. grouped], Rel(1, 10, day: 20));
        Assert.Equal(3, r.Usual[0].Count);
        Assert.Equal(0.1 * 60, r.Usual[0].Minutes!.Value, 3);
        var g = Race(solo.Concat(grouped.Take(2)), Grouped(Rel(1, 10, day: 20)));
        Assert.Null(g.Usual[0].Minutes);
        Assert.Equal([new UsualBreak(1, 10, "under 3 of your relevels played them grouped")], g.Breaks);
    }

    [Fact]
    public void D0D1AndD2AreOneKindD3AndD4AreAloneAndD3BorrowsD4OnlyWithTheSwitch()
    {
        var fast = new[] { Rel(1, 10, 0, day: 1), Rel(1, 10, 1, day: 2), Rel(1, 10, 2, day: 3) };
        Assert.Equal(("D0–D2", 3), (Race(fast, Rel(1, 10, 1, day: 20)).Usual[0].Kind, Race(fast, Rel(1, 10, 1, day: 20)).Usual[0].Count));
        var d4 = Others(3, 1, 10, 4);
        var d3 = Rel(1, 10, 3, day: 20);
        Assert.False(LevelRaces.D3BorrowsD4);
        var alone = Race(fast.Concat(d4), d3);
        Assert.Null(alone.Usual[0].Minutes);
        Assert.Equal([new UsualBreak(1, 10, "none of your relevels played D3 there")], alone.Breaks);
        var borrowed = Race(fast.Concat(d4), d3, borrow: true);
        Assert.Equal("D4", borrowed.Usual[0].Borrowed);
        Assert.Equal(0.1 * 60, borrowed.Usual[0].Minutes!.Value, 3);
        Assert.Empty(borrowed.Breaks);
        // with 3 D3 relevels it stands alone even with the switch on
        Assert.Null(Race(Others(3, 1, 10, 3).Concat(d4), d3, borrow: true).Usual[0].Borrowed);
    }

    [Fact]
    public void ABreakKeepsTheDistanceAndTheVerdictSaysWhichLevelsItLeftOut()
    {
        // D4 1-12, D3 12-25 (nobody played it), D0 25-40, at 0.2 h a level against a usual of 0.1
        var others = Others(3, 1, 50, 4, 0.1);
        var fast = Others(3, 1, 50, 0, 0.1, 5);
        var raced = Rel(1, 40, hpl: 0.2, day: 20, ways: [(1, 12, 4), (12, 25, 3), (25, 40, 0)]);
        var r = Race(others.Concat(fast), raced);
        Assert.Equal([new UsualBreak(12, 25, "none of your relevels played D3 there")], r.Breaks);
        Assert.Equal(new[] { new LevelSpan(12, 25) }, r.Verdict!.NotCounted);
        Assert.Equal(40, r.Verdict.AtLevel);
        // 11 + 15 counted levels, each 0.1 h behind: 26 x 6 minutes
        Assert.Equal(-26 * 6.0, r.Verdict.AheadMinutes, 3);
        Assert.Equal("behind", r.Verdict.Way);
        // the usual line starts again at the same distance: across the break it moves as the relevel does
        double gap(int level) => r.You.First(p => p.Level == level).Hours - r.Typical.First(p => p.Level == level).Hours;
        Assert.Equal(gap(12), gap(25), 6);
        Assert.Equal(gap(12) + 15 * 0.1, gap(40), 6);
        Assert.Equal(40, r.TypicalTo);
    }

    [Fact]
    public void ALastStretchWithNoUsualIsNotCountedAndTheVerdictStopsBeforeIt()
    {
        var raced = Rel(1, 41, hpl: 0.1, day: 20, ways: [(1, 25, 4), (25, 41, 0)]);
        var r = Race(Others(3, 1, 50, 4), raced);
        Assert.Equal(("even", 25), (r.Verdict!.Way, r.Verdict.AtLevel));
        Assert.Equal(0, r.Verdict.AheadMinutes, 6);
        Assert.Equal(new[] { new LevelSpan(25, 41) }, r.Verdict.NotCounted);
        Assert.Equal([new UsualBreak(25, 41, "under 3 of your relevels played D0–D2 there")], r.Breaks);
        Assert.Equal(25, r.TypicalTo);
    }

    [Fact]
    public void AllD3WithNoD3RelevelsHasNoLineNoVerdictAndOneBreakOverAllOfIt()
    {
        var r = Race(Others(4, 1, 30, 4), Rel(1, 30, 3, day: 20));
        Assert.Empty(r.Typical);
        Assert.Null(r.Verdict);
        Assert.Equal([new UsualBreak(1, 30, "none of your relevels played D3 there")], r.Breaks);
        Assert.Equal("kind", r.UsualMissing!.Kind);
    }

    [Fact]
    public void TheVerdictIsTheOneNumberHomeAndTheRaceSay()
    {
        var raced = Rel(1, 20, hpl: 0.08, day: 20);
        var r = Race(Others(3, 1, 20, 4, 0.1), raced);
        Assert.Equal((r.Typical[^1].Hours - r.You[^1].Hours) * 60, r.Verdict!.AheadMinutes, 3);
        Assert.Equal(Rates.Way(r.Verdict.AheadMinutes), r.Verdict.Way);
        Assert.Equal("ahead", r.Verdict.Way);
    }

    /// <summary>History's "Against your usual then" and the card's sentence read <see cref="LevelRace.UsualWay"/>: it is the verdict's word and minutes, and null with no verdict.</summary>
    [Fact]
    public void UsualWayAndAheadMinutesAreTheVerdictsOwn()
    {
        var r = Race(Others(3, 1, 20, 4, 0.1), Rel(1, 20, hpl: 0.15, day: 20));
        Assert.Equal(r.Verdict!.Way, r.UsualWay);
        Assert.Equal(r.Verdict.AheadMinutes, r.UsualAheadMinutes!.Value, 6);
        Assert.Equal("behind", r.UsualWay);
        var none = Race(Others(2, 1, 20, 4, 0.1), Rel(1, 20, hpl: 0.15, day: 20));
        Assert.Null(none.UsualWay);
        Assert.Null(none.UsualAheadMinutes);
    }

    /// <summary>A relevel from before the patch is raced by the relevels before it (inside its own era), so History keeps what it said then; one after the patch never counts it.</summary>
    [Fact]
    public void ARelevelFromBeforeThePatchIsRacedInsideItsOwnEra()
    {
        var olds = Enumerable.Range(0, 3).Select(i => Rel(1, 10, hpl: 0.1, day: -60 + i)).ToList();
        var old = Race(olds, Rel(1, 10, hpl: 0.2, day: -40));
        Assert.Equal("behind", old.UsualWay);
        Assert.Null(old.UsualMissing);
        var now = Race(olds, Rel(1, 10, hpl: 0.2, day: 20));
        Assert.Null(now.UsualWay);
        Assert.Equal("prepatch", now.UsualMissing!.Kind);
    }

    [Fact]
    public void KillSpeedStretchesJoinNeighboursOfTheSameSignAndIgnoreUnderTenPercent()
    {
        // D4 1-25 then D0 to 41; the usual kills 2 a minute everywhere. 20-25 kills 13% slower, 25-41 14% faster, 1-20 the same.
        var rate = (JourneyLeg l) => l.LevelFrom switch { 20 => 1.74, 25 => 2.28, _ => 2.0 };
        var raced = Killing(Rel(1, 41, hpl: 0.1, day: 20, ways: [(1, 20, 4), (20, 25, 4), (25, 41, 0)]), rate);
        var others = Others(3, 1, 50, 4).Concat(Others(3, 1, 50, 0, firstDay: 5)).Select(r => Killing(r, _ => 2.0));
        var r = Race(others, raced);
        Assert.Equal([new KillStretch(20, 25, 4, -13), new KillStretch(25, 41, 0, 14)], r.Reasons!.KillSpeed);
    }

    [Fact]
    public void OnlyTheTwoBiggestKillSpeedStretchesShow()
    {
        var rate = (JourneyLeg l) => l.LevelFrom switch { 1 => 1.5, 10 => 2.0, 20 => 2.6, 30 => 2.0, _ => 1.2 };
        var raced = Killing(Rel(1, 50, hpl: 0.1, day: 20, ways: [(1, 10, 4), (10, 20, 4), (20, 30, 4), (30, 40, 4), (40, 50, 4)]), rate);
        var r = Race(Others(3, 1, 50, 4).Select(o => Killing(o, _ => 2.0)), raced);
        Assert.Equal([new KillStretch(20, 30, 4, 30), new KillStretch(40, 50, 4, -40)], r.Reasons!.KillSpeed);
    }

    [Fact]
    public void TheDifficultyFactSetsAD4StretchBesideTheFastRelevelsAndAD3AddsD4()
    {
        var fast = Others(3, 1, 50, 0, 1.6 / 24, 5);
        var d4 = Others(3, 1, 50, 4, 0.1);
        var r = Race(fast.Concat(d4), Rel(1, 25, 4, 0.1, day: 20));
        var f = Assert.Single(r.Reasons!.Difficulty);
        Assert.Equal((1, 25, 4), (f.From, f.To, f.Difficulty));
        Assert.Equal(2.4, f.Hours, 6);
        Assert.Equal(1.6, f.FastHours!.Value, 6);
        Assert.Null(f.D4Hours);
        var d3 = Race(fast.Concat(d4), Rel(1, 25, 3, 0.1, day: 20)).Reasons!.Difficulty.Single();
        Assert.Equal(2.4, d3.D4Hours!.Value, 6);
        // under 10% more than the fast relevels: no fact; and a fast stretch never has one
        Assert.Empty(Race(fast.Concat(d4), Rel(1, 25, 4, 1.7 / 24, day: 20)).Reasons!.Difficulty);
        Assert.Empty(Race(fast.Concat(d4), Rel(1, 25, 0, 0.1, day: 20)).Reasons!.Difficulty);
        // fewer than 3 fast relevels there: nothing to set it beside
        Assert.Empty(Race(Others(2, 1, 50, 0, 1.6 / 24, 5).Concat(d4), Rel(1, 25, 4, 0.1, day: 20)).Reasons!.Difficulty);
    }

    private static TrioRelevel Open(int from, int to, int diff, double hpl, int day, params (int From, int To, int Diff)[] ways) =>
        LevelRaceTests.Rel($"T{day}/X/Y", from, to, diff, hpl, 0, false, day, ways);

    [Fact]
    public void TheChartIsDrawnInPiecesWithKindMarksAndFaintOnToTheCap()
    {
        // D4 1-25 then D0 to 41, still going: the line is one piece to 41 and a faint one on to the cap at D0, each kind marked where it starts
        var others = Others(3, 1, 50, 4, 0.1).Concat(Others(3, 1, 50, 0, 0.05, 5));
        var r = Race(others, Open(1, 41, 4, 0.1, 20, (1, 25, 4), (25, 41, 0)));
        Assert.Equal([new UsualPiece(1, 41, false), new UsualPiece(41, 50, true)], r.UsualPieces);
        Assert.Equal([new UsualKindMark(1, 0, "D4"), new UsualKindMark(25, 2.4, "D0–D2")], r.KindMarks);
        // a break leaves its levels out of the pieces and the kind is marked again where the line restarts
        var broke = Race(others, Open(1, 41, 4, 0.1, 20, (1, 12, 4), (12, 25, 3), (25, 41, 0)));
        Assert.Equal([new UsualPiece(1, 12, false), new UsualPiece(25, 41, false), new UsualPiece(41, 50, true)], broke.UsualPieces);
        Assert.Equal(["D4", "D0–D2"], broke.KindMarks.Select(m => m.Text));
        Assert.Equal([1, 25], broke.KindMarks.Select(m => m.Level));
        // the same kind before and after a break is marked both times (no D3 relevels, so the break between)
        var again = Race(others, Open(1, 41, 4, 0.1, 20, (1, 12, 4), (12, 25, 3), (25, 41, 4)));
        Assert.Equal(["D4", "D4"], again.KindMarks.Select(m => m.Text));
        Assert.Equal([1, 25], again.KindMarks.Select(m => m.Level));
        // D3 on D4's relevels (the switch on) is marked as such
        var borrowed = Race(Others(3, 1, 10, 4), Open(1, 10, 3, 0.1, 20), borrow: true);
        Assert.Equal("D3: your D4 relevels", Assert.Single(borrowed.KindMarks).Text);
    }

    [Fact]
    public void TheFaintLineStopsAtTheFirstLevelAheadWithNoUsualEvenWhenLaterOnesHaveOne()
    {
        // D4 relevels cover 1-30 and 35-50, nobody 30-35: the faint line goes on to 30 and no further
        var others = Others(3, 1, 30, 4, 0.1).Concat(Others(3, 35, 50, 4, 0.1, 5));
        var r = Race(others, Open(1, 10, 4, 0.1, 20));
        Assert.NotNull(r.Usual.Single(u => u.Level == 36).Minutes);
        Assert.Equal(30, r.TypicalTo);
        Assert.Equal([new UsualPiece(1, 10, false), new UsualPiece(10, 30, true)], r.UsualPieces);
        Assert.Empty(r.Breaks);
    }

    [Fact]
    public void OnlyTheBreaksThePageShouldDrawAreSentAndAllOfThemForKind()
    {
        Assert.Empty(Race(Others(2, 1, 50, 4, 0.1, 1), Rel(1, 10, 3, day: 20)).ChartBreaks);   // few: the sentence under the chart says why
        Assert.Empty(Race([], Rel(1, 10, 3, day: 20)).ChartBreaks);   // new
        Assert.Empty(Race(Enumerable.Range(0, 4).Select(i => Rel(1, 50, day: -30 + i)), Rel(1, 10, 3, day: 20)).ChartBreaks);   // before the patch
        var kind = Race(Others(4, 1, 50, 4), Rel(1, 10, 3, day: 20));
        Assert.Equal("kind", kind.UsualMissing!.Kind);
        Assert.Equal(kind.Breaks, kind.ChartBreaks);
        Assert.NotEmpty(kind.ChartBreaks);
        var broke = Race(Others(3, 1, 50, 4).Concat(Others(3, 1, 50, 0, 0.1, 5)), Rel(1, 40, hpl: 0.2, day: 20, ways: [(1, 12, 4), (12, 25, 3), (25, 40, 0)]));
        Assert.Equal(broke.Breaks, broke.ChartBreaks);
    }

    [Fact]
    public void TheUsualTotalIsTheVerdictsHoursOnlyWhenNoLevelPlayedWasLeftOut()
    {
        var clean = Race(Others(3, 1, 50, 4), Rel(1, 20, day: 20));
        Assert.Equal(clean.Verdict!.UsualHours, clean.UsualTotal);
        var broke = Race(Others(3, 1, 50, 4), Rel(1, 20, hpl: 0.1, day: 20, ways: [(1, 12, 4), (12, 20, 3)]));
        Assert.NotEmpty(broke.Verdict!.NotCounted);
        Assert.Null(broke.UsualTotal);
        Assert.Null(Race([], Rel(1, 10, day: 20)).UsualTotal);
    }

    [Fact]
    public void AllD3WithNoFastRelevelsGivesTheD4HoursAlone()
    {
        var f = Assert.Single(Race(Others(4, 1, 50, 4, 0.1), Rel(1, 30, 3, 0.12, day: 20)).Reasons!.Difficulty);
        Assert.Equal((1, 30, 3), (f.From, f.To, f.Difficulty));
        Assert.Equal(29 * 0.12, f.Hours, 6);
        Assert.Null(f.FastHours);
        Assert.Equal(29 * 0.1, f.D4Hours!.Value, 6);
        // with neither fast nor D4 relevels there is nothing to set it beside
        Assert.Empty(Race(Others(4, 1, 50, 3, 0.1), Rel(1, 30, 3, 0.12, day: 20)).Reasons!.Difficulty);
    }

    [Fact]
    public void BetweenReadsTheSameWindowAndPatch()
    {
        var slow = Others(11, 1, 50, 4, 0.9);
        var recent = Others(10, 1, 50, 4, 0.1, 12);
        var b = LevelRaces.Between([.. slow, .. recent], 50, _ => 1.0, _ => 4);
        Assert.Equal(49 * 0.1, b.Hours!.Value, 3);   // the last 10, not the middle of all 21
        // the route plays solo: grouped relevels, the newest of all, never make it
        var grouped = Others(10, 1, 50, 4, 0.5, 40).Select(Grouped);
        Assert.Equal(49 * 0.1, LevelRaces.Between([.. slow, .. recent, .. grouped], 50, _ => 1.0, _ => 4).Hours!.Value, 3);
        var old = Enumerable.Range(0, 3).Select(i => Rel(1, 50, hpl: 0.1, day: -30 + i)).ToList();
        Assert.Null(LevelRaces.Between(old, 50, _ => 1.0, _ => 4).Hours);   // before the patch never counts
    }

    [Fact]
    public void ALegIsGroupedWhenHalfOrMoreOfItsKillsGavePartyExperience()
    {
        var (e, v) = Play(Capped("WAR/DRU/CLR").Concat(Reincarnate(D(11, 19, 9), "Human", "Bard", "Shaman", "Rogue")).Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Human", 1, 25)));
        var solo = TrioRelevels.Of(PlayFacts.From(v, e.State), e.State, new TrackerOptions());
        Assert.All(solo.SelectMany(r => r.Legs), l => Assert.False(l.Grouped));
        var party = v.ToDictionary(x => x.Id, x => (Math.Max(x.Kills, 1), Math.Max(x.Kills, 1)));
        var grouped = TrioRelevels.Of(PlayFacts.From(v, e.State, party: party), e.State, new TrackerOptions());
        Assert.NotEmpty(grouped.SelectMany(r => r.Legs));
        Assert.All(grouped.SelectMany(r => r.Legs), l => Assert.True(l.Grouped));
    }
}
