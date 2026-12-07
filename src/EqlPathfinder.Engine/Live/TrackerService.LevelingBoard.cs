using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Live;

// docs/specs/plan-leveling-board.md: Plan → Leveling's board as the page data's reinc.levelingBoard.
public sealed partial class TrackerService
{
    private (string Key, object? Page) _boardCache = ("", null);

    /// <summary>The board as last built for the page: the input and what the page was told beside it, so ▲ ▼, Pick and Change… answer for the board the player is looking at (never a second solve of the plan).</summary>
    private sealed record BoardSent(BoardInput Input, DateOnly? KunarkDay, double? PerDay, int Then, bool Made, IReadOnlyList<string> Rows, Func<string, string> Game);

    private BoardSent? _boardSent;

    /// <summary>
    /// The board in one answer (<see cref="LevelingBoard.Of"/>), the beta only: each trio's hours per level from the relevels' curves (a trio's own, yours, players who share),
    /// the trio on now's hours Home's own (<paramref name="where"/>), the date from your hours a day. Kept while the play, the hour and Home's hours and the player's edits stay the same.
    /// </summary>
    private object? LevelingBoardFor(NowAnswer where, IReadOnlyList<Journey> journeys, IReadOnlyList<MemberState> members, CapFill? capFill, int thenNumber, bool made, BoardEdits? edits)
    {
        var s = _engine.State;
        var key = $"{PlayKey()}|{Now:yyyyMMddHH}|{where.Hours:0.###}|{CapNow}|{capFill?.Full}|{thenNumber}|{SharedFrom?.Invoke()}|{edits?.Key}|{s.Race}";
        if (_boardCache.Key == key && _boardSent != null) return _boardCache.Page;
        int cap = CapNow, max = _options.MaxCap;
        var sharedPlaces = CommunityForYou()?.For("instances", "either", _options.FragmentValue)?.Ask.Places;
        double?[]? shared = null;
        if (sharedPlaces != null)
        {
            shared = new double?[max + 1];
            foreach (var st in new RouteModel(RouteModel.Cells([], sharedPlaces)).Solve(RouteChoice.Fastest, 0, 1, max).Steps) if (st.Level <= max) shared[st.Level] = st.Hours;
        }
        var kunark = CapFills.NextCap(_options.Expansions, Now, cap);
        var kunarkDay = kunark is { Owning: not Owning.NotOwned } k ? DateOnly.FromDateTime(k.From) : (DateOnly?)null;
        var perDay = CapDeadlines.Rate(journeys, s.FirstTime, Now)?.PerDay;
        var pace = BoardPace.Of(journeys, shared, max);
        PaceSource? toGoSource = where.Route is { Stops.Count: > 0 } && where.Hours != null ? PaceSource.Home : null;   // the trio on now's hours are Home's route
        var full = capFill?.Full == true && s.Trio != null ? s.Trio.Split('/').ToHashSet() : null;
        var input = new BoardInput(cap, members, s.Trio, pace.At, DateOnly.FromDateTime(Now), perDay is > 0 ? perDay : null, kunarkDay, full,
            (trio, level) => _options.XpAt(s.Roster, trio.Split('/'), level), where.Hours, _options.BaseCap, toGoSource, edits, true, s.Race);
        var b = LevelingBoard.Of(input);
        var game = GameTrio(journeys);
        var page = BoardPage.Of(b, kunarkDay, perDay, thenNumber, made, game);
        _boardCache = (key, page);
        _boardSent = new BoardSent(input, kunarkDay, perDay is > 0 ? perDay : null, thenNumber, made, b.Rows.Select(r => r.Trio).ToList(), game);
        return page;
    }

    /// <summary>Each trio as the game wrote it, for the page (<see cref="BoardPage.GameOrder"/>).</summary>
    private Func<string, string> GameTrio(IReadOnlyList<Journey> journeys)
    {
        var now = _engine.State.Trio;
        var seen = journeys.Select(j => j.Trio).ToList();
        return key => BoardPage.GameOrder(key, now, seen);
    }

    /// <summary>
    /// ▲ (<paramref name="up"/>) or ▼ on row <paramref name="number"/> of the board as last sent: the edits to keep (null: Pathfinder's order is all that's left),
    /// or <c>(false, null)</c> when no board was sent yet, or when row <paramref name="number"/> is no longer <paramref name="trio"/> (a ding sent the board again while the click was on its way).
    /// The window stores them (<see cref="PlannerSwitch.StoreLevelingEdits"/>) and sends the page data again.
    /// </summary>
    public (bool Ok, BoardEdits? Edits) LevelingMove(int number, bool up, string? trio = null) =>
        _boardSent is { } b && RowIs(b, number, trio) ? (true, LevelingBoard.Move(b.Input, number, up)) : (false, null);

    /// <summary>Whether row <paramref name="number"/> of the board as last sent is <paramref name="trio"/> (null: the caller doesn't say, any row).</summary>
    private static bool RowIs(BoardSent b, int number, string? trio) => trio == null || (number >= 1 && number <= b.Rows.Count && b.Rows[number - 1] == trio);

    /// <summary>The trio (its key) Change… opens on for row <paramref name="number"/>: the cheaper one, or null when none is.</summary>
    public string? LevelingPick(int number) => _boardSent is { } b ? LevelingBoard.Pick(b.Input, number) : null;

    /// <summary>Change… on row <paramref name="number"/> with <paramref name="picked"/>: the engine's preview, null when no board was sent yet or the row is no longer <paramref name="trio"/>. Save keeps its <see cref="ChangePreview.Edits"/>.</summary>
    public ChangePreview? LevelingChange(int number, IReadOnlyList<string> picked, string? trio = null) =>
        _boardSent is { } b && RowIs(b, number, trio) ? LevelingBoard.Change(b.Input, number, picked) : null;

    /// <summary>The preview as the page reads it (the <c>levelingPreview</c> answer): <see cref="BoardPage.Preview"/> over the board as last sent.</summary>
    public object? LevelingPreviewFor(int number, IReadOnlyList<string> picked) =>
        _boardSent is { } b ? BoardPage.Preview(LevelingBoard.Change(b.Input, number, picked), number, picked, b.KunarkDay, b.PerDay, b.Then, b.Made, b.Game) : null;
}
