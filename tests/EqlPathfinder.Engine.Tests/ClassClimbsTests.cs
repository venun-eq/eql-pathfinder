using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;
using static EqlPathfinder.Engine.Tests.RotationRelevelTests;
using static EqlPathfinder.Engine.Tests.TrioRelevelTests;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/relevel-history.md, the engine part: classes relevel, trios are how. Climbs that earned in one leveling share a row; each class has its
/// own hours (the ones it helped left out); lanes where they went apart, one block where they earned together, lanes again when they part.
/// Every scenario is real log lines through the engine.
/// </summary>
public class ClassClimbsTests
{
    private static (ClassHistory H, List<TrioRelevel> Relevels) Build(IEnumerable<string> lines, string? trioNow = null, double? toGo = null)
    {
        var (e, v) = Play(lines);
        var rs = TrioRelevels.Of(PlayFacts.From(v, e.State), e.State, new TrackerOptions());
        return (ClassClimbs.Of(rs, e.State.Roster, trioNow is null ? null : Key(trioNow), toGo), rs);
    }

    private static string[] Members(ClimbRow r) => r.Climbs.Select(c => c.Member).Order(StringComparer.Ordinal).ToArray();
    private static string[] Of(IEnumerable<string> m) => m.Order(StringComparer.Ordinal).ToArray();

    /// <summary>The user's example: the HUM and BRD 1 to 25 on WAR/DRU/BRD, the SHM 1 to 10 on CLR/ENC/SHM and 10 to 25 on SHD/SHM/BRD while the HUM and BRD help at 25, then all three to 38.</summary>
    private static IEnumerable<string> UsersExample() =>
        Capped("WAR/DRU/CLR", "ENC/SHD/MNK")
            .Concat(Reincarnate(D(11, 19, 9), "Human", "Bard", "Shaman", "Rogue"))
            .Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Human", 1, 25))
            .Concat(Crawl(D(11, 20, 10), "CLR/ENC/SHM", "Human", 1, 10))
            .Concat(Crawl(D(11, 21, 10), "SHD/SHM/BRD", "Human", 10, 25))
            .Concat(Crawl(D(11, 21, 14), "SHD/SHM/BRD", "Human", 25, 38));

    [Fact]
    public void BardAndRaceOneToTwentyFiveThenAShamanAloneThenAllThreeIsOneRowWithEachOwnHoursAndHelpingLeftOut()
    {
        var (h, rs) = Build(UsersExample());
        var row = Assert.Single(h.Rows);
        Assert.Equal(["BRD", "Human", "SHM"], Members(row));
        Assert.Equal((1, 38, 3), (row.From, row.To, row.TrioCount));
        Assert.Equal(["Human", "BRD", "SHM"], row.Climbs.Select(c => c.Member));   // race first
        Assert.False(row.Climbs.Single(c => c.IsRace).BeforeLog);

        // BRD's hours: its WAR/DRU/BRD relevel and the together leveling, never the SHD/SHM/BRD hours it waited through.
        var brd = row.Climbs.Single(c => c.Member == "BRD");
        var shm = row.Climbs.Single(c => c.Member == "SHM");
        var third = rs[2];
        double together = third.Levelings[^1].ActiveHours;
        Assert.Equal(rs[0].ActiveHours + together, brd.Hours, 6);
        Assert.Equal(rs[1].ActiveHours + third.ActiveHours, shm.Hours, 6);
        Assert.True(brd.Hours < rs[0].ActiveHours + third.ActiveHours);
        Assert.Equal(("SHM", 1, 38), (shm.Member, shm.From, shm.To));
        Assert.Equal([1, 25], brd.Stretches.Select(s => s.From));
    }

    [Fact]
    public void TheMembersThatWaitedAreMarkedWhereTheEngineKnowsTheirLevel()
    {
        var (h, _) = Build(UsersExample());
        var row = Assert.Single(h.Rows);
        Assert.Contains(row.Marks, m => Of(m.Helpers).SequenceEqual(["BRD", "Human"]) && m.At == 25 && Of(m.While).SequenceEqual(["SHM"]) && (m.From, m.To) == (10, 25));
        Assert.Contains(row.Marks, m => Of(m.Helpers).SequenceEqual(["Human"]) && m.At == 25 && Of(m.While).SequenceEqual(["SHM"]) && (m.From, m.To) == (1, 10));
        Assert.All(row.Marks, m => Assert.True(m.Hours > 0));
    }

