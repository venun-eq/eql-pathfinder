namespace EqlPathfinder.Engine.IO;

/// <summary>
/// Which stretches of time the log files on disk no longer cover (history-kept). Each file gives a span, its first line's time to its
/// last; spans are merged; a gap is before the first, between two, or after the last. A stored row inside a gap came from a line
/// that is gone, so a re-read would lose it.
/// </summary>
public static class LogCoverage
{
    /// <summary>The gaps as (after, before), both exclusive, null for unbounded. No readable file is one gap with both null.</summary>
    public static List<(DateTime? After, DateTime? Before)> Gaps(IEnumerable<string> files)
    {
        var spans = new List<(DateTime From, DateTime To)>();
        foreach (var f in files)
        {
            try
            {
                if (!File.Exists(f)) continue;
                if (LogReader.FirstTime(f) is { } a && LogReader.LastTime(f) is { } b) spans.Add((a, b < a ? a : b));
            }
            catch (IOException) { }
        }
        var gaps = new List<(DateTime?, DateTime?)>();
        if (spans.Count == 0) { gaps.Add((null, null)); return gaps; }
        spans.Sort((x, y) => x.From.CompareTo(y.From));
        gaps.Add((null, spans[0].From));
        var end = spans[0].To;
        foreach (var (from, to) in spans.Skip(1))
        {
            if (from > end) gaps.Add((end, from));
            if (to > end) end = to;
        }
        gaps.Add((end, null));
        return gaps;
    }

    /// <summary>True when no gap holds a stored row (<paramref name="anyRows"/> takes a gap's two ends).</summary>
    public static bool Holds(IEnumerable<string> files, Func<DateTime?, DateTime?, bool> anyRows) =>
        !Gaps(files).Any(g => anyRows(g.After, g.Before));
}
