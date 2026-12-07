using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// per-character-xp (docs/specs/per-character-xp.md): XP is each class's own, at every level and at the cap; a trio is only
/// the conduit, and its bar is the lowest of its three. Lines as the game writes them; names and times made up.
/// </summary>
public class PerCharacterXpTests
{
    private static PathfinderEngine Engine() => new("Standin", new TrackerOptions(), new TrackerTests.Sink());

    private static PathfinderEngine Feed(PathfinderEngine e, params string[] lines)
    {
        foreach (var l in lines) e.ProcessLine(l);
        e.Flush();
        return e;
    }

    private static string L(string hms, string body) => $"[Wed Nov 18 {hms} 2026] {body}";
    private static string Who(string hms, int level, string trio) => L(hms, $"[{level} {trio}] Standin (Iksar) ZONE: Befallen");
    private static string Xp(string hms, double pct) => L(hms, $"You gain experience! ({pct:0.000}%)");
    private static string Ding(string hms, int level) => L(hms, $"You have gained a level! Welcome to level {level}!");
    private const string AaCap = "You have reached the AA point cap, and cannot gain any further experience until some of your stored AA point pool is used.";

    /// <summary>ENC levels to 30.20 with MNK and BRD; SHD/SHM/WIZ level to 30.40 together.</summary>
    private static PathfinderEngine TwoTriosAtThirty() => Feed(Engine(),
        Who("12:00:00", 29, "MNK/ENC/BRD"),
        Ding("12:01:00", 30),
        Xp("12:02:00", 20),
        Who("12:10:00", 29, "SHD/SHM/WIZ"),
        Ding("12:11:00", 30),
        Xp("12:12:00", 40));

    [Fact]
    public void SwappingInALowerClassDropsTheTriosBarToThatClass()
    {
        var e = Feed(TwoTriosAtThirty(), Who("12:20:00", 30, "SHD/WIZ/ENC"));
        Assert.Equal(30.20, e.Tracker.PlaceInLevel()?.Level ?? 0, 2);   // ENC's 20%, not the 40% SHD and WIZ carry
    }

    [Fact]
    public void SwappingBackRestoresTheOldTriosBarAndNoClassEverLosesXp()
    {
        var e = Feed(TwoTriosAtThirty(), Who("12:20:00", 30, "SHD/WIZ/ENC"), Xp("12:21:00", 10), Who("12:30:00", 30, "SHD/SHM/WIZ"));
        Assert.Equal(30.40, e.Tracker.PlaceInLevel()?.Level ?? 0, 2);   // SHM kept its 40 while it sat out
        Assert.Equal(30.50, e.Tracker.ClassPlace("SHD")?.Level ?? 0, 2);
        Assert.Equal(30.50, e.Tracker.ClassPlace("WIZ")?.Level ?? 0, 2);
        Assert.Equal(30.30, e.Tracker.ClassPlace("ENC")?.Level ?? 0, 2);
        Assert.Equal(30.40, e.Tracker.ClassPlace("SHM")?.Level ?? 0, 2);
    }

    [Fact]
    public void ATrioThatNeverDingedTogetherStartsAtItsLowestMembersOwnXp()
    {
        var e = Feed(Engine(),
            Who("12:00:00", 29, "SHD/SHM/WIZ"), Ding("12:01:00", 30), Xp("12:02:00", 40),
            Who("12:10:00", 29, "MNK/ENC/BRD"), Ding("12:11:00", 30), Xp("12:12:00", 70),
            Who("12:20:00", 30, "SHD/ENC/BRD"));
        Assert.Equal(30.40, e.Tracker.PlaceInLevel()?.Level ?? 0, 2);   // SHD's 40; ENC and BRD bring 70 each
    }

    /// <summary>
    /// The trio changed with nothing in the log to say so (no /who, no loadout row, no spells): SHD and WIZ were in the trio
    /// either way, so the XP between the two /who's is theirs whatever the architect decides for SHM and ENC (the spec's
    /// "Trio not known" options).
    /// </summary>
    [Fact]
    public void XpBetweenTwoWhosReachesTheClassesBothNamed()
    {
        var e = Feed(Engine(),
            Who("12:00:00", 29, "SHD/SHM/WIZ"), Ding("12:01:00", 30), Xp("12:02:00", 10),
            Xp("12:20:00", 30),
            Who("12:40:00", 30, "SHD/WIZ/ENC"));
        Assert.Equal(30.40, e.Tracker.ClassPlace("SHD")?.Level ?? 0, 2);
        Assert.Equal(30.40, e.Tracker.ClassPlace("WIZ")?.Level ?? 0, 2);
    }

