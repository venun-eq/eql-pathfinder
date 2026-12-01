using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>A level past the old cap seen on one character: who, which level and the day (<c>yyyy-MM-dd</c>). Names stay on this PC.</summary>
public sealed record KunarkProof(string Character, int Level, string Day);

/// <summary>
/// What Settings and Home need to draw the Kunark choice (docs/specs/kunark-owned-choice.md): the expansion as the list names it, the answer
/// in force ("assumed", "owned", "notOwned"), the proof when a log has one, whether Home asks, and whether a read for the answer is running.
/// </summary>
public sealed record KunarkView(string Name, string Opens, int OldCap, int NewCap, bool Started, string Answer, KunarkProof? Proof, bool Ask, bool Rereading);

public static class KunarkQuestion
{
    /// <summary>
    /// The view for the expansion after the first. <paramref name="list"/> is the player's list (<see cref="Ownership.ListFor"/>). Home asks from the
    /// expansion's day, at the first cap's level, while the answer is still assumed and no log has proof.
    /// </summary>
    public static KunarkView? Of(IReadOnlyList<Expansion> shipped, IReadOnlyList<Expansion> list, DateTime now, int level, KunarkProof? proof, bool rereading)
    {
        if (shipped.Count < 2 || list.Count < 2) return null;
        var launch = shipped[1];
        var owning = list[1].Owning;
        bool started = now >= launch.From;
        var answer = proof != null ? "owned" : owning switch { Owning.Owned => "owned", Owning.NotOwned => "notOwned", _ => "assumed" };
        bool ask = started && level == shipped[0].LevelCap && answer == "assumed";
        return new(launch.Name, launch.From.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), shipped[0].LevelCap, launch.LevelCap, started, answer, proof, ask, rereading);
    }
}
