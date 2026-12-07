using System.Text.Json;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

// fifty-bar-percent (report #57): Home's "Level 50's bar" counts the crawl still in progress, as the session's
// "+N% of 50's bar" chip on the same card does. The crawl here starts after the app has read the log, as in play:
// HomeFarmingAt50BeforeKunarkCarriesTheCapFillWithTheBarIncludingTheOpenVisit reads a log whose crawl was already open
// when the app started, so the read put it in History and that test never saw the live case.
public partial class KunarkCapTests
{
    /// <summary>At 50 on PAL/MNK/SHM: one crawl done (8 kills at 2%), read when the app starts.</summary>
    static IEnumerable<string> OneCrawlDoneAt50(DateTime day) =>
    [
        L(day.AddHours(9), "You have entered Nagafen's Lair."),
        L(day.AddHours(9).AddSeconds(10), "[50 PAL/MNK/SHM] Venun (Ogre) ZONE: Nagafen's Lair"),
        .. Crawl(day, 10),
    ];

    /// <summary>A crawl that starts once the app is running, 10 kills at 3% with the AA cap line before each, no exit yet.</summary>
    static IEnumerable<string> CrawlInProgress(DateTime day)
    {
        var t = day.AddHours(11).AddMinutes(1);
        yield return L(t, "You have entered Nektropos Castle 4 (Refined).");
        for (int i = 1; i <= 10; i++)
        {
            yield return L(t.AddMinutes(i), "You have reached the AA point cap, and cannot gain any further experience until some of your stored AA point pool is used.");
            yield return L(t.AddMinutes(i), "You gain experience! (3.000%)");
            yield return L(t.AddMinutes(i), "You have slain a ghoul!");
        }
    }

    /// <summary>The page data's reinc part and the snapshot's session bar, before and after a crawl the service reads live.</summary>
    static async Task<(JsonElement Before, JsonElement After, double SessionBar)> CapFillAcrossALiveCrawl(DateTime day, CampaignPlan plan)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-capfill-live-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var log = Path.Combine(dir, "eqlog_Venun_oggok.txt");
            File.WriteAllLines(log, OneCrawlDoneAt50(day));
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            // The clock sits a minute past the live crawl's last kill: the log is never silent, so no tick ends the crawl.
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", log, [log]), new TrackerOptions(), new FixedClock(day.AddHours(11).AddMinutes(12)));
            await svc.ImportHistoryAsync();
            svc.Start();
            var before = JsonSerializer.SerializeToElement(await svc.Query(s => s.ReincarnationData(plan, routes: true))).Clone();

            File.AppendAllLines(log, CrawlInProgress(day));
            var snap = await svc.Query(s => s.BuildSnapshot());
            for (int i = 0; i < 100 && snap.Current?.Kills != 10; i++) { await Task.Delay(100); snap = await svc.Query(s => s.BuildSnapshot()); }
            Assert.Equal(10, snap.Current?.Kills);   // the service has read the whole crawl, and it is still open
            var after = JsonSerializer.SerializeToElement(await svc.Query(s => s.ReincarnationData(plan, routes: true))).Clone();
            return (before, after, snap.Session.CapBar);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    [Fact]
    public async Task HomesFiftyBarCountsTheCrawlInProgressAsTheSessionChipDoes()
    {
        var (before, after, sessionBar) = await CapFillAcrossALiveCrawl(Before, PlanOf(("Human", ["WAR", "CLR", "ENC"])));
        double was = Prop(HomeFill(before), "bar").GetDouble(), now = Prop(HomeFill(after), "bar").GetDouble();
        Assert.Equal(30, sessionBar, 3);   // the chip: this session's crawl, 10 kills at 3%
        Assert.True(Math.Abs(now - (was + sessionBar)) < 1e-6,
            $"the header's bar should be {was:0.###}% done before plus the crawl in progress's {sessionBar:0.###}%, " +
            $"{was + sessionBar:0.###}%; it reads {now:0.###}% ({Prop(HomeFill(after), "barWords")})");
    }

    [Fact]
    public async Task ACrawlOpenWhenTheAppStartsFillsTheBarOnce()
    {
        // The clock a minute past the crawl's last kill (10:08): the start-up read leaves it open, and it is in History too.
        var (reinc, sessionBar) = await CapFillOn(Before.AddHours(10).AddMinutes(9), FarmingAt50(Before), PlanOf(("Human", ["WAR", "CLR", "ENC"])));
        double bar = Prop(HomeFill(reinc), "bar").GetDouble();
        Assert.Equal(16, sessionBar, 3);   // the chip: 8 kills at 2%
        Assert.True(Math.Abs(bar - sessionBar) < 1e-6, $"the one crawl in progress is the whole bar, counted once: {bar:0.###}% against the chip's {sessionBar:0.###}%");
    }

    [Fact]
    public async Task TheStripSinceTheDingCountsTheCrawlInProgress()
    {
        var (before, after, _) = await CapFillAcrossALiveCrawl(Before, PlanOf(("Human", ["WAR", "CLR", "ENC"])));
        JsonElement Since(JsonElement reinc) => Prop(Prop(HomeFill(reinc), "leg"), "since");
        int was = Prop(Since(before), "crawls").GetInt32(), now = Prop(Since(after), "crawls").GetInt32();
        Assert.True(now == was + 1, $"\"since the ding: N crawls\" should count the crawl in progress: {was} before it, {now} with it");
    }
}