    /// <summary>
    /// 12-04 as the user played it, numbers made up: SHD and WIZ dinged 50 in SHD/SHM/WIZ and nearly filled the bar; ENC dinged 50 later in MNK/SHM/ENC; then SHD/WIZ/ENC played
    /// on. Each class's bar runs from its own ding, and the trio's is the lowest (the model's, one-xp-model: no sum over History's rows).
    /// </summary>
    [Fact]
    public void AtTheCapATriosBarIsItsLowestClassFromThatClassesOwnDing()
    {
        var e = Feed(Engine(),
            Who("12:00:00", 49, "SHD/SHM/WIZ"), Ding("12:01:00", 50), Xp("12:02:00", 88),
            Who("12:20:00", 49, "MNK/SHM/ENC"), Ding("12:21:00", 50), Xp("12:22:00", 4),
            Who("12:40:00", 50, "SHD/WIZ/ENC"), Xp("12:41:00", 10));
        var place = e.Tracker.PlaceInLevel()!;
        Assert.Equal(14, place.Percent, 3);   // ENC: 4 + 10. SHD and WIZ are full (88 + 10 and more): the bar is not their 98
        Assert.False(place.Floor);
        Assert.Equal("ENC", place.Setter);
    }

    /// <summary>A class that reincarnates starts again at level 1; the others keep their bars. A /who at 50 then names the trio, and the bar is the new member's.</summary>
    [Fact]
    public void AReincarnatedClassStartsOverWhileTheOthersKeepTheirBarsAtTheCap()
    {
        var e = Feed(Engine(),
            Who("12:00:00", 49, "SHD/SHM/WIZ"), Ding("12:01:00", 50), Xp("12:02:00", 40),
            Who("12:05:00", 49, "MNK/ENC/BRD"), Ding("12:06:00", 50), Xp("12:07:00", 10),
            L("12:10:00", "You have gained the ability \"Class Reincarnation: Shaman\" at a cost of 0 ability points."));
        Assert.Equal(1, e.Tracker.ClassPlace("SHM")?.Whole);
        Assert.Equal(50.40, e.Tracker.ClassPlace("SHD")?.Level ?? 0, 2);
        Assert.Equal(50.40, e.Tracker.ClassPlace("WIZ")?.Level ?? 0, 2);
        Feed(e, Who("12:20:00", 50, "SHD/WIZ/ENC"));
        var place = e.Tracker.PlaceInLevel()!;
        Assert.Equal(10, place.Percent, 3);
        Assert.Equal("ENC", place.Setter);
    }

    /// <summary>
    /// The AA cap line came before every XP line from 12-03 on, through a whole relevel from 1 to 50 that dinged every level
    /// (the user's log): it says the AA share is lost, not the level's XP. A guard: it passes today, and fails if that line
    /// is taken to mean the kill's XP adds nothing.
    /// </summary>
    [Fact]
    public void AnAaCapLineLeavesTheKillsXpInTheLevel()
    {
        var e = Feed(Engine(),
            Who("12:00:00", 29, "SHD/SHM/WIZ"),
            L("12:01:00", AaCap), Xp("12:01:00", 60), L("12:01:00", AaCap), Xp("12:01:30", 40), Ding("12:01:30", 30),
            L("12:02:00", AaCap), Xp("12:02:00", 25));
        Assert.Equal(30.25, e.Tracker.PlaceInLevel()?.Level ?? 0, 2);
    }

    private static string Enter(string hms, string zone) => L(hms, $"You have entered {zone}.");

