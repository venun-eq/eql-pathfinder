using System.Globalization;
using System.Text.Json;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>kunark-owned-choice: the choice in Settings and the one question on Home (docs/specs/kunark-owned-choice.md), on the engine's side.</summary>
public class KunarkChoiceTests
{
    static readonly DateTime Launch = new(2026, 12, 8, 12, 0, 0);

    static IReadOnlyList<Expansion> ListFor(string word, IEnumerable<LevelRecord>? dings = null) =>
        Ownership.ListNow(Expansions.All, dings ?? [], Ownership.Choose(null, "Kunark", word));

    static KunarkView View(IReadOnlyList<Expansion> list, DateTime now, int level, bool rereading = false) =>
        KunarkQuestion.Of(Expansions.All, list, now, level, null, rereading)!;

    [Theory]
    [InlineData("unsure", "assumed")]
    [InlineData("owned", "owned")]
    [InlineData("notOwned", "notOwned")]
    public void TheChoiceSavedIsTheAnswerEveryPageReads(string word, string answer)
    {
        var saved = Ownership.Choose(null, "Kunark", word);
        Assert.Equal(word, Ownership.Word(saved, "Kunark"));
        Assert.Equal(answer, View(ListFor(word), Launch.AddDays(2), 50).Answer);
        Assert.Equal(word == "unsure" ? 0 : 1, saved!.Count);   // "Not sure" is no entry: the log decides
    }

    [Fact]
    public void ANewChoiceReplacesTheOldAndAnUnknownWordChangesNothing()
    {
        var owned = Ownership.Choose(null, "Kunark", "owned")!;
        Assert.Equal("notOwned", Ownership.Word(Ownership.Choose(owned, "Kunark", "notOwned"), "Kunark"));
        Assert.Equal("unsure", Ownership.Word(Ownership.Choose(owned, "Kunark", "unsure"), "Kunark"));
        Assert.Null(Ownership.Choose(owned, "Kunark", "maybe"));
        Assert.Equal("owned", Ownership.Word(owned, "Kunark"));   // the saved copy is never edited
    }

    [Fact]
    public void ProofInAnyLogBeatsTheChoiceAndSaysWho()
    {
        var dings = new[] { new LevelRecord(new DateTime(2026, 12, 9, 20, 0, 0), "ding", 51, null) };
        var list = ListFor("notOwned", dings);
        var proof = new KunarkProof("Venun", 51, "2026-12-09");
        var v = KunarkQuestion.Of(Expansions.All, list, Launch.AddDays(3), 50, proof, false)!;
        Assert.Equal("owned", v.Answer);
        Assert.Equal(proof, v.Proof);
        Assert.False(v.Ask);
    }

    [Theory]
    [InlineData(2026, 12, 8, 50, "unsure", true)]    // the launch day, at 50, assumed
    [InlineData(2026, 12, 20, 50, "unsure", true)]
    [InlineData(2026, 12, 7, 50, "unsure", false)]   // before 12-08
    [InlineData(2026, 12, 10, 49, "unsure", false)]  // not at 50 yet: asked when they reach it
    [InlineData(2026, 12, 10, 30, "unsure", false)]
    [InlineData(2026, 12, 10, 50, "owned", false)]   // after an answer
    [InlineData(2026, 12, 10, 50, "notOwned", false)]
    public void TheQuestionIsAskedFromTheLaunchAtFiftyWhileTheAnswerIsAssumed(int y, int m, int d, int level, string word, bool ask) =>
        Assert.Equal(ask, View(ListFor(word), new DateTime(y, m, d, 12, 0, 0), level).Ask);

    [Fact]
    public void TheQuestionIsNotAskedAfterProofOrAtALevelPastFifty()
    {
        var dings = new[] { new LevelRecord(new DateTime(2026, 12, 9, 20, 0, 0), "ding", 51, null) };
        Assert.False(View(ListFor("unsure", dings), Launch.AddDays(3), 50).Ask);   // proof on another character: the log answered
        Assert.False(View(ListFor("unsure"), Launch.AddDays(3), 51).Ask);
    }

