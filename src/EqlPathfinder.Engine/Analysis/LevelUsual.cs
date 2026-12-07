namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// Your usual at one level (docs/specs/typical-like-for-like.md): the middle of the last <see cref="LevelRaces.Window"/> relevels since the patch that played the level the same way
/// (<see cref="Kind"/>: "D0–D2", "D3", "D4", "open world" or "instance"; <see cref="Grouped"/> or solo), re-figured to the raced relevel's XP, in <see cref="Minutes"/>; null when
/// <see cref="Count"/> is under <see cref="LevelRaces.MinRelevels"/>. <see cref="Borrowed"/> is "D4" when D3 took D4's relevels (<see cref="LevelRaces.D3BorrowsD4"/>).
/// </summary>
public sealed record UsualLevel(int Level, string Kind, bool Grouped, int Count, double? Minutes, string? Borrowed);

/// <summary>Levels <see cref="From"/> to <see cref="To"/> (level steps, To not played) with no usual, and <see cref="Why"/> in words after "No usual at 12–25: ".</summary>
public sealed record UsualBreak(int From, int To, string Why);

/// <summary>A range of whole levels, From up to To.</summary>
public sealed record LevelSpan(int From, int To);

/// <summary>
/// The verdict against your usual over the levels played that have one: <see cref="Way"/> ("ahead", "behind" or "even", <see cref="Tracking.Rates.Way"/>) by <see cref="AheadMinutes"/>
/// (negative: behind), up to <see cref="AtLevel"/> (the level after the last counted one), with the played ranges it left out, and the hours of the levels it counted (<see cref="Hours"/> yours, <see cref="UsualHours"/> the usual's).
/// </summary>
public sealed record UsualVerdict(string Way, double AheadMinutes, int AtLevel, IReadOnlyList<LevelSpan> NotCounted, double Hours = 0, double UsualHours = 0);

/// <summary>Why nothing has a usual: Kind "new" (no earlier relevel), "prepatch" (only relevels from before the patch) or "few" (<see cref="Have"/> since the patch, under 3), or "kind" (enough relevels, none the same way).</summary>
public sealed record UsualMissing(string Kind, int Have);

/// <summary>A stretch at one exact difficulty where kills a minute ran <see cref="Percent"/> off your usual there (positive: faster).</summary>
public sealed record KillStretch(int From, int To, int Difficulty, double Percent);

/// <summary>A D3 or D4 stretch's hours beside your fast (D0–D2) relevels' over the same levels (null when under 3 played them), and for D3 your D4 ones' (null likewise); a D3 stretch has a fact with only its D4 hours when no fast ones can be set beside it.</summary>
public sealed record DifficultyFact(int From, int To, int Difficulty, double Hours, double? FastHours, double? D4Hours);

/// <summary>A piece of the usual's line: whole levels From up to To, faint when they lie past where the relevel is.</summary>
public sealed record UsualPiece(int From, int To, bool Faint);

/// <summary>The words that label where a kind's stretch of the usual starts (<see cref="Level"/> at <see cref="Hours"/> on the line).</summary>
public sealed record UsualKindMark(int Level, double Hours, string Text);

/// <summary>The reason line's numbers: the two biggest kill-speed stretches (by level) and a fact for each D3 or D4 stretch that took 10% more than the fast relevels.</summary>
public sealed record LevelReasons(IReadOnlyList<KillStretch> KillSpeed, IReadOnlyList<DifficultyFact> Difficulty);