    [Fact]
    public void ThePiecesAreLanesThenOneBlock()
    {
        var (h, _) = Build(UsersExample());
        var row = Assert.Single(h.Rows);
        Assert.Equal([false, true], row.Pieces.Select(p => p.Together));
        var apart = row.Pieces[0];
        Assert.Equal(2, apart.Lanes.Count);
        var pair = Assert.Single(apart.Lanes, l => l.Members.Contains("BRD"));
        Assert.Equal(["BRD", "Human"], Of(pair.Members));
        Assert.Equal([(1, 25)], pair.Parts.Select(p => (p.From, p.To)));
        var alone = Assert.Single(apart.Lanes, l => l.Members.Contains("SHM"));
        Assert.Equal([(1, 10), (10, 25)], alone.Parts.Select(p => (p.From, p.To)));
        var block = Assert.Single(row.Pieces[1].Parts);
        Assert.Equal((25, 38, Key("SHD/SHM/BRD")), (block.From, block.To, block.TrioKey));
        Assert.Equal(["BRD", "Human", "SHM"], Of(block.Members));
        Assert.False(row.TogetherFromStart);
    }

    [Fact]
    public void TheRowOnNowIsNowAtItsLevelWithTheHoursToGoOnEachClassAndTheOneSetDownIsParked()
    {
        var (on, _) = Build(UsersExample(), "SHD/SHM/BRD", 7.4);
        var row = Assert.Single(on.Rows);
        Assert.Equal((ClimbState.Now, 38, ClimbGroup.Now), (row.State, row.Level, row.Group));
        Assert.All(row.Climbs, c => Assert.Equal((ClimbState.Now, 7.4), (c.State, c.ToGo)));

        var (off, _) = Build(UsersExample());
        row = Assert.Single(off.Rows);
        Assert.Equal((ClimbState.Parked, 38, ClimbGroup.PartWay), (row.State, row.Level, row.Group));
        Assert.All(row.Climbs, c => Assert.Equal((38, (double?)null), (c.ParkedAt, c.ToGo)));
    }

    [Fact]
    public void CaseThirtyFourIsOneRowThreeLanesIntoOneBlockAndEachClassHasTheSameHours()
    {
        var (h, rs) = Build(Case34());
        var row = Assert.Single(h.Rows);
        Assert.Equal(["BRD", "Barbarian", "DRU", "WAR"], Members(row));
        Assert.Equal((1, 50, 4), (row.From, row.To, row.TrioCount));
        Assert.Equal((ClimbState.Capped, ClimbGroup.AtCap), (row.State, row.Group));
        Assert.True(row.Done);
        Assert.Equal([false, true], row.Pieces.Select(p => p.Together));
        Assert.Equal(["BRD", "Barbarian WAR", "DRU"], row.Pieces[0].Lanes.Select(l => string.Join(" ", Of(l.Members))).Order(StringComparer.Ordinal));
        var block = Assert.Single(row.Pieces[1].Parts);
        Assert.Equal((Key("WAR/DRU/BRD"), 10, 50), (block.TrioKey, block.From, block.To));
        Assert.Single(row.Climbs.Select(c => Math.Round(c.Hours, 3)).Distinct());
        Assert.Equal(rs[0].ActiveHours + rs[3].ActiveHours, row.Climbs.Single(c => c.Member == "WAR").Hours, 6);
        Assert.Equal(Key("WAR/DRU/BRD"), row.LatestRelevel.TrioKey);
        Assert.Equal([Key("WAR/CLR/ROG"), Key("ENC/DRU/MNK"), Key("SHD/WIZ/BRD"), Key("WAR/DRU/BRD")], row.Trios.Select(t => t.Relevel.TrioKey));
        Assert.Equal(["Barbarian", "WAR"], Of(row.Trios[0].Members));
        Assert.Equal(rs.Sum(r => r.Deaths), row.Deaths);
    }

    [Fact]
    public void ThreeClassesTogetherFromTheStartIsOneRowAndOneLane()
    {
        var (h, rs) = Build(Reincarnate(D(11, 19, 9), "Human", "Monk", "Shaman", "Magician").Concat(Crawl(D(11, 19, 10), "MNK/SHM/MAG", "Human", 1, 50)));
        var row = Assert.Single(h.Rows);
        Assert.Equal(["Human", "MAG", "MNK", "SHM"], Members(row));
        var piece = Assert.Single(row.Pieces);
        Assert.True(row.TogetherFromStart);
        var lane = Assert.Single(piece.Lanes);
        Assert.Equal(4, lane.Members.Count);
        Assert.Equal(1, row.TrioCount);
        Assert.Equal(rs[0].ActiveHours, row.Climbs.Select(c => c.Hours).Distinct().Single(), 6);
        Assert.Empty(row.Marks);
    }