    [Fact]
    public void TheViewNamesTheExpansionItsDayAndBothCapsFromTheList()
    {
        var v = View(ListFor("unsure"), Launch, 50, rereading: true);
        Assert.Equal(("Kunark", "2026-12-08", 50, 55, true), (v.Name, v.Opens, v.OldCap, v.NewCap, v.Rereading));
        Assert.True(v.Started);
        Assert.False(View(ListFor("unsure"), Launch.AddDays(-3), 50).Started);
        Assert.Null(KunarkQuestion.Of([Expansions.All[0]], [Expansions.All[0]], Launch, 50, null, false));
    }

    // The page data and the store: the proof names the character whose ding it was.
    static string L(DateTime t, string body) => $"[{t.ToString("ddd MMM dd HH:mm:ss yyyy", CultureInfo.InvariantCulture)}] {body}";

    static async Task<JsonElement> KunarkSent(IEnumerable<string> lines, string word, bool rereading, bool retake = true)
    {
        var dir = Path.Combine(Path.GetTempPath(), "pf-kchoice-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var log = Path.Combine(dir, "eqlog_Venun_oggok.txt");
            File.WriteAllLines(log, lines);
            using var store = new PathfinderStore(Path.Combine(dir, "t.db"));
            var options = new TrackerOptions { Expansions = ListFor(word), AnswerReading = rereading };
            using var svc = new TrackerService(store, new CharacterLogs("Venun", "oggok", log, [log]), options, new FixedClock(Launch.AddDays(2)));
            await svc.ImportHistoryAsync();
            if (retake) options.Expansions = ListFor(word, store.DingsPast(Expansions.All[0].LevelCap));   // as the app takes the list again when a read ends
            svc.Start();
            var reinc = JsonSerializer.SerializeToElement(await svc.Query(s => s.ReincarnationData(new CampaignPlan())), EqlPathfinder.Engine.Pages.PageJson.Options);
            return reinc.GetProperty("kunark").Clone();
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    [Fact]
    public async Task HomesDataCarriesTheQuestionAndTheProofsCharacter()
    {
        var at50 = new[] { L(Launch.AddHours(1), "[50 PAL/MNK/SHM] Venun (Ogre) ZONE: Nagafen's Lair") };
        var asked = await KunarkSent(at50, "unsure", rereading: false);
        Assert.True(asked.GetProperty("ask").GetBoolean());
        Assert.Equal("assumed", asked.GetProperty("answer").GetString());
        Assert.Equal(JsonValueKind.Null, asked.GetProperty("proof").ValueKind);

        string[] past = [.. at50, L(Launch.AddDays(1).AddHours(8), "You have gained a level! Welcome to level 51!")];
        var proven = await KunarkSent(past, "unsure", rereading: true);
        Assert.False(proven.GetProperty("ask").GetBoolean());
        Assert.True(proven.GetProperty("rereading").GetBoolean());
        var proof = proven.GetProperty("proof");
        Assert.Equal(("Venun", 51, "2026-12-09"), (proof.GetProperty("character").GetString(), proof.GetProperty("level").GetInt32(), proof.GetProperty("day").GetString()));
    }

    [Fact]
    public async Task TheStoreIsReadForProofOnlyWhenTheAnswerIsOwned()
    {
        // The list was made before the 51 was stored (it is taken again when a read ends): the page keeps the list's answer and has no proof to show.
        string[] past = [L(Launch.AddHours(1), "[50 PAL/MNK/SHM] Venun (Ogre) ZONE: Nagafen's Lair"), L(Launch.AddDays(1).AddHours(8), "You have gained a level! Welcome to level 51!")];
        var k = await KunarkSent(past, "notOwned", rereading: false, retake: false);
        Assert.Equal("notOwned", k.GetProperty("answer").GetString());
        Assert.Equal(JsonValueKind.Null, k.GetProperty("proof").ValueKind);
    }
}
