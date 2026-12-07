using System.Collections.Concurrent;
using System.Diagnostics;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Community;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Parsing;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;
using EqlPathfinder.Engine.Usage;

namespace EqlPathfinder.Engine.Live;

/// <summary>
/// Follows one character's log: imports history once, then tails the live file, saves records and a
/// checkpoint every few seconds, and publishes snapshots. All engine work happens on one thread.
/// </summary>
public sealed partial class TrackerService : IDisposable
{
    private readonly PathfinderStore _store;
    private readonly CharacterLogs _logs;
    private readonly TrackerOptions _options;
    private readonly object _storeLock = new();
    private readonly object _historyLock = new();
    private readonly PathfinderStore.Batch _batch = new();
    private readonly List<Visit> _history = new();
    private readonly List<HighTierDrop> _highTier = new();
    /// <summary>The game's files that say which loadout is on; null when there's no folder to watch.</summary>
    private readonly LoadoutWatch? _watch;
    private bool _loadoutRowsChecked;
    private bool _watchFailed;
    private PathfinderEngine _engine;
    private Checkpoint _checkpoint;
    private CancellationTokenSource? _cts;
    private Task? _loop;
    private Task? _importTask;
    private bool _live;
    /// <summary>The live log has had its first line compared with the saved one (at the first step; later only when the file is shorter than the offset).</summary>
    private bool _followChecked;
    private bool _dirty;
    private DateTime _lastCommit = DateTime.MinValue;
    private volatile bool _importing;
    /// <summary>The last history read threw or was cancelled: what it kept is part of the play (cleared when a read starts).</summary>
    private volatile bool _importFailed;
    private double _importPercent;
    /// <summary>Raised whenever the log moves the tracker (new lines read), so a cache keyed on it can never serve what a visit was before.</summary>
    private int _revision;
    // Kills and party kills per crawl, and kills outside instances (open-world hunting). Guarded by _historyLock.
    private readonly Dictionary<string, (int Kills, int Party)> _party = new();
    private readonly Task<Dictionary<string, int>> _spellClasses;
    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _wake = new(0);
    private readonly ConcurrentQueue<Action> _queries = new();
    /// <summary>One at a time: a query before the loop runs, or a step of the loop.</summary>
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile bool _gameRunning = true;
    private volatile bool _publishNow = true;
    private DateTime _lastPublish = DateTime.MinValue;
    private CommunityData? _community;
    private (CommunityData? File, List<LevelingSegment>? Segments, DateTime? From, CommunityData? Yours) _forYou;

    /// <summary>The date every analysis is measured from: Ask's weights, the pace drift, "last crawl" freshness. Timers use the system clock.</summary>
    private DateTime Now => _time.GetLocalNow().DateTime;
    /// <summary>The level cap today, on the player's own clock (docs/specs/kunark-cap.md): it changes at midnight with no new log line, so <see cref="SettingsKey"/> carries it.</summary>
    private int CapNow => _options.CapOn(Now);

    public TrackerService(PathfinderStore store, CharacterLogs logs, TrackerOptions options, TimeProvider? time = null)
    {
        _store = store;
        _logs = logs;
        _options = options;
        _time = time ?? TimeProvider.System;
        _checkpoint = store.LoadCheckpoint(logs.Key) ?? new Checkpoint();
        _engine = NewEngine(_checkpoint.State.Character.Length > 0 ? _checkpoint.State : null);
        // An older checkpoint has no reincarnation times yet; it keeps its counts until the rebuild re-reads them.
        if (!NeedsRebuild) _engine.State.Roster.Apply(options.EnteredCounts);
        LoadStored();
        if (Path.GetDirectoryName(logs.LivePath) is { Length: > 0 } logDir && Path.GetDirectoryName(logDir) is { Length: > 0 } gameDir)
            _watch = new LoadoutWatch(gameDir, logDir, logs.Name, logs.Server);
        var install = GameData.InstallDirFromLogs(Path.GetDirectoryName(logs.LivePath)!);
        Passives = install != null ? GameData.LoadReincarnationPassives(install) : new();
        // 38 MB: read in the background; the Plan names what each class did once it's there.
        _spellClasses = install != null ? Task.Run(() => GameData.LoadSpellClasses(install)) : Task.FromResult(new Dictionary<string, int>());
    }

