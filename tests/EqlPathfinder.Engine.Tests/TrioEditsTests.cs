using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/trio-edits-engine.md: Plan → Leveling's hand edits in the engine and the stored plan. ▲ ▼ and their price, Change… and its preview,
/// an edit giving way to play, the player's order around a new trio, the Next card's Moved note, the race first in its group, and the edits kept
/// with the plan. What an edit holds is the architect's to decide: these tests make edits only through Move and Change and read them back only
/// through the board, so they hold whatever shape the store takes.
/// </summary>
public class TrioEditsTests
{
    private static readonly DateTime T0 = new(2026, 11, 20, 12, 0, 0);
    private static readonly DateTime T1 = new(2026, 11, 25, 12, 0, 0);
    private static readonly DateOnly Today = new(2026, 12, 1);

    private static MemberState Cls(string name, int level, string? trio = null, DateTime? last = null, DateTime? reinc = null) =>
        new(name, false, level, 1, true, reinc, trio, last);

    private static MemberState ClsRank(string name, int level, int rank, DateTime reinc) => new(name, false, level, rank, true, reinc, null, null);

    private static MemberState Race(string name, int level, string? trio = null) => new(name, true, level, 0, true, null, trio, null);

    private const string Bpr = "BER/PAL/ROG", Bdw = "BRD/DRU/WAR", Emn = "ENC/MAG/NEC", Bde = "BRD/DRU/ENC";

    /// <summary>A fresh reincarnation (High Elf, BER, PAL, ROG at 1) beside old DRU and BRD at 34 on BRD/DRU/WAR and WAR at 50.</summary>
    private static List<MemberState> Mixed() =>
    [
        Race("High Elf", 1),
        Cls("BER", 1, reinc: T1), Cls("PAL", 1, reinc: T1), Cls("ROG", 1, reinc: T1),
        Cls("DRU", 34, Bdw, T0), Cls("BRD", 34, Bdw, T0), Cls("WAR", 50, Bdw, T0),
    ];

    /// <summary>The race at the cap; ENC 38 alone on ENC/MAG/NEC, DRU and BRD 34 on BRD/DRU/WAR. Pathfinder's order: ENC's row first (back at 50 soonest).</summary>
    private static List<MemberState> TwoOld() =>
    [
        Race("High Elf", 50),
        Cls("ENC", 38, Emn, T0), Cls("MAG", 50, Emn, T0), Cls("NEC", 50, Emn, T0),
        Cls("DRU", 34, Bdw, T0), Cls("BRD", 34, Bdw, T0), Cls("WAR", 50, Bdw, T0),
    ];

    private static List<MemberState> With(List<MemberState> m, params MemberState[] changed) =>
        [.. m.Select(x => changed.FirstOrDefault(c => c.Member == x.Member) ?? x), .. changed.Where(c => m.All(x => x.Member != c.Member))];

    private static PaceAt Flat(double h) => (_, _) => new LevelPace(h, PaceSource.You);
    private static double Rising(int level) => 0.1 + level * 0.01;
    private static readonly PaceAt RisingPace = (_, l) => new LevelPace(Rising(l), PaceSource.You);

    private static BoardInput In(List<MemberState> m, PaceAt? pace = null, string? now = null, BoardEdits? edits = null, bool noPace = false) =>
        new(50, m, now, noPace ? null : pace ?? Flat(0.2), Today, Edits: edits);

    private static string[] Order(BoardData b) => [.. b.Rows.Select(r => r.Trio)];
    private static string[] Who(BoardData b, string trio) => [.. b.Rows.Where(r => r.Trio == trio).SelectMany(r => r.Stretches).SelectMany(s => s.Who).Distinct().Order()];

