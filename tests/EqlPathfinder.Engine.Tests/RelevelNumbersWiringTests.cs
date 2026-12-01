using System.Text.Json;
using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// The wiring from the tracker to the page data (docs/specs/relevels-how-it-went.md): each journey holds the one number, Campaign's, and
/// Home, the relevel paces and History's stretch titles read that same number; each journey says its stretch words.
/// </summary>
public class RelevelNumbersWiringTests
{
    private static readonly DateTime Now = new(2026, 11, 19, 12, 0, 0);

    private static string Stamp(DateTime t) => t.ToString("ddd MMM dd HH:mm:ss yyyy", System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public async Task EveryPageReadsTheJourneysOneNumberAndItsStretchWords()
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-rnw-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var log = Path.Combine(dir, "eqlog_Venun_oggok.txt");
        var t0 = Now.AddHours(-5);
        string L(double m, string text) => $"[{Stamp(t0.AddMinutes(m))}] {text}";
        var lines = new List<string>();
        void Relevel(double at, string[] classes, string trio)
        {
            lines.Add(L(at, "You have gained the ability \"Race Reincarnation: Ogre\" at a cost of 0 ability points."));
            foreach (var c in classes) lines.Add(L(at, $"You have gained the ability \"Class Reincarnation: {c}\" at a cost of 0 ability points."));
            lines.Add(L(at + 1, $"[20 {trio}] Venun (Ogre) ZONE: Befallen"));
            lines.Add(L(at + 2, "You have entered Befallen 1 (Refined)."));
            for (int k = 0; k < 24; k++) { lines.Add(L(at + 3 + k * 0.5, "You gain experience! (3.000%)")); lines.Add(L(at + 3 + k * 0.5, "You have slain a lava guardian!")); }
            lines.Add(L(at + 10, "You have gained a level! Welcome to level 21!"));
            lines.Add(L(at + 17, "You have completed the Dungeon Crawl and earned reward loot!"));
        }
        Relevel(0, ["Warrior", "Cleric", "Ranger"], "WAR/CLR/RNG");
        Relevel(120, ["Monk", "Paladin", "Druid"], "MNK/PAL/DRU");
        lines.Add(L(300, "[21 WAR/CLR/RNG] Venun (Ogre) ZONE: Befallen"));
        File.WriteAllLines(log, lines);
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", log, [log]), new TrackerOptions { Expansions = [new("Classic", DateTime.MinValue, 50)], EnteredCounts = { ["race:Ogre"] = new(7, t0.AddDays(-1)) } }, new FixedClock(Now));
            await svc.ImportHistoryAsync();
            svc.Start();
            var plan = new CampaignPlan { Classes = { ["MAG"] = 1 } };
            var data = await svc.Query(s =>
            {
                plan = s.RebuildCampaign(plan, new CampaignRoles([], false));
                return JsonSerializer.SerializeToNode(s.ReincarnationData(plan), PageJson.Options)!.AsObject();
            });
            var journeys = data["journeys"]!.AsArray();
            var numbers = journeys.Select(j => j!["number"]!.GetValue<int>()).ToList();
            var campaign = data["campaign"]!;
            // Campaign's own numbers for the two reincarnations, newest journey first.
            int before = campaign["before"]!.GetValue<int>();
            var runs = campaign["played"]!.AsArray().Select(p => p!["n"]!.GetValue<int>())
                .Concat(campaign["runs"]!.AsArray().Where(r => r!["state"]!.GetValue<string>() is "leveling" or "done").Select(r => before + r!["n"]!.GetValue<int>())).ToList();
            Assert.Equal(runs.Order(), numbers.Order());
            Assert.Equal(2, numbers.Distinct().Count());
            // Ranks hold runs the log never saw, so Campaign starts past 1: a page that counted for itself (1, 2) would read differently.
            Assert.All(numbers, n => Assert.True(n > 2, $"number {n} should follow the runs the counts hold"));
            Assert.Equal(numbers.Max() + 1, data["homeNow"]!["nextNumber"]!.GetValue<int>());
            // Home, the paces and History's stretch titles read the same.
            var index = data["homeNow"]!["now"]!["journeyIndex"]!.GetValue<int>();
            Assert.Equal(numbers[index], data["homeNow"]!["now"]!["number"]!.GetValue<int>());
            var byStart = journeys.Select((j, i) => (Number: numbers[i], Start: j!["start"]!.GetValue<DateTime>())).OrderBy(x => x.Start).Select(x => x.Number).ToList();
            Assert.Equal(byStart, data["paces"]!["paces"]!.AsArray().Select(p => p!["number"]!.GetValue<int>()));
            var titles = data["stretches"]!.AsArray().Select(x => x!["title"]?.GetValue<string>()).Where(t => t != null).ToList();
            Assert.Equal(numbers.Order().Select(n => n), titles.Select(t => int.Parse(t!.Split(' ')[1])).Distinct().Order());
            Assert.All(journeys, j => Assert.StartsWith("D1 20–21", (string)j!["stretchWords"]!));
            var nextN = campaign["runs"]!.AsArray().First(r => r!["state"]!.GetValue<string>() == "next")!["n"]!.GetValue<int>();
            Assert.Equal(before + nextN, data["homeNow"]!["nextNumber"]!.GetValue<int>());
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }
}
