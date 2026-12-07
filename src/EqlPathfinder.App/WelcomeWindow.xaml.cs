using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;
using Microsoft.Web.WebView2.Core;

namespace EqlPathfinder.App;

/// <summary>FirstRun: install, pick a character, read its history. Change: the same without the welcome. Tour: the running copy, nothing re-read.</summary>
public enum WelcomeMode { FirstRun, Change, Tour }

/// <summary>
/// The welcome tour (web/welcome.html): what Pathfinder does, turning the log on (with a live check), reincarnations from
/// before the log, and the overlay. In FirstRun and Change it also picks the character and reads its history,
/// which starts as soon as you leave the log step and runs while you read the rest.
/// </summary>
public partial class WelcomeWindow : Window
{
    /// <summary>Bump when the tour gains something every existing copy should see once.</summary>
    public const int TourVersion = 1;

    private readonly App _app;
    private readonly PathfinderStore _store;
    private readonly AppSettings _settings;
    private readonly TrackerOptions _options;
    private readonly WelcomeMode _mode;
    private readonly DispatcherTimer _poll;
    private IReadOnlyList<CharacterLogs> _chars = [];
    private string _dir;
    private string? _selected;
    private TrackerService? _svc;
    private Task<SetupOutcome>? _import;
    private CancellationTokenSource? _importCts;
    private ReadStall? _stall;
    private SetupOutcome? _outcome;
    private bool _stalledShown, _reportSending, _reportSent;
    private readonly DateTime _setupStart = DateTime.Now;
    private bool _ready, _finished;
    private int _lastPercent = -1;

    /// <summary>The character's tracker, history read (FirstRun and Change, after Finish).</summary>
    public TrackerService? Service { get; private set; }

    private string UsagePrefix => _mode switch { WelcomeMode.FirstRun => "setup", WelcomeMode.Change => "change", _ => "tour" };

    public WelcomeWindow(App app, PathfinderStore store, AppSettings settings, TrackerOptions options, WelcomeMode mode)
    {
        InitializeComponent();
        Chrome.Apply(this);
        Chrome.FillWordmark(TitleWordmark);
        TitleClose.Click += (_, _) => Close();
        TitleMin.Click += (_, _) => WindowState = WindowState.Minimized;
        TitleNote.Text = mode == WelcomeMode.Change ? "change character" : "welcome";
        _app = app;
        _store = store;
        _settings = settings;
        _options = options;
        _mode = mode;
        _dir = settings.LogsDir is { } d && Directory.Exists(d) ? d : LogDiscovery.FindLogsDir() ?? "";
        _selected = mode == WelcomeMode.Tour ? app.Service?.Logs.Key : settings.Character;
        if (mode == WelcomeMode.Tour) _svc = app.Service;

        // The log step watches for the log to appear or start moving, so typing /log on shows up here within seconds.
        _poll = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _poll.Tick += (_, _) => { SendCharacters(); CheckStall(); };
        Loaded += async (_, _) => await InitAsync();
        Closing += (_, _) => OnClosing();
    }