    /// <summary>
    /// The user's rule (12-04): a trio changes only in a starting city or the newbie zone outside it. SHM was swapped for ENC in
    /// West Freeport and nothing said so; the /who in Befallen names the trio for everything since that city, so the ding and
    /// the XP after it are ENC's, and SHM, who never left the city's bench, has none of it.
    /// </summary>
    [Fact]
    public void AWhoNamesTheTrioBackToTheLastSwapZone()
    {
        var e = Feed(Engine(),
            Who("12:00:00", 29, "SHD/SHM/WIZ"),
            Enter("12:05:00", "West Freeport"), Enter("12:06:00", "Befallen"),
            Ding("12:10:00", 30), Xp("12:11:00", 10), Xp("12:20:00", 30),
            Who("12:40:00", 30, "SHD/WIZ/ENC"));
        Assert.Equal(30.40, e.Tracker.ClassPlace("ENC")?.Level ?? 0, 2);
        Assert.Equal(30.40, e.Tracker.ClassPlace("SHD")?.Level ?? 0, 2);
        Assert.Equal(30.40, e.Tracker.PlaceInLevel()?.Level ?? 0, 2);
        Assert.Null(e.Tracker.ClassPlace("SHM"));   // seen at 29 with no ding of its own: a level, no place
    }

    /// <summary>The /who reaches back to the last swap zone and no further: what SHM earned before the city stays SHM's.</summary>
    [Fact]
    public void AWhoDoesNotReachBackPastASwapZone()
    {
        var e = Feed(Engine(),
            Who("12:00:00", 29, "SHD/SHM/WIZ"), Ding("12:01:00", 30), Xp("12:02:00", 25),
            Enter("12:05:00", "West Freeport"), Enter("12:06:00", "Befallen"),
            Xp("12:11:00", 10),
            Who("12:40:00", 30, "SHD/WIZ/ENC"));
        Assert.Equal(30.25, e.Tracker.ClassPlace("SHM")?.Level ?? 0, 2);   // not the 35 the remembered trio was first given
        Assert.Equal(30.35, e.Tracker.ClassPlace("SHD")?.Level ?? 0, 2);
        Assert.Null(e.Tracker.PlaceInLevel());   // ENC is at 30 with no ding the log saw: the trio has no place yet
    }

    /// <summary>
    /// At the cap the game stops writing a percent once the bar is full (12-04: 20 such lines after 68 with one). The bar is the
    /// lowest of three, so that line sets every class of the trio full, whatever the sums before it said.
    /// </summary>
    [Fact]
    public void AnXpLineWithNoPercentAtTheCapSetsEveryClassOfTheTrioFull()
    {
        var e = Feed(Engine(),
            Who("12:00:00", 49, "SHD/WIZ/ENC"), Ding("12:01:00", 50), Xp("12:02:00", 30),
            L("12:03:00", "You gain experience!"));
        Assert.InRange(e.Tracker.ClassPlace("ENC")?.Level ?? 0, 50.99, 51.0);   // full, not the 30 the lines summed to
        Assert.InRange(e.Tracker.ClassPlace("SHD")?.Level ?? 0, 50.99, 51.0);
        Assert.InRange(e.Tracker.PlaceInLevel()?.Level ?? 0, 50.99, 51.0);
    }

    // ---- swap zones, segments and what the page is told (decisions 1, 2 and 5) ----

    private static void Row(PathfinderEngine e, long id, DateTime t, bool classes = false, int slot = 1) =>
        e.Queue(id, classes ? new EqlPathfinder.Engine.Parsing.LoadoutClassesChanged(t) : new EqlPathfinder.Engine.Parsing.LoadoutSwapped(t, slot));
    private static DateTime T(string hms) => DateTime.Parse($"2026-11-18 {hms}");

    /// <summary>The list is the user's (12-04): starting cities and their newbie zones, New Sebilis Expedition, Nektropos Undercrofts and Lake Nerius in; Nektropos Castle out.</summary>
    [Fact]
    public void TheSwapZonesAreTheStartingCitiesAndTheirNewbieZones()
    {
        foreach (var z in new[] { "New Sebilis Expedition", "Nektropos Undercrofts", "Lake Nerius", "West Freeport", "Paineel", "The Feerrott", "Qeynos Hills" })
            Assert.True(SwapZones.Is(z), z);
        foreach (var z in new[] { "Nektropos Castle", "Befallen", "The Plane of Fear", "Kedge Keep", null })
            Assert.False(SwapZones.Is(z), z);
    }

