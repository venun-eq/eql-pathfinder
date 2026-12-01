using System.Text;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Sharing;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// What's sent about the open world (docs/specs/open-world-visits.md, decisions 6-9). Until open-world-share, the open world goes
/// as it always did: every hunt as a stretch with today's id and numbers, never as an instance. The first guard's expected text
/// was written on the engine before open-world visits and is never edited: only its set-up may change.
/// </summary>
public class ShareOpenWorldTests
{
    private static string L(string day, string hms, string body) => $"[{day} {hms} 2026] {body}";

    /// <summary>One log through the call the app makes (<see cref="TrackerService.ShareRead"/>), written as text: kind, id and seq of every unit, and each hunt's JSON and hash.</summary>
    private static async Task<string> Sent(IEnumerable<string> lines)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-shareow-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var log = Path.Combine(dir, TestLog.LiveName);
        File.WriteAllLines(log, lines);
        try
        {
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using var svc = new TrackerService(store, TestLog.Logs(log), new TrackerOptions(), new FixedClock(new DateTime(2026, 11, 14, 15, 0, 0)));
            await svc.ImportHistoryAsync();
            var read = await svc.Query(s => s.ShareRead("0.0.0", new byte[16]));
            var sb = new StringBuilder();
            foreach (var u in ShareUnits.From(read.Payload).Where(u => u.Kind != "relevel"))
            {
                sb.Append($"{u.Kind}|{u.Id}|{u.Seq}|{u.Zone}|{u.Day}");
                if (u.Kind == "stretch") sb.Append($"|{ShareUnits.Unzip(u.Facts)}|{u.Hash}");
                sb.Append('\n');
            }
            return sb.ToString();
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }

    private const string Day = "Mon Aug 17";

    /// <summary>
    /// Kills before the first zone line, a stay with over 4 minutes between two kills (two hunts), out of a zone and back inside 4
    /// minutes (one hunt), a hunt between leaving an instance and coming back inside 10 minutes, a completed crawl
    /// and a hunt still going at the end. <see cref="AtFifty"/> is the kills at 50.
    /// </summary>
    private static IEnumerable<string> TheLog()
    {
        string D(string h, string b) => L(Day, h, b);
        yield return D("11:58:00", "You have gained a level! Welcome to level 20!");
        yield return D("11:59:00", "You gain experience! (2.000%)");
        yield return D("11:59:00", "You have slain a gnoll!");
        yield return D("11:59:30", "You have slain a gnoll!");
        yield return D("12:00:00", "You have entered West Commonlands.");
        yield return D("12:01:00", "You gain experience! (2.000%)");
        yield return D("12:01:00", "You have slain an orc legionnaire!");
        yield return D("12:02:00", "You have slain orc pawn!");
        yield return D("12:10:00", "You gain experience! (2.000%)");
        yield return D("12:10:00", "You have slain an orc legionnaire!");
        yield return D("12:11:00", "You have slain orc pawn!");
        yield return D("12:12:00", "You have entered East Commonlands.");
        yield return D("12:13:30", "You have slain a shadow wolf!");
        yield return D("12:14:00", "You have entered Grobb.");
        yield return D("12:16:00", "You have entered East Commonlands.");
        yield return D("12:16:30", "You gain experience! (2.000%)");
        yield return D("12:16:30", "You have slain a shadow wolf!");
        yield return D("12:20:00", "Player Standin creating instance Befallen 10542.");
        yield return D("12:20:30", "You have entered Befallen 4 (Refined).");
        yield return D("12:21:00", "You gain experience! (3.000%)");
        yield return D("12:21:00", "You have slain a hardened skeleton!");
        yield return D("12:22:00", "You have entered West Commonlands.");
        yield return D("12:24:00", "You gain experience! (2.000%)");
        yield return D("12:24:00", "You have slain an orc legionnaire!");
        yield return D("12:25:00", "You have slain orc pawn!");
        yield return D("12:28:00", "You have entered Befallen.");
        yield return D("12:28:20", "You have entered Befallen 4 (Refined).");
        yield return D("12:29:00", "You gain experience! (3.000%)");
        yield return D("12:29:00", "You have slain a sturdy skeleton!");
        yield return D("12:32:00", "You have entered The Rathe Mountains.");
        yield return D("12:40:00", "Player Standin creating instance Nektropos Castle 77.");
        yield return D("12:40:30", "You have entered Nektropos Castle 2 (Awakened).");
        yield return D("12:41:00", "You gain experience! (3.000%)");
        yield return D("12:41:00", "You have slain a ghoul!");
        yield return D("12:50:00", "You have completed the Dungeon Crawl and earned reward loot!");
        yield return D("12:51:00", "Standin has been removed from Nektropos Castle.");
        yield return D("12:51:10", "You have entered Nektropos Castle.");
        yield return D("12:52:00", "You gain experience! (3.000%)");
        yield return D("12:52:00", "You have slain a ghoul!");
        yield return D("12:53:00", "You have entered Lake Rathetear.");
        yield return D("13:00:00", "You have entered Oggok.");
        yield return D("13:01:00", "You gain experience! (3.000%)");
        yield return D("13:01:00", "You have slain a gnoll!");
        yield return D("13:02:00", "You have slain a gnoll!");
    }