    [Fact]
    public void AMovedRowsPriceIsTheOrderWithTheRowsSwappedLessTheOrderAsItIsAndEvenOrUnknownSaysNothing()
    {
        var i = In(Mixed(), RisingPace, now: Bpr);
        var best = LevelingBoard.Of(i);
        var moved = LevelingBoard.Of(i with { Edits = LevelingBoard.Move(i, 2, up: true) });
        Assert.Equal([Bdw, Bpr], Order(moved));
        double more = moved.Hours!.Value - best.Hours!.Value;
        Assert.True(more > 0.5, $"Moving BRD/DRU/WAR first should cost hours: the race climbs 1→34 alone. It cost {more}.");
        // ▲ on row 2 and ▼ on row 1 say the same price; row 1 has no ▲, the last row no ▼.
        Assert.Equal(more, best.Rows[1].MoveUp!.Value, 6);
        Assert.Equal(more, best.Rows[0].MoveDown!.Value, 6);
        Assert.Null(best.Rows[0].MoveUp);
        Assert.Null(best.Rows[^1].MoveDown);
        // Once moved, moving back is the same price the other way: less.
        Assert.Equal(-more, moved.Rows[1].MoveUp!.Value, 6);
        // The total's price: against Pathfinder's order.
        Assert.Equal(more, moved.ExtraHours!.Value, 6);
        Assert.Null(best.ExtraHours);

        // Two rows whose order costs the same (the race rides the first row either way): the move is even, and says nothing.
        var three = In(With(Mixed(), Cls("ENC", 38, Emn, T0), Cls("MAG", 50, Emn, T0), Cls("NEC", 50, Emn, T0)), RisingPace, now: Bpr);
        var b3 = LevelingBoard.Of(three);
        Assert.Equal([Bpr, Emn, Bdw], Order(b3));
        Assert.Null(b3.Rows[2].MoveUp);
        Assert.Null(b3.Rows[1].MoveDown);
        var even = LevelingBoard.Of(three with { Edits = LevelingBoard.Move(three, 3, up: true) });
        Assert.Equal([Bpr, Bdw, Emn], Order(even));
        Assert.Null(even.ExtraHours);

        // Hours unknown (51–55 on Kunark day): no price anywhere.
        var unknown = In(Mixed(), now: Bpr, noPace: true);
        var u = LevelingBoard.Of(unknown with { Edits = LevelingBoard.Move(unknown, 2, up: true) });
        Assert.Equal([Bdw, Bpr], Order(u));
        Assert.Null(u.ExtraHours);
        Assert.All(u.Rows, r => Assert.Null(r.MoveUp ?? r.MoveDown));
    }

    [Fact]
    public void WithNoEditsStoredTheBoardIsPathfindersOrderAndBackToPathfindersStoresNone()
    {
        var i = In(Mixed(), RisingPace, now: Bpr);
        Assert.True(LevelingBoard.Of(i).PathfindersOrder);
        var e = LevelingBoard.Move(i, 2, up: true);
        Assert.NotNull(e);
        var moved = LevelingBoard.Of(i with { Edits = e });
        Assert.False(moved.PathfindersOrder);
        // Moving the row back is Pathfinder's order again: nothing is kept (rule 23).
        Assert.Null(LevelingBoard.Move(i with { Edits = e }, 2, up: true));
        // A move that costs nothing is still the player's order.
        var three = In(With(Mixed(), Cls("ENC", 38, Emn, T0), Cls("MAG", 50, Emn, T0), Cls("NEC", 50, Emn, T0)), RisingPace, now: Bpr);
        Assert.False(LevelingBoard.Of(three with { Edits = LevelingBoard.Move(three, 3, up: true) }).PathfindersOrder);
    }

    /// <summary>The player's order Bdw then Emn, and ENC, DRU and BRD changed onto one trio (DRU and BRD come from the first row): the edit as the app makes it.</summary>
    private static BoardEdits EncDruBrd()
    {
        var i = In(TwoOld());
        var e = LevelingBoard.Move(i, 2, up: true);
        Assert.Equal([Bdw, Emn], Order(LevelingBoard.Of(i with { Edits = e })));
        return LevelingBoard.Change(i with { Edits = e }, 2, ["ENC", "DRU", "BRD"]).Edits!;
    }

