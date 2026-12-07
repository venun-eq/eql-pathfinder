namespace EqlPathfinder.Engine.Analysis;

/// <summary>
/// The words under a route stop, worked out once from its <see cref="CrawlCount"/> so no page words a source (docs/specs/stops-read-in-runs.md).
/// The one input beyond the count is the stop's <c>byOthers</c> flag, and the stop's own <c>why</c> for a place with no runs.
/// </summary>
public static class StopWords
{
    private const string Off = " · the time may be off";

    /// <summary>The stop's second line, lower case ("counted from your 9 runs here at levels 9–15"); null when there is no stop.</summary>
    public static string? Source(CrawlCount? c, bool byOthers = false, string? why = null)
    {
        if (c is null) return null;
        string levels = Levels(c.FromLevel, c.ToLevel), d = c.Difficulty is { } dd ? $"D{dd} " : "";
        string line = c.Source switch
        {
            CrawlSource.Here => $"counted from your {c.Crawls} runs here at {levels}",
            CrawlSource.OtherDifficulty => $"a guess from your {c.Crawls} {d}runs here at {levels}",
            CrawlSource.OneRun => $"a guess from your one {(c.TimeMayBeOff ? d : "")}run here at {levels}",
            CrawlSource.Shared => $"a guess from players who share: {c.Crawls} runs at {levels}",
            CrawlSource.FarClear => $"a guess from one {d}run here at {levels}" + (byOthers ? ", by other classes" : ""),
            CrawlSource.PerLevel => string.IsNullOrEmpty(why) ? "no runs counted here yet" : $"no runs counted here yet · {why}",
            _ => throw new ArgumentOutOfRangeException(nameof(c)),
        };
        return c.Source != CrawlSource.PerLevel && c.TimeMayBeOff ? line + Off : line;
    }

    /// <summary>An open-world stop's second line: from its hunts when it has them, else its why.</summary>
    public static string? Hunt(int? count, int? from, int? to, string? why) =>
        count is { } n ? $"counted from your {n} hunts here at {Levels(from, to)}" : why;

    /// <summary>The count's (i): where the runs came from, the window, both counts and the time's range.</summary>
    public static string Long(CrawlCount c, string place, int from)
    {
        string d = c.Difficulty is { } dd ? $" D{dd}" : "";
        string crawls = c.Crawls == 1 ? "your one finished run" : $"your {c.Crawls} finished runs";
        string text = c.Source == CrawlSource.FarClear   // a far clear is not within the window: say where it was, not that it was near
            ? $"From {crawls} at {place}{d} at level {c.FromLevel}, the nearest you have there: the least XP one gave and the most, at your bar today."
            : $"From {crawls} at {place}{d}, started within {CrawlMatrix.Window} levels of {from}: the least XP one gave and the most, at your bar today.";
        if (c.Low is { } lo && c.High is { } hi)
            text += lo == hi ? $" {lo} {(lo == 1 ? "run" : "runs")} either way."
                : $" {lo} runs if each gives the most, {hi} if each gives the least.";
        if (c.MinutesLow is { } a && c.MinutesHigh is { } b) text += $" ≈ {a}–{b} min.";
        if (c.TimeMayBeOff) text += " A different difficulty changes a run's length more than its XP, so the time may be off.";
        return text;
    }

    /// <summary>A count read as the pages read it: "1 run", "4 to 5 runs", "≈ 4 runs" (<paramref name="guess"/>); null with no low count (a hunt, per-level numbers).</summary>
    public static string? Runs(CrawlCount? c, bool guess)
    {
        if (c is not { Low: { } lo }) return null;
        bool one = c.High is null || c.High == lo;
        return $"{(guess ? "≈ " : "")}{(one ? lo.ToString() : $"{lo} to {c.High}")} {(lo == 1 && one ? "run" : "runs")}";
    }

    /// <summary>A stop's time as the pages' <c>timeWords</c> read it, with its "≈": "≈ 25 min", "≈ 1.1 h".</summary>
    public static string Time(double hours)
    {
        int m = (int)Math.Round(Math.Abs(hours) * 60, MidpointRounding.AwayFromZero);
        return m < 1 ? "≈ under 1 min" : m < 60 ? $"≈ {m} min" : $"≈ {(m / 60.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} h";
    }

    private static string Levels(int? from, int? to) => from is null || to is null ? "no levels" : from == to ? $"level {from}" : $"levels {from}–{to}";
}
