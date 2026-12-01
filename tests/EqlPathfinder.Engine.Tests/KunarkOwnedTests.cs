using System.Globalization;
using System.Text.Json;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// kunark-owned-answer: the cap is the player's, from whether they own Kunark (docs/specs/kunark-owned-answer.md). One answer for the
/// whole PC: proof in any character's log, then the choice, then a hint, then assumed. Assumed reads exactly as today's date-only cap.
/// </summary>
public class KunarkOwnedTests
{
    static readonly DateTime Launch = new(2026, 12, 8), Day = new(2026, 12, 10);

    static string L(DateTime t, string body) =>
        $"[{t.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {body}";

    static IReadOnlyList<Expansion> Player(params ExpansionAnswer[] answers) => Ownership.ListFor(Expansions.All, answers);
    static IReadOnlyList<Expansion> NotOwned => Player(new ExpansionAnswer("Kunark", Owning.NotOwned));
    static ExpansionAnswer KunarkIn(IReadOnlyList<ExpansionAnswer> answers) => Assert.Single(answers, a => a.Expansion == "Kunark");

    static (PathfinderEngine e, TrackerTests.Sink s) Run(TrackerOptions o, IEnumerable<string> lines)
    {
        var s = new TrackerTests.Sink();
        var e = new PathfinderEngine("Standin", o, s);
        foreach (var l in lines) e.ProcessLine(l);
        e.Flush();
        return (e, s);
    }

    /// <summary>A crawl on <paramref name="day"/> at <paramref name="hour"/>: in, 8 kills at 2% each, out an hour later.</summary>
    static IEnumerable<string> Crawl(DateTime day, int hour = 10)
    {
        var t = day.AddHours(hour);
        yield return L(t, "You have entered Nektropos Castle 4 (Refined).");
        for (int i = 1; i <= 8; i++)
        {
            yield return L(t.AddMinutes(i), "You gain experience! (2.000%)");
            yield return L(t.AddMinutes(i), "You have slain a ghoul!");
        }
        yield return L(t.AddHours(1), "You have entered Nektropos Castle.");
    }

    static IEnumerable<string> Ding(DateTime t, int level) => [L(t, $"You have gained a level! Welcome to level {level}!")];

    static bool AtCap(Visit v, TrackerOptions o) => VisitStats.From(v, v.EndTime, o).AtCap;

    [Fact]
    public void WithNoChoiceAndNoEvidenceKunarkIsAssumedAndEveryCapReadIsTodays()
    {
        var answers = Ownership.Of(Expansions.All, [], null);
        Assert.Equal(Owning.Assumed, KunarkIn(answers).Owning);
        var list = Ownership.ListFor(Expansions.All, answers);
        Assert.Equal(Expansions.All.Select(x => (x.Name, x.From, x.LevelCap)), list.Select(x => (x.Name, x.From, x.LevelCap)));

        // The same play at 50 on 12-10 is the same records as with the shipped list.
        string[] lines = [.. Ding(Day.AddDays(-1).AddHours(9), 50), .. Crawl(Day)];
        var (_, today) = Run(new TrackerOptions(), lines);
        var (_, assumed) = Run(new TrackerOptions { Expansions = list }, lines);
        Assert.Equal(JsonSerializer.Serialize(today.Closed), JsonSerializer.Serialize(assumed.Closed));
        Assert.False(AtCap(Assert.Single(assumed.Closed), new TrackerOptions { Expansions = list }));   // a buyer's 50 after the launch: leveling
    }

