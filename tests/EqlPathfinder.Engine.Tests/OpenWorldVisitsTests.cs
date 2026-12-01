using System.Globalization;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Parsing;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Every stay in the open world is a visit, and leaving and coming back into an instance follows the user's rule
/// (docs/specs/open-world-visits.md). Lines from a real log (Aug 5, Aug 17, Oct 7), the character renamed, other players'
/// and chat lines left out, and each day's clock moved to start at 12:00. Where a case never happened in the log (a camp
/// or a removal inside the rule's 30 minutes), its lines are the real ones with the clock moved, and the test says so.
/// </summary>
public class OpenWorldVisitsTests
{
    private static (PathfinderEngine e, TrackerTests.Sink s, TrackerOptions o) Run(DateTime day, IEnumerable<(string Hms, string Body)> lines)
    {
        var sink = new TrackerTests.Sink();
        var o = new TrackerOptions();
        var e = new PathfinderEngine("Standin", o, sink);
        var last = day;
        foreach (var (hms, body) in lines) e.ProcessLine(L(last = At(day, hms), body));
        // The next session, 45 minutes on: it closes whatever the lines left open (an instance left and not yet timed out).
        e.ProcessLine(L(last.AddMinutes(45), "Welcome to EverQuest Legends!"));
        e.Flush();
        return (e, sink, o);
    }

    private static string L(DateTime t, string body) => $"[{t.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {body}";
    private static DateTime At(DateTime day, string hms) => day + TimeSpan.Parse(hms, CultureInfo.InvariantCulture);

    private static readonly DateTime Aug17 = new(2026, 8, 17);
    private static IEnumerable<Visit> Befallen4(TrackerTests.Sink s) => s.Closed.Where(v => v.BaseZone == "Befallen" && v.Difficulty == 4);

    /// <summary>Aug 17, Befallen 4: in, three kills and two dings, out to the Rathe Mountains.</summary>
    private static readonly (string, string)[] BefallenFirstStint =
    [
        ("12:00:00", "Player Standin creating instance Befallen 10542."),
        ("12:00:33", "You have entered Befallen 4 (Refined)."),
        ("12:13:45", "You gain experience! (9.270%)"),
        ("12:13:45", "You have slain a hardened skeleton!"),
        ("12:14:46", "You gain experience! (9.270%)"),
        ("12:14:46", "You have slain a hardened skeleton!"),
        ("12:17:06", "You have gained a level! Welcome to level 11!"),
        ("12:30:39", "You have gained a level! Welcome to level 12!"),
        ("12:40:45", "You gain experience! (6.996%)"),
        ("12:40:45", "You have slain a willowisp!"),
        ("12:41:12", "You have entered The Rathe Mountains."),
    ];

    /// <summary>
    /// Aug 17: out of Befallen 4 through two zones and back into it 12 min 42 s later, with no new instance made: one visit,
    /// with the time outside as its pause. Today's 10-minute limit splits it in two.
    /// </summary>
    [Fact]
    public void ComingBackIntoTheSameInstanceWithinThirtyMinutesIsTheSameVisit()
    {
        var (_, s, _) = Run(Aug17, BefallenFirstStint.Concat(new[]
        {
            ("12:49:56", "You have entered West Commonlands."),
            ("12:53:38", "You have entered Befallen."),
            ("12:53:54", "You have entered Befallen 4 (Refined)."),
            ("12:54:05", "You gain experience! (1.041%)"),
            ("12:54:05", "You have slain a sturdy skeleton!"),
            ("12:54:51", "You gain experience! (5.250%)"),
            ("12:54:51", "You have slain Asaka L`Rei!"),
            ("12:55:12", "You have gained a level! Welcome to level 13!"),
            ("12:55:12", "You gain experience! (5.922%)"),
            ("12:55:12", "You have slain a willowisp!"),
            ("13:02:36", "You gain experience! (7.381%)"),
            ("13:02:36", "You have slain ice boned skeleton!"),
            ("13:02:52", "You have entered Befallen."),
        }));
        var v = Assert.Single(Befallen4(s));
        Assert.Equal((7, 13), (v.Kills, v.LevelEnd));
        var p = Assert.Single(v.Pauses);
        Assert.Equal((At(Aug17, "12:41:12"), At(Aug17, "12:53:54")), (p.From, p.To));
        Assert.DoesNotContain(s.Closed, x => x.OpenWorld);   // the zones between had no kill
    }

