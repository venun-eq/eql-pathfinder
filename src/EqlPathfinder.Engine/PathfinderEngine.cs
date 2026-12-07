using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Parsing;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine;

/// <summary>Parser + tracker for one character. Feed it raw log lines in order.</summary>
public sealed class PathfinderEngine
{
    public PathfinderEngine(string character, TrackerOptions options, ITrackerSink sink, EngineState? state = null)
    {
        State = state ?? new EngineState { Character = character };
        State.Character = character;
        Options = options;
        Parser = new LineParser(character, State.Pets, State.Charm);
        Tracker = new Tracker(State, options, sink);
    }

    public EngineState State { get; }
    public TrackerOptions Options { get; }
    public LineParser Parser { get; }
    public Tracker Tracker { get; }
    public long Lines { get; private set; }
    public long Events { get; private set; }

    /// <summary>Lines at or before this time are skipped (used when moving on to the next archived file).</summary>
    public DateTime? SkipThrough { get; set; }

    /// <summary>Called with each raw line that produced an event (used by the scrubber).</summary>
    public Action<string, LogEvent>? EventLine { get; set; }

    public void ProcessLine(string raw)
    {
        if (!LogLine.TryParse(raw, out var line)) return;
        if (SkipThrough is { } skip)
        {
            if (line.Time <= skip) return;
            SkipThrough = null;
        }
        Lines++;
        if (line.Body.StartsWith("Welcome to EverQuest Legends!", StringComparison.Ordinal)) { _logins.Add((line.Time, _lastLine)); _planDirty = true; Tracker.NoteLogin(line.Time); }   // before the queued swap it dates (login-swap)
        ApplyQueued(line.Time);
        _lastLine = line.Time;
        Tracker.OnLine(line.Time);
        var e = Parser.Parse(line);
        if (e == null)
        {
            // Misses, resists and the group's lines tell the crawl's fighting clock a fight is on; nothing of them is stored or sent on.
            if (Tracker.CountsFighting && Combat.CombatParser.MayBeFight(line.Body) && Tracker.MayTouchClock(line.Body) && Combat.CombatParser.Parse(line) is { } other) Tracker.ApplyToClock(other);
            return;
        }
        Events++;
        EventLine?.Invoke(raw, e);
        Tracker.Apply(e);
    }

    /// <summary>End of a backfill: emit anything still waiting on a following line.</summary>
    public void Flush()
    {
        ApplyQueued(DateTime.MaxValue);
        Tracker.Flush();
    }

    private readonly List<(long Row, LogEvent Event)> _queued = new();   // as stored, by stored time
    private readonly List<(long Row, LogEvent Event, bool Stale)> _plan = new();   // the queued rows as they happened, by real time; a row still waiting for its time isn't in it
    private readonly HashSet<long> _applied = new();
    private readonly List<(DateTime At, DateTime? LastBefore)> _logins = new();
    private LoadoutSwapped? _prev;   // the last swap row taken, as stored
    private bool _chain;   // and it was a stale one
    private bool _planDirty;
    private long _maxApplied;

    /// <summary>
    /// A loadout swap or class change the game's files showed (current-loadout), taken when the log reaches its time: before the
    /// first line at or after it, so a /who in the same second counts as after a swap. <paramref name="row"/> is its
    /// <c>loadout_events</c> id, remembered in the state so a row is never taken twice. A row is queued once, however often it's offered.
    /// </summary>
    public void Queue(long row, LogEvent e)
    {
        if (row <= State.LoadoutRow || _applied.Contains(row) || _queued.Any(q => q.Row == row)) return;
        int at = _queued.FindLastIndex(q => q.Event.Time <= e.Time);
        _queued.Insert(at + 1, (row, e));
        _planDirty = true;
    }

    /// <summary>How many queued rows are waiting to be taken.</summary>
    public int Waiting => _queued.Count;

    private DateTime? _lastLine;
    private long _gapChecked = -1;
    private bool _gapBefore;

    /// <summary>
    /// A swap after a silence in the log, with no login line read yet, waits up to 30 s for one: the game's startup lines
    /// come before "Welcome to EverQuest Legends!", and the swap then counts as the login's guess (login-swap).
    /// </summary>
    private bool MaybeLogin(long row, LoadoutSwapped sw, DateTime until)
    {
        if (_gapChecked != row) { _gapChecked = row; _gapBefore = _lastLine is not { } last || last < sw.Time.AddSeconds(-60); }
        return _gapBefore && until < sw.Time.AddSeconds(30) && !(State.LoginAt is { } la && la >= sw.Time.AddMinutes(-2));
    }

