using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// What Plan's two parts and Home's words are told (docs/specs/relevel-words.md, part 1): the count of reincarnations made, the classes
/// climbing on the trio on now, the classes below the cap, and the one rank the log can't pin. Hand-made relevels and members: the page
/// draws these answers and works out none of them.
/// </summary>
public class RelevelWordsTests
{
    private static readonly DateTime Day = new(2026, 12, 1, 12, 0, 0);

    private static TrioRelevel Relevel(string trio, bool open, int from, int to, params ClimberSpan[] climbers) =>
        new(trio, trio, "Human", Day, Day.AddHours(2), from, to, !open, open ? RelevelEnd.Open : RelevelEnd.Cap) { Climbers = climbers, Cap = 50 };

    private static MemberState Cls(string name, int? level, string? lastTrio = null, DateTime? last = null, int rank = 1) =>
        new(name, false, level, rank, true, null, lastTrio, last);

    private static MemberState Race(string name, int? level) => new(name, true, level, 0, true, null, null, null);

    /// <summary>
    /// A roster as the engine makes it: each rank set by <see cref="Roster.SetRank"/> from what the log stated (<c>Logged</c>), saw made (<c>Seen</c>) or the player entered,
    /// the log having come late. So a class is unsure only where the engine makes it so: a stated rank below 3, nothing seen and nothing entered.
    /// </summary>
    private static Roster WithRanks(params (string Class, int Logged, int Seen, int? Entered)[] rows)
    {
        var r = new Roster { LogCameLate = true };
        foreach (var (c, logged, seen, entered) in rows)
        {
            var i = r.Class(c);
            if (logged > 0) { i.LoggedRank = logged; i.LoggedAt = Day.AddDays(-10); }
            for (int k = 0; k < seen; k++) i.Seen.Add(Day.AddDays(-k - 1));
            Roster.SetRank(i, entered is { } n ? new EnteredCount(n, Day.AddDays(-30)) : null, r.LogCameLate);
        }
        return r;
    }

    private static PlanMade Plan => new(1, 2, "going");

    [Fact]
    public void ThirteenMadeWhileItsClassesLevelIsThirteenOfFortyEight()
    {
        // 12 in the plan are done or leveling, one played before the plan: 13 made of 48 (the plan's own 47 and the 1 before it).
        var p = RelevelWords.Made(before: 1, done: 12, planRuns: 47, leveling: 1);
        Assert.Equal(13, p.Made); Assert.Equal(48, p.Of); Assert.Equal("going", p.State);
        // At the cap between two reincarnations it is the same 13: one lower than the old "run 14".
        Assert.Equal(13, RelevelWords.Made(1, 12, 47, 0).Made);
    }

    [Fact]
    public void NothingMadeAllMadeAndDoneEachHaveTheirOwnState()
    {
        Assert.Equal("none", RelevelWords.Made(0, 0, 48, 0).State);
        Assert.Equal("allMade", RelevelWords.Made(0, 48, 48, 2).State);   // all 48 made, two still below the cap
        var done = RelevelWords.Made(0, 48, 48, 0);
        Assert.Equal("done", done.State); Assert.Equal(48, done.Made);
    }

    [Fact]
    public void AReincarnationsMembersAreTheRaceAndClassesWithTheirLevels()
    {
        var members = new[] { Race("Human", 38), Cls("BRD", 38), Cls("SHM", 38), Cls("ROG", 1), Cls("WAR", 50) };
        var got = RelevelWords.MembersOf("Human", ["BRD", "SHM", "ROG"], members);
        Assert.Equal(["HUM 38", "BRD 38", "SHM 38", "ROG 1"], got.Select(m => $"{m.Member} {m.Level}"));
    }

    [Fact]
    public void ANeverSeenMemberHasNoLevelSoItIsLeftOut()
    {
        var got = RelevelWords.MembersOf("Human", ["BRD", "SHM", "ROG"], [Race("Human", 38), Cls("BRD", 38), Cls("SHM", null)]);
        Assert.DoesNotContain(got, m => m.Member == "SHM");
    }

    [Fact]
    public void TheTrioOnNowNamesTheClassesClimbingRaceFirst()
    {
        var now = Relevel("BRD/SHD/SHM", open: true, 38, 38, new ClimberSpan("Human", true, 38, 38), new ClimberSpan("SHM", false, 38, 38), new ClimberSpan("BRD", false, 38, 38));
        var d = RelevelWords.Of(Plan, 50, "SHD/SHM/BRD", [now], [], new Roster());
        Assert.Equal("HUM, BRD, SHM", d.Now!.Name);
        Assert.Equal("BRD/SHD/SHM", d.Now.Trio);
        Assert.Null(d.Now.Helping);
    }

