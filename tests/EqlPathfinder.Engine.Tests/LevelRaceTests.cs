using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using Xunit;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// The race and typical by levels (docs/specs/relevel-race-by-levels.md): every relevel counts for the levels it covered, at the difficulty
/// this one played them, re-figured to this one's XP; the best is one real relevel; typical needs 3 relevels at a level.
/// Relevels are built as the model gives them (<see cref="TrioRelevel"/> with its curve and legs), one pure function under test.
/// </summary>
public class LevelRaceTests
{
    private static readonly DateTime T0 = new(2026, 12, 1, 12, 0, 0);

    /// <summary>A relevel that played <paramref name="from"/> to <paramref name="to"/> at one difficulty (or the <paramref name="ways"/>), <paramref name="hoursPerLevel"/> hours a level.</summary>
    internal static TrioRelevel Rel(string trio, int from, int to, int diff = 4, double hoursPerLevel = 0.1, int rank = 0, bool done = true, int day = 0, params (int From, int To, int Diff)[] ways)
    {
        var legs = (ways.Length > 0 ? ways : [(from, to, diff)]).Select(w => new JourneyLeg("The Crawl", w.Diff, w.From, w.To, 1, (w.To - w.From) * hoursPerLevel * 60, w.To - w.From, 0)).ToList();
        var curve = new List<CurvePoint>();
        for (int l = from; l <= to; l++) curve.Add(new CurvePoint(Math.Round((l - from) * hoursPerLevel, 6), l));
        return new TrioRelevel(trio, trio, "Human", T0.AddDays(day), T0.AddDays(day).AddHours(5), from, to, done, done ? RelevelEnd.Cap : RelevelEnd.Open)
        { Legs = legs, Curve = curve, Rank = rank, ActiveHours = (to - from) * hoursPerLevel, Cap = 50 };
    }

    internal static LevelRace Race(IReadOnlyList<TrioRelevel> all, int index, int cap = 50) => LevelRaces.Of(all, index, cap)!;

    [Fact]
    public void ATenToFiftyIsRacedFromTenAtZeroHoursAndItsBestIsCutFromAOneToFifty()
    {
        var raced = Rel("WAR/DRU/BRD", 10, 50, hoursPerLevel: 0.15, day: 9);
        var fast = Rel("MNK/SHM/MAG", 1, 50, hoursPerLevel: 0.1, day: 1);
        var all = new[] { Rel("ENC/DRU/MNK", 1, 50, hoursPerLevel: 0.2, day: 2), fast, Rel("RNG/CLR/BST", 1, 50, hoursPerLevel: 0.12, day: 3), raced };
        var r = Race(all, 3);
        Assert.Equal(10, r.From);
        Assert.Equal(new CurvePoint(0, 10), r.You[0]);
        Assert.Equal(new CurvePoint(0, 10), r.Typical[0]);
        Assert.Equal("MNK/SHM/MAG", r.Best!.Trio);
        Assert.Equal(new CurvePoint(0, 10), r.Best.Curve[0]);
        Assert.Equal(4.0, r.BestHours!.Value, 3);   // 40 levels at 0.1 h
        Assert.Equal(6.0, r.Hours, 3);
        Assert.Equal(4.8, r.TypicalHours!.Value, 3);   // the middle of 8.0, 4.0 and 4.8 hours for 10 to 50
    }

    [Fact]
    public void AShortRelevelIsRacedOneToTenAgainstTheShortRelevelsThatCoveredIt()
    {
        var all = Enumerable.Range(0, 5).Select(i => Rel($"A{i}/B/C", 1, 10, hoursPerLevel: 0.05 + 0.01 * i, day: i)).Append(Rel("WAR/CLR/ROG", 1, 10, hoursPerLevel: 0.08, day: 9)).ToList();
        var r = Race(all, 5);
        Assert.Equal(1, r.From);
        Assert.Equal(10, r.To);
        Assert.Equal(5, r.Others);
        Assert.Equal(5, r.TypicalFrom);
        Assert.Equal(10, r.TypicalTo);
        Assert.Empty(r.Rows);   // one range, one difficulty: no table
        Assert.Equal(0.63, r.TypicalHours!.Value, 3);   // the middle one's 9 levels at 0.07 h
        Assert.Equal(0.45, r.BestHours!.Value, 3);
    }