    [Fact]
    public void TheAnswerIsProofThenTheChoiceThenAHintThenAssumed()
    {
        var proof = new OwnershipEvidence("Kunark", true, new DateTime(2026, 12, 12));
        var hint = new OwnershipEvidence("Kunark", false, new DateTime(2026, 12, 11));
        var notOwned = new ExpansionAnswer("Kunark", Owning.NotOwned);
        var from20 = new ExpansionAnswer("Kunark", Owning.Owned, new DateTime(2026, 12, 20));

        Assert.Equal(Owning.NotOwned, KunarkIn(Ownership.Of(Expansions.All, [hint], null)).Owning);
        Assert.Equal(from20, KunarkIn(Ownership.Of(Expansions.All, [hint], [from20])));                       // a hint never beats the choice
        Assert.Equal(new ExpansionAnswer("Kunark", Owning.Owned, proof.Day), KunarkIn(Ownership.Of(Expansions.All, [proof, hint], [notOwned])));   // proof beats both, from its day
        Assert.Equal(new ExpansionAnswer("Kunark", Owning.Owned, Launch), KunarkIn(Ownership.Of(Expansions.All, [proof], null)));   // proof alone: owned from the launch, as assumed reads
        Assert.Equal(new ExpansionAnswer("Kunark", Owning.Owned, proof.Day), KunarkIn(Ownership.Of(Expansions.All, [proof], [from20])));   // proof against "owned from" the 20th: the earlier day

        // "Owned from" a day before the launch is owned from the launch: before it the cap is 50 for everyone.
        var from1st = new ExpansionAnswer("Kunark", Owning.Owned, new DateTime(2026, 12, 1));
        Assert.Equal(Launch, KunarkIn(Ownership.Of(Expansions.All, [], [from1st])).From);
        Assert.Equal(Launch, KunarkIn(Ownership.Of(Expansions.All, [proof], [from1st])).From);
        Assert.Equal(50, new TrackerOptions { Expansions = Player(from1st) }.CapOn(new DateTime(2026, 12, 5)));
    }

    [Fact]
    public async Task NotOwnedPlayAt50AfterTheLaunchIsFarmingAtTheCap()
    {
        var o = new TrackerOptions { Expansions = NotOwned };
        var (_, s) = Run(o, [.. Ding(Day.AddDays(-1).AddHours(9), 50), .. Crawl(Day)]);
        var v = Assert.Single(s.Closed);
        Assert.Equal((8, 0.0, true), (v.CapKills, VisitStats.From(v, v.EndTime, o).LevelsGained, AtCap(v, o)));   // its kills' XP is the bar's

        // A relevel reincarnated on 12-09 and at 50 on 12-10 is done.
        var t = Day.AddDays(-1).AddHours(12);
        var (reinc, _) = Run(o,
        [
            L(t, "You have gained the ability \"Class Reincarnation: Paladin\" at a cost of 0 ability points."),
            L(t, "You have gained the ability \"Class Reincarnation: Monk\" at a cost of 0 ability points."),
            L(t, "You have gained the ability \"Class Reincarnation: Shaman\" at a cost of 0 ability points."),
        ]);
        var done = Assert.Single(Journeys.Build([At50(Day.AddHours(14))], reinc.State, o));
        Assert.Equal((true, 50), (done.Done, done.LevelNow));

        // The app's cap now is 50, and Home reads farming.
        var (mode, cap) = await HomeOn(o);
        Assert.Equal(("farming", 50), (mode, cap));
    }

    [Fact]
    public void OwnedFromTheTwentiethIsTheCapUntilThenAndLevelingAfter()
    {
        var o = new TrackerOptions { Expansions = Player(new ExpansionAnswer("Kunark", Owning.Owned, new DateTime(2026, 12, 20))) };
        var (_, s) = Run(o, [.. Ding(new DateTime(2026, 12, 14, 9, 0, 0), 50), .. Crawl(new DateTime(2026, 12, 15)), .. Crawl(new DateTime(2026, 12, 21))]);
        Assert.Equal(2, s.Closed.Count);
        Assert.Equal([8, 0], s.Closed.Select(v => v.CapKills));
        Assert.Equal([true, false], s.Closed.Select(v => AtCap(v, o)));
        Assert.Equal(0.16, VisitStats.From(s.Closed[1], s.Closed[1].EndTime, o).LevelsGained, 6);
    }

