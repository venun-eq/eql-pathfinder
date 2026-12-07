using System.Globalization;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Parsing;
using EqlPathfinder.Engine.Sharing;
using EqlPathfinder.Engine.Tracking;
using static EqlPathfinder.Engine.Tests.RotationRelevelTests;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/relevel-model.md, Decisions 5 to 10 and 13 (Part 1, the roster): a reincarnation the game wrote no line for is counted
/// from two /who's that pin the loadout; ranks are the stated count plus what the log saw after it; a class the log came late to
/// is unsure until answered; what is counted without a line is not sent; and old data reads as before.
/// </summary>
public class RosterCountTests
{
    private sealed class Sink : ITrackerSink
    {
        public List<Visit> Closed { get; } = new();
        public void OnVisitClosed(Visit v) => Closed.Add(v);
    }

    private static string At(DateTime t, string body) => $"[{t.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {body}";
    private static DateTime D(int month, int day, int h, int m = 0) => new(2026, month, day, h, m, 0);
    private static string Who(DateTime t, int level, string trio, string race) => At(t, $"[{level} {trio}] Standin ({race}) ZONE: Cabilis East (cabeast)");

    /// <summary>WAR, CLR and ROG at 3/3 and the Ogre at 2, said by the log on the 19th, and the loadout seen at 50 that evening.</summary>
    private static IEnumerable<string> Pinned(string trio = "WAR/CLR/ROG", string race = "Ogre") =>
    [
        At(D(11, 19, 8), Improved("Class", "Warrior", 3)), At(D(11, 19, 8), Improved("Class", "Cleric", 3)),
        At(D(11, 19, 8), Improved("Class", "Rogue", 3)), At(D(11, 19, 8), Improved("Race", "Ogre", 2)),
        Who(D(11, 19, 20), 50, trio, race),
    ];

    private static readonly DateTime Burst = D(11, 20, 12);

    private static string RaceLine() => At(Burst, Improved("Race", "Ogre", 3));

    private static PathfinderEngine Run(IEnumerable<string> lines, IEnumerable<(DateTime At, int Slot)>? swaps = null)
    {
        var e = new PathfinderEngine("Standin", new TrackerOptions(), new Sink());
        var rows = (swaps ?? []).OrderBy(s => s.At).ToList();
        foreach (var l in lines)
        {
            // A swap row is read after the lines that came before it (the app reads the log, then the game's files).
            LogLine.TryParse(l, out var parsed);
            while (rows.Count > 0 && rows[0].At <= parsed.Time) { e.Tracker.Apply(new LoadoutSwapped(rows[0].At, rows[0].Slot)); rows.RemoveAt(0); }
            e.ProcessLine(l);
        }
        e.Flush();
        return e;
    }

    private static int[] Ranks(PathfinderEngine e) => new[] { "WAR", "CLR", "ROG" }.Select(c => e.State.Roster.Classes[c].Rank).ToArray();

