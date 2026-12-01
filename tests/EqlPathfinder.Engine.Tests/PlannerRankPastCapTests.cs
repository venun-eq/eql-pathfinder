using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Campaign's planner and the relevel race cost the levels past the first cap by each bar's own count (docs/specs/planner-rank-past-cap.md).
/// </summary>
public class PlannerRankPastCapTests
{
    private static readonly IReadOnlyList<Expansion> Expansions =
        [new("Base", new DateTime(2020, 1, 1), 50), new("Next", new DateTime(2026, 12, 8), 55)];

    private static readonly string[] Four = [.. ClassNames.All.Take(4).Select(c => c.Abbrev)];

    /// <summary>A class that reincarnated <paramref name="seenAt"/>.Length times, each counted up to the level given.</summary>
    private static Incarnation Played(string name, params int[] seenAt) => new()
    {
        Name = name,
        Rank = seenAt.Length,
        Seen = [.. seenAt.Select((_, i) => new DateTime(2026, 10, 1).AddDays(i))],
        SeenLevels = [.. seenAt],
    };

    private static Dictionary<string, int> NoClasses => ClassNames.All.ToDictionary(c => c.Abbrev, _ => 0);
    private static Dictionary<string, int> NoRaces => ClassNames.Races.ToDictionary(r => r, _ => 0);

    /// <summary>Four classes with two reincarnations each: the first counted up to 55 as well, the rest only to 50.</summary>
    private static (Roster Roster, Dictionary<string, int> Classes) FourPlayed()
    {
        var roster = new Roster();
        var ranks = NoClasses;
        for (int i = 0; i < 4; i++)
        {
            roster.Classes[Four[i]] = Played(Four[i], i == 0 ? [55, 55] : [50, 50]);
            ranks[Four[i]] = 2;
        }
        return (roster, ranks);
    }

    [Fact]
    public void ARunsCostIsTheBarWeightedMeanOfEachZonesMultiplier()
    {
        var roster = new Roster();
        roster.Classes["WAR"] = Played("WAR", 50, 50, 50);   // three reincarnations, seen at 50: they count for nothing past it
        var zones = RankZones.Of(roster, Expansions, 55, 50);
        Assert.Equal(2, zones.Count);
        double low = Enumerable.Range(1, 49).Sum(XpBars.Bar), high = Enumerable.Range(50, 5).Sum(XpBars.Bar);
        Assert.Equal(low / (low + high), zones.Weights[0], 9);
        Assert.Equal(high / (low + high), zones.Weights[1], 9);
        // +30% on bars 1 to 49 and +0% on 50 to 54; one more planned run adds 10% to both.
        double now = Planner.RunCost(zones.Weights, [3, 0]);
        Assert.Equal(Math.Round(zones.Weights[0] * 1.3 + zones.Weights[1] * 1.0, 6), now);
        Assert.Equal(Math.Round(now + 0.1, 6), Planner.RunCost(zones.Weights, [4, 1]));
        Assert.Equal(-3, zones.ClassOff[1][0]);
    }

    [Fact]
    public void BeforeTheNextCapEveryZoneIsOneAndThePlansAreTodays()
    {
        var (roster, ranks) = FourPlayed();
        Assert.Same(RankZones.Single, RankZones.Of(roster, Expansions, 50, 50));   // before 12-08, and a non-buyer after it (the cap stays 50)
        foreach (var kind in new[] { "all", "classes" })
        {
            var today = Campaign.Preset(kind);
            var cap50 = Campaign.Preset(kind);
            cap50.Zones = RankZones.Of(roster, Expansions, 50, 50);
            var a = Campaign.Generate(today, ranks, NoRaces);
            var b = Campaign.Generate(cap50, ranks, NoRaces);
            Assert.Equal(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.Equal(a[i].Race, b[i].Race);
                Assert.Equal(a[i].Classes, b[i].Classes);
                Assert.Equal(a[i].Times, b[i].Times);
            }
        }
    }