    /// <summary>
    /// Works out when each queued swap row happened (swap-pair-misread). An older build stamped a row with the swap before it
    /// when dbg.txt was behind the slot files, so a row with no mark (<c>Timed</c>) at its predecessor's time, to another slot,
    /// is a later swap, and so is each row after it until one repeats the slot on (an app restart's row). A stale row
    /// happened at the next swap row's time; a run's last one, at the last line before the next login; with none after it, it waits.
    /// </summary>
    private void Resolve()
    {
        _planDirty = false;
        _plan.Clear();
        var prev = _prev;
        bool chain = _chain;
        int pend = -1;
        var times = new DateTime[_queued.Count];
        var stale = new bool[_queued.Count];
        var waiting = new bool[_queued.Count];
        for (int i = 0; i < _queued.Count; i++)
        {
            times[i] = _queued[i].Event.Time;
            if (_queued[i].Event is not LoadoutSwapped sw) continue;
            if (pend >= 0)
            {
                // A marked row for the stale row's slot is that swap's own time: a login line between is a re-login in one run.
                var cut = sw.Timed != null && _queued[pend].Event is LoadoutSwapped st && st.Slot == sw.Slot ? null : CutBefore(times[pend], sw.Time);
                times[pend] = cut ?? sw.Time;
                if (cut != null) (chain, prev) = (false, null);
                pend = -1;
            }
            bool isStale = sw.Timed == null && prev is { } p &&
                ((p.Time == sw.Time && p.Slot != sw.Slot && p.Timed == null) || (chain && p.Slot != sw.Slot));
            stale[i] = isStale;
            if (isStale) pend = i;
            chain = isStale;
            prev = sw;
        }
        if (pend >= 0)
        {
            if (CutBefore(times[pend], null) is { } cut) times[pend] = cut;
            else waiting[pend] = true;
        }
        var rows = new List<(long, LogEvent, bool, DateTime)>();
        for (int i = 0; i < _queued.Count; i++)
        {
            if (waiting[i]) continue;
            var (row, e) = _queued[i];
            rows.Add((row, e is LoadoutSwapped s && times[i] != s.Time ? s with { Time = times[i] } : e, stale[i], times[i]));
        }
        foreach (var r in rows.OrderBy(r => r.Item4)) _plan.Add((r.Item1, r.Item2, r.Item3));
    }

    /// <summary>
    /// A stale row from a run the next swap row isn't in: the game started again between them (a login line is read, after the row
    /// and the next row inside its window, 2 minutes before to 30 seconds after), so the row is its run's last swap, taken at the last line before that login.
    /// </summary>
    private DateTime? CutBefore(DateTime stale, DateTime? next)
    {
        foreach (var (at, last) in _logins)
            if (stale < at.AddMinutes(-2) && (next == null || (at.AddMinutes(-2) <= next && next <= at.AddSeconds(30))) && last is { } l)
                return l < stale ? stale : l;
        return null;
    }

    /// <summary>Takes the queued events up to <paramref name="until"/>.</summary>
    public void ApplyQueued(DateTime until)
    {
        if (_planDirty) Resolve();
        while (_plan.Count > 0 && _plan[0].Event.Time <= until)
        {
            var (row, e, stale) = _plan[0];
            if (!stale && e is LoadoutSwapped sw && MaybeLogin(row, sw, until)) break;
            _plan.RemoveAt(0);
            int at = _queued.FindIndex(q => q.Row == row);
            if (_queued[at].Event is LoadoutSwapped raw) (_prev, _chain) = (raw, stale);
            _queued.RemoveAt(at);
            _applied.Add(row);
            Tracker.Apply(e);
            _maxApplied = Math.Max(_maxApplied, row);
            // The cursor stays below the lowest row still queued: one waiting for its time is queued again after a restart.
            long cursor = _queued.Count > 0 ? Math.Min(_maxApplied, _queued.Min(q => q.Row) - 1) : _maxApplied;
            State.LoadoutRow = Math.Max(State.LoadoutRow, cursor);
        }
    }

    /// <summary>Reads a whole file (or from an offset) through the engine. Returns the end offset.</summary>
    public long ReadFile(string path, long offset = 0, IProgress<long>? progress = null, CancellationToken ct = default) =>
        LogReader.ReadFrom(path, offset, ProcessLine, progress, ct);
}
