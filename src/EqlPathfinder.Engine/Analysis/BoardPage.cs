using EqlPathfinder.Engine.Model;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>The board in the shape the page reads (<c>reinc.levelingBoard</c>); the service and the preview shots build it the same way.</summary>
public static class BoardPage
{
    private static string Src(PaceSource p) => p switch { PaceSource.Trio => "trio", PaceSource.You => "you", PaceSource.Home => "home", _ => "shared" };

    private static string? Day(DateOnly? d) => d?.ToString("yyyy-MM-dd");

    /// <summary>
    /// A trio's key as the game wrote it: the one on now (the log's /who), else the latest relevel's of that trio, else the key as it is (a trio the log never saw keeps the plan's order).
    /// </summary>
    public static string GameOrder(string key, string? nowTrio, IEnumerable<string> journeyTrios)
    {
        bool Same(string? t) => t != null && ClassNames.TrioKey(t) == ClassNames.TrioKey(key);
        if (Same(nowTrio)) return nowTrio!;
        return journeyTrios.Reverse().FirstOrDefault(Same) ?? key;
    }

    private static object Row(BoardRow x, Func<string, string>? game = null) => new
    {
        x.Number,
        x.Trio,
        game = game?.Invoke(x.Trio) ?? x.Trio,
        stretches = x.Stretches.Select(t => new { t.Who, t.From, t.To }).ToList(),
        x.Helpers,
        x.From,
        x.To,
        x.Hours,
        sources = x.Sources.Select(Src).ToList(),
        date = Day(x.Date),
        x.Now,
        x.MoveUp,
        x.MoveDown,
    };

    /// <summary>
    /// Change…'s preview as the page reads it: the board after (as <see cref="Of"/>), the row, who moves here from which row, the trios that leave, and the order's hours
    /// before and after. <c>row</c> is null when the pick isn't a trio the log has seen (nothing to save). <c>picked</c> and <c>number</c> come back so the page can drop an old answer.
    /// </summary>
    public static object Preview(ChangePreview p, int number, IReadOnlyList<string> picked, DateOnly? kunarkDay, double? perDay, int thenNumber, bool made, Func<string, string>? game = null) => new
    {
        number,
        picked,
        board = Of(p.Board, kunarkDay, perDay, thenNumber, made, game),
        row = p.Row == null ? null : Row(p.Row, game),
        moves = p.Moves.Select(m => new { member = m.Member, from = m.FromNumber }).ToList(),
        gone = p.Gone,
        leaves = p.RowLeaves,
        p.HoursBefore,
        p.HoursAfter,
        saves = p.Row != null,
    };

    public static object Of(BoardData b, DateOnly? kunarkDay, double? perDay, int thenNumber, bool made, Func<string, string>? game = null) => new
    {
        cap = b.Cap,
        kunarkDay = Day(kunarkDay),
        columns = b.Columns.Select(c => new { c.Label, c.From, c.To, c.AtCap, c.Slim, tiles = c.Tiles.Select(t => new { t.Code, t.IsRace, t.Level, t.AtCap, t.FullBar, t.Trio, game = t.Trio == null ? null : game?.Invoke(t.Trio) ?? t.Trio, t.Number, t.Now, t.NoTrio, t.Name }).ToList() }).ToList(),
        rows = b.Rows.Select(x => Row(x, game)).ToList(),
        b.NowNumber,
        note = b.Note.ToString(),
        b.ClassesBelow,
        b.ClassesAtCap,
        b.RaceBelow,
        b.ClassLevels,
        b.RaceLevels,
        b.Hours,
        b.ExtraHours,
        b.PathfindersOrder,
        left = b.Left.Select(x => new { member = x.Member, earnedOn = x.EarnedOn, left = x.Left }).ToList(),
        b.MovedByRace,
        b.PathfindersFirst,
        b.MovedHours,
        raceName = b.Columns.SelectMany(c => c.Tiles).FirstOrDefault(t => t.IsRace)?.Name,
        sources = b.Sources.Select(Src).ToList(),
        backAt = Day(b.BackAt),
        b.BeforeKunark,
        hoursPerDay = perDay is > 0 ? Math.Round(perDay.Value, 1) : (double?)null,
        then = thenNumber,
        made,
    };
}
