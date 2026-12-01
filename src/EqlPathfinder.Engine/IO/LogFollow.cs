namespace EqlPathfinder.Engine.IO;

/// <summary>One stretch of a file to read: from <see cref="From"/> to its end. From 0 the reader skips lines at or before the last one it read.</summary>
public sealed record LogRead(string Path, long From);

/// <summary>What to read next from a character's live log, and whether the live log is a new file (then its first line's time is stored afresh).</summary>
public sealed record LivePlan(IReadOnlyList<LogRead> Reads, bool Replaced)
{
    public static readonly LivePlan Nothing = new([], false);
}

/// <summary>
/// Follows a character's live log across another app moving it aside (docs/specs/log-moved-aside.md): the crawl tracker and the
/// fight meter both ask here what to read next, and each runs the list through its own reader.
/// </summary>
public static class LogFollow
{
    /// <summary>
    /// <paramref name="offset"/> is where the live path was read to, <paramref name="liveStart"/> the time of that file's first line
    /// (null when an older app saved the offset), <paramref name="lastTime"/> the last line read. <paramref name="verify"/> checks
    /// the file's first line even when it is long enough (a start, not every step).
    /// </summary>
    public static LivePlan Next(CharacterLogs logs, long offset, DateTime? liveStart, DateTime? lastTime, bool verify)
    {
        var live = logs.LivePath;
        var dir = Path.GetDirectoryName(live);
        if (dir == null || !Directory.Exists(dir)) return LivePlan.Nothing;
        bool exists = File.Exists(live);
        long len = exists ? Length(live) : 0;
        if (exists && len >= offset)
        {
            bool same = !verify || offset == 0 && liveStart == null;
            if (!same)
            {
                var first = FirstTime(live);
                // An older app saved no first line: a log that starts after the last line read is a new one.
                same = liveStart != null ? first == liveStart : !(first > lastTime);
            }
            if (same) return len > offset ? new([new LogRead(live, offset)], offset == 0 && liveStart == null) : LivePlan.Nothing;
        }
        if (!exists && offset <= 0) return LivePlan.Nothing;
        var reads = new List<LogRead>();
        if (offset > 0 && liveStart != null && FindMoved(logs, liveStart.Value, offset) is { } moved) reads.Add(new LogRead(moved, offset));
        if (exists) reads.Add(new LogRead(live, 0));
        return new(reads, true);
    }

    /// <summary>This character's other file that begins where the live one did and is at least as long as what was read; the longest wins.</summary>
    private static string? FindMoved(CharacterLogs logs, DateTime start, long offset)
    {
        var dir = Path.GetDirectoryName(logs.LivePath)!;
        var mine = LogDiscovery.FindCharacters(dir, logs.Key).FirstOrDefault();
        return mine?.Files
            .Where(f => !f.Equals(logs.LivePath, StringComparison.OrdinalIgnoreCase) && Length(f) >= offset && FirstTime(f) == start)
            .OrderByDescending(Length).FirstOrDefault();
    }

    private static long Length(string f) { try { return new FileInfo(f).Length; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return 0; } }
    private static DateTime? FirstTime(string f) { try { return LogReader.FirstTime(f); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; } }
}
