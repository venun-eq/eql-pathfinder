using System.Text.Json;
using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

// route-past-ding part 2: the wiring of capFill.leg (Home) and route.capLegs (Ask), through the service on a fixed clock.
public partial class KunarkCapTests
{
    /// <summary>Two finished crawls at 50, then a third still open: the visits the bar's rates are made from.</summary>
    static IEnumerable<string> CrawlsAt50(DateTime day) =>
    [
        L(day.AddHours(8), "[50 PAL/MNK/SHM] Venun (Ogre) ZONE: Nagafen's Lair"),
        .. Crawl(day, 9), .. Crawl(day, 11), .. Crawl(day, 13).SkipLast(1),
    ];

    static JsonElement LegOf(JsonElement reinc) => Prop(HomeFill(reinc), "leg");

    [Fact]
    public async Task OnTheBetaAFarmingTrioThatLevelsOnGetsTheBarsLegAndAskReadsTheSameAnswer()
    {
        var plan = PlanOf(("Human", ["WAR", "CLR", "ENC"]));
        var all = await CapFillAll(Before.AddHours(15), CrawlsAt50(Before), plan, routes: true);
        var leg = LegOf(all.Home.Reinc);
        Assert.Equal(JsonValueKind.Object, leg.ValueKind);
        var choice = Prop(leg, "choice").GetString()!;
        Assert.False(string.IsNullOrEmpty(Prop(leg, "place").GetString()));
        Assert.True(Prop(leg, "hours").GetDouble() > 0);
        Assert.Equal(JsonValueKind.Object, Prop(leg, "since").ValueKind);
        // Ask's leg for the same choice is Home's leg, not another working-out
        Assert.Equal(leg.GetRawText(), Prop(Prop(all.Ask, "capLegs"), choice).GetRawText());
    }

    [Fact]
    public async Task OffTheBetaNoLegIsSent()
    {
        var (reinc, _) = await CapFillOn(Before.AddHours(15), CrawlsAt50(Before), PlanOf(("Human", ["WAR", "CLR", "ENC"])), routes: false);
        Assert.Equal(JsonValueKind.Object, HomeFill(reinc).ValueKind);
        Assert.True(Absent(LegOf(reinc)));
    }

    [Fact]
    public async Task FromKunarksDayNoLegIsSentEvenOnTheBeta()
    {
        var (reinc, _) = await CapFillOn(After.AddHours(15), CrawlsAt50(After), PlanOf(("Human", ["WAR", "CLR", "ENC"])), routes: true);
        Assert.True(Absent(HomeFill(reinc)));
    }

    [Fact]
    public async Task ATrioReincarnatedNextHasNoLeg()
    {
        var (reinc, _) = await CapFillOn(Before.AddHours(15), CrawlsAt50(Before), PlanOf(("Human", ["PAL", "MNK", "SHM"])), routes: true);
        Assert.Equal("next", Prop(HomeFill(reinc), "plan").GetString());
        Assert.True(Absent(LegOf(reinc)));
    }

    [Fact]
    public async Task TheCampaignSetsBanksPastCapInTheRoutesInputsOnlyForATrioThatLevelsOn()
    {
        var on = await CapFillAll(Before.AddHours(15), CrawlsAt50(Before), PlanOf(("Human", ["WAR", "CLR", "ENC"])), routes: true);
        Assert.True(on.Banks);
        var next = await CapFillAll(Before.AddHours(15), CrawlsAt50(Before), PlanOf(("Human", ["PAL", "MNK", "SHM"])), routes: true);
        Assert.False(next.Banks);
        var after = await CapFillAll(After.AddHours(15), CrawlsAt50(After), PlanOf(("Human", ["WAR", "CLR", "ENC"])), routes: true);
        Assert.False(after.Banks);
    }

    [Fact]
    public async Task AnUnfinishedVisitWithTooFewKillsGivesNoRateAtTheCap()
    {
        // 3 kills in 4 minutes, never finished: below Rates.MinKills, so it is no rate and the leg has no hours (Ask.Counts' rule)
        string[] short50 =
        [
            L(Before.AddHours(8), "[50 PAL/MNK/SHM] Venun (Ogre) ZONE: Nagafen's Lair"),
            L(Before.AddHours(9), "You have entered Nektropos Castle 4 (Refined)."),
            .. Enumerable.Range(1, 3).SelectMany(i => new[] { L(Before.AddHours(9).AddMinutes(i), "You gain experience! (2.000%)"), L(Before.AddHours(9).AddMinutes(i), "You have slain a ghoul!") }),
        ];
        var (reinc, _) = await CapFillOn(Before.AddHours(15), short50, PlanOf(("Human", ["WAR", "CLR", "ENC"])), routes: true);
        var leg = LegOf(reinc);
        if (leg.ValueKind == JsonValueKind.Object) Assert.True(Prop(leg, "noNumbers").GetBoolean());
        else Assert.True(Absent(leg));
    }

    [Fact]
    public async Task AskForAMovedRangeGetsNoLegs()
    {
        var all = await CapFillAll(Before.AddHours(15), CrawlsAt50(Before), PlanOf(("Human", ["WAR", "CLR", "ENC"])), routes: true);
        Assert.False(Absent(Prop(all.Ask, "capLegs")));
        var moved = await CapFillAll(Before.AddHours(15), CrawlsAt50(Before), PlanOf(("Human", ["WAR", "CLR", "ENC"])), routes: true, range: (1, 50));
        Assert.True(Absent(Prop(moved.Ask, "capLegs")));
    }
}
