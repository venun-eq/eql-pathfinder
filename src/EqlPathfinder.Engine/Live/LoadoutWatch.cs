using EqlPathfinder.Engine.IO;

namespace EqlPathfinder.Engine.Live;

/// <summary>A loadout swap ("swap", to <c>Slot</c>) or a class change ("classes", slot 0) the game's files showed, and when.</summary>
public sealed record LoadoutSighting(DateTime Time, string Kind, int Slot, string? Timed = null);

/// <summary>
/// Watches the game's files for which loadout the tracked character is on (docs/log-formats.md, "Which loadout is on"):
/// the slot files in the game folder, and dbg.txt in its Logs folder for when a swap happened and a class changed. Polled
/// from the tracker's loop, so nothing here touches the engine; any I/O error is "nothing seen" and the app works as it did.
/// </summary>
public sealed class LoadoutWatch(string gameDir, string logDir, string player, string server)
{
    /// <summary>A swap's writes settle within this many seconds: the slot left is saved about 1 s before the one swapped to.</summary>
    public const double SettleSeconds = 2;

    private readonly ClientDebugLog _dbg = new(Path.Combine(logDir, ClientDebugLog.FileName));
    private int? _emitted;
    private readonly HashSet<DateTime> _changes = [];

    /// <summary>What's new since the last call. <paramref name="now"/> is the local clock, as the files' times are.</summary>
    public List<LoadoutSighting> Poll(DateTime now)
    {
        var seen = new List<LoadoutSighting>();
        try
        {
            var files = new List<(string, DateTime)>();
            foreach (var name in LoadoutFiles.NamesOf(player, server))
            {
                var info = new FileInfo(Path.Combine(gameDir, name));
                if (info.Exists) files.Add((name, info.LastWriteTime));
            }
            var session = _dbg.Read();
            if (LoadoutFiles.SlotOn(files, player, server, session?.Started) is not { } on) return seen;
            if ((now - files.Where(f => f.Item2 >= (session?.Started ?? DateTime.MinValue)).Max(f => f.Item2)).TotalSeconds < SettleSeconds) return seen;
            var names = LoadoutFiles.NamesOf(player, server).ToList();
            var own = files.Where(f => (f.Item1.Equals(names[(on.Slot - 1) * 2], StringComparison.OrdinalIgnoreCase) || f.Item1.Equals(names[(on.Slot - 1) * 2 + 1], StringComparison.OrdinalIgnoreCase))
                                       && f.Item2 >= on.Written.AddSeconds(-30)).Min(f => f.Item2);
            var (at, how) = SwapStamp(session, on.Written, own);
            if (_emitted != on.Slot)
            {
                _emitted = on.Slot;
                seen.Add(new LoadoutSighting(at, "swap", on.Slot, how));
            }
            // A class change counts for the slot on, so only one after its swap; earlier ones belonged to a slot since left.
            foreach (var t in session?.ClassChangesOf(player, server) ?? [])
                if (t > at && _changes.Add(t)) seen.Add(new LoadoutSighting(t, "classes", 0));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return seen;
    }

    /// <summary>A swap dbg.txt shows this close to the slot file's write, either side, is this swap (the arrival line can follow the file).</summary>
    public const double NearSeconds = 5;

    /// <summary>
    /// When the slot on was swapped to, and how that was known (swap-pair-misread). The swap dbg.txt shows within a few seconds
    /// of the slot file's write is this swap ("dbg"). When dbg.txt reaches past the write with none near, the file was saved
    /// again (zoning, a camp) or it's a login: the last swap before the write, else the character's first arrival this run,
    /// else the write ("dbg"). When dbg.txt ends before the write it hasn't got this swap yet, and any swap it shows is the one
    /// before: the slot's own first write ("file"). A /who typed after this time names the slot.
    /// </summary>
    public (DateTime At, string How) SwapStamp(ClientSession? session, DateTime written, DateTime? ownWrite = null)
    {
        if (session == null) return (ownWrite ?? written, "file");
        var swaps = session.SwapsOf(player, server);
        var near = swaps.Where(t => Math.Abs((t - written).TotalSeconds) <= NearSeconds).ToList();
        if (near.Count > 0) return (near.OrderBy(t => Math.Abs((t - written).TotalSeconds)).First(), "dbg");
        if (session.Reach < written.AddSeconds(NearSeconds)) return (ownWrite ?? written, "file");
        var before = swaps.Where(t => t <= written).ToList();
        if (before.Count > 0) return (before.Max(), "dbg");
        return (session.EntryOf(player, server)?.At is { } entered && entered <= written ? entered : written, "dbg");
    }

    /// <summary>When the slot on was swapped to (<see cref="SwapStamp"/>).</summary>
    public DateTime SwapTime(ClientSession? session, DateTime written) => SwapStamp(session, written).At;
}
