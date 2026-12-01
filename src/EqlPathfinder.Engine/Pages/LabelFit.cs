namespace EqlPathfinder.Engine.Pages;

/// <summary>Fits a row's label into a width with its tag (" (open world)") whole: the name before the tag is cut, with "…" once.</summary>
public static class LabelFit
{
    /// <summary>
    /// The name cut one character at a time until name + "…" + tag fits <paramref name="maxPx"/> by <paramref name="width"/>;
    /// a name that already fits comes back whole. Always ends: each step makes the bare name shorter, down to one character.
    /// </summary>
    public static string CutBeforeTag(string name, string tag, Func<string, double> width, double maxPx)
    {
        if (width(name + tag) <= maxPx) return name + tag;
        var bare = name;
        while (bare.Length > 1)
        {
            bare = bare[..^1].TrimEnd();
            if (bare.Length == 0) break;
            if (width(bare + "…" + tag) <= maxPx) break;
        }
        return (bare.Length == 0 ? name[..1] : bare) + "…" + tag;
    }
}
