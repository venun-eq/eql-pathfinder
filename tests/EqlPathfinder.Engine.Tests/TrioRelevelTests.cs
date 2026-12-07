using System.Globalization;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;
using static EqlPathfinder.Engine.Tests.RotationRelevelTests;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/relevel-model.md, the second round (the user, 12-01): classes relevel, trios are how. A relevel is one trio's unbroken
/// leveling: it goes on across sessions while that trio is played, ends when another trio earns XP or its climbers reach the cap of
/// the day, and never resumes. Who earns is design rule 30's first half. A reincarnation is an event: it makes no relevel.
/// Every scenario is real log lines through the engine; a capped class is one a /who showed at 50 before the burst.
/// </summary>
public class TrioRelevelTests
{
    internal static string At(DateTime t, string body) => $"[{t.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {body}";
    internal static DateTime D(int month, int day, int h, int m = 0) => new(2026, month, day, h, m, 0);
    internal static string Key(string trio) => ClassNames.TrioKey(trio);
    internal static string[] Names(IEnumerable<string> m) => m.Order(StringComparer.Ordinal).ToArray();
    internal static string[] Climbers(TrioRelevel r) => Names(r.Climbers.Select(c => c.Member));

    internal static string Who(DateTime t, int level, string trio, string race) => At(t, $"[{level} {trio}] Standin ({race}) ZONE: Cabilis East (cabeast)");

    /// <summary>A /who, then one New Sebilis 4 crawl from <paramref name="from"/> to <paramref name="to"/>, three minutes a level (SharedLevelingTests.RunFrom, any day).</summary>
    internal static IEnumerable<string> Crawl(DateTime t, string trio, string race, int from, int to)
    {
        yield return Who(t, from, trio, race);
        t = t.AddMinutes(1);
        yield return At(t, "You have entered New Sebilis Expedition 4 (Refined).");
        for (int level = from + 1; level <= to; level++)
        {
            t = t.AddSeconds(90);
            yield return At(t, "You gain experience! (50.000%)");
            yield return At(t, "You have slain a froglok krup knight!");
            t = t.AddSeconds(90);
            yield return At(t, "You gain experience! (50.000%)");
            yield return At(t, "You have slain a froglok krup knight!");
            yield return At(t, $"You have gained a level! Welcome to level {level}!");
        }
        t = t.AddMinutes(1);
        yield return At(t, "You have completed the Dungeon Crawl and earned reward loot!");
        t = t.AddMinutes(1);
        yield return At(t, "You have entered Cabilis East.");
    }

    /// <summary>A trio swapped in, into a crawl and out again with no kill: no XP.</summary>
    private static IEnumerable<string> Idle(DateTime t, string trio, string race, int level) =>
    [
        Who(t, level, trio, race),
        At(t.AddMinutes(1), "You have entered New Sebilis Expedition 4 (Refined)."),
        At(t.AddMinutes(3), "You have entered Cabilis East."),
    ];

    internal static IEnumerable<string> Capped(params string[] trios) =>
        trios.Select((trio, k) => Who(D(11, 19, 8, k), 50, trio, "Human"));

    internal static IEnumerable<string> Reincarnate(DateTime t, string race, params string[] classes) =>
        new[] { At(t, Gained("Race", race)) }.Concat(classes.Select(c => At(t, Gained("Class", c))));

    private static List<TrioRelevel> Relevels(IEnumerable<string> lines, IReadOnlyDictionary<string, EnteredCount>? counts = null)
    {
        var (e, v) = Play(lines);
        if (counts != null) e.State.Roster.Apply(counts);
        return TrioRelevels.Of(PlayFacts.From(v, e.State), e.State, new TrackerOptions());
    }

    /// <summary>WAR, DRU, SHM, SHD, ROG, MNK at 50; then an Ogre with BRD, CLR and ENC at 1.</summary>
    private static IEnumerable<string> OgreBurst() =>
        Capped("WAR/DRU/SHM", "SHD/ROG/MNK").Concat(Reincarnate(D(11, 19, 9), "Ogre", "Bard", "Cleric", "Enchanter"));