    [Fact]
    public void ACarryNamesOnlyTheClassesThatClimb()
    {
        var now = Relevel("BRD/DRU/WAR", open: true, 1, 10, new ClimberSpan("Human", true, 1, 10), new ClimberSpan("BRD", false, 1, 10));
        Assert.Equal("HUM, BRD", RelevelWords.Of(Plan, 50, "WAR/DRU/BRD", [now], [], new Roster()).Now!.Name);
    }

    [Fact]
    public void AHelperAtItsLevelSaysWhenItLevelsAgain()
    {
        var now = Relevel("BRD/SHD/SHM", open: true, 10, 20, new ClimberSpan("SHM", false, 10, 20)) with { Helping = [new Wait("BRD", 25)] };
        var one = RelevelWords.Of(Plan, 50, "SHD/SHM/BRD", [now], [], new Roster()).Now!;
        Assert.Equal("BRD 25 helps: it levels again once SHM reaches 25.", one.Helping);
        var two = RelevelWords.Of(Plan, 50, "SHD/SHM/BRD", [now with { Helping = [new Wait("BRD", 25), new Wait("CLR", 22)] }], [], new Roster()).Now!;
        Assert.Equal("BRD 25 and CLR 22 help: they level again as SHM reaches them.", two.Helping);
    }

    [Fact]
    public void NoRelevelOnNowForTheTrioMeansNothingClimbing()
    {
        var other = Relevel("CLR/ENC/MNK", open: true, 31, 31, new ClimberSpan("MNK", false, 31, 31));
        Assert.Null(RelevelWords.Of(Plan, 50, "WAR/DRU/BRD", [other], [], new Roster()).Now);
        Assert.Null(RelevelWords.Of(Plan, 50, null, [other], [], new Roster()).Now);   // the loadout not known
        var finished = Relevel("BRD/DRU/WAR", open: false, 1, 50, new ClimberSpan("BRD", false, 1, 50));
        Assert.Null(RelevelWords.Of(Plan, 50, "WAR/DRU/BRD", [finished], [], new Roster()).Now);
    }

    [Fact]
    public void ClassesBelowTheCapNotOnTheLoadoutAreParkedWithWhereTheyLastLeveled()
    {
        var members = new[]
        {
            Cls("MNK", 31, "CLR/ENC/MNK", Day.AddDays(-3)), Cls("ROG", 1), Cls("WAR", 50, "WAR/DRU/BRD", Day), Cls("BRD", 20, "WAR/DRU/BRD", Day), Cls("SHD", null), Race("Human", 31),
        };
        var below = RelevelWords.Of(Plan, 50, "WAR/DRU/BRD", [], members, new Roster()).Below;
        Assert.Equal(["MNK 31 CLR/ENC/MNK", "ROG 1 "], below.Select(b => $"{b.Class} {b.Level} {b.LastTrio}"));   // BRD is on now, WAR at the cap, SHD never placed, the race isn't a class
        Assert.Equal(Day.AddDays(-3), below[0].LastEarned);
        Assert.Null(below[1].LastEarned);
    }

    /// <summary>A class on the trio on now is never parked, at level 1 and never leveled too (the shots once listed ROG parked on BER/PAL/ROG: a made-up list, not this answer).</summary>
    [Fact]
    public void AClassOnTheTrioOnNowIsNeverParkedEvenAtLevelOne()
    {
        var members = new[] { Cls("BER", 1), Cls("PAL", 1), Cls("ROG", 1), Cls("MNK", 31, "CLR/ENC/MNK", Day.AddDays(-3)) };
        var below = RelevelWords.Of(Plan, 50, "BER/PAL/ROG", [], members, new Roster()).Below;
        Assert.Equal(["MNK"], below.Select(b => b.Class));
    }

    /// <summary>Home's "3 days ago" is the engine's number, not the page's clock (docs/engineering.md, rule 14).</summary>
    [Fact]
    public void ParkedClassesSayHowManyDaysAgoTheyLastLeveled()
    {
        var members = new[] { Cls("MNK", 31, "CLR/ENC/MNK", Day.AddDays(-3)), Cls("BRD", 20, "WAR/DRU/BRD", Day.AddHours(-2)), Cls("ROG", 1) };
        var below = RelevelWords.Of(Plan, 50, null, [], members, new Roster(), now: Day).Below.ToDictionary(b => b.Class);
        Assert.Equal(3, below["MNK"].DaysAgo);
        Assert.Equal(0, below["BRD"].DaysAgo);
        Assert.Null(below["ROG"].DaysAgo);   // never leveled since it reincarnated: no day to count from
    }

