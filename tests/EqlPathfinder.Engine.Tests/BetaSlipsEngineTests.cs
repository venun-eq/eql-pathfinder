using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>docs/specs/beta-page-slips.md, the engine's parts: a played race is never locked, and a trio is written in the game's order.</summary>
public class BetaSlipsEngineTests
{
    private static readonly DateTime Now = new(2026, 11, 19, 12, 0, 0);

    [Fact]
    public void ARaceYouHavePlayedIsNeverLockedAndTheSettingIsLeftAlone()
    {
        var ranks = new Dictionary<string, int> { ["Human"] = 1, ["Dwarf"] = 0 };
        Assert.Equal(["Dwarf"], Campaign.StillLocked(["Human", "Dwarf"], ranks));
    }

    [Fact]
    public async Task ThePlanTheServiceReadsDropsAPlayedRaceFromLockedAndKeepsTheStoredOne()
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-slips-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var log = Path.Combine(dir, "eqlog_Venun_oggok.txt");
        string Stamp(int m) => Now.AddMinutes(m).ToString("ddd MMM dd HH:mm:ss yyyy", System.Globalization.CultureInfo.InvariantCulture);
        File.WriteAllLines(log, [$"[{Stamp(-30)}] Welcome to EverQuest!", $"[{Stamp(-20)}] You have gained the ability \"Race Reincarnation: Human\" at a cost of 0 ability points."]);
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", log, [log]), new TrackerOptions { Expansions = [new("Classic", DateTime.MinValue, 50)] }, new FixedClock(Now));
            await svc.ImportHistoryAsync();
            svc.Start();
            var plan = Campaign.Preset("all");
            plan.Locked = ["Human", "Dwarf"];
            var (v, human) = await svc.Query(s => (s.CampaignData(plan, s.Journeys(), new CampaignRoles([], false)), s.RaceRanks()["Human"]));
            Assert.True(human >= 1);
            Assert.Equal(["Dwarf"], v.Plan.Locked);
            Assert.Equal(["Human", "Dwarf"], plan.Locked);
        }
        finally { try { Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void ATrioIsWrittenAsTheLogSawItOnNowFirstThenInItsLastRelevelThenAsTheKey()
    {
        var seen = new[] { "ROG/PAL/BER", "BER/ROG/PAL" };
        Assert.Equal("PAL/ROG/BER", BoardPage.GameOrder("BER/PAL/ROG", "PAL/ROG/BER", seen));   // the one on now
        Assert.Equal("BER/ROG/PAL", BoardPage.GameOrder("BER/PAL/ROG", "WAR/CLR/DRU", seen));    // the latest relevel with it
        Assert.Equal("BER/PAL/ROG", BoardPage.GameOrder("BER/PAL/ROG", null, []));               // never seen: the plan's order
    }
}