    [Fact]
    public void AClassThatEarnsOnAnotherTrioLeavesItsChangedRowTheRestStaysAndARowWithNothingBelowTheCapLeaves()
    {
        var e = EncDruBrd();
        Assert.Equal(["BRD", "DRU", "ENC"], Who(LevelingBoard.Of(In(TwoOld(), edits: e)), Bde));

        // DRU and BRD gain together on their old trio (the game can't level one of them alone there): both leave BRD/DRU/ENC, ENC stays, and the board says
        // which class left which row. The player's order puts BRD/DRU/WAR first, so they finish there and BRD/DRU/ENC levels ENC alone.
        var both = With(TwoOld(), Cls("DRU", 36, Bdw, T1), Cls("BRD", 36, Bdw, T1));
        var b = LevelingBoard.Of(In(both, edits: e));
        Assert.Equal([Bdw, Bde], Order(b));
        Assert.Equal(["ENC"], Who(b, Bde));
        Assert.Equal(["BRD", "DRU"], Who(b, Bdw));
        Assert.Equal([new LeftEdit("BRD", Bdw, Bde), new LeftEdit("DRU", Bdw, Bde)], b.Left);
        Assert.False(b.PathfindersOrder);

        // Decision 7: with no order of the player's, BRD/DRU/ENC still names DRU and BRD and is the cheaper row, so it levels all three and no line shows
        // (the board has no class on another row).
        var pf = LevelingBoard.Of(In(both, edits: LevelingBoard.Change(In(TwoOld()), 1, ["ENC", "DRU", "BRD"]).Edits));
        Assert.Equal(["BRD", "DRU", "ENC"], Who(pf, Bde));
        Assert.Empty(pf.Left);

        // ENC too: nothing below the cap is left on BRD/DRU/ENC, so it leaves the order. Each class says where it went.
        var all = With(both, Cls("ENC", 39, Emn, T1));
        var gone = LevelingBoard.Of(In(all, edits: e));
        Assert.DoesNotContain(Bde, Order(gone));
        Assert.Equal(["BRD", "DRU", "ENC"], gone.Left.Select(l => l.Member).Order());
        Assert.Equal(Emn, gone.Left.Single(l => l.Member == "ENC").EarnedOn);

        // The player's next edit clears the lines.
        var next = In(both, edits: e);
        Assert.Empty(LevelingBoard.Of(next with { Edits = LevelingBoard.Move(next, 2, up: true) }).Left);
    }

    [Fact]
    public void TheStoredEditGivesWayByLevelsNotByAClockTime()
    {
        var e = EncDruBrd();
        // No level gained on another trio: the edit holds, however late the log's last XP for DRU reads.
        var late = LevelingBoard.Of(In(With(TwoOld(), Cls("DRU", 34, Bdw, T1.AddYears(1))), edits: e));
        Assert.Equal(["BRD", "DRU", "ENC"], Who(late, Bde));
        Assert.Empty(late.Left);
        // A level gained on another trio (DRU and BRD gain together): the edit gives way, however early the clock says it was.
        var early = LevelingBoard.Of(In(With(TwoOld(), Cls("DRU", 36, Bdw, T0.AddDays(-30)), Cls("BRD", 36, Bdw, T0.AddDays(-30))), edits: e));
        Assert.Equal(["BRD", "DRU"], early.Left.Select(l => l.Member).Order());
        Assert.Equal(["ENC"], Who(early, Bde));
        // DRU reaches 50 on its changed trio, then reincarnates with SHM and WIZ: at 1 it levels on its new reincarnation's trio, not the old edit's.
        var reinc = With(TwoOld(), Cls("DRU", 1, reinc: T1), Cls("SHM", 1, reinc: T1), Cls("WIZ", 1, reinc: T1));
        var r = LevelingBoard.Of(In(reinc, edits: e));
        Assert.Equal(["DRU", "SHM", "WIZ"], Who(r, "DRU/SHM/WIZ"));
        Assert.DoesNotContain("DRU", Who(r, Bde));

        // What is kept holds no clock time (rule 15).
        var s = new SettingsFile();
        s.NewCampaigns[Player] = new NewCampaignPlan();
        PlannerSwitch.StoreLevelingEdits(s, Player, e);
        var json = JsonSerializer.Serialize(s, Json);
        Assert.DoesNotMatch(new Regex(@"\d{4}-\d\d-\d\dT\d\d:\d\d"), json);
        Assert.NotNull(PlannerSwitch.LevelingEditsFor(Saved(s), Player));
    }

