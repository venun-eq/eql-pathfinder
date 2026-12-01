using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Sharing;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// A guildmate's loop (11-29, docs/specs/rotation-relevels.md): reincarnate a race and three classes, play the new race
/// with three classes at the cap from 1 to 10 in New Sebilis 4, then swap the three reincarnated classes in one at a time
/// and play each from 1 to 10 again. The game gives a kill's XP to the lowest-level member or members of the trio, and
/// the shown level is the lowest of them, so each run levels one new member. The eqlog shows the burst, the /who after
/// each swap and the dings: no line at a swap. These tests hold the game's mechanics and the hours, not whether a swap
/// is a relevel of its own (an open question).
/// </summary>
public class RotationRelevelTests
{
    private sealed class Sink : ITrackerSink
    {
        public List<Visit> Closed { get; } = new();
        public void OnVisitClosed(Visit v) => Closed.Add(v);
    }

    private static readonly string[] Days = ["", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "",
        "Thu", "Fri", "Sat", "Sun"];   // Nov 19 to 22, 2026

    internal static string L(int day, string hms, string body) => $"[{Days[day]} Nov {day} {hms} 2026] {body}";

    internal static string Gained(string kind, string name) => $"You have gained the ability \"{kind} Reincarnation: {name}\" at a cost of 0 ability points.";
    internal static string Improved(string kind, string name, int rank) => $"You have improved {kind} Reincarnation: {name} {rank} at a cost of 0 ability points.";

    /// <summary>A /who in Cabilis, then one New Sebilis 4 crawl from level 1 to 10 starting at <paramref name="h"/>:<paramref name="m"/>, three minutes a level.</summary>
    internal static IEnumerable<string> Run(int day, int h, int m, string trio, string race, int top = 10)
    {
        var t = new DateTime(2026, 11, day, h, m, 0);
        string At(DateTime x) => x.ToString("HH:mm:ss");
        yield return L(day, At(t), $"[1 {trio}] Standin ({race}) ZONE: Cabilis East (cabeast)");
        t = t.AddMinutes(1);
        yield return L(day, At(t), "You have entered New Sebilis Expedition 4 (Refined).");
        for (int level = 2; level <= top; level++)
        {
            // Two kills a level, half a bar each: the second one dings.
            t = t.AddSeconds(90);
            yield return L(day, At(t), "You gain experience! (50.000%)");
            yield return L(day, At(t), "You have slain a froglok krup knight!");
            t = t.AddSeconds(90);
            yield return L(day, At(t), "You gain experience! (50.000%)");
            yield return L(day, At(t), "You have slain a froglok krup knight!");
            yield return L(day, At(t), $"You have gained a level! Welcome to level {level}!");
        }
        t = t.AddMinutes(1);
        yield return L(day, At(t), "You have completed the Dungeon Crawl and earned reward loot!");
        t = t.AddMinutes(1);
        yield return L(day, At(t), "You have entered Cabilis East.");
    }

    /// <summary>Two finished trios at 50 (the /who shows them there), then the burst: Iksar with SHD, SHM and WIZ.</summary>
    internal static IEnumerable<string> Before() =>
    [
        L(19, "10:00:00", Gained("Race", "Ogre")),
        L(19, "10:00:00", Gained("Class", "Warrior")),
        L(19, "10:00:00", Gained("Class", "Cleric")),
        L(19, "10:00:00", Gained("Class", "Rogue")),
        L(19, "20:00:00", "[50 WAR/CLR/ROG] Standin (Ogre) ZONE: Cabilis East (cabeast)"),
        L(19, "21:00:00", "[50 SHD/SHM/WIZ] Standin (Ogre) ZONE: Cabilis East (cabeast)"),
        L(20, "12:00:00", Gained("Race", "Iksar")),
        L(20, "12:00:00", Gained("Class", "Shadow Knight")),
        L(20, "12:00:00", Gained("Class", "Shaman")),
        L(20, "12:00:00", Gained("Class", "Wizard")),
    ];

    internal static readonly DateTime Burst = new(2026, 11, 20, 12, 0, 0);

    /// <summary>Run 1: Iksar on WAR/CLR/ROG. Runs 2 to 4: SHD, then SHM, then WIZ swapped in.</summary>
    internal static IEnumerable<string> Rotation(int runs = 4)
    {
        string[] trios = ["WAR/CLR/ROG", "SHD/CLR/ROG", "SHD/SHM/ROG", "SHD/SHM/WIZ"];
        return Enumerable.Range(0, runs).SelectMany(k => Run(20, 12 + k, 5, trios[k], "Iksar"));
    }

