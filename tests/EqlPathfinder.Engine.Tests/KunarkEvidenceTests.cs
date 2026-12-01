using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>kunark-owned-detect: what a character's stored play says about Kunark (docs/specs/kunark-owned-detect.md).</summary>
public class KunarkEvidenceTests
{
    static readonly Expansion Kunark = Expansions.All[1];
    static readonly DateTime D8 = new(2026, 12, 8), D9 = new(2026, 12, 9), D10 = new(2026, 12, 10), D20 = new(2026, 12, 20);

    static KillRecord Kill(DateTime t, int level, bool xp) =>
        new(t, null, "Oggok", null, level, "a ghoul", xp ? 1.5 : 0, false, null);

    static IEnumerable<KillRecord> Kills(DateTime day, int level, int n, bool xp) =>
        Enumerable.Range(0, n).Select(i => Kill(day.AddHours(10).AddMinutes(i), level, xp));

    static OwnershipEvidence? Read(IEnumerable<KillRecord> kills, params LevelRecord[] levels) =>
        OwnershipEvidence.Of(OwnershipFacts.From(kills, levels), Kunark, 50);

    // Play on 12-01 with XP lines at 49: the character's lines are on.
    static IEnumerable<KillRecord> Before => Kills(new DateTime(2026, 12, 1), 49, 5, true);

    [Fact]
    public void ALevel51LineProvesKunarkFromThatDay()
    {
        var e = Read(Before, new LevelRecord(D9.AddHours(11), "ding", 51, null));
        Assert.Equal(new OwnershipEvidence("Kunark", true, D9), e);
    }

    [Fact]
    public void TwelveSilentKillsAt50SayNotOwnedFromLaunchAndXpAgainIsNoProof()
    {
        var silent = Before.Concat(Kills(D10, 50, 12, false));
        Assert.Equal(new OwnershipEvidence("Kunark", false, D8), Read(silent));
        // A relevel or a swap earns XP lines at 50 again: only a level past 50 or a Kunark zone proves.
        Assert.Equal(new OwnershipEvidence("Kunark", false, D8), Read(silent.Concat(Kills(D20, 50, 3, true))));
        Assert.Equal(new OwnershipEvidence("Kunark", true, D20, AfterSilence: true), Read(silent.Concat(Kills(D20, 50, 3, true)), new LevelRecord(D20.AddHours(1), "ding", 51, null)));
    }

    [Fact]
    public void ADingProvesFromItsDayAndAnotherCharactersSilentRunDoesNotMoveIt()
    {
        var kunark = Ownership.ListNow(Expansions.All, [], null, [Read(Before.Concat(Kills(D10, 50, 12, false)), new LevelRecord(D20.AddHours(1), "ding", 51, null))!])[1];
        Assert.Equal((Owning.Owned, D20), (kunark.Owning, kunark.From));
        // A buyer's first ding past 50, with no silent run, keeps the launch: their play since it was Kunark's.
        var ding = Read(Before, new LevelRecord(D9.AddHours(11), "ding", 51, null))!;
        Assert.Equal(D8, Ownership.ListNow(Expansions.All, [], null, [ding])[1].From);
        // A silent run on one character and a ding on another: owned from the ding's day.
        Assert.Equal(D20, Ownership.ListNow(Expansions.All, [new LevelRecord(D20.AddHours(1), "ding", 51, null)], null, [new OwnershipEvidence("Kunark", false, D8)])[1].From);
    }

    [Fact]
    public void ThreeSilentKillsAmongXpKillsSayNothing()
    {
        var mixed = Before.Concat(Kills(D10, 50, 3, false)).Concat(Kills(D10.AddHours(2), 50, 4, true)).Concat(Kills(D10.AddHours(4), 50, 3, false));
        Assert.Null(Read(mixed));
    }

    [Fact]
    public void SilentKillsBeforeLaunchSayNothing()
    {
        Assert.Null(Read(Before.Concat(Kills(D8.AddDays(-2), 50, 15, false))));
    }

    [Fact]
    public void WithNoXpLineEverSeenASilentRunSaysNothing()
    {
        Assert.Null(Read(Kills(D10, 50, 15, false)));
    }

    [Fact]
    public void AKillInTheExpansionsZonesProvesIt()
    {
        var e = Kunark with { Zones = ["Chardok"] };
        var kill = new KillRecord(D9.AddHours(3), null, "Chardok", null, 48, "a drolvarg", 1, false, null);
        Assert.Equal(new OwnershipEvidence("Kunark", true, D9), OwnershipEvidence.Of(OwnershipFacts.From([kill], []), e, 50));
        Assert.Null(OwnershipEvidence.Of(OwnershipFacts.From([kill], []), Kunark, 50));
    }
    static string L(DateTime t, string body) => $"[{t.ToString("ddd MMM dd HH:mm:ss yyyy", System.Globalization.CultureInfo.InvariantCulture)}] {body}";

    [Fact]
    public async Task ALogWithASilentRunAt50MakesTheListNotOwnedAndALaterDingBeatsIt()
    {
        var dir = Path.Combine(Path.GetTempPath(), "evid-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var t = new DateTime(2026, 12, 1, 10, 0, 0);
            var lines = new List<string> { L(t, "You have gained a level! Welcome to level 49!") };
            for (int i = 1; i <= 5; i++) { lines.Add(L(t.AddMinutes(i), "You gain experience! (2.000%)")); lines.Add(L(t.AddMinutes(i), "You have slain a ghoul!")); }
            lines.Add(L(D10.AddHours(9), "You have gained a level! Welcome to level 50!"));
            for (int i = 1; i <= 12; i++) lines.Add(L(D10.AddHours(10).AddMinutes(i), "You have slain a ghoul!"));
            var log = Path.Combine(dir, "eqlog_Main_oggok.txt");
            File.WriteAllLines(log, lines);
            using var store = new EqlPathfinder.Engine.Storage.PathfinderStore(Path.Combine(dir, "t.db"));
            using (var svc = new EqlPathfinder.Engine.Live.TrackerService(store, new EqlPathfinder.Engine.IO.CharacterLogs("Main", "oggok", log, [log]), new TrackerOptions())) await svc.ImportHistoryAsync();
            var found = store.KillEvidence(Expansions.All);
            Assert.Equal(new OwnershipEvidence("Kunark", false, D8), Assert.Single(found));
            Assert.Equal(Owning.NotOwned, Ownership.ListNow(Expansions.All, [], null, found)[1].Owning);
            var ding = new LevelRecord(D20, "ding", 51, null);
            Assert.Equal(Owning.Owned, Ownership.ListNow(Expansions.All, [ding], null, found)[1].Owning);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }
}