    [Fact]
    public void ARaceLineAloneCountsTheRestOfItsLoadoutAsOneEvent()
    {
        var e = Run(Pinned().Append(RaceLine()).Append(Who(Burst.AddMinutes(5), 1, "WAR/CLR/ROG", "Ogre")));
        var r = e.State.Roster;
        Assert.All(new[] { "WAR", "CLR", "ROG" }, c =>
        {
            Assert.Equal([Burst], r.Classes[c].Unannounced);
            Assert.Equal(Burst, r.Classes[c].Seen[^1]);
            Assert.Equal((1, Burst), (r.Classes[c].Level, r.Classes[c].Reincarnated));
            Assert.Null(r.Classes[c].ReachedCap);
        });
        Assert.Empty(r.Races["Ogre"].Unannounced);   // its own line was written
        // One event, the race's line's second: Campaign counts it once and a journey keeps starting where it did.
        var ev = Assert.Single(Campaign.Events(r), x => x.At >= Burst.AddMinutes(-1));
        Assert.Equal(("Ogre", Burst), (ev.Race, ev.At));
        Assert.Equal(["CLR", "ROG", "WAR"], ev.Classes.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void ABurstOfFourLinesOrOneNamingAClassOutsideTheLoadoutCountsNone()
    {
        // Four lines: the game wrote them all, so there is nothing missing.
        var four = Run(Pinned().Concat([RaceLine(), At(Burst, Improved("Class", "Warrior", 3)), At(Burst, Improved("Class", "Cleric", 3)),
            At(Burst, Improved("Class", "Rogue", 3)), Who(Burst.AddMinutes(5), 1, "WAR/CLR/ROG", "Ogre")]));
        Assert.All(new[] { "WAR", "CLR", "ROG" }, c => Assert.Empty(four.State.Roster.Classes[c].Unannounced));
        // A line for a class that isn't the loadout's: another loadout's burst.
        var outsider = Run(Pinned().Concat([RaceLine(), At(Burst, Improved("Class", "Bard", 3)), Who(Burst.AddMinutes(5), 1, "WAR/CLR/ROG", "Ogre")]));
        Assert.All(new[] { "WAR", "CLR", "ROG" }, c => Assert.Empty(outsider.State.Roster.Classes[c].Unannounced));
        Assert.Equal([3, 3, 3], Ranks(outsider));
    }

    [Fact]
    public void ASwapRowBetweenTheTwoWhosRefusesTheCount()
    {
        var lines = Pinned().Append(RaceLine()).Append(Who(Burst.AddMinutes(5), 1, "WAR/CLR/ROG", "Ogre")).ToList();
        var e = Run(lines, [(Burst.AddMinutes(2), 2)]);
        Assert.Equal([3, 3, 3], Ranks(e));
        // The same log with no row between counts.
        Assert.Equal([4, 4, 4], Ranks(Run(lines)));
    }

    [Fact]
    public void NoLineAtAllNeedsTheSameLoadoutTheSameRaceAndALevelOne()
    {
        // A /who at 49 is a death, not a drop; another race or another trio at 1 isn't this loadout.
        foreach (var (level, trio, race) in new[] { (49, "WAR/CLR/ROG", "Ogre"), (1, "WAR/CLR/ROG", "Troll"), (1, "WAR/CLR/BRD", "Ogre") })
        {
            var e = Run(Pinned().Append(Who(Burst, level, trio, race)));
            Assert.All(new[] { "WAR", "CLR", "ROG" }, c => Assert.Empty(e.State.Roster.Classes[c].Unannounced));
            Assert.Equal([3, 3, 3], Ranks(e));
        }
        // The loadout seen at 1 right after, with no line: all four are counted once, at that /who.
        var counted = Run(Pinned().Append(Who(D(11, 20, 12, 5), 1, "WAR/CLR/ROG", "Ogre")));
        Assert.Equal([4, 4, 4], Ranks(counted));
        Assert.Equal(4, counted.State.Roster.Races["Ogre"].Rank);   // its line was missing too: it was past 3/3
        Assert.Equal([D(11, 20, 12, 5)], counted.State.Roster.Races["Ogre"].Unannounced);
    }

    [Fact]
    public void ACountedReincarnationIsOnePastTheLoggedRankAndAtLeastFour()
    {
        // Nothing stated before it: the line the game wrote that second means each class was at 3/3, so a counted one is at least 4.
        var e = Run(new[] { Who(D(11, 19, 20), 50, "WAR/CLR/ROG", "Ogre"), RaceLine(), Who(Burst.AddMinutes(5), 1, "WAR/CLR/ROG", "Ogre") });
        Assert.Equal([4, 4, 4], Ranks(e));
        Assert.All(new[] { "WAR", "CLR", "ROG" }, c => Assert.True(e.State.Roster.Classes[c].Sure));
    }

    [Fact]
    public void ATypedCountBeforeACountedReincarnationGivesCountPlusOneAndOneTypedAfterWins()
    {
        var e = Run(Pinned().Append(RaceLine()).Append(Who(Burst.AddMinutes(5), 1, "WAR/CLR/ROG", "Ogre")));
        var r = e.State.Roster;
        r.Apply(new Dictionary<string, EnteredCount> { ["class:WAR"] = new(5, D(11, 19, 12)) });
        Assert.Equal(6, r.Classes["WAR"].Rank);
        r.Apply(new Dictionary<string, EnteredCount> { ["class:WAR"] = new(5, D(11, 21, 12)) });
        Assert.Equal(5, r.Classes["WAR"].Rank);
        r.Apply(null);
        Assert.Equal(4, r.Classes["WAR"].Rank);
    }

    [Fact]
    public void ANewCharactersClassesAreNeverUnsure()
    {
        // The log starts with the character at level 1: nothing before it can have been 3/3.
        var e = Run([Who(D(11, 19, 10), 1, "SHM/WAR/DRU", "Human"), At(D(11, 19, 11), "You have gained a level! Welcome to level 2!")]);
        Assert.False(e.State.Roster.LogCameLate);
        Assert.All(new[] { "SHM", "WAR", "DRU" }, c => Assert.True(e.State.Roster.Classes[c].Sure));
    }

    [Fact]
    public void ATrioRankIsSureUnlessAnUnsureClassReadAsThreeWouldRaiseIt()
    {
        var e = Run([At(D(11, 19, 9), Improved("Class", "Bard", 2)), Who(D(11, 19, 10), 30, "SHM/WAR/DRU", "Human")]);
        var r = e.State.Roster;
        Assert.False(r.TrioRankSure(["SHM"]));
        Assert.False(r.TrioRankSure(["SHM", "BRD"]));   // a 2 beside an unsure class that might be 3
        Assert.True(r.TrioRankSure(["BRD"]));
        r.Apply(new Dictionary<string, EnteredCount> { ["class:WAR"] = new(3, D(11, 19, 11)) });
        Assert.True(r.TrioRankSure(["SHM", "WAR", "DRU"]));   // a sure 3: nothing unsure can raise it
        r.Apply(new Dictionary<string, EnteredCount> { ["class:SHM"] = r.Answer(r.Classes["SHM"], false, D(11, 19, 11)) });
        Assert.True(r.TrioRankSure(["SHM"]));
    }

    [Fact]
    public void ACountedReincarnationIsNotSent()
    {
        var sink = new Sink();
        var e = new PathfinderEngine("Standin", new TrackerOptions(), sink);
        foreach (var l in Pinned().Append(RaceLine()).Append(Who(Burst.AddMinutes(5), 1, "WAR/CLR/ROG", "Ogre"))) e.ProcessLine(l);
        e.Flush();
        var p = ShareBuilder.Build("0.11.2", "oggok", "Standin_oggok", new byte[16], sink.Closed, [], [], [], e.State, new TrackerOptions());
        // The game's own lines go, the count made from two /who's stays on this PC until the comparing step sends it marked.
        Assert.Equal((3, 2), (p.Reincarnations.Count(r => r.Kind == "class"), p.Reincarnations.Count(r => r.Kind == "race")));
        Assert.Equal([1, 2, 3, 4, 5], p.Reincarnations.Select(r => r.Seq));
    }

    [Fact]
    public void ACountedReincarnationWithACrawlSendsNoRelevel()
    {
        // Decision 10: a reincarnation counted from two /who's is no new unit on the wire; its crawl goes, its relevel doesn't.
        var counted = Share(Pinned().Concat(CrawlAt(D(11, 20, 12, 5), "WAR/CLR/ROG", "Ogre", 1, 3)));
        Assert.Empty(counted.Relevels);
        Assert.Single(counted.Crawls);
        // The same loadout with the race's own line (6(a)) was announced by the game: its relevel still goes.
        var announced = Share(Pinned().Append(RaceLine()).Concat(CrawlAt(D(11, 20, 12, 5), "WAR/CLR/ROG", "Ogre", 1, 3)));
        Assert.Single(announced.Relevels);
    }

    private static SharePayload Share(IEnumerable<string> lines)
    {
        var o = new TrackerOptions();
        var (e, visits) = Play(lines);
        return ShareBuilder.Build("0.11.2", "oggok", "Standin_oggok", new byte[16], visits, Journeys.Build(visits, e.State, o), [], [], e.State, o);
    }

    [Fact]
    public void ASavedFromHereEntryStillFindsItsRelevelOnCase23sLog()
    {
        // The key is the race's line's time, as an app before this saved it (Journeys.RelevelKey); counting the classes at that second moves nothing.
        var lines = Pinned().Append(RaceLine()).Concat(CrawlAt(D(11, 20, 12, 5), "WAR/CLR/ROG", "Ogre", 1, 3));
        var (e, visits) = Play(lines);
        var j = Assert.Single(Journeys.Build(visits, e.State, new TrackerOptions()));
        Assert.Equal(Burst, j.Reincarnated);
        string key = Journeys.RelevelKey(j);
        Assert.Equal("CLR/ROG/WAR@20261120T120000", key);
        var prefs = new RoutePrefs { FromHere = [new RouteFromHere("CLR/ROG/WAR@20261120T120000", RoutePrefs.MostMotes, 2)] };
        Assert.Equal(new RouteFromHere(key, RoutePrefs.MostMotes, 2), prefs.FromHereFor(key, Journeys.OldRelevelKey(j)));
    }

    [Fact]
    public void RelevelsOfKeepsCase23sRelevelUnderItsOldKeyAndFindsASavedChoice()
    {
        // Home's relevel on is Relevels.Of's: counting the classes at the race line's second moves neither its time nor its key.
        var lines = Pinned().Append(RaceLine()).Concat(CrawlAt(D(11, 20, 12, 5), "WAR/CLR/ROG", "Ogre", 1, 3));
        var (e, visits) = Play(lines);
        var o = new TrackerOptions();
        var js = Journeys.Build(visits, e.State, o);
        var all = Relevels.Of(e.State.Roster, js, 50);
        Assert.Equal([D(11, 19, 8), Burst], all.Select(x => x.Reincarnated));   // the 19th's 3/3 burst, done at the cap; then the race line's
        var r = all[^1];
        Assert.Equal((Burst, 0, "CLR/ROG/WAR"), (r.Reincarnated, r.JourneyIndex, r.TrioKey));
        string key = Journeys.RelevelKey(r.TrioKey, r.Reincarnated);
        Assert.Equal("CLR/ROG/WAR@20261120T120000", key);
        var prefs = new RoutePrefs { FromHere = [new RouteFromHere(key, RoutePrefs.MostMotes, 2)] };
        Assert.Equal(new RouteFromHere(key, RoutePrefs.MostMotes, 2), prefs.FromHereFor(key, Journeys.OldRelevelKey(js[r.JourneyIndex!.Value])));
        // The relevel the new unit gives the same crawl is keyed by its start, and an old key finds it as the first relevel of that trio.
        var tr = Assert.Single(TrioRelevels.Of(PlayFacts.From(visits, e.State), e.State, o));
        Assert.Equal(Journeys.RelevelKey("CLR/ROG/WAR", tr.Start), tr.Key);
    }

    private static IEnumerable<string> CrawlAt(DateTime t, string trio, string race, int from, int to)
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
        yield return At(t.AddMinutes(1), "You have entered Cabilis East.");
    }
}
