using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// History shows fighting time and DPS on both clocks (docs/specs/history-fighting-time.md): Fighting is the seconds the damage flowed
/// (capped at Active), Fight DPS divides by it, Active DPS (the old DPS) by Active; both blank with no damage, "—" with no rate.
/// </summary>
public class HistoryFightingTimeStats
{
    private static readonly DateTime T0 = new(2026, 11, 16, 18, 0, 0);

    private static Visit Crawl(double minutes, int kills, bool finished, long damage, double fightSeconds)
    {
        var v = new Visit
        {
            Id = "v",
            Zone = "Kedge Keep",
            BaseZone = "Kedge Keep",
            Difficulty = 4,
            Start = T0,
            ActiveSeconds = minutes * 60,
            Kills = kills,
            KillPercent = kills * 2,
            Completed = finished,
            Closed = true,
            ExitedAt = T0.AddMinutes(minutes),
        };
        v.Damage.Total = damage;
        v.Damage.FightSeconds = fightSeconds;
        for (int i = 0; i < kills; i++) v.KillTimes.Add(T0.AddSeconds((i + 1) * minutes * 60 / (kills + 1)));
        return v;
    }

    private static VisitStats Stats(Visit v, double minutes) => VisitStats.From(v, T0.AddMinutes(minutes), new TrackerOptions());

    [Fact]
    public void FightingIsTheSecondsTheDamageFlowedAndFightDpsDividesByThem()
    {
        var s = Stats(Crawl(17.1, 40, false, 240_000, 588), 17.1);
        Assert.Equal(9.8, s.FightMinutes!.Value, 6);
        Assert.Equal(240_000 / 588.0, s.FightDps!.Value, 6);
        Assert.Equal(240_000 / (s.ActiveMinutes * 60), s.Dps!.Value, 6);
    }

    [Fact]
    public void FightingCannotPassActive()
    {
        var s = Stats(Crawl(10, 40, false, 100_000, 900), 10);   // 15 minutes of damage in a 10 minute visit
        Assert.Equal(s.ActiveMinutes, s.FightMinutes!.Value, 6);
        Assert.Equal(100_000 / (s.ActiveMinutes * 60), s.FightDps!.Value, 6);
    }

    [Fact]
    public void AVisitWithNoDamageHasNoFightingAndNoDpsOnEitherClock()
    {
        var s = Stats(Crawl(15, 40, false, 0, 0), 15);
        Assert.Null(s.FightMinutes);
        Assert.Null(s.FightDps);
        Assert.Null(s.Dps);
    }

    [Fact]
    public void TooFewKillsGiveNoRateOnEitherClockButFightingStillShows()
    {
        var s = Stats(Crawl(5, 3, false, 50_000, 120), 5);
        Assert.Equal(2.0, s.FightMinutes!.Value, 6);
        Assert.Null(s.FightDps);
        Assert.Null(s.Dps);
    }
}

public sealed class FightingPages : IAsyncLifetime
{
    internal PageRun Run { get; private set; } = null!;

    private static JsonObject Row(JsonObject like, string zone, string start, double? fighting, double? fightDps, double? dps, Action<JsonObject>? more = null)
    {
        var row = (JsonObject)JsonNode.Parse(like.ToJsonString())!;
        row["baseZone"] = zone; row["zone"] = zone; row["difficulty"] = 4; row["openWorld"] = false; row["unknownZone"] = false; row["tooShort"] = false;
        row["start"] = start; row["zonedOut"] = "2026-11-18T17:03:00"; row["state"] = "left"; row["gain"] = "levels";
        row["wholeMinutes"] = 17.3; row["activeMinutes"] = 17.1; row["idleMinutes"] = 0; row["afterMinutes"] = 0.2; row["outsideMinutes"] = 0;
        row["fightMinutes"] = fighting; row["fightDps"] = fightDps; row["dps"] = dps;
        row["damage"] = 240000; row["fightOldCount"] = false; row["fightUsual"] = null; row["fightUsualRuns"] = 0; row["fightUsualLevels"] = "levels 36–40";
        row["takenPerSecond"] = fighting == null ? null : 61; row["betweenSeconds"] = fighting == null ? null : 7;
        row["abilityPercents"] = new JsonArray(Ability("melee", 41), Ability("pet melee", 27), Ability("Ice Comet", 12), Ability("Flame Lick", 8));
        row["otherAbilityPercent"] = 12; row["fightingPercent"] = fighting == null ? null : 57; row["fightUsualPercent"] = null;
        more?.Invoke(row);
        return row;
    }

    private static JsonObject Ability(string key, long value) => new() { ["key"] = key, ["value"] = value };

