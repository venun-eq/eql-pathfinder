namespace EqlPathfinder.Engine.Updates;

/// <summary>
/// What's new after an update, as settings keep it (docs/specs/update-on-click.md): the version that started last, and
/// whether a What's new is waiting to be seen for it, with the version before it (null: not known).
/// </summary>
public sealed record WhatsNewState(string? LastVersion = null, bool Waiting = false, string? From = null);

/// <summary>The What's new to show: "Updated to <see cref="Version"/>", and "You were on <see cref="From"/>" when known.</summary>
public sealed record WhatsNewNotice(string Version, string? From);

/// <summary>
/// Decides from the version change alone, so an update installed by a click and one Velopack installed at a start
/// read the same: a start of a newer version than the one saved last leaves a What's new waiting, and only the player
/// closing it clears it.
/// </summary>
public static class WhatsNew
{
    /// <summary>What to save at a start of <paramref name="current"/> (null: a build that can't update, which changes nothing).</summary>
    public static WhatsNewState OnStart(WhatsNewState saved, string? current, bool newInstall)
    {
        if (current == null) return saved;
        if (newInstall) return new WhatsNewState(current);   // the tour is theirs
        if (saved.LastVersion == current) return saved;
        if (saved.LastVersion == null) return new WhatsNewState(current, Waiting: true);   // from before versions were saved
        if (Compare(current, saved.LastVersion) < 0) return new WhatsNewState(current);    // an older Setup run by hand
        // A second update before the first was seen keeps the oldest "You were on".
        return new WhatsNewState(current, Waiting: true, From: saved.Waiting ? saved.From : saved.LastVersion);
    }

    /// <summary>The What's new waiting for this build, or null.</summary>
    public static WhatsNewNotice? ToShow(WhatsNewState saved, string? current) =>
        current != null && saved.Waiting && saved.LastVersion == current ? new WhatsNewNotice(current, saved.From) : null;

    /// <summary>What to save once the player has closed it.</summary>
    public static WhatsNewState Seen(WhatsNewState saved) => saved with { Waiting = false, From = null };

    /// <summary>SemVer 2 precedence: numbers as numbers, and a pre-release (0.10.48-beta.1) before its release.</summary>
    public static int Compare(string a, string b)
    {
        var (na, pa) = Split(a);
        var (nb, pb) = Split(b);
        for (int i = 0; i < Math.Max(na.Length, nb.Length); i++)
        {
            int c = (i < na.Length ? na[i] : 0).CompareTo(i < nb.Length ? nb[i] : 0);
            if (c != 0) return c;
        }
        if (pa.Length == 0 || pb.Length == 0) return pa.Length == pb.Length ? 0 : pa.Length == 0 ? 1 : -1;
        for (int i = 0; i < Math.Min(pa.Length, pb.Length); i++)
        {
            bool ia = long.TryParse(pa[i], out var xa), ib = long.TryParse(pb[i], out var xb);
            int c = ia && ib ? xa.CompareTo(xb) : ia ? -1 : ib ? 1 : string.CompareOrdinal(pa[i], pb[i]);
            if (c != 0) return c;
        }
        return pa.Length.CompareTo(pb.Length);
    }

    private static (long[] Numbers, string[] Pre) Split(string v)
    {
        v = v.Split('+')[0];
        int dash = v.IndexOf('-');
        var core = dash < 0 ? v : v[..dash];
        string[] pre = dash < 0 ? [] : v[(dash + 1)..].Split('.');
        return (core.Split('.').Select(p => long.TryParse(p, out var n) ? n : 0).ToArray(), pre);
    }
}