    /// <summary>What memory holds from the store: visits, the high-tier drops and the party kills.</summary>
    private void LoadStored()
    {
        lock (_historyLock) { _history.Clear(); _party.Clear(); _history.AddRange(_store.RecentVisits(_logs.Key, 100_000)); }
        _highTier.Clear();
        _highTier.AddRange(_store.HighTierDrops(_logs.Key, 25));
        foreach (var (id, x) in _store.PartyKillsByVisit(_logs.Key)) _party[id] = x;
    }

    /// <summary>The lowest reader version of the rows kept when their log lines were gone (<see cref="Checkpoint.KeptFrom"/>), or null.</summary>
    public int? KeptFrom => _checkpoint.KeptFrom;

    public CharacterLogs Logs => _logs;
    /// <summary>A whole history is stored. False while a read is running or after it stopped, though one file's offset is already in.</summary>
    public bool HasHistory => !_importFailed && _checkpoint.Offsets.Count > 0;
    /// <summary>History is being read (the first time, or again after an update): pages and facts are still filling in.</summary>
    public bool Importing => _importing;
    /// <summary>History was read by an older engine that didn't track everything this one does, or with other caps than the player's answer now makes (<see cref="Checkpoint.ReadWith"/>).</summary>
    public bool NeedsRebuild => HasHistory && (_checkpoint.State.Version < EngineState.CurrentVersion || (_checkpoint.ReadWith ?? Ownership.Key(Expansions.All)) != Ownership.Key(_options.Expansions));
    public TrackerOptions Options => _options;
    public IReadOnlyDictionary<string, Passive> Passives { get; }
    /// <summary>"Auto" (leveling below the cap, farming at it), "Leveling" or "Farming".</summary>
    public string ModeSetting { get; set; } = "Auto";

    /// <summary>The numbers built from what players share, every 30 minutes (community/v1.json), set by the app; null without them.</summary>
    public CommunityData? Community
    {
        get => Volatile.Read(ref _community);
        set => Volatile.Write(ref _community, value);
    }

    /// <summary>
    /// Since when this copy's play is in the community numbers (everything: <see cref="DateTime.MinValue"/>), or null when
    /// it isn't (not sharing). Set by the app; read whenever the numbers are.
    /// </summary>
    public Func<DateTime?>? SharedFrom { get; set; }

    public event Action<LiveSnapshot>? SnapshotReady;
    public event Action<HighTierDrop>? HighTierDropped;
    public event Action<Exception>? Error;

    public double FragmentValue
    {
        get => _options.FragmentValue;
        set => _options.FragmentValue = value;
    }

    /// <summary>
    /// Set by the app from the game watcher. While the game is closed the log can't change, so the
    /// loop checks every 5 s instead of twice a second and publishes only when something happens.
    /// </summary>
    public bool GameRunning
    {
        get => _gameRunning;
        set
        {
            if (_gameRunning == value) return;
            _gameRunning = value;
            _publishNow = true;
            Wake();
        }
    }

    private PathfinderEngine NewEngine(EngineState? state) => new(_logs.Name, _options, new Sink(this), state);

    /// <summary>Every setting a cached build reads (what a fragment is worth, the farmed difficulties, the farm rate, the cap, the idle gap). Changing one changes this, so it goes in every key.</summary>
    private string SettingsKey() =>
        $"{_options.FragmentValue}|{string.Join(',', _options.FarmDifficulties.Order())}|{_options.FarmRateMode}|{_options.FarmRateManual}|{CapNow}|{_options.IdleThresholdSeconds}|{_options.Routes}";

    /// <summary>
    /// Community numbers for this player with their own play excluded when sharing, avoiding double-counting in Ask.
    /// Rebuilt when Ask's visits or the community file change.
    /// </summary>
    private CommunityData? CommunityForYou()
    {
        var c = Community;
        if (c == null || SharedFrom?.Invoke() is not { } from) return c;
        var segs = AskSegments().Segments;
        var f = _forYou;
        if (ReferenceEquals(f.File, c) && ReferenceEquals(f.Segments, segs) && f.From == from) return f.Yours;
        var yours = c.LeavingOut(segs, from);
        _forYou = (c, segs, from, yours);
        return yours;
    }

    // ------------------------------------------------------------------ import

    /// <summary>The last history read didn't finish (threw or was cancelled), and none has since: the service holds no history, and saves no checkpoint until one finishes.</summary>
    public bool ReadFailed => _importFailed;

    /// <summary>One read at a time on a service, however the one before it ended: two reads never share an engine.</summary>
    public Task ImportHistoryAsync(IProgress<double>? progress = null, CancellationToken ct = default) =>
        _importTask = ImportQueuedAsync(_importTask, progress, ct);

