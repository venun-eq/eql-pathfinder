using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Parsing;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// A relevel keeps its crawls through a swap away and back with no /who (docs/specs/loadout-swap-relevel.md, feedback #38-#40):
/// relevel 5 (CLR/MNK/ROG Erudite) on slot 3 is swapped away from at 42 to a loadout at level 1, and back. The game's
/// files give each swap as a row between the log's lines, as in <see cref="CurrentLoadoutTests"/>.
/// </summary>
public class LoadoutSwapRelevelTests
{
    private static readonly DateTime Day = new(2026, 11, 18);
    private static DateTime T(string hms) => Day + TimeSpan.Parse(hms, System.Globalization.CultureInfo.InvariantCulture);
    private static string L(string hms, string body) => $"[Wed Nov 18 {hms} 2026] {body}";
    private static LoadoutSwapped Swap(string hms, int slot) => new(T(hms), slot);
    private static string Reinc(string kind, string name) => $"You have gained the ability \"{kind} Reincarnation: {name}\" at a cost of 0 ability points.";
    private static string Ding(string hms, int level) => L(hms, $"You have gained a level! Welcome to level {level}!");

    private static (PathfinderEngine e, TrackerTests.Sink s) Run(IEnumerable<object> steps)
    {
        var s = new TrackerTests.Sink();
        var e = new PathfinderEngine("Venun", new TrackerOptions(), s);
        foreach (var step in steps)
        {
            if (step is string line) e.ProcessLine(line);
            else e.Tracker.Apply((LogEvent)step);
        }
        e.Flush();
        return (e, s);
    }

    /// <summary>A crawl entered at <paramref name="hh"/>:00:00 with two kills and a ding to <paramref name="dingTo"/>.</summary>
    private static object[] Crawl(string hh, int dingTo) =>
    [
        L($"{hh}:00:00", "You have entered Kedge Keep 4 (Refined)."),
        L($"{hh}:05:00", "You gain experience! (60.000%)"),
        L($"{hh}:05:00", "You have slain a seahorse!"),
        L($"{hh}:10:00", "You gain experience! (60.000%)"),
        L($"{hh}:10:00", "You have slain a seahorse!"),
        Ding($"{hh}:10:00", dingTo),
        L($"{hh}:20:00", "You have completed the Dungeon Crawl and earned reward loot!"),
        L($"{hh}:21:00", "You have entered Dagnor's Cauldron."),
    ];

    /// <summary>
    /// Slot 3, met at 50 as WAR/CLR/RNG, reincarnates to CLR/MNK/ROG Erudite (a full burst, or two class lines and a /who),
    /// levels to 41 outside crawls, then plays one crawl 41 to 42.
    /// </summary>
    private static List<object> RelevelFiveAt42(bool namedByWho)
    {
        var steps = new List<object> { Swap("11:00:00", 3), L("11:00:30", "[50 WAR/CLR/RNG] Venun (Ogre) ZONE: Befallen"),
            L("11:05:00", Reinc("Race", "Erudite")), L("11:05:00", Reinc("Class", "Cleric")), L("11:05:00", Reinc("Class", "Monk")) };
        if (namedByWho) steps.Add(L("11:06:00", "[1 CLR/MNK/ROG] Venun (Erudite) ZONE: Befallen"));
        else steps.Add(L("11:05:00", Reinc("Class", "Rogue")));
        for (int lv = 2; lv <= 41; lv++) steps.Add(Ding($"11:10:{lv:00}", lv));
        steps.AddRange(Crawl("12", 42));
        return steps;
    }

    private const string Before = "v-20261118120000", Away = "v-20261118130000", Back = "v-20261118140000";


    [Fact]
    public void ARelevelSwappedAwayAndBackWithoutAWhoKeepsItsCrawls()
    {
        // Both swaps in the files: slot 5 (never met, at 1) for one crawl, then back to slot 3. Holds on main (11-30).
        foreach (bool byWho in new[] { false, true })
        {
            var (_, s) = Run([.. RelevelFiveAt42(byWho), Swap("12:30:00", 5), .. Crawl("13", 2), Swap("13:30:00", 3), .. Crawl("14", 43)]);
            var back = Assert.Single(s.Closed, v => v.Id == Back);
            Assert.Equal((ClassNames.TrioKey("CLR/MNK/ROG"), "Erudite", (int?)42, (int?)43), (ClassNames.TrioKey(back.Trio ?? ""), back.Race, back.LevelStart, back.LevelEnd));
            var away = Assert.Single(s.Closed, v => v.Id == Away);
            Assert.Equal(((string?)null, (string?)null), (away.Trio, away.Race));   // rule 2: "?" alone, never relevel 5's race
        }
    }

    [Fact]
    public void ASwapTheFilesMissedStillLetsTheSwapBackNameTheRelevel()
    {
        // The report's rows: the swap to the level-1 loadout leaves no row (its dings 1 -> 2 are the only sign), and the row
        // back to slot 3 arrives while the engine still has slot 3 on. Today the ding 42 -> 2 wipes slot 3's memory, the row
        // back is taken as "no change", and every crawl after it reads "?" outside a relevel (43 -> 44 to 48 -> 49 in #40).
        var (_, s) = Run([.. RelevelFiveAt42(false), .. Crawl("13", 2), Swap("13:30:00", 3), .. Crawl("14", 43)]);
        var away = Assert.Single(s.Closed, v => v.Id == Away);
        Assert.Equal(((string?)null, (string?)null, (int?)1), (away.Trio, away.Race, away.LevelStart));
        var back = Assert.Single(s.Closed, v => v.Id == Back);
        Assert.Equal((ClassNames.TrioKey("CLR/MNK/ROG"), "Erudite", (int?)42, (int?)43), (ClassNames.TrioKey(back.Trio ?? ""), back.Race, back.LevelStart, back.LevelEnd));
    }

