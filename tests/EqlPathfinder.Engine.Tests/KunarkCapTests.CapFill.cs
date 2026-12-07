using System.Text.Json;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

// fill-cap-bar-before-kunark: the wiring of ReincarnationData's capFill (Home's and each leveling run's), read on a fake clock.
public partial class KunarkCapTests
{
    static CampaignPlan PlanOf(params (string Race, string[] Classes)[] loadouts) =>
        new() { Since = new DateTime(2026, 11, 1), Loadouts = [.. loadouts.Select(l => new CampaignLoadout { Race = l.Race, Classes = [.. l.Classes], Times = 1 })] };

    /// <summary>The reincarnation data on <paramref name="now"/> for a log; <paramref name="who"/> is the /who at the start of the log.</summary>
    static async Task<(JsonElement Reinc, double SessionBar)> CapFillOn(DateTime now, IEnumerable<string> lines, CampaignPlan? plan, bool routes = false)
        => (await CapFillAll(now, lines, plan, routes)).Home;

    /// <summary>As CapFillOn, with Ask's route answer and the route inputs' BanksPastCap read right after it (same service, same clock).</summary>
    static async Task<((JsonElement Reinc, double SessionBar) Home, JsonElement Ask, bool Banks)> CapFillAll(DateTime now, IEnumerable<string> lines, CampaignPlan? plan, bool routes, (int, int)? range = null)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-capfill-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var log = Path.Combine(dir, "eqlog_Venun_oggok.txt");
            File.WriteAllLines(log, lines);
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", log, [log]), new TrackerOptions(), new FixedClock(now));
            await svc.ImportHistoryAsync();
            svc.Start();
            var snap = await svc.Query(s => s.BuildSnapshot());
            var reinc = JsonSerializer.SerializeToElement(await svc.Query(s => s.ReincarnationData(plan, routes: routes)));
            var ask = routes ? JsonSerializer.SerializeToElement(await svc.Query(s => s.RouteInForce(null, range))).Clone() : default;
            bool banks = routes && (await svc.Query(s => s.RouteAnswerFor(null))).Inputs.BanksPastCap;
            return ((reinc.Clone(), snap.Session.CapBar), ask, banks);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    /// <summary>Farming at 50 on PAL/MNK/SHM: a crawl still open (no exit line) on <paramref name="day"/>.</summary>
    static IEnumerable<string> FarmingAt50(DateTime day) =>
    [
        L(day.AddHours(9), "You have entered Nagafen's Lair."),
        L(day.AddHours(9).AddSeconds(10), "[50 PAL/MNK/SHM] Venun (Ogre) ZONE: Nagafen's Lair"),
        .. Crawl(day, 10).SkipLast(1),
    ];

    static JsonElement Prop(JsonElement e, string name)
    {
        if (e.ValueKind == JsonValueKind.Object)
            foreach (var p in e.EnumerateObject()) if (p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return p.Value;
        return default;
    }
    static bool Absent(JsonElement e) => e.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null;
    static JsonElement HomeFill(JsonElement reinc) => Prop(Prop(reinc, "homeNow"), "capFill");

    [Fact]
    public async Task HomeFarmingAt50BeforeKunarkCarriesTheCapFillWithTheBarIncludingTheOpenVisit()
    {
        var plan = PlanOf(("Human", ["WAR", "CLR", "ENC"]));
        var (reinc, sessionBar) = await CapFillOn(Before.AddHours(11), FarmingAt50(Before), plan);
        var fill = HomeFill(reinc);
        Assert.Equal(JsonValueKind.Object, fill.ValueKind);
        Assert.Equal("levelsOn", Prop(fill, "plan").GetString());
        Assert.Equal("Kunark", Prop(fill, "expansion").GetString());
        Assert.True(sessionBar > 0);
        Assert.True(Math.Abs(Prop(fill, "bar").GetDouble() - sessionBar) < 1e-6, $"the bar is the one crawl in progress, counted once: {Prop(fill, "bar").GetDouble():0.###}% against the chip's {sessionBar:0.###}%");
        Assert.NotNull(Prop(fill, "barWords").GetString());
    }

    [Fact]
    public async Task NoCampaignSaysNoneAndTheTrioPlayedNextSaysNext()
    {
        var (none, _) = await CapFillOn(Before.AddHours(11), FarmingAt50(Before), new CampaignPlan());
        Assert.Equal("none", Prop(HomeFill(none), "plan").GetString());
        var (next, _) = await CapFillOn(Before.AddHours(11), FarmingAt50(Before), PlanOf(("Human", ["PAL", "MNK", "SHM"])));
        Assert.Equal(("next", 1), (Prop(HomeFill(next), "plan").GetString(), Prop(HomeFill(next), "run").GetInt32()));
    }

    [Fact]
    public async Task ALevelingRunCarriesTheCapFillWithNoBar()
    {
        var t = Before.AddHours(9);
        var lines = new[]
        {
            L(t, "You have gained the ability \"Race Reincarnation: Human\" at a cost of 0 ability points."),
            L(t, "You have gained the ability \"Class Reincarnation: Shadow Knight\" at a cost of 0 ability points."),
            L(t, "You have gained the ability \"Class Reincarnation: Shaman\" at a cost of 0 ability points."),
            L(t, "You have gained the ability \"Class Reincarnation: Wizard\" at a cost of 0 ability points."),
            L(t.AddMinutes(14), "[3 SHD/SHM/WIZ] Venun (Human) ZONE: Nektropos Castle"),
        };
        var plan = PlanOf(("Human", ["SHD", "SHM", "WIZ"]), ("Human", ["WAR", "CLR", "ENC"]));
        var (reinc, _) = await CapFillOn(Before.AddHours(11), lines, plan);
        var runs = Prop(Prop(reinc, "campaign"), "runs").EnumerateArray().ToList();
        var leveling = runs.First(r => Prop(r, "state").GetString() == "leveling");
        var fill = Prop(leveling, "capFill");
        Assert.Equal(JsonValueKind.Object, fill.ValueKind);
        Assert.Equal("levelsOn", Prop(fill, "plan").GetString());
        Assert.True(Absent(Prop(fill, "bar")));
    }

    [Fact]
    public async Task FromKunarksDayNoCapFillIsSent()
    {
        var plan = PlanOf(("Human", ["WAR", "CLR", "ENC"]));
        var (reinc, _) = await CapFillOn(After.AddHours(11), FarmingAt50(After), plan);
        Assert.True(Absent(Prop(Prop(reinc, "homeNow"), "capFill")));
        Assert.All(Prop(Prop(reinc, "campaign"), "runs").EnumerateArray(), r =>
            Assert.True(Absent(Prop(r, "capFill"))));
    }
}