    /// <summary>A plan row's XP reads "+≈" while the class its penalty follows isn't known; a played one never does.</summary>
    [Fact]
    public void APlanRowIsMarkedApproximateWhileItsTriosRankIsUnknown()
    {
        var roster = WithRanks(("SHM", 2, 0, null), ("BRD", 0, 1, null), ("SHD", 0, 0, 0), ("WAR", 4, 0, null));
        CampaignRun Run(int n, string state, params string[] classes) => new(n, 0, "Human", classes, state, 1, 1.2, [], []);
        var runs = RelevelWords.Annotate([Run(1, "done", "SHD", "SHM", "BRD"), Run(2, "next", "SHD", "SHM", "BRD"), Run(3, "planned", "WAR", "SHM", "BRD")], [], roster);
        Assert.Equal([false, true, false], runs.Select(r => r.XpUnsure));   // WAR x4 beside an unknown SHM can't change the number
    }

    [Fact]
    public void WithTheLoadoutUnknownEveryClassBelowTheCapIsListed()
    {
        var below = RelevelWords.Of(Plan, 50, null, [], [Cls("BRD", 20, "WAR/DRU/BRD", Day), Cls("MNK", 31, "CLR/ENC/MNK", Day.AddDays(-3))], new Roster()).Below;
        Assert.Equal(["BRD", "MNK"], below.Select(b => b.Class));
    }

    [Fact]
    public void AnUnsureClassTheLogCountedAsksAndMarksThePenaltyApproximate()
    {
        var roster = WithRanks(("SHM", 2, 0, null), ("BRD", 0, 1, null), ("SHD", 0, 0, 0));
        var d = RelevelWords.Of(Plan, 50, "SHD/SHM/BRD", [], [], roster);
        Assert.True(d.Approx);
        Assert.Equal(new RankAsk("SHM", 2, Yes: 3, No: 2), d.Ask);   // the counts the answers say come from the roster's one writer
    }

    /// <summary>A class at rank 0 the log can't pin, beside classes it has seen reincarnate, is asked too: "No" is 0/3. The approximate chip points at nothing else.</summary>
    [Fact]
    public void AnUnsureClassAtZeroBesideSureOnesIsAskedToo()
    {
        var roster = WithRanks(("SHM", 0, 0, null), ("BRD", 0, 1, null), ("SHD", 0, 0, 0));
        var d = RelevelWords.Of(Plan, 50, "SHD/SHM/BRD", [], [], roster);
        Assert.True(d.Approx);
        Assert.Equal(new RankAsk("SHM", 0, Yes: 3, No: 0), d.Ask);
    }

    [Fact]
    public void AnUnsureClassBesideAThreeStaysPlain()
    {
        // The penalty follows the most-reincarnated class: an unknown SHM beside a WAR at 3 or more can't change the number.
        var roster = WithRanks(("SHM", 2, 0, null), ("WAR", 4, 0, null));
        var d = RelevelWords.Of(Plan, 50, "WAR/SHM/BRD", [], [], roster);
        Assert.False(d.Approx);
        Assert.Null(d.Ask);
    }

    [Fact]
    public void NoReincarnationInTheLogMeansNoQuestionForTheClass()
    {
        // New to the app, old to the game: the counts nudge asks, not a question per class.
        var roster = WithRanks(("SHM", 0, 0, null));
        var d = RelevelWords.Of(new PlanMade(0, 2, "none"), 50, "SHD/SHM/BRD", [], [], roster);
        Assert.Null(d.Ask);
    }