    /// <summary>The HUM, CLR, ENC and MNK together 1 to 22 on CLR/ENC/MNK, then the HUM, ENC and MNK on to 30 on PAL/ENC/MNK: the CLR is set down.</summary>
    private static IEnumerable<string> Parting() =>
        Capped("PAL/WAR/ROG")
            .Concat(Reincarnate(D(11, 19, 9), "Human", "Cleric", "Enchanter", "Monk"))
            .Concat(Crawl(D(11, 19, 10), "CLR/ENC/MNK", "Human", 1, 22))
            .Concat(Crawl(D(11, 20, 10), "ENC/MNK/PAL", "Human", 22, 30));

    [Fact]
    public void ClassesThatPartSplitIntoLanesOnTheSameRowAndTheOneSetDownIsParkedAtItsLevel()
    {
        var (h, _) = Build(Parting(), "ENC/MNK/PAL", 3.0);
        var row = Assert.Single(h.Rows);
        Assert.Equal(["CLR", "ENC", "Human", "MNK"], Members(row));
        Assert.Equal([true, false], row.Pieces.Select(p => p.Together));
        Assert.True(row.TogetherFromStart);
        var apart = row.Pieces[1];
        var going = Assert.Single(apart.Lanes, l => l.Parts.Count == 1);
        Assert.Equal(["ENC", "Human", "MNK"], Of(going.Members));
        Assert.Equal((22, 30, Key("ENC/MNK/PAL")), (going.Parts[0].From, going.Parts[0].To, going.Parts[0].TrioKey));
        var stopped = Assert.Single(apart.Lanes, l => l.Parts.Count == 0);
        Assert.Equal(["CLR"], Of(stopped.Members));
        Assert.Equal(22, stopped.Level);
        var clr = row.Climbs.Single(c => c.Member == "CLR");
        Assert.Equal((ClimbState.Parked, 22, (double?)null), (clr.State, clr.ParkedAt, clr.ToGo));
        Assert.Equal(ClimbState.Now, row.Climbs.Single(c => c.Member == "MNK").State);
        Assert.Equal((ClimbState.Now, 30, 30), (row.State, row.Level, row.To));
        Assert.Equal(row.Climbs.Single(c => c.Member == "MNK").Hours - row.Climbs.Single(c => c.Member == "CLR").Hours,
            row.Pieces[1].Parts[0].Hours, 6);
    }

    [Fact]
    public void AClassPickedUpLaterGoesOnFromWhereItWasSetDownOnTheSameRow()
    {
        var (h, _) = Build(Parting().Concat(Crawl(D(11, 21, 10), "CLR/WAR/ROG", "Human", 22, 30)));
        var row = Assert.Single(h.Rows);
        var apart = row.Pieces[^1];
        Assert.False(apart.Together);
        Assert.Equal(2, apart.Lanes.Count);
        var clr = Assert.Single(apart.Lanes, l => l.Members.Contains("CLR"));
        Assert.Equal([(22, 30, Key("CLR/WAR/ROG"))], clr.Parts.Select(p => (p.From, p.To, p.TrioKey)));
        Assert.Equal((ClimbState.Parked, 30), (row.State, row.Level));
        Assert.Equal(30, row.Climbs.Single(c => c.Member == "CLR").To);
    }