    internal static (PathfinderEngine e, List<Visit> visits) Play(IEnumerable<string> lines)
    {
        var s = new Sink();
        var e = new PathfinderEngine("Standin", new TrackerOptions(), s);
        foreach (var l in lines) e.ProcessLine(l);
        e.Flush();
        var visits = new List<Visit>(s.Closed);
        if (e.State.Current is { } cur && !visits.Contains(cur)) visits.Add(cur);
        if (e.State.Left is { } left && !visits.Contains(left)) visits.Add(left);   // an instance you stepped out of, still open
        return (e, visits);
    }

    private static int? LevelOf(PathfinderEngine e, string cls) => e.State.Roster.Classes.GetValueOrDefault(cls)?.Level;

    [Fact]
    public void TheNewRaceLevelsAloneOnThreeClassesAtTheCap()
    {
        var (e, _) = Play(Before().Concat(Rotation(1)));
        var r = e.State.Roster;
        Assert.Equal(10, r.Races["Iksar"].Level);
        Assert.Equal([1, 1, 1], new[] { "SHD", "SHM", "WIZ" }.Select(c => LevelOf(e, c)));
        Assert.Equal([50, 50, 50], new[] { "WAR", "CLR", "ROG" }.Select(c => LevelOf(e, c)));
    }

    [Fact]
    public void ALevelOneClassSwappedInLevelsWhileTheOtherReincarnatedClassesStayAtOne()
    {
        var (e, _) = Play(Before().Concat(Rotation(2)));
        Assert.Equal(10, LevelOf(e, "SHD"));
        Assert.Equal([1, 1], new[] { "SHM", "WIZ" }.Select(c => LevelOf(e, c)));
        Assert.Equal(10, e.State.Roster.Races["Iksar"].Level);
        Assert.Equal([50, 50], new[] { "CLR", "ROG" }.Select(c => LevelOf(e, c)));
    }

    [Fact]
    public void EachReincarnatedMemberShowsItsOwnLevelAfterTheRotation()
    {
        var (e, _) = Play(Before().Concat(Rotation()));
        Assert.Equal([10, 10, 10], new[] { "SHD", "SHM", "WIZ" }.Select(c => LevelOf(e, c)));
        Assert.Equal(10, e.State.Roster.Races["Iksar"].Level);
        Assert.Equal([50, 50, 50], new[] { "WAR", "CLR", "ROG" }.Select(c => LevelOf(e, c)));
    }

    [Fact]
    public void TheRotationIsOneReincarnationInTheCampaign()
    {
        var (e, _) = Play(Before().Concat(Rotation()));
        var ev = Campaign.Events(e.State.Roster).Where(x => x.At >= Burst).ToList();
        var one = Assert.Single(ev);
        Assert.Equal("Iksar", one.Race);
        Assert.Equal(1, e.State.Roster.Classes["SHD"].Rank);
        Assert.Equal(1, e.State.Roster.Races["Iksar"].Rank);
    }

    [Fact]
    public void EveryRunsHoursAndLevelsCountForTheReincarnation()
    {
        // Four crawls of 28 minutes, each 1 to 10. Today the first (the race's, on three classes at the cap) has no journey.
        var (e, visits) = Play(Before().Concat(Rotation()));
        Assert.Equal(4, visits.Count(v => v.Difficulty == 4));
        var o = new TrackerOptions();
        var js = Journeys.Build(visits, e.State, o).Where(j => j.Reincarnated >= Burst).ToList();
        Assert.Equal(4 * 9, js.Sum(j => j.Levels), 3);
        Assert.Equal(4 * 28 / 60.0, js.Sum(j => j.ActiveHours), 1);
        Assert.Equal(new DateTime(2026, 11, 20, 12, 6, 0), js.Min(j => j.Start));
    }

    [Fact]
    public void EachRunsCrawlSitsUnderThisReincarnationInVisits()
    {
        // History's Visits: no crawl after the burst reads "Leveling outside a relevel", and each sits under a relevel
        // reincarnated at the burst.
        var (e, visits) = Play(Before().Concat(Rotation()));
        var o = new TrackerOptions();
        var js = Journeys.Build(visits, e.State, o);
        var oldestFirst = js.OrderBy(j => j.Start).ToList();
        var rows = visits.Where(v => v.Difficulty != null).Select(v => VisitStats.From(v, v.EndTime, o)).OrderByDescending(v => v.Start).ToList();
        var stretches = Stretches.Assign(rows, js, 50);
        foreach (var row in rows)
        {
            var st = stretches.Single(s => s.Id == row.Stretch);
            Assert.True(st.Kind == "relevel", $"the crawl at {row.Start:HH:mm} reads as \"{st.Kind}\"");
            Assert.Equal(Burst, oldestFirst[st.Relevel!.Value].Reincarnated);
        }
    }

