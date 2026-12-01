using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;

namespace EqlPathfinder.Engine.Live;

// Setup's read and what the Ready step is told about it (docs/specs/welcome-stuck-on-ready.md).

/// <summary>Why setup's read stopped: only the last three are something the player can change before trying again.</summary>
public enum SetupCause { Unknown, LogInUse, DatabaseInUse, DiskFull }

/// <summary>
/// How setup's read ended, for the Ready step. <paramref name="Read"/>: the history was read and saved.
/// <paramref name="SummaryFailed"/>: it was, but the summary after it threw. <paramref name="Percent"/>: how far it got.
/// <paramref name="Error"/>: the error's own message (shown on this PC only). <paramref name="Fault"/>: the exception, for error.log; never sent to the page.
/// </summary>
public sealed record SetupOutcome(bool Read, bool SummaryFailed, SetupCause Cause, int Percent, string? Error, object? Summary,
    [property: JsonIgnore] Exception? Fault = null)
{
    /// <summary>Try again is offered only where the player can change the outcome first.</summary>
    public bool CanRetry => !Read && Cause != SetupCause.Unknown;
}

public static class SetupRead
{
    /// <summary>
    /// The cause by the error's codes, never its words (Windows words errors in the player's language): HResult 0x80070020/21
    /// the file is in use, 0x80070070/27 the disk is full; SQLite's primary code 5/6 busy or locked, 13 full.
    /// The first match, looking inside an AggregateException and inner exceptions.
    /// </summary>
    public static SetupCause Classify(Exception ex)
    {
        var cause = ex switch
        {
            SqliteException { SqliteErrorCode: 5 or 6 } => SetupCause.DatabaseInUse,
            SqliteException { SqliteErrorCode: 13 } => SetupCause.DiskFull,
            _ => (uint)ex.HResult switch
            {
                0x80070020 or 0x80070021 => SetupCause.LogInUse,
                0x80070070 or 0x80070027 => SetupCause.DiskFull,
                _ => SetupCause.Unknown,
            },
        };
        if (cause != SetupCause.Unknown) return cause;
        if (ex is AggregateException agg)
            foreach (var inner in agg.InnerExceptions)
                if (Classify(inner) is var c && c != SetupCause.Unknown) return c;
        return ex.InnerException != null ? Classify(ex.InnerException) : SetupCause.Unknown;
    }

    /// <summary>
    /// Reads the history, then the summary; a failure is an outcome, not a throw. Only a cancel throws
    /// (<see cref="OperationCanceledException"/>): the window closed mid-read, and there's nothing to tell.
    /// </summary>
    public static async Task<SetupOutcome> RunAsync(TrackerService svc, Func<TrackerService, Task<object>> summary,
        IProgress<double>? progress = null, CancellationToken ct = default)
    {
        int percent = 0;
        progress?.Report(0);
        try
        {
            await svc.ImportHistoryAsync(new Pace(p => { percent = (int)Math.Floor(p); progress?.Report(p); }), ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var cause = Classify(ex);
            return new SetupOutcome(false, false, cause, percent, (ex is AggregateException ? ex.GetBaseException() : ex).Message, null, ex);
        }
        return await SummarizeAsync(svc, summary).ConfigureAwait(false);
    }

    /// <summary>The summary after a read that was read; one shape whichever path reached it.</summary>
    public static async Task<SetupOutcome> SummarizeAsync(TrackerService svc, Func<TrackerService, Task<object>> summary)
    {
        try { return new SetupOutcome(true, false, SetupCause.Unknown, 100, null, await summary(svc).ConfigureAwait(false)); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return new SetupOutcome(true, true, Classify(ex), 100, ex.Message, null, ex);
        }
    }

    private sealed class Pace(Action<double> report) : IProgress<double>
    {
        public void Report(double value) => report(value);
    }
}

/// <summary>A read that hasn't moved (no new whole percent, no finish) for <see cref="After"/> is stalled.</summary>
public sealed class ReadStall(TimeProvider time)
{
    /// <summary>The user's 2 minutes (11-25): four times the longest honest silence, SQLite's 30-second busy wait.</summary>
    public static readonly TimeSpan After = TimeSpan.FromMinutes(2);
    private readonly TimeProvider _time = time;
    private readonly object _lock = new();
    private DateTimeOffset _since = time.GetUtcNow();
    private int _whole = -1;
    private bool _finished;

    public void Moved(double percent)
    {
        lock (_lock)
        {
            int whole = (int)Math.Floor(percent);
            if (whole == _whole) return;
            _whole = whole;
            _since = _time.GetUtcNow();
        }
    }

    public void Finished() { lock (_lock) _finished = true; }

    public bool Stalled { get { lock (_lock) return !_finished && _time.GetUtcNow() - _since >= After; } }
}

public enum SetupStop { ReadFailed, SummaryFailed, Stalled }

/// <summary>What the setup report starts with. <paramref name="ErrorLog"/>: error.log as it is; <paramref name="Since"/>: when this setup began.</summary>
public sealed record SetupReportFacts(SetupStop Stop, int Percent, string Character, string ErrorLog, DateTime Since,
    int Files, double Mb, string Windows, int Scaling);

public static partial class SetupReport
{
    /// <summary>The server takes 4,000 characters of text; the report keeps to 3,000, so the player has room for their own words.</summary>
    private const int Budget = 3000;
    private const int EntryLines = 8;
    private const string Kept = "<message kept on this PC>";

