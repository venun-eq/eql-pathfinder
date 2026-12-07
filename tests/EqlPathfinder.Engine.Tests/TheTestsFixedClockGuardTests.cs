using System.Runtime.CompilerServices;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// A TrackerService with no clock reads the real one, and the suite then depends on the day it runs: Kunark (12-08) moves
/// the level cap, and logs built around "now" cross midnight (docs/specs/tests-fixed-clock.md). Every test builds it with a
/// <see cref="FixedClock"/>, the way SolversAreInternalTests holds the solvers' visibility.
/// </summary>
public class TheTestsFixedClockGuardTests
{
    private static string TestsDir([CallerFilePath] string here = "") => Path.GetDirectoryName(here)!;

    [Fact]
    public void EveryTrackerServiceInTheTestsIsBuiltWithAClock() => Scan("new TrackerService(", 20);

    [Fact]
    public void EveryFightMeterServiceInTheTestsIsBuiltWithAClock() => Scan("new FightMeterService(", 2);

    private static void Scan(string key, int atLeast)
    {
        var name = key["new ".Length..^1];
        var bare = new List<string>();
        int seen = 0;
        foreach (var file in Directory.EnumerateFiles(TestsDir(), "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") || file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")) continue;
            if (Path.GetFileName(file) == nameof(TheTestsFixedClockGuardTests) + ".cs") continue;
            var text = File.ReadAllText(file);
            for (int at = text.IndexOf(key, StringComparison.Ordinal); at >= 0; at = text.IndexOf(key, at + 1, StringComparison.Ordinal))
            {
                int end = at + key.Length, depth = 1;
                while (depth > 0 && end < text.Length) { char c = text[end++]; if (c == '(') depth++; else if (c == ')') depth--; }
                var call = text[at..end];
                seen++;
                if (!call.Contains("FixedClock") && !call.Contains("clock", StringComparison.OrdinalIgnoreCase))
                    bare.Add($"{Path.GetFileName(file)}:{text[..at].Count(c => c == '\n') + 1}");
            }
        }
        Assert.True(seen > atLeast, $"the scan found only {seen} {name} calls: is it reading the test sources?");
        Assert.True(bare.Count == 0, name + " built without a FixedClock (it reads the real day): " + string.Join(", ", bare));
    }
}
