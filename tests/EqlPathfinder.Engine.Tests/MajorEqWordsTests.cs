using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace EqlPathfinder.Engine.Tests;

/// <summary>docs/specs/majors-not-t5eq.md: no "T5" a player can read is left (the unit is Major-eq). Code names like T5PerHour stay.</summary>
public class MajorEqWordsTests
{
    private static string Repo([CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));

    private static readonly Regex Old = new(
        @"T5-eq|T5/h|T5-equiv|[Aa]bove[ -]T5\b|\bT5 per\b|(?<!cref=)[>""'`]T5[<""'`]|/h T5\b|\bT5 (?:each|so far)", RegexOptions.Compiled);

    [Fact]
    public void NoPlayerReadableT5IsLeft()
    {
        var root = Repo();
        var files = new[] { "src", "site" }
            .SelectMany(d => Directory.EnumerateFiles(Path.Combine(root, d), "*.*", SearchOption.AllDirectories))
            .Where(f => new[] { ".cs", ".js", ".html", ".xaml" }.Contains(Path.GetExtension(f)))
            .Where(f =>
            {
                var rel = f[root.Length..].Replace(Path.DirectorySeparatorChar, (char)47);
                return !rel.Contains("/bin/") && !rel.Contains("/obj/") && !rel.Contains("node_modules")
                    && !rel.Contains("EqlPathfinder.Cli/") && !rel.StartsWith("/site/build") && !rel.StartsWith("/site/public") && !rel.StartsWith("/site/.cloudflare");
            });
        var found = files.SelectMany(f => File.ReadAllLines(f).Select((l, i) => (f, i, l)))
            .Where(x => !IsComment(x.l) && Old.IsMatch(x.l))
            .Select(x => $"{x.f[root.Length..]}:{x.i + 1}: {x.l.Trim()[..Math.Min(100, x.l.Trim().Length)]}")
            .ToList();
        Assert.True(found.Count == 0, found.Count + " left:\n" + string.Join("\n", found.Take(40)));
    }

    // Players never read comments, and the storage and sharing files keep theirs so the branch leaves them untouched.
    private static bool IsComment(string line)
    {
        var t = line.TrimStart();
        return t.StartsWith("//") || t.StartsWith("/*") || t.StartsWith('*') || t.StartsWith("<!--");
    }
}
