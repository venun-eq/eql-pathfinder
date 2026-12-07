using System.Text.RegularExpressions;

namespace EqlPathfinder.Engine.Pages;

/// <summary>
/// The line error.log gets when a page sends something C# doesn't handle: an unknown message type, setting key or action,
/// or a known one whose guard refused its value. Once per kind and name per run. It holds the name only, never the value,
/// and a name that isn't plain letters, digits, dots and dashes is written as "(odd name)": pages send nothing else, and
/// player names, chat and clock times stay on this PC.
/// </summary>
public sealed partial class UnhandledPageMessages
{
    private readonly HashSet<string> _seen = [];

    /// <summary>The line to log the first time this kind and name come in, null after.</summary>
    public string? Note(string kind, string name)
    {
        var shown = PlainName().IsMatch(name) ? name : "(odd name)";
        return _seen.Add(kind + " " + shown) ? $"page {kind} not handled (unknown, or its value was refused): {shown}" : null;
    }

    [GeneratedRegex(@"^[A-Za-z0-9.\-]{1,40}$")]
    private static partial Regex PlainName();
}