    [Fact]
    public void ATrioWithAClimberBelowTheCapIsListedAndTheOneOnNowIsMarked()
    {
        var now = Relevel("BRD/SHD/SHM", open: true, 38, 38, new ClimberSpan("Human", true, 38, 38), new ClimberSpan("BRD", false, 38, 38));
        var earlier = Relevel("CLR/ENC/MNK", open: true, 20, 31, new ClimberSpan("MNK", false, 20, 31));
        var capped = Relevel("PAL/CLR/WAR", open: false, 1, 50, new ClimberSpan("PAL", false, 1, 50));
        // The members as the engine always sends them beside the relevels: each at its level now, with the trio it last earned on.
        MemberState[] members = [new("Human", true, 38, 0, true, null, "BRD/SHD/SHM", Day), Cls("BRD", 38, "BRD/SHD/SHM", Day), Cls("MNK", 31, "CLR/ENC/MNK", Day), Cls("PAL", 50, "PAL/CLR/WAR", Day)];
        var lines = RelevelWords.Of(Plan, 50, "SHD/SHM/BRD", [capped, earlier, now], members, new Roster()).Trios;
        Assert.Equal(["BRD/SHD/SHM now", "CLR/ENC/MNK later"], lines.Select(l => $"{l.Trio} {(l.Now ? "now" : "later")}"));   // newest first, the one at the cap left out
        Assert.Equal("HUM, BRD", lines[0].Climbers);
        Assert.Equal((38, 38), (lines[0].From, lines[0].To));
    }

    [Fact]
    public void TheNextReincarnationsUnsureClassIsNamedSoItsPenaltyCanReadApproximate()
    {
        var roster = WithRanks(("SHM", 2, 0, null), ("WAR", 0, 1, null));
        var d = RelevelWords.Of(Plan, 50, null, [], [], roster, nextClasses: ["WAR", "SHM", "BRD"]);
        Assert.Equal("SHM", d.NextUnsure);
        Assert.Null(RelevelWords.Of(Plan, 50, null, [], [], roster, nextClasses: ["WAR", "BRD", "CLR"]).NextUnsure);
        Assert.Null(RelevelWords.Of(Plan, 50, null, [], [], roster).NextUnsure);   // no next reincarnation in the plan
    }

    /// <summary>"Rank 2, or 4 if SHM is 3/3": the rank after counts the reincarnation made, so a 3/3 class puts the next one at 4 (Roster.Answer: Yes is a count of 3 or more).</summary>
    [Fact]
    public void TheAlternativeRankIsTheOneAfterTheUnsureClassIsAtThree()
    {
        var roster = WithRanks(("SHM", 1, 0, null), ("WAR", 0, 1, null), ("BRD", 0, 0, 0));
        var d = RelevelWords.Of(Plan, 50, null, [], [], roster, nextClasses: ["WAR", "SHM", "BRD"], nextRankAfter: 2);
        Assert.Equal("SHM", d.NextUnsure);
        Assert.Equal(4, d.NextAltRank);
        var warAhead = WithRanks(("SHM", 1, 0, null), ("WAR", 0, 3, null), ("BRD", 0, 0, 0));   // WAR at 3 already: the trio is sure, nothing to ask
        Assert.Null(RelevelWords.Of(Plan, 50, null, [], [], warAhead, nextClasses: ["WAR", "SHM", "BRD"], nextRankAfter: 4).NextAltRank);
    }

    [Fact]
    public void AnAlternativeThatIsTheRankAfterIsNotSentAndTheApproximationGoesWithIt()
    {
        var roster = WithRanks(("SHM", 2, 0, null), ("WAR", 0, 1, null));
        var d = RelevelWords.Of(Plan, 50, null, [], [], roster, nextClasses: ["WAR", "SHM", "BRD"], nextRankAfter: 4);   // 3/3 would still make it rank 4
        Assert.Null(d.NextAltRank);
        Assert.Null(d.NextUnsure);
    }

    [Fact]
    public void TheTrioIsKnownOnlyWithALoadoutRead()
    {
        Assert.True(RelevelWords.Of(Plan, 50, "SHD/SHM/BRD", [], [], new Roster()).TrioKnown);
        Assert.False(RelevelWords.Of(Plan, 50, null, [], [], new Roster()).TrioKnown);
    }

    /// <summary>One number for one thing: the reincarnation Home says is next (the cap-bar line) is the one after the count Plan says is made, with a climb in between.</summary>
    [Fact]
    public void TheNextReincarnationHomeNamesIsOneAfterTheCountPlanSaysIsMade()
    {
        CampaignRun Run(int n, string state) => new(n, 0, "Human", ["WAR", "CLR", "BRD"], state, 1, 1.2, [], []);
        var runs = new[] { Run(1, "done"), Run(2, "done"), Run(3, "leveling"), Run(4, "next"), Run(5, "planned") };
        var made = RelevelWords.Made(before: 12, done: 3, planRuns: 5, leveling: 1);
        var (plan, run) = CapFills.PlanFor("BRD/CLR/WAR", runs, before: 12);
        Assert.Equal("next", plan);
        Assert.Equal(15, made.Made);
        Assert.Equal(made.Made + 1, run);
    }
}