    [Fact]
    public void ALogThatCameLateHasARowFromWhereItFirstSawTheClasses()
    {
        var (h, _) = Build(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Human", 31, 35));
        var row = Assert.Single(h.Rows);
        Assert.Equal((31, 35, true), (row.From, row.To, row.BeforeLog));
        Assert.All(row.Climbs, c => Assert.True(c.BeforeLog));
        Assert.Empty(row.Marks);
    }

    [Fact]
    public void AClassThatReincarnatesAgainStartsANewRowAndTheOldClimbStaysParked()
    {
        var (h, _) = Build(Capped("WAR/DRU/SHM", "SHD/ROG/MNK")
                .Concat(Reincarnate(D(11, 19, 9), "Ogre", "Bard", "Cleric", "Enchanter"))
                .Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Ogre", 1, 10))
                .Concat(Reincarnate(D(11, 20, 9), "Dwarf", "Bard", "Rogue", "Monk"))
                .Concat(Crawl(D(11, 20, 10), "WAR/DRU/BRD", "Dwarf", 1, 5)),
            "WAR/DRU/BRD", 1.5);
        Assert.Equal(2, h.Rows.Count);
        var (first, second) = (h.Rows[0], h.Rows[1]);
        Assert.Equal(["BRD", "Ogre"], Members(first));
        Assert.Equal((1, 10, ClimbState.Parked), (first.From, first.To, first.State));
        Assert.Equal(["BRD", "Dwarf"], Members(second));
        Assert.Equal((1, 5, ClimbState.Now), (second.From, second.To, second.State));
        Assert.Equal((ClimbState.Parked, (double?)null), (first.Climbs.Single(c => c.Member == "BRD").State, first.Climbs.Single(c => c.Member == "BRD").ToGo));
        Assert.True(first.FirstDay < second.FirstDay);
        Assert.Equal(["Ogre", "Dwarf"], h.Events.Select(e => e.Race));
    }

    [Fact]
    public void NewestGoesByTheDateOnTheRowAndFastestPutsTheRowOnNowThenTheOnesAtTheCapThenPartWay()
    {
        var lines = Case34().Concat(Reincarnate(D(11, 25, 9), "Dwarf", "Cleric", "Enchanter", "Monk")).Concat(Crawl(D(11, 25, 10), "CLR/ENC/MNK", "Dwarf", 1, 5)).ToList();
        var (parked, _) = Build(lines);
        var (now, _) = Build(lines, "CLR/ENC/MNK");
        Assert.Equal(2, parked.Rows.Count);
        Assert.Equal(["Dwarf", "Barbarian"], ClassClimbs.Newest(parked.Rows).Select(r => r.Climbs[0].Member));
        Assert.Equal(["Barbarian", "Dwarf"], ClassClimbs.Fastest(parked.Rows).Select(r => r.Climbs[0].Member));
        Assert.Equal([ClimbGroup.AtCap, ClimbGroup.PartWay], ClassClimbs.Fastest(parked.Rows).Select(r => r.Group));
        Assert.Equal(["Dwarf", "Barbarian"], ClassClimbs.Fastest(now.Rows).Select(r => r.Climbs[0].Member));
        Assert.Equal([ClimbGroup.Now, ClimbGroup.AtCap], ClassClimbs.Fastest(now.Rows).Select(r => r.Group));
        Assert.Equal(["Barbarian", "Dwarf"], now.Events.Select(e => e.Race).Where(r => r == "Barbarian" || r == "Dwarf"));
    }

    /// <summary>Report #59 (1.1.2): a class's reincarnation fell between two of its levelings in one relevel, and Home never got past "Reading your history…".</summary>
    [Fact]
    public void AReincarnationBetweenTwoLevelingsOfOneRelevelStillGivesRows()
    {
        // The roster's times are the log's, with the burst's slack; the player's had one inside a relevel. Here the SHM's falls between
        // SHD/SHM/BRD's two levelings (SHM alone 10 to 25, then all three 25 to 38).
        var (e, v) = Play(UsersExample());
        var rs = TrioRelevels.Of(PlayFacts.From(v, e.State), e.State, new TrackerOptions());
        var third = rs[2];
        Assert.Equal(2, third.Levelings.Count(l => l.Members.Contains("SHM")));
        var between = third.Levelings[^1].Start.AddSeconds(-10);
        e.State.Roster.Classes.Values.Single(i => ClassNames.Abbrev(i.Name) == "SHM").Seen.Add(between);

        var h = ClassClimbs.Of(rs, e.State.Roster, null, null);
        var shm = h.Rows.SelectMany(r => r.Climbs).Where(c => c.Member == "SHM").ToList();
        Assert.Equal(2, shm.Count);
        Assert.Equal((1, 25), (shm.Single(c => c.Reincarnated != between).From, shm.Single(c => c.Reincarnated != between).To));
        Assert.Equal((25, 38), (shm.Single(c => c.Reincarnated == between).From, shm.Single(c => c.Reincarnated == between).To));
        Assert.Equal(third.Levelings[^1].ActiveHours, shm.Single(c => c.Reincarnated == between).Hours, 6);
    }

    [Fact]
    public void NoRelevelsIsNoRows()
    {
        var (h, _) = Build(Capped("WAR/DRU/BRD"));
        Assert.Empty(h.Rows);
    }
}