    [Fact]
    public void AChoiceMadeAtLevel1DoesNotHoldAgainAfterTheNextReincarnationBroughtTheClassBackToLevel1()
    {
        // Two fresh trios at 1 (BER, PAL, ROG and SHM, WIZ, ENC; rank 1): the player puts BER and PAL with SHM.
        List<MemberState> At(int rank) =>
        [
            Race("High Elf", 1), ClsRank("BER", 1, rank, T1), ClsRank("PAL", 1, rank, T1), ClsRank("ROG", 1, rank, T1),
            ClsRank("SHM", 1, rank, T1.AddDays(1)), ClsRank("WIZ", 1, rank, T1.AddDays(1)), ClsRank("ENC", 1, rank, T1.AddDays(1)),
        ];
        const string Bps = "BER/PAL/SHM";
        var first = In(At(1));
        // The player's order puts the second trio first, then changes that row to BER, PAL and SHM: the choice as the app makes it.
        var moved = first with { Edits = LevelingBoard.Move(first, 2, up: true) };
        var e = LevelingBoard.Change(moved, 1, ["BER", "PAL", "SHM"]).Edits!;
        Assert.Contains("BER", Who(LevelingBoard.Of(first with { Edits = e }), Bps));
        // The same classes at level 1 again one reincarnation later (rank 2), nothing earned on another trio: the choice is an earlier climb and holds no more.
        var next = In(At(2));
        var b = LevelingBoard.Of(next with { Edits = e });
        Assert.Empty(b.Left);
        Assert.DoesNotContain(Bps, Order(b));
        Assert.Equal(Order(LevelingBoard.Of(next)), Order(b));
    }

    [Fact]
    public void ANewTrioGoesWhereItCostsLeastInThePlayersOrderAndATrioThatLevelsNothingDrops()
    {
        var before = In(TwoOld());
        Assert.Equal([Emn, Bdw], Order(LevelingBoard.Of(before)));
        var e = LevelingBoard.Move(before, 2, up: true);
        Assert.Equal([Bdw, Emn], Order(LevelingBoard.Of(before with { Edits = e })));

        // A reincarnation made after the move: High Elf, BER, PAL and ROG at 1. Its trio goes first (the race climbs 1→50 with it), the player's
        // two rows keep their order behind it. Last would have the race climb 1→34 alone on BRD/DRU/WAR.
        var after = With(TwoOld(), Race("High Elf", 1), Cls("BER", 1, reinc: T1), Cls("PAL", 1, reinc: T1), Cls("ROG", 1, reinc: T1));
        Assert.Equal([Bpr, Emn, Bdw], Order(LevelingBoard.Of(In(after))));
        Assert.Equal([Bpr, Bdw, Emn], Order(LevelingBoard.Of(In(after, edits: e))));

        // ENC reaches 50: ENC/MAG/NEC levels nothing and drops out of the order, with no line.
        var done = LevelingBoard.Of(In(With(TwoOld(), Cls("ENC", 50, Emn, T1)), edits: e));
        Assert.Equal([Bdw], Order(done));
        Assert.Empty(done.Left);
    }

