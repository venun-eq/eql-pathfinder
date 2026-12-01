using System.Text.RegularExpressions;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Your carries get a trio each wherever that costs nothing, and a trio that keeps two says why (docs/specs/carries-one-per-trio.md).
/// Report #25: five carries, RNG ranked first, and a pair in run 10 while run 12 had none.
/// </summary>
public class CarriesOnePerTrioTests
{
    private static readonly CampaignRoles Five = new(["RNG", "WIZ", "ENC", "MAG", "NEC"], true);
    private static readonly SurvivalCheck Checked = new("checked", 4, 1), Off = new("off", null, 0);
    private static Dictionary<string, int> All(int rank) => ClassNames.All.ToDictionary(c => c.Abbrev, _ => rank);
    private static Dictionary<string, int> NoRaces => ClassNames.Races.ToDictionary(r => r, _ => 0);

    private static readonly Regex Reason = new(@"^(\w+, )*\w+ and \w+ share this trio: (your carries have \d+ runs to play and only \d+ runs are left to play\.|part of it is played, so the runs left keep it\.|" +
        @"no other trio you haven't started is without a carry\.|" +
        @"splitting them (breaks your combo [A-Z]+( / [A-Z]+)+|breaks one of your combos|makes run \d+ need \+\d+% XP to level, not \+\d+%|" +
        @"finishes your classes at run \d+, not \d+|never finishes your classes|brings Completionist \d at run \d+, not \d+|never brings Completionist \d|" +
        @"brings some of your class ranks later|changes the order you set in What you want first|" +
        @"puts SHM with ENC \(One strong slow per trio, in Class roles\)|leaves run \d+ a trio that doesn't hold up( at D\d)?|takes haste from run \d+, which hits with weapons|" +
        @"lowers how well these trios fit your Class roles|costs \+\d+ runs?: \d+, not \d+|leaves ([A-Z]+|a class) short of your goal)\.|run \d+ is pinned\.)$");

    /// <summary>Plans from forty made-up states of progress, half with RNG ranked first, half with the survival check on.</summary>
    private static IEnumerable<(CampaignPlan Plan, CampaignView View, SurvivalCheck Check, Dictionary<string, int> Ranks)> Plans(CampaignRoles roles)
    {
        var rnd = new Random(7);
        for (int t = 0; t < 40; t++)
        {
            var z = ClassNames.All.ToDictionary(c => c.Abbrev, c => rnd.Next(0, 3) == 0 ? 0 : rnd.Next(0, 3));
            var p = Campaign.Preset("classes");
            if (t % 2 == 1) p.ClassOrder = [new CampaignWant { Key = "RNG", Target = 3 }];
            bool check = t % 4 < 2;
            p.Loadouts = Campaign.Generate(p, z, NoRaces, null, Campaign.RolesQuality(roles, check));
            yield return (p, Campaign.Evaluate(p, z, NoRaces, []), check ? Checked : Off, z);
        }
    }

    [Theory]
    [InlineData(5)]
    [InlineData(4)]
    public void NoSeatingThatCostsNothingLeavesAPair(int carries)
    {
        var roles = carries == 5 ? Five : new CampaignRoles(ClassRoles.DefaultCarries, true);
        var shares = Plans(roles).SelectMany(x => Campaign.CarryShares(x.Plan, x.View, roles, x.Check, x.Ranks, NoRaces, [])).ToList();
        Assert.DoesNotContain(shares, s => s.Free);
        Assert.All(shares, s => Assert.NotNull(s.Line));
    }

    [Fact]
    public void EveryLineIsOneOfTheTablesSentencesAndNamesTheCarriesInYourOrder()
    {
        var lines = Plans(Five).SelectMany(x => Campaign.CarryShares(x.Plan, x.View, Five, x.Check, x.Ranks, NoRaces, [])).Select(s => s.Line!).ToList();
        Assert.NotEmpty(lines);
        Assert.All(lines, l => Assert.Matches(Reason, l));
        Assert.All(lines, l => Assert.Single(Regex.Matches(l, "share this trio")));
        Assert.Contains(lines, l => l.Contains("your carries have"));
        Assert.Contains(lines, l => l.Contains("XP to level, not +"));
        Assert.Contains(lines, l => l.Contains("Completionist"));
    }

    /// <summary>Everything at 3/3 and no goals: nothing but the roles and the player's own choices can change a split.</summary>
    private static (CampaignPlan Plan, CampaignView View) Built(Action<CampaignPlan>? set = null, params string[] trios)
    {
        var p = new CampaignPlan();
        p.Loadouts = trios.Select((t, k) => new CampaignLoadout { Race = ClassNames.Races[k], Classes = [.. t.Split('/')], Times = 1 }).ToList();
        set?.Invoke(p);
        return (p, Campaign.Evaluate(p, All(3), NoRaces, []));
    }