    [Fact]
    public void AtCap55WithEveryCountSeenAt55TheZonesAreOffsetFreeAndThePlansAreTodays()
    {
        var roster = new Roster();
        var ranks = NoClasses;
        for (int i = 0; i < 4; i++)
        {
            roster.Classes[Four[i]] = Played(Four[i], 55, 55);
            ranks[Four[i]] = 2;
        }
        var zones = RankZones.Of(roster, Expansions, 55, 50);
        foreach (var kind in new[] { "all", "classes" })
        {
            var today = Campaign.Preset(kind);
            var past = Campaign.Preset(kind);
            past.Zones = zones;
            var a = Campaign.Generate(today, ranks, NoRaces);
            var b = Campaign.Generate(past, ranks, NoRaces);
            Assert.Equal(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.Equal(a[i].Race, b[i].Race);
                Assert.Equal(a[i].Classes, b[i].Classes);
                Assert.Equal(a[i].Times, b[i].Times);
            }
        }
    }

    [Fact]
    public void SwapsAreRankedByTheZoneCostNotTheCostToLevel50()
    {
        // Seven classes at rank 2: the first counted up to 55 before, the rest only to 50. To level 50 every trio costs the same.
        var all = ClassNames.All.Select(c => c.Abbrev).ToArray();
        string a = all[3], e = all[1], f = all[2], h = all[0];
        var roster = new Roster();
        var ranks = NoClasses;
        foreach (var c in new[] { a, e, f, h, all[4] })
        {
            roster.Classes[c] = Played(c, c == h ? [55, 55] : [50, 50]);
            ranks[c] = 2;
        }
        var plan = new CampaignPlan
        {
            Classes = new Dictionary<string, int> { [a] = 3 },
            Zones = RankZones.Of(roster, Expansions, 55, 50),
            Loadouts = [new CampaignLoadout { Race = "Human", Classes = [a, e, f], Times = 1 }],
        };
        var o = Assert.IsType<CampaignOptions>(Campaign.Options(plan, ranks, NoRaces, [], null, 0));
        Assert.NotEmpty(o.Swaps);
        Assert.DoesNotContain(h, o.Swaps[0].Loadouts[0].Classes);   // the class counted past 50 costs more of the levels past it
    }

    [Fact]
    public void WithTwoTrioEqualBelow50ThePlannerTakesTheOneWithTheLowerCountPast50()
    {
        var (roster, ranks) = FourPlayed();
        CampaignPlan Plan() => new() { Classes = Four.ToDictionary(c => c, _ => 3) };
        var oldWay = Campaign.Generate(Plan(), ranks, NoRaces);
        Assert.Contains(Four[0], oldWay[0].Classes);   // today it takes the first of four equal trios, and with it the class counted past 50
        var plan = Plan();
        plan.Zones = RankZones.Of(roster, Expansions, 55, 50);
        var runs = Campaign.Generate(plan, ranks, NoRaces);
        Assert.Equal(oldWay.Sum(l => l.Times), runs.Sum(l => l.Times));   // the fewest runs still
        Assert.DoesNotContain(Four[0], runs[0].Classes);
    }

    [Fact]
    public void CampaignsXpToLevelKeepsItsMeaning()
    {
        var (roster, ranks) = FourPlayed();
        var plan = new CampaignPlan { Classes = Four.ToDictionary(c => c, _ => 3), Zones = RankZones.Of(roster, Expansions, 55, 50) };
        plan.Loadouts = Campaign.Generate(plan, ranks, NoRaces);
        var view = Campaign.Evaluate(plan, ranks, NoRaces, []);
        Assert.All(view.Runs, r => Assert.Equal(Planner.XpMultiplier(r.RankAfter), r.Xp));
    }