    [Fact]
    public void TypicalStopsAtTheLastLevelThatThreeRelevelsPlayedAndTheBestRunsOn()
    {
        var raced = Rel("WAR/DRU/BRD", 1, 50, hoursPerLevel: 0.1, day: 9, ways: [(1, 44, 4), (44, 50, 2)]);
        var all = new[]
        {
            Rel("A/B/C", 1, 50, day: 1, hoursPerLevel: 0.12, ways: [(1, 44, 4), (44, 50, 2)]),   // the best: it played every level the same way, to the cap
            Rel("D/E/F", 1, 44, day: 2), Rel("G/H/I", 1, 44, day: 3), Rel("J/K/L", 1, 44, day: 4), raced,
        };
        var r = Race(all, 4);
        Assert.Equal(44, r.TypicalTo);
        Assert.Equal(44, r.Typical[^1].Level);
        Assert.Null(r.TypicalHours);   // it doesn't reach the end: the sub-line drops "typical"
        Assert.Equal("A/B/C", r.Best!.Trio);
        Assert.Equal(50, r.Best.Curve[^1].Level);
    }

    [Fact]
    public void WithNoOtherRelevelOverTheLevelsThereIsNoTypicalAndNoBest()
    {
        var all = new[] { Rel("WAR/CLR/ROG", 1, 10), Rel("A/B/C", 20, 50, day: 1) };
        var r = Race(all, 0);
        Assert.Equal(0, r.Others);
        Assert.Empty(r.Typical);
        Assert.Null(r.Best);
        Assert.Null(r.TypicalHours);
        Assert.Null(r.TypicalFrom);
    }

    [Fact]
    public void AShortRelevelNamesTheClassesThatClimbedAndAWholeTrioNamesNone()
    {
        var short1 = Rel("WAR/CLR/ROG", 1, 10) with { Climbers = [new ClimberSpan("WAR", false, 1, 10)] };
        var whole = Rel("WAR/DRU/BRD", 10, 50, day: 1) with { Climbers = new[] { "WAR", "DRU", "BRD" }.Select(c => new ClimberSpan(c, false, 10, 50)).ToList() };
        Assert.Equal("WAR", Race(new[] { short1, whole }, 0).Climbers);
        Assert.Null(Race(new[] { short1, whole }, 1).Climbers);
    }

    [Fact]
    public void TheRelevelBeingRacedNeverCountsTowardItsOwnTypical()
    {
        var all = new[] { Rel("WAR/CLR/ROG", 1, 10, day: 5), Rel("A/B/C", 1, 10), Rel("D/E/F", 1, 10, day: 2) };
        Assert.Equal(2, Race(all, 0).Others);
        Assert.Empty(Race(all, 0).Typical);   // two others are under 3
    }

    [Fact]
    public void ADifferentDifficultyDoesNotCountButD0ToD2CountAsOne()
    {
        var raced = Rel("WAR/DRU/BRD", 1, 10, diff: 1, day: 9);
        var all = new[] { Rel("A/B/C", 1, 10, diff: 0), Rel("D/E/F", 1, 10, diff: 2, day: 1), Rel("G/H/I", 1, 10, diff: 1, day: 2), Rel("J/K/L", 1, 10, diff: 4, day: 3), raced };
        Assert.Equal(3, Race(all, 4).TypicalFrom);
        var withD3 = new[] { Rel("A/B/C", 1, 10, diff: 3), Rel("D/E/F", 1, 10, diff: 2, day: 1), Rel("G/H/I", 1, 10, diff: 1, day: 2), raced };
        Assert.Empty(Race(withD3, 3).Typical);   // only two played it at D0 to D2
    }

    [Fact]
    public void EachLevelOfAnotherRelevelIsRefiguredToTheXpOfTheOneBeingRaced()
    {
        var raced = Rel("WAR/DRU/BRD", 1, 10, hoursPerLevel: 0.1, rank: 5, day: 9);
        var others = Enumerable.Range(0, 3).Select(i => Rel($"A{i}/B/C", 1, 10, hoursPerLevel: 0.1, rank: 0, day: i)).ToList();
        var r = Race(others.Append(raced).ToList(), 3);
        double f = raced.XpAt(1) / others[0].XpAt(1);
        Assert.True(f > 1.4);
        Assert.Equal(0.9 * f, r.TypicalHours!.Value, 3);
        Assert.True(r.Refigured);
    }