    private static IReadOnlyList<CarryShare> Shares(CampaignPlan p, CampaignView v) => Campaign.CarryShares(p, v, Five, Off, All(3), NoRaces, []);

    [Fact]
    public void AMustComboThatEverySplitBreaksIsNamed()
    {
        var (p, v) = Built(p => p.Combos = [new CampaignCombo { Classes = ["ROG", "BER", "WAR"], Must = true, Times = 1 }], "RNG/ENC/CLR", "ROG/BER/WAR");
        Assert.Equal("RNG and ENC share this trio: splitting them breaks your combo ROG / BER / WAR.", Assert.Single(Shares(p, v)).Line);
    }

    [Fact]
    public void APreferComboReadsTheSame()
    {
        var (p, v) = Built(p => p.Combos = [new CampaignCombo { Classes = ["ROG", "BER", "WAR"], Times = 1 }], "RNG/ENC/CLR", "ROG/BER/WAR");
        Assert.Equal("RNG and ENC share this trio: splitting them breaks your combo ROG / BER / WAR.", Assert.Single(Shares(p, v)).Line);
    }

    [Fact]
    public void ARunYouPinnedIsNamedByItsNumber()
    {
        var (p, v) = Built(p => p.Loadouts[1].Pinned = true, "RNG/ENC/CLR", "ROG/BER/WAR");
        Assert.Equal("RNG and ENC share this trio: run 2 is pinned.", Assert.Single(Shares(p, v)).Line);
    }

    [Fact]
    public void AFreeSeatingSaysNothing()
    {
        var (p, v) = Built(null, "RNG/WIZ/CLR", "PAL/BER/WAR");
        var s = Assert.Single(Shares(p, v));
        Assert.True(s.Free);
        Assert.Null(s.Line);
    }

    [Fact]
    public void ThreeCarriesReadAsAList()
    {
        var (p, v) = Built(p => p.Loadouts[1].Pinned = true, "WIZ/RNG/ENC", "ROG/BER/WAR");
        Assert.StartsWith("RNG, WIZ and ENC share this trio: ", Assert.Single(Shares(p, v)).Line);
    }

    [Fact]
    public void NoLineOnATrioYouPinnedOrPutTogetherInACombo()
    {
        var (p, v) = Built(p => p.Loadouts[0].Pinned = true, "RNG/ENC/CLR", "ROG/BER/WAR");
        Assert.Empty(Shares(p, v));
        (p, v) = Built(p => p.Combos = [new CampaignCombo { Classes = ["RNG", "ENC"], Must = true }], "RNG/ENC/CLR", "ROG/BER/WAR");
        Assert.Empty(Shares(p, v));
    }

    [Fact]
    public void NoLineOnPlayedRunsOrWithOneCarryOrNone()
    {
        var (p, v) = Built(null, "RNG/CLR/PAL", "ROG/BER/WAR");
        Assert.Empty(Shares(p, v));
        var (p2, _) = Built(p => p.Loadouts[0].Pinned = true, "RNG/ENC/CLR", "ROG/BER/WAR");
        p2.Loadouts[0].Pinned = false;
        p2.Since = new DateTime(2026, 1, 1);
        var ev = new List<ReincarnationEvent> { new(new DateTime(2026, 1, 2), p2.Loadouts[0].Race, [.. p2.Loadouts[0].Classes]) };
        var played = Campaign.Evaluate(p2, All(3), NoRaces, ev);
        Assert.Empty(Campaign.CarryShares(p2, played, Five, Off, All(3), NoRaces, ev));
    }

    private static (CampaignPlan Plan, CampaignView View) WithRanks(Dictionary<string, int> ranks, Action<CampaignPlan>? set, params string[] trios)
    {
        var p = new CampaignPlan();
        p.Loadouts = trios.Select((t, k) => new CampaignLoadout { Race = ClassNames.Races[k], Classes = [.. t.Split('/')], Times = 1 }).ToList();
        set?.Invoke(p);
        return (p, Campaign.Evaluate(p, ranks, NoRaces, []));
    }

