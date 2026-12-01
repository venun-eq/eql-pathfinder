using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Live;

// docs/specs/kunark-owned-choice.md: the Kunark choice's page data.
public sealed partial class TrackerService
{
    /// <summary>The answer in force and what a page needs (the store keeps characters as Name_server; the page shows the name) to draw the choice and the question; the proof names the character whose ding it was.</summary>
    private KunarkView? KunarkNow(int level)
    {
        KunarkProof? proof = null;
        if (_options.Expansions is [_, { Owning: Owning.Owned }, ..])   // only an owned answer can rest on proof: the store isn't read on every refresh
            lock (_storeLock)
                if (_store.FirstDingPast(Expansions.All[0].LevelCap) is { } p && p.Ding.Level is { } lv)
                    proof = new(p.Character.Split('_')[0], lv, p.Ding.Time.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        return KunarkQuestion.Of(Expansions.All, _options.Expansions, Now, level, proof, _options.AnswerReading);
    }

    /// <summary>
    /// The PC's cap list from every character's dings and kills and <paramref name="saved"/>, as <c>App.ReapplyOwnership</c> makes it
    /// (docs/specs/kunark-evidence-relevel.md). Read under the store lock, so a read during a re-read waits for at most one commit.
    /// </summary>
    public Task<IReadOnlyList<Expansion>> OwnershipNowAsync(IReadOnlyDictionary<string, OwnedChoice>? saved)
    {
        lock (_storeLock)
            return Task.FromResult(Ownership.ListNow(Expansions.All, _store.DingsPast(Expansions.All[0].LevelCap), saved, _store.KillEvidence(Expansions.All)));
    }

    /// <summary>
    /// The answer in force, written once: through <paramref name="service"/> when one runs (its store lock, so a re-read's commits never overlap),
    /// else from <paramref name="store"/> directly (start-up and renders: nothing else writes).
    /// </summary>
    public static IReadOnlyList<Expansion> OwnershipNow(TrackerService? service, PathfinderStore store, IReadOnlyDictionary<string, OwnedChoice>? saved) =>
        service is not null
            ? service.OwnershipNowAsync(saved).GetAwaiter().GetResult()   // completed at once
            : Ownership.ListNow(Expansions.All, store.DingsPast(Expansions.All[0].LevelCap), saved, store.KillEvidence(Expansions.All));
}
