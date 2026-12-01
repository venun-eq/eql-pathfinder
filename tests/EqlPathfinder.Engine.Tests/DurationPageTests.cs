using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// The one way to write a span (docs/specs/even-and-durations.md), through History → Visits' Time column, which writes each visit's
/// whole minutes with core.js's formatter: under 30 seconds, an hour and a half, a long run, and a hundred hours and more.
/// </summary>
public sealed class DurationPages : IAsyncLifetime
{
    internal PageRun Run { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var message = await PageMessage.FromFixture();
        var like = (JsonObject)message["history"]!.AsArray()[0]!;
        JsonObject Row(string zone, double whole, string start)
        {
            var row = (JsonObject)JsonNode.Parse(like.ToJsonString())!;
            row["baseZone"] = zone; row["zone"] = zone; row["difficulty"] = 4; row["kind"] = "farming"; row["tooShort"] = false; row["completed"] = true;
            row["start"] = start; row["zonedOut"] = start; row["state"] = "left"; row["boss"] = null;
            row["wholeMinutes"] = whole; row["activeMinutes"] = whole; row["idleMinutes"] = 0.0; row["afterMinutes"] = 0.0; row["outsideMinutes"] = 0.0;
            return row;
        }
        message["history"] = new JsonArray(
            Row("Alpha Keep", 0.3, "2026-11-18T16:46:00"), Row("Beta Hollow", 90, "2026-11-18T12:00:00"),
            Row("Gamma Pass", 745, "2026-11-18T11:00:00"), Row("Delta Sanctum", 74400, "2026-11-18T10:00:00"));
        var opened = await PageRuns.AtOnce(h => h.Run("crawls", PageStep.Send(message), PageStep.Read("all")));
        Run = opened.Runs[0];
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class DurationPageTests(DurationPages pages) : IClassFixture<DurationPages>
{
    private string Table => Regex.Replace(pages.Run.At("all").Text("crawlTable"), @"\s+", " ");

    [Fact]
    public void UnderThirtySecondsReadsUnderOneMinuteNeverZero()
    {
        Assert.Contains("under 1 min", Table);
        Assert.DoesNotContain("0 min", Table);
    }

    [Fact]
    public void FromAnHourItIsDecimalHoursAndFromAHundredWholeHours()
    {
        Assert.Contains("1.5 h", Table);
        Assert.Contains("12.4 h", Table);
        Assert.Contains("1,240 h", Table);
        Assert.DoesNotContain("1 h 30", Table);
    }
}