    [Fact]
    public void ChangeOpensOnPathfindersCheaperTrioAndPreviewsTheClimbTheMovesTheRowsThatLeaveAndTheHours()
    {
        var i = In(TwoOld());
        // ENC alone 38→50, DRU and BRD 34→50: one trio of the three is 16 levels in place of 28.
        Assert.Equal(Bde, LevelingBoard.Pick(i, 1));
        Assert.Equal(Bde, LevelingBoard.Pick(i, 2));
        // A row whose three are all below the cap has no cheaper trio that keeps them; nor does one whose hours aren't known.
        var mixed = In(Mixed(), now: Bpr);
        Assert.Equal(Bpr, LevelingBoard.Of(mixed).Rows[0].Trio);
        Assert.Null(LevelingBoard.Pick(mixed, 1));
        Assert.Null(LevelingBoard.Pick(In(TwoOld(), noPace: true), 1));

        var p = LevelingBoard.Change(i, 1, ["ENC", "DRU", "BRD"]);
        Assert.Equal(Bde, p.Row!.Trio);
        Assert.Equal([(["BRD", "DRU"], 34, 38), (["BRD", "DRU", "ENC"], 38, 50)],
            p.Row.Stretches.Select(s => (s.Who.Order().ToArray(), s.From, s.To)).ToList(), new StretchEq());
        Assert.Equal([("BRD", 2), ("DRU", 2)], p.Moves.OrderBy(m => m.Member));
        Assert.Contains(Bdw, p.Gone);   // nothing below 50 is left on it
        Assert.Equal(28 * 0.2, p.HoursBefore!.Value, 6);
        Assert.Equal(16 * 0.2, p.HoursAfter!.Value, 6);
        // Save keeps these edits: a fresh board with them is the preview's.
        var saved = LevelingBoard.Of(i with { Edits = p.Edits });
        Assert.Equal(Order(p.Board), Order(saved));
        Assert.Equal(p.HoursAfter, saved.Hours);

        // Three at the cap: nothing to level, no row.
        Assert.Null(LevelingBoard.Change(i, 1, ["MAG", "NEC", "WAR"]).Row);
    }

    [Fact]
    public void ThePreviewSaysTheChangedRowLeavesOnlyWhenItDoesNotWhenTheClassesLeftOutOfThePickKeepIt()
    {
        // Row 2 is BRD/DRU/WAR with DRU and BRD below 50; the pick is row 1's trio, ENC/MAG/NEC, which has none of them: they keep row 2.
        var i = In(TwoOld());
        Assert.Equal([Emn, Bdw], Order(LevelingBoard.Of(i)));
        var stays = LevelingBoard.Change(i, 2, ["ENC", "MAG", "NEC"]);
        Assert.Contains(Bdw, Order(stays.Board));
        Assert.DoesNotContain(Bdw, stays.Gone);
        Assert.False(stays.RowLeaves);

        // BRD alone is below 50 on BRD/DRU/WAR, played first by the player's order (Pathfinder's would let BRD ride BRD/DRU/ENC), and the pick is BRD/DRU/ENC, which ENC's row already is: BRD goes there and the row leaves.
        var members = new List<MemberState>
        {
            Race("High Elf", 50), Cls("BRD", 34, Bdw, T0), Cls("DRU", 50, Bdw, T0), Cls("WAR", 50, Bdw, T0),
            Cls("ENC", 38, Bde, T0), Cls("MAG", 50, Emn, T0), Cls("NEC", 50, Emn, T0),
        };
        var j = In(members, edits: new BoardEdits { Order = [Bdw, Bde], Trios = [] });
        Assert.Equal([Bdw, Bde], Order(LevelingBoard.Of(j)));
        var leaves = LevelingBoard.Change(j, 1, ["BRD", "DRU", "ENC"]);
        Assert.Contains(Bdw, leaves.Gone);
        Assert.True(leaves.RowLeaves);
    }