    /// <summary>Play at 50 in the open world: the ding, then kills in two zones, then a stay with none. Nothing of it is sent.</summary>
    private static IEnumerable<string> AtFifty()
    {
        string D(string h, string b) => L(Day, h, b);
        yield return D("12:00:00", "You have gained a level! Welcome to level 49!");
        yield return D("12:00:10", "You have entered Oggok.");
        yield return D("12:01:00", "You gain experience! (100.000%)");
        yield return D("12:01:00", "You have slain a gnoll!");
        yield return D("12:01:00", "You have gained a level! Welcome to level 50!");
        yield return D("12:02:00", "You gain experience! (3.000%)");
        yield return D("12:02:00", "You have slain a gnoll!");
        yield return D("12:03:00", "You have slain a gnoll!");
        yield return D("12:05:00", "You have entered Lake Rathetear.");
        yield return D("12:06:00", "You gain experience! (3.000%)");
        yield return D("12:06:00", "You have slain a gnoll!");
        yield return D("12:08:00", "You have entered Oggok.");
    }

    /// <summary>A guard: green on the engine as it was before open-world visits, and on every engine after it.</summary>
    [Fact]
    public async Task WhatIsSentAboutTheOpenWorldIsWhatWasSentBefore()
    {
        Assert.Equal(Expected.ReplaceLineEndings("\n"), (await Sent(TheLog())).TrimEnd().ReplaceLineEndings("\n"));
        Assert.Equal(ExpectedAtFifty.ReplaceLineEndings("\n"), (await Sent(AtFifty())).TrimEnd().ReplaceLineEndings("\n"));
    }

    /// <summary>Decision 7: an open-world visit is never a crawl or instance unit; only the two instances in the log are (the zones are the places' names, not an open-world stay's).</summary>
    [Fact]
    public async Task AnOpenWorldVisitIsNeverSentAsAnInstance()
    {
        var crawls = (await Sent(TheLog())).Split("\n", StringSplitOptions.RemoveEmptyEntries).Where(l => l.StartsWith("crawl|", StringComparison.Ordinal)).Select(l => l.Split('|')[3]).ToList();
        Assert.Equal(["Befallen", "Nektropos Castle"], crawls);
        Assert.DoesNotContain("crawl|", await Sent(AtFifty()));   // play at 50 in the open world isn't sent at all but as a hunt
    }

    // Written from the engine as it was before open-world visits (decisions 6-9). Never edited after: a change here is a change to what is sent.
    private const string Expected = """
stretch|38a417cebf846c4e90d4|1||2026-08-17|{"id":"38a417cebf846c4e90d4","day":"2026-08-17","seq":1,"kills":[[0,2,0,null,20],[30,0,0,null,20]]}|d480f661fc535855f4a2bcc3
stretch|1df900fa5c48fd3b22d2|2|West Commonlands|2026-08-17|{"id":"1df900fa5c48fd3b22d2","day":"2026-08-17","seq":2,"zone":"West Commonlands","kills":[[0,2,0,null,20],[60,0,0,null,20]]}|fce5172c694dd5524b8623b8
stretch|b317b734b64582e285bc|3|West Commonlands|2026-08-17|{"id":"b317b734b64582e285bc","day":"2026-08-17","seq":3,"zone":"West Commonlands","kills":[[0,2,0,null,20],[60,0,0,null,20]]}|9e00f7908d7d436b6ceb8175
stretch|4a658773723c469c7ae5|4|East Commonlands|2026-08-17|{"id":"4a658773723c469c7ae5","day":"2026-08-17","seq":4,"zone":"East Commonlands","kills":[[0,0,0,null,20],[180,2,0,null,20]]}|5a7688fe08a75c6dd1421afb
crawl|e79573624a519fefa228|5|Befallen|2026-08-17
stretch|5386de81bbbc80fe1e1c|6|West Commonlands|2026-08-17|{"id":"5386de81bbbc80fe1e1c","day":"2026-08-17","seq":6,"zone":"West Commonlands","kills":[[0,2,0,null,20],[60,0,0,null,20]]}|1263fedc56777f72a52e97ad
crawl|55871e66f7afa455b7b5|7|Nektropos Castle|2026-08-17
stretch|ed62a47a05b98a6cee68|8|Nektropos Castle|2026-08-17|{"id":"ed62a47a05b98a6cee68","day":"2026-08-17","seq":8,"zone":"Nektropos Castle","kills":[[0,3,0,null,20]]}|6ee2e40bf1fa3876997d008a
stretch|8f5cdcb8e2ccde448a8e|9|Oggok|2026-08-17|{"id":"8f5cdcb8e2ccde448a8e","day":"2026-08-17","seq":9,"zone":"Oggok","kills":[[0,3,0,null,20],[60,0,0,null,20]]}|ef8fd71d41ed34441a331d15
""";

    private const string ExpectedAtFifty = """
stretch|1df900fa5c48fd3b22d2|1|Oggok|2026-08-17|{"id":"1df900fa5c48fd3b22d2","day":"2026-08-17","seq":1,"zone":"Oggok","kills":[[0,100,0,null,49]]}|8fbd3bfc84ad6f50bf03fc03
""";
}