    [Fact]
    public void AnotherRelevelStillGoingCountsForTheLevelsItHasFinished()
    {
        var raced = Rel("WAR/CLR/ROG", 1, 20, day: 9);
        var all = new[] { Rel("A/B/C", 1, 12, done: false), Rel("D/E/F", 1, 12, day: 1), Rel("G/H/I", 1, 20, day: 2), raced };
        var r = Race(all, 3);
        Assert.Equal(12, r.TypicalTo);   // 3 relevels played 1 to 12; only one went on
    }

    [Fact]
    public void TheBestIsOneRealRelevelThatPlayedEveryLevelTheSameWayNeverPiecedTogether()
    {
        var raced = Rel("WAR/DRU/BRD", 1, 50, day: 9, ways: [(1, 36, 4), (36, 50, 2)]);
        var all = new[]
        {
            Rel("FAST/D4/ALL", 1, 50, hoursPerLevel: 0.05, day: 1),   // quickest, but D4 all the way: not the same way
            Rel("SAME/WAY/OK", 1, 50, hoursPerLevel: 0.12, day: 2, ways: [(1, 36, 4), (36, 50, 2)]),
            Rel("SLOW/WAY/OK", 1, 50, hoursPerLevel: 0.2, day: 3, ways: [(1, 36, 4), (36, 50, 2)]), raced,
        };
        Assert.Equal("SAME/WAY/OK", Race(all, 3).Best!.Trio);
    }

    [Fact]
    public void ARelevelStillGoingIsRacedFromItsFirstLevelAndTheBestIsCutWhereItIsNow()
    {
        var raced = Rel("SHD/SHM/BRD", 25, 38, done: false, hoursPerLevel: 0.15, day: 9);
        var best = Rel("MNK/SHM/MAG", 1, 50, hoursPerLevel: 0.1, day: 1);
        var all = new[] { best, Rel("A/B/C", 1, 50, hoursPerLevel: 0.2, day: 2), Rel("D/E/F", 20, 50, hoursPerLevel: 0.12, day: 3), raced };
        var r = Race(all, 3);
        Assert.False(r.Done);
        Assert.Equal(25, r.From);
        Assert.Equal(38, r.Level);
        Assert.Equal(1.3, r.Best!.HoursAtNow!.Value, 3);   // 13 levels at 0.1 h, timed from its own 25
        Assert.Equal(25, r.Best.From);
        Assert.Equal(50, r.Best.To);
        Assert.Equal(50, r.Best.Curve[^1].Level);   // its line goes on past now
    }

    [Fact]
    public void TheTableHasARowForEachSplitAndEachChangeOfDifficultyWithATotalAndTheThinnestCount()
    {
        var raced = Rel("WAR/DRU/BRD", 10, 50, day: 9, ways: [(10, 36, 4), (36, 50, 2)]);
        var others = Enumerable.Range(0, 4).Select(i => Rel($"A{i}/B/C", 1, 50, day: i, hoursPerLevel: 0.1 + 0.01 * i, ways: [(1, 36, 4), (36, 50, 2)])).ToList();
        var r = Race(others.Append(raced).ToList(), 4);
        Assert.Equal([(10, 20, "D4"), (20, 30, "D4"), (30, 36, "D4"), (36, 40, "D2"), (40, 46, "D2"), (46, 50, "D2")], r.Rows.Select(x => (x.From, x.To, x.Way)));
        Assert.All(r.Rows, x => Assert.Equal(4, x.TypicalFrom));
        Assert.Equal(r.Hours, r.Rows.Sum(x => x.You!.Value), 3);
        Assert.Equal(r.TypicalHours!.Value, r.Rows.Sum(x => x.Typical!.Value), 3);
    }

    [Fact]
    public void BetweenRelevelsTypicalAddsEveryLevelOneToTheCapTheWayTheRouteGoesWithTheCountOfRelevels()
    {
        var all = Enumerable.Range(0, 3).Select(i => Rel($"A{i}/B/C", 1, 50, hoursPerLevel: 0.1 + 0.02 * i, day: i)).Append(Rel("SHORT/ONE/X", 1, 10, hoursPerLevel: 0.12, day: 5)).ToList();
        var b = LevelRaces.Between(all, 50, _ => 1.0, _ => 4);
        Assert.Equal(4, b.Relevels);
        Assert.Equal(49 * 0.12, b.Hours!.Value, 3);
        Assert.Null(b.ThinFrom);
        var thin = LevelRaces.Between(all.Take(2).ToList(), 50, _ => 1.0, _ => 4);
        Assert.Null(thin.Hours);
        Assert.Equal(1, thin.ThinFrom);
    }