    [Fact]
    public void ANewReincarnationsCrawlsAreNotTakenByTheLastOnesOpenRelevel()
    {
        // Gbak: "the data doesnt know its a new reincarnation". The last rotation's relevels end at 10, never at the cap,
        // so they stay open. The next day's reincarnation (Ogre with WAR, CLR and ROG, back from 50) plays 1 to 10:
        // its crawl belongs under its own reincarnation, not the oldest open one.
        var next = new DateTime(2026, 11, 21, 12, 0, 0);
        var (e, visits) = Play(Before().Concat(Rotation()).Concat(
        [
            L(21, "12:00:00", Improved("Race", "Ogre", 2)),
            L(21, "12:00:00", Improved("Class", "Warrior", 2)),
            L(21, "12:00:00", Improved("Class", "Cleric", 2)),
            L(21, "12:00:00", Improved("Class", "Rogue", 2)),
        ]).Concat(Run(21, 12, 5, "WAR/CLR/ROG", "Ogre")));
        var o = new TrackerOptions();
        var js = Journeys.Build(visits, e.State, o);
        Assert.Contains(js, j => j.Reincarnated == next && j.TrioKey == "CLR/ROG/WAR");
        var oldestFirst = js.OrderBy(j => j.Start).ToList();
        var rows = visits.Where(v => v.Difficulty != null).Select(v => VisitStats.From(v, v.EndTime, o)).OrderByDescending(v => v.Start).ToList();
        var stretches = Stretches.Assign(rows, js, 50);
        var last = stretches.Single(s => s.Id == rows[0].Stretch);
        Assert.Equal("relevel", last.Kind);
        Assert.Equal(next, oldestFirst[last.Relevel!.Value].Reincarnated);
    }

    /// <summary>A second reincarnation of Ogre with WAR, CLR and ROG on <paramref name="day"/> at noon.</summary>
    internal static IEnumerable<string> OgreAgain(int day) =>
    [
        L(day, "12:00:00", Improved("Race", "Ogre", 2)),
        L(day, "12:00:00", Improved("Class", "Warrior", 2)),
        L(day, "12:00:00", Improved("Class", "Cleric", 2)),
        L(day, "12:00:00", Improved("Class", "Rogue", 2)),
    ];

    [Fact]
    public void TheRotationIsOneRelevelNumberWithFourJourneys()
    {
        var (e, visits) = Play(Before().Concat(Rotation()));
        var js = Journeys.Build(visits, e.State, new TrackerOptions());
        var all = Relevels.Of(e.State.Roster, js, 50);
        var rows = all.Where(r => r.EventAt == Burst).ToList();
        Assert.Equal(4, rows.Count);
        Assert.Single(rows.Select(r => r.Number).Distinct());
        Assert.Equal(4, rows.Select(r => r.JourneyIndex).Distinct().Count());
        // History counts reincarnations as the Campaign does: the rotation takes one place.
        Assert.Equal(all.Select(r => r.Number).Distinct().Count(), all.Max(r => r.Number));
    }

    [Fact]
    public void VisitsHasOneStretchForTheRotationsFourCrawls()
    {
        var (e, visits) = Play(Before().Concat(Rotation()));
        var o = new TrackerOptions();
        var js = Journeys.Build(visits, e.State, o);
        var rows = visits.Where(v => v.Difficulty != null).Select(v => VisitStats.From(v, v.EndTime, o)).OrderByDescending(v => v.Start).ToList();
        var stretches = Stretches.Assign(rows, js, 50);
        Assert.Equal(4, rows.Count);
        Assert.Single(rows.Select(r => r.Stretch).Distinct());
        Assert.Single(stretches);
    }

    [Fact]
    public void TheRotationsHeaderReadsTheRacesRunsRankAndTheGamesClassOrder()
    {
        var (e, visits) = Play(Before().Concat(Rotation()));
        var o = new TrackerOptions();
        var js = Journeys.Build(visits, e.State, o);
        var rows = visits.Where(v => v.Difficulty != null).Select(v => VisitStats.From(v, v.EndTime, o)).OrderByDescending(v => v.Start).ToList();
        var st = Assert.Single(Stretches.Assign(rows, js, 50));
        Assert.Equal("Relevel 1 · Iksar · SHD/SHM/WIZ", st.Title);
        Assert.DoesNotContain("Â", st.Title);
        Assert.Equal(js.OrderBy(j => j.Start).First().Rank, st.Rank);
        Assert.Equal(js.All(j => j.Done), st.Done);
    }

    [Fact]
    public void AnOrdinaryRelevelsHeaderIsItsNumberAndTrio()
    {
        var (e, visits) = Play(Before().Concat(Run(20, 12, 5, "WAR/CLR/ROG", "Iksar", 50)));
        var o = new TrackerOptions();
        var js = Journeys.Build(visits, e.State, o);
        var rows = visits.Where(v => v.Difficulty != null).Select(v => VisitStats.From(v, v.EndTime, o)).OrderByDescending(v => v.Start).ToList();
        var st = Assert.Single(Stretches.Assign(rows, js, 50));
        Assert.Matches(@"^Relevel \d+ · WAR/CLR/ROG$", st.Title);
    }

