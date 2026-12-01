using System.Text.RegularExpressions;

namespace EqlPathfinder.Engine.IO;

/// <summary>One character's logs: the live file plus any archived copies (eqlog_Name_server.txt.bak, .2026-10-14.txt).</summary>
public sealed record CharacterLogs(string Name, string Server, string LivePath, IReadOnlyList<string> Files)
{
    public string Key => $"{Name}_{Server}";
}

public static partial class LogDiscovery
{
    /// <summary>Default EverQuest Legends install folders, checked in order.</summary>
    public static IEnumerable<string> CandidateInstallDirs()
    {
        var pub = Environment.GetEnvironmentVariable("PUBLIC") ?? @"C:\Users\Public";
        yield return Path.Combine(pub, "Daybreak Game Company", "Installed Games", "EverQuest Legends");
        foreach (var drive in new[] { "C", "D", "E" })
        {
            yield return $@"{drive}:\Users\Public\Daybreak Game Company\Installed Games\EverQuest Legends";
            yield return $@"{drive}:\Daybreak Game Company\Installed Games\EverQuest Legends";
            yield return $@"{drive}:\Program Files (x86)\Steam\steamapps\common\EverQuest Legends";
            yield return $@"{drive}:\SteamLibrary\steamapps\common\EverQuest Legends";
        }
    }

    public static string? FindLogsDir(IEnumerable<string>? extraInstallDirs = null)
    {
        var dirs = (extraInstallDirs ?? []).Concat(CandidateInstallDirs());
        foreach (var d in dirs.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var logs = Path.Combine(d, "Logs");
            if (Directory.Exists(logs) && LogFiles(logs).Any(f => FileRx().IsMatch(Path.GetFileName(f)))) return logs;
        }
        return null;
    }

    /// <summary>Every file in <paramref name="dir"/> and the folders under it, except folders that are links (no loop) or can't be opened.</summary>
    private static IEnumerable<string> LogFiles(string dir)
    {
        var pending = new Stack<string>();
        pending.Push(dir);
        while (pending.Count > 0)
        {
            var d = pending.Pop();
            string[] files, subs;
            try { files = Directory.GetFiles(d, "eqlog_*"); subs = Directory.GetDirectories(d); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { continue; }
            foreach (var f in files) yield return f;
            foreach (var s in subs)
            {
                try { if (File.GetAttributes(s).HasFlag(FileAttributes.ReparsePoint)) continue; }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { continue; }
                pending.Push(s);
            }
        }
    }

    /// <summary>
    /// Characters with a log in <paramref name="logsDir"/> or any folder under it, most recently active first. A character's
    /// files are the ones whose first 16 KB holds a log time, oldest first; a copy (same first line and length as one
    /// already taken) is left out, the live file kept (docs/specs/log-moved-aside.md).
    /// </summary>
    public static IReadOnlyList<CharacterLogs> FindCharacters(string logsDir, string? onlyKey = null)
    {
        var groups = new Dictionary<string, (string name, string server, List<string> files)>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in LogFiles(logsDir))
        {
            var m = FileRx().Match(Path.GetFileName(f));
            if (!m.Success) continue;
            var key = m.Groups["n"].Value + "_" + m.Groups["s"].Value;
            if (onlyKey != null && !key.Equals(onlyKey, StringComparison.OrdinalIgnoreCase)) continue;
            if (!groups.TryGetValue(key, out var g)) groups[key] = g = (m.Groups["n"].Value, m.Groups["s"].Value, new());
            g.files.Add(f);
        }
        var result = new List<(CharacterLogs c, DateTime w)>();
        foreach (var (_, g) in groups)
        {
            var live = Path.Combine(logsDir, $"eqlog_{g.name}_{g.server}.txt");
            var ordered = g.files
                .Select(f => (f, t: SafeFirstTime(f), len: SafeLength(f)))
                .Where(x => x.t != null)
                .GroupBy(x => (x.t, x.len))
                .Select(c => c.OrderByDescending(x => x.f.Equals(live, StringComparison.OrdinalIgnoreCase)).ThenBy(x => x.f, StringComparer.OrdinalIgnoreCase).First())
                .OrderBy(x => x.t).ThenByDescending(x => x.len).ThenBy(x => x.f, StringComparer.OrdinalIgnoreCase)
                .Select(x => x.f)
                .ToList();
            if (!File.Exists(live) && ordered.Count == 0) continue;
            result.Add((new CharacterLogs(g.name, g.server, live, ordered), File.Exists(live) ? File.GetLastWriteTime(live) : DateTime.MinValue));
        }
        return result.OrderByDescending(x => x.w).Select(x => x.c).ToList();
    }

    private static long SafeLength(string f) { try { return new FileInfo(f).Length; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return 0; } }

    private static DateTime? SafeFirstTime(string f)
    {
        try { return LogReader.FirstTime(f); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }   // a file in a subfolder it can't open is left out
    }

    // eqlog_Venun_oggok.txt, .txt.bak, _2026-10-14.txt, " (1).txt": the server ends at the end of the name or at a character that isn't a letter or digit
    [GeneratedRegex(@"^eqlog_(?<n>[A-Za-z]+)_(?<s>[A-Za-z0-9]+)(?![A-Za-z0-9]).*$")]
    private static partial Regex FileRx();
}