    private async Task ImportQueuedAsync(Task? before, IProgress<double>? progress, CancellationToken ct)
    {
        if (before != null)
            try { await before.ConfigureAwait(false); } catch (Exception) { /* its own caller has the outcome */ }
        await ImportCoreAsync(progress, ct).ConfigureAwait(false);
    }

    /// <summary>A read that stopped part way leaves the service as it was before any read: tracking then reads the history again instead of following on from half of it.</summary>
    private void DropHalfRead()
    {
        lock (_historyLock) { _history.Clear(); _party.Clear(); }
        _highTier.Clear();
        _batch.Clear();
        _importFailed = true;
        _checkpoint = new Checkpoint();
        _engine = NewEngine(null);
    }

    private async Task ImportCoreAsync(IProgress<double>? progress, CancellationToken ct)
    {
        await Task.Run(() =>
        {
            _importing = true;
            _importFailed = true;   // until it completes
            var clock = Stopwatch.StartNew();
            try
            {
                var files = _logs.Files.Count > 0 ? _logs.Files.ToList() : [_logs.LivePath];
                // history-kept: a re-read replaces what's stored only when the logs still hold all of it.
                bool covered;
                lock (_storeLock) covered = LogCoverage.Holds(files, (a, b) => _store.AnyRowsBetween(_logs.Key, a, b));
                DateTime? lastEnd = null;
                if (!covered)
                {
                    Checkpoint? stored;
                    lock (_storeLock) { stored = _store.LoadCheckpoint(_logs.Key); LoadStored(); }
                    if (stored is { Offsets.Count: > 0 } && stored.State.Character.Length > 0)
                    {
                        if (stored.State.Version < EngineState.CurrentVersion) stored.KeptFrom = Math.Min(stored.KeptFrom ?? int.MaxValue, stored.State.Version);
                        if (stored.State.Version < 30) stored.State.SeedClassXp();   // the one number of before becomes the trio's classes' place (per-character-xp)
                        stored.State.Version = EngineState.CurrentVersion;
                        stored.ReadWith = Ownership.Key(_options.Expansions);
                        _checkpoint = stored;
                        _engine = NewEngine(stored.State);
                        _engine.State.Roster.Apply(_options.EnteredCounts);
                        _journeys = null; _trio = null; _revision++;
                        _importFailed = false;
                        SaveCheckpoint();
                        _importPercent = 100;
                        progress?.Report(100);
                        return;
                    }
                    lock (_storeLock) lastEnd = _store.LatestRowTime(_logs.Key);   // no checkpoint: only the lines after what is stored are added
                }
                else
                {
                    lock (_storeLock) _store.Reset(_logs.Key);
                    lock (_historyLock) { _history.Clear(); _party.Clear(); }
                    _highTier.Clear();
                }
                _checkpoint = new Checkpoint { ReadWith = Ownership.Key(_options.Expansions) };   // the list as the read starts, saved with its last commit
                _engine = NewEngine(null);
                WatchLoadout();   // this build's row for the slot on now times the newest stale row in the replay, so it is stored first
                QueueLoadoutRows();   // the swaps seen so far, replayed among the lines by their times (Reset leaves them)
                long total = files.Sum(SafeLength), done = 0;
                foreach (var f in files)
                {
                    long fileDone = done;
                    _engine.SkipThrough = lastEnd;
                    var p = new InlineProgress(pos =>
                    {
                        _importPercent = total > 0 ? 100.0 * (fileDone + pos) / total : 100;
                        progress?.Report(_importPercent);
                        if (_batch.Count > 20000) lock (_storeLock) _store.Commit(_logs.Key, _batch, null);
                    });
                    long end = _engine.ReadFile(f, 0, p, ct);
                    _checkpoint.Offsets[f] = end;
                    done += SafeLength(f);
                    lastEnd = _engine.State.LastTime ?? lastEnd;   // a file wholly skipped moves nothing
                }
                _checkpoint.LiveStart = File.Exists(_logs.LivePath) ? LiveStartOf(_logs.LivePath) : null;
                _engine.Flush();
                _engine.State.Roster.Apply(_options.EnteredCounts);
                _journeys = null;
                _trio = null;
                _revision++;
                _importFailed = false;
                SaveCheckpoint();
                _importPercent = 100;
                progress?.Report(100);
                UsageMetrics.Default.Import(clock.Elapsed.TotalSeconds, total / 1e6);
            }
            catch { DropHalfRead(); throw; }
            finally { _importing = false; _loadoutRowsChecked = false; }   // a swap kept during the read is taken by the next step
        }, ct);
    }