    [Fact]
    public void ALevel51LineReadsAsCap55EvenWhenTheAnswerSaysNotOwned()
    {
        var o = new TrackerOptions { Expansions = NotOwned };
        Assert.Equal((50, 55), (o.CapOn(Day), o.CapOn(Day, 51)));
        var (_, s) = Run(o, [.. Ding(Day.AddHours(9), 50), .. Ding(Day.AddHours(9.5), 51), .. Crawl(Day)]);
        var v = Assert.Single(s.Closed);
        Assert.Equal((51, 0), (v.LevelStart, v.CapKills));
    }

    [Fact]
    public async Task AChangedAnswerReadsTheLogsAgainOnce()
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-owned-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var log = Path.Combine(dir, "eqlog_Standin_oggok.txt");
            File.WriteAllLines(log, [.. Ding(Day.AddHours(9), 50), .. Crawl(Day)]);
            var logs = new CharacterLogs("Standin", "oggok", log, [log]);
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using (var first = new TrackerService(store, logs, new TrackerOptions(), new FixedClock(Day.AddDays(1)))) await first.ImportHistoryAsync();

            using (var assumed = new TrackerService(store, logs, new TrackerOptions(), new FixedClock(Day.AddDays(1))))
                Assert.False(assumed.NeedsRebuild);   // the same answer: nothing to read again
            var notOwned = new TrackerOptions { Expansions = NotOwned };
            using (var changed = new TrackerService(store, logs, notOwned, new FixedClock(Day.AddDays(1))))
            {
                Assert.True(changed.NeedsRebuild);
                await changed.ImportHistoryAsync();
                Assert.False(changed.NeedsRebuild);
            }
            using (var again = new TrackerService(store, logs, notOwned, new FixedClock(Day.AddDays(1)))) Assert.False(again.NeedsRebuild);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }

    [Fact]
    public void AnOlderCheckpointReadsAsAssumed()
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-owned-old-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var log = Path.Combine(dir, "eqlog_Standin_oggok.txt");
            File.WriteAllLines(log, [L(Day.AddHours(12), "[50 PAL/MNK/SHM] Standin (Ogre) ZONE: Nagafen's Lair")]);
            var logs = new CharacterLogs("Standin", "oggok", log, [log]);
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            var old = new Checkpoint { State = new EngineState { Character = "Standin" } };   // this version, written before the answer was kept
            old.Offsets[log] = new FileInfo(log).Length;
            store.Commit(logs.Key, new PathfinderStore.Batch(), old);
            using (var assumed = new TrackerService(store, logs, new TrackerOptions(), new FixedClock(Day.AddDays(1)))) Assert.False(assumed.NeedsRebuild);
            using (var notOwned = new TrackerService(store, logs, new TrackerOptions { Expansions = NotOwned }, new FixedClock(Day.AddDays(1)))) Assert.True(notOwned.NeedsRebuild);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }

    [Fact]
    public void ProofOnOneCharacterMakesKunarkOwnedForAnotherThatNeverPassed50()
    {
        // The main dinged 51 on 12-09 and has since reincarnated; the alt is at 50 on 12-10. The PC's choice said "not yet".
        var t = Day.AddDays(-1);
        var (_, mainSink) = Run(new TrackerOptions(),
        [
            .. Ding(t.AddHours(9), 50), .. Ding(t.AddHours(11), 51),
            L(t.AddHours(12), "You have gained the ability \"Class Reincarnation: Paladin\" at a cost of 0 ability points."),
        ]);
        var (_, altSink) = Run(new TrackerOptions(), [.. Ding(t.AddHours(9), 50)]);
        var evidence = Ownership.EvidenceIn(mainSink.Levels, Expansions.All).Concat(Ownership.EvidenceIn(altSink.Levels, Expansions.All)).ToList();
        var proof = Assert.Single(evidence);   // the main's, kept through its reincarnation; the alt has none
        Assert.Equal(("Kunark", true, t.Date), (proof.Expansion, proof.Proof, proof.Day.Date));

        var answer = Ownership.Of(Expansions.All, evidence, [new ExpansionAnswer("Kunark", Owning.NotOwned)]);
        Assert.Equal(Owning.Owned, KunarkIn(answer).Owning);
        var o = new TrackerOptions { Expansions = Ownership.ListFor(Expansions.All, answer) };
        var (_, s) = Run(o, [.. Ding(t.AddHours(9), 50), .. Crawl(Day)]);
        Assert.False(AtCap(Assert.Single(s.Closed), o));   // the alt's 50 is leveling toward 51
    }

    [Fact]
    public async Task TwoCharactersInOneStoreProofIsFoundThroughTheAppsCall()
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-owned-two-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var t = Day.AddDays(-1);
            var mainLog = Path.Combine(dir, "eqlog_Main_oggok.txt");
            var altLog = Path.Combine(dir, "eqlog_Alt_oggok.txt");
            File.WriteAllLines(mainLog, [.. Ding(t.AddHours(9), 50), .. Ding(t.AddHours(11), 51)]);
            File.WriteAllLines(altLog, [.. Ding(t.AddHours(9), 50)]);
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            foreach (var (name, log) in new[] { ("Main", mainLog), ("Alt", altLog) })
                using (var svc = new TrackerService(store, new CharacterLogs(name, "oggok", log, [log]), new TrackerOptions(), new FixedClock(Day.AddDays(1)))) await svc.ImportHistoryAsync();

            // The call the App makes at start: the store's dings past the first cap, and the saved choice.
            var saved = new Dictionary<string, OwnedChoice> { ["Kunark"] = new(false) };
            var list = Ownership.ListNow(Expansions.All, store.DingsPast(Expansions.All[0].LevelCap), saved);
            Assert.Equal(("Kunark", t.Date, Owning.Owned), (list[1].Name, list[1].From, list[1].Owning));   // the main's 51, owned from its day, for the alt too
            // Without proof the choice stands.
            Assert.Equal(Owning.NotOwned, Ownership.ListNow(Expansions.All, [], saved)[1].Owning);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }

    [Fact]
    public void NotOwnedTheNextCapIsStillKunarkWithNoDay()
    {
        var assumed = CapFills.For("MNK/PAL/SHM", [], 0, 50, Expansions.All, new DateTime(2026, 12, 1));
        Assert.Equal(("Kunark", "2026-12-08", Owning.Assumed), (assumed!.Expansion, assumed.Day, assumed.Owning));
        var fill = CapFills.For("MNK/PAL/SHM", [], 0, 50, NotOwned, Day);
        Assert.NotNull(fill);
        Assert.Equal(("Kunark", (string?)null, Owning.NotOwned), (fill.Expansion, (string?)fill.Day, fill.Owning));
    }

    static Visit At50(DateTime start) => new()
    {
        Id = $"v{start:MMddHH}",
        Zone = "Befallen 4",
        BaseZone = "Befallen",
        Difficulty = 4,
        Start = start,
        ActiveSeconds = 1800,
        Closed = true,
        Completed = true,
        Trio = "PAL/MNK/SHM",
        TrioConfirmed = true,
        Race = "Froglok",
        LevelStart = 1,
        LevelEnd = 50,
    };

    static async Task<(string Mode, int Cap)> HomeOn(TrackerOptions o)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-owned-home-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var log = Path.Combine(dir, "eqlog_Standin_oggok.txt");
            var t = Day.AddHours(12);
            File.WriteAllLines(log,
            [
                L(t, "You have entered Nagafen's Lair."),
                L(t.AddSeconds(10), "[50 PAL/MNK/SHM] Standin (Ogre) ZONE: Nagafen's Lair"),
                .. Crawl(Day, 12).Skip(1),
            ]);
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            using var svc = new TrackerService(store, new CharacterLogs("Standin", "oggok", log, [log]), o, new FixedClock(t.AddMinutes(62)));
            await svc.ImportHistoryAsync();
            svc.Start();
            var mode = (await svc.Query(s => s.BuildSnapshot())).Mode;
            var reinc = JsonSerializer.SerializeToElement(await svc.Query(s => s.ReincarnationData()));
            return (mode, reinc.GetProperty("levelCap").GetInt32());
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }

}
