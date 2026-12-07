using System.Text.Json;
using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/trio-edits-page.md, part 2a: the plumbing from the window to the engine. The TrackerService's calls (move, Pick, Change, the preview) answer for the board last sent,
/// their edits go through the stored plan and come back in the next page data, and the page data carries what the page draws.
/// </summary>
public class TrioEditsPageTests
{
    private static readonly DateTime Now = new(2026, 11, 19, 12, 0, 0);
    private static string Stamp(DateTime t) => t.ToString("ddd MMM dd HH:mm:ss yyyy", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Two trios played below the cap of 50: WAR/CLR/RNG to 34, then BRD/DRU/ENC from 20 to 25. Two rows on the board.</summary>
    private static async Task<T> With<T>(Func<TrackerService, Task<T>> body)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-tep-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var log = Path.Combine(dir, "eqlog_Venun_oggok.txt");
        var t0 = Now.AddHours(-6);
        string L(double m, string text) => $"[{Stamp(t0.AddMinutes(m))}] {text}";
        var lines = new List<string>();
        void Climb(double at, string trio, string[] names, int from, int to)
        {
            foreach (var c in names) lines.Add(L(at, $"You have gained the ability \"Class Reincarnation: {c}\" at a cost of 0 ability points."));
            lines.Add(L(at + 1, $"[{from} {trio}] Venun (Ogre) ZONE: Befallen"));
            lines.Add(L(at + 2, "You have entered Befallen 1 (Refined)."));
            for (int lv = from + 1; lv <= to; lv++)
            {
                lines.Add(L(at + 3 + (lv - from) * 4, "You gain experience! (20.000%)"));
                lines.Add(L(at + 3 + (lv - from) * 4, "You have slain a lava guardian!"));
                lines.Add(L(at + 3 + (lv - from) * 4 + 3.5, $"You have gained a level! Welcome to level {lv}!"));
            }
            lines.Add(L(at + 4 + (to - from) * 4 + 5, $"[{to} {trio}] Venun (Ogre) ZONE: Befallen"));
        }
        Climb(0, "WAR/CLR/RNG", ["Warrior", "Cleric", "Ranger"], 20, 34);
        Climb(120, "BRD/DRU/ENC", ["Bard", "Druid", "Enchanter"], 20, 25);
        File.WriteAllLines(log, lines);
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", log, [log]), new TrackerOptions { Expansions = [new("Classic", DateTime.MinValue, 50)] }, new FixedClock(Now));
            await svc.ImportHistoryAsync();
            svc.Start();
            return await body(svc);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    private static async Task<JsonNode> Board(TrackerService svc, BoardEdits? edits = null)
    {
        var data = await svc.Query(s => s.ReincarnationData(null, null, new PlannerInput(new CampaignRoles(ClassRoles.DefaultCarries, true), false) { Leveling = edits }, routes: true));
        return JsonNode.Parse(JsonSerializer.Serialize(data, PageJson.Options))!["levelingBoard"]!;
    }

    private static string[] Order(JsonNode board) => [.. board["rows"]!.AsArray().Select(r => r!["trio"]!.GetValue<string>())];

    private sealed class Settings : IPlannerSettings
    {
        public Dictionary<string, CampaignPlan> Campaigns { get; set; } = new();
        public Dictionary<string, NewCampaignPlan> NewCampaigns { get; set; } = new();
    }

    [Fact]
    public async Task MovingARowGivesTheEditsThatPutTheOrderAsMovedAndNothingBeforeABoardWasSent()
    {
        await With(async svc =>
        {
            Assert.False((await svc.Query(s => s.LevelingMove(2, true))).Ok);   // no board sent yet
            var first = await Board(svc);
            Assert.Equal(2, Order(first).Length);
            var (ok, edits) = await svc.Query(s => s.LevelingMove(2, true));
            Assert.True(ok);
            var moved = await Board(svc, edits);
            Assert.Equal(Order(first).Reverse(), Order(moved));
            Assert.False(moved["pathfindersOrder"]!.GetValue<bool>());
            // The same up-arrow on row 1 has no neighbour: nothing new is kept.
            var (_, again) = await svc.Query(s => s.LevelingMove(1, true));
            Assert.Equal(edits!.Key, again!.Key);
            return 0;
        });
    }

    [Fact]
    public async Task AMoveOrSaveForARowThatIsAnotherTrioNowDoesNothing()
    {
        await With(async svc =>
        {
            var first = await Board(svc);
            var order = Order(first);
            // The page showed row 2 as order[1]; a ding that re-sent the board put another trio there.
            var (ok, edits) = await svc.Query(s => s.LevelingMove(2, true, order[1]));
            Assert.True(ok);
            Assert.NotNull(edits);
            Assert.False((await svc.Query(s => s.LevelingMove(2, true, order[0]))).Ok);
            Assert.False((await svc.Query(s => s.LevelingMove(3, true, order[1]))).Ok);
            Assert.Null(await svc.Query(s => s.LevelingChange(2, ["ENC", "DRU", "BRD"], order[0])));
            Assert.NotNull(await svc.Query(s => s.LevelingChange(2, ["ENC", "DRU", "BRD"], order[1])));
            return 0;
        });
    }

    [Fact]
    public async Task TheEditsGoThroughTheStoredPlanAndBackToPathfindersLeavesNoneAndTheOrderIsPathfinders()
    {
        await With(async svc =>
        {
            var first = await Board(svc);
            var (_, edits) = await svc.Query(s => s.LevelingMove(2, true));
            var settings = new Settings();
            PlannerSwitch.StoreLevelingEdits(settings, "Venun", edits);
            var stored = PlannerSwitch.LevelingEditsFor(settings, "Venun");
            Assert.Equal(edits!.Key, stored!.Key);
            Assert.NotEqual(Order(first), Order(await Board(svc, stored)));
            PlannerSwitch.StoreLevelingEdits(settings, "Venun", null);
            Assert.Null(PlannerSwitch.LevelingEditsFor(settings, "Venun"));
            Assert.Equal(Order(first), Order(await Board(svc, null)));
            return 0;
        });
    }

    [Fact]
    public async Task ThePreviewIsTheEnginesChangeAnsweredWithItsRowItsMovesAndWhatSaveKeepsAndPickAnswersOnTheSameBoard()
    {
        await With(async svc =>
        {
            await Board(svc);
            var pick = await svc.Query(s => s.LevelingPick(1));   // no hours known here: no cheaper trio, never a guess
            Assert.Null(pick);
            // Some pick of three seen classes gives the row a trio of its own; the engine decides which (its tests have the cases), this finds one the log's classes allow.
            string[] seen = ["BRD", "CLR", "DRU", "ENC", "RNG", "WAR"];
            string[]? picked = null;
            ChangePreview? change = null;
            foreach (var x in seen.Select((c, i) => (c, i)))
                foreach (var y in seen.Skip(x.i + 1).Select((c, j) => (c, j + x.i + 1)))
                    foreach (var z in seen.Skip(y.Item2 + 1))
                        if (picked == null && (await svc.Query(s => s.LevelingChange(1, [x.c, y.c, z]))) is { Row: not null, Moves.Count: > 0 } found) { picked = [x.c, y.c, z]; change = found; }
            Assert.NotNull(picked);
            string trio = change!.Row!.Trio;
            var page = JsonNode.Parse(JsonSerializer.Serialize(await svc.Query(s => s.LevelingPreviewFor(1, picked!)), PageJson.Options))!;
            Assert.Equal(1, page["number"]!.GetValue<int>());
            Assert.Equal(trio, page["row"]!["trio"]!.GetValue<string>());
            Assert.True(page["saves"]!.GetValue<bool>());
            Assert.Contains(page["moves"]!.AsArray(), m => m!["member"]!.GetValue<string>() == change.Moves[0].Member && m["from"]!.GetValue<int>() == change.Moves[0].FromNumber);
            Assert.NotNull(page["board"]!["rows"]);
            // A class the log has never seen earn: no row, nothing to save.
            var none = JsonNode.Parse(JsonSerializer.Serialize(await svc.Query(s => s.LevelingPreviewFor(1, ["WAR", "CLR", "PAL"])), PageJson.Options))!;
            Assert.False(none["saves"]!.GetValue<bool>());
            Assert.Null(none["row"]);
            return 0;
        });
    }

    [Fact]
    public void ThePageDataCarriesTheEditPricesTheTotalsPriceTheLeftLinesAndTheRacesName()
    {
        var reinc = new DateTime(2026, 11, 25);
        var old = new DateTime(2026, 11, 20);
        var members = new List<MemberState>
        {
            new("High Elf", true, 1, 0, true, null, null, null),
            new("BER", false, 1, 1, true, reinc, null, null), new("PAL", false, 1, 1, true, reinc, null, null), new("ROG", false, 1, 1, true, reinc, null, null),
            new("DRU", false, 34, 1, true, null, "BRD/DRU/WAR", old), new("BRD", false, 34, 1, true, null, "BRD/DRU/WAR", old), new("WAR", false, 50, 1, true, null, "BRD/DRU/WAR", old),
        };
        var i = new BoardInput(50, members, "BER/PAL/ROG", (_, l) => new LevelPace(0.1 + l * 0.01, PaceSource.You), new DateOnly(2026, 12, 1));
        var moved = i with { Edits = LevelingBoard.Move(i, 2, up: true) };
        var page = JsonNode.Parse(JsonSerializer.Serialize(BoardPage.Of(LevelingBoard.Of(moved), null, 3.8, 14, true), PageJson.Options))!;
        Assert.Equal("High Elf", page["raceName"]!.GetValue<string>());
        Assert.True(page["extraHours"]!.GetValue<double>() > 0.5);
        Assert.False(page["pathfindersOrder"]!.GetValue<bool>());
        Assert.Equal("Moved", page["note"]!.GetValue<string>());
        Assert.True(page["movedByRace"]!.GetValue<bool>());
        Assert.NotNull(page["rows"]![1]!["moveUp"]);
        Assert.Null(page["rows"]![0]!["moveUp"]);
        Assert.NotNull(page["left"]);
    }
}
