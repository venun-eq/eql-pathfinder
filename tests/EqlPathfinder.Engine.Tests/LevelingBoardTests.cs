using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/plan-leveling-board.md, the engine: Pathfinder's order of trios, each row's hours from per-level pace, the dates, the price of a move, the
/// board's columns (Kunark's too) and what a hand edit does. Hand-made members, as RelevelWordsTests does.
/// </summary>
public class LevelingBoardTests
{
    private static readonly DateTime T0 = new(2026, 11, 20, 12, 0, 0);
    private static readonly DateTime T1 = new(2026, 11, 25, 12, 0, 0);
    private static readonly DateOnly Today = new(2026, 12, 1);

    private static MemberState Cls(string name, int level, string? trio = null, DateTime? last = null, DateTime? reinc = null) =>
        new(name, false, level, 1, true, reinc, trio, last);

    private static MemberState Race(string name, int level, string? trio = null) => new(name, true, level, 0, true, null, trio, null);

    /// <summary>A fresh reincarnation (High Elf, BER, PAL, ROG at 1) beside old DRU and BRD at 34 on BRD/DRU/WAR and WAR at 50.</summary>
    private static List<MemberState> Mixed() =>
    [
        Race("High Elf", 1),
        Cls("BER", 1, reinc: T1), Cls("PAL", 1, reinc: T1), Cls("ROG", 1, reinc: T1),
        Cls("DRU", 34, "BRD/DRU/WAR", T0), Cls("BRD", 34, "BRD/DRU/WAR", T0), Cls("WAR", 50, "BRD/DRU/WAR", T0),
    ];

    private static PaceAt Flat(double h) => (_, _) => new LevelPace(h, PaceSource.You);

    /// <summary>Hours per level that rise with the level, per XP (the penalty is the board's to add).</summary>
    private static double Rising(int level) => 0.1 + level * 0.01;

    private static readonly PaceAt RisingPace = (_, l) => new LevelPace(Rising(l), PaceSource.You);

    private static BoardData Board(List<MemberState> m, PaceAt? pace = null, int cap = 50, string? now = null, double? perDay = null,
        DateOnly? kunark = null, IReadOnlySet<string>? full = null, Func<string, int, double>? mult = null, double? toGo = null) =>
        LevelingBoard.Of(new BoardInput(cap, m, now, pace ?? Flat(0.2), Today, perDay, kunark, full, mult, toGo));

    [Fact]
    public void PathfindersOrderLevelsTheRaceBesideAFreshReincarnationsOwnClasses()
    {
        var b = Board(Mixed());
        Assert.Equal(["BER/PAL/ROG", "BRD/DRU/WAR"], b.Rows.Select(r => r.Trio));
        Assert.Equal(["BER", "HIE", "PAL", "ROG"], b.Rows[0].Stretches.Single().Who.Order());
        Assert.Equal((1, 50), (b.Rows[0].From, b.Rows[0].To));
        Assert.Equal(["BRD", "DRU"], b.Rows[1].Stretches.Single().Who.Order());
        Assert.Equal((34, 50), (b.Rows[1].From, b.Rows[1].To));
    }

    [Fact]
    public void ARowsHoursAddEachLevelsPaceWithThatLevelsPenaltyAndTheTotalAddsTheRows()
    {
        var b = Board(Mixed(), RisingPace);
        Assert.Equal(Enumerable.Range(1, 49).Sum(Rising), b.Rows[0].Hours!.Value, 6);
        Assert.Equal(Enumerable.Range(34, 16).Sum(Rising), b.Rows[1].Hours!.Value, 6);
        Assert.Equal(b.Rows.Sum(r => r.Hours!.Value), b.Hours!.Value, 6);
    }

    [Fact]
    public void TheBoardsColumnsAreByTenLevelsWithAtThe50AndKunarkAddsFiftyToFiftyFourAndAtFiftyFive()
    {
        var b = Board(Mixed());
        Assert.Equal(["1–9", "10–19", "20–29", "30–39", "40–49", "At 50"], b.Columns.Select(c => c.Label));
        var k = Board(Mixed(), cap: 55);
        Assert.Equal(["1–9", "10–19", "20–29", "30–39", "40–49", "50–54", "At 55"], k.Columns.Select(c => c.Label));
        // A class at 50 is below 55: it climbs in 50–54 and the cap column holds no chips.
        Assert.Contains(k.Columns.Single(c => c.Label == "50–54").Tiles, t => t.Code == "WAR" && t.Level == 50 && t.Number != null);
    }