    [Fact]
    public void ExhaustGivesTheOrderOfPlayingEveryOrderWholeOverTheFixturesUnknownPacesIncluded()
    {
        PaceAt Gaps(Func<string, int, bool> unknown) => (k, l) => unknown(k, l) ? null : new LevelPace(Rising(l), PaceSource.You);
        var boards = new List<BoardInput>
        {
            In(TwoOld()), In(TwoOld(), RisingPace), In(TwoOld(), noPace: true), In(Mixed()), In(Mixed(), RisingPace, now: Bpr),
            In(TwoOld(), Gaps((k, l) => k == Bdw && l >= 45)),
            In(TwoOld(), Gaps((k, l) => k == Emn && l >= 40)),
            In(TwoOld(), Gaps((k, l) => k == Bdw && l < 36)),
            In(SevenRows().Take(14).ToList(), RisingPace),
            In(With(TwoOld(), Cls("ENC", 38, Bde, T0)), Gaps((k, l) => k == Bde && l >= 40)),
            // A trio is known only if its climb starts high enough: which order's hours are known depends on the order.
            In([Race("High Elf", 50), Cls("ENC", 20, Emn, T0), Cls("MAG", 30, Emn, T0), Cls("NEC", 30, Emn, T0), Cls("DRU", 34, Bdw, T0), Cls("BRD", 34, Bdw, T0), Cls("WAR", 34, Bdw, T0)],
                Gaps((k, l) => l < 30 || (k == Bdw && l >= 44))),
        };
        foreach (var b in boards)
        {
            var (fast, every) = LevelingBoard.Searches(b);
            Assert.Equal(every, fast);
        }
    }

    [Fact]
    public void TheNextCardSaysMovedWithItsReasonOnlyWhenRowOneMovedAndCostsMore()
    {
        var i = In(Mixed(), RisingPace, now: Bpr);
        Assert.Equal(NextNote.RaceFirst, LevelingBoard.Of(i).Note);
        var moved = LevelingBoard.Of(i with { Edits = LevelingBoard.Move(i, 2, up: true) });
        Assert.Equal(NextNote.Moved, moved.Note);
        Assert.Equal(Bpr, moved.PathfindersFirst);   // the Next card names the order it was moved from, and what it costs
        Assert.True(moved.MovedHours > 0);
        Assert.Null(LevelingBoard.Of(i).PathfindersFirst);
        Assert.True(moved.MovedByRace);   // High Elf climbs 1→34 alone before DRU and BRD earn
        // A move lower down that costs nothing leaves the Next card as it was.
        var three = In(With(Mixed(), Cls("ENC", 38, Emn, T0), Cls("MAG", 50, Emn, T0), Cls("NEC", 50, Emn, T0)), RisingPace, now: Bpr);
        var low = LevelingBoard.Of(three with { Edits = LevelingBoard.Move(three, 3, up: true) });
        Assert.Equal([Bpr, Bdw, Emn], Order(low));
        Assert.Equal(NextNote.RaceFirst, low.Note);
    }

    [Fact]
    public void TheRaceIsFirstInItsTriosGroupOnTheBoardAndInWhoLevels()
    {
        var b = LevelingBoard.Of(In(Mixed(), now: Bpr));
        Assert.Equal(["HIE", "BER", "PAL", "ROG"], b.Columns[0].Tiles.Select(t => t.Code));
        Assert.Equal(["HIE", "BER", "PAL", "ROG"], b.Rows[0].Stretches.Single().Who);
        var i = In(Mixed(), now: Bpr);
        var moved = LevelingBoard.Of(i with { Edits = LevelingBoard.Move(i, 2, up: true) });
        Assert.Equal(["HIE", "BRD", "DRU"], moved.Rows[0].Stretches[1].Who);
    }

    // The stored plan.

    /// <summary>settings.json as the app reads and writes it (as FirstLaneStoreTests has it).</summary>
    private sealed class SettingsFile : IPlannerSettings
    {
        public Dictionary<string, CampaignPlan> Campaigns { get; set; } = new();
        public Dictionary<string, NewCampaignPlan> NewCampaigns { get; set; } = new();
        [JsonExtensionData] public Dictionary<string, JsonElement>? Rest { get; set; }
    }

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private static SettingsFile Saved(SettingsFile s) => JsonSerializer.Deserialize<SettingsFile>(JsonSerializer.Serialize(s, Json), Json)!;
    private const string Player = "Standin_Server";

