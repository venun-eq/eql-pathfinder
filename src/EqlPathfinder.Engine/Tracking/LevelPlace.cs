namespace EqlPathfinder.Engine.Tracking;

/// <summary>
/// Where the player stands inside the level they are in, the one answer (docs/specs/chest-xp-in-the-level.md): the level and its fraction
/// (<c>49.52</c>), with an open Reward Chest's estimated XP counted, held short of the next level. Every reader takes it from <see cref="Tracker.PlaceInLevel"/>.
/// </summary>
/// <param name="Level">The level and the part of it filled: 49.52 is 52% into level 49. Never reaches the next whole level.</param>
/// <param name="Estimated">An open chest's estimate is in it (the next ding gives the chest its real size).</param>
/// <param name="ChestPercent">The percent of the level's bar the chest's estimate adds (what the place counts of it, after the hold); 0 with none.</param>
public sealed record LevelPlace(double Level, bool Estimated, int ChestPercent)
{
    /// <summary>Nothing in it rests on a trio only guessed (<see cref="Tracker.TrioState"/>).</summary>
    public bool Sure { get; init; }

    /// <summary>At the cap and the bar is full.</summary>
    public bool Full { get; init; }

    /// <summary>What the log saw, not the whole bar: the ding was before it (<see cref="ClassXp.Floor"/>); pages say "at least".</summary>
    public bool Floor { get; init; }

    /// <summary>A chest's estimate is in the place (at the cap too, where the bar carries no mark of its own but pages say "≈" until a ding or a full bar sizes it).</summary>
    public bool ChestHeld { get; init; }

    /// <summary>The class whose place it is, and when its bar began (null for a floor): the strip's window.</summary>
    public string? Setter { get; init; }
    public DateTime? From { get; init; }

    /// <summary>The whole level.</summary>
    public int Whole => (int)Math.Floor(Level);

    /// <summary>Percent of the level's bar filled, 0-100.</summary>
    public double Percent => (Level - Whole) * 100;
}