    [Fact]
    public void ARelevelStillGoingTotalsTypicalOnlyUpToTheLevelItIsAtWhileTheTypicalLineRunsOnToTheCap()
    {
        var raced = Rel("SHD/SHM/BRD", 25, 38, done: false, hoursPerLevel: 0.15, day: 9);
        var all = Enumerable.Range(0, 3).Select(i => Rel($"A{i}/B/C", 1, 50, hoursPerLevel: 0.1, day: i)).Append(raced).ToList();
        var r = Race(all, 3);
        Assert.Equal(38, r.End);
        Assert.Equal(50, r.Typical[^1].Level);   // the line goes on "if you go on this way"
        Assert.Equal(1.3, r.TypicalHours!.Value, 3);   // 25 to 38 at 0.1 h, the same span as Hours
        Assert.Equal(13 * 0.15, r.Hours, 3);
        Assert.Equal(r.TypicalHours!.Value, r.Rows.Count == 0 ? r.TypicalHours!.Value : r.Rows.Sum(x => x.Typical!.Value), 3);
        // a relevel that is done ends where it stopped
        Assert.Equal(50, Race([.. all.Take(3), Rel("WAR/DRU/BRD", 10, 50, day: 9)], 3).End);
    }

    private static Journey JourneyFrom(string trio, int levelFrom, bool done = false) =>
        new(trio, ClassNames.TrioKey(trio), "Human", T0, T0, T0.AddHours(5), levelFrom, 38, done, 3, 4, 3, 500, 0, 100, 5, 0, [], null, null, null, [new CurvePoint(0, levelFrom), new CurvePoint(3, 38)]);

    [Fact]
    public void HomeRacesTheOpenRelevelOnlyWhenTheJourneyStartedAtTheSameLevelElseHomeStaysAsItWas()
    {
        var all = new[] { Rel("A/B/C", 1, 50), Rel("D/E/F", 1, 50, day: 1), Rel("G/H/I", 1, 50, day: 2), Rel("SHD/SHM/BRD", 25, 38, done: false, day: 9) };
        var race = Race(all, 3);
        Assert.Same(race, LevelRaces.HomeRace(race, JourneyFrom("SHD/SHM/BRD", 25)));
        // a trio that went 1 to 25, swapped, and came back at 25: the journey runs from 1, the relevel from 25
        Assert.Null(LevelRaces.HomeRace(race, JourneyFrom("SHD/SHM/BRD", 1)));
        Assert.Null(LevelRaces.HomeRace(race, JourneyFrom("MNK/SHM/MAG", 25)));
        Assert.Null(LevelRaces.HomeRace(race, null));
        Assert.Null(LevelRaces.HomeRace(null, JourneyFrom("SHD/SHM/BRD", 25)));
        Assert.Null(LevelRaces.HomeRace(Race([.. all.Take(3), Rel("SHD/SHM/BRD", 25, 38, day: 9)], 3), JourneyFrom("SHD/SHM/BRD", 25)));   // done: nothing is open
    }

    [Fact]
    public void BetweenRelevelsTheBestIsOneRealRelevelThatPlayedOneToTheCapTheWayTheRouteGoesAtTheNextRunsXp()
    {
        var all = new[]
        {
            Rel("FAST/D2/ALL", 1, 50, hoursPerLevel: 0.05, diff: 2, day: 1),   // quickest, but not the way the route plays it
            Rel("MID/D4/ALL", 1, 50, hoursPerLevel: 0.1, day: 2), Rel("SLOW/D4/ALL", 1, 50, hoursPerLevel: 0.2, day: 3),
            Rel("SHORT/ONE/X", 1, 10, hoursPerLevel: 0.01, day: 4),   // never reached the cap
        };
        var b = LevelRaces.Between(all, 50, _ => 1.0, _ => 4);
        Assert.Equal("MID/D4/ALL", b.Best!.Trio);
        Assert.Equal(4.9, b.Best.Hours, 3);
        Assert.Equal(4.9, b.Best.HoursAsPlayed, 3);
        Assert.Null(LevelRaces.Between(all.Skip(3).ToList(), 50, _ => 1.0, _ => 4).Best);
        var rank = LevelRaces.Between([Rel("RANK/ONE/X", 1, 50, rank: 0)], 50, L => 2.0 * all[0].XpAt(L), _ => 4).Best!;
        Assert.True(rank.Hours > rank.HoursAsPlayed * 1.9);
        Assert.True(rank.Refigured);
        Assert.False(b.Best.Refigured);
    }

