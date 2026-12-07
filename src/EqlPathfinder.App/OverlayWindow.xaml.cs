using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.App;

/// <summary>
/// The in-game meter. Each row is this crawl as a bar with a white tick for your usual in the same place at a
/// similar level, so a short bar says why you're slow without a sentence to read. Compact: the main rows and level;
/// Standard adds kills and XP per kill and a one-line why; Detailed adds the session and the last crawls.
/// Between crawls it shows how the last one ranked and where to go next.
/// </summary>
public partial class OverlayWindow : Window
{
    private static readonly CultureInfo CI = CultureInfo.InvariantCulture;
    private readonly AppSettings _settings;
    private readonly DispatcherTimer _bannerTimer;
    private LiveSnapshot? _last;

    /// <summary>EverQuest is running but its log isn't being written: say so instead of waiting silently.</summary>
    public bool LogOff { get; set; }

    private static readonly Brush Text = Frozen("#ECE7DA"), Muted = Frozen("#A9B1BA"), Dim = Frozen("#8D959E"),
        Gold = Frozen("#F0C860"), GoldSoft = Frozen("#8CF0C860"), Good = Frozen("#CC8FD18F"), GoodText = Frozen("#8FD18F"),
        Amber = Frozen("#D9B86A"), Warn = Frozen("#E8907E"), WarnText = Frozen("#E8A596"), Neutral = Frozen("#7D8894"), XpBlue = Frozen("#A9C4E8");