    [Fact]
    public void TilesNameTheirTrioAndNumberAClassAtTheCapIsAChipAndAnEmptyColumnIsSlim()
    {
        var b = Board(Mixed(), now: "BRD/DRU/WAR");
        var ones = b.Columns[0].Tiles;
        Assert.Equal(["BER", "HIE", "PAL", "ROG"], ones.Select(t => t.Code).Order());
        Assert.All(ones, t => Assert.Equal(("BER/PAL/ROG", 1), (t.Trio, t.Number)));
        var dru = b.Columns[3].Tiles.Single(t => t.Code == "DRU");
        Assert.Equal(("BRD/DRU/WAR", 2, true), (dru.Trio, dru.Number, dru.Now));
        var chip = b.Columns[^1].Tiles.Single();
        Assert.Equal(("WAR", true, null), (chip.Code, chip.AtCap, chip.Trio));
        Assert.True(b.Columns[1].Slim);
        Assert.False(b.Columns[0].Slim);
        Assert.Equal((1, 6), (b.ClassesAtCap, b.ClassesBelow + b.ClassesAtCap));
    }

    [Fact]
    public void ANowTrioThatIsRowTwoDoesNotMoveNextAndNoTrioKnownSaysSo()
    {
        var b = Board(Mixed(), now: "BRD/DRU/WAR");
        Assert.Equal((2, true, false), (b.NowNumber, b.Rows[1].Now, b.Rows[0].Now));
        Assert.Equal(NextNote.RaceFirst, b.Note);   // the Next card is row 1's: the race climbs beside it
        Assert.Equal(NextNote.None, Board(Mixed().Skip(1).ToList(), now: "BRD/DRU/WAR").Note);
        Assert.Equal(NextNote.NowUnknown, Board(Mixed()).Note);
    }

    [Fact]
    public void AClassBelowTheCapWithNoTrioIsATileWithNoNumber()
    {
        var t = Board([Cls("MNK", 12)]).Columns[1].Tiles.Single();
        Assert.Equal((true, null), (t.NoTrio, t.Number));
    }

    [Fact]
    public void HoursComeFromTheTriosOwnPaceThenYoursThenPlayersWhoShareAndSaySo()
    {
        var table = new PaceTable(
            new Dictionary<string, double?[]> { ["BRD/DRU/WAR"] = Enumerable.Range(0, 56).Select(l => l is >= 34 and < 40 ? (double?)0.5 : null).ToArray() },
            You: Enumerable.Range(0, 56).Select(l => l is >= 1 and < 45 ? (double?)0.2 : null).ToArray(),
            YouRelevels: Enumerable.Range(0, 56).Select(l => l < 45 ? 5 : 1).ToArray(),
            Shared: Enumerable.Range(0, 56).Select(l => l >= 1 ? (double?)0.3 : null).ToArray());
        Assert.Equal(new LevelPace(0.5, PaceSource.Trio), table.At("BRD/DRU/WAR", 36));
        Assert.Equal(new LevelPace(0.2, PaceSource.You), table.At("BRD/DRU/WAR", 42));
        Assert.Equal(new LevelPace(0.3, PaceSource.Shared), table.At("BRD/DRU/WAR", 47));   // fewer than 3 of your relevels there
        var b = Board(Mixed(), table.At);
        Assert.Equal([PaceSource.Trio, PaceSource.You, PaceSource.Shared], b.Rows[1].Sources.Order());
        Assert.Equal([PaceSource.You, PaceSource.Shared], b.Rows[0].Sources.Order());
    }

    [Fact]
    public void WhereNoOneHasLeveledALevelTheHoursAreUnknownNotZero()
    {
        var b = Board(Mixed(), (_, l) => l < 50 ? new LevelPace(0.2, PaceSource.Shared) : null, cap: 55);
        Assert.All(b.Rows, r => Assert.Null(r.Hours));
        Assert.Null(b.Hours);
        Assert.Null(b.BackAt);
    }

    [Fact]
    public void DatesCountTheRowsAboveAtTheHoursADayAndAreBlankBeforeAWeekOfPlay()
    {
        var b = Board(Mixed(), perDay: 2);
        Assert.Equal(Today.AddDays((int)Math.Round(b.Rows[0].Hours!.Value / 2)), b.Rows[0].Date);
        Assert.Equal(Today.AddDays((int)Math.Round(b.Hours!.Value / 2)), b.Rows[1].Date);
        Assert.Equal(b.Rows[1].Date, b.BackAt);
        Assert.All(Board(Mixed()).Rows, r => Assert.Null(r.Date));
        Assert.Equal(true, Board(Mixed(), perDay: 20, kunark: new DateOnly(2026, 12, 8)).BeforeKunark);
        Assert.Equal(false, Board(Mixed(), perDay: 0.5, kunark: new DateOnly(2026, 12, 8)).BeforeKunark);
    }