    /// <summary>A relevel to 55 that cost +30% to 50 and +0% past it: 10 h to level 50, 5 h more to 55.</summary>
    private static Journey ToFiftyFive()
    {
        var curve = new List<CurvePoint> { new(0, 1), new(10, 50), new(15, 55) };
        var leg = new JourneyLeg("Befallen", 4, 1, 55, 3, 900, 54, 100, "crawl");
        return new Journey("AAA", "AAA", "Human", DateTime.Parse("2026-12-10"), DateTime.Parse("2026-12-10"), DateTime.Parse("2026-12-12"), 1, 55, true,
            15, 17, 3, 500, 0, 100, 54, 3, [leg], null, null, null, curve)
        { RankAtLevel = L => L < 50 ? 3 : 0 };
    }

    [Fact]
    public void ARelevelFinishedAt55IsRacedAtEachBarsOwnTarget()
    {
        double At(int L) => L < 50 ? 1.4 : 1.1;
        var race = JourneyRace.All([ToFiftyFive()], 55, 1.4, null, new PastCap(50, At));
        var row = race.Rows.Single();
        double to50 = 10 * 1.4 / 1.3, to55 = to50 + 5 * 1.1 / 1.0;
        Assert.Equal(to50, race.BestCurve![1].Hours, 9);
        Assert.Equal(to55, race.BestCurve[2].Hours, 9);
        Assert.Equal(to55, row.Hours, 9);
        Assert.Equal(1.4 / 1.3, row.F, 9);   // the value below the old cap, as before
        Assert.Equal(1.4, race.Target);
    }

    [Fact]
    public void WithoutAPastCapTheOneFactorStands()
    {
        var race = JourneyRace.All([ToFiftyFive()], 55, 1.4);
        Assert.Equal(15 * 1.4 / 1.3, race.Rows.Single().Hours, 9);
    }

    [Fact]
    public void TheBetweenRelevelsCardScalesEachRouteLegByTheNextRunsRatioAtItsLevels()
    {
        var past = new RacePast(50, L => L < 50 ? 1.4 : 1.1, L => L < 50 ? 1.3 : 1.0, [(40, 50), (50, 55)]);
        var next = JourneyRace.Next([], 55, 3, 1.4, null, 100, 10, [60, 40], past);
        Assert.Equal(60 * 1.4 / 1.3, next.LegMinutes[0], 9);
        Assert.Equal(40 * 1.1, next.LegMinutes[1], 9);
        Assert.Equal(next.LegMinutes.Sum(), next.RouteMinutes!.Value, 9);
        Assert.Equal(next.LegMinutes.Sum() / 10, next.RouteT5!.Value, 9);
        Assert.Equal(1.4 / 1.3, next.Scale, 9);   // the scale below the old cap keeps its meaning
    }

    [Fact]
    public void ARelevelsNextRunPastTheCapFollowsTheClassesNotTheRaceAheadOfThem()
    {
        var (roster, _) = FourPlayed();
        roster.Races["Human"] = Played("Human", 55, 55, 55, 55, 55, 55, 55, 55);
        Assert.Equal(Planner.XpMultiplier(3), Planner.NextRunXpAt(roster, Four.Take(3), 52, 50, 9.9), 9);   // classes 2 reincarnations + 1; the race's 8 don't count
        Assert.Equal(9.9, Planner.NextRunXpAt(roster, Four.Take(3), 49, 50, 9.9), 9);
    }

    [Fact]
    public void ACampaignRunsCostIgnoresARaceRankedAheadOfItsClasses()
    {
        var loadout = new CampaignLoadout { Race = ClassNames.Races[0], Classes = [.. Four.Take(3)], Times = 1 };
        var startC = new int[ClassNames.All.Count];
        var startR = new int[ClassNames.Races.Count];
        startR[0] = 10;
        var cost = Campaign.MeasurePlanCost([loadout], 0, [0], startC, startR, [], [], _ => 0, RankZones.Single);
        Assert.Equal(Planner.XpMultiplier(1), cost.Xp, 9);   // the classes' count after the run, not the race's 11
    }
}