    public OverlayWindow(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;
        Chrome = new OverlayChrome(this, settings, OverlayKinds.Crawl, Root);
        ApplySize();
        MouseLeftButtonDown += (_, e) =>
        {
            if (e.ClickCount == 2) { CycleSize(); return; }
            Chrome.Drag();
        };
        MouseRightButtonUp += (_, _) => BuildMenu().IsOpen = true;
        _bannerTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(25) };
        _bannerTimer.Tick += (_, _) => { DropBanner.Visibility = Visibility.Collapsed; _bannerTimer.Stop(); };
    }

    /// <summary>Place, lock, background, menu and arranging: what every overlay shares.</summary>
    internal OverlayChrome Chrome { get; }

    // ------------------------------------------------------------------ settings

    /// <summary>Compact, Standard or Detailed.</summary>
    private string Size => Chrome.Prefs.Option("size", "Compact");

    private void CycleSize() => ((App)Application.Current).SetOverlayOption(OverlayKinds.Crawl, "size", Size == "Compact" ? "Standard" : "Compact");

    internal void ApplySize()
    {
        DetailedPanel.Visibility = Size == "Detailed" ? Visibility.Visible : Visibility.Collapsed;
        if (_last != null) Update(_last);
    }

    private ContextMenu BuildMenu()
    {
        var app = (App)Application.Current;
        var size = new MenuItem { Header = "Size" };
        foreach (var s in new[] { "Compact", "Standard", "Detailed" })
            size.Items.Add(OverlayChrome.Item(s, () => app.SetOverlayOption(OverlayKinds.Crawl, "size", s), Size == s));
        var mode = new MenuItem { Header = "Mode" };
        string current = Chrome.Prefs.Option("mode", "Auto");
        foreach (var (s, label) in new[] { ("Auto", "Auto (leveling below the cap, farming at it)"), ("Leveling", "Leveling"), ("Farming", "Farming") })
            mode.Items.Add(OverlayChrome.Item(label, () => app.SetOverlayOption(OverlayKinds.Crawl, "mode", s), current == s));
        return Chrome.Menu(size, mode);
    }

    // ------------------------------------------------------------------ drawing

    private readonly List<HighTierDrop> _drops = new();

    /// <summary>
    /// Calls out a drop above Major. Drops that arrive while the banner is up (a Reward Chest often gives several at once)
    /// join it, best first, instead of replacing it. The words and the Major-eq are the engine's (<see cref="EqlPathfinder.Engine.Analysis.DropBanner"/>).
    /// </summary>
    public void ShowDrop(HighTierDrop d, double fragValue)
    {
        if (DropBanner.Visibility != Visibility.Visible) _drops.Clear();
        _drops.Add(d);
        var words = EqlPathfinder.Engine.Analysis.DropBanner.Of(_drops, fragValue);
        DropTitle.Text = words.Title;
        DropDetail.Text = words.Detail;
        DropBanner.Visibility = Visibility.Visible;
        _bannerTimer.Stop();
        _bannerTimer.Start();
    }

    public void Update(LiveSnapshot s)
    {
        _last = s;
        bool farming = s.Mode == "farming";
        bool compact = Size == "Compact";
        Rows.Children.Clear();
        Note.Text = "";
        Note.Foreground = Dim;
        PenaltyLine.Visibility = Visibility.Collapsed;
        Footer.Visibility = Visibility.Visible;
        FootBar.Visibility = Visibility.Visible;

        var c = s.Current;
        if (LogOff && !s.Importing)
        {
            DrawMessage("Your log is off", "", "", s, farming, compact);
            Note.Text = "In EverQuest, type /log on. It stays on, and Pathfinder picks it up right away.";
            Note.Foreground = WarnText;
            // The level and ETA are from before the log went quiet: don't show them as current.
            Footer.Visibility = Visibility.Collapsed;
            FootBar.Visibility = Visibility.Collapsed;
        }
        else if (s.Importing) DrawMessage("Reading your logs", $"{s.ImportPercent:0}%", "Pathfinder reads your history once, then follows the log live.", s, farming, compact);
        else if (c != null && c.State != "finished") DrawCrawl(s, c, farming, compact);
        else if (s.Next is { Last: not null } next) DrawDone(s, next, farming, compact);
        else if (c != null) DrawCrawl(s, c, farming, compact);
        else if (OverlayRows.Waiting(s.Ahead) is { } w)
        {
            DrawMessage(w.Place, w.Right, (w.Why is { Length: > 0 } why ? char.ToUpperInvariant(why[0]) + why[1..] + ". " : "") + "Measuring starts at your first kill.", s, farming, compact);   // the route's first place, from the one answer Home and Ask read
            if (!compact && w.Then != null) Rows.Children.Add(new TextBlock { Text = w.Then, FontSize = 11.5, Foreground = Muted, Margin = new Thickness(0, 3, 0, 0), TextWrapping = TextWrapping.Wrap });
        }
        else DrawMessage("Waiting for your first kill", LogStatus(s),
            "Measuring starts at your first kill.", s, farming, compact);

        // From the inlines, not Text: a note built of coloured runs (RunNote's no-usual one) leaves Text empty, and was never shown.
        Note.Visibility = Note.Inlines.OfType<Run>().Any(r => r.Text.Length > 0) ? Visibility.Visible : Visibility.Collapsed;
        if (DetailedPanel.Visibility == Visibility.Visible) DrawDetailed(s, farming);
    }

    private void DrawMessage(string head, string right, string note, LiveSnapshot s, bool farming, bool compact)
    {
        HeadZone.Text = head;
        Right((right, Muted));
        Note.Text = compact ? "" : note;
        if (farming || s.Level == null && !s.NotKnown) Footer.Visibility = Visibility.Collapsed;
        else LevelFooter(s, compact, null);
    }

    private void DrawCrawl(LiveSnapshot s, VisitStats c, bool farming, bool compact)
    {
        HeadZone.Text = s.Try != null && !farming && !s.NotKnown ? DoneZone(c.BaseZone, c.Difficulty) : Zone(c.BaseZone, c.Difficulty, c.OpenWorld);
        if (s.Try != null && !farming && !s.NotKnown)
            HeadZone.Inlines.Add(new Run(c.LevelStart is { } ls && s.Level is { } lvNow && lvNow > ls ? $" · {ls}–{lvNow}" : "") { Foreground = Text, FontSize = 14 });   // the "a try" tag rides on the right with the time, where a long place name can't trim it
        // On an unmet loadout no verdict judges the crawl: another loadout's usual would mislead.
        var unmet = s.NotKnown;
        var p = s.Pace;   // the engine leaves it null on a loadout not known
        // What was played decides the rows, decided once for both cards (OverlayRows): farming and grouped by Major-eq/h, leveling by levels/h (docs/pace.md).
        var fm = p?.Farm;
        var plan = OverlayRows.Plan(farming, p?.Kind, fm);
        bool byMotes = plan.ByMotes;
        var run = byMotes ? null : p?.Run;
        // The XP penalty on its own line, as players say it ("+20% XP to level": a bigger bar, not less XP a kill): the ticks below are for this trio's XP.
        if (!compact) ShowPenalty(run?.XpMultiplier ?? p?.Levels?.Pace.XpMultiplier);
        // One judge for every tick, bar colour, and word on the card: RunPace for leveling, FarmPace for farming/grouped.
        // and grouped play, each with its own band. A raid, or a visit whose level isn't known, has no judge: values and no ticks.
        bool raid = plan.Raid;
        string verdict = raid ? "" : fm?.Verdict ?? run?.Verdict ?? "";
        bool tryHere = s.Try != null && !farming && !unmet;   // a try's crawl: nothing judges it (docs/specs/routes-explore.md)
        bool none = verdict == "none" || tryHere;
        bool usual = !tryHere && verdict is not ("" or "none");   // a usual to tick against

        // The rows, what is being played first. Compact shows only that one.
        // The engine assigns each row's tone from its verdict; the overlay only draws it. A raid has no judge.
        var t5Tone = raid || tryHere ? Tone.None : fm?.Tone ?? Tone.None;
        double? Tick(double? x) => usual ? x : null;
        bool levelsToo = plan.LevelsToo;
        // Every crawl below the cap is judged by levels/h: its tick, tone and word are the engine's.
        var lj = (levelsToo || !byMotes && !raid) && !tryHere && !unmet ? OverlayRows.Levels(c.LevelsPerHour, levelsToo ? p?.Levels?.Pace : run, s.OnRoute) : null;
        var lv = lj != null ? new Metric("Levels/h", c.LevelsPerHour, lj.Tick, "0.0", null, lj.Tone, lj.Word) { WordBrush = WordOf(lj.Tone) }
            : new Metric("Levels/h", c.LevelsPerHour, Tick(run?.ExpectedLevelsPerHour), "0.0", null);
        var t5 = new Metric("Major-eq/h", fm != null && !raid ? fm.T5PerHour : c.T5PerHour, Tick(fm?.Usual ?? run?.UsualT5PerHour), "0", Gold, t5Tone);
        var kills = new Metric("Kills/min", c.KillsPerMinute, Tick(fm?.UsualKillsPerMinute), "0.0", null);
        var rows = plan.Crawl.Select(r => r switch { OverlayRow.Levels => lv, OverlayRow.T5 => t5, _ => kills }).ToArray();   // layout: the engine's order, drawn

        // Each row says its own word (docs/specs/overlay-crawl-card.md); the header keeps the clock, and the state of a paused crawl.
        if (fm != null && !raid && !unmet && !tryHere) t5 = t5 with { Word = FarmWord(fm).Item1, WordBrush = FarmWord(fm).Item2 };
        rows = rows.Select(m => m.Label == "Major-eq/h" ? t5 : m).ToArray();   // layout: the Major-eq/h row carries its word
        Right(tryHere ? ("a try", Text) : ("", Text), (Dur(c.Minutes), Muted), c.State == "paused" ? ("outside · can resume", Warn) : ("", Dim));   // a try has no usual: the foot says so

        // Rows with nothing on either side (no rate yet, no usual) are left out, all but the lead; below the cap both judged rows stay.
        var shown = rows.Where((m, i) => OverlayRows.Shows(i, plan.Crawl[i], levelsToo, m.Now, m.Usual));   // layout: the engine says which
        foreach (var m in compact ? rows.Take(levelsToo ? 2 : 1) : shown)
            Row(m.Label, m.Now, m.Usual, m.Format, m.Value, m.Tone, dashed: unmet || (lj != null && m.Label == "Levels/h" ? !lj.Judged : none), word: compact ? "" : m.Word ?? "", wordBrush: m.WordBrush);
        if (!compact && lj != null && run != null && OverlayRows.Why(run, lj) is { } why)
            Rows.Children.Add(new TextBlock { Text = why, FontSize = 11, Foreground = WarnText, Margin = new Thickness(0, 2, 0, 0), TextWrapping = TextWrapping.Wrap });
        if (farming)
        {
            var drops = s.CrawlHighTier;
            FootBar.Visibility = Visibility.Collapsed;
            FootLeft.Inlines.Clear();
            if (drops.Count > 0)
            {
                FootLeft.Inlines.Add(new Run($"★ {drops.Sum(d => d.Count)} ") { Foreground = Gold });
                FootLeft.Inlines.Add(new Run("above Major: " + string.Join(", ", drops.Take(3).Select(d => (d.Kind == LootKind.Fragment ? "Fragment of " : "") + d.Tier)))
                { Foreground = Muted, FontWeight = FontWeights.Normal });
            }
            else FootLeft.Inlines.Add(new Run("nothing above Major yet") { Foreground = Dim, FontWeight = FontWeights.Normal });
            FootRight.Text = c.ChestT5 > 0 ? $"chest {c.ChestT5:0.#}" : "";
        }
        else LevelFooter(s, compact, run?.XpMultiplier ?? p?.Levels?.Pace.XpMultiplier);

        // One line of why, only when it helps.
        if (unmet) { Note.Text = compact ? "" : UnmetNote(s); Note.Foreground = Dim; }
        else if (tryHere) { Note.Text = compact ? "" : s.Try!.Foot; Note.Foreground = Dim; }
        else if (raid || p == null) Note.Text = "";
        else if (run != null) RunNote(run, p.Place, c, s.Level, compact, OverlayRows.WithCompletion(OverlayRows.Foot(lj, null), lj, c.Difficulty != null && !c.Completed));
        else if (OverlayRows.Foot(lj, fm) is { } foot) Note.Text = compact ? "" : foot;
        else if (fm != null)
        {
            Note.Text = compact ? "" : Rates.Early(c.Completed, c.Kills) ? NoRateNote(c, true)
                : fm.Verdict is "early" or "none" ? FarmPace.NoUsualNote(fm.Runs, fm.Levels)
                : $"Against your usual here: {fm.Basis}, {fm.Runs} visits.";
            Note.Foreground = Dim;
        }
    }
    /// <summary>Major-eq/h's verdict in a word, with its colour.</summary>
    private static (string, Brush) FarmWord(FarmPace fm) => fm.Verdict switch
    {
        "more" => ($"{fm.Pct!.Value * 100:0}% more", GoodText),
        "less" => ($"{-fm.Pct!.Value * 100:0}% less", Warn),
        "usual" => ("usual", GoodText),
        "early" => ("warming up", Dim),
        _ => ("no usual yet", Dim),
    };

    private void DrawDone(LiveSnapshot s, NextStep next, bool farming, bool compact)
    {
        var last = next.Last!;
        HeadZone.Inlines.Clear();
        if (last.OpenWorld) HeadZone.Inlines.Add(new Run($"Left {Zone(last.BaseZone, last.Difficulty, true, 14)}"));   // the open world is never "completed"
        else
        {
            HeadZone.Inlines.Add(new Run("✓ ") { Foreground = GoodText });
            HeadZone.Inlines.Add(new Run($"{DoneZone(last.BaseZone, last.Difficulty)} done"));
        }
        var plan = OverlayRows.Plan(farming, next.LastKind, next.LastFarm);
        bool byMotes = plan.ByMotes;
        var lp = byMotes ? null : next.LastPace;
        if (!compact) ShowPenalty(lp?.XpMultiplier ?? next.LastLevels?.Pace.XpMultiplier);
        // One word for the row (VisitStats.Gain), shared with History: "estimate" is ≈, "ding" adds the bar after the levels.
        bool estimate = last.Gain == "estimate", dings = last.Gain == "ding";
        string BarPct() => last.CapBar is > 0 and < 0.5 ? "<1" : last.CapBar.ToString("0", CI);
        string barNo = (last.RewardEstimated ? "≈ " : "") + "+" + BarPct() + "%";
        int capLevel = (dings ? last.LevelEnd : last.LevelStart) ?? 0;
        Right(byMotes ? ($"{last.T5:0.#} Major-eq", Gold)
            : last.OpenWorld ? ($"{last.ActiveMinutes:0} min", Text)   // the head's room goes to "Left <place> (open world)": the levels ride on a line below
            : ($"{(estimate ? "≈ " : "")}+{last.LevelsGained:0.00} levels" + (dings && !last.OpenWorld ? $" {barNo} bar" : "") + (lp != null ? $" · {last.ActiveMinutes:0} min" : ""), Text));
        string at = last.LevelStart is { } l0 ? $" at {l0}" : "";
        TextBlock Line(string text, Brush brush, double size = 11) => new()
        {
            Text = text,
            FontSize = size,
            Foreground = brush,
            Margin = new Thickness(0, 2, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        };
        if (!compact)
        {
            if (last.OpenWorld) Rows.Children.Add(Line($"+{last.LevelsGained:0.00} levels in {last.ActiveMinutes:0} active min", Text, 12.5));
            double? rate = byMotes ? next.LastFarm?.T5PerHour ?? last.T5PerHour : last.LevelsPerHour;
            // Leveling: split kill levels/h as kills/min * 60 * XP/kill / 100 when every kill's XP is known (docs/pace.md).
            if (lp != null && last.KillLevelsPerHour is { } klh && last.XpPerKill is { } perKill && last.KillsPerMinute is { } kpm)
            {
                Rows.Children.Add(Line($"{klh.ToString("0.0", CI)} levels/h from kills = {kpm.ToString("0.0", CI)} kills/min × 60 × {perKill.ToString("0.00", CI)}% of a level", Text, 12.5));
                if (dings && rate is { } toDing && last.DingMinutes is { } dm) Rows.Children.Add(Line($"{toDing.ToString("0.0", CI)} levels/h to the ding, in {dm:0} active min", Dim, 10.5));
                else if (last.RewardLevels > 0 && rate is { } whole)
                    Rows.Children.Add(Line(estimate ? $"≈{whole.ToString("0.0", CI)} levels/h with the completion XP, estimated until your next ding" : $"{whole.ToString("0.0", CI)} levels/h with the crawl's completion XP", Dim, 10.5));
            }
            else if (!(byMotes && plan.Done.Contains(OverlayRow.Levels)))
                Row(byMotes ? "Major-eq/h" : "Levels/h", rate, lp != null ? null : next.LastFarm?.Usual, byMotes ? "0" : "0.0", byMotes ? Gold : null, byMotes && lp == null ? next.LastFarm?.Tone ?? Tone.None : Tone.None, s.NotKnown, estimate && !byMotes ? "≈" : "");
            // A visit that dings the cap: its rate up to the ding, whatever draws the row above (that one counts the whole visit's levels).
            void DingLine()
            {
                if (lp == null && dings && last.LevelsPerHour is { } toDing2 && last.DingMinutes is { } dm2)
                    Rows.Children.Add(Line($"{toDing2.ToString("0.0", CI)} levels/h to the ding, in {dm2:0} active min", Dim, 10.5));
            }
            if (!byMotes) DingLine();
            if (estimate && lp == null && !byMotes && rate != null) Rows.Children.Add(Line("≈ includes the completion XP, estimated until your next ding", Dim, 10.5));
            // Below the cap a crawl judged by Major-eq/h shows Levels/h too, each row with its own verdict and word (the engine's order).
            bool both = byMotes && plan.Done.Contains(OverlayRow.Levels);
            if (both)
            {
                var lj = s.NotKnown ? null : OverlayRows.Levels(last.LevelsPerHour, next.LastLevels?.Pace, next.OnRoute);
                var (t5Word, t5Brush) = !s.NotKnown && next.LastFarm is { } lfw ? FarmWord(lfw) : ("", Dim);
                foreach (var r in plan.Done)
                {
                    if (r == OverlayRow.Levels)
                    {
                        Row("Levels/h", last.LevelsPerHour, lj?.Tick, "0.0", null, lj?.Tone ?? Tone.None, dashed: s.NotKnown || !(lj?.Judged ?? false), mark: estimate ? "≈" : "", word: lj?.Word ?? "", wordBrush: WordOf(lj?.Tone ?? Tone.None));
                        DingLine();
                    }
                    else Row("Major-eq/h", rate, next.LastFarm?.Usual, "0", Gold, next.LastFarm?.Tone ?? Tone.None, s.NotKnown, "", t5Word, t5Brush);
                }
                if (OverlayRows.Foot(lj, next.LastFarm) is { } doneFoot) Rows.Children.Add(Line(doneFoot, Dim, 10.5));
            }
            if (next.LastKind == VisitKinds.Raid) Rows.Children.Add(Line(next.LastBoss != null ? $"{next.LastBoss} killed" : "No boss kill", next.LastBoss != null ? GoodText : Dim));
            else if (!both && next.LastFarm is { Verdict: "more" or "less" or "usual" } lf)
                Rows.Children.Add(Line(lf.Verdict == "usual" ? $"Usual Major-eq/h: {(lf.T5PerHour ?? 0).ToString("0", CI)} against {lf.Usual!.Value.ToString("0", CI)}{at}" : $"{Math.Abs(lf.Pct!.Value) * 100:0}% {(lf.Verdict == "more" ? "more" : "less")} Major-eq/h than your usual{(last.AtCap ? at : "")} ({lf.Basis})", lf.Verdict == "less" ? WarnText : GoodText));
            if (lp != null)
            {
                string Kpm(double? x) => (x ?? 0).ToString("0.0", CI);
                var (text, brush) = lp.Verdict switch
                {
                    "slow" => ($"{(1 - lp.KillSpeed!.Value) * 100:0}% slow: {Kpm(lp.KillsPerMinute)} kills a minute, your usual {Kpm(lp.UsualKillsPerMinute)}", WarnText),
                    "fast" => ($"{(lp.KillSpeed!.Value - 1) * 100:0}% fast: {Kpm(lp.KillsPerMinute)} kills a minute, your usual {Kpm(lp.UsualKillsPerMinute)}", GoodText),
                    "pace" => ("On pace" + lp.Xp switch { "normal" => $" · XP per kill normal here{at}", "low" => $" · XP per kill low for here{at}", _ => "" }, GoodText),
                    // A usual, but too little of this crawl to judge (left before the rate rule's kills): never "3 of 3".
                    "early" => ($"No verdict: the rate starts at {Rates.MinKills} kills, and this crawl had {last.Kills}", Dim),
                    _ => (RunPace.NoUsualNote(lp.Runs, last.LevelStart) + (lp.Others is { } o
                        ? $" · players here {o.KillsPerMinute.ToString("0.0", CI)} kills a minute, {o.LevelsPerHour.ToString("0.0", CI)} levels/h" : ""), Dim),
                };
                Rows.Children.Add(Line(text, brush));
                if (next.LastPlace is { } pl)
                    Rows.Children.Add(Line($"{(pl.Kind == "fading" ? "Fading · " : "")}{pl.Better} levels faster: {pl.BetterLevelsPerHour.ToString("0.0", CI)} levels/h{at}", Amber));
            }
            else if (next.Place is { } place && next.Of is { } of)
                Rows.Children.Add(new TextBlock
                {
                    Text = $"#{place} of your {of} {Zone(last.BaseZone, last.Difficulty)} visits like this one",
                    FontSize = 11,
                    Foreground = Dim,
                    Margin = new Thickness(0, 2, 0, 0),
                });
            // The bar filled at the cap is kept for the next cap, unless this trio reincarnates first (the done card never says "lost": that
            // comes after it). Under the verdict, so each bar keeps its verdict beneath it.
            if ((dings || last.Gain is "bar") && last.CapBar > 0)
                Rows.Children.Add(Line($"{barNo} of {capLevel}'s bar{(dings ? " after it" : "")}, kept for {capLevel + 1}{(s.CapNotOwned is { } buy ? $" if you buy {buy}," : "")} unless this trio reincarnates", Dim, 10.5));
        }
        if (s.NotKnown && s.Level == null) Rows.Children.Add(Line("Type /who in game for where to go next.", Dim));
        else if (next.Options.Count > 0)
        {
            // Ranked by what you are doing: Major-eq an hour when farming, levels an hour when leveling.
            var (unit, format) = byMotes ? ("Major-eq/h", "0") : ("Levels/h", "0.0");
            double Val(NextOption o) => unit == "Major-eq/h" ? o.T5PerHour : o.LevelsPerHour;
            // Leveling numbers are for this trio's XP: say so, as players say it.
            string? xpNote = !byMotes && unit == "Levels/h" && !s.NotKnown ? OverlayRows.Penalty(lp?.XpMultiplier) : null;
            Rows.Children.Add(new TextBlock
            {
                Text = OverlayRows.NextHeading(next.OnRoute, unit, xpNote),
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Muted,
                Margin = new Thickness(0, compact ? 4 : 7, 0, 1),
                TextWrapping = TextWrapping.Wrap,   // a forecast from Ask's tables, not a verdict
            });
            double max = next.Options.Max(Val);
            int i = 0;
            foreach (var o in next.Options.Take(compact ? 1 : 3))
            {
                double v = Val(o);
                string label = o.FromLevel is { } from ? $"{o.Label} {from}+" : o.Label + (o.Again ? " again" : "");
                if (next.OnRoute)
                {
                    // The route's own legs, as routes-design draws them: place, then its levels and minutes a level; no bars, so no number without its unit.
                    var leg = new TextBlock { FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) };
                    if (i > 0) leg.Inlines.Add(new Run("then ") { Foreground = Muted });
                    leg.Inlines.Add(new Run(label) { Foreground = Text, FontWeight = i == 0 ? FontWeights.SemiBold : FontWeights.Normal });
                    if (o.Note != null) leg.Inlines.Add(new Run((o.Note.StartsWith('◆') ? " " : " · ") + o.Note) { Foreground = Muted });
                    Rows.Children.Add(leg);
                    i++;
                    continue;
                }
                AddRow(label, v.ToString(format, CI), i == 0 ? Text : Muted, max > 0 ? v / max * 0.8 : 0, double.NaN,
                    i == 0 ? Gold : GoldSoft, 128);
                if (o.Note != null) Rows.Children.Add(Line(o.Note, Dim, 10.5));
                i++;
            }
            // The crawl's own place check (as of its start) found a faster place that was not clearly faster: say why nothing is flagged.
            string lastLabel = Zone(last.BaseZone, last.Difficulty);
            if (!compact && lp != null && next.LastPlace == null && next.LastNotClear is { } notClear)
                Rows.Children.Add(Line($"{notClear} isn't clearly faster than {lastLabel}{at} (within a run's normal swing), so no Fading.", Dim));
        }
        if (farming || s.Level == null && !s.NotKnown) Footer.Visibility = Visibility.Collapsed;
        else LevelFooter(s, compact, lp?.XpMultiplier ?? next.LastLevels?.Pace.XpMultiplier);
    }

    private static string UnmetNote(LiveSnapshot s) => s.Loadout!.State == "classes"
        ? $"You changed a class on loadout {s.Loadout.Slot}. Type /who once and your usual comes back."
        : $"Pathfinder hasn't met loadout {s.Loadout.Slot} yet. Type /who once and your usual comes back.";

    private void LevelFooter(LiveSnapshot s, bool compact, double? xpMultiplier)
    {
        FootLeft.Inlines.Clear();
        if (s.Level == null && s.NotKnown)
        {
            FootLeft.Inlines.Add(new Run("—"));
            FootBar.Set(0, double.NaN, Gold);
            FootRight.Text = "level after a /who";
            return;
        }
        FootLeft.Inlines.Add(new Run(s.Level?.ToString() ?? "—"));
        double pct = s.LevelPercent ?? 0;
        FootBar.Set(pct / 100, double.NaN, Gold);
        FootRight.Text = OverlayRows.LevelRow(s.NextLevelMinutes is { } m ? (int)Math.Round(m) : null, s.LevelPercent != null, s.Journey, s.OnRoute, compact, xpMultiplier, s.LevelEstimated, s.Current?.OpenWorld == true, s.TrioNow is { State: "unknown" }, s.LevelFloor && s.LevelPercent != null ? s.LevelPercent : null);
    }

    private void DrawDetailed(LiveSnapshot s, bool farming)
    {
        var ses = s.Session;
        if (ses.Visits > 0)
        {
            SesTitle.Text = $"SESSION · {ses.Visits} CRAWL{(ses.Visits > 1 ? "S" : "")} · {Zone(ses.Zone ?? "", ses.Difficulty).ToUpperInvariant()}";
            SesLine.Text = ses.Early
                ? (farming ? $"{ses.T5:0.#} Major-eq so far" : $"{ses.Kills} kills so far") + $" · the rate starts at {ses.RateFromKills} kills, or when a crawl is finished"
                : farming
                ? $"{ses.T5PerHourCrawl:0} Major-eq/h in crawls · {ses.T5PerHourWall:0} with resets · {ses.T5:0.#} total"
                : $"{ses.LevelsPerHourCrawl:0.0} levels/h in crawls · {ses.LevelsPerHourWall:0.0} with resets · {ses.Kills} kills";
        }
        else { SesTitle.Text = ""; SesLine.Text = ""; }   // no crawl in the session (an open-world visit isn't one): the two lines are hidden below
        SesTitle.Visibility = SesLine.Visibility = ses.Visits > 0 ? Visibility.Visible : Visibility.Collapsed;
        var hi = s.SessionHighTier.Take(4).Select(d => $"{(d.Kind == LootKind.Fragment ? "Fragment of " : "")}{d.Tier}{(d.Count > 1 ? $" ×{d.Count}" : "")}").ToList();
        HighLine.Text = hi.Count > 0 ? "★ above Major: " + string.Join(", ", hi) : "";
        HighLine.Visibility = hi.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        RecentRows.Children.Clear();
        var recent = s.Recent.Take(5).ToList();
        double max = recent.Count > 0 ? recent.Max(v => (farming ? v.T5PerHour : v.LevelsPerHour) ?? 0) : 0;
        foreach (var v in recent)
        {
            double? x = farming ? v.T5PerHour : v.LevelsPerHour;   // null: no rate yet, "—" and no bar
            // An open-world row keeps "(open world)" whole and its bar at least 40 px: the name is cut to what's left (MakeRow's tag).
            const string Tag = " (open world)";
            var place = Zone(v.BaseZone, v.Difficulty, v.OpenWorld);
            bool tagged = v.OpenWorld && place.EndsWith(Tag, StringComparison.Ordinal);
            RecentRows.Children.Add(MakeRow($"{v.Start:HH:mm} {(tagged ? place[..^Tag.Length] : place)}", x is { } xv ? xv.ToString(farming ? "0" : "0.0", CI) : "—", x == null ? Dim : Muted,
                max > 0 && x != null ? x.Value / max * 0.8 : 0, double.NaN, Neutral, tagged ? 0 : 140, 11.5, tag: tagged ? Tag : null));
        }
        if (recent.Count == 0) RecentRows.Children.Add(new TextBlock { Text = "Finished visits appear here.", FontSize = 11.5, Foreground = Dim });
    }

    // ------------------------------------------------------------------ pieces

    private sealed record Metric(string Label, double? Now, double? Usual, string Format, Brush? Value, Tone Tone = Tone.None, string? LevelsWord = null)
    {
        /// <summary>The row's own verdict word, drawn above its bar when two judges share the card.</summary>
        public string? Word { get; init; } = LevelsWord;
        public Brush? WordBrush { get; init; }
    }

    /// <summary>The leveling note (docs/pace.md): a clearly better place, or what the tick is (the foot). Why it's slow is the engine's Why, under the row.</summary>
    private void RunNote(RunPace r, PlaceCheck? place, VisitStats c, int? level, bool compact, string? foot)
    {
        string at = level is { } l ? $" at {l}" : "";
        if (r.Verdict == "early") { Note.Text = compact ? "" : Rates.Early(c.Completed, c.Kills) ? NoRateNote(c, false) : ""; return; }
        string? placeText = place == null ? null : $"{(place.Kind == "fading" ? "Fading · " : "")}{place.Better} levels faster: "
            + $"{place.BetterLevelsPerHour.ToString("0.0", CI)} levels/h{at}, here {place.LevelsPerHour.ToString("0.0", CI)}.";
        if (r.Verdict == "none" && !compact)
        {
            // No usual of your own, and maybe a clearly faster place: both say something, so both show.
            Note.Inlines.Clear();
            Note.Inlines.Add(new Run(RunPace.NoUsualNote(r.Runs, c.LevelStart ?? level) + "." + (r.Others is { } o
                ? $" Players here: {o.KillsPerMinute.ToString("0.0", CI)} kills a minute, {o.LevelsPerHour.ToString("0.0", CI)} levels/h ({o.Players} players)." : ""))
            { Foreground = Dim });
            if (placeText != null) Note.Inlines.Add(new Run(" " + placeText) { Foreground = Amber });
            return;
        }
        if (compact) { Note.Text = ""; return; }
        // A clearly better place sits beside the yardstick foot, never in its place.
        Note.Inlines.Clear();
        if (placeText != null) Note.Inlines.Add(new Run(placeText) { Foreground = Amber });
        if (foot != null) Note.Inlines.Add(new Run((placeText != null ? " " : "") + foot) { Foreground = Dim });
    }

    /// <summary>The note while the crawl has no rate: when it starts and what's in so far (the number comes from <see cref="Rates.MinKills"/>).</summary>
    private static string NoRateNote(VisitStats c, bool farming) =>
        $"The rate starts at {Rates.MinKills} kills: " + (farming ? $"{c.T5.ToString("0.#", CI)} Major-eq so far." : $"{c.Kills} so far.");

    /// <summary>A meter row: the bar is this crawl, scaled so your usual sits at 80% when you match it; its colour is the verdict's tone, grey with none.</summary>
    private static Brush WordOf(Tone t) => t switch { Tone.Good => GoodText, Tone.Warn => Warn, _ => Dim };

    private void ShowPenalty(double? xpMultiplier)
    {
        if (OverlayRows.Penalty(xpMultiplier) is not { } words) return;
        PenaltyLine.Text = words;
        PenaltyLine.Visibility = Visibility.Visible;
    }

    private void Row(string label, double? now, double? usual, string format, Brush? valueBrush = null, Tone tone = Tone.None, bool dashed = false, string mark = "", string word = "", Brush? wordBrush = null)
    {
        double top = Math.Max(now ?? 0, usual ?? now ?? 0) * 1.25;
        double fill = top > 0 ? (now ?? 0) / top : 0, tick = usual is > 0 && top > 0 ? usual.Value / top : double.NaN;
        Brush bar = tone switch { Tone.Good => Good, Tone.Warn => Warn, _ => Neutral }, value = valueBrush ?? (tone == Tone.Warn ? Warn : Text);
        // No rate yet (Rates): "—" in Dim, no bar, the usual's tick stays.
        if (now == null) value = Dim;
        if (word.Length == 0) { AddRow(label, now == null ? "—" : mark + now.Value.ToString(format, CI), value, fill, tick, bar, 74, dashed); return; }
        // Its own verdict in words above the bar, so two judged rows can sit on one card.
        var head = new Grid { Margin = new Thickness(0, 3, 0, 0) };
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(74) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.Children.Add(new TextBlock { Text = label, Foreground = Muted, FontSize = 12.5 });
        var val = new TextBlock { Text = now == null ? "—" : mark + now.Value.ToString(format, CI), Foreground = value, FontSize = 12.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Top };
        var wd = new TextBlock { Text = word, Foreground = wordBrush ?? Dim, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(10, 1, 0, 0) };
        Grid.SetColumn(val, 1);
        Grid.SetColumn(wd, 2);
        head.Children.Add(val);
        head.Children.Add(wd);
        var b = new MeterBar { Margin = new Thickness(0, 3, 0, 3), Dashed = dashed, Height = 6 };
        b.Set(fill, tick, bar);
        Rows.Children.Add(head);
        Rows.Children.Add(b);
    }

    private void AddRow(string label, string value, Brush valueBrush, double fill, double tick, Brush bar, double labelWidth, bool dashed = false) =>
        Rows.Children.Add(MakeRow(label, value, valueBrush, fill, tick, bar, labelWidth, 12.5, dashed));

    private static Grid MakeRow(string label, string value, Brush valueBrush, double fill, double tick, Brush bar, double labelWidth, double size, bool dashed = false, string? tag = null)
    {
        var g = new Grid { Height = 22 };
        // A tagged label takes what the bar's 48 px (40 and its margin) and the value leave; the tag stays whole, the name before it is cut.
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = tag != null ? new GridLength(1, GridUnitType.Star) : new GridLength(labelWidth) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = tag != null ? new GridLength(48) : new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(48) });
        if (tag != null) label = CutBeforeTag(label, tag, size, TaggedLabelPx);
        var l = new TextBlock { Text = label, Foreground = Muted, FontSize = size, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        var b = new MeterBar { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), Dashed = dashed };
        b.Set(fill, tick, bar);
        var v = new TextBlock { Text = value, Foreground = valueBrush, FontSize = size, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(b, 1);
        Grid.SetColumn(v, 2);
        g.Children.Add(l);
        g.Children.Add(b);
        g.Children.Add(v);
        return g;
    }

    /// <summary>What a tagged row's label may take (the card's row, less the bar's 48 and the value's 48): the name is cut to fit with the tag whole.</summary>
    private const double TaggedLabelPx = 149;

    private static string CutBeforeTag(string label, string tag, double size, double maxPx)
    {
        double Width(string s) => new FormattedText(s, CI, FlowDirection.LeftToRight, new Typeface("Segoe UI"), size, Brushes.White, 1.0).WidthIncludingTrailingWhitespace;
        return EqlPathfinder.Engine.Pages.LabelFit.CutBeforeTag(label, tag, Width, maxPx);
    }

    private void Right(params (string text, Brush brush)[] parts)
    {
        HeadRight.Inlines.Clear();
        foreach (var (text, brush) in parts.Where(p => p.text.Length > 0))
        {
            if (HeadRight.Inlines.Count > 0) HeadRight.Inlines.Add(new Run(" · ") { Foreground = Dim });
            HeadRight.Inlines.Add(new Run(text) { Foreground = brush });
        }
    }

    private static string LogStatus(LiveSnapshot s) =>
        s.LogTime is not { } lt ? "waiting for the log" : s.LogQuiet ? $"log quiet since {lt:HH:mm}" : $"● {lt:HH:mm}";

    /// <summary>The done card's header names the place short ("Mistmoore D4"), so a long header-right keeps room for "done".</summary>
    private static string DoneZone(string baseZone, int? d) =>
        Zone(System.Text.RegularExpressions.Regex.Replace(baseZone, @"^(?:The )?(?:Castle|Halls|Temple|Crypt|Tower|Caverns?|Lair|Ruins) of ", ""), d);

    /// <summary>A place's short name; the open world says so after it, and a long name is cut (maxName) so "(open world)" stays.</summary>
    private static string Zone(string baseZone, int? d, bool openWorld = false, int maxName = 0)
    {
        var name = baseZone.Length == 0 && openWorld ? "Unknown zone" : baseZone.StartsWith("The ", StringComparison.Ordinal) ? baseZone[4..] : baseZone;
        if (openWorld && maxName > 0 && name.Length > maxName) name = name[..(maxName - 1)] + "…";
        return name + (d is { } x ? $" D{x}" : "") + (openWorld && baseZone.Length > 0 ? " (open world)" : "");
    }

    private static string Dur(double minutes)
    {
        var t = TimeSpan.FromMinutes(Math.Max(0, minutes));
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes}:{t.Seconds:00}";
    }

    private static Brush Frozen(string hex)
    {
        var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        b.Freeze();
        return b;
    }
}
