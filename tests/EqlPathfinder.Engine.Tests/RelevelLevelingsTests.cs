using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;
using static EqlPathfinder.Engine.Tests.RotationRelevelTests;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/relevel-levelings.md: a relevel's levelings by design rule 30 (the lowest member or members earn the XP, capped
/// help is "on", the rest wait), each member's level and lives, and each loadout's pace, from the guildmate's rotation.
/// </summary>
public class RelevelLevelingsTests
{
    private static List<Journey> Burst4(IEnumerable<string> lines, DateTime? at = null)
    {
        var (e, v) = Play(lines);
        return Journeys.Build(v, e.State, new TrackerOptions()).Where(j => j.Reincarnated == (at ?? RotationRelevelTests.Burst)).OrderBy(j => j.Start).ToList();
    }

    private static string[] Names(IEnumerable<string> m) => m.Order(StringComparer.Ordinal).ToArray();

    [Fact]
    public void TheRotationsLevelingsFollowRule30()
    {
        var js = Burst4(Before().Concat(Rotation()));
        Assert.Equal(4, js.Count);
        var l = js.Select(j => Assert.Single(j.Levelings)).ToList();
        // Run 1: the race alone on three capped classes.
        Assert.Equal(["Iksar"], l[0].Members);
        Assert.Equal(["CLR", "ROG", "WAR"], Names(l[0].On));
        Assert.Empty(l[0].Waits);
        Assert.Equal((1, 10), (l[0].From, l[0].To));
        // Run 2: SHD at 1 on CLR and ROG; the race waits at 10.
        Assert.Equal(["SHD"], l[1].Members);
        Assert.Equal(["CLR", "ROG"], Names(l[1].On));
        Assert.Equal([("Iksar", 10)], l[1].Waits.Select(w => (w.Member, w.At)));
        // Run 3: SHM; the race and SHD wait at 10.
        Assert.Equal(["SHM"], l[2].Members);
        Assert.Equal(["ROG"], l[2].On);
        Assert.Equal([("Iksar", 10), ("SHD", 10)], l[2].Waits.Select(w => (w.Member, w.At)).OrderBy(w => w.Member, StringComparer.Ordinal));
        // Run 4: WIZ beside SHD and SHM at 10: nobody capped to help.
        Assert.Equal(["WIZ"], l[3].Members);
        Assert.Empty(l[3].On);
        Assert.Equal(3, l[3].Waits.Count);
        Assert.All(l, x => Assert.Equal(1, x.From));
    }

    [Fact]
    public void TwoMembersAtTheSameLevelLevelTogether()
    {
        // After the race's run, SHD and SHM are both at 1 beside ROG: both are lowest, both level.
        var js = Burst4(Before().Concat(Rotation(1)).Concat(Run(20, 13, 5, "SHD/SHM/ROG", "Iksar")));
        var l = Assert.Single(js.Last().Levelings);
        Assert.Equal(["SHD", "SHM"], Names(l.Members));
        Assert.Equal(["ROG"], l.On);
        Assert.Equal([("Iksar", 10)], l.Waits.Select(w => (w.Member, w.At)));
    }

    [Fact]
    public void AnOrdinaryRelevelIsOneLeveling()
    {
        var lines = Before().Take(4).Concat(Run(19, 10, 5, "WAR/CLR/ROG", "Ogre", 50)).Concat(Before().Skip(4));
        var j = Assert.Single(Burst4(lines, new DateTime(2026, 11, 19, 10, 0, 0)));
        var l = Assert.Single(j.Levelings);
        Assert.Equal(["CLR", "Ogre", "ROG", "WAR"], Names(l.Members));
        Assert.Empty(l.On);
        Assert.Empty(l.Waits);
        Assert.Equal((1, 50), (l.From, l.To));
        Assert.Equal(j.ActiveHours, l.ActiveHours, 6);
    }

    [Fact]
    public void LevelingsAddUpToTheirJourney()
    {
        var js = Burst4(Before().Concat(Rotation()));
        foreach (var j in js)
        {
            Assert.Equal(j.ActiveHours, j.Levelings.Sum(l => l.ActiveHours), 6);
            Assert.Equal(j.Levels, j.Levelings.Sum(l => l.Levels), 6);
            Assert.Equal(j.CrawlIds.Order(), j.Levelings.SelectMany(l => l.CrawlIds).Order());
            Assert.Equal(j.Crawls, j.Levelings.Sum(l => l.Legs.Sum(g => g.Crawls)));
        }
    }

    [Fact]
    public void EachMemberHasItsLevelAndHours()
    {
        var js = Burst4(Before().Concat(Rotation(3)));
        // Every journey of the burst carries the burst's four members, as they stand after all of its play.
        foreach (var j in js) Assert.Equal(["Iksar", "SHD", "SHM", "WIZ"], j.Lives.Select(x => x.Member).Order(StringComparer.Ordinal));
        var lives = js[0].Lives.ToDictionary(x => x.Member);
        Assert.True(lives["Iksar"].IsRace);
        Assert.False(lives["SHD"].IsRace);
        Assert.Equal([10, 10, 10, 1], new[] { "Iksar", "SHD", "SHM", "WIZ" }.Select(m => lives[m].Level));
        foreach (var m in new[] { "Iksar", "SHD", "SHM" }) Assert.Equal(28 / 60.0, lives[m].Hours, 1);
        Assert.Equal(0, lives["WIZ"].Hours);
        Assert.Equal(RotationRelevelTests.Burst, lives["SHD"].Reincarnated);
    }