    /// <summary>
    /// Polls game files and persists loadout swaps and class changes immediately (even mid-import), since INI files
    /// and dbg.txt keep no history. Returns true when new events were recorded.
    /// </summary>
    private bool WatchLoadout()
    {
        if (_watch == null) return false;
        bool any = false;
        try
        {
            List<LoadoutSighting> seen;
            lock (_watch) seen = _watch.Poll(DateTime.Now);   // the watch isn't safe from two threads: a read polls it too, before it queues the rows
            foreach (var x in seen)
            {
                lock (_storeLock) _store.AddLoadoutEvent(_logs.Key, x.Time, x.Kind, x.Slot, x.Timed);
                any = true;
            }
        }
        catch (Exception ex)
        {
            // Whatever it is (a store error, say), the log must still be read: tracking goes on without the loadout watch.
            if (!_watchFailed) { _watchFailed = true; Error?.Invoke(ex); }
        }
        return any;
    }

    /// <summary>Hands the engine every stored loadout event it hasn't taken (by row), to be applied by time among the lines.</summary>
    private void QueueLoadoutRows()
    {
        _loadoutRowsChecked = true;
        List<(long Id, DateTime Time, string Kind, int Slot, string? Timed)> rows;
        lock (_storeLock) rows = _store.LoadoutEventsAfter(_logs.Key, _engine.State.LoadoutRow);
        foreach (var r in rows)
            _engine.Queue(r.Id, r.Kind == "swap" ? new LoadoutSwapped(r.Time, r.Slot, r.Timed) : new LoadoutClassesChanged(r.Time));
    }

    private static DateTime? LiveStartOf(string f) { try { return LogReader.FirstTime(f); } catch (IOException) { return null; } }

    private static long SafeLength(string f) { try { return new FileInfo(f).Length; } catch (IOException) { return 0; } }

    // ------------------------------------------------------------------ live

    private void Wake() { if (_wake.CurrentCount == 0) _wake.Release(); }

    public void Start()
    {
        if (_loop != null) return;
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        _loop = Task.Run(async () =>
        {
            _live = true;
            while (!ct.IsCancellationRequested)
            {
                // A query asked before the loop began may still be running: the state is the loop's once it's done.
                try { _gate.Wait(ct); } catch (OperationCanceledException) { break; }
                try { Step(); }
                catch (Exception ex) { Error?.Invoke(ex); }
                finally { _gate.Release(); }
                try { await _wake.WaitAsync(_gameRunning ? 500 : 5000, ct); } catch (OperationCanceledException) { break; }
            }
            try { SaveCheckpoint(); } catch (Exception ex) { Error?.Invoke(ex); }
        }, ct);
    }

    /// <summary>Runs <paramref name="f"/> on the tracker thread (the engine state isn't thread-safe).</summary>
    public Task<T> Query<T>(Func<TrackerService, T> f)
    {
        if (_loop == null) return BeforeLoop(f);
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        _queries.Enqueue(() =>
        {
            try { tcs.SetResult(f(this)); }
            catch (Exception ex) { tcs.SetException(ex); }
        });
        Wake();
        return tcs.Task;
    }

    /// <summary>
    /// Serializes queries behind any active history import so concurrent callers never race on shared caches.
    /// </summary>
    private async Task<T> BeforeLoop<T>(Func<TrackerService, T> f)
    {
        if (_importTask is { IsCompleted: false } import)
            try { await import.ConfigureAwait(false); } catch (Exception) { /* a failed read: the query reads what there is */ }
        await _gate.WaitAsync().ConfigureAwait(false);
        try { return f(this); }
        finally { _gate.Release(); }
    }