    internal static JsonObject Message(JsonObject baseMessage, string gain)
    {
        var message = (JsonObject)JsonNode.Parse(baseMessage.ToJsonString())!;
        var like = (JsonObject)message["history"]!.AsArray()[0]!;
        message["history"] = new JsonArray(
            Row(like, "Alpha Keep", "2026-11-18T16:46:00", 9.8, 412, 236, r => { r["fightUsual"] = 380; r["fightUsualRuns"] = 6; r["fightUsualPercent"] = 108; }),
            Row(like, "Delta Reach", "2026-11-18T17:30:00", 9.8, 300, 170, r => r["fightUsualRuns"] = 1),
            Row(like, "Beta Hollow", "2026-11-18T18:00:00", null, null, null),
            Row(like, "Gamma Pass", "2026-11-18T17:00:00", 14.1, 284, 230, r => r["fightOldCount"] = true),
            Row(like, "Open Field", "2026-11-18T15:00:00", 9.8, 250, 150, r => r["openWorld"] = true));   // the open world has no usual to name or to lack
        foreach (var row in message["history"]!.AsArray()) row!["gain"] = gain;
        message["reinc"]!["historyBelowCap"] = gain == "levels";   // the engine's answer, from the newest visit's gain
        return message;
    }

    public async Task InitializeAsync()
    {
        var baseMessage = await PageMessage.FromFixture();
        var opened = await PageRuns.AtOnce(h => h.Run("crawls", PageStep.Send(Message(baseMessage, "levels")), PageStep.Read("both"),
            PageStep.Click("th[data-k=fightDps]"), PageStep.Click("#colsSeg [data-g=Fighting]"), PageStep.Read("hidSorted"), PageStep.Click("#colsSeg [data-g=Fighting]"),
            PageStep.Click("#colsSeg [data-g='Major-eq']"), PageStep.Read("majorEq"),
            PageStep.Send(Message(baseMessage, "bar")), PageStep.Read("atCap"),
            PageStep.Send(Message(baseMessage, "levels")), PageStep.Read("backBelow"),
            PageStep.Type("#q", "Beta"), PageStep.Read("healer")));
        Run = opened.Runs[0];
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class HistoryFightingTimePageTests(FightingPages pages) : IClassFixture<FightingPages>
{
    private static string Flat(string text) => Regex.Replace(text, @"\s+", " ");

    [Fact]
    public void ColumnsSitInTheSpecsOrderAndBelowTheCapStartOnLevelsAndFighting()
    {
        var head = Flat(pages.Run.At("both").Text("crawlTable"));
        Assert.Contains("Kills K/min Kill speed Fight DPS Active DPS Taken/s Kill s Between s Active Fighting Idle Deaths", head);
        Assert.Contains("Levels Gained Lv/h Verdict Kills", head);
        Assert.DoesNotContain("Major-eq", head);
        Assert.DoesNotContain("Reset", head);
        Assert.Equal("Levels Major-eq Fighting", Flat(pages.Run.At("both").Text("colsSeg")));
        Assert.Contains("412", head);
        Assert.Contains("236", head);
        Assert.Contains("9.8", head);
    }

    [Fact]
    public void AtTheCapItStartsOnMajorEqAndFightingAndAClickIsRememberedForThatSideOnly()
    {
        var cap = Flat(pages.Run.At("atCap").Text("crawlTable"));
        Assert.Contains("Verdict Major-eq Major-eq/h Above Major Chest Kills", cap);
        Assert.Contains("Fighting Idle Reset Deaths", cap);
        Assert.DoesNotContain("Gained", cap);
        var below = Flat(pages.Run.At("backBelow").Text("crawlTable"));   // Major-eq was clicked on below the cap: still on there, with Levels
        Assert.Contains("Levels Gained Lv/h Verdict Major-eq", below);
        Assert.Contains("Reset", below);
        Assert.Contains("Major-eq Major-eq/h Above Major Chest", Flat(pages.Run.At("majorEq").Text("crawlTable")));
    }

    [Fact]
    public void HidingTheColumnYouSortByFallsBackToStartNewestFirst()
    {
        string order(string reading) { var t = pages.Run.At(reading).Text("crawlTable"); return string.Join(" ", new[] { "Alpha", "Delta", "Beta", "Gamma" }.OrderBy(n => t.IndexOf(n + " ", StringComparison.Ordinal))); }
        Assert.DoesNotContain("Fight DPS", Flat(pages.Run.At("hidSorted").Text("crawlTable")));
        Assert.Equal("Beta Delta Gamma Alpha", order("hidSorted"));
    }

    [Fact]
    public void EveryHeaderHasItsTip()
    {
        var hover = pages.Run.At("majorEq").Hover("crawlTable");
        foreach (var tip in new[] { "When you zoned in.", "The classes you were on, and your race.", "Where, with an instance's difficulty (D0 to D4).", "Your level zoning in → zoning out.",
            "Kills while you were inside.", "Times you died here.", "counted in Major motes (a Major is 1, a Greater 2, an Infinite 32)", "The part of Major-eq from Greater motes and up.",
            "The part of Major-eq from the Reward Chest.", "Minutes from leaving the instance before to entering this one.",
            "Seconds a kill took, the middle of your kills here. Between s is the rest of the time a kill.", "Seconds between kills: Active time outside fights, a kill",
            "Damage that hit you, a second of Fighting: how hard the place hit back.", "Gaps past 3 minutes with no kill", "Time you or your pet were in a fight, counted as the fight meter counts",
            "the fight meter's DPS on its Fighting time clock. The bar's tick is your usual here.", "the pulls and waits between fights count too, so it reads lower than Fight DPS.",
            "Levels this visit gave", "Judged by what you played." })
            Assert.Contains(tip, hover);
        Assert.Contains("Levels, Gained, Lv/h", pages.Run.At("both").Hover("colsSeg"));
        Assert.Contains("Fight DPS, Active DPS, Taken/s, Between s, Fighting, Idle", pages.Run.At("both").Hover("colsSeg"));
    }

    [Fact]
    public void TheFightingAndTimeHoversSayHowMuchOfActiveWasFighting()
    {
        var hover = pages.Run.At("both").Hover("crawlTable");
        Assert.Contains("9.8 of 17.1 active min fighting (57%)", hover);
        Assert.Contains("Active 17.1, of it fighting 9.8", hover);
    }

    [Fact]
    public void ARelevelLineSpansExactlyTheColumnsShown()
    {
        int heads(string reading) => pages.Run.At(reading).Text("crawlTable").Split('\n')[0].Split('\t', StringSplitOptions.RemoveEmptyEntries).Length;
        var both = pages.Run.At("both").Spans("crawlTable").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var hidden = pages.Run.At("hidSorted").Spans("crawlTable").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Assert.NotEmpty(both);
        Assert.All(both, s => Assert.Equal(heads("both"), int.Parse(s)));
        Assert.All(hidden, s => Assert.Equal(heads("hidSorted"), int.Parse(s)));
        Assert.True(heads("hidSorted") < heads("both"));   // the Fighting group switched off: the lines shrink with the table
    }

    [Fact]
    public void FightDpsHoverHasTheUsualLineOrWhyThereIsNoneAndTheTopAbilitiesLabelled()
    {
        var hover = pages.Run.At("both").Hover("crawlTable");
        Assert.Contains("412 a second over 9.8 min of Fighting", hover);
        Assert.Contains("Your usual here 380 (108%), from your 6 earlier visits to Alpha Keep D4 at levels 36–40", hover);
        Assert.Contains("No usual here yet: it starts at 3 earlier visits to Delta Reach D4 within 2 levels", hover);
        Assert.Single(Regex.Matches(hover, "No usual here yet"));   // not on the open-world row
        Assert.Contains("9.8 of 17.1 active min fighting (57%)", hover);
        Assert.Contains("Melee 41% · Pet 27% · Ice Comet 12% · Flame Lick 8% · other 12%", hover);
    }

    [Fact]
    public void ABetweenSecondsAndTakenCellShowWholeSeconds()
    {
        var head = Flat(pages.Run.At("both").Text("crawlTable"));
        Assert.Matches(@"Alpha Keep D4.* 412 236 61 .* 7 17\.1 9\.8", head);
    }

    [Fact]
    public void AnOldCountVisitShowsTheApproxMarkAndSaysWhyOnEachOfItsFourCells()
    {
        var run = pages.Run.At("both");
        Assert.Matches(@"Gamma Pass D4.* ≈ ?284 230 ≈ ?61 .* ≈ ?7 17\.1 ≈ ?14\.1", Flat(run.Text("crawlTable")));
        Assert.Contains("Active 17.1, of it fighting ≈14.1", run.Hover("crawlTable"));
        Assert.Equal(4, Regex.Matches(run.Hover("crawlTable"), "The logs for this visit are gone, so its fighting time was counted the older way").Count);
        Assert.Contains("≈: counted the older way, because the logs for that visit are gone.", Flat(run.Text("page-crawls")));
    }

    [Fact]
    public void TheNoteUnderTheTableSaysWhatFightingCounts()
    {
        Assert.Contains("Fighting counts the time you or your pet were in a fight, as the fight meter does; Fight DPS and Taken/s divide by it; Between s is the rest of Active, a kill.", Flat(pages.Run.At("both").Text("page-crawls")));
    }

    [Fact]
    public void AVisitWithNoDamageIsBlankNotZero()
    {
        var run = pages.Run.At("healer");
        Assert.Contains("Beta Hollow", run.Text("crawlTable"));
        Assert.DoesNotContain("of 17.1 active min fighting", run.Hover("crawlTable"));
        Assert.DoesNotContain("of it fighting", run.Hover("crawlTable"));
        Assert.Contains("Active 17.1", run.Hover("crawlTable"));
        Assert.DoesNotContain("Fight DPS 0", Flat(run.Text("crawlTable")));
        Assert.DoesNotContain("≈", run.Text("crawlTable"));
        Assert.DoesNotContain("≈: counted", Flat(run.Text("page-crawls")));
    }
}