    [Fact]
    public void AReincarnationTheLogCouldNotCountStillStartsARelevelAtTheShownLevel()
    {
        // All four were seen at the cap, then a /who shows them at 1 with no pair of /who's to count it: nobody is at or below the shown
        // level, so the lowest drop to it (here all four), and the crawl's levels are theirs.
        var lines = new[] { Who(D(11, 19, 8), 50, "WAR/CLR/ROG", "Troll"), Who(D(11, 19, 9), 50, "SHM/DRU/BRD", "Troll") }
            .Concat(Crawl(D(11, 20, 10), "WAR/CLR/ROG", "Troll", 1, 3));
        var r = Assert.Single(Relevels(lines));
        Assert.Equal((1, 3, RelevelEnd.Open), (r.From, r.To, r.Ended));
        Assert.Equal(["CLR", "ROG", "Troll", "WAR"], Climbers(r));
    }

    [Fact]
    public void OneTriosRelevelGoesOnAcrossSessions()
    {
        var rs = Relevels(OgreBurst().Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Ogre", 1, 10)).Concat(Crawl(D(11, 21, 10), "WAR/DRU/BRD", "Ogre", 10, 20)));
        var r = Assert.Single(rs);
        Assert.Equal(Key("WAR/DRU/BRD"), r.TrioKey);
        Assert.Equal((1, 20, false, RelevelEnd.Open), (r.From, r.To, r.Done, r.Ended));
        Assert.Equal(["BRD", "Ogre"], Climbers(r));
        Assert.Equal(2, r.CrawlIds.Count);
    }

    [Fact]
    public void ARelevelEndsWhenAnotherTrioEarnsEvenACappedHelperSwap()
    {
        // DRU 50 out, SHM 50 in: the BRD and the race earn on, but on another trio.
        var rs = Relevels(OgreBurst().Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Ogre", 1, 10)).Concat(Crawl(D(11, 19, 12), "WAR/SHM/BRD", "Ogre", 10, 20)));
        Assert.Equal(2, rs.Count);
        Assert.Equal((Key("WAR/DRU/BRD"), 1, 10, RelevelEnd.OtherTrio, false), (rs[0].TrioKey, rs[0].From, rs[0].To, rs[0].Ended, rs[0].Done));
        Assert.Equal((Key("WAR/SHM/BRD"), 10, 20, RelevelEnd.Open), (rs[1].TrioKey, rs[1].From, rs[1].To, rs[1].Ended));
        Assert.Equal(["BRD", "Ogre"], Climbers(rs[1]));
    }

    [Fact]
    public void TheSameTrioPickedUpAfterAnotherIsANewRelevelAndNeverResumes()
    {
        var rs = Relevels(OgreBurst()
            .Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Ogre", 1, 10))
            .Concat(Crawl(D(11, 19, 11), "SHD/CLR/ROG", "Ogre", 1, 10))      // the CLR alone; the Ogre at 10 helps
            .Concat(Crawl(D(11, 21, 10), "WAR/DRU/BRD", "Ogre", 10, 20)));
        Assert.Equal(3, rs.Count);
        Assert.Equal((1, 10, RelevelEnd.OtherTrio), (rs[0].From, rs[0].To, rs[0].Ended));
        Assert.Equal(["CLR"], Climbers(rs[1]));
        Assert.Equal(Key("WAR/DRU/BRD"), rs[2].TrioKey);
        Assert.Equal((10, 20), (rs[2].From, rs[2].To));
        Assert.True(rs[2].Start > rs[1].End);
        // The ENC reincarnated with them and never played: no relevel names it.
        Assert.DoesNotContain(rs, r => r.Climbers.Any(c => c.Member == "ENC") || r.Helping.Any(h => h.Member == "ENC"));
    }

    [Fact]
    public void AReincarnationIsAnEventAndMakesNoRelevel()
    {
        var (e, v) = Play(OgreBurst().Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Ogre", 1, 10)));
        var rs = TrioRelevels.Of(PlayFacts.From(v, e.State), e.State, new TrackerOptions());
        // One relevel, the trio that leveled; the CLR and ENC reincarnated beside the BRD are in no relevel and hold none open.
        var r = Assert.Single(rs);
        Assert.Equal(["BRD", "Ogre"], Climbers(r));
        Assert.Empty(r.Helping);
        // The reincarnation is still one event of the race and three classes, each rank counted.
        var ev = Assert.Single(Campaign.Events(e.State.Roster), x => x.Race == "Ogre");
        Assert.Equal(["BRD", "CLR", "ENC"], Names(ev.Classes));
        Assert.All(["BRD", "CLR", "ENC"], c => Assert.Equal(1, e.State.Roster.Classes[c].Rank));
    }

    [Fact]
    public void ATrioSwappedInAndOutWithNoXpMakesNoRelevelAndBreaksNone()
    {
        var rs = Relevels(OgreBurst()
            .Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Ogre", 1, 10))
            .Concat(Idle(D(11, 19, 11), "SHD/CLR/ROG", "Ogre", 1))
            .Concat(Crawl(D(11, 19, 12), "WAR/DRU/BRD", "Ogre", 10, 20)));
        var r = Assert.Single(rs);
        Assert.Equal((Key("WAR/DRU/BRD"), 1, 20), (r.TrioKey, r.From, r.To));
    }

    /// <summary>
    /// Case 34 (the user, 12-01): WAR, DRU and BRD with a Barbarian to 1; WAR/CLR/ROG, ENC/DRU/MNK and SHD/WIZ/BRD each take one class 1 to 10,
    /// then WAR/DRU/BRD 10 to 50.
    /// </summary>
    internal static IEnumerable<string> Case34() =>
        Capped("WAR/DRU/BRD", "CLR/ROG/ENC", "MNK/SHD/WIZ")
            .Concat(Reincarnate(D(11, 19, 9), "Barbarian", "Warrior", "Druid", "Bard"))
            .Concat(Crawl(D(11, 19, 10), "WAR/CLR/ROG", "Barbarian", 1, 10))
            .Concat(Crawl(D(11, 19, 11), "ENC/DRU/MNK", "Barbarian", 1, 10))
            .Concat(Crawl(D(11, 19, 12), "SHD/WIZ/BRD", "Barbarian", 1, 10))
            .Concat(Crawl(D(11, 19, 13), "WAR/DRU/BRD", "Barbarian", 10, 50));

    [Fact]
    public void EachClassOneToTenThenTogetherIsFourRelevels()
    {
        var rs = Relevels(Case34());
        Assert.Equal(4, rs.Count);
        Assert.Equal(["Barbarian", "WAR"], Climbers(rs[0]));
        Assert.Equal(["DRU"], Climbers(rs[1]));
        Assert.Equal(["BRD"], Climbers(rs[2]));
        Assert.All(rs.Take(3), r => Assert.Equal((1, 10, RelevelEnd.OtherTrio), (r.From, r.To, r.Ended)));
        Assert.Equal(["BRD", "Barbarian", "DRU", "WAR"], Climbers(rs[3]));
        Assert.Equal((Key("WAR/DRU/BRD"), 10, 50, true, RelevelEnd.Cap), (rs[3].TrioKey, rs[3].From, rs[3].To, rs[3].Done, rs[3].Ended));
    }

    [Fact]
    public void TheRaceHelpsWhileAClassLevelsAloneAndHelpingIsCountedForNobody()
    {
        var rs = Relevels(Case34());
        Assert.Equal(4, rs.Count);
        Assert.Empty(rs[0].Helping);
        Assert.Equal([("Barbarian", 10)], rs[1].Helping.Select(h => (h.Member, h.At)));
        Assert.Equal([("Barbarian", 10)], rs[2].Helping.Select(h => (h.Member, h.At)));
        Assert.Empty(rs[3].Helping);
        // Every crawl is in one relevel, never two: totals across relevels count each once.
        var ids = rs.SelectMany(r => r.CrawlIds).ToList();
        Assert.Equal(4, ids.Count);
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void ClimbersAtDifferentLevelsLevelLowestFirstInOneRelevel()
    {
        // Rule 30's BRD 15, ENC 20, WAR 25 (the Ogre at 25 with the WAR), each brought there on capped SHD/SHM, then BRD/ENC/WAR together.
        var rs = Relevels(Capped("SHD/SHM/CLR", "ROG/MNK/WIZ")
            .Concat(Reincarnate(D(11, 19, 9), "Ogre", "Bard", "Enchanter", "Warrior"))
            .Concat(Crawl(D(11, 19, 10), "WAR/SHD/SHM", "Ogre", 1, 25))
            .Concat(Crawl(D(11, 19, 11, 30), "ENC/SHD/SHM", "Ogre", 1, 20))
            .Concat(Crawl(D(11, 19, 12, 45), "BRD/SHD/SHM", "Ogre", 1, 15))
            .Concat(Crawl(D(11, 19, 14), "BRD/ENC/WAR", "Ogre", 15, 20))
            .Concat(Crawl(D(11, 19, 14, 30), "BRD/ENC/WAR", "Ogre", 20, 25))
            .Concat(Crawl(D(11, 19, 15), "BRD/ENC/WAR", "Ogre", 25, 30)));
        Assert.Equal(4, rs.Count);
        var r = rs[3];
        Assert.Equal((Key("BRD/ENC/WAR"), 15, 30), (r.TrioKey, r.From, r.To));
        Assert.Equal(["BRD 15-20", "BRD,ENC 20-25", "BRD,ENC,Ogre,WAR 25-30"],
            r.Levelings.Select(l => $"{string.Join(",", Names(l.Members))} {l.From}-{l.To}"));
        Assert.Equal([("BRD", 15, 30), ("ENC", 20, 30), ("Ogre", 25, 30), ("WAR", 25, 30)],
            r.Climbers.OrderBy(c => c.Member, StringComparer.Ordinal).Select(c => (c.Member, c.From, c.To)));
        Assert.Empty(r.Helping);
    }

    [Fact]
    public void TheRaceAloneOnThreeCappedClassesIsARelevel()
    {
        // Case 32, the guildmate's rotation's first run: the Iksar 1 to 10 on WAR/CLR/ROG at 50.
        var rs = Relevels(Before().Concat(Rotation(1)));
        var r = Assert.Single(rs, x => x.Start >= Burst);
        Assert.Equal(Key("WAR/CLR/ROG"), r.TrioKey);
        Assert.Equal(["Iksar"], Climbers(r));
        Assert.Equal((1, 10), (r.From, r.To));
    }

    [Fact]
    public void TheRaceClimbsOnWhenTheClimberIsSwappedOutAndANewRaceLevelsFirst()
    {
        // Case 6: the BRD 25 out, a capped ENC in: the Ogre climbs on alone. Case 18: the WAR, DRU, ENC and Ogre reincarnate (a Troll now);
        // back with the BRD at 25, the Troll, WAR and DRU at 1 are lowest and the BRD waits until 25.
        var rs = Relevels(Capped("WAR/DRU/ENC", "SHD/SHM/CLR")
            .Concat(Reincarnate(D(11, 19, 9), "Ogre", "Bard", "Monk", "Wizard"))
            .Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Ogre", 1, 25))
            .Concat(Crawl(D(11, 19, 11, 30), "WAR/DRU/ENC", "Ogre", 25, 50))
            .Concat([At(D(11, 20, 9), Gained("Race", "Troll")), At(D(11, 20, 9), Improved("Class", "Warrior", 2)),
                At(D(11, 20, 9), Improved("Class", "Druid", 2)), At(D(11, 20, 9), Improved("Class", "Enchanter", 2))])
            .Concat(Crawl(D(11, 20, 10), "WAR/DRU/BRD", "Troll", 1, 25))
            .Concat(Crawl(D(11, 20, 11, 30), "WAR/DRU/BRD", "Troll", 25, 30)));
        Assert.Equal(3, rs.Count);
        Assert.Equal((RelevelEnd.OtherTrio, 25), (rs[0].Ended, rs[0].To));
        Assert.Equal((Key("WAR/DRU/ENC"), 25, 50, true), (rs[1].TrioKey, rs[1].From, rs[1].To, rs[1].Done));
        Assert.Equal(["Ogre"], Climbers(rs[1]));
        var back = rs[2];
        Assert.Equal(("Troll", 1, 30), (back.Race, back.From, back.To));
        Assert.Equal(["DRU", "Troll", "WAR"], Names(back.Levelings[0].Members));
        Assert.Equal([("BRD", 25)], back.Levelings[0].Waits.Select(w => (w.Member, w.At)));
        Assert.Equal(["BRD", "DRU", "Troll", "WAR"], Names(back.Levelings[^1].Members));
        Assert.Equal(25, back.Climbers.Single(c => c.Member == "BRD").From);
    }

    /// <summary>WAR and DRU at 50; an Ogre BRD from 1 (MNK and WIZ reincarnated beside it, never played).</summary>
    private static IEnumerable<string> BardBurst() =>
        Capped("WAR/DRU/SHM").Concat(Reincarnate(D(11, 19, 9), "Ogre", "Bard", "Monk", "Wizard"));

    [Fact]
    public void KunarksFiftyToFiftyFiveIsANewRelevelAndTheOneDoneAtFiftyStaysDone()
    {
        var rs = Relevels(BardBurst().Concat(Crawl(D(12, 1, 10), "WAR/DRU/BRD", "Ogre", 1, 50)).Concat(Crawl(D(12, 9, 10), "WAR/DRU/BRD", "Ogre", 50, 52)));
        Assert.Equal(2, rs.Count);
        Assert.Equal((1, 50, true, RelevelEnd.Cap, 50), (rs[0].From, rs[0].To, rs[0].Done, rs[0].Ended, rs[0].Cap));
        Assert.Equal((Key("WAR/DRU/BRD"), 50, 52, false, RelevelEnd.Open, 55), (rs[1].TrioKey, rs[1].From, rs[1].To, rs[1].Done, rs[1].Ended, rs[1].Cap));
        Assert.Equal(["BRD", "DRU", "Ogre", "WAR"], Climbers(rs[1]));
    }

    [Fact]
    public void AClimbGoingOnWhenKunarkOpensEndsAtTheCapOfTheDay()
    {
        // Case 25: the BRD at 45 on 12-07 dings 50 on 12-09, when the cap is 55: still the same relevel, not done.
        var rs = Relevels(BardBurst().Concat(Crawl(D(12, 7, 10), "WAR/DRU/BRD", "Ogre", 1, 45)).Concat(Crawl(D(12, 9, 10), "WAR/DRU/BRD", "Ogre", 45, 52)));
        var r = Assert.Single(rs);
        Assert.Equal((1, 52, false, RelevelEnd.Open, 55), (r.From, r.To, r.Done, r.Ended, r.Cap));
    }

    [Fact]
    public void ALogThatStartsMidClimbHasARelevelFromWhereItFirstSeesIt()
    {
        // Case 22: no reincarnation line, the trio first seen at 30.
        var rs = Relevels(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Human", 30, 35));
        var r = Assert.Single(rs);
        Assert.Equal((Key("WAR/DRU/BRD"), 30, 35, false, RelevelEnd.Open, true), (r.TrioKey, r.From, r.To, r.Done, r.Ended, r.BeforeLog));
    }

    [Fact]
    public void EachRelevelCarriesItsOwnPenalty()
    {
        // Case 28: DRU 3/3 out, SHM 2/3 in.
        var counts = new Dictionary<string, EnteredCount>(StringComparer.OrdinalIgnoreCase)
        {
            ["class:DRU"] = new(3, D(11, 1, 12)),
            ["class:SHM"] = new(2, D(11, 1, 12)),
        };
        var rs = Relevels(OgreBurst().Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Ogre", 1, 10)).Concat(Crawl(D(11, 19, 12), "WAR/SHM/BRD", "Ogre", 10, 20)), counts);
        Assert.Equal(2, rs.Count);
        Assert.Equal((3, 2), (rs[0].Rank, rs[1].Rank));
    }

    [Fact]
    public void AClassPastThreeOfThreeIsCountedFromItsDropToOne()
    {
        // Case 23: WAR, CLR and ROG at 3/3 (said by the log), at 50; the Ogre's 3rd reincarnation is announced, the classes' 4th are not.
        var (e, _) = Play(new[]
            {
                At(D(11, 19, 8), Improved("Class", "Warrior", 3)), At(D(11, 19, 8), Improved("Class", "Cleric", 3)),
                At(D(11, 19, 8), Improved("Class", "Rogue", 3)), At(D(11, 19, 8), Improved("Race", "Ogre", 2)),
                Who(D(11, 19, 20), 50, "WAR/CLR/ROG", "Ogre"),
                At(D(11, 20, 12), Improved("Race", "Ogre", 3)),
            }.Concat(Crawl(D(11, 20, 12, 5), "WAR/CLR/ROG", "Ogre", 1, 3)));
        Assert.Equal([4, 4, 4], new[] { "WAR", "CLR", "ROG" }.Select(c => e.State.Roster.Classes[c].Rank));
        Assert.Equal(3, e.State.Roster.Races["Ogre"].Rank);
    }

    [Fact]
    public void AReincarnationWithNoLineAtAllIsCountedFromTheDropToOne()
    {
        // All four at 3/3: the game says nothing; the loadout at 50 is next seen at 1.
        var (e, _) = Play(new[]
            {
                At(D(11, 19, 8), Improved("Class", "Warrior", 3)), At(D(11, 19, 8), Improved("Class", "Cleric", 3)),
                At(D(11, 19, 8), Improved("Class", "Rogue", 3)), At(D(11, 19, 8), Improved("Race", "Ogre", 3)),
                Who(D(11, 19, 20), 50, "WAR/CLR/ROG", "Ogre"),
            }.Concat(Crawl(D(11, 20, 12, 5), "WAR/CLR/ROG", "Ogre", 1, 3)));
        Assert.Equal([4, 4, 4, 4], new[] { "WAR", "CLR", "ROG" }.Select(c => e.State.Roster.Classes[c].Rank).Append(e.State.Roster.Races["Ogre"].Rank));
    }

    private static IEnumerable<string> LateLog() =>
        new[] { At(D(11, 19, 9), Improved("Class", "Bard", 2)) }.Concat(Crawl(D(11, 19, 10), "SHM/WAR/DRU", "Human", 30, 31));

    [Fact]
    public void AClassPlayedBeforeTheLogHasAnUnsureRankAndOneTheLogStatesIsSure()
    {
        var (e, _) = Play(LateLog());
        var r = e.State.Roster;
        Assert.Equal((0, false), (r.Classes["SHM"].Rank, r.Classes["SHM"].Sure));
        Assert.Equal((2, true), (r.Classes["BRD"].Rank, r.Classes["BRD"].Sure));
    }

    [Fact]
    public void TheThreeOfThreeAnswerIsKeptAndSetsTheRank()
    {
        var (e, _) = Play(LateLog());
        var r = e.State.Roster;
        // The answer is an entered count (decision 8): Yes says 3, No says the log's count.
        var said = D(11, 19, 11);
        r.Apply(new Dictionary<string, EnteredCount>(StringComparer.OrdinalIgnoreCase)
        {
            ["class:SHM"] = r.Answer(r.Classes["SHM"], true, said),
            ["class:DRU"] = r.Answer(r.Classes["DRU"], false, said),
        });
        Assert.Equal((3, true), (r.Classes["SHM"].Rank, r.Classes["SHM"].Sure));
        // "No": the log's count stands, and is no longer asked about.
        Assert.Equal((0, true), (r.Classes["DRU"].Rank, r.Classes["DRU"].Sure));
    }

    /// <summary>One crawl at the cap on a capped trio: kills with XP lines at 50, no levels to come (farming).</summary>
    private static IEnumerable<string> FarmAtTheCap(DateTime t, string trio)
    {
        yield return Who(t, 50, trio, "Human");
        yield return At(t.AddMinutes(1), "You have entered New Sebilis Expedition 4 (Refined).");
        for (int k = 1; k <= 3; k++)
        {
            yield return At(t.AddMinutes(1 + k), "You gain experience! (5.000%)");
            yield return At(t.AddMinutes(1 + k), "You have slain a froglok krup knight!");
        }
        yield return At(t.AddMinutes(6), "You have completed the Dungeon Crawl and earned reward loot!");
        yield return At(t.AddMinutes(7), "You have entered Cabilis East.");
    }

    [Fact]
    public void ARelevelEndsWhenOneOfItsFourReincarnatesBetweenSessions()
    {
        // The capped WAR reincarnates (with a Rogue and a Monk, a Dwarf) after the first session; the same trio back is a new relevel from 1.
        var rs = Relevels(OgreBurst()
            .Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Ogre", 1, 10))
            .Concat(Reincarnate(D(11, 20, 9), "Dwarf", "Warrior", "Rogue", "Monk"))
            .Concat(Crawl(D(11, 20, 10), "WAR/DRU/BRD", "Ogre", 1, 5)));
        Assert.Equal(2, rs.Count);
        Assert.Equal((Key("WAR/DRU/BRD"), 1, 10, RelevelEnd.Reincarnated), (rs[0].TrioKey, rs[0].From, rs[0].To, rs[0].Ended));
        Assert.False(rs[0].Done);
        Assert.Equal((Key("WAR/DRU/BRD"), 1, 5, RelevelEnd.Open), (rs[1].TrioKey, rs[1].From, rs[1].To, rs[1].Ended));
        Assert.Equal(["WAR"], Climbers(rs[1]));
        Assert.True(rs[1].Start > rs[0].End);
    }

    [Fact]
    public void XpEarnedWithNoTrioKnownEndsTheRelevelAndIsInNone()
    {
        var (e, v) = Play(OgreBurst().Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Ogre", 1, 10)));
        // A crawl played on a slot no /who named: it earned XP, but the trio is not known.
        v.Add(new Visit
        {
            Id = "unknown-trio",
            Zone = "New Sebilis Expedition 4 (Refined)",
            BaseZone = "New Sebilis",
            Difficulty = 4,
            Closed = true,
            TrioFrom = "unmet",
            Start = D(11, 19, 12),
            ExitedAt = D(11, 19, 12, 20),
            LastActivity = D(11, 19, 12, 20),
            LevelStart = 10,
            LevelEnd = 12,
            Kills = 6,
            PercentKills = 6,
            KillPercent = 200,
        });
        var rs = TrioRelevels.Of(PlayFacts.From(v, e.State), e.State, new TrackerOptions());
        var r = Assert.Single(rs);
        Assert.Equal((1, 10, RelevelEnd.UnknownTrio), (r.From, r.To, r.Ended));
        Assert.DoesNotContain("unknown-trio", r.CrawlIds);
    }

    [Fact]
    public void PlayAtTheCapByAnotherTrioIsFarmingAndEndsNothing()
    {
        // The user's to confirm (decision 3): SHD/SHM/CLR at 50 kill at the cap between two sessions of one trio, which stays one relevel.
        var rs = Relevels(OgreBurst().Concat(Capped("SHD/SHM/CLR"))
            .Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Ogre", 1, 10))
            .Concat(FarmAtTheCap(D(11, 19, 11), "SHD/SHM/CLR"))
            .Concat(Crawl(D(11, 19, 12), "WAR/DRU/BRD", "Ogre", 10, 20)));
        var r = Assert.Single(rs);
        Assert.Equal((Key("WAR/DRU/BRD"), 1, 20, RelevelEnd.Open), (r.TrioKey, r.From, r.To, r.Ended));
        Assert.Equal(2, r.CrawlIds.Count);
    }

    [Fact]
    public void AVeteransWarBesideAFreshBardIsCappedHelpNotAClimber()
    {
        // The log never saw the WAR or DRU (played before it began); the BRD reincarnated in it, at 1: the shown level 1 is the BRD's.
        var rs = Relevels(Reincarnate(D(11, 19, 9), "Ogre", "Bard", "Cleric", "Enchanter")
            .Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Ogre", 1, 10)));
        var r = Assert.Single(rs);
        Assert.Equal(["BRD", "Ogre"], Climbers(r));
        Assert.Empty(r.Helping);
        Assert.False(r.BeforeLog);
        Assert.Equal((1, 10), (r.From, r.To));
    }

    private static List<MemberState> Members(IEnumerable<string> lines, IReadOnlyList<FieldStretch>? field = null)
    {
        var (e, v) = Play(lines);
        return TrioRelevels.Members(PlayFacts.From(v, e.State), e.State, new TrackerOptions(), field);
    }

    [Fact]
    public void MembersSayEachClassAndRacesLevelRankAndWhereItLastEarned()
    {
        var m = Members(OgreBurst().Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Ogre", 1, 10))).ToDictionary(x => x.Member);
        Assert.Equal(["BRD", "CLR", "DRU", "ENC", "Human", "MNK", "Ogre", "ROG", "SHD", "SHM", "WAR"], m.Keys.Order(StringComparer.Ordinal).ToArray());
        var brd = m["BRD"];
        Assert.Equal((false, 10, 1, true, D(11, 19, 9)), (brd.IsRace, brd.Level, brd.Rank, brd.Sure, brd.Reincarnated));
        Assert.Equal(Key("WAR/DRU/BRD"), brd.LastTrio);
        Assert.Equal(D(11, 19, 0), brd.LastEarned!.Value.Date);
        Assert.True(m["Ogre"].IsRace);
        Assert.Equal((10, Key("WAR/DRU/BRD")), (m["Ogre"].Level, m["Ogre"].LastTrio));
        // Reincarnated beside them, never played: at 1, not leveled since it reincarnated.
        Assert.Equal((1, (string?)null, (DateTime?)null), (m["CLR"].Level, m["CLR"].LastTrio, m["CLR"].LastEarned));
        // Capped help earned nothing: at the cap, never leveled in the log.
        Assert.Equal((50, (string?)null), (m["WAR"].Level, m["WAR"].LastTrio));
    }

    [Fact]
    public void AReincarnationAfterTheLastEarningMakesAMemberNotLeveledSinceItReincarnated()
    {
        var m = Members(OgreBurst().Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Ogre", 1, 10))
            .Concat(Reincarnate(D(11, 22, 9), "Ogre", "Bard"))).ToDictionary(x => x.Member);
        Assert.Equal((1, (string?)null, D(11, 22, 9)), (m["BRD"].Level, m["BRD"].LastTrio, m["BRD"].Reincarnated));
        Assert.Equal((1, (string?)null, 2), (m["Ogre"].Level, m["Ogre"].LastTrio, m["Ogre"].Rank));
    }

    [Fact]
    public void AnOpenWorldHuntNearACrawlJoinsThatTriosRelevelAndOneAtTheCapDoesNot()
    {
        var lines = OgreBurst().Concat(Crawl(D(11, 19, 10), "WAR/DRU/BRD", "Ogre", 1, 10)).ToList();
        var (e, v) = Play(lines);
        var o = new TrackerOptions();
        FieldStretch Hunt(DateTime at, int level, int? end) => new(at, at.AddMinutes(20), 20, end is { } z ? z - level : 0, 40, 0, "The Ruins of Old Guk", level, end, null, 0, 40);
        List<TrioRelevel> With(params FieldStretch[] f) => TrioRelevels.Of(PlayFacts.From(v, e.State), e.State, o, f);
        int crawlKills = v.Sum(x => x.Kills);

        var r = Assert.Single(With(Hunt(D(11, 19, 12), 10, 11)));
        Assert.Equal((Key("WAR/DRU/BRD"), 1, 11, crawlKills + 40), (r.TrioKey, r.From, r.To, r.Kills));
        Assert.Equal(["BRD", "Ogre"], Climbers(r));
        // At the cap the hunt is farming, and a day away from any crawl it has no trio: neither joins.
        Assert.Equal(crawlKills, Assert.Single(With(Hunt(D(11, 19, 12), 50, 50))).Kills);
        Assert.Equal(crawlKills, Assert.Single(With(Hunt(D(11, 21, 12), 10, 11))).Kills);
    }
}