    [Fact]
    public void TheEditsAreKeptWithThePlanThroughSaveAndLoadAndBackToPathfindersKeepsNone()
    {
        var s = new SettingsFile();
        PlannerSwitch.Store(s, Player, new CampaignPlan());
        string untouched = JsonSerializer.Serialize(s, Json);

        var i = In(TwoOld());
        var moved = LevelingBoard.Move(i, 2, up: true);
        var changed = LevelingBoard.Change(i with { Edits = moved }, 1, ["ENC", "DRU", "BRD"]);
        PlannerSwitch.StoreLevelingEdits(s, Player, changed.Edits);
        // A save of the reincarnation plan keeps them.
        PlannerSwitch.Store(s, Player, PlannerSwitch.PlanFor(s, Player));
        var read = PlannerSwitch.LevelingEditsFor(Saved(s), Player.ToUpperInvariant());
        Assert.NotNull(read);
        var b = LevelingBoard.Of(i with { Edits = read });
        Assert.Equal(Order(changed.Board), Order(b));
        Assert.Equal(changed.Board.Hours, b.Hours);
        Assert.False(b.PathfindersOrder);

        // Back to Pathfinder's: the plan holds none, as it did before any edit.
        PlannerSwitch.StoreLevelingEdits(s, Player, null);
        Assert.Null(PlannerSwitch.LevelingEditsFor(Saved(s), Player));
        Assert.Equal(untouched, JsonSerializer.Serialize(s, Json));
    }

    private sealed class StretchEq : IEqualityComparer<(string[] Who, int From, int To)>
    {
        public bool Equals((string[] Who, int From, int To) a, (string[] Who, int From, int To) b) => a.Who.SequenceEqual(b.Who) && a.From == b.From && a.To == b.To;
        public int GetHashCode((string[] Who, int From, int To) x) => HashCode.Combine(x.From, x.To);
    }

    /// <summary>Seven rows and 16 classes: 14 below the cap in pairs on seven trios, WAR and BST at it.</summary>
    private static List<MemberState> SevenRows()
    {
        string[][] pairs = [["BER", "PAL"], ["BRD", "DRU"], ["CLR", "SHM"], ["ENC", "MAG"], ["MNK", "RNG"], ["SHD", "NEC"], ["ROG", "WIZ"]];
        string[] thirds = ["WAR", "BST", "WAR", "BST", "WAR", "BST", "WAR"];
        var m = new List<MemberState> { Race("High Elf", 20) };
        for (int r = 0; r < pairs.Length; r++)
            for (int c = 0; c < 2; c++)
                m.Add(Cls(pairs[r][c], 10 + r * 4 + c * 3, string.Join('/', pairs[r].Append(thirds[r]).Order()), T0));
        m.Add(Cls("WAR", 50, "BER/PAL/WAR", T0));
        m.Add(Cls("BST", 50, "BRD/BST/DRU", T0));
        return m;
    }

    [Fact]
    public void PickAndChangeOnSevenRowsAndSixteenClassesAnswerWithinThePagesWait()
    {
        var i = In(SevenRows(), RisingPace, now: "BER/PAL/WAR");
        Assert.Equal(7, LevelingBoard.Of(i).Rows.Count);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        double worst = 0;
        for (int n = 1; n <= 7; n++)
        {
            var t = sw.Elapsed.TotalSeconds;
            LevelingBoard.Pick(i, n);
            LevelingBoard.Change(i, n, ["ENC", "MAG", "CLR"]);
            worst = Math.Max(worst, sw.Elapsed.TotalSeconds - t);
        }
        Assert.True(worst < 2, $"One row's Pick and Change took {worst:0.0} s (all seven {sw.Elapsed.TotalSeconds:0.0} s); the page waits for them.");
    }
}