    /// <summary>The report's text, cleaned: no character name, folder, clock time or log line.</summary>
    public static string Text(SetupReportFacts f)
    {
        var inv = CultureInfo.InvariantCulture;
        var first = "Setup stopped on its last step (Ready): " + f.Stop switch
        {
            SetupStop.ReadFailed => $"the read failed at {f.Percent.ToString(inv)}%.",
            SetupStop.SummaryFailed => "the summary failed.",
            _ => $"nothing moved for 2 minutes at {f.Percent.ToString(inv)}%.",
        };
        var last = $"Log: {f.Files.ToString(inv)} files, {f.Mb.ToString("0.0", inv)} MB. {f.Windows}, {f.Scaling.ToString(inv)}% scaling.";
        List<string> entries;
        try
        {
            if (string.IsNullOrWhiteSpace(f.Character)) return first + "\n" + last;
            entries = CleanEntries(f);
        }
        catch (Exception) { return first + "\n" + last; }

        var kept = new List<string>();
        int used = first.Length + last.Length + 2;
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            if (used + entries[i].Length + 1 > Budget) break;
            used += entries[i].Length + 1;
            kept.Insert(0, entries[i]);
        }
        return string.Join("\n", new[] { first }.Concat(kept).Append(last));
    }

    [GeneratedRegex(@"^\[(\d{4}-\d\d-\d\d \d\d:\d\d:\d\d)\] ", RegexOptions.Multiline)]
    private static partial Regex EntryStart();

    private static List<string> CleanEntries(SetupReportFacts f)
    {
        var log = f.ErrorLog.Replace("\r\n", "\n");
        var starts = EntryStart().Matches(log);
        var result = new List<string>();
        for (int i = 0; i < starts.Count; i++)
        {
            var m = starts[i];
            if (!DateTime.TryParseExact(m.Groups[1].Value, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var at) || at < f.Since) continue;
            int end = i + 1 < starts.Count ? starts[i + 1].Index : log.Length;
            var lines = log[(m.Index + m.Length)..end].TrimEnd('\n').Split('\n').Take(EntryLines).Select(l => l.TrimEnd()).ToList();
            var kept = new List<string> { CleanFirst(lines[0], f.Character) };
            kept.AddRange(lines.Skip(1).Where(l => l.TrimStart().StartsWith("at ", StringComparison.Ordinal)).Select(l => CleanText(l, f.Character)));
            result.Add(string.Join("\n", kept));
        }
        return result;
    }

    [GeneratedRegex(@"^(?<label>[^:]+): (?<type>[\w.`+]+)(?<hr> \(0x[0-9A-Fa-f]+\))?(?::\s?(?<msg>.*))?$")]
    private static partial Regex FirstLine();

    private static string CleanFirst(string line, string character)
    {
        var m = FirstLine().Match(line);
        if (!m.Success) return "<entry kept on this PC>";
        var type = m.Groups["type"].Value;
        bool wordsAreTheirs = type.StartsWith("System.IO.", StringComparison.Ordinal) || type == "System.UnauthorizedAccessException"
            || type == "Microsoft.Data.Sqlite.SqliteException";
        var head = $"{m.Groups["label"].Value}: {type}{m.Groups["hr"].Value}";
        if (!m.Groups["msg"].Success) return CleanText(head, character);
        // A quoted log line goes first: it can hold another player or chat.
        var msg = wordsAreTheirs ? LogLine().Replace(m.Groups["msg"].Value, "<log line>") : Kept;
        return CleanText($"{head}: {msg}", character);
    }

    [GeneratedRegex(@"\[[A-Z][a-z]{2} [A-Z][a-z]{2} \d\d \d\d:\d\d:\d\d \d{4}\].*")]
    private static partial Regex LogLine();

    [GeneratedRegex(@"(?<![\w])(?:[A-Za-z]:[\\/]|\\\\)")]
    private static partial Regex PathStart();

    [GeneratedRegex(@"[\\/](eqlog_[^\\/]*?\.txt|[^\\/]+\.cs:line \d+)$")]
    private static partial Regex PathTail();

    [GeneratedRegex(@"eqlog_[^_\\/\s']+_")]
    private static partial Regex LogName();

    [GeneratedRegex(@"\[?\d{4}-\d\d-\d\d(?: \d\d:\d\d(?::\d\d)?)?\]?|\b\d{1,2}:\d\d(?::\d\d)?\b")]
    private static partial Regex Times();

    private static string CleanText(string text, string character)
    {
        var sb = new StringBuilder();
        int at = 0;
        while (PathStart().Match(text, at) is { Success: true } m)
        {
            sb.Append(text, at, m.Index - at);
            char quote = m.Index > 0 ? text[m.Index - 1] : ' ';
            int end = quote is '\'' or '"' ? text.IndexOf(quote, m.Index) : -1;
            if (end < 0) end = text.Length;
            var tail = PathTail().Match(text[m.Index..end]);
            sb.Append(tail.Success ? "<folder>\\" + tail.Groups[1].Value : "<folder>");
            at = end;
        }
        sb.Append(text, at, text.Length - at);
        var s = LogName().Replace(sb.ToString(), "eqlog_<character>_");
        s = Regex.Replace(s, $@"(?<![\w]){Regex.Escape(character)}(?![\w])", "<character>", RegexOptions.IgnoreCase);
        return Times().Replace(s, "<time>");
    }
}
