namespace EqlPathfinder.Engine.IO;

/// <summary>Whether the game looks to be running from its logs alone (a client Pathfinder can't see as a process, as in Windows Sandbox).</summary>
public static class GameLogActivity
{
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(5);

    /// <summary>True when an eqlog_*.txt in <paramref name="logsDir"/> was written within <see cref="Window"/> of <paramref name="now"/> and after <paramref name="notBefore"/> (when eqgame was last seen: a log written before that is the closed game's).</summary>
    public static bool IsFresh(string? logsDir, DateTime now, DateTime? notBefore = null)
    {
        if (string.IsNullOrEmpty(logsDir)) return false;
        try
        {
            foreach (var fi in new DirectoryInfo(logsDir).EnumerateFiles("eqlog_*.txt"))
            {
                var t = fi.LastWriteTime;
                if (t <= now && now - t <= Window && (notBefore is null || t > notBefore)) return true;
            }
        }
        catch (DirectoryNotFoundException) { }
        catch (IOException) { /* a file that moves or locks while we look */ }
        catch (UnauthorizedAccessException) { }
        return false;
    }
}