    private async Task InitAsync()
    {
        try
        {
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(AppSettings.DataDir, "WebView2"));
            await Web.EnsureCoreWebView2Async(env);
        }
        catch (WebView2RuntimeNotFoundException)
        {
            Web.Visibility = Visibility.Collapsed;
            Fallback.Visibility = Visibility.Visible;
            Fallback.Text = "Pathfinder needs the Microsoft Edge WebView2 Runtime, which comes with Windows 11. " +
                            "Install it from https://developer.microsoft.com/microsoft-edge/webview2/ and start Pathfinder again.";
            return;
        }
        var core = Web.CoreWebView2;
        WebViewSecurity.Configure(core, "welcome.html", OnMessage);
        if (Environment.GetEnvironmentVariable("EQLPATHFINDER_SELFTEST") == "1")
            core.NavigationCompleted += async (_, _) => await core.ExecuteScriptAsync(SelfTestScript.Replace("__USAGE__", Environment.GetEnvironmentVariable("EQLPATHFINDER_SELFTEST_USAGE") is "yes" or "quit" ? Environment.GetEnvironmentVariable("EQLPATHFINDER_SELFTEST_USAGE")! : "no").Replace("__HOLD__", SelfTestHold ? "yes" : "no"));
        core.Navigate(WebViewPolicy.AppUrl("welcome.html"));
    }

    /// <summary>
    /// Developer check (EQLPATHFINDER_SELFTEST=1 with EQLPATHFINDER_DATA): clicks through the whole tour like a new user,
    /// adding one Berserker reincarnation, then starts tracking. EQLPATHFINDER_SELFTEST_HOLD=1 holds the character's first log file open in this process (point the copy's LogsDir at a copy of the logs), so the read fails as "in use": the script checks the card and Start tracking anyway, and App's re-read fails the same way. EQLPATHFINDER_SELFTEST_USAGE=yes|quit answers the Usage step Yes, or stops on it unanswered (No otherwise). App checks the result and writes selftest.json.
    /// </summary>
    internal static bool SelfTestHold => AppSettings.IsolatedDataDir != null && Environment.GetEnvironmentVariable("EQLPATHFINDER_SELFTEST_HOLD") == "1";
    private static FileStream? _held;

    private const string SelfTestScript = """
        (async () => {
          const wait = ms => new Promise(r => setTimeout(r, ms));
          const until = async (f, t = 180000) => { const s = Date.now(); while (!f()) { if (Date.now() - s > t) throw new Error('timeout'); await wait(200); } };
          const next = () => document.querySelector('#next').click();
          await until(() => chars && chars.characters.length && chars.selected);
          next(); await wait(300);                       // Welcome -> Usage
          if ('__USAGE__' === 'quit') return;               // stays on step 2, unanswered: the developer closes the window
          document.querySelector('[data-usage=__USAGE__]').click(); await wait(300);
          next(); await wait(300);                       // Usage (No) -> Your log
          next(); await wait(300);                       // Use <character>: starts reading -> Reincarnations
          if ('__HOLD__' === 'yes') {                       // the log is held open: the failed card, then Start tracking anyway
            await until(() => read.failed);
            next(); await wait(300); next(); await wait(300); next(); await wait(300);   // Overlay, Together, Ready
            const t = document.querySelector('#readyBody').textContent;
            chrome.webview.postMessage({ type: 'selftest', value: JSON.stringify({ card: t.includes('Another program has') && t.includes('Try again'), button: document.querySelector('#next').textContent, enabled: !document.querySelector('#next').disabled }) });
            next();
            return;
          }
          await until(() => read.done);
          document.querySelector('[data-answer=yes]').click(); await wait(200);
          document.querySelector('[data-count="class:BER"].add').click(); await wait(1500);
          next(); await wait(200);                       // Overlay
          document.querySelector('[data-size=Compact]').click(); await wait(200);
          next(); await wait(200);                       // Together
          next(); await wait(200);                       // Ready
          await until(() => !document.querySelector('#next').disabled);
          next();                                        // Start tracking
        })();
        """;

    // ------------------------------------------------------------------ to the page

    private void Post(object o)
    {
        if (!_ready || Web.CoreWebView2 == null) return;
        try { Web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(o, PageJson.Options)); }
        catch (Exception ex) { AppSettings.LogError("welcome post", ex); }
    }

    /// <summary>While sharing is invite-only, the "Together" step asks for the code with the choice.</summary>
    private async Task SendShareConfigAsync()
    {
        if (_settings.ShareEnabled) return;
        if (await SharingService.RequiresCodeAsync(_settings) == true) Post(new { kind = "shareConfig", requireCode = true });
    }

    private void SendInit()
    {
        _ready = true;
        Post(new
        {
            kind = "init",
            mode = _mode.ToString().ToLowerInvariant(),
            version = _app.AppVersion,
            settings = new
            {
                overlaySize = _settings.Overlay(OverlayKinds.Crawl).Option("size", "Compact"),
                overlayVisible = _settings.Overlay(OverlayKinds.Crawl).Visible,
                beta = _settings.Beta,
                routes = RouteSwitch.On(_settings.Beta),
                shareEnabled = _settings.ShareEnabled
            },
            usage = _app.Usage?.Step(),
        });
        SendCharacters();
        _poll.Start();
        _ = SendShareConfigAsync();
        if (RouteSwitch.On(_settings.Beta)) SendTourRoutes();
        if (_mode == WelcomeMode.Tour && _svc != null) _ = SendRosterAsync(_svc);
    }

    /// <summary>The How you level step's numbers (a message of this window): the engine's solve of the three choices from the players who share, or none without their file.</summary>
    private void SendTourRoutes() => _ = Task.Run(() =>
    {
        var t = _app.TourRoutes();
        Dispatcher.BeginInvoke(() => Post(new
        {
            kind = "tourRoutes",
            to = t?.To,
            choices = t?.Choices.Select(c => new { choice = c.Choice, hours = c.Hours, t5 = c.T5 }).ToList(),
        }));
    });

    /// <summary>Which Usage answer is chosen (none while unanswered) and whether No's line deletes: the engine's rule, the page shows it.</summary>
    private void SendUsage() => Post(new { kind = "usage", usage = _app.Usage?.Step() });

    private void SendCharacters()
    {
        var dir = _dir.Trim();
        bool exists = dir.Length > 0 && Directory.Exists(dir);
        _chars = exists ? SafeFind(dir) : [];
        if (_mode == WelcomeMode.Tour) _chars = _chars.Where(c => c.Key.Equals(_selected, StringComparison.OrdinalIgnoreCase)).ToList();
        // Default to the character played most recently.
        if (_selected == null || !_chars.Any(c => c.Key.Equals(_selected, StringComparison.OrdinalIgnoreCase)))
            _selected = _chars.OrderByDescending(LastWrite).FirstOrDefault()?.Key;
        var now = DateTime.Now;
        Post(new
        {
            kind = "chars",
            logsDir = dir,
            dirOk = exists,
            gameRunning = GameWatcher.IsRunning(),
            selected = _selected,
            locked = _mode == WelcomeMode.Tour,
            characters = _chars.OrderByDescending(LastWrite).Select(c =>
            {
                var last = LastWrite(c);
                return new
                {
                    key = c.Key,
                    name = c.Name,
                    server = c.Server.Length > 0 ? char.ToUpperInvariant(c.Server[0]) + c.Server[1..] : "",
                    ageSeconds = last == DateTime.MinValue ? (double?)null : Math.Max(0, (now - last).TotalSeconds),
                    mb = Math.Round(c.Files.Sum(SafeLength) / 1e6, 1),
                    files = c.Files.Count,
                };
            }).ToList(),
        });
    }

    private static DateTime LastWrite(CharacterLogs c)
    {
        try { return File.Exists(c.LivePath) ? File.GetLastWriteTime(c.LivePath) : DateTime.MinValue; }
        catch (IOException) { return DateTime.MinValue; }
    }

    private static long SafeLength(string f) { try { return new FileInfo(f).Length; } catch (IOException) { return 0; } }

    private static IReadOnlyList<CharacterLogs> SafeFind(string dir)
    {
        try { return LogDiscovery.FindCharacters(dir); } catch (IOException) { return []; } catch (UnauthorizedAccessException) { return []; }
    }

    /// <summary>What the Reincarnations and Ready steps show of a history that was read.</summary>
    private sealed record RosterSummary(object Roster, int Visits, string Character);

    private static async Task<object> SummaryOf(TrackerService svc)
    {
        var data = await svc.Query(s => new { roster = s.RosterCounts(), visits = s.History(100_000).Count });
        return new RosterSummary(data.roster, data.visits, svc.Logs.Name);
    }

    /// <summary>The summary of a history already read (a second look at it, or the tour's): one outcome shape, whichever path.</summary>
    private async Task SendRosterAsync(TrackerService svc)
    {
        var outcome = await SetupRead.SummarizeAsync(svc, SummaryOf);
        if (svc != _svc) return;
        if (_mode != WelcomeMode.Tour) _outcome = outcome;
        PostOutcome(outcome);
    }

    /// <summary>The one place an outcome is posted and its exception logged: "import" for a read, "welcome roster" for a summary.</summary>
    private void PostOutcome(SetupOutcome o)
    {
        if (o.Fault != null) AppSettings.LogError(o.Read ? "welcome roster" : "import", o.Fault);
        var sum = o.Summary as RosterSummary;
        Post(new
        {
            kind = "imported",
            ok = o.Read && !o.SummaryFailed,
            read = o.Read,
            summaryFailed = o.SummaryFailed,
            cause = o.Cause.ToString(),
            canRetry = o.CanRetry,
            percent = o.Percent,
            error = o.Error,
            roster = sum?.Roster,
            visits = sum?.Visits ?? 0,
            character = sum?.Character,
        });
    }

    /// <summary>Two minutes without a new percent: the page says so and offers Start tracking anyway. Checked on the poll's tick.</summary>
    private void CheckStall()
    {
        bool stalled = _stall is { } st && _import is { IsCompleted: false } && st.Stalled;
        if (stalled == _stalledShown) return;
        _stalledShown = stalled;
        Post(new { kind = "stalled", stalled, percent = Math.Max(0, _lastPercent) });
    }

    private void SendReportText()
    {
        if (_svc == null) return;
        SetupStop? stop = _outcome switch
        {
            { Read: false } => SetupStop.ReadFailed,
            { SummaryFailed: true } => SetupStop.SummaryFailed,
            _ => _stalledShown ? SetupStop.Stalled : null,
        };
        if (stop == null) return;
        var c = _chars.FirstOrDefault(x => x.Key.Equals(_svc.Logs.Key, StringComparison.OrdinalIgnoreCase));
        string log;
        try
        {
            using var f = new FileStream(AppSettings.ErrorLogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var r = new StreamReader(f);
            log = r.ReadToEnd();
        }
        catch (Exception) { log = ""; }
        var os = Environment.OSVersion.Version;
        var facts = new SetupReportFacts(stop.Value, _outcome is { Read: false } o ? o.Percent : Math.Max(0, _lastPercent), _svc.Logs.Name, log, _setupStart,
            c?.Files.Count ?? 0, c == null ? 0 : Math.Round(c.Files.Sum(SafeLength) / 1e6, 1),
            $"{(os.Build >= 22000 ? "Windows 11" : "Windows 10")} ({os.Build})", (int)Math.Round(VisualTreeHelper.GetDpi(this).DpiScaleX * 100));
        Post(new { kind = "reportText", text = SetupReport.Text(facts) });
    }

    /// <summary>Sends the report as the player saw and edited it: once per setup, only while a failed, summary-failed or stalled outcome is showing.</summary>
    private async Task SendReportAsync(string text, string? contact)
    {
        bool showing = _outcome is { Read: false } or { SummaryFailed: true } || _stalledShown;
        if (_reportSent || _reportSending || !showing) return;
        _reportSending = true;
        try
        {
            if (text.Length > 4000) text = text[..4000];
            var reply = await new FeedbackClient(_settings, _app.AppVersion ?? "development").SendAsync("bug", text, contact, false, "welcome", "welcome");
            _reportSent = JsonSerializer.SerializeToElement(reply, PageJson.Options).TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.True;
            Post(reply);
        }
        catch (Exception ex)
        {
            AppSettings.LogError("welcome report", ex);
            Post(new { kind = "feedbackSent", from = "welcome", ok = false, error = "It didn't send (no connection?). Your text is still here; try again." });
        }
        finally { _reportSending = false; }
    }

    // ------------------------------------------------------------------ from the page

    private void OnMessage(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var m = doc.RootElement;
            if (m.ValueKind == JsonValueKind.String)
            {
                if (m.GetString() == "ready") SendInit();
                return;
            }
            switch (m.GetProperty("type").GetString())
            {
                case "browse": Browse(); break;
                case "select" when _mode != WelcomeMode.Tour:
                    _selected = m.GetProperty("key").GetString();
                    SendCharacters();
                    break;
                case "import": StartImport(); break;
                case "report": SendReportText(); break;
                case "selftest" when SelfTestHold: _app.SelfTestNote = m.GetProperty("value").GetString(); break;
                case "sendReport":
                    var rt = m.TryGetProperty("text", out var rtx) && rtx.ValueKind == JsonValueKind.String ? rtx.GetString() ?? "" : "";
                    var rc = m.TryGetProperty("contact", out var rcx) && rcx.ValueKind == JsonValueKind.String ? rcx.GetString() : null;
                    Dispatcher.BeginInvoke(async () => await SendReportAsync(rt, rc));
                    break;
                case "counts": SaveCounts(m.GetProperty("value")); break;
                case "countsReset": SaveCounts(null); break;
                case "setting":
                    var settingKey = m.GetProperty("key").GetString() ?? "";
                    if (settingKey == "routeChoice") _app.RouteKey = _svc?.Logs.Key ?? _selected;   // the character this tour is for (the tracked one wins in ApplySetting)
                    _app.ApplySetting(settingKey, m.GetProperty("value"));
                    if (settingKey == "usage") SendUsage();
                    break;
                // The Usage step's "See exactly what's sent": the app's own preview, as Settings shows it. A message of this window, never core.js's.
                case "usagePreview": Post(new { kind = "usagePreview", text = _app.Usage?.PreviewText() ?? "" }); break;
                // The Usage step counts only while counts aren't off: a first run's is held, and kept only by a Yes.
                case "step" when m.TryGetProperty("key", out var uk) && uk.GetString() == "usage":
                    if (_app.Usage?.Start != EqlPathfinder.Engine.Usage.UsageStart.Off) UsageService.Metrics.Feature(UsagePrefix + "-usage");
                    break;
                case "copy":
                    try { Clipboard.SetText(m.GetProperty("value").GetString() ?? ""); } catch (Exception) { /* clipboard busy */ }
                    break;
                case "share": _app.ChooseSharing(m.TryGetProperty("code", out var sc) && sc.ValueKind == JsonValueKind.String ? sc.GetString() : null); break;
                // Usage counts: how far a setup or tour gets ("setup-log", "tour-share"…), its steps' own keys only.
                case "step" when m.TryGetProperty("key", out var sk) && sk.GetString() is "welcome" or "log" or "reinc" or "how" or "overlay" or "goal" or "share" or "ready":
                    UsageService.Metrics.Feature(UsagePrefix + "-" + sk.GetString());
                    if (sk.GetString() == "how" && RouteSwitch.On(_settings.Beta)) SendTourRoutes();   // the file may have arrived since the tour opened
                    break;
                case "finish":
                    UsageService.Metrics.Feature(UsagePrefix + "-done");
                    _howShown = m.TryGetProperty("how", out var how) && how.ValueKind == JsonValueKind.True;
                    Dispatcher.BeginInvoke(Finish);
                    break;
                case "changeCharacter":
                    // Deferred: closing this window inside WebView2's own callback isn't allowed.
                    Dispatcher.BeginInvoke(() => { Close(); _app.ChangeCharacter(); });
                    break;
                default: AppSettings.LogUnhandled("tour message", m.GetProperty("type").GetString()); break;
            }
        }
        catch (Exception ex) { AppSettings.LogError("welcome message", ex); }
    }

    private void Browse()
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Pick the EverQuest Legends folder (or its Logs folder)",
            InitialDirectory = Directory.Exists(_dir) ? _dir : null,
        };
        if (dlg.ShowDialog(this) != true) return;
        var logs = Path.Combine(dlg.FolderName, "Logs");
        _dir = Directory.Exists(logs) ? logs : dlg.FolderName;
        _selected = null;
        SendCharacters();
    }

    /// <summary>Reads the chosen character's history in the background while you go through the rest of the tour.</summary>
    private void StartImport()
    {
        if (_mode == WelcomeMode.Tour || _selected is not { } key) return;
        var c = _chars.FirstOrDefault(x => x.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
        if (c == null) return;
        if (SelfTestHold && _held == null)
        {
            // Only a log copy inside the isolated data folder is ever held: never a real EQ log.
            var iso = Path.GetFullPath(AppSettings.IsolatedDataDir!).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            if (Path.GetFullPath(c.Files[0]).StartsWith(iso, StringComparison.OrdinalIgnoreCase))
                _held = new FileStream(c.Files[0], FileMode.Open, FileAccess.Read, FileShare.None);
            else
                _app.SelfTestNote = "FAIL: hold needs a log copy inside the data folder";
        }
        TrackerService svc;
        if (_svc != null && _svc.Logs.Key.Equals(key, StringComparison.OrdinalIgnoreCase) && _import != null)
        {
            // Same character as before (you went back and forward again, or Try again): a running read stays, a read one is shown again.
            if (!_import.IsCompleted) return;
            if (_outcome is { Read: true }) { _ = SendRosterAsync(_svc); return; }
            svc = _svc;   // ended without being read: a new read on the same service (it resets at its start)
        }
        else
        {
            CancelImport();
            _options.EnteredCounts = _settings.CountsFor(key);
            svc = _svc = new TrackerService(_store, c, _options);
        }
        _outcome = null;
        var cts = _importCts = new CancellationTokenSource();
        var stall = _stall = new ReadStall(TimeProvider.System);
        if (_stalledShown) { _stalledShown = false; Post(new { kind = "stalled", stalled = false, percent = 0 }); }
        _lastPercent = -1;
        var progress = new Progress<double>(p =>
        {
            stall.Moved(p);
            if ((int)p == _lastPercent) return;
            _lastPercent = (int)p;
            Post(new { kind = "progress", percent = p, character = c.Name });
        });
        var run = _import = SetupRead.RunAsync(svc, SummaryOf, progress, cts.Token);
        _ = run.ContinueWith(t => Dispatcher.BeginInvoke(() =>
        {
            stall.Finished();
            if (svc != _svc || run != _import) return;
            if (t.IsCanceled) return;   // closed or cancelled mid-read: nothing to tell
            if (t.IsFaulted) { AppSettings.LogError("import", t.Exception!.GetBaseException()); return; }
            _outcome = t.Result;
            PostOutcome(t.Result);
            CheckStall();
        }), TaskScheduler.Default);
    }

    private void CancelImport()
    {
        if (_svc == null || _mode == WelcomeMode.Tour) return;
        try
        {
            _importCts?.Cancel();
            _import?.Wait(TimeSpan.FromSeconds(5));
        }
        catch (AggregateException) { /* cancelled */ }
        _stall?.Finished();
        _svc.Dispose();
        _svc = null;
        _import = null;
        _outcome = null;
    }

    /// <summary>Your reincarnation totals so far ("class:WAR": 2), or null to go back to the log alone.</summary>
    private void SaveCounts(JsonElement? changes)
    {
        var key = _svc?.Logs.Key ?? _selected;
        if (key == null) return;
        var counts = _settings.CountsFor(key);
        if (changes is not { } ch) counts.Clear();
        else
            foreach (var p in ch.EnumerateObject())
                counts[p.Name] = new EnteredCount(Math.Clamp(p.Value.GetInt32(), 0, 99), DateTime.Now);
        _app.SaveCounts(key, counts, _svc);
        if (_svc != null && (_mode == WelcomeMode.Tour || _outcome is { Read: true })) _ = SendRosterAsync(_svc);
    }

    /// <summary>Home's one-time notices the tour itself tells (web/js/notices.js): someone who went through it doesn't get them again.</summary>
    private static readonly string[] ToldByTour = ["usage-counts"];
    private const string HowYouLevelNotice = "how-you-level";
    private bool _howShown;   // the page's flow had the How you level step (a beta player's tour)

    /// <summary>
    /// What finishing the tour leaves in the settings: the tour seen, the notices it told, and no sharing card on Home.
    /// <see cref="Finish"/> runs it, and so does the --snapshot preview, whose pages are those of a new player who took
    /// the tour: a list of its own there would miss the next notice the tour tells.
    /// </summary>
    internal static void MarkTourFinished(AppSettings settings, bool howYouLevelShown = false)
    {
        settings.WelcomeSeen = TourVersion;
        foreach (var id in ToldByTour) if (!settings.NoticesSeen.Contains(id)) settings.NoticesSeen.Add(id);
        // The How you level step shows to beta players only: the ones it showed to don't get Home's notice for it, the others get it on their first beta Home.
        if (howYouLevelShown && !settings.NoticesSeen.Contains(HowYouLevelNotice)) settings.NoticesSeen.Add(HowYouLevelNotice);
        settings.ShareIntroSeen = true;   // the tour asked about sharing and the beta: no Home card
    }

    private async void Finish()
    {
        MarkTourFinished(_settings, _howShown);
        if (_mode == WelcomeMode.Tour)
        {
            _settings.Save();
            _finished = true;
            Close();
            return;
        }
        if (_svc == null || _import == null) return;
        var run = _import;
        // A read that's running and moving isn't left; one that's stalled is stopped, and one that ended unread is handed over as it is.
        // Tracking then reads the history again (HasHistory is false), and tells the player so.
        if (!run.IsCompleted)
        {
            if (!(_stall?.Stalled ?? false)) return;
            _importCts?.Cancel();
            await Task.WhenAny(run, Task.Delay(TimeSpan.FromSeconds(5)));
        }
        _stall?.Finished();
        _settings.LogsDir = _dir.Trim();
        _settings.Character = _svc.Logs.Key;
        Service = _svc;
        _finished = true;
        DialogResult = true;
    }

    private void OnClosing()
    {
        _poll.Stop();
        // Leaving setup without finishing: stop reading and let go of the half-read character.
        if (!_finished && _mode != WelcomeMode.Tour) CancelImport();
        if (_mode == WelcomeMode.Tour && !_finished)
        {
            _settings.WelcomeSeen = TourVersion;
            _settings.ShareIntroSeen = true;   // the tour asked about sharing and the beta: no Home card
            _settings.Save();
        }
    }
}