    private void Step()
    {
        while (_queries.TryDequeue(out var q)) q();
        bool sighted = WatchLoadout();
        if (_importing) { Publish(); return; }
        bool changed = false;
        long rowBefore = _engine.State.LoadoutRow;
        if (sighted || !_loadoutRowsChecked) QueueLoadoutRows();
        var live = _logs.LivePath;
        var plan = LogFollow.Next(_logs, _checkpoint.Offsets.GetValueOrDefault(live), _checkpoint.LiveStart, _engine.State.LastTime, !_followChecked);
        _followChecked = true;
        foreach (var r in plan.Reads)
        {
            _engine.SkipThrough = r.From == 0 ? _engine.State.LastTime : null;   // a log read from its top may repeat lines already read
            _checkpoint.Offsets[r.Path] = _engine.ReadFile(r.Path, r.From);
            // The moved file's tail is read: should the live read throw, a retry reads the fresh log from its top, skipping repeats.
            if (!r.Path.Equals(live, StringComparison.OrdinalIgnoreCase)) { _checkpoint.Offsets[live] = 0; _checkpoint.LiveStart = null; }
        }
        _engine.SkipThrough = null;
        if (plan.Replaced)
        {
            // The offset and the first line it names are saved together: no file there means the next log starts from its top.
            bool there = File.Exists(live);
            if (!there) _checkpoint.Offsets[live] = 0;
            _checkpoint.LiveStart = there ? LiveStartOf(live) : null;
        }
        if (plan.Reads.Count > 0 || plan.Replaced)
        {
            _revision++;
            _dirty = true;
            changed = true;
        }
        _engine.ApplyQueued(Now);   // a login's swap row waits for its Welcome line; only Flush passes MaxValue
        if (_engine.State.LoadoutRow != rowBefore) { _revision++; _dirty = true; changed = true; }
        _engine.Tracker.Tick(Now);
        if (_dirty && (_batch.Count > 0 || (DateTime.Now - _lastCommit).TotalSeconds > 10)) SaveCheckpoint();

        // Redraw at most once a second while playing (the crawl clock ticks), every few seconds when
        // nothing moves, and only on change while the game is closed.
        double since = (DateTime.Now - _lastPublish).TotalSeconds;
        bool inCrawl = _engine.State.Current is { SegmentStart: not null };
        double every = !_gameRunning ? 300 : inCrawl ? 1 : 3;
        if (_publishNow || since >= (changed ? 1 : every))
        {
            _publishNow = false;
            Publish();
        }
    }

    private void SaveCheckpoint()
    {
        _checkpoint.State = _engine.State;
        _checkpoint.LastTime = _engine.State.LastTime;
        // Until a read finishes there's no whole history to point at: the rows go, the checkpoint doesn't.
        lock (_storeLock) _store.Commit(_logs.Key, _batch, _importFailed ? null : _checkpoint);
        _lastCommit = DateTime.Now;
        _dirty = false;
    }

    private void Publish()
    {
        _lastPublish = DateTime.Now;
        SnapshotReady?.Invoke(BuildSnapshot());
    }

    public void Dispose()
    {
        _cts?.Cancel();
        try { _loop?.Wait(TimeSpan.FromSeconds(5)); } catch (AggregateException) { }
        _cts?.Dispose();
    }

    // ------------------------------------------------------------------ sink

    private sealed class Sink(TrackerService s) : ITrackerSink
    {
        public void OnVisitClosed(Visit v)
        {
            s._batch.Visits.Add(v);
            lock (s._historyLock) s._history.Add(v);
            s._dirty = true;
        }

        public void OnVisitUpdated(Visit v)
        {
            s._batch.Visits.Add(v);
            lock (s._historyLock)
            {
                int i = s._history.FindLastIndex(x => x.Id == v.Id);
                if (i >= 0) s._history[i] = v;
            }
            s._dirty = true;
        }

        public void OnKill(KillRecord k)
        {
            s._batch.Kills.Add(k);
            lock (s._historyLock)
            {
                if (k.VisitId is { } id) { var x = s._party.GetValueOrDefault(id); s._party[id] = (x.Kills + 1, x.Party + (k.Party ? 1 : 0)); }
            }
            s._dirty = true;
        }

        public void OnLoot(LootRecord l) { s._batch.Loot.Add(l); s._dirty = true; }
        public void OnLevel(LevelRecord l) { s._batch.Levels.Add(l); s._dirty = true; }

        public void OnHighTier(HighTierDrop d)
        {
            s._highTier.Insert(0, d);
            if (s._highTier.Count > 25) s._highTier.RemoveAt(s._highTier.Count - 1);
            // Only call out drops as they happen, not ones found while catching up on an old log.
            if (s._live && !s._importing && (DateTime.Now - d.Time).TotalMinutes < 3) s.HighTierDropped?.Invoke(d);
        }
    }

    private sealed class InlineProgress(Action<long> report) : IProgress<long>
    {
        public void Report(long value) => report(value);
    }
}