    [Fact]
    public void AMembersEarlierLivesAreListed()
    {
        // Ogre with WAR, CLR and ROG reincarnates on 11-19, plays 1 to 50, and again on 11-21, 1 to 10.
        var lines = Before().Take(4).Concat(Run(19, 10, 5, "WAR/CLR/ROG", "Ogre", 50)).Concat(Before().Skip(4))
            .Concat(OgreAgain(21)).Concat(Run(21, 12, 5, "WAR/CLR/ROG", "Ogre"));
        var j = Assert.Single(Burst4(lines, new DateTime(2026, 11, 21, 12, 0, 0)));
        var ogre = j.Lives.Single(x => x.Member == "Ogre");
        Assert.Equal(10, ogre.Level);
        var before = Assert.Single(ogre.Earlier);
        Assert.Equal(new DateTime(2026, 11, 19, 10, 0, 0), before.Reincarnated);
        Assert.Equal(50, before.Level);
        Assert.True(before.Hours > 2);
        Assert.Empty(before.Earlier);
        Assert.Equal(4, j.Lives.Count(x => x.Earlier.Count == 1));
    }

    [Fact]
    public void AMemberWhoCatchesUpCarriesOnWithTheOthers()
    {
        // Run 3 takes SHM from 1 to 20: at 10 it meets SHD and Iksar, and the three level on together.
        var js = Burst4(Before().Concat(Rotation(2)).Concat(Run(20, 14, 5, "SHD/SHM/ROG", "Iksar", 20)));
        var l = Assert.Single(js.Last().Levelings);
        Assert.Equal(["Iksar", "SHD", "SHM"], Names(l.Members));
        var lives = js.Last().Lives.ToDictionary(x => x.Member);
        Assert.Equal([20, 20, 20, 1], new[] { "Iksar", "SHD", "SHM", "WIZ" }.Select(m => lives[m].Level));
    }

    [Fact]
    public void ThreeLivesEachListTheEarlierOnesOnly()
    {
        var third = new[]
        {
            L(22, "12:00:00", Improved("Race", "Ogre", 3)), L(22, "12:00:00", Improved("Class", "Warrior", 3)),
            L(22, "12:00:00", Improved("Class", "Cleric", 3)), L(22, "12:00:00", Improved("Class", "Rogue", 3)),
        };
        var lines = Before().Take(4).Concat(Run(19, 10, 5, "WAR/CLR/ROG", "Ogre", 50)).Concat(Before().Skip(4))
            .Concat(OgreAgain(21)).Concat(Run(21, 12, 5, "WAR/CLR/ROG", "Ogre")).Concat(third).Concat(Run(22, 12, 5, "WAR/CLR/ROG", "Ogre"));
        var j = Assert.Single(Burst4(lines, new DateTime(2026, 11, 22, 12, 0, 0)));
        var ogre = j.Lives.Single(x => x.Member == "Ogre");
        Assert.Equal(2, ogre.Earlier.Count);
        Assert.Equal([new DateTime(2026, 11, 21, 12, 0, 0), new DateTime(2026, 11, 19, 10, 0, 0)], ogre.Earlier.Select(x => x.Reincarnated));
        Assert.All(ogre.Earlier, x => Assert.Empty(x.Earlier));
    }

    private static List<VisitStats> RowsWithSpeeds(List<Visit> visits, TrackerOptions o) => visits.Where(v => v.Difficulty != null)
        .Select(v => VisitStats.From(v, v.EndTime, o) with { KillSpeed = v.Start.Hour == 12 ? 0.5 : 1.5 }).OrderByDescending(v => v.Start).ToList();

    [Fact]
    public void AStopNeverJoinsTwoLoadouts()
    {
        var (e, visits) = Play(Before().Concat(Rotation()));
        var o = new TrackerOptions();
        var js = Journeys.Build(visits, e.State, o);
        var rows = RowsWithSpeeds(visits, o);
        Stretches.Assign(rows, js, 50);
        // Without the split the four crawls at one place are one stop, and the race's slow run blends with the classes' quick ones.
        Assert.All(rows.Where(r => r.Start.Hour == 12), r => Assert.Equal(0.5, r.StopPace!.Speed));
        Assert.All(rows.Where(r => r.Start.Hour != 12), r => Assert.Equal(1.5, r.StopPace!.Speed));
    }

    [Fact]
    public void AStretchKeepsEachLoadoutsPace()
    {
        var (e, visits) = Play(Before().Concat(Rotation()));
        var o = new TrackerOptions();
        var js = Journeys.Build(visits, e.State, o);
        var rows = RowsWithSpeeds(visits, o);
        var st = Assert.Single(Stretches.Assign(rows, js, 50));
        var each = Assert.IsAssignableFrom<IReadOnlyList<LoadoutPace>>(st.Loadouts);
        Assert.Equal(4, each.Count);
        Assert.Equal(4, each.Select(x => x.Relevel).Distinct().Count());
        Assert.Equal(new double?[] { 0.5, 1.5, 1.5, 1.5 }, each.OrderBy(x => x.Relevel).Select(x => x.KillPace.Speed));
        Assert.All(each, x => Assert.Equal(1, x.Crawls));
        // One crawl a loadout: no old and new levels/h of one kind to compare.
        Assert.Null(st.OldLevelsPerHour);
        Assert.Null(st.PerLevelPercent);
    }

    [Fact]
    public void AnOrdinaryStretchHasNoLoadoutList()
    {
        var (e, visits) = Play(Before().Concat(Run(20, 12, 5, "WAR/CLR/ROG", "Iksar", 50)));
        var o = new TrackerOptions();
        var js = Journeys.Build(visits, e.State, o);
        var rows = visits.Where(v => v.Difficulty != null).Select(v => VisitStats.From(v, v.EndTime, o)).OrderByDescending(v => v.Start).ToList();
        Assert.Null(Assert.Single(Stretches.Assign(rows, js, 50)).Loadouts);
    }
}