    /// <summary>
    /// Each of the rule's ends, on the Aug 17 lines with the way back shortened to 4 min 42 s (inside today's 10 and the rule's
    /// 30): a removal line (here written outside, as 63 of the log's were), a camp (the next session's welcome), the crawl
    /// done before leaving, a new instance made, and (with the way back moved later) more than 30 minutes outside. Each makes
    /// the return a new visit. The removal and the camp have no case in the log inside 30 minutes, so their times are moved.
    /// Today the removal and the camp are read as the same visit; the other three are new today and stay new.
    /// </summary>
    [Theory]
    [InlineData("removal")]
    [InlineData("camp")]
    [InlineData("crawl done")]
    [InlineData("new instance")]
    [InlineData("over 30 minutes")]
    public void ComingBackIsANewVisitAfter(string what)
    {
        (string, string)[] between = what switch
        {
            "removal" => [("12:42:00", "Standin has been removed from Befallen.")],
            "camp" =>
            [
                ("12:41:40", "It will take you about 30 seconds to prepare your camp."),
                ("12:44:30", "Welcome to EverQuest Legends!"),
                ("12:44:30", "You have entered The Rathe Mountains."),
            ],
            "crawl done" => [("12:41:00", "You have completed the Dungeon Crawl and earned reward loot!")],
            "new instance" => [("12:45:45", "Player Standin creating instance Befallen 10543.")],
            _ => [("12:49:56", "You have entered West Commonlands.")],
        };
        var late = what == "over 30 minutes" ? TimeSpan.FromMinutes(28) : TimeSpan.Zero;
        string Back(string hms) => (TimeSpan.Parse(hms, CultureInfo.InvariantCulture) + late).ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);
        (string, string)[] back =
        [
            (Back("12:45:38"), "You have entered Befallen."),
            (Back("12:45:54"), "You have entered Befallen 4 (Refined)."),
            (Back("12:46:05"), "You gain experience! (1.041%)"),
            (Back("12:46:05"), "You have slain a sturdy skeleton!"),
            (Back("12:46:51"), "You gain experience! (5.250%)"),
            (Back("12:46:51"), "You have slain Asaka L`Rei!"),
            (Back("12:54:36"), "You gain experience! (7.381%)"),
            (Back("12:54:36"), "You have slain ice boned skeleton!"),
            (Back("12:54:52"), "You have entered Befallen."),
        ];
        var lines = BefallenFirstStint.Concat(between).Concat(back).OrderBy(l => l.Item1, StringComparer.Ordinal).ToList();
        var (_, s, _) = Run(Aug17, lines);
        var visits = Befallen4(s).OrderBy(v => v.Start).ToList();
        Assert.Equal(2, visits.Count);
        Assert.Equal((3, 3), (visits[0].Kills, visits[1].Kills));
        Assert.Equal(At(Aug17, Back("12:45:54")), visits[1].Start);
    }

    /// <summary>
    /// Sep 10, Plane of Sky 4: out to East Freeport and back in 63 s, then the crawl completes, the player quits and stands a
    /// moment in the open world of the same name. One visit, completed, with its pause; the open world with no kill is no row.
    /// Today's rule already does this, and the new one keeps it (21 of the log's 83 returns ended in a chest like this).
    /// </summary>
    [Fact]
    public void ComingBackIntoACrawlBeforeItsChestIsTheSameVisit()
    {
        var day = new DateTime(2026, 9, 10);
        var (_, s, _) = Run(day,
        [
            ("12:00:00", "Player Standin creating instance The Plane of Sky 1459."),
            ("12:00:32", "You have entered The Plane of Sky 4 (Refined)."),
            ("12:10:53", "You have slain a thunder spirit!"),
            ("12:30:52", "You have slain a heartsbane drake!"),
            ("12:31:04", "You have slain a greater sphinx!"),
            ("12:31:12", "You have slain a fatestealer drake!"),
            ("12:39:10", "You have entered East Freeport."),
            ("12:39:58", "You have entered The Plane of Sky."),
            ("12:40:13", "You have entered The Plane of Sky 4 (Refined)."),
            ("12:44:12", "You have slain a windrider drake!"),
            ("13:00:13", "You have completed the Dungeon Crawl and earned reward loot!"),
            ("13:01:13", "Standin has been removed from The Plane of Sky."),
            ("13:01:22", "You have entered The Plane of Sky."),
            ("13:02:16", "You have entered The Southern Desert of Ro."),
        ]);
        var v = Assert.Single(s.Closed);
        Assert.Equal((4, true, 5), (v.Difficulty, v.Completed, v.Kills));
        var p = Assert.Single(v.Pauses);
        Assert.Equal((At(day, "12:39:10"), At(day, "12:40:13")), (p.From, p.To));
    }

    /// <summary>
    /// Oct 7: out of East Commonlands 1 (Awakened), through Grobb, hunting in West Commonlands and East Commonlands, and back
    /// into the same instance 11 min 48 s later. The instance is one visit with its pause; each open-world stay with kills is a
    /// row of its own; Grobb, with none, is no row.
    /// </summary>
    [Fact]
    public void KillsInTheOpenWorldBetweenLeavingAndComingBackAreRowsOfTheirOwn()
    {
        var day = new DateTime(2026, 10, 7);
        var (_, s, _) = Run(day,
        [
            ("12:00:00", "You have entered East Commonlands 1 (Awakened)."),
            ("12:01:07", "You have slain orc centurion!"),
            ("12:01:39", "You have entered Grobb."),
            ("12:07:06", "You have entered West Commonlands."),
            ("12:10:40", "You have slain an orc legionnaire!"),
            ("12:10:48", "You have slain orc pawn!"),
            ("12:10:57", "You have slain an orc legionnaire!"),
            ("12:11:18", "You have entered East Commonlands."),
            ("12:11:31", "You have slain a shadow wolf!"),
            ("12:12:53", "You have slain a woodland lion!"),
            ("12:12:55", "You have slain a shadow wolf!"),
            ("12:13:27", "You have entered East Commonlands 1 (Awakened)."),
            ("12:13:44", "You have slain orc apprentice!"),
            ("12:13:47", "You have slain orc centurion!"),
            ("12:13:50", "You have slain orc centurion!"),
            ("12:13:52", "You have slain a giant spider!"),
            ("12:13:56", "You have slain a woodland lioness!"),
            ("12:14:48", "Player Standin creating instance East Commonlands 49."),
            ("12:15:19", "You have entered East Commonlands."),
        ]);
        var inst = Assert.Single(s.Closed, v => v.BaseZone == "East Commonlands" && v.Difficulty == 1);
        Assert.Equal(6, inst.Kills);
        var p = Assert.Single(inst.Pauses);
        Assert.Equal((At(day, "12:01:39"), At(day, "12:13:27")), (p.From, p.To));
        var open = s.Closed.Where(v => v.OpenWorld).OrderBy(v => v.Start).Select(v => (v.BaseZone, v.Kills, v.Start)).ToList();
        Assert.Equal([("West Commonlands", 3, At(day, "12:07:06")), ("East Commonlands", 3, At(day, "12:11:18"))], open);
    }

    /// <summary>
    /// Aug 5: logging in to the open world, six kills, a moment in the instance and on to the City of Guk, which is quit and
    /// left. A first evening with the log on: the open world's kills are a row, beside the instance's; the 12-second stint
    /// with no kill and the 8 seconds in the City of Guk's open world after the removal are no row.
    /// </summary>
    [Fact]
    public void AnEveningThatStartsInTheOpenWorldShowsItsRow()
    {
        var day = new DateTime(2026, 8, 5);
        var (_, s, _) = Run(day,
        [
            ("12:00:00", "Welcome to EverQuest Legends!"),
            ("12:00:00", "You have entered The Ruins of Old Guk."),
            ("12:02:11", "You gain experience! (3.316%)"),
            ("12:02:11", "You have slain a vis ghoul knight!"),
            ("12:02:45", "You gain experience! (3.520%)"),
            ("12:02:45", "You have slain a wan ghoul knight!"),
            ("12:03:04", "You gain experience! (3.520%)"),
            ("12:03:04", "You have slain a ghoul ritualist!"),
            ("12:03:24", "You gain experience! (1.639%)"),
            ("12:03:24", "You have slain a tal ghoul wizard!"),
            ("12:03:32", "You gain experience! (1.496%)"),
            ("12:03:32", "You have slain a tal ghoul wizard!"),
            ("12:03:55", "You gain experience! (3.037%)"),
            ("12:03:55", "You have slain a vis ghoul knight!"),
            ("12:04:17", "You have entered The Ruins of Old Guk 4 (Refined)."),
            ("12:04:29", "You have entered The City of Guk."),
            ("12:04:50", "Player Standin creating instance The City of Guk 154."),
            ("12:05:27", "You have entered The City of Guk 4 (Refined)."),
            ("12:08:10", "You gain experience! (3.550%)"),
            ("12:08:10", "You have slain the froglok shin lord!"),
            ("12:08:22", "You gain experience! (2.138%)"),
            ("12:08:22", "You have slain a froglok ton knight!"),
            ("12:08:45", "You gain experience! (1.911%)"),
            ("12:08:45", "You have slain a froglok vis shaman!"),
            ("12:11:14", "Standin has been removed from The City of Guk."),
            ("12:11:22", "You have entered The City of Guk."),
            ("12:11:55", "You have entered Oggok."),
        ]);
        Assert.Equal([("The Ruins of Old Guk", true, 6), ("The City of Guk", false, 3)],
            s.Closed.OrderBy(v => v.Start).Select(v => (v.BaseZone, v.OpenWorld, v.Kills)).ToList());
        var open = s.Closed.Single(v => v.OpenWorld);
        Assert.Equal((At(day, "12:00:00"), At(day, "12:04:17")), (open.Start, open.ExitedAt!.Value));
    }

    /// <summary>
    /// An open-world visit's time is zoning in to zoning out, less the idle rule an instance has (a gap over 3 minutes with no
    /// kill counts 3): 21 minutes in, an 18-minute gap counts 3, so 6 minutes. Today's stretch rule (first kill to last, plus a
    /// minute) would say 20. The lines are Oct 7's West Commonlands kills, spaced out.
    /// </summary>
    [Fact]
    public void AnOpenWorldVisitsTimeIsZoneInToZoneOutLessIdle()
    {
        var day = new DateTime(2026, 10, 7);
        var (_, s, o) = Run(day,
        [
            ("12:00:00", "You have entered West Commonlands."),
            ("12:01:00", "You gain experience! (2.100%)"),
            ("12:01:00", "You have slain an orc legionnaire!"),
            ("12:02:00", "You gain experience! (2.100%)"),
            ("12:02:00", "You have slain orc pawn!"),
            ("12:20:00", "You gain experience! (2.100%)"),
            ("12:20:00", "You have slain an orc legionnaire!"),
            ("12:21:00", "You have entered East Commonlands."),
        ]);
        var v = Assert.Single(s.Closed, x => x.OpenWorld);
        Assert.Equal(("West Commonlands", 3), (v.BaseZone, v.Kills));
        Assert.Equal(6.0, Math.Round(VisitStats.From(v, v.EndTime, o).ActiveMinutes, 1));
    }

    /// <summary>
    /// Thirty minutes with nothing in the log ends an open-world visit as it does an instance's; kills after it, with no zone
    /// line, start the next visit in the same zone at the first line after the silence.
    /// </summary>
    [Fact]
    public void ThirtyMinutesWithNothingInTheLogEndsAnOpenWorldVisit()
    {
        var day = new DateTime(2026, 10, 7);
        var (_, s, _) = Run(day,
        [
            ("12:00:00", "You have entered West Commonlands."),
            ("12:01:00", "You have slain an orc legionnaire!"),
            ("12:02:00", "You have slain orc pawn!"),
            ("12:40:00", "You have slain an orc legionnaire!"),
            ("12:41:00", "You have slain orc pawn!"),
            ("12:42:00", "You have entered East Commonlands."),
        ]);
        var rows = s.Closed.Where(v => v.OpenWorld).OrderBy(v => v.Start).ToList();
        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.Equal(("West Commonlands", 2), (r.BaseZone, r.Kills)));
        Assert.Equal((At(day, "12:02:00"), At(day, "12:40:00")), (rows[0].ExitedAt!.Value, rows[1].Start));
    }

    /// <summary>
    /// A relevel takes every visit it earned XP on and ends at the ding to the cap wherever it lands: here a crawl from 1 to
    /// 49, quit, and the ding to 50 in the open world after it. No hunting stretches are given: the open world is visits now.
    /// </summary>
    [Fact]
    public void ARelevelEndsAtTheDingToFiftyOnAnOpenWorldRow()
    {
        var sink = new TrackerTests.Sink();
        var o = new TrackerOptions();
        var e = new PathfinderEngine("Standin", o, sink);
        var t = new DateTime(2026, 11, 10, 12, 0, 0);
        void Line(string body) => e.ProcessLine(L(t, body));
        Line("You have gained the ability \"Race Reincarnation: Ogre\" at a cost of 0 ability points.");
        foreach (var c in new[] { "Warrior", "Cleric", "Rogue" })
            Line($"You have gained the ability \"Class Reincarnation: {c}\" at a cost of 0 ability points.");
        t = t.AddMinutes(5);
        Line("[1 WAR/CLR/ROG] Standin (Ogre) ZONE: Cabilis East (cabeast)");
        t = t.AddMinutes(1);
        Line("You have entered New Sebilis Expedition 4 (Refined).");
        for (int level = 2; level <= 49; level++)
        {
            t = t.AddSeconds(90);
            Line("You gain experience! (50.000%)");
            Line("You have slain a froglok krup knight!");
            t = t.AddSeconds(90);
            Line("You gain experience! (50.000%)");
            Line("You have slain a froglok krup knight!");
            Line($"You have gained a level! Welcome to level {level}!");
        }
        t = t.AddMinutes(1);
        Line("You have completed the Dungeon Crawl and earned reward loot!");
        t = t.AddSeconds(7);
        Line("Standin has been removed from New Sebilis Expedition.");
        t = t.AddSeconds(9);
        Line("You have entered Cabilis East.");
        t = t.AddMinutes(2);
        Line("You gain experience! (60.000%)");
        Line("You have slain a froglok krup knight!");
        t = t.AddMinutes(2);
        Line("You gain experience! (60.000%)");
        Line("You have slain a froglok krup knight!");
        Line("You have gained a level! Welcome to level 50!");
        t = t.AddMinutes(1);
        Line("You have entered Lake of Ill Omen.");
        e.Flush();

        var open = Assert.Single(sink.Closed, v => v.OpenWorld);
        var j = Assert.Single(Journeys.Build(new List<Visit>(sink.Closed), e.State, o));
        Assert.Equal((50, true), (j.LevelNow, j.Done));
        Assert.Contains(open.Id, j.CrawlIds);   // Build does not set VisitIds (the service does, from Stretches.VisitsOf); CrawlIds is the visits it was built from
    }
    /// <summary>
    /// The user, 11-30: going into another difficulty of the same place with no new instance made is a new visit, as today (66
    /// times in the log, Nektropos Castle 3 to 4). Aug 17's Befallen 4, out to the open world and into Befallen 3 4 minutes later.
    /// The rule's "same zone name" is the whole name with its difficulty, never the place alone.
    /// </summary>
    [Fact]
    public void GoingIntoAnotherDifficultyOfTheSamePlaceIsANewVisit()
    {
        var (_, s, _) = Run(Aug17, BefallenFirstStint.Concat(new[]
        {
            ("12:45:38", "You have entered Befallen."),
            ("12:45:54", "You have entered Befallen 3 (Refined)."),
            ("12:46:05", "You gain experience! (1.041%)"),
            ("12:46:05", "You have slain a sturdy skeleton!"),
            ("12:54:52", "You have entered Befallen."),
        }));
        var inst = s.Closed.Where(v => v.BaseZone == "Befallen" && !v.OpenWorld).OrderBy(v => v.Start).Select(v => (v.Difficulty, v.Kills)).ToList();
        Assert.Equal([((int?)4, 3), ((int?)3, 1)], inst);
    }

    /// <summary>
    /// Camping out ends an open-world visit at the camp, not at the next login: Oct 7's West Commonlands, camped, and back in
    /// the same zone 10 minutes later (inside the 30-minute idle limit). Two rows, the first ending by the camp's 30 seconds.
    /// </summary>
    [Fact]
    public void CampingOutEndsAnOpenWorldVisitAtTheCamp()
    {
        var day = new DateTime(2026, 10, 7);
        var (_, s, _) = Run(day,
        [
            ("12:00:00", "You have entered West Commonlands."),
            ("12:01:00", "You have slain an orc legionnaire!"),
            ("12:02:00", "You have slain orc pawn!"),
            ("12:02:30", "It will take you about 30 seconds to prepare your camp."),
            ("12:13:00", "Welcome to EverQuest Legends!"),
            ("12:13:00", "You have entered West Commonlands."),
            ("12:14:00", "You have slain an orc legionnaire!"),
            ("12:15:00", "You have slain orc pawn!"),
            ("12:16:00", "You have entered East Commonlands."),
        ]);
        var rows = s.Closed.Where(v => v.OpenWorld).OrderBy(v => v.Start).ToList();
        Assert.Equal(2, rows.Count);
        Assert.InRange(rows[0].ExitedAt!.Value, At(day, "12:02:00"), At(day, "12:03:00"));
        Assert.Equal(At(day, "12:13:00"), rows[1].Start);
    }

    /// <summary>
    /// Judged like for like: an open-world visit is the same place to Ask and to its verdict as the open-world hunts are today
    /// ("Zone · open world", type "open world"), never the instance of the same name. Aug 5's Ruins of Old Guk and its D4.
    /// </summary>
    [Fact]
    public void AnOpenWorldVisitIsItsOwnPlaceNeverTheInstanceOfTheSameName()
    {
        var day = new DateTime(2026, 8, 5);
        var (_, s, o) = Run(day,
        [
            ("12:00:00", "You have entered The Ruins of Old Guk."),
            ("12:02:11", "You gain experience! (3.316%)"),
            ("12:02:11", "You have slain a vis ghoul knight!"),
            ("12:02:45", "You gain experience! (3.520%)"),
            ("12:02:45", "You have slain a wan ghoul knight!"),
            ("12:04:00", "Player Standin creating instance The Ruins of Old Guk 155."),
            ("12:04:17", "You have entered The Ruins of Old Guk 4 (Refined)."),
            ("12:05:11", "You gain experience! (3.316%)"),
            ("12:05:11", "You have slain a vis ghoul knight!"),
            ("12:06:00", "You have entered The Ruins of Old Guk."),
        ]);
        LevelingSegment Seg(Visit v) => LevelingSegment.From(VisitStats.From(v, v.EndTime, o));
        var open = Seg(Assert.Single(s.Closed, v => v.OpenWorld));
        var inst = Seg(Assert.Single(s.Closed, v => !v.OpenWorld));
        Assert.Equal((LevelingSegment.OpenPlace("The Ruins of Old Guk"), "open world"), (open.Place, open.Type));
        Assert.NotEqual(inst.Place, open.Place);
    }

    /// <summary>
    /// Oct 1 (the real lines, the character renamed, the day's clock as logged): open-world hunting in Nagafen's Lair takes the
    /// character from 30 to 33, then an instance of it is made and entered; 27 minutes after leaving it another loadout dings to 33 in
    /// the open world. The crawl is still the 33 to 34 it was, as before open-world visits
    /// (found by comparing the shared units against the build before).
    /// </summary>
    [Fact]
    public void ACrawlEnteredAfterAnOpenWorldVisitStartsAtTheLevelTheVisitEndedAt()
    {
        var (_, s, _) = Run(new DateTime(2026, 10, 1), new (string, string)[]
        {
            ("11:38:36", "Welcome to EverQuest Legends!"),
            ("11:38:36", "You have entered Nagafen's Lair."),
            ("11:39:00", "[30 MNK/SHM/NEC] Standin (Froglok) ZONE: Nagafen's Lair (nagafen)"),
            ("11:42:07", "You gain experience! (2.936%)"),
            ("11:42:07", "You have slain a greater kobold!"),
            ("11:51:22", "You have gained a level! Welcome to level 31!"),
            ("12:01:32", "You have gained a level! Welcome to level 32!"),
            ("12:19:01", "You have gained a level! Welcome to level 33!"),
            ("12:19:01", "You gain experience! (2.056%)"),
            ("12:19:01", "You have slain a greater kobold!"),
            ("12:19:51", "Player Standin creating instance Nagafen's Lair 1523."),
            ("12:20:22", "You have entered Nagafen's Lair."),
            ("12:20:33", "You gain experience! (2.141%)"),
            ("12:20:33", "You have slain a greater kobold!"),
            ("12:30:38", "You have gained a level! Welcome to level 34!"),
            ("12:37:21", "You have entered The Northern Plains of Karana."),
            ("13:02:01", "You have entered The Lair of the Splitpaw."),
            ("13:02:12", "You gain experience! (0.389%)"),
            ("13:02:12", "You have slain a gnoll!"),
            ("13:04:14", "You have gained a level! Welcome to level 33!"),   // another loadout, 27 minutes after the crawl was left
            ("13:04:30", "[33 SHD/SHM/WIZ] Standin (Iksar) ZONE: The Lair of the Splitpaw (paw)"),
        });
        var open = Assert.Single(s.Closed, v => v.OpenWorld && v.Zone == "Nagafen's Lair");
        var crawl = Assert.Single(s.Closed, v => !v.OpenWorld);
        Assert.Equal((30, 33), (open.LevelStart, open.LevelEnd));
        Assert.Equal((33, 34), (crawl.LevelStart, crawl.LevelEnd));
        // the loadout that dinged 27 minutes on is not the crawl's: its trio and race stay what its own /who said
        Assert.Equal(("MNK/SHM/NEC", "Froglok"), (crawl.Trio, crawl.Race));
    }

    /// <summary>
    /// A mob hit in the zone before is killed after the zone line: the seconds it took are not counted from before the visit
    /// began (the designer's real rows read 91453 and 211112 seconds a kill).
    /// </summary>
    [Fact]
    public void AnOpenWorldKillsSecondsAreNeverCountedFromBeforeTheVisitBegan()
    {
        var (_, s, _) = Run(new DateTime(2026, 11, 3), new (string, string)[]
        {
            ("11:00:00", "You have entered The Feerrott."),
            ("11:50:00", "You slash a gnoll for 10 points of damage."),
            ("12:00:00", "You have entered The Plane of Fear."),
            ("12:00:30", "You gain experience! (3.316%)"),
            ("12:00:30", "You have slain a gnoll!"),
            ("12:01:10", "You slash a wraith for 10 points of damage."),
            ("12:01:20", "You gain experience! (3.316%)"),
            ("12:01:20", "You have slain a wraith!"),
        });
        var v = Assert.Single(s.Closed, x => x.OpenWorld && x.Zone == "The Plane of Fear");
        Assert.Equal(2, v.Kills);
        Assert.Equal(new[] { 10.0 }, v.KillSeconds);
    }

    /// <summary>
    /// The designer's real rows: every open-world row had no kind and so no verdict. Judged like for like against your own visits
    /// to the zone, with no better-place chip; a zone the log never named is judged by nothing.
    /// </summary>
    [Fact]
    public void AnOpenWorldVisitIsJudgedAgainstYourOwnVisitsToTheZone()
    {
        var (_, s, o) = Run(new DateTime(2026, 11, 3), new (string, string)[]
        {
            ("11:00:00", "You have entered The Plane of Fear."),
            ("11:01:00", "You gain experience! (3.316%)"),
            ("11:01:00", "You have slain a gnoll!"),
            ("11:05:00", "You have gained a level! Welcome to level 47!"),
            ("11:06:00", "You have entered The Feerrott."),
            ("12:00:00", "You have entered The Plane of Fear."),
            ("12:01:00", "You gain experience! (3.316%)"),
            ("12:01:00", "You have slain a gnoll!"),
            ("12:05:00", "You have gained a level! Welcome to level 48!"),
            ("12:06:00", "You have entered The Feerrott."),
        });
        var segs = s.Closed.Where(v => v.OpenWorld && v.Zone == "The Plane of Fear")
            .Select(v => LevelingSegment.From(VisitStats.From(v, v.EndTime, o))).ToList();
        Assert.Equal(2, segs.Count);
        var byPlace = segs.GroupBy(x => x.Place).ToDictionary(g => g.Key, g => g.ToList());
        var map = Verdicts.JudgeAll(segs, [], byPlace, o.FarmDifficulties, o);
        Assert.Equal(2, map.Count);
        Assert.All(map.Values, v => { Assert.Equal(VisitKinds.Leveling, v.Kind); Assert.Null(v.Place); });
    }

    [Fact]
    public void AVisitFromTheLogsFirstLineSaysItsZoneIsUnknownToThePage()
    {
        var (_, s, o) = Run(new DateTime(2026, 11, 3), new (string, string)[]
        {
            ("11:00:00", "You gain experience! (3.316%)"),
            ("11:00:00", "You have slain a gnoll!"),
            ("11:30:00", "You have entered The Feerrott."),
            ("11:31:00", "You gain experience! (3.316%)"),
            ("11:31:00", "You have slain a gnoll!"),
        });
        var rows = s.Closed.Where(v => v.OpenWorld).Select(v => VisitStats.From(v, v.EndTime, o)).OrderBy(v => v.Start).ToList();
        Assert.Equal([true, false], rows.Select(r => r.UnknownZone));
    }

    /// <summary>
    /// Oct 1-2 (the real lines, the character renamed): at 40 as RNG/BRD/ROG, then hours later a crawl you Quit at 01:43, one kill, and a
    /// /who at 01:48 (4 minutes after leaving) that says 50 PAL/MNK/SHM: the crawl's own loadout, unseen until then. Before open-world
    /// visits the Quit crawl stayed the visit paused and the /who named it; it must still (the real log has no /who from 19:20 to 01:48).
    /// </summary>
    [Fact]
    public void AWhoFourMinutesAfterQuittingACrawlNamesTheCrawlsLoadout()
    {
        var (_, s, _) = Run(new DateTime(2026, 10, 1), new (string, string)[]
        {
            ("18:16:27", "[36 RNG/BRD/ROG] Standin (Froglok) <Guild One> ZONE: The Lair of the Splitpaw (paw)"),
            ("18:21:59", "You have gained a level! Welcome to level 37!"),
            ("18:38:30", "You have gained a level! Welcome to level 38!"),
            ("19:01:07", "You have gained a level! Welcome to level 39!"),
            ("19:20:30", "You have gained a level! Welcome to level 40!"),
            ("1.01:39:37", "Standin has been removed from Nagafen's Lair - Solo."),
            ("1.01:39:47", "You have entered Nagafen's Lair."),
            ("1.01:40:00", "Player Standin creating instance Nagafen's Lair 1893."),
            ("1.01:40:32", "You have entered Nagafen's Lair - Solo 4 (Refined)."),
            ("1.01:43:18", "You gain experience!"),
            ("1.01:43:18", "You have slain Lord Nagafen!"),
            ("1.01:43:31", "Standin has been removed from Nagafen's Lair - Solo."),
            ("1.01:43:42", "You have entered Nagafen's Lair."),
            ("1.01:46:55", "You have entered The Rathe Mountains."),
            ("1.01:48:01", "[25 MNK/ROG/SHM] Other (Iksar) <Guild Two> ZONE: The Rathe Mountains (rathemtn)"),
            ("1.01:48:01", "[50 PAL/MNK/SHM] Standin (Froglok) <Guild One> ZONE: The Rathe Mountains (rathemtn)"),
        });
        var crawl = Assert.Single(s.Closed, v => !v.OpenWorld && v.Difficulty == 4);
        Assert.Equal(("PAL/MNK/SHM", true, 50), (crawl.Trio, crawl.TrioConfirmed, crawl.LevelEnd));
    }

    /// <summary>
    /// Aug 10 (the real lines, the character renamed): East Freeport 1 with one kill, out for 25 minutes (a /who at 42 as PAL/MNK/ENC in
    /// between), back into it with no new instance, and the next /who says 50 PAL/MNK/SHM. A level that jumps instead of going up one is
    /// another loadout, so it ends the right to return, as a removal does: two visits, the second one the 50's.
    /// </summary>
    [Fact]
    public void ALevelThatJumpsAfterComingBackMakesTheReturnANewVisit()
    {
        var (_, s, _) = Run(new DateTime(2026, 8, 10), new (string, string)[]
        {
            ("02:44:51", "You have entered East Freeport."),
            ("02:48:43", "You have entered East Freeport 1 (Awakened)."),
            ("02:49:08", "You have slain a fire beetle!"),
            ("02:49:33", "You have entered The Northern Desert of Ro."),
            ("02:49:42", "You have slain a dune spiderling!"),
            ("02:50:06", "You have slain a desert spiderling!"),
            ("03:03:49", "[42 PAL/MNK/ENC] Standin (Froglok) <Guild One> ZONE: East Commonlands (ecommons)"),
            ("03:04:17", "You have slain a spiderling!"),
            ("03:12:28", "You have entered East Freeport."),
            ("03:13:53", "You have entered East Freeport 1 (Awakened)."),
            ("03:17:55", "[50 PAL/MNK/SHM] Standin (Froglok) <Guild One> ZONE: East Freeport 1 (freporte)"),
            ("03:18:46", "You have entered West Freeport."),
        });
        var visits = s.Closed.Where(v => !v.OpenWorld && v.BaseZone == "East Freeport").OrderBy(v => v.Start).ToList();
        Assert.Equal(2, visits.Count);
        Assert.Equal((42, 1), (visits[0].LevelEnd, visits[0].Kills));
        Assert.Equal((50, "PAL/MNK/SHM"), (visits[1].LevelEnd, visits[1].Trio));
    }

    /// <summary>
    /// Sep 30 (the real lines, the character renamed): a Clan Crushbone crawl from 13 to 17, left unfinished at 19:57 and never come back to.
    /// 24 minutes on, a /who shows 26 (another loadout, a different trio) and a ding to 27: the crawl ends at 17, the level it was left at.
    /// </summary>
    [Fact]
    public void ACrawlLeftAndNeverReturnedToEndsAtTheLevelItWasLeftAt()
    {
        var (_, s, _) = Run(new DateTime(2026, 9, 30), new (string, string)[]
        {
            ("18:47:58", "[13 PAL/MNK/MAG] Standin (Ogre) <Guild One> ZONE: Clan Crushbone (crushbone)"),
            ("18:48:15", "Player Standin creating instance Clan Crushbone 61."),
            ("18:48:46", "You have entered Clan Crushbone."),
            ("18:48:56", "You have slain orc centurion!"),
            ("18:49:18", "You have slain orc centurion!"),
            ("18:53:27", "You have gained a level! Welcome to level 14!"),
            ("19:08:53", "You have gained a level! Welcome to level 15!"),
            ("19:23:07", "You have gained a level! Welcome to level 16!"),
            ("19:46:42", "You have gained a level! Welcome to level 17!"),
            ("19:58:20", "You have entered Misty Thicket."),
            ("20:11:20", "You have entered The Northern Desert of Ro."),
            ("20:15:29", "You have entered Misty Thicket."),
            ("20:20:04", "You have entered The Liberated Citadel of Runnyeye."),
            ("20:21:39", "[26 PAL/RNG/MNK] Standin (Ogre) <Guild One> ZONE: The Liberated Citadel of Runnyeye (runnyeye)"),
            ("20:26:31", "You have gained a level! Welcome to level 27!"),
        });
        var crawl = Assert.Single(s.Closed, v => !v.OpenWorld && v.BaseZone == "Clan Crushbone");
        Assert.Equal((13, 17), (crawl.LevelStart, crawl.LevelEnd));
    }

    private static (string, string)[] EastFreeportLeft(params (string, string)[] whileOut) => new (string, string)[]
    {
        ("02:48:43", "You have entered East Freeport 1 (Awakened)."),
        ("02:49:00", "[42 PAL/MNK/ENC] Standin (Froglok) <Guild One> ZONE: East Freeport 1 (freporte)"),
        ("02:49:08", "You have slain a fire beetle!"),
        ("02:49:33", "You have entered The Northern Desert of Ro."),
        ("02:50:06", "You have slain a desert spiderling!"),
    }.Concat(whileOut).Concat(new (string, string)[]
    {
        ("03:12:28", "You have entered East Freeport."),
        ("03:13:53", "You have entered East Freeport 1 (Awakened)."),
        ("03:14:20", "You have slain a fire beetle!"),
        ("03:18:46", "You have entered West Freeport."),
    }).ToArray();

    /// <summary>A level that jumps, read in the /who while the crawl is out, is another loadout: coming back is a new visit.</summary>
    [Fact]
    public void AWhoWhileOutThatShowsAnotherLevelEndsTheRightToReturn()
    {
        var (_, s, _) = Run(new DateTime(2026, 8, 10), EastFreeportLeft(
            ("02:55:17", "[50 PAL/MNK/SHM] Standin (Froglok) <Guild One> ZONE: East Commonlands (ecommons)")));
        var visits = s.Closed.Where(v => !v.OpenWorld && v.BaseZone == "East Freeport").OrderBy(v => v.Start).ToList();
        Assert.Equal(2, visits.Count);
        Assert.Equal(42, visits[0].LevelEnd);
    }

    /// <summary>A loadout swap to another slot while the crawl is out (no login near it) is another loadout: coming back is a new visit.</summary>
    [Fact]
    public void ASwapWhileOutEndsTheRightToReturn()
    {
        var day = new DateTime(2026, 8, 10);
        var sink = new TrackerTests.Sink();
        var e = new PathfinderEngine("Standin", new TrackerOptions(), sink);
        var all = EastFreeportLeft();
        int row = 0;
        foreach (var (hms, body) in all.Where(l => string.CompareOrdinal(l.Item1, "02:55:17") < 0)) e.ProcessLine(L(At(day, hms), body));
        e.Queue(++row, new LoadoutSwapped(At(day, "02:55:17"), 4));
        foreach (var (hms, body) in all.Where(l => string.CompareOrdinal(l.Item1, "02:55:17") >= 0)) e.ProcessLine(L(At(day, hms), body));
        e.ProcessLine(L(At(day, "03:18:46").AddMinutes(45), "Welcome to EverQuest Legends!"));
        e.Flush();
        var visits = sink.Closed.Where(v => !v.OpenWorld && v.BaseZone == "East Freeport").OrderBy(v => v.Start).ToList();
        Assert.Equal(2, visits.Count);
        Assert.Equal(42, visits[0].LevelEnd);
    }

    /// <summary>A ding that jumps the level while the crawl is out is the same: the stay since is a visit of its own.</summary>
    [Fact]
    public void ALevelThatJumpsWhileOutEndsTheRightToReturn()
    {
        var (_, s, _) = Run(new DateTime(2026, 8, 10), EastFreeportLeft(
            ("02:55:17", "You have gained a level! Welcome to level 50!")));
        var visits = s.Closed.Where(v => !v.OpenWorld && v.BaseZone == "East Freeport").OrderBy(v => v.Start).ToList();
        Assert.Equal(2, visits.Count);
        Assert.Equal(42, visits[0].LevelEnd);
    }

    /// <summary>A /who of the same loadout 13 minutes after leaving doesn't freeze the crawl: a return within 30 minutes keeps its dings.</summary>
    [Fact]
    public void ASameLoadoutWhoPastTenMinutesLeavesTheReturnOpen()
    {
        var (_, s, _) = Run(new DateTime(2026, 8, 10), EastFreeportLeft(
            ("03:03:49", "[42 PAL/MNK/ENC] Standin (Froglok) <Guild One> ZONE: East Commonlands (ecommons)"))
            .Take(6).Concat(new (string, string)[]
            {
                ("03:03:49", "[42 PAL/MNK/ENC] Standin (Froglok) <Guild One> ZONE: East Commonlands (ecommons)"),
                ("03:12:28", "You have entered East Freeport."),
                ("03:13:53", "You have entered East Freeport 1 (Awakened)."),
                ("03:15:00", "You have gained a level! Welcome to level 43!"),
                ("03:18:46", "You have entered West Freeport."),
            }).ToArray());
        var visit = Assert.Single(s.Closed, v => !v.OpenWorld && v.BaseZone == "East Freeport");
        Assert.Equal(43, visit.LevelEnd);
    }

    /// <summary>A ding the next level up, outside a crawl left over 10 minutes ago, doesn't end it: a return within 30 minutes keeps its later dings.</summary>
    [Fact]
    public void ADingOutsideACrawlLeftOverTenMinutesAgoDoesntLoseTheDingsAfterAReturn()
    {
        var (_, s, _) = Run(new DateTime(2026, 8, 10), EastFreeportLeft(
            ("03:03:49", "You have gained a level! Welcome to level 43!"))
            .Take(6).Concat(new (string, string)[]
            {
                ("03:12:28", "You have entered East Freeport."),
                ("03:13:53", "You have entered East Freeport 1 (Awakened)."),
                ("03:15:00", "You have gained a level! Welcome to level 44!"),
                ("03:18:46", "You have entered West Freeport."),
            }).ToArray());
        var visit = Assert.Single(s.Closed, v => !v.OpenWorld && v.BaseZone == "East Freeport");
        Assert.Equal(44, visit.LevelEnd);
    }

    /// <summary>The overlay's SESSION counts crawls: an open-world visit is none, and doesn't end the crawls before it.</summary>
    [Fact]
    public void AnOpenWorldVisitIsNoPartOfTheSessionsCrawls()
    {
        var t0 = new DateTime(2026, 11, 29, 20, 0, 0);
        Visit V(string id, string zone, bool open, int startMin, int mins) => new()
        {
            Id = id,
            Zone = zone,
            BaseZone = zone,
            Difficulty = open ? 0 : 4,
            OpenWorld = open,
            Closed = true,
            Start = t0.AddMinutes(startMin),
            ActiveSeconds = mins * 60,
            ExitedAt = t0.AddMinutes(startMin + mins),
        };
        var crawl = V("c", "Castle of Mistmoore", false, 0, 20);
        var open = V("o", "Castle of Mistmoore", true, 22, 10);
        Assert.Empty(SessionStats.CurrentSession(new[] { open }));
        Assert.Same(crawl, Assert.Single(SessionStats.CurrentSession(new[] { crawl, open })));
    }
}