    /// <summary>Report #25: a pair in run 10, ROG / BER wanted together in run 12. Where ENC and SHM can swap the pair is split and nothing is said; where the player ranked both, the ranking is the reason.</summary>
    [Fact]
    public void Report25sPlanSplitsOrNamesTheFirstThingThePlannerWeighs()
    {
        (CampaignPlan, CampaignView) Plan25(params string[] ranked) => WithRanks(All(3), p =>
        {
            if (ranked.Length > 0) p.ClassOrder = [.. ranked.Select(k => new CampaignWant { Key = k, Target = 3 })];
            p.Combos = [new CampaignCombo { Classes = ["ROG", "BER"], Times = 1 }];
        }, "RNG/ENC/CLR", "WIZ/WAR/DRU", "ROG/SHM/BER");
        var (p, v) = Plan25();
        var free = Assert.Single(Campaign.CarryShares(p, v, Five, Off, All(3), NoRaces, []));
        Assert.True(free.Free);
        Assert.Null(free.Line);
        (p, v) = Plan25("RNG", "ENC");
        var s = Assert.Single(Campaign.CarryShares(p, v, Five, Off, All(3), NoRaces, []));
        Assert.False(s.Free);
        Assert.Equal("RNG and ENC share this trio: splitting them changes the order you set in What you want first.", s.Line);
    }

    /// <summary>RNG and ENC both ranked, so the planner never trades either later; the ranking is named even though the splits would also cost XP.</summary>
    [Fact]
    public void ARankedCarryThatWouldMoveLaterNamesTheRankingNotTheCost()
    {
        var ranks = All(3);
        ranks["RNG"] = 0; ranks["ENC"] = 0; ranks["ROG"] = 2; ranks["BER"] = 2; ranks["WAR"] = 2;
        var (p, v) = WithRanks(ranks, p => p.ClassOrder = [new CampaignWant { Key = "RNG", Target = 3 }, new CampaignWant { Key = "ENC", Target = 3 }], "RNG/ENC/CLR", "ROG/BER/WAR");
        Assert.Equal("RNG and ENC share this trio: splitting them changes the order you set in What you want first.", Assert.Single(Campaign.CarryShares(p, v, Five, Off, ranks, NoRaces, [])).Line);
        // Unranked, the same split has a cost of its own, which the ranking outranked above.
        var (p2, v2) = WithRanks(ranks, null, "RNG/ENC/CLR", "ROG/BER/WAR");
        Assert.Equal("RNG and ENC share this trio: splitting them brings Completionist 1 at run 2, not 1.", Assert.Single(Campaign.CarryShares(p2, v2, Five, Off, ranks, NoRaces, [])).Line ?? "");
    }

    [Fact]
    public void APairWithAPlayedRunInItsLineOrNoTrioOpenToSwapWithStillSaysWhy()
    {
        // Run 1 of "RNG / ENC / CLR x3" is played: its runs 2-3 keep the pair.
        var p = new CampaignPlan { Since = new DateTime(2026, 1, 1) };
        p.Loadouts = [new() { Race = "Human", Classes = ["RNG", "ENC", "CLR"], Times = 3 }, new() { Race = "Troll", Classes = ["ROG", "BER", "WAR"], Times = 1 }];
        var ev = new List<ReincarnationEvent> { new(new DateTime(2026, 1, 2), "Human", ["RNG", "ENC", "CLR"]) };
        var v = Campaign.Evaluate(p, All(3), NoRaces, ev);
        Assert.Equal("RNG and ENC share this trio: part of it is played, so the runs left keep it.", Assert.Single(Campaign.CarryShares(p, v, Five, Off, All(3), NoRaces, ev)).Line);
        // The only carry-free trio is already started: nothing left to swap with.
        var q = new CampaignPlan { Since = new DateTime(2026, 1, 1) };
        q.Loadouts = [new() { Race = "Troll", Classes = ["ROG", "BER", "WAR"], Times = 2 }, new() { Race = "Human", Classes = ["RNG", "ENC", "CLR"], Times = 1 }];
        var ev2 = new List<ReincarnationEvent> { new(new DateTime(2026, 1, 2), "Troll", ["ROG", "BER", "WAR"]) };
        var v2 = Campaign.Evaluate(q, All(3), NoRaces, ev2);
        Assert.Equal("RNG and ENC share this trio: no other trio you haven't started is without a carry.", Assert.Single(Campaign.CarryShares(q, v2, Five, Off, All(3), NoRaces, ev2)).Line);
    }

    [Fact]
    public void ALineNeverBlamesHasteWhenHasteIsStillThere()
    {
        var lines = new[] { Five, new CampaignRoles(ClassRoles.DefaultCarries, true) }
            .SelectMany(r => Plans(r).SelectMany(x => Campaign.CarryShares(x.Plan, x.View, r, x.Check, x.Ranks, NoRaces, [])))
            .Select(s => s.Line ?? "").Where(l => l.Contains("haste")).ToList();
        Assert.All(lines, l => Assert.Matches(@"takes haste from run \d+, which hits with weapons\.$", l));
    }
}