    /// <summary>One journey, relevel 5, holds the crawl before the swap and the ones after; the away crawl is in none (History files rows by CrawlIds).</summary>
    private static void AssertUnderRelevelFive(PathfinderEngine e, TrackerTests.Sink s, params string[] ids)
    {
        var j = Assert.Single(Journeys.Build(s.Closed, e.State, new TrackerOptions()), x => x.TrioKey == ClassNames.TrioKey("CLR/MNK/ROG"));
        Assert.Equal(("Erudite", T("11:05:00")), (j.Race, j.Reincarnated));
        foreach (var id in ids) Assert.Contains(id, j.CrawlIds);
        Assert.DoesNotContain(Away, Journeys.Build(s.Closed, e.State, new TrackerOptions()).SelectMany(x => x.CrawlIds));
    }

    private const string Before12 = "v-20261118120000", Back15 = "v-20261118150000";

    [Fact]
    public void TheCrawlsAfterTheSwapBackSitUnderTheRelevelInHistory()
    {
        var (e, s) = Run([.. RelevelFiveAt42(false), .. Crawl("13", 2), Swap("13:30:00", 3), .. Crawl("14", 43), .. Crawl("15", 44)]);
        AssertUnderRelevelFive(e, s, Before12, Back, Back15);
        var (e2, s2) = Run([.. RelevelFiveAt42(false), Swap("12:30:00", 5), .. Crawl("13", 2), Swap("13:30:00", 3), .. Crawl("14", 43), .. Crawl("15", 44)]);
        AssertUnderRelevelFive(e2, s2, Before12, Back, Back15);
    }

    [Fact]
    public void TheRowBackAfterASeenSwapToAnotherSlotNamesTheRelevel()
    {
        // 3 doubted by the jump, a seen swap to 6, then back to 3.
        var (_, s) = Run([.. RelevelFiveAt42(false), .. Crawl("13", 2), Swap("13:15:00", 6), Swap("13:30:00", 3), .. Crawl("14", 43)]);
        var back = Assert.Single(s.Closed, v => v.Id == Back);
        Assert.Equal((ClassNames.TrioKey("CLR/MNK/ROG"), "Erudite", (int?)42), (ClassNames.TrioKey(back.Trio ?? ""), back.Race, back.LevelStart));
    }

    [Fact]
    public void ARowTimedBeforeTheJumpBringsNothingBack()
    {
        // Read late: the row says what the engine already knew, so the crawl after is "?", even on a ding that fits the old memory.
        var (_, s) = Run([.. RelevelFiveAt42(false), .. Crawl("13", 2), Swap("13:05:00", 3), .. Crawl("14", 43)]);
        var back = Assert.Single(s.Closed, v => v.Id == Back);
        Assert.Equal(((string?)null, (string?)null), (back.Trio, back.Race));
    }

    [Fact]
    public void ABroughtBackMemoryADingDoesNotFitIsStaleAndNotBroughtBackAgain()
    {
        // Row back, then a ding that fits neither 42 -> 43 nor 42: stale. The slot is "new", and a second row back brings nothing, even before a ding that fits the old memory.
        var (_, s) = Run([.. RelevelFiveAt42(false), .. Crawl("13", 2), Swap("13:30:00", 3), .. Crawl("14", 5), Swap("14:30:00", 3), .. Crawl("15", 43)]);
        Assert.Equal(((string?)null, (string?)null), (s.Closed.Single(v => v.Id == Back).Trio, s.Closed.Single(v => v.Id == Back).Race));
        var again = Assert.Single(s.Closed, v => v.Id == Back15);
        Assert.Equal(((string?)null, (string?)null), (again.Trio, again.Race));
    }

    [Fact]
    public void ALoginsRowNeverBringsAMemoryBack()
    {
        var (_, s) = Run([.. RelevelFiveAt42(false), .. Crawl("13", 2), L("13:30:00", "Welcome to EverQuest Legends!"), Swap("13:30:05", 3), .. Crawl("14", 43)]);
        var back = Assert.Single(s.Closed, v => v.Id == Back);
        Assert.Equal((ClassNames.TrioKey(""), "unmet"), (ClassNames.TrioKey(back.Trio ?? ""), back.TrioFrom));
    }

    [Fact]
    public void AWhoWhileDoubtedNamesTheSlotAndALaterRowBackKeepsIt()
    {
        var (_, s) = Run([.. RelevelFiveAt42(false), .. Crawl("13", 2), L("13:10:30", "[2 WAR/PAL/SHD] Venun (Ogre) ZONE: Befallen"), Swap("13:30:00", 3), .. Crawl("14", 3)]);
        var back = Assert.Single(s.Closed, v => v.Id == Back);
        Assert.Equal((ClassNames.TrioKey("WAR/PAL/SHD"), (int?)2), (ClassNames.TrioKey(back.Trio ?? ""), back.LevelStart));
    }
}