    [Fact]
    public void TheNextCardsReasonIsTheRaceFirstOrFullBars()
    {
        Assert.Equal(NextNote.RaceFirst, Board(Mixed(), now: "BER/PAL/ROG").Note);
        var k = new List<MemberState> { Cls("WAR", 50, "BRD/DRU/WAR", T0), Cls("DRU", 50, "BRD/DRU/WAR", T0), Cls("BRD", 50, "BRD/DRU/WAR", T0) };
        var full = new HashSet<string> { "WAR" };
        Assert.Equal(NextNote.FullBars, Board(k, cap: 55, now: "BRD/DRU/WAR", full: full).Note);
        Assert.True(Board(k, cap: 55, now: "BRD/DRU/WAR", full: full).Columns[^2].Tiles.Single(t => t.Code == "WAR").FullBar);
    }

    [Fact]
    public void ATrioSwapLeavesEveryClassClimbingOnceAcrossTheRows()
    {
        // BER last earned on BER/PAL/ROG; PAL, ROG and DRU moved on to PAL/ROG/DRU. PAL and ROG are below 50, so they climb on the row they earn on first.
        var m = new List<MemberState>
        {
            Cls("BER", 10, "BER/PAL/ROG", T0), Cls("PAL", 30, "PAL/ROG/DRU", T1), Cls("ROG", 30, "PAL/ROG/DRU", T1), Cls("DRU", 40, "PAL/ROG/DRU", T1),
        };
        var b = Board(m, RisingPace);
        Assert.Equal(["BER/PAL/ROG", "PAL/ROG/DRU"], b.Rows.Select(r => r.Trio));
        Assert.Empty(b.Rows[0].Helpers);   // PAL and ROG are below the cap: they earn here, not help
        Assert.Equal(["BER", "PAL", "ROG"], b.Rows[0].Stretches[^1].Who);
        Assert.Equal((30, 50), (b.Rows[0].Stretches[^1].From, b.Rows[0].Stretches[^1].To));
        Assert.Equal(["DRU"], b.Rows[1].Stretches.Single().Who);
        Assert.Equal(["PAL", "ROG"], b.Rows[1].Helpers.Order());
        var perClass = b.Rows.SelectMany(r => r.Stretches).SelectMany(s => s.Who.Select(w => (w, Levels: s.To - s.From))).GroupBy(x => x.w).ToDictionary(g => g.Key, g => g.Sum(x => x.Levels));
        Assert.Equal((40, 20, 20, 10), (perClass["BER"], perClass["PAL"], perClass["ROG"], perClass["DRU"]));
        Assert.Equal(Enumerable.Range(10, 40).Sum(Rising) + Enumerable.Range(40, 10).Sum(Rising), b.Hours!.Value, 6);
    }

    [Fact]
    public void EachTriosXpPenaltyMultipliesItsLevelsPaceTwoTriosAtTwoPenalties()
    {
        var m = new List<MemberState>
        {
            Cls("BER", 10, "BER/PAL/ROG", T0), Cls("PAL", 10, "BER/PAL/ROG", T0), Cls("ROG", 10, "BER/PAL/ROG", T0),
            Cls("DRU", 10, "BRD/DRU/WAR", T0), Cls("BRD", 10, "BRD/DRU/WAR", T0), Cls("WAR", 10, "BRD/DRU/WAR", T0),
        };
        var b = Board(m, Flat(1), mult: (k, _) => k == "BER/PAL/ROG" ? 1.2 : 1.5);
        Assert.Equal(40 * 1.2, b.Rows.Single(r => r.Trio == "BER/PAL/ROG").Hours!.Value, 6);
        Assert.Equal(40 * 1.5, b.Rows.Single(r => r.Trio == "BRD/DRU/WAR").Hours!.Value, 6);
        // The penalty can differ by level too: the rank at that level's bar.
        var c = Board(m.Take(3).ToList(), Flat(1), mult: (_, l) => l < 30 ? 1.0 : 2.0);
        Assert.Equal(20 + 20 * 2, c.Rows.Single().Hours!.Value, 6);
        // Pathfinder puts the cheaper trio first; the penalty changes the order's total, not its first row's pace.
        Assert.Equal("BER/PAL/ROG", b.Rows[0].Trio);
    }