    /// <summary>Each start of a segment: XP after it no longer counts for the trio before it, until a /who names the new one.</summary>
    [Theory]
    [InlineData("swapzone")]
    [InlineData("loadoutrow")]
    [InlineData("leveljump")]
    public void ASegmentStartsAt(string kind)
    {
        var e = Feed(Engine(), Who("12:00:00", 29, "SHD/SHM/WIZ"), Ding("12:01:00", 30), Xp("12:02:00", 10));
        int before = e.State.Segment!.Id;
        switch (kind)
        {
            case "swapzone": Feed(e, Enter("12:05:00", "West Freeport")); break;
            case "loadoutrow": Row(e, 1, T("12:05:00")); Feed(e, Xp("12:06:00", 1)); break;
            default: Feed(e, Ding("12:05:00", 33)); break;
        }
        Assert.NotEqual(before, e.State.Segment!.Id);
    }

    [Fact]
    public void TheFirstLineStartsASegmentThatIsUnknownUntilAWho()
    {
        var e = Feed(Engine(), Xp("12:00:00", 5));
        Assert.Equal("unknown", e.Tracker.TrioState().State);
        Assert.Equal(5, e.Tracker.TrioState().Held, 3);
    }

    /// <summary>The held line names the bar a /who would fill: XP before a ding in the same unknown stay filled the level that ding ended.</summary>
    [Fact]
    public void AnUnknownTrioHoldsOnlyTheXpSinceItsLastDing()
    {
        var e = Feed(Engine(), Xp("12:00:00", 60), Xp("12:01:00", 40), Ding("12:01:00", 30), Xp("12:02:00", 7));
        Assert.Equal(7, e.Tracker.TrioState().Held, 3);
        Assert.Equal(30, e.Tracker.TrioState().HeldLevel);
    }

    [Fact]
    public void UnderHalfAPercentHeldIsNothingToShow() => Assert.Equal(0, Feed(Engine(), Xp("12:00:00", 0.4)).Tracker.TrioState().Held);

    /// <summary>12-04: the class change came before the swap, so the slot's old trio was not believed.</summary>
    [Fact]
    public void AClassChangeLeavesTheTrioUnknownThroughTheSwapThatFollowsUntilAWho()
    {
        var e = Feed(Engine(), Who("12:00:00", 29, "SHD/SHM/WIZ"), Ding("12:01:00", 30));
        Row(e, 1, T("12:10:00"), classes: true);
        Row(e, 2, T("12:11:00"), slot: 2);
        Feed(e, Xp("12:12:00", 10));
        Assert.Equal("unknown", e.Tracker.TrioState().State);
        Assert.Null(e.Tracker.PlaceInLevel());
        Feed(e, Who("12:20:00", 30, "SHD/WIZ/ENC"));
        Assert.Equal("bestEffort", e.Tracker.TrioState().State);   // ENC has no ding the log saw
    }

    [Fact]
    public void APlaceIsSureAfterADingInASegmentAWhoNamedAndBestEffortWhenTheTrioWasCarried()
    {
        var e = Feed(Engine(), Who("12:00:00", 29, "SHD/SHM/WIZ"), Ding("12:01:00", 30), Xp("12:02:00", 10));
        Assert.Equal("sure", e.Tracker.TrioState().State);
        Assert.True(e.Tracker.PlaceInLevel()!.Sure);
        Feed(e, Enter("12:05:00", "West Freeport"), Xp("12:06:00", 5));
        var carried = e.Tracker.TrioState();
        Assert.Equal("bestEffort", carried.State);
        Assert.Equal("carried", carried.From);
        Assert.True(carried.Settles);
        Assert.False(e.Tracker.PlaceInLevel()!.Sure);
    }

    /// <summary>A visit with no /who of its own takes its segment's trio for the pages; what is sent keeps its answer.</summary>
    [Fact]
    public void AVisitWithNoWhoTakesItsSegmentsTrioForThePagesAndNotForWhatIsSent()
    {
        var v = new Visit { Id = "v1", Start = T("12:00:00"), Segment = 7, TrioFrom = "unmet" };
        var seg = new Dictionary<int, string> { [7] = "SHD/WIZ/ENC" };
        var pages = TrioInference.Attribute([v], null, null, [], [v], seg);
        Assert.Equal("SHD/WIZ/ENC", pages["v1"].Trio);
        Assert.Null(TrioInference.Attribute([v], null)["v1"].Trio);
    }
}