    /// <summary>Like <see cref="Rel"/>, but each level takes its own time (a real relevel's levels do): the curve adds them up, so hours never go back.</summary>
    private static TrioRelevel Wavy(string trio, int from, int to, double hoursPerLevel, int rank, int day, params (int From, int To, int Diff)[] ways)
    {
        var r = Rel(trio, from, to, hoursPerLevel: hoursPerLevel, rank: rank, day: day, ways: ways);
        var curve = new List<CurvePoint>();
        double h = 0;
        for (int l = from; l <= to; l++) { curve.Add(new CurvePoint(Math.Round(h, 6), l)); h += hoursPerLevel * (1 + 0.15 * Math.Sin(l * 1.7)); }
        return r with { Curve = curve };
    }

    private static List<LevelRace> ManyRaces()
    {
        string[] trios = ["MNK/SHM/MAG", "ENC/DRU/MNK", "RNG/CLR/BST", "SHD/WIZ/BRD", "PAL/NEC/ROG", "BER/CLR/WIZ", "MNK/DRU/BST", "WAR/SHM/ENC"];
        var wide = trios.Select((n, i) => Wavy(n, 1, 50, 0.1 + 0.012 * i, i % 3, i, (1, 36, 4), (36, 50, 2))).ToList();
        var from10 = Wavy("WAR/DRU/BRD", 10, 50, 0.15, 2, 20, (10, 36, 4), (36, 50, 2));
        var open = Wavy("SHD/SHM/BRD", 25, 38, 0.15, 2, 21, (25, 38, 4)) with { Ended = RelevelEnd.Open };
        return [Race(wide.Append(from10).ToList(), wide.Count), Race(wide.Append(open).ToList(), wide.Count)];
    }

    [Fact]
    public void EveryCurveTheRaceReturnsNeverGoesBackInTime()
    {
        foreach (var r in ManyRaces())
            foreach (var (name, curve) in new[] { ("you", r.You), ("typical", r.Typical), ("lo", r.Lo), ("hi", r.Hi), ("best", r.Best?.Curve ?? []) })
                for (int i = 1; i < curve.Count; i++)
                    Assert.True(curve[i].Hours >= curve[i - 1].Hours - 1e-9, $"{name} goes back at {curve[i].Level}: {curve[i - 1].Hours} then {curve[i].Hours}");
    }

    [Fact]
    public void EveryTotalOfTheTableIsTheSumOfItsRows()
    {
        foreach (var r in ManyRaces().Where(r => r.Rows.Count > 0))
        {
            Assert.Equal(r.Hours, r.Rows.Sum(x => x.You!.Value), 3);
            if (r.TypicalHours is { } t) Assert.Equal(t, r.Rows.Sum(x => x.Typical!.Value), 3);
            if (r.BestHours is { } b) Assert.Equal(b, r.Rows.Sum(x => x.Best!.Value), 3);
        }
    }

    [Fact]
    public void ARowWhereTypicalHasStoppedStillSaysHowManyRelevelsPlayedItAndTheBestSaysWhoClimbed()
    {
        var raced = Rel("WAR/DRU/BRD", 1, 50, day: 9, ways: [(1, 44, 4), (44, 50, 2)]);
        var all = new List<TrioRelevel> { raced };
        all.AddRange(Enumerable.Range(0, 3).Select(i => Rel($"A{i}/B/C", 1, 44, day: i)));
        all.AddRange(Enumerable.Range(3, 2).Select(i => Rel($"D{i}/E/F", 1, 50, day: i, hoursPerLevel: 0.1 + 0.01 * i, ways: [(1, 44, 4), (44, 50, 2)]) with { Climbers = [new ClimberSpan("E", false, 1, 50)] }));
        var r = Race(all, 0);
        Assert.Equal(44, r.TypicalTo);
        Assert.All(r.Rows.Where(x => x.From >= 44), x => Assert.Equal(2, x.TypicalFrom));
        Assert.All(r.Rows.Where(x => x.From >= 44), x => Assert.Null(x.Typical));
        Assert.Equal("E", r.Best!.Climbers);
    }
}
