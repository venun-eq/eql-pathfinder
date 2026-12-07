using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Storage;

namespace EqlPathfinder.Engine.Tests;

/// <summary>Loot's tiles in headless Edge: the share from Reward Chests, with chest fragments at their worth, drawn from the engine's answer.</summary>
public class LootTilesPageTests
{
    /// <summary>
    /// A fragment counts at the fragment value in the total, so the chest's share has to count it the same way.
    /// Six motes from kills and three chest fragments of the same tier: the chest's share is its fragments' worth
    /// over everything's, not three over the total. The engine (LootTiles.Of) works it out; the page draws it.
    /// </summary>
    [Fact]
    public async Task LootsChestShareCountsChestFragmentsAtTheirWorth()
    {
        var message = (await PageMessage.FromFixture()).With("history", new JsonArray());
        var fv = message.Number("settings.fragmentValue");
        var rows = new JsonObject
        {
            ["kind"] = "loot",
            ["rows"] = new JsonArray(
                new JsonObject { ["t"] = "2026-11-01T10:00:00", ["k"] = 0, ["r"] = 5, ["n"] = 6, ["c"] = 0, ["s"] = "a", ["p"] = "Z", ["i"] = 0, ["v"] = 6 },
                new JsonObject { ["t"] = "2026-11-01T10:01:00", ["k"] = 1, ["r"] = 5, ["n"] = 3, ["c"] = 1, ["s"] = "chest", ["p"] = "Z", ["i"] = 0, ["v"] = 3 * fv }),
        };
        var at = new DateTime(2026, 11, 1, 10, 0, 0);
        PathfinderStore.LootRow[] engineRows =
        [
            new(at, LootKind.Mote, MoteTier.Major, 6, false, "a", "Z", false),
            new(at.AddMinutes(1), LootKind.Fragment, MoteTier.Major, 3, true, "chest", "Z", false),
        ];
        var answer = new JsonObject
        {
            ["kind"] = "lootTiles",
            ["answer"] = JsonNode.Parse(JsonSerializer.Serialize(new { tiles = LootTiles.Of(engineRows, [], fv, new LootFilter(), at.AddDays(1)), loggedSince = (DateTime?)null }, PageJson.Options)),
        };
        var run = new PageHarness().Run("loot", PageStep.Send(message), PageStep.Send(rows), PageStep.Send(answer));
        var expected = Math.Round(3 * fv / (6 + 3 * fv) * 100).ToString("0", CultureInfo.InvariantCulture) + "% from Reward Chests";
        // The number and its label are on separate lines in the page's text.
        Assert.Contains(expected.Replace("% ", "%\n"), run.Text("lootTiles"));
    }

    /// <summary>Before the engine's answer arrives the numbers are unknown, not zero: dashes and "loading", faded; never "0 Major-eq" or "Nothing looted".</summary>
    [Fact]
    public async Task LootWaitingForItsAnswerDrawsDashesAndLoadingNotZeros()
    {
        var message = await PageMessage.FromFixture();
        var run = new PageHarness().Run("loot", PageStep.Send(message));
        var text = run.Text("lootTiles") + run.Text("ledgerTable") + run.Text("lootChart") + run.Text("dropTable");
        Assert.DoesNotContain("0 fragments", text);
        Assert.DoesNotContain("0 Major-eq", text);
        Assert.DoesNotContain("Nothing looted", text);
        Assert.DoesNotContain("Nothing here", text);
        Assert.Contains("Loading every pickup", text);
        Assert.Contains("—", run.Text("lootTiles"));
    }

    /// <summary>Visits before its tiles' answer shows its six tiles as dashes, so the table doesn't jump when they arrive.</summary>
    [Fact]
    public async Task VisitsWaitingForItsTilesDrawsSixDashes()
    {
        var run = new PageHarness().Run("crawls", PageStep.Send(await PageMessage.FromFixture()));
        Assert.Equal(6, run.Text("crawlTiles").Split('\n').Count(l => l.Trim() == "—"));
    }
}