    [Fact]
    public void TheTrioOnNowsHoursAreHomesHoursToGo()
    {
        var b = Board(Mixed(), RisingPace, now: "BRD/DRU/WAR", toGo: 3.5);
        Assert.Equal(3.5, b.Rows.Single(r => r.Now).Hours!.Value);
        Assert.Equal(b.Rows.Sum(r => r.Hours!.Value), b.Hours!.Value, 6);
        Assert.Equal(Enumerable.Range(1, 49).Sum(Rising), b.Rows[0].Hours!.Value, 6);
    }

    [Fact]
    public void AStepWhoseBarIsFullCostsNothingForThoseMembers()
    {
        var k = new List<MemberState> { Cls("WAR", 50, "BRD/DRU/WAR", T0), Cls("DRU", 50, "BRD/DRU/WAR", T0), Cls("BRD", 50, "BRD/DRU/WAR", T0) };
        Assert.Equal(5 * 1.0, Board(k, Flat(1), cap: 55).Hours!.Value, 6);
        var full = new HashSet<string> { "WAR", "DRU", "BRD" };
        Assert.Equal(4 * 1.0, Board(k, Flat(1), cap: 55, full: full).Hours!.Value, 6);
        // One member whose bar isn't full pays the step for them all.
        Assert.Equal(5 * 1.0, Board(k, Flat(1), cap: 55, full: new HashSet<string> { "WAR", "DRU" }).Hours!.Value, 6);
    }

    [Fact]
    public void PastSevenTriosEveryRowComesBackOnce()
    {
        string[] cs = ["WAR", "PAL", "SHD", "RNG", "ROG", "BRD", "BST", "BER"];
        var m = cs.Select((c, n) => Cls(c, 10 + n * 3, $"{c}/ENC/MAG", T0)).ToList();
        var b = Board(m, RisingPace);
        Assert.Equal(8, b.Rows.Count);
        Assert.Equal(8, b.Rows.Select(r => r.Trio).Distinct().Count());
        Assert.Equal(Enumerable.Range(1, 8), b.Rows.Select(r => r.Number));
    }

    [Fact]
    public void NothingKnownIsAnEmptyBoard()
    {
        var b = Board([]);
        Assert.Empty(b.Rows);
        Assert.Null(b.NowNumber);
        Assert.Equal((0, 0), (b.ClassesBelow, b.ClassesAtCap));
    }

    [Fact]
    public void TheTrioOnNowsRowNamesWhereHomesHoursToGoComeFrom()
    {
        var b = LevelingBoard.Of(new BoardInput(50, Mixed(), "BER/PAL/ROG", Flat(0.2), Today, HoursToGo: 7.5, HoursToGoSource: PaceSource.Home));
        Assert.Equal(7.5, b.Rows[0].Hours);
        Assert.Equal([PaceSource.Home], b.Rows[0].Sources);
        Assert.Equal([PaceSource.You], b.Rows[1].Sources);
    }

    /// <summary>Rule 30: a race at 1 beside classes at 1 climbs 1→50 with them, in one stretch the page can show whole.</summary>
    [Fact]
    public void ARaceAtOneBesideClassesAtOneClimbsOneToFiftyWithThem()
    {
        var b = Board([Race("High Elf", 1), Cls("BER", 1, reinc: T1), Cls("PAL", 1, reinc: T1), Cls("ROG", 1, reinc: T1)], now: "BER/PAL/ROG");
        var stretch = Assert.Single(Assert.Single(b.Rows).Stretches);
        Assert.Equal(["BER", "HIE", "PAL", "ROG"], stretch.Who.Order());
        Assert.Equal((1, 50), (stretch.From, stretch.To));
        Assert.Equal(("High Elf", 49), (b.Columns[0].Tiles.Single(t => t.IsRace).Name, b.RaceLevels));
    }

    /// <summary>A first climb has one row, so there is no order to explain: no race-first note.</summary>
    [Fact]
    public void OneRowHasNoRaceFirstNote()
    {
        var b = Board([Race("High Elf", 1), Cls("BER", 1, reinc: T1), Cls("PAL", 1, reinc: T1), Cls("ROG", 1, reinc: T1)], now: "BER/PAL/ROG");
        Assert.Equal(NextNote.None, b.Note);
    }
}