    [Fact]
    public void ASwapBackToALevelFiftyClassStaysUnderTheBurst()
    {
        // WAR, still at 50, is swapped back in beside the two classes at 10: the run is the burst's, not a relevel of its own.
        var back = new[]
        {
            L(20, "17:00:00", "[10 WAR/SHM/WIZ] Standin (Iksar) ZONE: Cabilis East (cabeast)"),
            L(20, "17:01:00", "You have entered New Sebilis Expedition 4 (Refined)."),
            L(20, "17:03:00", "You gain experience! (10.000%)"),
            L(20, "17:03:00", "You have slain a froglok krup knight!"),
            L(20, "17:05:00", "You have entered Cabilis East."),
        };
        var (e, visits) = Play(Before().Concat(Rotation()).Concat(back));
        var js = Journeys.Build(visits, e.State, new TrackerOptions());
        Assert.All(js.Where(j => j.Start >= Burst), j => Assert.Equal(Burst, j.Reincarnated));
    }

    [Fact]
    public void AClassLeftAtOneBesideTwoCappedClassesOfANewerReincarnationSitsUnderItsOwn()
    {
        // 11-21: Ogre with WAR, CLR and ROG reincarnates and is back at 50. 11-22: SHM, still at 1 from the 11-20 burst, is
        // swapped in beside CLR and ROG: the crawl is the 11-20 reincarnation's, not 11-21's.
        var (e, visits) = Play(Before().Concat(Rotation(1)).Concat(OgreAgain(21)).Concat(
        [
            L(21, "20:00:00", "[50 WAR/CLR/ROG] Standin (Ogre) ZONE: Cabilis East (cabeast)"),
        ]).Concat(Run(22, 12, 5, "SHM/CLR/ROG", "Iksar")));
        var js = Journeys.Build(visits, e.State, new TrackerOptions());
        Assert.Contains(js, j => j.TrioKey == "CLR/ROG/SHM" && j.Reincarnated == Burst);
        Assert.DoesNotContain(js, j => j.TrioKey == "CLR/ROG/SHM" && j.Reincarnated > Burst);
    }

    [Fact]
    public void AFinishedRelevelsCrawlAfterALaterReincarnationStaysOutsideIt()
    {
        // The race levels alone 1 to 50 (done). A day later, after the next reincarnation, a crawl at 50 on the finished loadout.
        var (e, visits) = Play(Before().Concat(Run(20, 12, 5, "WAR/CLR/ROG", "Iksar", 50)).Concat(OgreAgain(21)).Concat(
        [
            L(21, "15:00:00", "[50 SHD/SHM/WIZ] Standin (Iksar) ZONE: Cabilis East (cabeast)"),
            L(21, "15:06:00", "You have entered New Sebilis Expedition 4 (Refined)."),
            L(21, "15:08:00", "You gain experience!"),
            L(21, "15:08:00", "You have slain a froglok krup knight!"),
            L(21, "15:30:00", "You have entered Cabilis East."),
        ]));
        var o = new TrackerOptions();
        var js = Journeys.Build(visits, e.State, o);
        var done = Assert.Single(js, j => j.Done && j.Reincarnated == Burst);
        var rows = visits.Where(v => v.Difficulty != null).Select(v => VisitStats.From(v, v.EndTime, o)).OrderByDescending(v => v.Start).ToList();
        var stretches = Stretches.Assign(rows, js, 50);
        var late = rows[0];
        Assert.Equal(new DateTime(2026, 11, 21, 15, 6, 0), late.Start);
        var st = stretches.Single(s => s.Id == late.Stretch);
        Assert.NotEqual("relevel", st.Kind);
    }

    [Fact]
    public void TheRotationSharesFourRelevelUnitsThreeWithTheIdsTodaysBuildGives()
    {
        var (e, visits) = Play(Before().Concat(Rotation()));
        var o = new TrackerOptions();
        var js = Journeys.Build(visits, e.State, o);
        var p = ShareBuilder.Build("1.0", "oggok", "Standin", [1, 2, 3], visits, js, [], [], e.State, o);
        var mine = p.Relevels.Where(r => r.Started == p.Relevels.Max(x => x.Started)).ToList();
        Assert.Equal(4, mine.Count);
        foreach (var id in new[] { "c987aaeb9164904bb15f", "b0cc2e08f7fa161a1608", "692ebc18d9848dd22cc3" }) Assert.Contains(mine, r => r.Id == id);   // the ids the build gave before the race's run had a unit
    }
}
