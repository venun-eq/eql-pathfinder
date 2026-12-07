using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.IO;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Storage;
using EqlPathfinder.Engine.Tracking;
using Microsoft.Web.WebView2.Core;

namespace EqlPathfinder.App;

/// <summary>
/// Developer check: EQLPathfinder.exe --snapshot &lt;outDir&gt; [db] renders the overlay and setup window
/// off-screen to PNGs and writes web/preview.html with real data inlined. No window is shown.
/// </summary>
internal static class DevSnapshots
{
    /// <summary>The same crawl cut after its 5th kill and not finished: every rate null, the verdicts "early", as the engine sends it.</summary>
    private static System.Text.Json.Nodes.JsonNode? NewPlannerView(TrackerService svc, EqlPathfinder.Engine.Analysis.CampaignPlan plan, EqlPathfinder.Engine.Analysis.PlannerInput input) =>
        JsonSerializer.SerializeToNode(svc.ReincarnationData(plan, svc.History(5000), input), PageJson.Options)!["campaign"];

    /// <summary>The four boards of Plan → Leveling's shots, made by <see cref="LevelingBoard.Of"/> and <see cref="BoardPage.Of"/> from made-up members: what the engine sends.</summary>
    private static IEnumerable<(string Name, string Json)> LevelingBoards()
    {
        var today = new DateOnly(2026, 12, 1);
        var t0 = new DateTime(2026, 11, 20, 12, 0, 0);
        MemberState Cls(string n, int l, string? trio = null, DateTime? reinc = null) => new(n, false, l, 1, true, reinc, trio, trio == null ? null : t0);
        string Page(BoardInput i, int then, bool made, DateOnly? kunark = null) =>
            JsonSerializer.Serialize(BoardPage.Of(LevelingBoard.Of(i), kunark, i.HoursPerDay, then, made), PageJson.Options);
        PaceAt Pace(Func<string, int, PaceSource> source) => (trio, l) => new LevelPace(0.1 + l * 0.0065, source(trio, l));
        var fresh = new DateTime(2026, 11, 25, 12, 0, 0);
        const string Old = "BRD/DRU/WAR", Enc = "ENC/MAG/NEC";
        var mixed = new List<MemberState>
        {
            new("High Elf", true, 1, 0, true, null, null, null),
            Cls("BER", 1, reinc: fresh), Cls("PAL", 1, reinc: fresh), Cls("ROG", 1, reinc: fresh),
            Cls("DRU", 34, Old), Cls("BRD", 34, Old), Cls("WAR", 50, Old), Cls("CLR", 50, Old),
            Cls("ENC", 38, Enc), Cls("MAG", 38, Enc), Cls("NEC", 38, Enc),
        };
        var mixedIn = new BoardInput(50, mixed, "BER/PAL/ROG", Pace((k, _) => k == Enc ? PaceSource.Shared : PaceSource.You), today, 3.8, new DateOnly(2026, 12, 8),
            HoursToGo: 9.5, HoursToGoSource: PaceSource.Home);
        yield return ("lvMixed", Page(mixedIn, 14, true, new DateOnly(2026, 12, 8)));
        // trio-edits-page: the player moved row 2 up, and ENC (changed to ENC/SHM/WIZ) earned on ENC/MAG/NEC, so it left that trio.
        var movedIn = mixedIn with { Edits = (LevelingBoard.Move(mixedIn, 2, up: true) ?? new BoardEdits()) with { Trios = [new TrioChoice("ENC", "ENC/SHM/WIZ", 34, 1)] } };
        yield return ("lvMoved", Page(movedIn, 14, true, new DateOnly(2026, 12, 8)));
        // Change… open on ENC's row (the mock-up's): ENC is the only class below 50 on ENC/MAG/NEC, DRU and BRD are the only ones on WAR/DRU/BRD, so BRD/DRU/ENC
        // is the cheaper trio the engine itself picks for that row.
        const string War = "BRD/DRU/WAR";
        var chg = new List<MemberState>
        {
            new("High Elf", true, 1, 0, true, null, null, null),
            Cls("BER", 1, reinc: fresh), Cls("PAL", 1, reinc: fresh), Cls("ROG", 1, reinc: fresh),
            Cls("DRU", 34, War), Cls("BRD", 34, War), Cls("WAR", 50, War),
            Cls("ENC", 38, Enc), Cls("MAG", 50, Enc), Cls("NEC", 50, Enc),
            Cls("SHM", 44, "CLR/SHM/WIZ"), Cls("CLR", 50, "CLR/SHM/WIZ"), Cls("WIZ", 50, "CLR/SHM/WIZ"),
        };
        var chgIn = new BoardInput(50, chg, "BER/PAL/ROG", Pace((_, _) => PaceSource.You), today, 3.8, new DateOnly(2026, 12, 8), HoursToGo: 9.5, HoursToGoSource: PaceSource.Home);
        int chgRow = LevelingBoard.Of(chgIn).Rows.First(r => r.Trio == Enc).Number;
        var pick = LevelingBoard.Pick(chgIn, chgRow) ?? throw new InvalidOperationException("the made-up paces leave no cheaper trio for the Change… shot");
        var pickCodes = pick.Split('/').ToList();
        yield return ("lvChange", JsonSerializer.Serialize(new
        {
            number = chgRow,
            trio = pick,
            board = BoardPage.Of(LevelingBoard.Of(chgIn), new DateOnly(2026, 12, 8), 3.8, 14, true),
            answer = BoardPage.Preview(LevelingBoard.Change(chgIn, chgRow, pickCodes), chgRow, pickCodes, new DateOnly(2026, 12, 8), 3.8, 14, true),
        }, PageJson.Options));
        var first = new List<MemberState> { new("High Elf", true, 1, 0, true, null, null, null), Cls("BER", 1, reinc: fresh), Cls("PAL", 1, reinc: fresh), Cls("ROG", 1, reinc: fresh) };
        yield return ("lvNew", Page(new BoardInput(50, first, "BER/PAL/ROG", Pace((_, _) => PaceSource.Shared), today), 0, false));
        var names = new[] { "BER", "PAL", "ROG", "WAR", "CLR", "DRU", "BRD", "ENC", "MAG", "NEC", "RNG", "SHD", "SHM", "MNK", "BST", "WIZ" };
        var trios = new[] { "BER/PAL/ROG", "CLR/DRU/WAR", "BRD/ENC/MAG", "NEC/RNG/SHD", "MNK/SHM/WIZ" };
        var kunark = names.Select((n, i) => Cls(n, 50, trios[Math.Min(4, i / 3)])).Append(new MemberState("High Elf", true, 50, 0, true, null, "BER/PAL/ROG", t0)).ToList();
        yield return ("lvKunark", Page(new BoardInput(55, kunark, "BER/PAL/ROG", null, today, 3.8, null, new HashSet<string> { "BER", "PAL", "ROG", "HIE" }), 14, true));
        var capped = names.Select(n => Cls(n, 50, "BER/PAL/ROG")).Append(new MemberState("High Elf", true, 50, 0, true, null, null, null)).ToList();
        yield return ("lvCapped", Page(new BoardInput(50, capped, null, null, today, 3.8), 14, true));
    }

    private static LiveSnapshot NoRateYet(LiveSnapshot s) => s.Current == null ? s : s with
    {
        Current = s.Current with { Kills = 5, Completed = false, LevelsPerHour = null, T5PerHour = null, KillsPerMinute = null, Dps = null },
        // Both verdicts early: whichever kind the preview is, nothing is judged yet.
        Pace = s.Pace == null ? null : s.Pace with
        {
            Farm = s.Pace.Farm == null ? null : s.Pace.Farm with { Verdict = "early", T5PerHour = null, Usual = s.Pace.Farm.Usual ?? 40 },
            Run = s.Pace.Run == null ? null : s.Pace.Run with { Verdict = "early" },
        },
    };

    /// <summary>An open-world visit going now, no usual yet (open-world-visits): "Plane of Hate (open world)", Levels/h and kills, made-up numbers.</summary>
    private static LiveSnapshot OpenWorldNow(LiveSnapshot s) => s.Current == null ? s : s with
    {
        Level = 49,
        LevelPercent = 62,
        Current = s.Current with { LevelStart = 49, LevelEnd = 49, RewardLevels = 0, RewardEstimated = false, BaseZone = "The Plane of Hate", Zone = "The Plane of Hate", Difficulty = null, OpenWorld = true, State = "active", Completed = false, Kills = 9, XpKills = 9, Minutes = 5.03, LevelsPerHour = 0.9, KillsPerMinute = 1.8, T5PerHour = null },
        Pace = s.Pace == null ? null : s.Pace with { Place = null, Farm = null, Run = s.Pace.Run == null ? null : s.Pace.Run with { Verdict = "none", ExpectedLevelsPerHour = null, Xp = "" } },
    };

    /// <summary>The same visit left: the done card's head says "Left Plane of Hate (open world)" (open-world-visits).</summary>
    private static LiveSnapshot OpenWorldLeft(LiveSnapshot s) => OpenWorldNow(s) is { Current: not null } o ? o with
    {
        Current = null,
        Level = 50,
        LevelPercent = 1,
        // At 50 the play is farming and the relevel ended at the ding: no next level, no journey of the base snapshot's relevel, no crawl in the session
        // (an open-world visit isn't one), and the recent rows are the Hate loadout's own earlier visits (levels 46 to 49, not the base's).
        NextLevelMinutes = null,
        Journey = null,
        Session = SessionStats.From(Array.Empty<Visit>(), DateTime.Now, new TrackerOptions()),
        Recent = s.Recent.Take(4).Select((r, i) => r with { LevelStart = 46 + Math.Min(i, 3), LevelEnd = 47 + Math.Min(i, 3) }).Prepend(o.Current! with { State = "finished", LevelStart = 49, LevelEnd = 50, Kills = 26, LevelsPerHour = 1.2 }).ToList(),
        Next = new NextStep
        {
            Last = o.Current! with { State = "finished", LevelStart = 49, LevelEnd = 50, Kills = 26, XpKills = 26, KillLevels = 0.31, RewardLevels = 0, RewardEstimated = false, CapBar = 1, Gain = "ding", ActiveMinutes = 15, DingMinutes = 15, LevelsPerHour = 1.2, KillsPerMinute = 1.7 },
            LastPace = o.Pace?.Run,
            LastKind = EqlPathfinder.Engine.Analysis.VisitKinds.Leveling
        },
    } : s;

    /// <summary>Nothing seen yet: no visit, no last one (overlay-waiting).</summary>
    private static LiveSnapshot NothingYet(LiveSnapshot s) => s with { Current = null, Next = null, Zone = null };

    /// <summary>A leveling crawl that just ended with its completion XP sized: the overlay's done card, its equation line and the rate with the reward.</summary>
    private static LiveSnapshot NotKnown(LiveSnapshot s, int? level) => s with
    {
        Loadout = new LoadoutOn(6, "new"),
        Level = level,
        Trio = null,
        Race = null,
        LevelPercent = null,
        NextLevelMinutes = null,
        Journey = null,
    };
    /// <summary>A leveling crawl whose completion XP no ding has sized: "≈ +1.37 levels" and the estimated line (at-cap-levels).</summary>
    private static LiveSnapshot DoneLeveling(LiveSnapshot s) => s.Current == null ? s : s with
    {
        Current = null,
        Next = new NextStep
        {
            Last = s.Current with
            {
                State = "finished",
                Completed = true,
                Kills = 60,
                XpKills = 60,
                KillLevels = 0.68,
                RewardLevels = 0.14,
                RewardSizing = true,
                RewardEstimated = true,
                Gain = "estimate",
                ActiveMinutes = 20,
                KillsPerMinute = 3.0,
                LevelsPerHour = 2.5
            },
            LastPace = s.Pace?.Run,
            LastKind = EqlPathfinder.Engine.Analysis.VisitKinds.Leveling
        },
    };

    /// <summary>The leveling crawl run slow: Levels/h 19% under its usual, the why line naming the slow kills.</summary>
    private static LiveSnapshot SlowLeveling(LiveSnapshot s) => s.Current == null || s.Pace == null ? s : s with
    {
        // Whatever the last visit on this PC was, shown as a leveling crawl 19% under its usual levels/h (2.1 of 2.6) with a normal XP per kill (kills 3.1 of 4.1 a minute).
        Current = s.Current with { Completed = false, Kills = 60, LevelsPerHour = 2.1, KillsPerMinute = 3.1, T5PerHour = 41 },
        Pace = s.Pace with
        {
            Kind = EqlPathfinder.Engine.Analysis.VisitKinds.Leveling,
            Farm = null,
            Run = new EqlPathfinder.Engine.Analysis.RunPace("slow", 0.76, 4.1, 14, 0.15, 0.6, 0.9, "normal", 2.6) { XpMultiplier = 1.2, UsualT5PerHour = 45 }
        },
    };

    /// <summary>A crawl at a try's place (routes-explore): "· a try" in the title, both bars grey with "no usual yet", the foot saying what this crawl gives the route. Made-up numbers.</summary>
    private static LiveSnapshot TryLeveling(LiveSnapshot s) => PaceLeveling(s) is { Pace: not null } p
        ? p with { Level = 22, Current = p.Current! with { BaseZone = "Crushbone", Difficulty = 4, LevelStart = 21 }, Try = new EqlPathfinder.Engine.Analysis.RouteTry("Crushbone D4", "Crushbone D4", 4, 21, 24, 1, "players who share", 0.1), Pace = p.Pace! with { Run = new EqlPathfinder.Engine.Analysis.RunPace("none", null, null, 0, 0.15, null, null, null, null) { XpMultiplier = 1.2 } } }
        : s;

    /// <summary>Between crawls with a try next: the first NEXT row says "a try · to 24".</summary>
    private static LiveSnapshot TryNext(LiveSnapshot s) => DoneLeveling(s) is { Next: { } n } d
        ? d with { Level = 22, Next = n with { Options = [new EqlPathfinder.Engine.Live.NextOption("Crushbone D4", 5.5, 40, null, 1, null, false, 0, "a try · to 24 · ≈ 11 min a level")] } }
        : s;

    /// <summary>The leveling crawl on pace with a normal XP per kill: green Kill speed and XP per kill, grey Levels/h and Major-eq/h (the real database has no usual to show it).</summary>
    private static LiveSnapshot PaceLeveling(LiveSnapshot s) => s.Current == null || s.Pace == null ? s : s with
    {
        Current = s.Current with { Completed = false, Kills = 60, LevelsPerHour = 2.6, KillsPerMinute = 3.9, T5PerHour = 41 },
        Pace = s.Pace with
        {
            Kind = EqlPathfinder.Engine.Analysis.VisitKinds.Leveling,
            Farm = null,
            Run = new EqlPathfinder.Engine.Analysis.RunPace("pace", 0.95, 4.1, 5, 0.15, 0.9, 0.9, "normal", 2.7) { XpMultiplier = 1.2, UsualT5PerHour = 45 }
        },
    };

    /// <summary>A farming crawl 30% under its usual: the Major-eq/h bar red, Kills/min grey.</summary>
    private static LiveSnapshot FarmingLess(LiveSnapshot s) => s.Current == null || s.Pace?.Farm == null ? s : s with
    {
        Current = s.Current with { Completed = false, Kills = 60, T5PerHour = (s.Pace.Farm.Usual ?? 40) * 0.7 },
        Pace = s.Pace with { Farm = s.Pace.Farm with { Verdict = "less", Pct = -0.3, Usual = s.Pace.Farm.Usual ?? 40, T5PerHour = (s.Pace.Farm.Usual ?? 40) * 0.7 } },
    };

    /// <summary>
    /// A D4 crawl below the cap with no usual yet, 1 of 3 earlier visits (overlay-levels-wording): judged by Major-eq/h, with Levels/h
    /// under it, grey and no tick, and Compact showing both.
    /// </summary>
    private static LiveSnapshot MotesLeveling(LiveSnapshot s)
    {
        if (s.Current == null || s.Pace == null) return s;
        string levels = EqlPathfinder.Engine.Analysis.FarmPace.LevelsOf(s.Current.LevelStart ?? 20);
        return s with
        {
            Current = s.Current with { Difficulty = 4, Completed = false, Kills = 55, LevelsPerHour = 0.4, KillsPerMinute = 3.1, T5PerHour = 42 },
            Pace = s.Pace with
            {
                Kind = EqlPathfinder.Engine.Analysis.VisitKinds.Farming,
                Run = null,
                Place = null,
                Farm = new EqlPathfinder.Engine.Analysis.FarmPace("none", null, null, 1, EqlPathfinder.Engine.Analysis.FarmPace.DefaultBand, 42, $"crawls you finished, solo, {levels}") { Levels = levels }
            },
        };
    }

    /// <summary>The same crawl just ended, 30% over a usual of 4 visits: the done card's Levels/h row under Major-eq/h.</summary>
    private static LiveSnapshot DoneMotesLeveling(LiveSnapshot s)
    {
        var m = MotesLeveling(s);
        if (m.Current == null || m.Pace?.Farm == null) return m;
        return m with
        {
            Current = null,
            Next = new NextStep
            {
                Last = m.Current with { State = "finished", Completed = true, LevelsPerHour = 1.1, T5PerHour = 55 },
                LastFarm = m.Pace.Farm with { Verdict = "more", Pct = 0.31, Usual = 42, Runs = 4, T5PerHour = 55 },
                LastKind = EqlPathfinder.Engine.Analysis.VisitKinds.Farming
            },
        };
    }

    /// <summary>The routes beta's level row: "≈ 3.7 h to 50 on your route", where off the beta it says "≈ 5.9 h to 50" (overlay-rows). Made-up numbers.</summary>
    private static LiveSnapshot Eta(LiveSnapshot s, bool route) => s with
    {
        Level = 35,
        OnRoute = route,
        Journey = new EqlPathfinder.Engine.Live.JourneyView("Wizard/Cleric/Druid", null, 35, 50, 2, route ? 3.7 : 5.9, route ? "on your route" : null),
    };

    private static LiveSnapshot RowsD4(LiveSnapshot s, bool route)
    {
        if (MotesLeveling(s) is not { Pace: not null, Current: not null } m) return s;
        var run = new EqlPathfinder.Engine.Analysis.RunPace("fast", 1.06, 3.9, 5, 0.15, 0.9, 0.9, "normal", 4.0) { XpMultiplier = 1.2 };
        return Eta(m with
        {
            Current = m.Current with { BaseZone = "Castle of Mistmoore", LevelStart = 31, LevelsPerHour = 4.2, KillsPerMinute = 3.9, T5PerHour = 58, Minutes = 29.9 },
            Pace = m.Pace with { Farm = new EqlPathfinder.Engine.Analysis.FarmPace("more", 0.08, 54, 5, 0.25, 58, "crawls you finished, solo") { Levels = "levels 31–35" }, Levels = new EqlPathfinder.Engine.Analysis.LevelsToo(run, null) },
        }, route);
    }

    /// <summary>On routes with no usual of yours at this place yet: players who share are the yardstick, said in the foot.</summary>
    private static LiveSnapshot RowsD4Shared(LiveSnapshot s)
    {
        if (RowsD4(s, true) is not { Pace.Levels: { } lv } m) return s;
        var run = new EqlPathfinder.Engine.Analysis.RunPace("none", null, null, 1, 0.18, null, null, null, null) { XpMultiplier = 1.2, Others = new EqlPathfinder.Engine.Analysis.OthersHere(5, 3.9, 4.0) };
        return m with { Pace = m.Pace! with { Levels = lv with { Pace = run }, Farm = m.Pace.Farm! with { Verdict = "none", Pct = null, Usual = null } } };
    }

    private static LiveSnapshot RowsD0(LiveSnapshot s, bool route) => PaceLeveling(s) is { Pace: not null } p ? Eta(p, route) : s;

    private static LiveSnapshot RowsDoneD4(LiveSnapshot s, bool route)
    {
        if (DoneMotesLeveling(RowsD4(s, route)) is not { Next: { } n, Pace: { } pc } d) return s;
        return d with
        {
            Next = n with
            {
                OnRoute = route,
                Last = n.Last! with { LevelsPerHour = 4.3 },
                LastLevels = pc.Levels,
                Options = [new EqlPathfinder.Engine.Live.NextOption("Lair of the Splitpaw D4", 4.6, 74, null, 3, null, false, 0, route ? "to 40 · 13 min a level" : null), new EqlPathfinder.Engine.Live.NextOption("Ruins of Old Guk D0", 3.0, 5, null, 3, null, false, 0, route ? "◆ · 40–44 · token 4 of 5" : null)],
            },
        };
    }

    /// <summary>A leveling crawl with 2 of the 3 earlier runs a usual needs: the note counts them.</summary>
    private static LiveSnapshot LevelingNoUsual(LiveSnapshot s) => s.Current == null || s.Pace == null ? s : s with
    {
        Current = s.Current with { Completed = false, Kills = 40, LevelsPerHour = 2.4, KillsPerMinute = 3.6, T5PerHour = 30 },
        Pace = s.Pace with
        {
            Kind = EqlPathfinder.Engine.Analysis.VisitKinds.Leveling,
            Farm = null,
            Place = null,
            Run = new EqlPathfinder.Engine.Analysis.RunPace("none", null, null, 2, 0.18, 0.6, null, null, null) { XpMultiplier = 1.2 }
        },
    };

    /// <summary>A farming visit that just ended at the cap, a fifth under its usual: the done card's Major-eq/h bar takes the verdict's colour, and the bar it filled shows under it (at-cap-levels).</summary>
    private static LiveSnapshot DoneFarming(LiveSnapshot s) => s.Current == null || s.Pace?.Farm == null ? s : s with
    {
        Current = null,
        Next = new NextStep
        {
            Last = s.Current with
            {
                State = "finished",
                Completed = true,
                T5PerHour = (s.Pace.Farm.Usual ?? 40) * 0.7,
                LevelStart = 50,
                LevelEnd = 50,
                AtCap = true,
                Gain = "bar",
                CapBar = 19,
                RewardEstimated = true,
                KillLevels = 0,
                RewardLevels = 0,
                LevelsPerHour = null,
            },
            LastFarm = s.Pace.Farm with { Verdict = "less", Pct = -0.3, Usual = s.Pace.Farm.Usual ?? 40, T5PerHour = (s.Pace.Farm.Usual ?? 40) * 0.7 },
            LastKind = EqlPathfinder.Engine.Analysis.VisitKinds.Farming
        },
    };

    /// <summary>A leveling crawl that dinged 50 early: its levels, the bar after the ding, and its levels an hour to the ding.</summary>
    private static LiveSnapshot DoneDinging(LiveSnapshot s) => DoneLeveling(s).Next?.Last is not { } last ? s : DoneLeveling(s) with
    {
        Next = DoneLeveling(s).Next! with
        {
            Last = last with { LevelStart = 49, LevelEnd = 50, Gain = "ding", CapBar = 30, KillLevels = 0.62, RewardLevels = 0, RewardSizing = false, RewardEstimated = false, DingMinutes = 5, ActiveMinutes = 31, LevelsPerHour = 7.5 },
        },
    };

    /// <summary>The logs the snapshots read: EQLPATHFINDER_LOGS (a folder, such as renamed demo logs for the website) or the game's own.</summary>
    private static string LogsDir => Environment.GetEnvironmentVariable("EQLPATHFINDER_LOGS") is { Length: > 0 } d ? d : LogDiscovery.FindLogsDir()!;

    /// <summary>
    /// The app as a render needs it: its resources, and something to hand <see cref="MainWindow"/> for the title bar.
    /// Never starts the real app. WPF queues OnStartup when an Application is constructed and the first message pump runs,
    /// so using a plain App inside --snapshot would touch the live settings.json and pathfinder.db regardless of CLI args.
    /// Only Program.Main constructs the live App.
    /// </summary>
    private sealed class RenderOnlyApp : App
    {
        protected override void OnStartup(StartupEventArgs e) { }
    }

    private sealed class PreviewClock(DateTime local) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local)).ToUniversalTime();
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Local;
    }

    public static void Run(string[] args)
    {
        var outDir = args[1];
        var db = args.Length > 2 ? args[2] : AppSettings.DatabasePath;
        Directory.CreateDirectory(outDir);
        var app = new RenderOnlyApp();
        app.InitializeComponent();

        var settings = AppSettings.Load();
        var options = new TrackerOptions();
        using var store = new PathfinderStore(db);
        options.Expansions = TrackerService.OwnershipNow(null, store, settings.OwnedExpansions);   // the data folder's answer, as the app reads it (a render never re-reads a "not owned" history as assumed)
        var logs = LogDiscovery.FindCharacters(LogsDir)[0];
        // EQLPATHFINDER_PREVIEW_NOW="yyyy-MM-dd HH:mm": the tracker's clock (a made-up log on a day the game's expansions are in force).
        TimeProvider? clock = DateTime.TryParse(Environment.GetEnvironmentVariable("EQLPATHFINDER_PREVIEW_NOW"), System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var nowAt) ? new PreviewClock(nowAt) : null;
        using var svc = new TrackerService(store, logs, options, clock);
        if (svc.NeedsRebuild || !svc.HasHistory) svc.ImportHistoryAsync().GetAwaiter().GetResult();
        svc.WaitForGameData(TimeSpan.FromSeconds(30));
        // With the live community file, as a beta copy has it (a developer check, so reading it over the network is fine).
        try
        {
            using var http = new System.Net.Http.HttpClient();
            svc.Community = EqlPathfinder.Engine.Community.CommunityData.Parse(
                http.GetStringAsync(EqlPathfinder.Engine.Sharing.ShareProtocol.DefaultCommunity).GetAwaiter().GetResult());
        }
        catch (Exception ex) { Console.Error.WriteLine("community file: " + ex.Message); }
        var snap = svc.BuildSnapshot();

        var shots = new (string name, string size, LiveSnapshot s)[]
        {
            ("now-compact", "Compact", snap),
            ("now-detailed", "Detailed", snap),
            ("leveling-compact", "Compact", svc.PreviewAsCurrent(false)),
            ("leveling-standard", "Standard", svc.PreviewAsCurrent(false)),
            ("farming-standard", "Standard", svc.PreviewAsCurrent(true)),
            // EQLPATHFINDER_PREVIEW_BEFORE: the leveling overlay during an earlier crawl (the website's shot), e.g. "2026-11-16 22:30".
            ("leveling-at", "Standard", svc.PreviewAsCurrent(false,
                DateTime.TryParse(Environment.GetEnvironmentVariable("EQLPATHFINDER_PREVIEW_BEFORE"), System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out var at) ? at : null)),
            // Under Rates.MinKills an unfinished crawl has no rate yet, so the overlay shows "—" and the note.
            ("early", "Standard", NoRateYet(svc.PreviewAsCurrent(false))),
            ("early-farming", "Standard", NoRateYet(svc.PreviewAsCurrent(true))),
            // The overlay after a leveling crawl ends, with its completion XP sized: the equation line and the rate with the reward (xp-at-cap).
            ("done-leveling", "Detailed", DoneLeveling(svc.PreviewAsCurrent(false))),
            ("done-dinging", "Detailed", DoneDinging(svc.PreviewAsCurrent(false))),
            ("not-bought", "Detailed", DoneDinging(svc.PreviewAsCurrent(false)) with { CapNotOwned = "Kunark" }),   // kunark-owned-words: the bar line says "if you buy Kunark"
            ("leveling-slow", "Standard", SlowLeveling(svc.PreviewAsCurrent(false))),
            ("leveling-pace", "Standard", PaceLeveling(svc.PreviewAsCurrent(false))),
            ("leveling-pace-compact", "Compact", PaceLeveling(svc.PreviewAsCurrent(false))),
            ("leveling-try", "Standard", TryLeveling(svc.PreviewAsCurrent(false))),
            ("early-try", "Standard", TryNext(svc.PreviewAsCurrent(false))),
            ("farming-less", "Standard", FarmingLess(svc.PreviewAsCurrent(true))),
            ("done-farming", "Detailed", DoneFarming(svc.PreviewAsCurrent(true))),
            // Leveling through a farmed difficulty below the cap (overlay-levels-wording): Levels/h stays under Major-eq/h; the no-usual notes count "N of 3".
            ("motes-leveling-standard", "Standard", MotesLeveling(svc.PreviewAsCurrent(false))),
            ("motes-leveling-compact", "Compact", MotesLeveling(svc.PreviewAsCurrent(false))),
            ("early-motes-leveling", "Standard", NoRateYet(MotesLeveling(svc.PreviewAsCurrent(false)))),
            ("done-motes-leveling", "Detailed", DoneMotesLeveling(svc.PreviewAsCurrent(false))),
            ("leveling-no-usual", "Standard", LevelingNoUsual(svc.PreviewAsCurrent(false))),
            // overlay-rows: the rows decided once, the penalty on its own line, levels/h judged below the cap, and the routes beta's words.
            ("rows-d4", "Standard", RowsD4(svc.PreviewAsCurrent(false), false)),
            ("rows-d4-compact", "Compact", RowsD4(svc.PreviewAsCurrent(false), false)),
            ("rows-d4-route", "Standard", RowsD4(svc.PreviewAsCurrent(false), true)),
            ("chest", "Standard", RowsD4(svc.PreviewAsCurrent(false), true) with { LevelPercent = 52, NextLevelMinutes = 21, LevelEstimated = true }),   // chest-xp-in-the-level: the bar and the minutes count the chest
            ("rows-d4-route-shared", "Standard", RowsD4Shared(svc.PreviewAsCurrent(false))),
            ("rows-d0", "Standard", RowsD0(svc.PreviewAsCurrent(false), false)),
            ("rows-d0-route", "Standard", RowsD0(svc.PreviewAsCurrent(false), true)),
            ("rows-done-d4", "Standard", RowsDoneD4(svc.PreviewAsCurrent(false), false)),
            ("rows-done-d4-route", "Standard", RowsDoneD4(svc.PreviewAsCurrent(false), true)),
            // A loadout the app hasn't met (current-loadout): "loadout not known", no ticks, no verdict; between crawls with no level, one line.
            ("not-known", "Standard", NotKnown(svc.PreviewAsCurrent(false), null)),
            ("not-known-nolevel", "Standard", NotKnown(DoneLeveling(svc.PreviewAsCurrent(false)), null)),
            // per-character-xp: the trio on is unknown (a class changed, no /who yet): no percent, "% after a /who"; and a best-effort trio, "next ≈ 21 min".
            ("unknown", "Standard", RowsD4(svc.PreviewAsCurrent(false), false) with { LevelPercent = null, NextLevelMinutes = null, TrioNow = new EqlPathfinder.Engine.Tracking.TrioNow("unknown", null, null, true, false, 7, 50) }),
            ("best-effort", "Standard", RowsD4(svc.PreviewAsCurrent(false), false) with { LevelPercent = 40, NextLevelMinutes = 21, LevelEstimated = true, TrioNow = new EqlPathfinder.Engine.Tracking.TrioNow("bestEffort", "carried", ["SHD", "WIZ", "ENC"], true, false, 0, 0) }),
            ("open-world", "Standard", OpenWorldNow(svc.PreviewAsCurrent(false))),
            ("open-world-left", "Detailed", OpenWorldLeft(svc.PreviewAsCurrent(false))),
            ("waiting", "Standard", NothingYet(svc.PreviewAsCurrent(false))),
            ("waiting-route", "Standard", NothingYet(svc.PreviewAsCurrent(false)) with { Level = 38, Ahead = [new("Castle of Mistmoore D0", 38, 42, MinutesPerLevel: 18, Why: "players who share: 2 runs at 38"), new("Kedge Keep D2", 42, 50, MinutesPerLevel: 20)] }),
            // stops-read-in-runs: Next in runs before a crawl (one run to 43, then a guess of two), a hunt first, and the level row on the route during a crawl.
            ("waiting-runs", "Standard", NothingYet(svc.PreviewAsCurrent(false)) with { Level = 41, OnRoute = true, Journey = new EqlPathfinder.Engine.Live.JourneyView("Warrior/Cleric/Paladin", null, 41, 50, 2, 3.3, "on your route"), Ahead = RunsDemo.Ahead(false) }),
            ("waiting-hunt", "Standard", NothingYet(svc.PreviewAsCurrent(false)) with { Level = 22, Ahead = RunsDemo.Ahead(true) }),
            ("leveling-runs", "Standard", RowsD4(svc.PreviewAsCurrent(false), true)),
            ("waiting-route-compact", "Compact", NothingYet(svc.PreviewAsCurrent(false)) with { Level = 38, Ahead = [new("Castle of Mistmoore D0", 38, 42, MinutesPerLevel: 18), new("Kedge Keep D2", 42, 50, MinutesPerLevel: 20)] }),
            ("logoff-compact", "Compact", snap),
            ("logoff-standard", "Standard", snap),
        };
        foreach (var (name, size, s) in shots)
        {
            settings.Overlay(OverlayKinds.Crawl).Options["size"] = size;
            var ov = new OverlayWindow(settings) { LogOff = name.StartsWith("logoff") };
            ov.Update(s);
            if (name == "now-detailed")
            {
                // A Reward Chest with two drops above Major arriving in the same second.
                ov.ShowDrop(new HighTierDrop { Kind = LootKind.Mote, Tier = MoteTier.Greater, Count = 1, Source = "Reward Chest", Time = DateTime.Now }, 1.6);
                ov.ShowDrop(new HighTierDrop { Kind = LootKind.Mote, Tier = MoteTier.Grand, Count = 1, Source = "Reward Chest", Time = DateTime.Now }, 1.6);
            }
            if (name == "now-compact")
                ov.ShowDrop(new HighTierDrop { Kind = LootKind.Fragment, Tier = MoteTier.Grand, Count = 1, Source = "Reward Chest", Time = DateTime.Now }, 1.6);
            Render(ov, Path.Combine(outDir, $"overlay-{name}.png"), "#3A4048");
        }

        // The tray icon loads from the same resource at startup; make sure it decodes.
        using (var s = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/pathfinder.ico"))!.Stream)
        using (var ico = new System.Drawing.Icon(s, new System.Drawing.Size(16, 16)))
        using (var bmp = ico.ToBitmap())
            bmp.Save(Path.Combine(outDir, "tray16.png"), System.Drawing.Imaging.ImageFormat.Png);

        RenderSplash(Path.Combine(outDir, "splash.png"));

        // The main window's title bar, filled in as it would be while playing.
        var mw = new MainWindow(app);
        mw.WhoText.Text = logs.Name;
        mw.ServerText.Text = " · " + char.ToUpperInvariant(logs.Server[0]) + logs.Server[1..];
        mw.WhoChip.Visibility = Visibility.Visible;
        mw.WhoChipText.Text = $"{snap.Level} · {snap.Trio} · {snap.Race}";
        mw.StatusDot.Fill = mw.StatusText.Foreground = new SolidColorBrush(Color.FromRgb(0x8F, 0xD1, 0x8F));
        mw.StatusText.Text = "Tracking · EverQuest is running";
        mw.UpdateBtn.Visibility = Visibility.Visible;
        mw.UpdateText.Text = "Restart to update to 0.4.1";
        mw.UpdateBtn.ToolTip = "0.4.1 is downloaded. Pathfinder closes, installs it and opens again in a few seconds. Tracking picks up where it left off.";
        var grid = (Grid)((Border)mw.Content).Child;
        var bar = (Border)grid.Children[0];
        grid.Children.Remove(bar);
        RenderElement(bar, 1280, Path.Combine(outDir, "titlebar.png"));
        mw.UpdateText.Text = "Restart to update to 0.10.48";
        mw.StatusText.Text = "Tracking";
        RenderElement(bar, 980, Path.Combine(outDir, "titlebar-update-narrow.png"));
        mw.UpdateText.Text = "Restart to update to 0.4.1";
        mw.StatusText.Text = "Tracking · EverQuest is running";
        // Unmet loadout: the chip says so, and its tooltip explains what to do (written beside the render).
        var (notKnownChip, notKnownTip) = MainWindow.ChipOf(snap with { Level = null, Trio = null, Race = null, Loadout = new LoadoutOn(6, "new") });
        mw.WhoChipText.Text = notKnownChip;
        RenderElement(bar, 1280, Path.Combine(outDir, "titlebar-not-known.png"));
        File.WriteAllText(Path.Combine(outDir, "titlebar-not-known.txt"), notKnownChip + Environment.NewLine + notKnownTip);

        // Plan → Campaign as a new player's "Everything 3/3" would build it from these ranks; the same plan one loadout
        // short (its fixes), and what Swap… and the picker show for its first loadout (the window's campaignOptions answer).
        var roles = new EqlPathfinder.Engine.Analysis.CampaignRoles(EqlPathfinder.Engine.Model.ClassRoles.DefaultCarries, true);
        var demoPlan = svc.RebuildCampaign(EqlPathfinder.Engine.Analysis.Campaign.Preset("all"), roles);
        var shortPlan = EqlPathfinder.Engine.Analysis.Campaign.Preset("all");
        shortPlan.Loadouts = demoPlan.Loadouts.Take(demoPlan.Loadouts.Count - 1).Select(l => l.Copy()).ToList();
        // Your combos: made-up combos on the demo plan, rebuilt by the engine, and the engine's answers for the form.
        EqlPathfinder.Engine.Analysis.CampaignCombo Combo(bool must, bool apart, bool every, int times, bool unlock, params string[] k) => new() { Classes = [.. k], Apart = apart, EveryRun = every, Times = times, Must = must, UnlockNow = unlock };
        // The combos shown are the first of these the engine prices as free (or, for the Prefer, as kept in some runs), so the shots show what the card says on any roster.
        var basePlan = EqlPathfinder.Engine.Analysis.Campaign.Preset("all");
        basePlan.Classes["SHD"] = 2;
        EqlPathfinder.Engine.Analysis.CampaignCombo? First(IEnumerable<string[]> options, Func<EqlPathfinder.Engine.Analysis.CampaignCombo> make, Func<EqlPathfinder.Engine.Analysis.CampaignComboPrice, bool> ok, string[]? not = null)
        {
            foreach (var k in options)
            {
                if (not != null && k.Intersect(not).Any()) continue;
                var c = make(); c.Classes = [.. k];
                var pr = svc.ComboPrice(basePlan, c, null, roles);
                if (pr != null && ok(pr)) return c;
            }
            return null;
        }
        bool Free(EqlPathfinder.Engine.Analysis.CampaignComboPrice p) => p.Free && (p.XpRuns?.Count ?? 0) == 0 && p.Clash == null && !p.AllPast && p.Kept == p.Of;
        string[][] Pairs = new[] { "PAL MNK", "WAR CLR", "RNG DRU", "BRD ENC", "ROG WIZ", "NEC MAG", "BST SHM", "CLR WIZ", "DRU NEC", "MNK ROG", "WAR RNG", "PAL BRD", "MAG ENC", "RNG BST" }.Select(x => x.Split(' ')).ToArray();
        string[][] Trios = new[] { "SHD ROG SHM", "WAR CLR RNG", "PAL MNK BRD", "DRU NEC WIZ", "MAG ENC BST", "CLR SHD WIZ", "RNG DRU ENC" }.Select(x => x.Split(' ')).ToArray();
        var cTrio = First(Trios, () => Combo(true, false, true, 3, true, "-"), Free) ?? Combo(true, false, true, 3, true, "SHD", "ROG", "SHM");
        var cPair = First(Pairs, () => Combo(true, false, true, 3, false, "-"), Free, cTrio.Classes.ToArray()) ?? Combo(true, false, true, 3, false, "PAL", "MNK");
        var cPref = First(Pairs, () => Combo(false, false, true, 3, false, "-"), p => p.Kept > 0 && p.Kept < p.Of && p.AsMust != null, cTrio.Classes.Concat(cPair.Classes).ToArray()) ?? Combo(false, false, true, 3, false, "BST", "MAG");
        var cNever = First(Pairs.Reverse(), () => Combo(false, true, true, 3, false, "-"), Free, cTrio.Classes.Concat(cPair.Classes).ToArray()) ?? Combo(false, true, true, 3, false, "WAR", "BER");
        var comboPlan = EqlPathfinder.Engine.Analysis.Campaign.Preset("all");
        comboPlan.Classes["SHD"] = 2;
        comboPlan.Combos = [cTrio, cPair, cPref, cNever];
        comboPlan = svc.RebuildCampaign(comboPlan, roles);
        // A made-up plan whose only goal is WAR 3/3: a Must trio without WAR then costs runs, on any roster (the first one the engine prices as costing a run).
        EqlPathfinder.Engine.Analysis.CampaignPlan WarOnly() => new() { Classes = new(StringComparer.OrdinalIgnoreCase) { ["WAR"] = 3 } };
        var costCombo = Combo(true, false, true, 3, false, "CLR", "BST", "MNK");
        foreach (var k in new[] { "CLR BST MNK", "SHD ROG SHM", "PAL MNK BRD", "DRU NEC WIZ", "MAG ENC BST" })
        {
            var c = Combo(true, false, true, 3, false, k.Split(' '));
            var pr = svc.ComboPrice(WarOnly(), c, null, roles);
            if (pr != null && pr.Delta.Runs > 0 && pr.Clash == null) { costCombo = c; break; }
        }
        var costPlan = WarOnly();
        costPlan.Combos = [costCombo];
        costPlan = svc.RebuildCampaign(costPlan, roles);
        // A trio sharing one class with the Must pair, in a plan that needs that class's runs for the pair: a real clash.
        var clashOthers = new[] { "WAR", "CLR", "RNG", "DRU", "BRD", "WIZ", "NEC", "MAG" }.Where(k => !cTrio.Classes.Concat(cPair.Classes).Contains(k)).Take(2).ToArray();
        var brokenPlan = comboPlan.Normalized();
        var palRun = brokenPlan.Loadouts.First(l => l.Classes.Contains(cPair.Classes[0]) && l.Classes.Contains(cPair.Classes[1]) && !l.Pinned);
        palRun.Classes[palRun.Classes.IndexOf(cPair.Classes[0])] = new[] { "WIZ", "NEC", "BRD" }.First(x => !palRun.Classes.Contains(x));
        var startPlan = EqlPathfinder.Engine.Analysis.Campaign.Preset("classes"); startPlan.Combos = [Combo(true, false, true, 3, false, "SHD", "ROG", "SHM")];   // no runs yet: the start page, with a combo already written
        // What you want first: two ranked classes and three ranked races on a classes 3/3 plan; nothing ranked; and a Spread out class whose Unlock now clashes with two pinned loadouts.
        EqlPathfinder.Engine.Analysis.CampaignWant W(string k, int t, bool unlock = false) => new() { Key = k, Target = t, UnlockNow = unlock };
        var firstPlan = EqlPathfinder.Engine.Analysis.Campaign.Preset("classes");
        firstPlan.Combos = [Combo(true, false, true, 3, false, "SHD", "ROG", "SHM")];
        firstPlan.ClassOrder = [W("ROG", 3, true), W("BER", 3)];
        firstPlan.RaceOrder = [W("Troll", 3, true), W("Iksar", 3), W("Half Elf", 2)];
        foreach (var w in firstPlan.RaceOrder) firstPlan.Races[w.Key] = w.Target;
        firstPlan.Locked = ["Froglok"];   // a locked race among the Don't care chips
        firstPlan = svc.RebuildCampaign(firstPlan, roles);
        // Everything 3/3 as the click builds it: every race a goal, none ranked.
        var allFirst = EqlPathfinder.Engine.Analysis.Campaign.Preset("classes");
        allFirst.Locked = ["Froglok"];
        allFirst.RaceOrder = [];
        foreach (var r in EqlPathfinder.Engine.Model.ClassNames.Races) allFirst.Races[r] = 3;
        allFirst = svc.RebuildCampaign(allFirst, roles);
        // No plan yet: the card under What you want, with a class and two races ranked and no runs to price.
        var startFirst = EqlPathfinder.Engine.Analysis.Campaign.Preset("classes");
        startFirst.Loadouts = []; startFirst.ClassOrder = [W("ROG", 3)]; startFirst.RaceOrder = [W("Troll", 3), W("Iksar", 3)];
        foreach (var w in startFirst.RaceOrder) startFirst.Races[w.Key] = w.Target;
        var emptyFirst = EqlPathfinder.Engine.Analysis.Campaign.Preset("classes");
        emptyFirst.ClassOrder = []; emptyFirst.RaceOrder = [];
        emptyFirst = svc.RebuildCampaign(emptyFirst, roles);
        // A ranked race that is still locked (its line, Unlock now off), and a race row at its goal (patched below: the demo has played no reincarnation).
        var lockedFirst = EqlPathfinder.Engine.Analysis.Campaign.Preset("classes");
        lockedFirst.ClassOrder = [W("ROG", 3)]; lockedFirst.RaceOrder = [W("Troll", 3), W("Froglok", 3), W("Iksar", 3)];
        foreach (var w in lockedFirst.RaceOrder) lockedFirst.Races[w.Key] = w.Target;
        lockedFirst.Locked = ["Froglok"];
        lockedFirst = svc.RebuildCampaign(lockedFirst, roles);
        var clashFirst = EqlPathfinder.Engine.Analysis.Campaign.Preset("classes");
        clashFirst.ClassOrder = [W("ROG", 3)]; clashFirst.RaceOrder = [W("Troll", 3, true), W("Iksar", 3, true)];
        foreach (var w in clashFirst.RaceOrder) clashFirst.Races[w.Key] = w.Target;
        clashFirst = svc.RebuildCampaign(clashFirst, roles);
        foreach (var (l, n) in clashFirst.Loadouts.Select((l, n) => (l, n)).ToList()) l.Pinned = n < 1 || (n < 8 && !l.Classes.Contains("ROG")) || l.Classes.Contains("ROG") && n < 5;
        clashFirst = svc.RebuildCampaign(clashFirst, roles);
        var campDemo = JsonSerializer.Serialize(new
        {
            combos = NewPlannerView(svc, comboPlan, new(roles, false)),
            combosStart = NewPlannerView(svc, startPlan, new(roles, false)),
            combosCost = NewPlannerView(svc, costPlan, new(roles, false)),
            combosBroken = NewPlannerView(svc, brokenPlan, new(roles, false)),
            first = NewPlannerView(svc, firstPlan, new(roles, false)),
            firstAll = NewPlannerView(svc, allFirst, new(roles, false)),
            firstOnce = NewPlannerView(svc, allFirst, new(roles, false) { RaceListEmptied = EqlPathfinder.Engine.Analysis.PlannerSwitch.RaceListEmptiedLine }),
            startFirst = NewPlannerView(svc, startFirst, new(roles, false)),
            firstEmpty = NewPlannerView(svc, emptyFirst, new(roles, false)),
            firstClash = NewPlannerView(svc, clashFirst, new(roles, false)),
            firstLocked = NewPlannerView(svc, lockedFirst, new(roles, false)),
            priceAdd = svc.ComboPrice(demoPlan, Combo(false, false, true, 3, false, "PAL", "BER"), null, roles),
            priceTry = svc.ComboPrice(demoPlan, Combo(false, false, false, 3, false, "SHD", "ROG", "SHM"), null, roles),
            clashPicks = new[] { cPair.Classes[0], clashOthers[0], clashOthers[1] },
            priceClash = svc.ComboPrice(comboPlan, Combo(true, false, true, 3, false, cPair.Classes[0], clashOthers[0], clashOthers[1]), null, roles),
            options = svc.CampaignOptions(demoPlan, 0, roles),
            shortView = svc.CampaignData(shortPlan, svc.NowFor(null, false).WithHours(svc.Journeys()), roles),   // the dev render is off the beta: the answer holds the model's hours
            // The planner for everyone: a plan, and "Campaign has a new planner" over a plan and over the start page (an old plan is stored).
            plan = NewPlannerView(svc, demoPlan, new(new(EqlPathfinder.Engine.Model.ClassRoles.DefaultCarries, true), false)),
            newPlan = NewPlannerView(svc, demoPlan, new(new(EqlPathfinder.Engine.Model.ClassRoles.DefaultCarries, true), true)),
            newEmpty = NewPlannerView(svc, new EqlPathfinder.Engine.Analysis.CampaignPlan(), new(new(EqlPathfinder.Engine.Model.ClassRoles.DefaultCarries, true), true)),
        }, PageJson.Options);
        // Builds page data via the same engine builder and settings mapping as MainWindow.Refresh,
        // using new-player tour defaults with stand-ins for live-app-only fields.
        var player = new AppSettings();
        WelcomeWindow.MarkTourFinished(player);
        var pageSettings = App.SettingsForPage(player, overlaysLocked: false, arranging: false, version: "0.4.0", pendingUpdate: null,
            updatesEnabled: true, gameRunning: true, onBetaBuild: false, campaignAnswered: 0, levelingAnswered: 0, updateCheck: null, whatsNew: null) with
        { LogsDir = LogsDir, Character = logs.Key };
        var json = JsonSerializer.Serialize(PageData.Build(svc, snap, demoPlan, pageSettings), PageJson.Options);
        // The beta's Home (compare-by-band): the same page data built as a beta copy on a beta build, only its reinc.bandHome kept.
        var bandJson = JsonSerializer.Serialize(PageData.Build(svc, snap, demoPlan, pageSettings with { Beta = true, OnBetaBuild = true }), PageJson.Options);
        var bandReinc = JsonDocument.Parse(bandJson).RootElement.GetProperty("reinc");
        var bandDemo = bandReinc.TryGetProperty("bandHome", out var bh) ? bh.GetRawText() : "null";
        if (Environment.GetEnvironmentVariable("EQLPATHFINDER_PREVIEW_BAND") is { Length: > 0 } bandFile && File.Exists(bandFile)) bandDemo = File.ReadAllText(bandFile);   // a route ahead from a file (a test's made-up relevel), for a log with none
        var nowDemo = bandReinc.TryGetProperty("now", out var nd) ? nd.GetRawText() : "null";   // the answer as the engine sends it
        var raceDemos = LevelRaceDemos(bh.ValueKind == JsonValueKind.Object ? bh : null);
        // Loot's rows as the window answers the page's "loot" (MainWindow.SendLoot): an answer, not part of the page data.
        var lootMsg = JsonSerializer.Serialize(new { kind = "loot", rows = svc.AllLootCompact() }, PageJson.Options);
        var web = Path.Combine(AppContext.BaseDirectory, "web");
        var html = File.ReadAllText(Path.Combine(web, "index.html"));
        // The Sharing preview as it would come back from the window (a fixed salt: the preview is only rendered here).
        var shareDemo = MainWindow.SharePreviewMessage(svc.SharePayload("0.8.0", new byte[16]));
        // The Ask page's answers as the window would send them: the default question, a farm at 50 and at 46, a difficulty.
        string AskMsg(EqlPathfinder.Engine.Analysis.AskQuery q) => JsonSerializer.Serialize(svc.AskPage(q), PageJson.Options);
        var askDemo = "{" + string.Join(",", new (string, EqlPathfinder.Engine.Analysis.AskQuery)[]
        {
            ("level", new(null, null, null, null, null, null, null)), ("range", new("level", 20, 30, "fast", null, null, null)),
            ("motes", new("level", 46, 50, "motes", null, null, null)), ("farm50", new("farm", null, null, null, 50, "patch", null)),
            ("farm46", new("farm", null, null, null, 46, "patch", null)), ("diff", new("diff", null, null, null, 44, null, null)),
            ("dmg", new("dmg", null, null, null, 46, null, null)), ("pool", new("level", 11, 34, "fast", null, null, null)),
            ("open", new("level", 11, 34, "fast", null, null, null, "open")), ("dmg20", new("dmg", null, null, null, 20, null, null)),
            ("places", new("places", null, null, null, null, "all", null)), ("places-patch", new("places", null, null, null, null, "patch", null)),
            ("farm31", new("farm", null, null, null, 31, "all", null)), ("farm40", new("farm", null, null, null, 40, "all", null)),
            // Two contrast cases: a local-only zone and a community-only zone.
            ("diff-mine", new("diff", null, null, null, 44, null, "Lair of the Splitpaw|31")), ("diff-pool", new("diff", null, null, null, 44, null, "Plane of Hate|46")),
        }.Select(x => $"\"{x.Item1}\":{AskMsg(x.Item2)}")) + "}";
        // The Upgrades page as the window would answer it: the real inventory export, a demo bank, an item +5 to +10.
        var demoBank = new EqlPathfinder.Engine.Upgrades.MoteBank { EnteredAt = DateTime.Now.AddHours(-2), Vtps = 2 };
        (demoBank.Motes[5], demoBank.Motes[6], demoBank.Motes[8]) = (429, 4, 2);
        (demoBank.Fragments[5], demoBank.Fragments[6], demoBank.Fragments[7], demoBank.Fragments[8], demoBank.Fragments[9], demoBank.Fragments[10]) = (40, 6, 2, 2, 1, 1);
        string UpgradeDemo(object request) => JsonSerializer.Serialize(UpgradePage.Build(logs, demoBank, svc.BankEventsAfter(demoBank.EnteredAt.Value),
            JsonSerializer.SerializeToElement(request)), PageJson.Options);
        var upgradeDemo = UpgradeDemo(new { target = "gear", tier = 5, progress = 0, goal = 10, vtps = 0 });
        // Three copies, +5 (worn, 12 points in), +5 and +3, merged on the way to +9 with a VTP.
        var upgradeCopies = UpgradeDemo(new
        {
            target = "gear",
            tier = 5,
            progress = 12,
            goal = 9,
            vtps = 1,
            copies = new object[] { new { tier = 5, progress = 0 }, new { tier = 3, progress = 0 } }
        });
        // preview.html is also opened in Chrome (the app-screenshots skill), where no window is behind the page. There, and
        // only there, a stand-in goes in before core.js looks for the window: the engine's, the one text the page tests
        // run in headless Edge on every check. In WebView2 the real chrome.webview is there and it does nothing.
        const string coreScript = "<script src=\"js/core.js\"></script>";
        if (!html.Contains(coreScript)) throw new InvalidOperationException("index.html no longer loads js/core.js the way the preview expects");
        html = html.Replace(coreScript, "<script>\n" + WindowStandIn.Script + "\n</script>\n" + coreScript);
        // The window's messages, inlined: the page data, then Loot's rows. The off-screen WebView2 below posts them itself,
        // so here they go only to the stand-in (it alone keeps what's posted) and never arrive twice. Nothing is caught: a
        // listener that throws shows in the console, as it would in the app.
        html = html.Replace("</body>", $"<script>window.shareDemo = {shareDemo}; window.askDemo = {askDemo}; window.upgradeDemo = {upgradeDemo}; " +
            $"window.upgradeCopies = {upgradeCopies}; window.campDemo = {campDemo}; window.bandDemo = {bandDemo}; window.nowDemo = {nowDemo}; window.raceDemos = {raceDemos}; window.previewMessages = [{json}, {lootMsg}]; " +
            "if (window.chrome.webview.posted) for (const m of window.previewMessages) window.chrome.webview.dispatchEvent(new MessageEvent(\"message\", { data: m }));</script></body>");
        File.WriteAllText(Path.Combine(outDir, "preview.html"), html);
        Directory.CreateDirectory(Path.Combine(outDir, "fonts"));
        foreach (var f in Directory.GetFiles(Path.Combine(web, "fonts"))) File.Copy(f, Path.Combine(outDir, "fonts", Path.GetFileName(f)), true);
        File.Copy(Path.Combine(web, "welcome.html"), Path.Combine(outDir, "welcome.html"), true);
        // The page's stylesheet and one script per page (web/js), beside preview.html as in the app.
        File.Copy(Path.Combine(web, "app.css"), Path.Combine(outDir, "app.css"), true);
        Directory.CreateDirectory(Path.Combine(outDir, "js"));
        foreach (var f in Directory.GetFiles(Path.Combine(web, "js"))) File.Copy(f, Path.Combine(outDir, "js", Path.GetFileName(f)), true);

        CaptureWeb(outDir, "main", 1274, 757, "preview.html", async (core, shot) =>
        {
            // Delivers messages through WebView2 just like MainWindow.Refresh so broken listeners fail visibly.
            core.PostWebMessageAsJson(json);
            core.PostWebMessageAsJson(lootMsg);
            // Wait for the page to have taken both, by name (the page declares them with let, so they aren't on window;
            // typeof, so a core.js that didn't load reads as not taken), five seconds at most, and go on either way: a
            // broken listener must leave shots to look at, never a run that hangs.
            const string hasData = "(typeof data !== 'undefined' && data != null)", hasLoot = "(typeof lootRows !== 'undefined' && lootRows != null)";
            bool arrived = false;
            for (int i = 0; i < 50 && !(arrived = await core.ExecuteScriptAsync($"{hasData} && {hasLoot}") == "true"); i++) await Task.Delay(100);
            if (!arrived)
            {
                // Never blank pages beside an empty main-js-errors.txt: the run says so itself. Whether WebView2 hands a
                // listener's throw to window's error event hasn't been seen, so the thrown error is in that file only
                // if it does; this line is there either way.
                var missing = await core.ExecuteScriptAsync(hasData) == "true" ? "Loot's rows never arrived" : "the page data never arrived";
                await core.ExecuteScriptAsync("(window.__errors = window.__errors || []).push(" +
                    JsonSerializer.Serialize($"--snapshot: {missing}: core.js's listener hadn't taken what was posted after 5 seconds") + ")");
            }
            // The tiles the window answers when the page asks (MainWindow.SendTiles), for the filter the page opens with: Loot's, and Visits' over the rows it shows.
            var shownIds = JsonSerializer.Deserialize<List<string>>(await core.ExecuteScriptAsync("shownCrawlIds")) ?? [];
            core.PostWebMessageAsJson(JsonSerializer.Serialize(new { kind = "lootTiles", answer = svc.LootTilesFor(new EqlPathfinder.Engine.Analysis.LootFilter()) }, PageJson.Options));
            // Visits' tiles are asked again for each filter a shot sets: the answer for the rows the page shows then, numbered as the page numbered its question.
            async Task AnswerCrawlTiles()
            {
                var ids = JsonSerializer.Deserialize<List<string>>(await core.ExecuteScriptAsync("shownCrawlIds")) ?? [];
                int n = int.TryParse(await core.ExecuteScriptAsync("crawlTilesN"), out var nn) ? nn : 0;
                core.PostWebMessageAsJson(JsonSerializer.Serialize(new { kind = "crawlTiles", n, answer = new { tiles = svc.CrawlTilesFor(ids) } }, PageJson.Options));
                await Task.Delay(300);
            }
            await AnswerCrawlTiles();
            await core.ExecuteScriptAsync(DemoFillScript);
            foreach (var k in new[] { "level", "range", "motes", "farm50", "farm46", "diff", "dmg", "pool", "open", "dmg20", "places", "places-patch", "farm31", "farm40", "diff-mine", "diff-pool" })
            {
                await core.ExecuteScriptAsync($"show('ask'); askAnswer = window.askDemo['{k}']; renderAsk(); document.querySelector('#main').scrollTop = 0");
                await shot("ask-" + k);
            }
            // The card's three (i)s, opened on the plain answer, with the shared numbers of a player who shares (made-up, as the mock-up's).
            await core.ExecuteScriptAsync("show('ask'); askAnswer = window.askDemo['level']; askAnswer.community = { players: 13, crawls: 3639, stretches: 558, generated: new Date().toISOString(), minPlayers: 2, minCrawls: 5, maxShare: 0.2, leftYouOut: true, youAndOne: ['Befallen D1', 'Befallen D2', 'Befallen D4'] }; renderAsk(); document.querySelector('#main').scrollTop = 0");
            await shot("ask-sources");
            foreach (var tip in new[] { "askLeftOut", "askShared", "askMethod" })
            {
                await core.ExecuteScriptAsync($"document.querySelector('[data-info=\"{tip}\"]')?.click()");
                await shot("ask-sources-" + tip);
                await core.ExecuteScriptAsync("document.querySelector('#infoPop [data-info-close]')?.click()");
            }
            await core.ExecuteScriptAsync("askAnswer.community.leftYouOut = false; renderAsk()");
            await shot("ask-sources-not-sharing");
            await core.ExecuteScriptAsync("askAnswer.sources = { ...askAnswer.sources, instances: 0, open: 0, grouped: 0 }; askAnswer.community = null; askAnswer.leftOut = 0; renderAsk()");
            await shot("ask-sources-new-player");
            // Ask's Your route (beta): the saved Balanced route, with two pins and the token at 3 of 5 (made-up numbers, as the mock-up's).
            await core.ExecuteScriptAsync("data.route = " + DemoRoute + "; askState.q = 'level'; askAnswer = window.askDemo['level']; routeOther = true; show('ask'); renderAsk(); document.querySelector('#main').scrollTop = 0");
            await core.ExecuteScriptAsync("document.querySelector('[data-route-use]').scrollIntoView({ block: 'center' })");
            await shot("ask-route");
            // The guard (route-total-says-how-far): numbers all the way, so the way cards read "all the way" with no extra line.
            await core.ExecuteScriptAsync("document.querySelector('[data-route-choice]')?.scrollIntoView({ block: 'center' })");
            await shot("ask-route-ways");
            await core.ExecuteScriptAsync("routeOther = false; renderAsk(); document.querySelector('#main').scrollTop = 520");
            await shot("ask-route-pins");
            await core.ExecuteScriptAsync("document.querySelector('#main').scrollTop = 1500");
            await shot("ask-route-legs");
            // Every stop says why (stop-says-why), made-up counts: your visits, shared runs with a next best way, and both.
            await core.ExecuteScriptAsync("routeOther = false; data.route.legs.forEach((l, i) => { if (l.run || l.token) return; l.why = i % 3 === 1 ? 'your 6 visits here' : i % 3 === 2 ? `your 3 visits here · players who share: 9 runs at level ${l.from}` : `players who share: 2 runs at level ${l.from}, both solo · most at ${Math.max(l.from, l.to - 3)}–${l.to}`; l.nextBest = i % 3 === 0 && !l.pinned && !l.try ? 'Befallen D0 18–21, then Castle of Mistmoore D0 from 21 · +20 min' : null; }); renderAsk(); document.querySelector('#main').scrollTop = 520");
            await shot("ask-route-why");
            // A token fit that saves time reads "N min quicker ... with the token"; with Fit the rest off no card has a token line.
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; routeNote = null; routeRange = null; routeOther = false; data.route = " + DemoRoute + "; data.route.token.extraHours = -5 / 60; data.route.hours = 8.32; demoFill(data.route); renderAsk(); document.querySelector('.rcards').scrollIntoView()");
            await shot("ask-route-token-quicker");
            await core.ExecuteScriptAsync("data.route = " + DemoRoute + "; data.route.token.fit = false; data.route.token.extraHours = null; data.route.hours = 8.4; data.route.t5 = 355; demoFill(data.route); renderAsk(); document.querySelector('.rcards').scrollIntoView()");
            await shot("ask-route-token-off");
            // Token runs: a run is a segment of its own on its level's tick (Fear's token run at 47), then a run after the ding with room at the bar's right end.
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; data.route = " + DemoRoute + "; " + RunDemoScript + " routeOther = false; renderAsk(); document.querySelector('#main').scrollTop = 0");
            await shot("ask-route-run");
            await core.ExecuteScriptAsync("document.querySelector('.askbar').scrollIntoView()");
            await shot("ask-route-run-legs");
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; data.route = " + DemoRoute + "; " + DingDemoScript + " renderAsk(); document.querySelector('#main').scrollTop = 0");
            await shot("ask-route-ding");
            await core.ExecuteScriptAsync("document.querySelector('.askbar').scrollIntoView()");
            await shot("ask-route-ding-legs");
            // A whole clear is more than a level: the run's segment covers the levels it plays (to the level it reaches), the next leg starts there; under a level it reads 90% at most; across 50 it says the rest is banked.
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; data.route = " + DemoRoute + "; " + SpanDemoScript("hate", 2, "One run at {f} · reaches {t}") + " routeOther = false; renderAsk(); document.querySelector('.askbar').scrollIntoView()");
            await shot("ask-route-token-over");
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; data.route = " + DemoRoute + "; " + RunDemoScript.Replace("70% of a level", "90% of a level").Replace("less = 0.7", "less = 0.9") + " routeOther = false; renderAsk(); document.querySelector('.askbar').scrollIntoView()");
            await shot("ask-route-token-under");
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; data.route = " + DemoRoute + "; " + SpanDemoScript("last", 2, "One run at {f} · reaches {t} · the rest is banked in {t}'s bar") + " routeOther = false; renderAsk(); document.querySelector('.askbar').scrollIntoView()");
            await shot("ask-route-token-cap");
            // The cap run with its time borrowed (a guess from crawls at other places) at 767 px: the longest line and the "≈" on the time.
            var capWide = Window!.Width;
            Window!.Width = 767;
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; data.route = " + DemoRoute + "; " + SpanDemoScript("last", 2, "One run at {f} · reaches {t} · the rest is banked in {t}'s bar") + " routeOther = false; (data.route.legs.find(l => l.run) || {}).source = 'a guess from your crawls at other places near level 48'; (data.route.legs.find(l => l.run) || {}).ratesRough = true; renderAsk(); document.querySelector('.askbar').scrollIntoView()");
            await Task.Delay(300);
            await shot("ask-route-token-cap-narrow");
            Window!.Width = capWide;
            // The same run at 1,150 px and 150% scaling (767 px of page): the strip and the legs stay readable.
            var wideBefore = Window!.Width;
            Window!.Width = 767;
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; data.route = " + DemoRoute + "; " + RunDemoScript + " renderAsk(); document.querySelector('#main').scrollTop = 0");
            await Task.Delay(300);
            await shot("ask-route-run-narrow");
            await core.ExecuteScriptAsync("document.querySelector('.askbar').scrollIntoView()");
            await shot("ask-route-run-narrow-legs");
            Window!.Width = wideBefore;
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; data.route = " + DemoRoute + "; renderAsk()");
            await core.ExecuteScriptAsync("routeOther = false; routeSet({ choice: 'mostMotes' }); routePrev = { key: routeKey(routeDraft), route: Object.assign({}, data.route, { choice: 'mostMotes', name: 'Most motes', hours: 10.9, t5: 583 }) }; renderAsk(); document.querySelector('.rcards').scrollIntoView()");
            await shot("ask-route-draft");
            // The window couldn't work out that pick (answered with its key and no route): the page drops it and says so.
            await core.ExecuteScriptAsync("routeRefuse(); renderAsk(); document.querySelector('[data-route-use]').scrollIntoView({ block: 'center' })");
            await shot("ask-route-refused");
            // A new player (no finished relevel, nothing saved): Balanced, the token at 0 of 5, a pin with no numbers, travel a guess.
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; routeNote = null; data.route = " + NewPlayerRoute + "; " + NewPlayerWorld + " renderAsk(); document.querySelector('.rcards').scrollIntoView()");
            await shot("ask-route-new-player");
            // Picked Like you play with no finished relevel: its card is gold, reading as Fastest until one is finished.
            await core.ExecuteScriptAsync("data.route = Object.assign(" + NewPlayerRoute + ", { savedChoice: 'likeYouPlay', savedName: 'Like you play', neverChose: false, like: null }); " + NewPlayerWorld + " routeDraft = null; routePrev = null; renderAsk(); document.querySelector('.rcards').scrollIntoView()");
            await shot("ask-route-like-no-relevel");
            await core.ExecuteScriptAsync("data.route = " + NewPlayerRoute + "; " + NewPlayerWorld + " routeDraft = null; routePrev = null; renderAsk()");
            await core.ExecuteScriptAsync("document.querySelector(\"[aria-label^='Try a place']\").scrollIntoView()");
            await shot("ask-route-new-player-legs");
            // Routes try places you know little, and See the world (routes-explore): made-up numbers on the demo route, the engine's words as the page draws them.
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; routeNote = null; routeRange = null; routeOther = false; data.route = " + DemoRoute + "; " + TryDemoScript + " renderAsk(); document.querySelector(\"[aria-label^='Try a place']\").scrollIntoView()");
            await shot("ask-route-try");
            await core.ExecuteScriptAsync("data.route = " + DemoRoute + "; data.route.tryOn = false; renderAsk(); document.querySelector('.rcards').scrollIntoView()");
            await shot("ask-route-try-off");
            await core.ExecuteScriptAsync("data.route = " + DemoRoute + "; " + WorldDemoScript + " renderAsk(); document.querySelector('.rcards').scrollIntoView()");
            await shot("ask-route-world");
            await core.ExecuteScriptAsync("document.querySelector('.askbar').scrollIntoView()");
            await shot("ask-route-world-legs");
            await core.ExecuteScriptAsync("data.route = " + DemoRoute + "; (() => { const r = data.route; r.choice = 'seeTheWorld'; r.name = 'See the world'; r.tryOn = true; r.tryPrice = null; r.world = { choice: 'seeTheWorld', token: null, kind: 'known', hours: 8.4, t5: 355, words: \"You know every place with numbers at 1–50: Balanced's route\", less: null }; r.worldNow = { kind: 'known', why: \"Every place with numbers at these levels has 3 or more of your visits, so this is Balanced's route. New places join it as players who share bring their numbers.\", routeLine: \"See the world (Balanced's places for now)\" }; r.legs.forEach(l => { l.know = 'been 12 times'; l.source = 'your visits'; l.price = null; l.note = null; }); r.hours = 8.4; r.t5 = 355; demoFill(r); })(); renderAsk(); document.querySelector('.rcards').scrollIntoView()");
            await shot("ask-route-world-known");
            // Kunark night (kunark-rehearsal): the route from 50 to 55 has no place yet while the shared counts are other levels' players: the card says so under the counts, then narrow.
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; routeNote = null; routeRange = null; routeOther = false; data.route = " + DemoRoute + "; Object.assign(data.route, { from: 50, to: 55, legs: [], gaps: [], pins: [], hours: 0, t5: 0 }); askAnswer = window.askDemo['level']; askAnswer.community = { players: 24, crawls: 4972, stretches: 0, generated: new Date().toISOString(), minPlayers: 2, minCrawls: 5, maxShare: 0.2, leftYouOut: false, youAndOne: [] }; askAnswer.communityGap = null; renderAsk(); document.querySelector('#main').scrollTop = 0");
            await shot("ask-route-kunark-none");
            { var noneWide = Window!.Width; Window!.Width = 767; await Task.Delay(300); await shot("ask-route-kunark-none-narrow"); Window!.Width = noneWide; }
            // A route's time says how far it reaches (route-total-says-how-far): one crawl at 24, so every way's hours stop at 25.
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; routeNote = null; routeRange = null; routeOther = false; data.route = " + DemoRoute + "; (() => { const r = data.route; r.from = 24; r.to = 50; r.reachesTo = 25; r.hours = 0.13; r.t5 = 0; r.moves = 0; r.travelHours = 0; if (r.travel) r.travel.moves = 0; r.gaps = Array.from({ length: 25 }, (_, i) => 25 + i); for (const c of [...r.choices, ...(r.world ? [r.world] : []), ...(r.like ? [r.like] : [])]) { c.reachesTo = 25; c.hours = 0.13; c.t5 = 0; if (c.words !== undefined) c.words = 'D1 to 25'; c.less = null; c.token = null; if (c.price !== undefined) c.price = null; } r.card = { hours: 0.13, t5: 0, token: null }; })(); renderAsk(); document.querySelector('.rcards').scrollIntoView()");
            await shot("ask-route-short");
            // Help explains routes (routes-help): the beta card with a made-up example, The math open.
            await core.ExecuteScriptAsync("data.settings.beta = true; data.settings.routes = true; data.route = " + DemoRoute + "; data.route.help = { example: \"D4 at 40 earns 95 more Major-eq than D2 for each extra hour it takes. Balanced keeps D4 while that beats twice the farm rate (2 × 50 Major-eq/h = 100), so Balanced leaves D4 at 40.\" }; renderHelpRoutes(); show('help'); const d = document.querySelector('#help-routes details'); d.open = true; document.querySelector('#help-routes').scrollIntoView({ block: 'start' }); document.querySelector('#main').scrollTop -= 20");
            await shot("help-routes");
            // The beta on, a regular build (routes off): the card is hidden like the rest of routes.
            await core.ExecuteScriptAsync("data.settings.routes = false; renderHelpRoutes(); show('help'); document.querySelector('#help-farm').scrollIntoView({ block: 'start' })");
            await shot("help-regular-build");
            // At 1.0 (routes for everyone): the card has no beta tag.
            await core.ExecuteScriptAsync("data.settings.routes = true; data.settings.routesForEveryone = true; renderHelpRoutes(); data.settings.routesForEveryone = false; show('help'); document.querySelector('#help-routes').scrollIntoView({ block: 'start' }); document.querySelector('#main').scrollTop -= 20");
            await shot("help-routes-1-0");
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; data.route = " + DemoRoute + "; renderAsk()");
            // From and To on Your route: at its default (35 to 50), then To moved to 40 (the answer cut to that range by hand, as the mock-up's).
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; routeNote = null; routeRange = null; data.route = Object.assign(" + DemoRoute + ", { from: 35 }); renderAsk(); document.querySelector('#main').scrollTop = 0");
            await shot("ask-steppers");
            await core.ExecuteScriptAsync(RangeDemoScript);
            await shot("ask-steppers-moved");
            await core.ExecuteScriptAsync("document.querySelector('[data-route-use]').scrollIntoView({ block: 'center' })");
            await shot("ask-steppers-moved-use");
            // At the ends: From at level 1 and To at the cap dim their − and +.
            await core.ExecuteScriptAsync("routeRange = null; routeDraft = null; routePrev = null; routeNote = null; data.route = Object.assign(" + DemoRoute + ", { from: 1 }); renderAsk(); document.querySelector('#main').scrollTop = 0");
            await shot("ask-steppers-at-cap");
            await core.ExecuteScriptAsync("routeRange = null; routeDraft = null; routePrev = null; data.route = " + DemoRoute + "; renderAsk()");
            // Settings → How you play, and Home's one-time beta notice (the route field as the beta sends it).
            await core.ExecuteScriptAsync("data.route = " + NewPlayerRoute + "; " + NewPlayerWorld + " show('settings'); renderSettings(); document.querySelector('#main').scrollTop = 0");
            await shot("settings-how-you-play");
            // The regular, with finished relevels: Fastest first, Like you play in the hint with its price.
            await core.ExecuteScriptAsync("data.route = Object.assign(" + DemoRoute + ", { choice: 'fastest', name: 'Fastest', savedChoice: 'fastest', savedName: 'Fastest', neverChose: true }); show('settings'); renderSettings(); document.querySelector('#main').scrollTop = 0");
            await shot("settings-how-you-play-regular");
            await core.ExecuteScriptAsync("data.settings.noticesSeen = ['usage-counts']; show('home'); renderHome(); renderHomeNotice(); document.querySelector('#main').scrollTop = 0");
            await shot("home-beta-notice");
            // At 1.0 the notice says "New: your route" and its words hold at the cap too.
            await core.ExecuteScriptAsync("data.settings.routesForEveryone = true; data.settings.noticesSeen = ['usage-counts']; $('#homeNotice').dataset.key = ''; renderHomeNotice(); document.querySelector('#main').scrollTop = 0");
            await shot("home-notice-1-0");
            await core.ExecuteScriptAsync("data.settings.routesForEveryone = false; $('#homeNotice').dataset.key = ''");
            await core.ExecuteScriptAsync("data.settings.noticesSeen = ['usage-counts', 'how-you-level']; renderHomeNotice()");
            // The beta's kind line gives the route in force, not why the old default was chosen.
            await core.ExecuteScriptAsync("data.route = Object.assign(" + DemoRoute + ", { choice: 'fastest', name: 'Fastest', savedChoice: 'fastest', savedName: 'Fastest', neverChose: true }); show('home'); renderHome(); document.querySelector('#main').scrollTop = 0");
            await shot("home-route-line");
            // A Reward Chest's estimate in the level (chest-xp-in-the-level), made-up numbers: ≈ 49.52, held at ≈ 49.95, and after the ding no mark.
            // The Where to level card is the beta's: routes on, with the band answer (the page's own when the log gave one, else the demo's).
            await core.ExecuteScriptAsync("window.chestSaved = { beta: data.settings.beta, routes: data.settings.routes, band: data.reinc.bandHome, mode: data.reinc.homeNow?.mode }; data.settings.beta = true; data.settings.routes = true; data.reinc.bandHome = data.reinc.bandHome ?? window.bandDemo; if (data.reinc.homeNow) data.reinc.homeNow.mode = 'relevel';");
            // EQLPATHFINDER_PREVIEW_HOME=<shot name>: Home as the made-up log gives it, untouched (a chest opened at the cap: home-cap-chest; Kunark's first night: home-kunark-chest).
            if (Environment.GetEnvironmentVariable("EQLPATHFINDER_PREVIEW_HOME") is { Length: > 0 } homeShot)
            {
                await core.ExecuteScriptAsync("show('home'); renderHome(); document.querySelector('#main').scrollTop = 0;");
                await shot(homeShot);
            }
            await core.ExecuteScriptAsync("{ const f = bandRoute(data.reinc.bandHome).first; if (f?.[0]) { f[0].why = { long: 'players who share: 2 runs at level 18, both solo · most at 22–25' }; f[0].nextBest = { line: 'Befallen D0 18–21, then Castle of Mistmoore D0 from 21 · +20 min' }; if (f[1]) f[1].why = { short: 'your 6 visits' }; } show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; }");
            await shot("home-where-why");
            foreach (var (name, level, estimated, chest) in new[] { ("home-chest", 49.52, "true", 26), ("home-chest-held", 49.95, "true", 9), ("home-chest-dinged", 49.04, "false", 0) })
            {
                await core.ExecuteScriptAsync($"{{ const n = data.reinc.journeyRaces.now?.now; if (n) Object.assign(n, {{ level: {level.ToString(System.Globalization.CultureInfo.InvariantCulture)}, levelEstimated: {estimated}, chestPercent: {chest} }}); show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; }}");
                await shot(name);
            }
            // per-character-xp: Home in its three states, from a made-up reinc.trioNow (the engine's own words are what the page reads): best effort below the cap
            // with its (i) open, best effort at the cap, and no trio known at the cap and below it, with the XP it holds. The sure state is main-home.png.
            await core.ExecuteScriptAsync("window.pcxSaved = JSON.stringify([data.reinc.trioNow ?? null, data.reinc.homeNow, data.snapshot.trio, data.reinc.currentTrio, data.reinc.journeyRaces.now?.now?.level, data.reinc.journeyRaces.now?.now?.levelEstimated])");
            const string Pcx = "const t = JSON.parse(window.pcxSaved); ";
            string PcxTrio(string state, string? from, bool settles, double held = 0, int heldLevel = 0, bool changed = false) =>
                $"data.reinc.trioNow = {{ state: '{state}', from: {(from == null ? "null" : $"'{from}'")}, trio: {(state == "unknown" ? "null" : "['SHD','WIZ','ENC']")}, settles: {(settles ? "true" : "false")}, full: false, held: {held.ToString(System.Globalization.CultureInfo.InvariantCulture)}, heldLevel: {heldLevel}, classChanged: {(changed ? "true" : "false")} }}; ";
            // Below the cap for real: a relevel on now at level 30 with no crawl yet and the route answer (Home's Where to level card, as the 1.0 shots draw it); the chest shots above stay at 50 on this demo.
            const string pcxBelow = "window.pcxLv = JSON.stringify([data.snapshot.level, data.reinc.currentLevel, data.reinc.now]); data.snapshot.trio = 'SHD/WIZ/ENC'; data.reinc.currentTrio = 'SHD/WIZ/ENC'; data.snapshot.level = 30; data.reinc.currentLevel = 30; data.reinc.now = Object.assign({}, window.nowDemo, { level: 30.4, place: { level: 30.4, estimated: false, chestPercent: 0 } }); const h = JSON.parse(JSON.stringify(data.reinc.homeNow)); h.mode = 'relevel'; h.level = 30; h.capFill = null; h.now = { trio: 'SHD/WIZ/ENC', trioKey: 'ENC/SHD/WIZ', race: 'Dark Elf', reincarnated: '2026-12-04T00:00:00', number: 13, level: 30, journeyIndex: null }; data.reinc.homeNow = h; ";
            await core.ExecuteScriptAsync("{ " + Pcx + PcxTrio("bestEffort", "carried", true) + pcxBelow + "homePick = null; show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; }");
            await shot("home-best-effort");
            await core.ExecuteScriptAsync("document.querySelector('#homeHero .infotip[data-info=trioPlace]')?.click()");
            await Task.Delay(400);
            await shot("home-best-effort-info");
            await core.ExecuteScriptAsync("document.querySelector('#infoPop [data-info-close]')?.click()");
            await core.ExecuteScriptAsync("{ const [l, cl, nw] = JSON.parse(window.pcxLv); data.snapshot.level = l; data.reinc.currentLevel = cl; data.reinc.now = nw; const sv = JSON.parse(window.pcxSaved); data.reinc.homeNow = sv[1]; data.snapshot.trio = sv[2]; data.reinc.currentTrio = sv[3]; }");
            await core.ExecuteScriptAsync("{ " + Pcx + PcxTrio("bestEffort", "carried", true) + "const h = JSON.parse(JSON.stringify(data.reinc.homeNow)); h.mode = 'farming'; h.level = 50; h.capFill = { plan: 'levelsOn', run: null, cap: 50, expansion: 'Kunark', day: '2026-12-08', bar: 77, barWords: '77%', full: false, estimated: false, floor: false, leg: { choice:'fastest', place:'Plane of Fear', zone:'Plane of Fear', difficulty:null, hours:1.3, atMost:false, noNumbers:false, from:77, crawls:6, source:'your visits', moves:0, minutesPerMove:2, since:null } }; data.reinc.homeNow = h; data.snapshot.trio = 'SHD/WIZ/ENC'; data.reinc.currentTrio = 'SHD/WIZ/ENC'; homePick = null; show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; }");
            await shot("home-cap-best-effort");
            await core.ExecuteScriptAsync("{ " + Pcx + PcxTrio("unknown", null, true, 7, 50, true) + "const h = JSON.parse(JSON.stringify(data.reinc.homeNow)); h.capFill = null; h.loadout = { slot: 2, state: 'classes' }; data.reinc.homeNow = h; homePick = null; show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; }");
            await shot("home-cap-unknown");
            await core.ExecuteScriptAsync("{ " + Pcx + PcxTrio("unknown", null, true, 12, 30, true) + "const h = JSON.parse(JSON.stringify(data.reinc.homeNow)); h.mode = 'classes'; h.level = 30; h.now = null; h.capFill = null; h.loadout = { slot: 2, state: 'classes' }; data.reinc.homeNow = h; data.snapshot.race = 'Dark Elf'; show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; }");
            await shot("home-unknown");
            await core.ExecuteScriptAsync("{ const [tn, h, st, ct, lv, est] = JSON.parse(window.pcxSaved); data.reinc.trioNow = tn; data.reinc.homeNow = h; data.snapshot.trio = st; data.reinc.currentTrio = ct; const n = data.reinc.journeyRaces.now?.now; if (n) Object.assign(n, { level: lv, levelEstimated: est }); homePick = null; show('home'); renderHome(); }");
            // stops-read-in-runs: the pages read in runs (made-up counts, the engine's own words); the plain shots above and below are the stops with no source line, as today.
            const string AskRuns = "routeDraft = null; routePrev = null; routeNote = null; routeRange = null; routeOther = false; data.settings.beta = true; data.settings.routes = true; data.route = " + DemoRoute + "; askState.q = 'level'; askAnswer = window.askDemo['level']; show('ask'); ";
            string Legs(string json, string chip = "null") => $"(() => {{ const r = data.route; r.legs = {json}; r.gaps = []; r.noCrawls = false; r.from = r.legs[0].from; r.to = r.legs.at(-1).to; r.hours = r.legs.reduce((a, l) => a + l.hours, 0); const g = r.token.chips.find(c => c.short === 'Guk'); if ({chip} && g) Object.assign(g, {chip}); demoFill(r); }})(); renderAsk(); ";
            await core.ExecuteScriptAsync(AskRuns + Legs(RunsDemo.Runs(), RunsDemo.GukChip()) + "document.querySelector('.askbar').scrollIntoView()");
            await shot("ask-route-runs");
            await core.ExecuteScriptAsync("document.querySelector('.rcards').scrollIntoView()");
            await shot("ask-route-token");
            await core.ExecuteScriptAsync("document.querySelector('.askbar').scrollIntoView(); document.querySelector('.askleg .infotip')?.scrollIntoView({ block: 'center' })");
            await Task.Delay(400);
            await core.ExecuteScriptAsync("document.querySelector('.askleg .infotip')?.click()");
            await shot("ask-route-info");
            await core.ExecuteScriptAsync("document.querySelector('#infoPop [data-info-close]')?.click()");
            await core.ExecuteScriptAsync(AskRuns + Legs(RunsDemo.Sources()) + "document.querySelector('.askbar').scrollIntoView()");
            await shot("ask-route-sources");
            await core.ExecuteScriptAsync(AskRuns + "data.route.legs = []; data.route.gaps = []; data.route.noCrawls = true; data.route.hours = 0; renderAsk(); document.querySelector('#main').scrollTop = 0");
            await shot("ask-route-empty");
            await core.ExecuteScriptAsync(AskRuns + Legs(RunsDemo.Runs(), RunsDemo.GukChip()) + "routeRange = { from: 35, to: 42 }; routePrev = null; renderAsk(); document.querySelector('.askbar').scrollIntoView()");
            await shot("ask-route-waiting");
            var runsWide = Window!.Width;
            Window!.Width = 767;
            await core.ExecuteScriptAsync(AskRuns + Legs(RunsDemo.Runs("The Ruins of Old Paineel D4"), RunsDemo.GukChip()) + "document.querySelector('.askbar').scrollIntoView()");
            await Task.Delay(300);
            await shot("ask-route-narrow");
            Window!.Width = runsWide;
            // Home: the Where to level card, its side card and Up next in runs; no numbers at all; at 150% with the longest place name.
            const string HomeRuns = "data.settings.beta = true; data.settings.routes = true; data.reinc.bandHome = JSON.parse(JSON.stringify(window.bandDemo)); if (data.reinc.homeNow) data.reinc.homeNow.mode = 'relevel'; ";
            File.WriteAllText(Path.Combine(outDir, "main-runs-home.txt"), await core.ExecuteScriptAsync("(() => { try { " + HomeRuns + RunsDemo.HomeScript() + " show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; return 'ok'; } catch (e) { return String(e.stack); } })()"));
            await shot("home-where-runs");
            await core.ExecuteScriptAsync("document.querySelector('#upNext')?.scrollIntoView({ block: 'center' })");
            await shot("home-upnext-runs");
            await core.ExecuteScriptAsync("document.querySelector('[aria-label=\"Your time at each place\"]')?.scrollIntoView({ block: 'center' })");
            await shot("home-side-runs");
            await core.ExecuteScriptAsync(HomeRuns + RunsDemo.HomeScript() + "data.route = " + DemoRoute + "; data.route.noCrawls = true; { const t = data.reinc.bandHome.toGo; t.strip = []; t.first = []; t.hours = 0; } show('home'); renderHome(); document.querySelector('#main').scrollTop = 0");
            await shot("home-where-empty");
            await core.ExecuteScriptAsync(HomeRuns + RunsDemo.HomeScript(today: true) + " show('home'); renderHome(); document.querySelector('#main').scrollTop = 0");
            await shot("home-where-today");
            Window!.Width = 767;
            await core.ExecuteScriptAsync(HomeRuns + RunsDemo.HomeScript("The Ruins of Old Paineel") + " show('home'); renderHome(); document.querySelector('#main').scrollTop = 0");
            await Task.Delay(300);
            await shot("home-where-narrow");
            Window!.Width = runsWide;
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; routeRange = null; data.route = null; data.reinc.bandHome = window.bandDemo");
            await core.ExecuteScriptAsync("{ const c = window.chestSaved; data.settings.beta = c.beta; data.settings.routes = c.routes; data.reinc.bandHome = c.band; if (data.reinc.homeNow) data.reinc.homeNow.mode = c.mode; }");
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; data.route = null; askAnswer = window.askDemo['level']; renderAsk()");
            // Every place at level 44 (the planes, open from 46, stay out).
            await core.ExecuteScriptAsync("askAnswer = window.askDemo['places']; placeLevel = 44; renderAsk(); document.querySelector('[data-ask-step=place]').scrollIntoView()");
            await shot("ask-places-41");
            // Help's "What's coming" from the live server, as the window would answer (a developer check: network is fine).
            string roadmap = "null";
            try
            {
                using var http = new System.Net.Http.HttpClient();
                roadmap = System.Text.Json.JsonDocument.Parse(await http.GetStringAsync(EqlPathfinder.Engine.Sharing.ShareProtocol.DefaultApi + "/v1/roadmap"))
                    .RootElement.GetProperty("items").GetRawText();
            }
            catch (Exception ex) { Console.Error.WriteLine("roadmap: " + ex.Message); }
            foreach (var p in new[] { "home", "campaign", "roster", "crawls", "loot", "relevels", "help", "settings" })
            {
                await core.ExecuteScriptAsync($"show('{p}')" + (p == "help" ? $"; roadmapItems = {roadmap}; renderRoadmap();" : ""));
                // Visits with open-world rows added (open-world-visits): Plane of Hate (open world) with no check or chest, a row at 50 with its bar, an Unknown zone row; made-up numbers.
                if (p == "crawls") { await core.ExecuteScriptAsync("{ show('crawls'); document.querySelector('#hideShort').checked = false; const b = data.history.find(v => v.kind === 'leveling' && !v.openWorld) ?? data.history[0]; const mk = (o) => Object.assign(structuredClone(b), { openWorld: true, unknownZone: false, completed: false, chestT5: 0, difficulty: null, baseZone: 'The Plane of Hate', zone: 'The Plane of Hate', farmVerdict: null, pace: null, placeVerdict: null, betterPlace: null, gain: 'levels', killLevels: 0.31, rewardLevels: 0, rewardSizing: false, rewardEstimated: false, lostAt: null, capRose: false, afterMinutes: 0, outsideMinutes: 0 }, o); const t = new Date(data.history[0].start).getTime() + 3600000; window.owSaved = data.history.length; data.history.unshift(mk({ id: 'o-1', start: new Date(t + 600000).toISOString(), levelStart: 49, levelEnd: 50, gain: 'ding', killLevels: 0.31, capBar: 1, kills: 26, wholeMinutes: 24, activeMinutes: 15, dingMinutes: 15, levelsPerHour: 1.2 }), mk({ id: 'o-2', start: new Date(t + 1800000).toISOString(), levelStart: 50, levelEnd: 50, gain: 'bar', killLevels: 0, capBar: 23, levelsPerHour: null, kills: 61, wholeMinutes: 41 }), mk({ id: 'o-3', start: new Date(t + 3000000).toISOString(), baseZone: '', zone: '', unknownZone: true, levelStart: 47, levelEnd: 47, killLevels: 0.2, kills: 14, wholeMinutes: 12, levelsPerHour: 1.0 })); renderCrawls(); }"); await AnswerCrawlTiles(); }
                await shot(p);
                if (p == "crawls") await core.ExecuteScriptAsync("{ data.history.splice(0, data.history.length - window.owSaved); renderCrawls(); }");
                // History-fighting-time (made-up numbers): at the cap the row starts on Major-eq and Fighting; then the table scrolled to its right end with a
                // visit that has a usual (grey bar and tick), one with none, one with no damage and one counted the older way.
                if (p == "crawls")
                {
                    await core.ExecuteScriptAsync("{ const n = data.history.reduce((a, v) => !a || v.start > a.start ? v : a, null); window.gainSaved = n.gain; n.gain = 'bar'; renderCrawls(); }");
                    await shot("crawls-cap");
                    await core.ExecuteScriptAsync("{ const n = data.history.reduce((a, v) => !a || v.start > a.start ? v : a, null); n.gain = window.gainSaved; renderCrawls(); }");
                    await core.ExecuteScriptAsync("{ const b = data.history[0], t = new Date(b.start).getTime(); const mk = (id, min, o) => Object.assign(structuredClone(b), { id, start: new Date(t + min * 60000).toISOString(), damage: 240000, topAbilities: [{ key: 'melee', value: 98400 }, { key: 'pet melee', value: 64800 }, { key: 'Ice Comet', value: 28800 }, { key: 'Flame Lick', value: 19200 }], fightMinutes: 9.8, fightDps: 412, dps: 236, takenPerSecond: 61, betweenSeconds: 7, fightOldCount: false, fightUsual: 380, fightUsualRuns: 6, fightUsualLevels: 'levels 36–40' }, o); data.history.unshift(mk('f-usual', 1, {}), mk('f-nousual', 2, { fightUsual: null, fightUsualRuns: 1 }), mk('f-nodmg', 3, { fightMinutes: null, fightDps: null, dps: null, takenPerSecond: null, betweenSeconds: null, fightUsual: null }), mk('f-old', 4, { fightOldCount: true, fightUsual: null, fightUsualRuns: 0, fightMinutes: 14.1, fightDps: 284 })); renderCrawls(); document.querySelector('#crawlTable').parentElement.scrollLeft = 99999; }");
                    await shot("crawls-right");
                    await core.ExecuteScriptAsync("{ data.history.splice(0, 4); document.querySelector('#crawlTable').parentElement.scrollLeft = 0; renderCrawls(); }");
                }
            }
            // Home in an open-world visit (open-world-visits): the place tile names "Plane of Hate (open world)", no "levels faster" chip; made-up numbers.
            await core.ExecuteScriptAsync("{ show('home'); window.owHome = JSON.stringify([data.snapshot.current, data.snapshot.pace]); const s = data.snapshot; s.current = Object.assign({}, s.current ?? {}, { openWorld: true, baseZone: 'The Plane of Hate', zone: 'The Plane of Hate', difficulty: null, state: 'active', levelStart: 49 }); s.pace = Object.assign({}, s.pace ?? {}, { place: null, kind: 'leveling', run: Object.assign({}, s.pace?.run ?? {}, { xp: 'normal' }) }); renderHome(); [...document.querySelectorAll('.ptile')].find(x => /the place/.test(x.textContent))?.scrollIntoView({ block: 'center' }); }");
            await shot("home-open-world");
            await core.ExecuteScriptAsync("{ const [c, p] = JSON.parse(window.owHome); data.snapshot.current = c; data.snapshot.pace = p; renderHome(); document.querySelector('#main').scrollTop = 0; }");
            // Home on a loadout the app hasn't met, and one whose classes changed (current-loadout), as the engine would send them, with the open relevels it already has.
            foreach (var (name, script) in new[]
            {
                ("home-newloadout", "m: 'newloadout', s: 'new', lv: null, race: null"),
                ("home-newloadout-ding", "m: 'newloadout', s: 'new', lv: 11, race: null"),
                ("home-classes-changed", "m: 'classes', s: 'classes', lv: 10, race: 'Barbarian'"),
            })
            {
                await core.ExecuteScriptAsync($"window.loSaved ??= JSON.stringify([data.reinc.homeNow, data.snapshot.trio, data.snapshot.race, data.snapshot.level, data.reinc.currentTrio]); {{ const o = {{ {script} }}; const [h, t, rc, l, ct] = JSON.parse(window.loSaved); data.reinc.homeNow = Object.assign(h, {{ mode: o.m, loadout: {{ slot: 6, state: o.s }}, level: o.lv }}); data.snapshot.trio = null; data.reinc.currentTrio = null; data.snapshot.race = o.race; data.snapshot.level = o.lv; show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; }}");
                await shot(name);
            }
            // At the cap, farming, with the classes changed: the farming card says so under its trio line.
            await core.ExecuteScriptAsync("{ " + PcxTrio("unknown", null, true, 7, 50, true) + "const [h, t, rc, l, ct] = JSON.parse(window.loSaved); data.reinc.homeNow = Object.assign(h, { mode: 'farming', loadout: { slot: 6, state: 'classes' }, level: 50 }); data.snapshot.trio = null; data.reinc.currentTrio = null; data.snapshot.race = 'Barbarian'; data.snapshot.level = 50; Object.assign(data.snapshot.session, { capBar: 71, capEstimated: true }); homePick = null; show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; }");
            await shot("home-farming-classes-changed");
            await core.ExecuteScriptAsync("{ const [h, t, rc, l, ct] = JSON.parse(window.loSaved); data.reinc.homeNow = Object.assign(h, { mode: 'farming', loadout: { slot: 6, state: 'new' }, level: 50 }); data.snapshot.trio = null; data.reinc.currentTrio = null; data.snapshot.race = null; data.snapshot.level = 50; homePick = null; show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; }");
            await shot("home-farming-new-loadout");
            // Below the cap on a relevel reincarnated and not played yet (home-below-cap-state): the engine's row heads the card, the other open relevels are Parked.
            await core.ExecuteScriptAsync("{ const [h, t, rc, l, ct] = JSON.parse(window.loSaved); const un = h.parked.find(p => p.journeyIndex == null) ?? h.parked[0]; data.reinc.homeNow = Object.assign(h, { mode: 'relevel', now: un, parked: h.parked.filter(p => p !== un).concat(h.now ? [h.now] : []), loadout: { slot: 6, state: 'known' }, level: un.level }); data.snapshot.trio = un.trio; data.reinc.currentTrio = un.trio; data.snapshot.race = un.race; data.snapshot.level = un.level; data.reinc.currentLevel = un.level; { const rt = data.reinc.home.route, ls = rt.legs.filter(x => x.to > un.level).map((x, i) => i ? x : Object.assign({}, x, { from: un.level })); data.reinc.home.route = Object.assign({}, rt, { from: un.level, legs: ls, minutes: rt.minutes * (rt.to - un.level) / (rt.to - rt.from) }); data.reinc.homeKind = Object.assign({}, data.reinc.homeKind, { source: 'last', trio: h.parked[0]?.trio ?? un.trio }); } homePick = null; show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; }");
            await shot("home-unplayed");
            // Kunark day one (route-kunark-day-one): a trio at 51 with no reincarnation, the engine's relevel from the old cap (pastCap 50) to Kunark's 55, no hours yet.
            await core.ExecuteScriptAsync("{ const [h, t, rc, l, ct] = JSON.parse(window.loSaved); window.dayOneSaved = JSON.stringify([data.reinc.levelCap, data.reinc.home.route]); data.reinc.levelCap = 55; window.dayOneNew = JSON.stringify(data.reinc.newLevels ?? null); data.reinc.newLevels = { expansion: 'Kunark', day: '2026-12-08', from: 50, to: 55, rank: 0 }; const d1 = { trio: 'PAL/MNK/SHM', trioKey: 'PAL/MNK/SHM', race: 'Iksar', reincarnated: '2026-12-08T00:00:00', number: 0, level: 51, journeyIndex: null, pastCap: 50, toGo: 4 }; data.reinc.homeNow = Object.assign(h, { mode: 'relevel', now: d1, parked: [], loadout: { slot: 6, state: 'known' }, level: 51 }); data.snapshot.trio = d1.trio; data.reinc.currentTrio = d1.trio; data.snapshot.race = 'Iksar'; data.snapshot.level = 51; data.reinc.currentLevel = 51; data.reinc.home.route = Object.assign({}, data.reinc.home.route, { from: 51, to: 55, legs: [], minutes: 0 }); homePick = null; show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; }");
            // Played past 50 (kunark-day-one-pace): the engine's leveling, with 1.2 h and 1.6 levels an hour; then the (i) on the levels to go, too little to rate, and numbers arriving for 51-54.
            await core.ExecuteScriptAsync("{ window.dayOneLv = { trioKey: 'MNK/PAL/SHM', members: ['MNK', 'PAL', 'SHM'], from: 50, to: 51, activeHours: 1.2, levels: 1.92, kills: 80, finished: true, levelsPerHour: 1.6, noUsualFrom: 51, noUsualTo: 55, legs: [{ baseZone: 'Kunark place', difficulty: 0, levelFrom: 50, levelTo: 51, crawls: 6, activeMinutes: 72, levels: 1.92, t5: 0, kind: 'crawl' }] }; data.reinc.homeNow.leveling = window.dayOneLv; renderHome(); }");
            await shot("home-kunark-day-one");
            await core.ExecuteScriptAsync("{ document.querySelector('#homeHero [data-info=pastCapToGo]')?.scrollIntoView({ block: 'center' }); document.querySelector('#homeHero [data-info=pastCapToGo]')?.click(); }");
            await shot("home-kunark-day-one-togo");
            await core.ExecuteScriptAsync("{ document.querySelector('#homeHero [data-info=pastCapToGo]')?.click(); data.reinc.homeNow.leveling = Object.assign({}, window.dayOneLv, { activeHours: 0.23, levels: 0.3, kills: 5, finished: false, levelsPerHour: null }); renderHome(); }");
            await shot("home-kunark-day-one-early");
            await core.ExecuteScriptAsync("{ data.reinc.homeNow.leveling = Object.assign({}, window.dayOneLv, { to: 52, noUsualFrom: 54 }); data.reinc.now = { level: 52, hours: 0.9, strip: [{ place: 'Kunark place D0', from: 52, to: 54, minutes: 54 }] }; data.snapshot.level = 52; data.reinc.homeNow.now.level = 52; data.reinc.homeNow.now.toGo = 3; data.reinc.currentLevel = 52; renderHome(); }");
            await shot("home-kunark-day-one-shared");
            // Narrow, the shared state: the right column wraps between the hours and the levels to go.
            { var dayOneWide = Window!.Width; Window!.Width = 767; await shot("home-kunark-day-one-shared-narrow"); Window!.Width = dayOneWide; }
            // Nothing played past 50 yet, the route has hours to the cap: today's hours line and dashed strip, no (i) (nothing is missing).
            await core.ExecuteScriptAsync("{ data.reinc.homeNow.leveling = null; data.reinc.now = { level: 51, hours: 1.5, strip: [{ place: 'Kunark place D0', from: 51, to: 55, minutes: 90 }] }; data.snapshot.level = 51; data.reinc.homeNow.now.level = 51; data.reinc.homeNow.now.toGo = 4; data.reinc.currentLevel = 51; renderHome(); }");
            await shot("home-kunark-day-one-routed");
            await core.ExecuteScriptAsync("{ data.reinc.now = null; data.snapshot.level = 51; data.reinc.currentLevel = 51; renderHome(); }");
            await core.ExecuteScriptAsync("{ const [lc, rt] = JSON.parse(window.dayOneSaved); data.reinc.newLevels = JSON.parse(window.dayOneNew); data.reinc.levelCap = lc; data.reinc.home.route = rt; }");
            await core.ExecuteScriptAsync("{ const [h, t, rc, l, ct] = JSON.parse(window.loSaved); data.reinc.homeNow = h; data.snapshot.trio = t; data.snapshot.race = rc; data.snapshot.level = l; data.reinc.currentTrio = ct; renderHome(); }");
            // Before Kunark (fill-cap-bar-before-kunark): Home at the cap with the engine's capFill (a trio that levels on, the one Campaign reincarnates next, a bar with no ding in the log), then releveling.
            foreach (var (name, fill) in new[]
            {
                ("home-farming-bar-route", "{ plan: 'levelsOn', run: null, cap: 50, expansion: 'Kunark', day: '2026-12-08', bar: 64, barWords: '64%', full: false, estimated: true, floor: false, leg: { choice:'fastest', place:'Kedge Keep D0', zone:'Kedge Keep', difficulty:0, hours:1.3, atMost:false, noNumbers:false, from:64, crawls:6, source:'your visits', moves:0, minutesPerMove:2, since:{ parts:[{place:'Kedge Keep D0', zone:'Kedge Keep', difficulty:0, percent:41, crawls:3}, {place:'Kedge Keep D3', zone:'Kedge Keep', difficulty:3, percent:23, crawls:1}], crawls:4, hours:2.1 } } }"),
                ("home-farming-bar-full", "{ plan: 'levelsOn', run: null, cap: 50, expansion: 'Kunark', day: '2026-12-08', bar: 100, barWords: '100%', full: true, estimated: false, floor: false }"),
                ("home-farming-bar-floor", "{ plan: 'levelsOn', run: null, cap: 50, expansion: 'Kunark', day: '2026-12-08', bar: 12, barWords: '12%', full: false, estimated: true, floor: true, leg: { choice:'fastest', place:'Kedge Keep D0', zone:'Kedge Keep', difficulty:0, hours:2.9, atMost:true, noNumbers:false, from:12, crawls:6, source:'your visits', moves:0, minutesPerMove:2, since:{ parts:[{place:'Kedge Keep D0', zone:'Kedge Keep', difficulty:0, percent:12, crawls:2}], crawls:2, hours:0.8 } } }"),
                ("home-farming-bar-nonumbers", "{ plan: 'levelsOn', run: null, cap: 50, expansion: 'Kunark', day: '2026-12-08', bar: 64, barWords: '64%', full: false, estimated: true, floor: false, leg: { choice:'fastest', place:null, difficulty:null, hours:null, atMost:false, noNumbers:true, from:64, crawls:0, source:'your visits', moves:0, minutesPerMove:2, since:null } }"),
                ("home-farming-bar-lost", "{ plan: 'next', run: (data.reinc.relevelWords?.plan?.made ?? 12) + 1, cap: 50, expansion: 'Kunark', day: '2026-12-08', bar: 64, barWords: '64%', full: false, estimated: true, floor: false }"),
            })
            {
                await core.ExecuteScriptAsync($"{{ window.capSaved ??= JSON.stringify(data.reinc.homeNow); const h = JSON.parse(window.capSaved); h.mode = 'farming'; h.level = 50; h.capFill = {fill}; data.reinc.homeNow = h; Object.assign(data.snapshot.session, {{ capBar: 23, capEstimated: true }}); homePick = null; show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; }}");
                await shot(name);
            }
            await core.ExecuteScriptAsync("{ const h = JSON.parse(window.capSaved); const j = structuredClone(data.reinc.journeys.at(-1)); Object.assign(j, { done: false, levelNow: 32, level: 32, reachedLevel: 32, activeHours: 6.4, etaHours: 3.4, etaTo: 50 }); data.reinc.journeys.push(j); h.mode = 'relevel'; h.level = 32; window.capRelevelSaved = JSON.stringify([data.snapshot.level, data.reinc.currentLevel, data.reinc.home.route]); data.snapshot.level = 32; window.capRaceNow = data.reinc.journeyRaces.now?.now?.level; if (data.reinc.journeyRaces.now?.now) data.reinc.journeyRaces.now.now.level = 32; data.reinc.currentLevel = 32; { const rt = data.reinc.home.route, ls = rt.legs.filter(x => x.to > 32).map((x, i) => i ? x : Object.assign({}, x, { from: 32 })); data.reinc.home.route = Object.assign({}, rt, { from: 32, legs: ls, minutes: rt.minutes * (rt.to - 32) / (rt.to - rt.from) }); } h.now = { trio: j.trio, trioKey: j.trioKey, race: j.race, reincarnated: j.reincarnated, number: 13, level: 32, journeyIndex: data.reinc.journeys.length - 1 }; h.capFill = { plan: 'levelsOn', run: null, cap: 50, expansion: 'Kunark', day: '2026-12-08', leg: { choice:'fastest', place:'Kedge Keep D0', zone:'Kedge Keep', difficulty:0, hours:1.3, atMost:false, noNumbers:false, from:0, crawls:6, source:'your visits', moves:0, minutesPerMove:2, since:null } }; data.reinc.homeNow = h; homePick = null; show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; }");
            await shot("home-relevel-then");
            // Plan → Leveling from this copy's own data (plan-leveling-clear): the trios with a class below the cap, as the engine lists them, before the made-up plan below.
            await core.ExecuteScriptAsync("{ window.realBeta = data.settings.beta; data.settings.beta = true; campTab = 'leveling'; campLocal = null; show('campaign'); renderCampaign(); document.querySelector('#main').scrollTop = 0; }");
            await shot("plan-leveling-real");
            await core.ExecuteScriptAsync("{ data.settings.beta = window.realBeta; campTab = 'reincarnations'; }");
            // Plan's two parts and Home's relevel words, on the beta (relevel-words): a made-up plan, 13 reincarnations made with the 13th leveling,
            // the trio on now, two parked classes, and the question about SHM's rank. Home is in the state the shot above left it (a relevel under way).
            await core.ExecuteScriptAsync("""
                window.rwJR = data.reinc.journeyRaces; window.rwSaved = JSON.stringify([data.settings.beta, data.reinc.relevelWords ?? null, data.reinc.journeys.at(-1).trio, data.reinc.journeys.at(-1).trioKey, data.reinc.journeys.at(-1).rank, data.reinc.homeNow, data.snapshot.trio, data.reinc.currentTrio, data.reinc.classes[0].logged, data.reinc.classes.map(c => [c.rank, c.level])]);
                window.campOrig ??= data.reinc.campaign;
                data.settings.beta = true;
                { const c = structuredClone(window.campOrig), r0 = c.runs[0], j = data.reinc.journeys.at(-1);
                  window.rwRace3 = ({ 'High Elf': 'HIE', 'Dark Elf': 'DEF', 'Wood Elf': 'ELF', 'Half Elf': 'HEF' })[r0.race] ?? (r0.race ?? 'Human').slice(0, 3).toUpperCase();
                  // A state a player could be in whatever the copy's data: the 13th is HUM-like race with BRD, SHM and ROG, leveling on SHD/SHM/BRD (SHD at 50 carries), ROG not played yet;
                  // the 14th has SHM too, so the question about SHM's rank moves its penalty there as well.
                  r0.classes = ['BRD', 'SHM', 'ROG'];
                  if (!c.runs[1].classes.includes('SHM')) c.runs[1].classes = [...c.runs[1].classes.slice(0, 2), 'SHM'];
                  c.before = 12; r0.state = 'leveling'; r0.level = 32; r0.etaHours = 7.4; r0.crawls = 5; c.runs[1].state = 'next'; c.runs[1].rankAfter = 2;
                  r0.members = [{ member: window.rwRace3, level: 32 }, { member: r0.classes[0], level: 32 }, { member: r0.classes[1], level: 32 }, { member: r0.classes[2], level: 1 }];
                  c.done = 1; c.leveling = 1; c.left = c.runs.length - 1;
                  window.rwTrio = 'SHD/SHM/BRD'; window.rwKey = [...window.rwTrio.split('/')].sort().join('/'); window.rwNames = [window.rwRace3, r0.classes[0], r0.classes[1]].join(', ');
                  j.trio = window.rwTrio; j.trioKey = window.rwKey; data.snapshot.trio = window.rwTrio; data.reinc.currentTrio = window.rwTrio;
                  window.rwCamp = c; }
                window.rwWords = o => Object.assign({ plan: { made: 13, of: 12 + window.rwCamp.runs.length, state: 'going' },
                  now: { trio: window.rwTrio, name: window.rwNames, helping: null },
                  below: [{ class: 'MNK', level: 31, lastTrio: 'CLR/ENC/MNK', lastEarned: null, daysAgo: 3 }, { class: 'ROG', level: 1, lastTrio: null, lastEarned: null, daysAgo: null }],
                  ask: null, approx: false, nextUnsure: null, nextAltRank: null, trioKnown: true,
                  trios: [{ trio: window.rwTrio, climbers: window.rwNames, from: 32, to: 32, now: true }, { trio: 'PAL/CLR/ROG', climbers: 'ROG', from: 1, to: 1, now: false }] }, o);
                window.rwHome = (o, rank) => { document.querySelector('#rwErr')?.remove();
                  try { const h = JSON.parse(window.capSaved), j = data.reinc.journeys.at(-1);   // the relevel under way the shot before it made
                    Object.assign(j, { done: false, levelNow: 32, level: 32, reachedLevel: 32, activeHours: 13.8, etaHours: 7.4, etaTo: 50, trio: window.rwTrio, trioKey: window.rwKey, rank });
                    data.snapshot.level = 32; data.reinc.currentLevel = 32; data.snapshot.trio = window.rwTrio; data.reinc.currentTrio = window.rwTrio;
                    // the chip names the trio's most-reincarnated class: SHM, at the rank the shot sets, the others a rank below it
                    for (const c of data.reinc.classes) {
                      if (window.rwKey.split('/').includes(c.key)) c.rank = c.key === 'SHM' ? rank : Math.max(0, rank - 1);
                      c.level = ({ SHD: 50, SHM: 32, BRD: 32, MNK: 31, ROG: 1 })[c.key] ?? c.level; }   // Roster's tiles say the same levels as Home
                    if (!data.reinc.journeyRaces.now) data.reinc.journeyRaces = { ...window.rwJR, now: structuredClone(window.rwJR.all) };   // a copy of real data may have no relevel on now: the race card needs one
                    if (data.reinc.journeyRaces.now?.now) data.reinc.journeyRaces.now.now.level = 32;
                    { const rt = data.reinc.home.route, ls = rt.legs.filter(x => x.to > 32).map((x, i) => i ? x : Object.assign({}, x, { from: 32 })); data.reinc.home.route = Object.assign({}, rt, { from: 32, legs: ls, minutes: rt.minutes * (rt.to - 32) / (rt.to - rt.from) }); }
                    h.mode = 'relevel'; h.level = 32; h.capFill = null; h.now = { trio: j.trio, trioKey: j.trioKey, race: j.race, reincarnated: j.reincarnated, number: 13, level: 32, journeyIndex: data.reinc.journeys.indexOf(j) }; data.reinc.homeNow = h; homePick = null;
                    data.reinc.relevelWords = window.rwWords(o); homeAsked = null; renderHome(); }
                  catch (e) { document.body.insertAdjacentHTML('beforeend', '<pre id="rwErr" style="position:fixed;top:0;left:120px;z-index:99;background:#400;color:#fff;font-size:12px;max-width:1600px;white-space:pre-wrap">' + e.stack + '</pre>'); }
                  document.querySelector('#main').scrollTop = 0; };
                window.rwPlan = (tab, unsure) => { const c = structuredClone(window.rwCamp); c.runs.forEach(r => { if (r.state !== 'leveling' && r.state !== 'done') r.xpUnsure = unsure && r.classes.includes('SHM'); });
                  data.reinc.campaign = c; data.reinc.relevelWords = window.rwWords(unsure ? { nextUnsure: 'SHM', nextAltRank: 4, approx: true } : {}); campTab = tab; campLocal = null; show('campaign'); renderCampaign(); document.querySelector('#main').scrollTop = 0; };
                """);
            await core.ExecuteScriptAsync("rwPlan('reincarnations', false)");
            await shot("campaign");
            await core.ExecuteScriptAsync("rwPlan('reincarnations', true)");
            await shot("campaign-rank-question");
            // The Reincarnations list under it, scrolled to its XP column with the "+≈" while SHM's rank is unknown.
            await core.ExecuteScriptAsync("{ const rows = [...document.querySelectorAll('#page-campaign *')].filter(e => e.children.length === 0 && /[+]≈[0-9]/.test(e.textContent)); (rows[1] ?? rows[0])?.scrollIntoView({ block: 'center' }); }");
            await shot("campaign-rank-question-list");
            // Plan → Leveling's board (plan-leveling-board): the engine's own answers (LevelingBoard.Of on made-up members), so the shots show what the page gets. The shots: a mixed roster, a first climb, a Kunark buyer on 12-08, every class at the cap.
            foreach (var (name, json) in LevelingBoards()) await core.ExecuteScriptAsync($"window.{name} = () => ({json});");
            await core.ExecuteScriptAsync("""
                window.lvShow = (board, extra) => { data.reinc.levelingBoard = board; if (extra) extra(); campTab = 'leveling'; campLocal = null; show('campaign'); renderCampaign(); document.querySelector('#main').scrollTop = 0; };
                """);
            await core.ExecuteScriptAsync("rwPlan('leveling', false); lvShow(lvMixed())");
            await shot("plan-leveling");
            { var levelingWide = Window!.Width; Window!.Width = 906; await core.ExecuteScriptAsync("document.querySelector('#page-campaign section[aria-label=\"The trios, in order\"]').scrollIntoView({ block: 'start' })"); await shot("plan-leveling-narrow"); Window!.Width = levelingWide; await core.ExecuteScriptAsync("document.querySelector('#main').scrollTop = 0"); }
            // trio-edits-page: a row moved up (the price, Your order, the Next card's line, a class that left), and Change… open on row 3.
            await core.ExecuteScriptAsync("lvShow(lvMoved())");
            await shot("plan-leveling-moved");
            await core.ExecuteScriptAsync("{ const c = lvChange(); lvShow(c.board); lvOpenFor(c.number); lvOpen.pickTrio = c.trio; lvOpen.picked = c.trio.split('/'); lvOpen.pickFor = lvOpen.own.filter(x => lvOpen.picked.includes(x)); lvOpen.answer = c.answer; lvPaint(); }");
            await shot("plan-leveling-change");
            await core.ExecuteScriptAsync("lvClose()");
            await core.ExecuteScriptAsync("lvShow(lvMixed())");
            // A first climb: one trio, hours from players who share, no date until a week of play.
            await core.ExecuteScriptAsync("lvShow(lvNew(), () => { data.reinc.relevelWords.plan.made = 0; data.reinc.relevelWords.plan.state = 'none'; })");
            await shot("plan-leveling-new");
            // A Kunark buyer on 12-08: every class and the race at 50 below 55, no hours yet.
            await core.ExecuteScriptAsync("lvShow(lvKunark(), () => { data.reinc.levelCap = 55; data.reinc.newLevels = { expansion: 'Kunark', day: '2026-12-08', from: 50, to: 55, rank: 1 }; data.reinc.relevelWords.plan.made = 13; })");
            await shot("plan-leveling-kunark");
            await core.ExecuteScriptAsync("document.querySelector('#page-campaign section[aria-label=\"The trios, in order\"]').scrollIntoView({ block: 'end' })");
            await shot("plan-leveling-kunark-totals");
            // Every class at the cap: no Next card, the chips, and the way on to reincarnating.
            await core.ExecuteScriptAsync("lvShow(lvCapped(), () => { data.reinc.levelCap = 50; data.reinc.newLevels = null; data.reinc.relevelWords.plan.made = 13; })");
            await shot("plan-leveling-capped");
            await core.ExecuteScriptAsync("data.reinc.newLevels = null; data.reinc.levelCap = 50; data.reinc.levelingBoard = lvMixed(); rwPlan('leveling', false)");
            await core.ExecuteScriptAsync("rwPlan('leveling', false)");
            // Its route → on the trio on now opens Ask on that trio's route (the link's own click; the preview has no window to answer, so Ask is given its answer as the shots above do).
            await core.ExecuteScriptAsync("document.querySelector('#page-campaign [data-go=\"ask\"][data-ask-q=\"level\"]').click()");
            await Task.Delay(300);
            await core.ExecuteScriptAsync("data.route = Object.assign(" + DemoRoute + ", { from: 32 }); askAnswer = window.askDemo['level']; routeOther = false; renderAsk(); document.querySelector('#main').scrollTop = 0");
            await shot("ask-route-from-plan");
            await core.ExecuteScriptAsync("show('home')");
            await Task.Delay(1500);   // the page's own answers to opening Home come first; the made-up state goes on after them
            await core.ExecuteScriptAsync("rwHome({}, 2)");
            await shot("home");
            // A route's time says how far it reaches (route-total-says-how-far): a trio at 24 with one finished Ruins of Old Guk D1 clear, so the hours reach 25 and say so on Home, the relevel row, How it's going, Where to level and Plan.
            await core.ExecuteScriptAsync("""
                window.rsSaved = JSON.stringify([data.reinc.now ?? null, data.reinc.levelCap, data.reinc.newLevels ?? null, data.settings.routes ?? false]);
                window.rsShort = (lv, to, cap) => { const j = data.reinc.journeys.at(-1);
                  Object.assign(j, { levelNow: lv, level: lv, reachedLevel: lv, activeHours: 0.1, etaHours: 0.13, etaTo: to });
                  data.snapshot.level = lv; data.reinc.currentLevel = lv; data.reinc.homeNow.level = lv; data.reinc.homeNow.now.level = lv;
                  if (data.reinc.journeyRaces.now?.now) data.reinc.journeyRaces.now.now.level = lv;
                  data.reinc.now = { level: lv, hours: 0.13, reachesTo: to, strip: [{ place: 'Ruins of Old Guk D1', from: lv, to: to, minutes: 8 }], first: [{ place: 'Ruins of Old Guk D1', from: lv, to: to, minutes: 8, hours: 0.13 }], more: 0 };
                  renderHome(); document.querySelector('#main').scrollTop = 0; };
                """);
            // The public look first (no route answer): the relevel's "How it's going" and Up next say "to 25"; then the Leveling card's own line; then the beta's Where to level on a relevel not played yet.
            await core.ExecuteScriptAsync("data.settings.routes = false; rsShort(24, 25)");
            await shot("home-route-short");
            await core.ExecuteScriptAsync("data.reinc.homeNow.mode = 'leveling'; rsShort(24, 25)");
            await shot("home-leveling-route-short");
            await core.ExecuteScriptAsync("window.rsBand = data.reinc.bandHome; if (data.reinc.bandHome) { data.reinc.bandHome = JSON.parse(JSON.stringify(data.reinc.bandHome)); Object.assign(bandRoute(data.reinc.bandHome), { hours: 0.13, reachesTo: 25, noHoursFrom: 25, noHoursTo: 50, moves: 0 }); } data.reinc.homeNow.mode = 'relevel'; data.settings.routes = true; { const j = data.reinc.journeys.at(-1); j.done = true; j.crawls = 0; data.reinc.homeNow.now.journeyIndex = null; } rsShort(24, 25)");
            await shot("home-where-route-short");
            await core.ExecuteScriptAsync("{ data.reinc.bandHome = window.rsBand; data.settings.routes = false; const j = data.reinc.journeys.at(-1); j.done = false; j.crawls = 5; data.reinc.homeNow.now.journeyIndex = data.reinc.journeys.length - 1; rwPlan('reincarnations', false); const r = data.reinc.campaign.runs.find(x => x.state === 'leveling'); Object.assign(r, { level: 24, etaHours: 0.13, etaTo: 25 }); renderCampaign(); [...document.querySelectorAll('#page-campaign *')].filter(e => e.children.length === 0 && /to\\s25/.test(e.textContent))[0]?.scrollIntoView({ block: 'center' }); }");
            await shot("plan-route-short");
            // Kunark, a few days in: numbers at 50-52 only, so the card and the relevel row both say 52.
            await core.ExecuteScriptAsync("{ data.reinc.levelCap = 55; data.reinc.newLevels = { expansion: 'Kunark', day: '2026-12-08', from: 50, to: 55, rank: 0 }; data.settings.routes = false; data.reinc.homeNow.mode = 'relevel'; show('home'); rsShort(50, 52); }");
            await shot("home-kunark-route-short");
            // The same days in the Leveling card (the engine's day-one card with the hours reaching 52): "to 52 · no hours yet for 52–55".
            await core.ExecuteScriptAsync("{ data.reinc.homeNow.mode = 'leveling'; data.reinc.homeNow.leveling = Object.assign({}, window.dayOneLv, { to: 52, noUsualFrom: 52, noUsualTo: 55 }); data.reinc.now.hours = 0.67; rsShort(50, 52); }");
            await shot("home-kunark-card-route-short");
            await core.ExecuteScriptAsync("{ const [n, lc, nl, rt] = JSON.parse(window.rsSaved); data.reinc.now = n; data.reinc.levelCap = lc; data.reinc.newLevels = nl; data.settings.routes = rt; data.reinc.journeys.at(-1).crawls = 5; }");
            await core.ExecuteScriptAsync("rwHome({ now: { trio: window.rwTrio, name: window.rwRace3 + ', SHM', helping: 'BRD 40 helps: it levels again once SHM reaches 40.' } }, 2)");
            await shot("home-helping");
            await core.ExecuteScriptAsync("rwHome({ ask: { class: 'SHM', counted: 2, yes: 3, no: 2 }, approx: true }, 2)");
            await shot("home-rank-question");
            await core.ExecuteScriptAsync("rwHome({ ask: { class: 'SHM', counted: 2, yes: 3, no: 2 }, approx: true }, 2); document.querySelector('#homeHero [data-rank-answer=\"yes\"]').click();");
            await Task.Delay(200);
            await core.ExecuteScriptAsync("rwHome({}, 3)");   // the engine's answer back: plain, no question, SHM at 3/3
            await shot("home-rank-answered");
            await core.ExecuteScriptAsync("rosterSel = 'SHM'; show('roster'); renderRoster(); document.querySelector('#classTiles [data-pick=\"SHM\"]')?.scrollIntoView({ block: 'center' })");
            await shot("home-rank-answered-roster");
            await core.ExecuteScriptAsync("show('home')");
            // At the cap between reincarnations: Up next counts reincarnations in the plan, with the penalty about while SHM's rank is unknown.
            await core.ExecuteScriptAsync("{ data.reinc.classes[0].logged = Math.max(2, data.reinc.classes[0].logged ?? 0); data.reinc.relevelWords = window.rwWords({ nextUnsure: 'SHM', nextAltRank: 4, approx: true }); const h = JSON.parse(window.capSaved); h.mode = 'farming'; h.level = 50; data.reinc.homeNow = h; homePick = 'between'; renderHome(); [...document.querySelectorAll('#homeHero .lbl')].find(e => /Up next/.test(e.textContent))?.scrollIntoView({ block: 'center' }); }");
            await shot("home-between");
            await core.ExecuteScriptAsync("""
                { const [b, w, t, k, rk, hn, st, ct, lg, ranks] = JSON.parse(window.rwSaved); data.reinc.classes.forEach((c, i) => [c.rank, c.level] = ranks[i]); data.settings.beta = b; data.reinc.homeNow = hn; data.snapshot.trio = st; data.reinc.currentTrio = ct; data.reinc.classes[0].logged = lg; data.reinc.relevelWords = w; const j = data.reinc.journeys.at(-1); j.trio = t; j.trioKey = k; j.rank = rk;
                  data.reinc.campaign = window.campOrig; data.reinc.journeyRaces = window.rwJR; campTab = 'reincarnations'; homePick = null; }   // the shots below read the list: Reincarnations, not the tab Plan opens on
                """);
            // Ask's Your route with the bar's leg for the draft's choice, under the strip (route-past-ding).
            await core.ExecuteScriptAsync("data.route = " + DemoRoute + "; data.route.capLegs = { fastest: { choice:'fastest', place:'Kedge Keep D0', zone:'Kedge Keep', difficulty:0, hours:1.3, atMost:false, noNumbers:false, from:0, crawls:6, source:'your visits', moves:0, minutesPerMove:2, since:null }, balanced: { choice:'fastest', place:'Kedge Keep D0', zone:'Kedge Keep', difficulty:0, hours:1.3, atMost:false, noNumbers:false, from:0, crawls:6, source:'your visits', moves:0, minutesPerMove:2, since:null }, mostMotes: { choice:'fastest', place:'Kedge Keep D0', zone:'Kedge Keep', difficulty:0, hours:1.3, atMost:false, noNumbers:false, from:0, crawls:6, source:'your visits', moves:0, minutesPerMove:2, since:null } }; askState.q = 'level'; askAnswer = window.askDemo['level']; routeOther = false; show('ask'); renderAsk(); document.querySelector('[data-route-use]').scrollIntoView({ block: 'center' })");
            await shot("ask-route-bar");
            // A player who hasn't bought Kunark (kunark-owned-words): Ask's route ends at the ding, with no bar leg and no then-line.
            await core.ExecuteScriptAsync("{ data.reinc.homeNow.capFill = { plan: 'levelsOn', run: null, cap: 50, expansion: 'Kunark', day: null, owning: 'NotOwned' }; data.route.capLegs = { fastest: null, balanced: null, mostMotes: null }; show('ask'); renderAsk(); document.querySelector('[data-route-use]').scrollIntoView({ block: 'center' }); }");
            await shot("ask-route-not-bought");
            await core.ExecuteScriptAsync("{ data.reinc.journeys.pop(); if (data.reinc.journeyRaces.now?.now) data.reinc.journeyRaces.now.now.level = window.capRaceNow; { const [l, cl, rt] = JSON.parse(window.capRelevelSaved); data.snapshot.level = l; data.reinc.currentLevel = cl; data.reinc.home.route = rt; } data.reinc.homeNow = JSON.parse(window.capSaved); renderHome(); }");
            // Home at 50, not bought: the bar is kept for if they buy, with no date, hours or strip (the full bar, Campaign later, Campaign reincarnates next).
            foreach (var (name, fill) in new[]
            {
                ("home-not-bought", "{ plan: 'levelsOn', run: null, cap: 50, expansion: 'Kunark', day: null, owning: 'NotOwned', bar: 100, barWords: '100%', full: true, estimated: false, floor: false }"),
                ("home-not-bought-later", "{ plan: 'later', run: 20, cap: 50, expansion: 'Kunark', day: null, owning: 'NotOwned', bar: 64, barWords: '64%', full: false, estimated: true, floor: false }"),
                ("home-not-bought-next", "{ plan: 'next', run: 13, cap: 50, expansion: 'Kunark', day: null, owning: 'NotOwned', bar: 64, barWords: '64%', full: false, estimated: true, floor: false }"),
            })
            {
                await core.ExecuteScriptAsync($"{{ const h = JSON.parse(window.capSaved); h.mode = 'farming'; h.level = 50; h.capFill = {fill}; data.reinc.homeNow = h; data.reinc.capNotOwned = 'Kunark'; Object.assign(data.snapshot.session, {{ capBar: 23, capEstimated: true }}); homePick = null; show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; }}");
                await shot(name);
            }
            await core.ExecuteScriptAsync("{ data.reinc.capNotOwned = null; data.reinc.homeNow = JSON.parse(window.capSaved); renderHome(); }");
            // Do you own Kunark? (kunark-owned-choice): Home's question at 50, the banner after Not yet, and Settings' row in the states the spec's table names.
            var kunarkBase = "{ name: 'Kunark', opens: '2026-12-08', oldCap: 50, newCap: 55, started: true, answer: 'assumed', proof: null, hint: null, ask: false, rereading: false }";
            await core.ExecuteScriptAsync($"{{ window.kunarkBase = {kunarkBase}; const h = JSON.parse(window.capSaved); h.mode = 'farming'; h.level = 50; h.capFill = null; data.reinc.homeNow = h; data.reinc.kunark = Object.assign({{}}, window.kunarkBase, {{ ask: true }}); data.settings.noticesSeen = data.settings.noticesSeen.filter(x => x !== 'owned-kunark'); kunarkWaiting = false; homePick = null; show('home'); renderHomeNotice(); renderHome(); document.querySelector('#main').scrollTop = 0; }}");
            await shot("home-kunark-question");
            await core.ExecuteScriptAsync("{ document.querySelector('#homeNotice [data-notice=\"notOwned\"]').click(); data.reinc.kunark = Object.assign({}, window.kunarkBase, { answer: 'notOwned', rereading: true }); renderHomeNotice(); renderHome(); }");
            await shot("home-kunark-not-yet");
            await core.ExecuteScriptAsync("{ kunarkWaiting = false; data.reinc.kunark.rereading = false; renderHomeNotice(); data.reinc.homeNow = JSON.parse(window.capSaved); data.reinc.kunark = Object.assign({}, window.kunarkBase); }");
            foreach (var (name, state) in new[]
            {
                ("settings-kunark", "{ started: false }"),
                ("settings-kunark-log-no", "{ answer: 'notOwned', hint: { character: 'Venun', since: '2026-12-10' } }"),
                ("settings-kunark-proof", "{ answer: 'owned', proof: { character: 'Venun', level: 51, day: '2026-12-09' } }"),
            })
            {
                await core.ExecuteScriptAsync($"{{ data.reinc.kunark = Object.assign({{}}, window.kunarkBase, {state}); data.settings.kunarkChoice = 'unsure'; show('settings'); renderSettings(); document.querySelector('#kunarkRow').scrollIntoView({{ block: 'center' }}); }}");
                await shot(name);
            }
            await core.ExecuteScriptAsync("{ data.reinc.kunark = null; renderSettings(); show('home'); }");
            // Releveling, not bought: no "then fill 50's bar" line under the hours (the relevel is drawn from the copy's own last journey).
            await core.ExecuteScriptAsync("{ const h = JSON.parse(window.capSaved); const j = structuredClone(data.reinc.journeys.at(-1)); Object.assign(j, { done: false, levelNow: 32, level: 32, reachedLevel: 32, activeHours: 6.4, etaHours: 3.4, etaTo: 50 }); data.reinc.journeys.push(j); window.nbSaved = JSON.stringify([data.snapshot.level, data.reinc.currentLevel]); data.snapshot.level = 32; data.reinc.currentLevel = 32; h.mode = 'relevel'; h.level = 32; h.now = { trio: j.trio, trioKey: j.trioKey, race: j.race, reincarnated: j.reincarnated, number: 13, level: 32, journeyIndex: data.reinc.journeys.length - 1 }; h.capFill = { plan: 'levelsOn', run: null, cap: 50, expansion: 'Kunark', day: null, owning: 'NotOwned' }; data.reinc.homeNow = h; data.reinc.capNotOwned = 'Kunark'; homePick = null; show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; }");
            await shot("home-relevel-not-bought");
            await core.ExecuteScriptAsync("{ const [l, cl] = JSON.parse(window.nbSaved); data.reinc.journeys.pop(); data.snapshot.level = l; data.reinc.currentLevel = cl; data.reinc.capNotOwned = null; data.reinc.homeNow = JSON.parse(window.capSaved); renderHome(); }");
            // Help scrolled to "Your loadouts and /who" (current-loadout): the top of Help doesn't show it.
            await core.ExecuteScriptAsync("{ show('help'); const m = document.querySelector('#main'), c = [...document.querySelectorAll('#main .card')].find(x => (x.querySelector('.h')?.textContent ?? '').includes('Your loadouts')); if (c) m.scrollTop = c.getBoundingClientRect().top - m.getBoundingClientRect().top + m.scrollTop - 20; }");
            await shot("help-loadouts");
            await core.ExecuteScriptAsync("document.querySelector('#main').scrollTop = 0; show('home');");
            // Crawls with "Hide visits too short to judge" unticked: a visit at the cap under 8 kills reads "too short" (kills-at-cap).
            await core.ExecuteScriptAsync("show('crawls'); document.querySelector('#hideShort').checked = false; renderCrawls();");
            await AnswerCrawlTiles();
            await shot("crawls-all");
            // The note under Visits (kunark-owned-words): scrolled to, so its last sentence is whole.
            await core.ExecuteScriptAsync("document.querySelector('#page-crawls .note')?.scrollIntoView({ block: 'end' });");
            await shot("crawls-note");
            // History at the "At 50" group: Gained and Lv/h empty on visits that start and end at the cap (xp-at-cap).
            await core.ExecuteScriptAsync("show('crawls'); document.querySelector('#hideShort').checked = false; renderCrawls(); [...document.querySelectorAll('#crawlTable tbody tr')].find(r => /At 50/.test(r.textContent))?.scrollIntoView();");
            await AnswerCrawlTiles();
            await shot("crawls-cap");
            // The same group with its newest bar lost to a reincarnation before the cap rose: "+N% bar, lost", dim (the real data has none this recent).
            await core.ExecuteScriptAsync("{ const v = data.history.find(x => x.gain === 'bar' && x.capBar > 0); if (v) { v.gain = 'lost'; v.lostAt = new Date(new Date(v.start).getTime() + 86400000).toISOString(); } renderCrawls(); [...document.querySelectorAll('#crawlTable tbody tr')].find(r => /, lost/.test(r.textContent))?.scrollIntoView({ block: 'center' }); }");
            await AnswerCrawlTiles();
            await shot("crawls-lost");
            // Waiting: Visits' tiles before their first answer (six dashes, faded), Loot's before its answer (dashes and "loading", faded).
            await core.ExecuteScriptAsync("show('crawls'); crawlTiles = null; renderCrawlTiles(); document.querySelector('#main').scrollTop = 0;");
            await shot("crawls-waiting");
            // How a relevel went (relevels-how-it-went): Visits' relevel line and Relevels with routes on (the stretches, the one number), and routes off (the "mostly" word, the one number).
            foreach (var (on, tag) in new[] { (true, "routes"), (false, "regular-build") })
            {
                await core.ExecuteScriptAsync($"data.settings.routes = {(on ? "true" : "false")}; show('crawls'); document.querySelector('#hideShort').checked = false; renderCrawls(); [...document.querySelectorAll('#crawlTable tbody tr.grp')].find(r => /Relevel [0-9]+/.test(r.textContent))?.scrollIntoView({{ block: 'start' }});");
                await AnswerCrawlTiles();
                await shot("crawls-" + tag);
                await core.ExecuteScriptAsync("relView = 'routes'; relAxis = 'level'; show('relevels'); renderRelevels(); document.querySelector('#main').scrollTop = 0;");
                await shot("relevels-" + tag);
            }
            await core.ExecuteScriptAsync("data.settings.routes = true; relView = 'splits'; renderRelevels(); document.querySelector('#main').scrollTop = 300;");
            await shot("relevels-splits-numbers");
            await core.ExecuteScriptAsync("document.querySelector('#main').scrollTop = 900;");
            await shot("relevels-splits-numbers-oldest");
            await core.ExecuteScriptAsync("data.settings.routes = false; relView = 'routes'; renderRelevels(); renderCrawls();");
            await core.ExecuteScriptAsync("renderCrawls();");
            await AnswerCrawlTiles();
            await core.ExecuteScriptAsync("show('loot'); lootTiles = null; renderLoot(); document.querySelector('#main').scrollTop = 0;");
            await shot("loot-waiting");
            core.PostWebMessageAsJson(JsonSerializer.Serialize(new { kind = "lootTiles", n = int.TryParse(await core.ExecuteScriptAsync("lootTilesN"), out var ln) ? ln : 0, answer = svc.LootTilesFor(new EqlPathfinder.Engine.Analysis.LootFilter()) }, PageJson.Options));
            await core.ExecuteScriptAsync("document.querySelector('#hideShort').checked = true; renderCrawls();");
            // Home's place-by-place card: each stop judged whole (judge-by-play).
            await core.ExecuteScriptAsync("show('home'); { const m = document.querySelector('#main'), c = document.querySelector('[aria-label=\"This relevel, place by place\"]'); if (c) m.scrollTop = c.offsetTop - 20; }");
            await shot("home-places");
            await core.ExecuteScriptAsync("document.querySelector('#main').scrollTop = 0");
            // Home at the cap the other way round from what auto picked (between relevels ↔ farming), then back to auto.
            await core.ExecuteScriptAsync("{ homePick = homePick ? null : 'between'; show('home'); renderHome(); }");
            await shot("home-flipped");
            await core.ExecuteScriptAsync("homePick = null; renderHome();");
            // Home with no relevel to go by (judge-by-play): the kind is read from play, so with none the line says so. Then the kind back.
            await core.ExecuteScriptAsync("window.kindSaved = JSON.stringify([data.reinc.homeKind, data.reinc.journeys, data.reinc.journeyRaces]); { const e = { target: 1, rows: [], bestCurve: null, band: { lo: [], hi: [], med: [] }, typicalHours: null, typicalPlayedHours: null, maxHours: 1, mixedRanks: false, refigured: false, splitLevels: [], bestOfEach: [], bestOfEachHours: null, bestOfEachUnderBest: null, now: null }; data.reinc.journeyRaces = { all: e, now: null, next: { ...data.reinc.journeyRaces.next, race: e }, own: e }; } data.reinc.homeKind = null; data.reinc.journeys = []; homePick = 'between'; data.reinc.homeNow.mode = 'farming'; show('home'); try { renderHome(); } catch (e) { window.dbgErr = e.stack; } document.querySelector('#main').scrollTop = 0 } catch (e) { window.dbgErr = 'S ' + e.stack; }");
            await shot("home-norelevel");
            await core.ExecuteScriptAsync("{ const [k, j, q] = JSON.parse(window.kindSaved); data.reinc.homeKind = k; data.reinc.journeys = j; data.reinc.journeyRaces = q; homePick = null; renderHome(); }");
            // Home at the cap (relevels-how-it-went): Up next says the relevel number once, "relevel N of M in your campaign".
            await core.ExecuteScriptAsync("{ homePick = 'between'; show('home'); renderHome(); [...document.querySelectorAll('#homeHero .lbl')].find(e => /Up next/.test(e.textContent))?.scrollIntoView({ block: 'center' }); }");
            await shot("home-cap-line");
            await core.ExecuteScriptAsync("{ homePick = 'between'; renderHome(); document.querySelector('#homeHero [data-info=likeforlike]')?.scrollIntoView({ block: 'center' }); }");
            await Task.Delay(400);
            await core.ExecuteScriptAsync("document.querySelector('#homeHero [data-info=likeforlike]')?.click(); document.querySelector('#homeHero .infotip')");
            await shot("home-goal-info");
            await core.ExecuteScriptAsync("document.querySelector('#infoPop')?.querySelector('button')?.click(); homePick = null; renderHome(); document.querySelector('#main').scrollTop = 0");
            // Home's one-time notice, on purpose: what an update shows a player it has something new to tell (the
            // preview's player took the tour, which told it already). Then the settings as they were.
            await core.ExecuteScriptAsync("window.noticesSaved = data.settings.noticesSeen; data.settings.noticesSeen = []; show('home'); renderHomeNotice(); document.querySelector('#main').scrollTop = 0");
            await shot("home-notice");
            await core.ExecuteScriptAsync("data.settings.noticesSeen = window.noticesSaved; renderHomeNotice();");
            // Relevels: splits, and the routes by hours.
            // Plan → Campaign: its runs further down, then a new player's start (the presets) and the goals editor.
            await core.ExecuteScriptAsync("show('campaign'); document.querySelector('#main').scrollTop = 99999;");
            await shot("campaign-runs");
            // The first two runs reincarnated: leveling (32 and 1 of the cap), then back at the cap (done).
            foreach (var (levelingNow, name) in new[] { (true, "campaign-leveling"), (false, "campaign-leveling-done") })
            {
                await core.ExecuteScriptAsync($"window.campOrig ??= data.reinc.campaign; {{ const c = structuredClone(window.campOrig); c.runs.slice(0, 2).forEach((r, i) => {{ r.state = {(levelingNow ? "'leveling'" : "'done'")}; r.level = i ? 1 : 32; r.etaHours = i ? null : 6.2; r.crawls = i ? 0 : 9; }}); c.runs[2].state = 'next'; c.runs[0].capFill = {{ plan: 'levelsOn', run: null, cap: 50, expansion: 'Kunark', day: '2026-12-08' }}; c.done = 2; c.left = c.runs.length - 2; c.leveling = {(levelingNow ? 2 : 0)}; c.runs.slice(0, 2).forEach(r => {{ const row = c.loadouts[r.loadout]; if (row) {{ row.done++; row.left--; }} }}); {(levelingNow ? "" : "c.runs = c.runs.slice(2); c.runs.forEach(r => r.n -= 2); c.before += 2; c.done = 0; c.left = c.runs.length; c.runs[0].state = 'next';")} data.reinc.campaign = c; show('campaign'); document.querySelector('#main').scrollTop = 0; renderCampaign(); }}");
                await shot(name);
                if (levelingNow)
                {
                    await core.ExecuteScriptAsync("document.querySelector('.camp-list .rline .chip:not(.gold)')?.scrollIntoView({ block: 'start' }); document.querySelector('#main').scrollTop -= 60;");
                    await shot("campaign-leveling-rows");
                    // Not bought: the band and the run's row end at the ding (kunark-owned-words).
                    await core.ExecuteScriptAsync("{ Object.assign(data.reinc.campaign.runs[0].capFill, { day: null, owning: 'NotOwned' }); renderCampaign(); document.querySelector('.camp-list .rline .chip:not(.gold)')?.scrollIntoView({ block: 'start' }); document.querySelector('#main').scrollTop -= 60; }");
                    await shot("campaign-not-bought");
                }
            }
            await core.ExecuteScriptAsync("data.reinc.campaign = window.campOrig; renderCampaign();");
            // How many runs fit before the next cap (campaign-cap-deadline): the band's fourth line in its states, as the engine's capDeadline would send them.
            foreach (var (name, state, extra) in new[]
            {
                ("campaign-cap-fit", "count", "count: 3, lastRun: c.runs[2].n, rate: 3.1, runHours: 9.7, levelingHours: 4.2"),
                ("campaign-cap-none", "count", "count: 0, days: 5, rate: 0.4, runHours: 9.7, levelingHours: 4.2"),
                ("campaign-cap-nohours", "nohours", "runHours: null"),
                ("campaign-cap-norate", "norate", "runHours: 9.7"),
            })
            {
                await core.ExecuteScriptAsync($"window.campOrig ??= data.reinc.campaign; {{ const c = structuredClone(window.campOrig); c.runs.slice(0, 1).forEach(r => {{ r.state = 'leveling'; r.level = 32; r.etaHours = 4.2; r.crawls = 9; }}); c.runs[1].state = 'next'; c.runs[1].rankAfter = 2; c.done = 1; c.left = c.runs.length - 1; c.leveling = 1; c.capDeadline = {{ state: '{state}', expansion: 'Kunark', day: '2026-12-08', oldCap: 50, newCap: 55, days: 14, {extra} }}; data.reinc.campaign = c; show('campaign'); document.querySelector('#main').scrollTop = 0; renderCampaign(); }}");
                await shot(name);
            }
            await core.ExecuteScriptAsync("data.reinc.campaign = window.campOrig; renderCampaign();");
            // Swap… on the first loadout with the window's answer, then the picker for its first class, then its ⋯ menu.
            await core.ExecuteScriptAsync("show('campaign'); document.querySelector('#main').scrollTop = 0; campSwap = 0; campOpts = { index: 0, plan: JSON.stringify(campPlan()), options: window.campDemo.options }; renderCampaign();");
            await shot("campaign-swap");
            await core.ExecuteScriptAsync("campOpenPop({ kind: 'pick', i: 0, slot: 0 }, document.querySelector('#campBody [data-cl=\"0\"][data-pick=\"0\"]'));");
            await shot("campaign-picker");
            await core.ExecuteScriptAsync("campClosePop(); campOpenPop({ kind: 'menu', i: 0 }, document.querySelector('#campBody [data-cl=\"0\"][data-act=\"menu\"]'));");
            await shot("campaign-menu");
            await core.ExecuteScriptAsync("campClosePop(); campSwap = null; campOpts = null;");
            // Your runs as a table by round (campaign-run-list): full width with played folded, Swap… and Played open, a folded round, narrow, and waiting.
            var widthBefore = Window!.Width;
            Window!.Width = 1625;
            await core.ExecuteScriptAsync("window.campOrig ??= data.reinc.campaign; { const c = structuredClone(window.campOrig); c.before = 3; c.unseen = 1; const g = (k, r) => ({ kind: 'class', key: k, rank: r }); c.played = [{ n: 2, at: '2026-11-08T12:00:00', race: 'Human', classes: ['PAL', 'MNK', 'SHM'], gains: [g('PAL', 3), g('MNK', 3), g('SHM', 2), { kind: 'race', key: 'Human', rank: 3 }], offPlan: false }, { n: 3, at: '2026-11-09T12:00:00', race: 'Troll', classes: ['SHD', 'ROG', 'BST'], gains: [g('SHD', 2), g('ROG', 1), g('BST', 2)], offPlan: false }]; c.runs.slice(0, 2).forEach((r, i) => { if (i) { r.state = 'leveling'; r.level = 32; r.etaHours = 6.2; r.crawls = 9; } else { r.state = 'done'; r.at = '2026-11-10T12:00:00'; } }); c.runs[2].state = 'next'; c.done = 2; c.left = c.runs.length - 2; c.leveling = 1; c.runs.slice(0, 2).forEach(r => { const row = c.loadouts[r.loadout]; if (row) { row.done++; row.left--; } }); data.reinc.campaign = c; campShowPlayed = false; campFolded.clear(); campSwap = null; campOpts = null; campLocal = null; show('campaign'); renderCampaign(); document.querySelector('.camp-list').scrollIntoView({ block: 'start' }); }");
            await Task.Delay(300);
            await shot("campaign-runs-full");
            await core.ExecuteScriptAsync("campShowPlayed = true; { const i = campView().runs.find(r => r.state === 'next').loadout; campSwap = i; campOpts = { index: i, plan: JSON.stringify(campPlan()), options: window.campDemo.options }; } renderCampaign(); document.querySelector('.camp-list').scrollIntoView({ block: 'start' });");
            await Task.Delay(300);
            await shot("campaign-runs-opened");
            await core.ExecuteScriptAsync("campShowPlayed = false; campSwap = null; campOpts = null; campFolded.add('r2'); renderCampaign(); document.querySelector('.camp-list').scrollIntoView({ block: 'start' });");
            await Task.Delay(300);
            await shot("campaign-runs-folded");
            await core.ExecuteScriptAsync("campFolded.clear(); campLocal = campCopy(campPlan()); renderCampaign(); document.querySelector('.camp-list').scrollIntoView({ block: 'start' });");
            await Task.Delay(300);
            await shot("campaign-runs-busy");
            Window!.Width = 906;
            await core.ExecuteScriptAsync("campLocal = null; renderCampaign(); document.querySelector('.camp-list').scrollIntoView({ block: 'start' });");
            await Task.Delay(300);
            await shot("campaign-runs-narrow");
            await core.ExecuteScriptAsync("data.reinc.campaign = window.campOrig; campShowPlayed = false; campFolded.clear(); renderCampaign(); document.querySelector('#main').scrollTop = 0;");
            Window!.Width = widthBefore;
            // The same plan without its last loadout, so a race falls short: the cheapest fixes.
            await core.ExecuteScriptAsync("window.campSaved = data.reinc.campaign; data.reinc.campaign = window.campDemo.shortView; renderCampaign(); document.querySelector('#campBody .fix')?.scrollIntoView({ block: 'center' });");
            await shot("campaign-fixes");
            await core.ExecuteScriptAsync("data.reinc.campaign = window.campSaved; renderCampaign();");
            await core.ExecuteScriptAsync("campView().plan = { ...campCopy(EMPTY_CAMP), combos: [{ classes: ['SHD', 'ROG', 'SHM'], times: 3, must: true }] }; campView().comboRows = []; show('campaign'); renderCampaign();");
            await shot("campaign-start");
            await core.ExecuteScriptAsync("campLocal = campCopy(EMPTY_CAMP); campLocal.classes = { MAG: 3, NEC: 2 }; campLocal.races = { Iksar: 3 }; campLocal.first = ['class:MAG']; campLocal.locked = ['Kerran']; campMore = true; renderCampaign(); document.querySelector('#main').scrollTop = 99999;");
            await shot("campaign-goals");
            await core.ExecuteScriptAsync("campLocal = null; campMore = false; renderCampaign();");
            // The planner out of beta: the card "Campaign has a new planner" (over the start page, over a plan, narrow), and More options.
            await core.ExecuteScriptAsync("window.addPre = () => { campView().presets ??= [{ key: 'all', name: 'Everything 3/3', runs: 39, totalXp: 62, lastXp: 2 }, { key: 'classes', name: 'Every class 3/3', runs: 7, totalXp: 9, lastXp: 1.4 }]; };");
            async Task Plan(string view, string more = "true") =>
                await core.ExecuteScriptAsync($"data.reinc.campaign = window.campDemo.{view}; campMore = {more}; rolesLocal = null; window.addPre(); show('campaign'); renderCampaign(); document.querySelector('#main').scrollTop = 0;");
            await Plan("newEmpty", "false");
            await shot("campaign-planner-new-empty");
            await Plan("newPlan", "false");
            await shot("campaign-planner-new");
            var wasWide = Window!.Width;
            Window!.Width = 906;
            await Plan("newPlan", "false");
            await shot("campaign-planner-new-narrow");
            Window!.Width = wasWide;
            await Plan("plan");
            await Task.Delay(400);
            await shot("campaign-more");
            // Your combos: the card with its rows, none yet, on the start page, the form, the clash, a price, a break, the menu.
            async Task Combos(string name, string view, string script, string scroll = "document.querySelector('#campBody .combos').scrollIntoView({ block: 'start' });")
            {
                await core.ExecuteScriptAsync($"data.reinc.campaign = structuredClone(window.campDemo.{view}); campMore = false; campLocal = null; rolesLocal = null; comboForm = null; campClosePop(); show('campaign'); {script} renderCampaign(); setTimeout(() => {{ {scroll} }}, 0);");
                await Task.Delay(400);
                await shot(name);
            }
            // Carries one to a trio (carries-one-per-trio): spread out as the planner seats them, a trio that keeps two with the engine's sentence under it, and the same narrow.
            var pairPlan = new EqlPathfinder.Engine.Analysis.CampaignPlan
            {
                Loadouts = [new() { Race = "Human", Classes = ["RNG", "ENC", "CLR"], Times = 1 }, new() { Race = "Troll", Classes = ["ROG", "BER", "WAR"], Times = 1 }],
                Combos = [Combo(true, false, true, 1, false, "ROG", "BER", "WAR")]
            };
            var allThree = EqlPathfinder.Engine.Model.ClassNames.All.ToDictionary(c => c.Abbrev, _ => 3);
            var noRaces = EqlPathfinder.Engine.Model.ClassNames.Races.ToDictionary(r => r, _ => 0);
            var pairView = EqlPathfinder.Engine.Analysis.Campaign.Evaluate(pairPlan, allThree, noRaces, []);
            var carryLine = EqlPathfinder.Engine.Analysis.Campaign.CarryShares(pairPlan, pairView, new(["RNG", "WIZ", "ENC", "MAG", "NEC"], true), new("off", null, 0), allThree, noRaces, [])[0].Line!;
            var listAt = "document.querySelector('#campBody .camp-list').scrollIntoView({ block: 'start' });";
            var shareScript = $"{{ const L = campView().loadouts.find((r, i) => r.left > 0 && campView().runs.some(x => x.loadout === i && x.state !== 'done' && x.state !== 'leveling')); const at = campView().loadouts.indexOf(L); campView().runs.filter(x => x.loadout === at).forEach(x => {{ x.classes = ['RNG', 'ENC', 'CLR']; x.gains = x.gains.filter(g => g.kind === 'completionist' || x.classes.includes(g.key)); x.past = x.past.filter(k => x.classes.includes(k)); }}); L.warnings = [...L.warnings, {JsonSerializer.Serialize(carryLine)}]; }}";
            await Combos("campaign-carries", "plan", "", listAt);
            await Combos("campaign-carries-shared", "plan", shareScript, listAt);
            var carryWide = Window!.Width;
            Window!.Width = 906;
            await Combos("campaign-carries-shared-narrow", "plan", shareScript, listAt);
            Window!.Width = carryWide;
            // The page layout (campaign-page-layout): wide with the side column, a hand-set mix stacked, and the empty plan at both widths.
            Window!.Width = 1800;
            await Plan("plan", "false");
            await shot("campaign-layout-full");
            await Plan("combosStart", "false");
            await shot("campaign-layout-empty");
            Window!.Width = 1000;
            await Plan("shortView", "false");
            await shot("campaign-layout-mix");
            await Plan("combosStart", "false");
            await shot("campaign-layout-empty-narrow");
            // Review fixes: the band at 1,274 px with More options open, the legend, a dearer plan, a real mix, the empty plan's big number narrow.
            Window!.Width = 1274;
            await Plan("combosCost", "true");
            await shot("campaign-layout-1274");
            await core.ExecuteScriptAsync("document.querySelector('.glegend').scrollIntoView({ block: 'end' });");
            await Task.Delay(300);
            await shot("campaign-layout-1274-legend");
            Window!.Width = 1000;
            await Plan("firstLocked", "false");
            await shot("campaign-layout-dearer");
            await core.ExecuteScriptAsync("document.querySelector('.glegend').scrollIntoView({ block: 'end' });");
            await Task.Delay(300);
            await shot("campaign-layout-dearer-legend");
            await Plan("combosStart", "false");
            await core.ExecuteScriptAsync("document.querySelector('.presets').scrollIntoView({ block: 'start' });");
            await Task.Delay(300);
            await shot("campaign-layout-empty-narrow-big");
            // A real mix that lights no ready-made goal (Human is not a goal), scrolled to the tiles' counts and the legend.
            await Plan("shortView", "false");
            await core.ExecuteScriptAsync("delete campView().plan.races['Human']; renderCampaign(); document.querySelector('.glegend').scrollIntoView({ block: 'end' });");
            await Task.Delay(300);
            await shot("campaign-layout-mix-legend");
            Window!.Width = 1274;
            await Combos("campaign-combos", "combos", "", "document.querySelector('#campSide').scrollIntoView({ block: 'start' });");
            await Combos("campaign-combos-empty", "plan", "");
            await Combos("campaign-start-combos", "combosStart", "");
            await Combos("campaign-combo-add", "plan", "comboForm = { index: null, picks: ['PAL', 'BER'], together: true, every: true, times: 3, unlock: false, must: false, price: window.campDemo.priceAdd, last: null, fromPin: null };");
            await Combos("campaign-combo-clash", "combos", "comboForm = { index: null, picks: window.campDemo.clashPicks, together: true, every: true, times: 3, unlock: false, must: true, price: window.campDemo.priceClash, last: null, fromPin: null };");
            await Combos("campaign-combos-cost", "combosCost", "", "document.querySelector('#campBand').scrollIntoView({ block: 'start' });");
            await Combos("campaign-combo-broken", "combosBroken", "");
            await Combos("campaign-combo-menu", "combos", "", "document.querySelector('#campBody .camp-list').scrollIntoView({ block: 'start' }); setTimeout(() => campOpenPop({ kind: 'menu', i: 5 }, document.querySelector('#campBody [data-cl=\"5\"][data-act=\"menu\"]')), 150);");
            // An empty card's example (campaign-combos-example): a trio played twice, a pair from the first run to come, neither, and Add this opened.
            const string playedTwice = "campView().played = [['SHD', 'SHM', 'ROG'], ['ROG', 'SHD', 'SHM']].map((k, i) => ({ n: i + 1, at: '2026-11-0' + (i + 1) + 'T20:00:00', race: 'Iksar', classes: k, gains: [], offPlan: false }));";
            const string noTrio = "campView().played = []; campView().runs = campView().runs.filter(r => r.state !== 'done');";
            await Combos("campaign-combos-try-trio", "plan", playedTwice);
            await Combos("campaign-combos-try-pair", "plan", noTrio);
            await Combos("campaign-combos-try-none", "combosStart", "campView().plan.combos = null; " + noTrio);   // a relevel on now stays: the no-plan page offers no pair from it
            await Combos("campaign-combos-try-open", "plan", playedTwice + " comboForm = { index: null, picks: ['SHD', 'ROG', 'SHM'], together: true, every: false, times: 3, unlock: false, must: false, price: window.campDemo.priceTry, last: null, fromPin: null, fromTry: true };");
            Window!.Width = 1000;
            await Combos("campaign-combos-try-narrow", "plan", playedTwice);
            Window!.Width = 1274;
            // What you want first: the card with its lists, with nothing ranked, a row's menu, an Unlock now with a clash, and narrow.
            async Task FirstShot(string name, string view, string script = "", string scroll = "")
            {
                await core.ExecuteScriptAsync($"data.reinc.campaign = structuredClone(window.campDemo.{view}); campMore = false; campLocal = null; rolesLocal = null; comboForm = null; campFirstClash = null; campFirstFlash = \"\"; campClosePop(); show('campaign'); {script} renderCampaign(); setTimeout(() => {{ document.querySelector('#campFirst').scrollIntoView({{ block: 'start' }}); {scroll} }}, 0);");
                await Task.Delay(500);
                await shot(name);
            }
            await FirstShot("campaign-first", "first");
            await FirstShot("campaign-first-tile", "first", "", "document.querySelector('#campSide').scrollIntoView({ block: 'start' });");
            await FirstShot("campaign-first-empty", "firstEmpty", "", "document.querySelector('#campSide')?.scrollIntoView({ block: 'start' });");
            await FirstShot("campaign-first-all", "firstAll");
            await FirstShot("campaign-first-once", "firstOnce", "", "document.querySelector('#campFirstRaces').scrollIntoView({ block: 'start' });");
            await FirstShot("campaign-start-first", "startFirst", "", "document.querySelector('#campSide').scrollIntoView({ block: 'start' });");
            await FirstShot("campaign-first-menu", "first", "", "setTimeout(() => campOpenPop({ kind: 'first', i: 'race:Iksar' }, document.querySelector('[data-first=\"menu\"][data-fk=\"race:Iksar\"]')), 150);");
            await FirstShot("campaign-first-clash", "firstClash", "campFirstClash = 'class:ROG';");
            await FirstShot("campaign-first-locked", "firstLocked", "", "document.querySelector('#campFirstRaces').scrollIntoView({ block: 'start' });");
            await FirstShot("campaign-first-done", "firstLocked", "{ const x = data.reinc.races.find(r => r.key === 'Troll'); x.rank = 3; campView().firstLane.races.find(r => r.key === 'Troll').line = '3/3: done at run 4.'; }", "document.querySelector('#campFirstRaces').scrollIntoView({ block: 'start' });");
            Window!.Width = 1000;
            await FirstShot("campaign-first-narrow", "first");
            Window!.Width = 1274;
            Window!.Width = 1000;
            await Combos("campaign-combos-narrow", "combos", "comboForm = { index: null, picks: ['PAL', 'BER'], together: true, every: true, times: 3, unlock: false, must: false, price: window.campDemo.priceAdd, last: null, fromPin: null };");
            Window!.Width = 1274;
            await core.ExecuteScriptAsync("campClosePop(); comboForm = null;");
            async Task Roles(string name, string script = "")
            {
                await core.ExecuteScriptAsync("data.reinc.campaign = structuredClone(window.campDemo.plan); rolesLocal = null; " + script + " show('classroles'); renderClassRoles(); document.querySelector('#main').scrollTop = 0;");
                await shot(name);
            }
            await Roles("classroles", "campView().newPlanner.check = { state: 'checked', difficulty: 4, relevels: 1, checks: true };");
            await Roles("classroles-table", "setTimeout(() => document.querySelector('.roles-table').scrollIntoView(), 0);");
            await Roles("classroles-foot", "setTimeout(() => document.querySelector('#main').scrollTop = 99999, 0);");
            await Roles("classroles-all", "document.body.style.zoom = 0.55; setTimeout(() => document.querySelector('.roles-table').scrollIntoView(), 0);");
            await core.ExecuteScriptAsync("document.body.style.zoom = '';");
            // A 1000 px wide window: the media queries see the real width.
            Window!.Width = 1000;
            await Roles("classroles-1000");
            Window!.Width = 1274;
            await Roles("classroles-edited", "rolesLocal = { carries: ['NEC', 'MAG', 'BST'], oneStrongSlow: true }; campView().newPlanner.carriesAreDefault = false;");
            await Roles("classroles-empty", "rolesLocal = { carries: [], oneStrongSlow: true };");
            await Roles("classroles-quiet", "campView().newPlanner.check = { state: 'quiet', difficulty: 0, relevels: 1, checks: false };");
            await Roles("classroles-spread", "campView().newPlanner.check = { state: 'spread', difficulty: null, relevels: 1, checks: true };");
            await Roles("classroles-norelevel", "campView().newPlanner.check = { state: 'norelevel', difficulty: null, relevels: 0, checks: true };");
            await Roles("classroles-nofarm", "campView().newPlanner.check = { state: 'off', difficulty: null, relevels: 1, checks: false }; campView().newPlanner.farmed = [];");
            await Roles("classroles-narrow", "const st = document.createElement('style'); st.textContent = '#page-classroles { max-width: 870px } .roles-grid { grid-template-columns: minmax(0, 1fr) !important }'; document.head.appendChild(st);");
            await core.ExecuteScriptAsync("data.reinc.campaign = window.campOrig ?? window.campSaved; campMore = false; show('campaign'); renderCampaign();");

            await core.ExecuteScriptAsync("relView = 'splits'; show('relevels'); renderRelevels();");
            await shot("relevels-splits");
            await core.ExecuteScriptAsync("relView = 'routes'; relAxis = 'time'; renderRelevels(); document.querySelector('#main').scrollTop = 99999;");
            await shot("relevels-hours");
            await core.ExecuteScriptAsync("relAxis = 'level'; store.set('relView', 'routes'); store.set('relAxis', 'level'); renderRelevels();");
            // Home while sharing is invite-only, after a code that didn't work.
            await core.ExecuteScriptAsync("data.settings.shareIntroSeen = false; data.settings.shareEnabled = false; show('home'); " +
                "shareStatus = { requireEnrollment: true, enabled: false, error: 'That code has expired, or it was already used.' }; renderHomeShare(); document.querySelector('#main').scrollTop = 0");
            await shot("home-share-code");
            await core.ExecuteScriptAsync("shareStatus = null; data.settings.shareIntroSeen = true; renderHomeShare();");
            // Help's "How Pathfinder counts", a screen at a time from its heading down.
            await core.ExecuteScriptAsync("show('help'); const m = document.querySelector('#main'); " +
                "m.scrollTop = document.querySelector('.help.counts').offsetTop - 60;");
            for (int i = 1; i <= 4; i++)
            {
                await shot("help-counts-" + i);
                await core.ExecuteScriptAsync("document.querySelector('#main').scrollTop += document.querySelector('#main').clientHeight - 60;");
            }
            // Help's links: the Motes card and the fragment card ("Not sure?"), then the click on the fragment card's Settings link.
            await core.ExecuteScriptAsync("show('help'); document.querySelector('#help-fragment').scrollIntoView({ block: 'start' }); document.querySelector('#main').scrollTop -= 220;");
            await shot("help-links");
            await core.ExecuteScriptAsync("document.querySelector('#help-fragment [data-anchor=\"fragmentSetting\"]').click();");
            await shot("settings-from-help");
            // Settings → Updates in each state, and What's new after an update (over Help), with notes, without, and during the re-read.
            foreach (var (pending, check, name) in new (string?, string?, string)[] { ("0.4.1", null, "ready"), (null, "checking", "checking"), (null, "latest", "latest"), (null, "failed", "failed") })
            {
                await core.ExecuteScriptAsync($"data.settings.updatesEnabled = true; data.settings.pendingUpdate = {(pending == null ? "null" : "'" + pending + "'")}; data.settings.updateCheck = {(check == null ? "null" : "'" + check + "'")}; " +
                    "show('settings'); renderSettings(); document.querySelector('#updatesRow').scrollIntoView({ block: 'center' });");
                await shot("settings-update-" + name);
            }
            await core.ExecuteScriptAsync("data.settings.pendingUpdate = null; data.settings.updateCheck = null; renderSettings();");
            foreach (var (notes, from, reread, name) in new (string?, string?, bool, string)[]
            {
                ("Updates wait for your click.\\n- Pathfinder never installs an update by itself.\\n- Check for updates answers in Settings.\\n- No re-read.", "0.4.0", false, "whats-new"),
                (null, null, false, "whats-new-no-notes"),
                ("Updates wait for your click.\\n- Pathfinder never installs an update by itself.\\n- The first start re-reads your logs once.", "0.4.0", true, "whats-new-reread"),
            })
            {
                await core.ExecuteScriptAsync($"show('help'); data.settings.whatsNew = {{ version: '0.4.1', from: {(from == null ? "null" : "'" + from + "'")}, notes: {(notes == null ? "null" : "'" + notes + "'")}, rereading: {(reread ? "true" : "false")} }}; renderWhatsNew();");
                await shot(name);
                await core.ExecuteScriptAsync("document.querySelector('#whatsNew').close(); data.settings.whatsNew = null; renderWhatsNew();");
            }
            // Upgrades: an item from the export, +5 to +10, with the demo bank.
            await core.ExecuteScriptAsync("upReq = Object.assign({}, UP_DEFAULT, { item: 'Cudgel of the Fool', tier: 5, goal: 10, gear: [{ tier: 5, progress: 0, place: '', on: true }] }); " +
                "show('upgrade'); upg = window.upgradeDemo; upItemsKey = upg.inventory.time + '|' + upItemList().size; upSent = []; renderUpgrade();");
            await shot("upgrade");
            await core.ExecuteScriptAsync("document.querySelector('#main').scrollTop = 99999");
            await shot("upgrade-bottom");
            // A fresh page (no Clear), then the cleared one with the bank's Undo showing beside "Undo clear".
            await core.ExecuteScriptAsync("document.querySelector('#main').scrollTop = 0; upReq = structuredClone(UP_DEFAULT); upUndo = null; upg = upg && Object.assign({}, upg, { plan: null }); syncUpForm(); renderUpgrade();");
            await shot("upgrade-fresh");
            await core.ExecuteScriptAsync("upReq = Object.assign({}, UP_DEFAULT, { item: 'Cudgel of the Fool', tier: 5, goal: 10, gear: [{ tier: 5, progress: 0, place: '', on: true }] }); upClearOrUndo(); upg = upg && Object.assign({}, upg, { plan: null }); renderUpPlan(); bankDirty = true; renderUpBank();");
            await shot("upgrade-cleared");
            // Three copies of it, merged: the copies list, the path chart and the steps (upSent: the plan's copies 1 and 2 are rows 1 and 2).
            await core.ExecuteScriptAsync("upReq = Object.assign({}, UP_DEFAULT, { item: 'Cudgel of the Fool', tier: 5, progress: 12, goal: 9, vtps: 1, gear: [" +
                "{ tier: 5, progress: 12, place: 'Worn', on: true }, { tier: 5, progress: 0, place: 'Bags', on: true }, { tier: 3, progress: 0, place: 'Bank', on: true }] }); " +
                "upUndo = null; bankDirty = false; document.querySelector('#main').scrollTop = 0; upg = window.upgradeCopies; upItemsKey = upg.inventory.time + '|' + upItemList().size; upSent = [1, 2]; renderUpgrade();");
            await shot("upgrade-copies");
            await core.ExecuteScriptAsync("document.querySelector('#main').scrollTop = document.querySelector('#upPlan').offsetTop - 20");
            await shot("upgrade-copies-plan");
            await core.ExecuteScriptAsync("document.querySelector('#main').scrollTop = 99999");
            await shot("upgrade-copies-bottom");
            // Settings' usage switch with its text (everything the summary holds).
            await core.ExecuteScriptAsync("show('settings'); renderSettings(); [...document.querySelectorAll('#main *')].find(e => e.children.length == 0 && e.textContent.trim() == 'Send anonymous usage counts').scrollIntoView({ block: 'center' })");
            await shot("settings-usage");
            // The meter's clock setting: "Fighting time" first, then "Kill time".
            await core.ExecuteScriptAsync("data.settings.overlays.filter(o => o.id === 'meter').forEach(o => o.visible = true); renderSettings(); show('settings'); document.querySelector('#meterSettings')?.scrollIntoView({ block: 'center' })");
            await shot("settings-meter-clock");
            // The Sharing preview, built.
            await core.ExecuteScriptAsync("data.settings.beta = true; data.settings.onBetaBuild = true; renderSettings(); show('settings'); sharePreview = window.shareDemo; renderShare(); document.querySelector('#main').scrollTop = 99999");
            await shot("settings-share");
            // Sharing switched on, mid-upload, with a link code showing; then off with the server asking for enrollment.
            // The setting goes on with the status, as in the app, so "Your data stays on this PC" above the card agrees
            // with it; and off again with it, for this shot and the ones after (Home's sharing card reads it too).
            await core.ExecuteScriptAsync("data.settings.shareEnabled = true; renderSettings(); show('settings'); sharePreview = null; shareStatus = { enabled: true, paused: false, from: null, busy: true, pending: 340, " +
                "counts: { crawl: 712, instance: 96, stretch: 141, reincarnation: 20, relevel: 5 }, pcs: 2, lastUpload: new Date(Date.now() - 180000).toISOString(), " +
                "requireEnrollment: false, link: { code: 'K7QM-3XPD', expires: new Date(Date.now() + 540000).toISOString() } }; renderShare(); document.querySelector('#main').scrollTop = 99999");
            await shot("settings-share-on");
            await core.ExecuteScriptAsync("data.settings.shareEnabled = false; renderSettings(); show('settings'); shareStatus = { enabled: false, requireEnrollment: true, error: 'Sharing needs an enrollment code from someone who already shares, or a link code from your other PC.' }; " +
                "shareLinkOpen = true; renderShare(); document.querySelector('#main').scrollTop = 99999");
            await shot("settings-share-off");
            await core.ExecuteScriptAsync("shareLinkOpen = false; shareStatus = null;");
            // The website's Home (site/img): as a player sees it once the one-time sharing card is answered.
            await core.ExecuteScriptAsync("data.settings.shareIntroSeen = true; show('home'); renderHome(); renderHomeShare(); document.querySelector('#main').scrollTop = 0");
            await shot("site-home");
            // The beta's Home: each stretch against your usual, to go on your route, the splits by place, and the off-route notice.
            await core.ExecuteScriptAsync("data.settings.beta = true; data.settings.routes = true; data.reinc.bandHome = window.bandDemo; window.hnSaved = JSON.stringify(data.reinc.homeNow); data.reinc.homeNow.mode = 'relevel'; show('home'); renderHome(); document.querySelector('#main').scrollTop = 0");
            await shot("home-band");
            await core.ExecuteScriptAsync("document.querySelector('#main').scrollTop = 600");
            await shot("home-band-lower");
            // The race by levels (relevel-race-by-levels): the engine's answers for made-up relevels, drawn on the beta's Home and History.
            // The copy's own relevel may be over: a made-up one in progress (a copy of the latest) is what Home races.
            await core.ExecuteScriptAsync("window.rbHomeSaved = JSON.stringify([data.reinc.homeNow, data.snapshot.level, data.reinc.currentLevel]); { const j = structuredClone(data.reinc.journeys.at(-1)); const c = window.raceDemos.going.you, e = c[c.length - 1]; Object.assign(j, { done: false, levelNow: 38, level: 38, reachedLevel: 38, activeHours: e.hours, etaHours: 3.4, etaTo: 50, levelFrom: 25, curve: c, projection: [e, { hours: e.hours + 3.4, level: 50 }] }); data.reinc.journeys.push(j); const h = data.reinc.homeNow; h.mode = 'relevel'; h.level = 38; h.now = { trio: j.trio, trioKey: j.trioKey, race: j.race, reincarnated: j.reincarnated, number: 13, level: 38, journeyIndex: data.reinc.journeys.length - 1 }; data.snapshot.level = 38; data.reinc.currentLevel = 38; }");
            await core.ExecuteScriptAsync("data.reinc.levelRaceHome = { ...window.raceDemos.going, trio: activeJourney().trio }; data.reinc.homeNow.mode = 'relevel'; data.reinc.journeyRaces.now ??= data.reinc.journeyRaces.all; show('home'); renderHome(); { const a = activeJourney(); data.reinc.bandHome = { level: 38, verdict: { aheadMinutes: 4, way: 'ahead', stretches: [], noUsual: [], hours: a.activeHours, usualHours: a.activeHours * 1.12 + 0.07 }, usualCurve: a.curve.map(p => ({ ...p, hours: p.hours * 1.12 })), toGo: { projection: a.projection ?? [] }, offRoute: null }; document.querySelector('#homeMain').innerHTML = raceCard(a); drawRace(); } document.querySelector('#raceChart')?.scrollIntoView({ block: 'center' })");
            await shot("home-race-going");
            await core.ExecuteScriptAsync("data.reinc.levelRaceHome = { ...window.raceDemos.going, trio: activeJourney().trio, best: null, gap: null, gapWay: null, bestHours: null, refigured: false }; data.reinc.bandHome = null; renderHome(); { const a = activeJourney(); data.reinc.bandHome = { level: 38, verdict: { aheadMinutes: 4, way: 'ahead', stretches: [], noUsual: [], hours: a.activeHours, usualHours: a.activeHours * 1.12 + 0.07 }, usualCurve: a.curve.map(p => ({ ...p, hours: p.hours * 1.12 })), toGo: { projection: a.projection ?? [] }, offRoute: null }; document.querySelector('#homeMain').innerHTML = raceCard(a); drawRace(); } document.querySelector('#homeHero')?.scrollIntoView({ block: 'start' }); document.querySelector('#raceChart')?.scrollIntoView({ block: 'center' })");
            await shot("home-race-nobest");
            await core.ExecuteScriptAsync("data.reinc.bandHome = window.bandDemo");
            foreach (var (name, key) in new[] { ("from-10", "from10"), ("short", "short"), ("thin", "thin"), ("none", "none") })
            {
                await core.ExecuteScriptAsync($"data.reinc.levelRace = window.raceDemos.{key}; relView = 'routes'; show('relevels'); renderRelevels(); document.querySelector('#main').scrollTop = {(key == "thin" ? 420 : 0)}");
                await shot("relevels-race-" + name);
            }
            await core.ExecuteScriptAsync("data.reinc.levelRace = window.raceDemos.from10; renderRelevels(); document.querySelector('#relevelsBody [data-info=raceByLevels]')?.click()");
            await Task.Delay(300);
            await shot("relevels-race-info");
            await core.ExecuteScriptAsync("document.querySelector('#infoPop')?.remove?.(); data.reinc.levelRace = null; document.body.click()");
            await core.ExecuteScriptAsync("window.rbSaved = JSON.stringify([data.reinc.homeKind, data.reinc.journeys, data.reinc.journeyRaces]); { const e = { target: 1, rows: [], bestCurve: null, band: { lo: [], hi: [], med: [] }, typicalHours: null, typicalPlayedHours: null, maxHours: 1, mixedRanks: false, refigured: false, splitLevels: [], bestOfEach: [], bestOfEachHours: null, bestOfEachUnderBest: null, now: null }; data.reinc.journeyRaces = { ...data.reinc.journeyRaces, all: e, now: null, next: { ...data.reinc.journeyRaces.next, race: e }, own: e }; } data.reinc.levelRaceBetween = window.raceDemos.between; homePick = 'between'; data.reinc.homeNow.mode = 'farming'; show('home'); renderHome(); [...document.querySelectorAll('#homeHero .muted')].find(e => /Typical 1/.test(e.textContent))?.scrollIntoView({ block: 'center' })");
            await shot("home-between-typical");
            await core.ExecuteScriptAsync("{ const [k, j, q] = JSON.parse(window.rbSaved); data.reinc.homeKind = k; data.reinc.journeys = j; data.reinc.journeyRaces = q; data.reinc.levelRaceBetween = null; homePick = null; data.reinc.homeNow.mode = 'relevel'; show('home'); renderHome(); document.querySelector('#main').scrollTop = 0; }");
            // Below the cap, levels/h is judged on every page (levels-judged-below-cap): the beta's engine words on made-up copies of the farmed rows (the demo's own are off the beta).
            await core.ExecuteScriptAsync("window.histSaved = JSON.stringify(data.history); (() => { const legs = []; for (const v of journeyVisits(activeJourney())) { const l = legs.find(x => x.zone === v.baseZone); if (l) l.rows.push(v); else legs.push({ zone: v.baseZone, rows: [v] }); } legs.slice(0, 2).forEach((l, i) => { for (const v of l.rows) { v.difficulty = 4; v.kind = 'farming'; v.leveled = { pace: 'slow', killSpeed: 0.81 }; v.stopLevelPace = { speed: 0.81, runs: 1, word: '19% slow', tone: 'warn' }; v.stopLevelSlow = 1; v.stopFarm = i ? { verdict: 'none', t5PerHour: 77 } : { verdict: 'less', pct: 0.12, t5PerHour: 77, usual: 88, basis: 'visits like this one' }; v.farmVerdict = v.stopFarm.verdict; v.farmPct = v.stopFarm.pct; } }); })(); renderHome(); document.querySelector('#main').scrollTop = 600");
            await shot("levels-judged-home-band-lower");
            await core.ExecuteScriptAsync("show('crawls'); document.querySelector('#hideShort').checked = false; renderCrawls(); document.querySelector('#main').scrollTop = 0");
            await AnswerCrawlTiles();
            await shot("levels-judged-crawls");
            await core.ExecuteScriptAsync("show('settings'); renderSettings(); document.querySelector('#main').scrollTop = 0");
            await shot("levels-judged-settings");
            await core.ExecuteScriptAsync("show('help'); document.querySelector('#help-farm').scrollIntoView({ block: 'start' }); document.querySelector('#main').scrollTop -= 20");
            await shot("levels-judged-help");
            await core.ExecuteScriptAsync("data.reinc.journeys.pop(); { const [h, l, cl] = JSON.parse(window.rbHomeSaved); data.reinc.homeNow = h; data.snapshot.level = l; data.reinc.currentLevel = cl; } data.history = JSON.parse(window.histSaved); show('home'); renderHome(); document.querySelector('#main').scrollTop = 0");
            // A try ahead (routes-explore): the first box ahead is dotted, the Next line, route line and legend say so, "to go"'s (i) calls it a rough guess. Made-up numbers, on a copy.
            await core.ExecuteScriptAsync("(() => { const c = JSON.parse(JSON.stringify(window.bandDemo)), t = c.toGo, i = Math.max(0, t.strip.findIndex(b => !b.run && b.to > c.level)); t.strip[i].place = 'Kedge Keep D' + (t.strip[i].place.match(/ D(\\d)$/)?.[1] ?? '2'); t.strip[i].try = true; const b = t.strip[i]; t.try = { place: b.place, name: b.place, range: b.from + '–' + b.to, rough: b.place + ' (' + b.from + '–' + b.to + ') is a try: 1 visit so far, so its time is a rough guess.' }; data.reinc.bandHome = c; })(); renderHome(); document.querySelector('#main').scrollTop = 0");
            await shot("home-band-try");
            await core.ExecuteScriptAsync("document.querySelector('.infotip[data-info=bandToGo]')?.click()");
            await shot("home-band-try-info");
            await core.ExecuteScriptAsync("document.querySelector('.infotip[data-info=bandToGo]')?.click(); data.reinc.bandHome = window.bandDemo; renderHome()");
            // The off-route notice: a made-up switch eight levels back (the demo relevel itself stays on its route).
            await core.ExecuteScriptAsync("data.reinc.bandHome = { ...window.bandDemo, offRoute: { sinceLevel: Math.max(2, window.bandDemo.level - 8), crawls: 4, minutes: 119.6, difficulty: 0, routeSwitchLevel: null, routeDifficulty: 2, offer: 'fastest', routeWords: window.bandDemo.toGo.runs.map((r, i) => (i ? 'then ' : '') + 'D' + r.difficulty + ' to ' + r.to).join(', ') } }; renderHome(); document.querySelector('#main').scrollTop = 0");
            await shot("home-off-route");
            // The notice when play went harder than the route (off-route-both-ways): it offers Most motes, and says the route's own words.
            await core.ExecuteScriptAsync("(() => { const b = " + FastestBand + ", lv = b.level; data.reinc.bandHome = { ...b, offRoute: { sinceLevel: Math.max(2, lv - 4), crawls: 4, minutes: 119.6, difficulty: 4, routeSwitchLevel: null, routeDifficulty: 2, offer: 'mostMotes', routeWords: 'D2 to 50' } }; })(); renderHome(); document.querySelector('#main').scrollTop = 0");
            await shot("home-off-route-harder");
            // "From here" is this relevel's only: Home's route line, Settings → How you level and Ask say so, with the way back (made-up page data on a copy).
            await core.ExecuteScriptAsync("window.routeKept = data.route; data.reinc.bandHome = " + FastestBand + "; data.route = " + FromHereRoute + "; renderHome(); document.querySelector('#main').scrollTop = 0; document.querySelector('[data-from-here-end]')?.scrollIntoView({ block: 'center' })");
            await shot("home-from-here");
            await core.ExecuteScriptAsync("data.settings.beta = true; show('settings'); renderSettings(); document.querySelector('[aria-label=\"How you level\"]').scrollIntoView({ block: 'center' })");
            await shot("settings-from-here");
            await core.ExecuteScriptAsync("routeDraft = null; routePrev = null; routeRange = null; askState.q = 'level'; askAnswer = window.askDemo['level']; show('ask'); renderAsk(); document.querySelector('#main').scrollTop = 0");
            await shot("ask-from-here");
            await core.ExecuteScriptAsync("data.route = window.routeKept; show('home'); renderHome()");
            // The beta's relevel with no crawl yet: Up next reads the route answer (reinc.now), not Ask's chain.
            await core.ExecuteScriptAsync("data.reinc.bandHome = null; data.reinc.now = window.nowDemo; if (data.reinc.homeNow.now) data.reinc.homeNow.now.journeyIndex = null; renderHome(); document.querySelector('#main').scrollTop = 0");
            await shot("home-now-answer");
            await core.ExecuteScriptAsync("data.reinc.now = null;");
            await core.ExecuteScriptAsync("data.settings.beta = false; data.settings.routes = false; data.reinc.bandHome = null; data.reinc.homeNow = JSON.parse(window.hnSaved); renderHome();");
            // History → Relevels' lower half: your relevels like-for-like, and where the hours went.
            await core.ExecuteScriptAsync("show('relevels'); document.querySelector('#main').scrollTop = 99999");
            await shot("relevels-bottom");
            // History → Relevels' rows from fixtures (relevel-history): EQLPATHFINDER_PREVIEW_HISTORY_DIR holds <name>.json files of {page, open, sort, pick}, the page data's classHistory
            // as the engine's tests write it (ClassHistoryPageTests.DumpFixturesForTheRenderWhenAsked), so the lanes, the words and the opened row render without a log that has them.
            if (Environment.GetEnvironmentVariable("EQLPATHFINDER_PREVIEW_HISTORY_DIR") is { Length: > 0 } fixtures && Directory.Exists(fixtures))
                foreach (var file in Directory.GetFiles(fixtures, "*.json").OrderBy(f => f, StringComparer.Ordinal))
                {
                    await core.ExecuteScriptAsync($"{{ const f = {File.ReadAllText(file)}; data.reinc.classHistory = f.page; data.settings.routes = true; relView = 'routes'; relSort = f.sort; relOpen = f.open; for (const k in relPick) delete relPick[k]; if (f.pick != null) relPick[f.open] = f.pick; show('relevels'); renderRelevels(); document.querySelector('#main').scrollTop = 0; (document.querySelector('.panel') ?? document.querySelector('#relevelsBody .relrow.cls'))?.scrollIntoView({{ block: f.open ? 'center' : 'start' }}); }}");
                    await Task.Delay(400);
                    await shot(Path.GetFileNameWithoutExtension(file));
                }
            await core.ExecuteScriptAsync("data.reinc.classHistory = null; relOpen = null; data.settings.routes = false;");
            // The roster in "set counts" mode.
            await core.ExecuteScriptAsync("show('roster'); document.querySelector('#editCounts').click()");
            await shot("roster-counts");
            // A log that has seen no reincarnation (and no counts set): Home's "Set counts" opens Roster's counts.
            if (await core.ExecuteScriptAsync("editingCounts = false; show('home'); renderHome(); !!document.querySelector('#page-home [data-set-counts]')") == "true")
            {
                await core.ExecuteScriptAsync("document.querySelector('#page-home [data-set-counts]').click()");
                await shot("home-set-counts");
            }
        });

        // The welcome tour, fed what the window would send: this PC's character, live, then its history read.
        var age = File.Exists(logs.LivePath) ? (DateTime.Now - File.GetLastWriteTime(logs.LivePath)).TotalSeconds : (double?)null;
        string Msg(object o) => JsonSerializer.Serialize(o, PageJson.Options);
        var init = Msg(new { kind = "init", mode = "firstrun", settings = new { overlaySize = "Standard" } });
        var chars = Msg(new
        {
            kind = "chars",
            logsDir = LogsDir,
            dirOk = true,
            gameRunning = false,
            selected = logs.Key,
            locked = false,
            characters = new[]
            {
                new { key = logs.Key, name = logs.Name, server = "Oggok", ageSeconds = (double?)Math.Min(age ?? 30, 30), mb = 1350.0, files = 3 },
                new { key = "Alt_oggok", name = "Grimsby", server = "Oggok", ageSeconds = (double?)(86400 * 4), mb = 12.0, files = 1 },
            },
        });
        var imported = Msg(new { kind = "imported", ok = true, read = true, summaryFailed = false, character = logs.Name, roster = svc.RosterCounts(), visits = svc.History(100_000).Count });
        // The Usage step's preview is the real recorder's own text: a first run's, held, with the steps reached so far.
        string previewText;
        using (var meter = new System.Diagnostics.Metrics.Meter(EqlPathfinder.Engine.Usage.UsageMetrics.MeterName, "1"))
        {
            var metrics = new EqlPathfinder.Engine.Usage.UsageMetrics(meter);
            using var held = new EqlPathfinder.Engine.Usage.UsageRecorder(null, metrics, held: true);
            metrics.Feature("setup-welcome");
            metrics.Feature("setup-usage");
            previewText = EqlPathfinder.Engine.Usage.UsageRecorder.ToJson(
                held.Preview(new EqlPathfinder.Engine.Usage.UsageContext("", "stable", Environment.OSVersion.Version.ToString(), null)), indented: true);
        }
        // The Ready step when the read didn't finish: what the window posts for each way it can end.
        string Failed(string cause, bool canRetry, string error) =>
            Msg(new { kind = "imported", ok = false, read = false, summaryFailed = false, cause, canRetry, percent = 100, error });
        var reportSample = SetupReport.Text(new SetupReportFacts(SetupStop.ReadFailed, 100, logs.Name,
            $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] import: System.IO.IOException: The process cannot access the file 'C:/Users/Someone/Games/Logs/eqlog_{logs.Name}_oggok.txt' because it is being used by another process.{Environment.NewLine}" +
            $"   at System.IO.FileStream.ValidateHandle(SafeFileHandle handle){Environment.NewLine}   at EqlPathfinder.Engine.IO.LogReader.Read() in C:/src/LogReader.cs:line 41{Environment.NewLine}",
            DateTime.Now.AddMinutes(-5), 3, 1350.0, "Windows 11 (26300)", 100));
        var previewMsg = Msg(new { kind = "usagePreview", text = previewText });
        string UsageMsg(bool? selected, bool noDeletes) => Msg(new { kind = "usage", usage = new { selected, noDeletes } });
        CaptureWeb(outDir, "welcome", 1000, 640, "welcome.html", async (core, shot) =>
        {
            await core.ExecuteScriptAsync($"feed({init}); feed({chars});");
            await shot("1-welcome");
            // Usage counts, first run: nothing chosen, then each answer, then what's sent.
            await core.ExecuteScriptAsync("show('usage')");
            await shot("usage");
            await core.ExecuteScriptAsync($"feed({UsageMsg(true, false)})");
            await shot("usage-yes");
            await core.ExecuteScriptAsync($"feed({UsageMsg(false, false)})");
            await shot("usage-no");
            await core.ExecuteScriptAsync($"feed({UsageMsg(true, false)}); feed({previewMsg}); document.querySelector('#seeSent').click(); feed({previewMsg});");
            await Task.Delay(150);
            await shot("usage-sent");
            await core.ExecuteScriptAsync("usageOpen = false; renderUsage();");
            await core.ExecuteScriptAsync("show('log')");
            await shot("2-log");
            await core.ExecuteScriptAsync("feed({kind:'progress', percent: 41, character: '" + logs.Name + "'}); show('reinc')");
            await shot("3-reading");
            await core.ExecuteScriptAsync($"feed({imported}); document.querySelector('[data-answer=yes]').click()");
            await shot("3-reinc");
            await core.ExecuteScriptAsync("show('overlay')");
            await shot("4-overlay");
            await core.ExecuteScriptAsync("show('share')");
            await shot("5b-share");
            // Invite-only sharing: the code box under the choice.
            await core.ExecuteScriptAsync("feed({ kind: 'shareConfig', requireCode: true }); choices.share = true; renderChoices();");
            await shot("5c-share-code");
            await core.ExecuteScriptAsync("shareNeedsCode = false; choices.share = false; renderChoices();");
            await core.ExecuteScriptAsync("show('ready')");
            await shot("6-ready");
            // The read didn't finish: the log in use (Try again), the report open, the report sent, an unknown error, nothing moving, a failed summary.
            await core.ExecuteScriptAsync($"feed({Failed("LogInUse", true, "The process cannot access the file because it is being used by another process.")}); show('ready')");
            await shot("ready-in-use");
            await core.ExecuteScriptAsync($"document.querySelector('[data-act=report]').click(); feed({Msg(new { kind = "reportText", text = reportSample })});");
            await shot("ready-report");
            await core.ExecuteScriptAsync($"feed({Msg(new { kind = "feedbackSent", from = "welcome", ok = true })})");
            await shot("ready-sent");
            await core.ExecuteScriptAsync($"report = {{ open: false, text: null, contact: '', sending: false, sent: false, error: null }}; feed({Failed("Unknown", false, "Nullable object must have a value.")})");
            await shot("ready-failed");
            await core.ExecuteScriptAsync("feed({kind:'progress', percent: 63, character: '" + logs.Name + "'}); feed({kind:'stalled', stalled: true, percent: 63})");
            await shot("ready-stalled");
            await core.ExecuteScriptAsync($"feed({Msg(new { kind = "stalled", stalled = false })}); feed({Msg(new { kind = "imported", ok = false, read = true, summaryFailed = true, cause = "Unknown", canRetry = false, percent = 100, error = "x", visits = 0 })})");
            await shot("ready-summary");
            await core.ExecuteScriptAsync($"feed({Failed("LogInUse", true, "x")}); show('reinc')");
            await shot("reinc-failed");
            await core.ExecuteScriptAsync($"report = {{ open: false, text: null, contact: '', sending: false, sent: false, error: null }}; feed({imported}); show('ready')");
            // A friend whose log never saw a reincarnation, after tapping PAL, MNK, ENC and Froglok once.
            await core.ExecuteScriptAsync("""
                [...read.roster.classes, ...read.roster.races].forEach(x => { x.logged = 0; x.rank = 0; x.entered = null; });
                ['PAL', 'MNK', 'ENC'].forEach(k => { const c = read.roster.classes.find(x => x.key === k); c.rank = 1; c.entered = 1; });
                const f = read.roster.races.find(x => x.key === 'Froglok'); f.rank = 1; f.entered = 1;
                reincAnswer = 'yes'; show('reinc');
                """);
            await shot("3-reinc-friend");
            // Nobody's log yet, with the game running: what a friend who never logged sees.
            await core.ExecuteScriptAsync("feed({kind:'chars', logsDir: 'C:\\\\Users\\\\Public\\\\Daybreak Game Company\\\\Installed Games\\\\EverQuest Legends\\\\Logs', dirOk: true, gameRunning: true, selected: null, characters: []}); show('log')");
            await shot("2-log-empty");
            // The tour from Help, usage counts on: Yes chosen, and No deletes.
            await core.ExecuteScriptAsync($"feed({Msg(new { kind = "init", mode = "tour", settings = new { overlaySize = "Standard" }, usage = new { selected = (bool?)true, noDeletes = true } })}); show('usage')");
            await shot("usage-tour");
            // The beta on with a regular build (routes off): the tour's flow has no How you level step.
            await core.ExecuteScriptAsync($"feed({Msg(new { kind = "init", mode = "firstrun", settings = new { overlaySize = "Standard", beta = true, routes = false } })}); show('overlay')");
            await shot("tour-regular-build");
            // The beta's How you level step: Fastest picked, nothing written until a card is clicked.
            await core.ExecuteScriptAsync($"feed({Msg(new { kind = "init", mode = "firstrun", settings = new { overlaySize = "Standard", beta = true, routes = true } })}); show('how')");
            await shot("how-you-level");
            // The same step once the engine's numbers arrive (made-up here; the foot names the engine's levels).
            await core.ExecuteScriptAsync("feed({ kind: 'tourRoutes', to: 50, choices: [{ choice: 'mostMotes', hours: 11.5, t5: 583 }, { choice: 'balanced', hours: 8.9, t5: 342 }, { choice: 'fastest', hours: 7.5, t5: 175 }] })");
            await shot("how-you-level-numbers");
        });
    }

    /// <summary>A page as WebView2 draws it, from a window parked off-screen; <c>shots</c> drives it and saves PNGs.</summary>
    /// <summary>The window being captured, so a shot can change its width.</summary>
    private static Window? Window;

    private static void CaptureWeb(string outDir, string prefix, int width, int height, string page,
        Func<CoreWebView2, Func<string, Task>, Task> shots)
    {
        var frame = new DispatcherFrame();
        var web = new Microsoft.Web.WebView2.Wpf.WebView2();
        var w = new Window
        {
            Width = width,
            Height = height,
            Left = -20000,
            Top = 0,
            WindowStyle = WindowStyle.None,
            ShowInTaskbar = false,
            ShowActivated = false,
            Content = web,
        };
        w.Show();
        Window = w;
        async Task Go()
        {
            try
            {
                // Off-screen windows count as hidden to Chromium; keep it painting.
                var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(outDir, "wv2"),
                    new CoreWebView2EnvironmentOptions("--disable-features=CalculateNativeWinOcclusion"));
                await web.EnsureCoreWebView2Async(env);
                var core = web.CoreWebView2;
                core.SetVirtualHostNameToFolderMapping("preview.local", outDir, CoreWebView2HostResourceAccessKind.Allow);
                var loaded = new TaskCompletionSource();
                core.NavigationCompleted += (_, _) => loaded.TrySetResult();
                // Script errors would only show as a blank or half-drawn page: collect them and write them out.
                await core.AddScriptToExecuteOnDocumentCreatedAsync("window.__errors = []; addEventListener('error', e => " +
                    "__errors.push((e.message || 'error') + ' @ ' + String(e.filename || '').split('/').pop() + ':' + e.lineno + ' (after shot ' + window.__last + ')'));");
                core.Navigate("https://preview.local/" + page);
                await loaded.Task;
                await shots(core, async name =>
                {
                    await core.ExecuteScriptAsync($"window.__last = '{name}'");   // an error says which shot it came after
                    await Task.Delay(700);
                    using var fs = File.Create(Path.Combine(outDir, $"{prefix}-{name}.png"));
                    await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, fs);
                });
                var errors = await core.ExecuteScriptAsync("JSON.stringify(window.__errors || [])");
                File.WriteAllText(Path.Combine(outDir, $"{prefix}-js-errors.txt"), errors);
            }
            catch (Exception ex) { File.WriteAllText(Path.Combine(outDir, $"{prefix}-error.txt"), ex.ToString()); }
            finally { frame.Continue = false; }
        }
        // WebView2 starts only inside a running message loop.
        w.Dispatcher.BeginInvoke(() => _ = Go());
        Dispatcher.PushFrame(frame);
        w.Close();
    }

    /// <summary>The installer's splash (vpk pack --splashImage, saved as Assets/splash.png): compass, wordmark, what it does.</summary>
    private static void RenderSplash(string path)
    {
        Brush Hex(string h) => (Brush)new BrushConverter().ConvertFromString(h)!;
        var compass = new Viewbox
        {
            Width = 84,
            Height = 84,
            Child = new Canvas
            {
                Width = 24,
                Height = 24,
                Children =
                {
                    Place(new System.Windows.Shapes.Ellipse { Width = 19, Height = 19, Stroke = Hex("#F0C860"), StrokeThickness = 1.4 }, 2.5, 2.5),
                    new System.Windows.Shapes.Path { Data = Geometry.Parse("M12,4.5 L14.3,12 12,19.5 9.7,12 Z"), Fill = Hex("#F0C860") },
                    Place(new System.Windows.Shapes.Ellipse { Width = 2.6, Height = 2.6, Fill = Hex("#141A22") }, 10.7, 10.7),
                },
            },
        };
        var word = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 18, 0, 0) };
        Chrome.FillWordmark(word, 24);
        var stack = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(compass);
        stack.Children.Add(word);
        stack.Children.Add(new TextBlock
        {
            Text = "Your crawls, measured. Your next move, suggested.",
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 13,
            Foreground = Hex("#A9B1BA"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 8, 0, 0),
        });
        stack.Children.Add(new TextBlock
        {
            Text = "Installing…",
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 11,
            Foreground = Hex("#8D959E"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 22, 0, 0),
        });
        var card = new Border
        {
            Width = 480,
            Height = 280,
            BorderBrush = Hex("#2A333E"),
            BorderThickness = new Thickness(1),
            Child = stack,
            Background = new RadialGradientBrush(Color.FromRgb(0x25, 0x2D, 0x39), Color.FromRgb(0x0D, 0x11, 0x16))
            {
                Center = new Point(0.5, 0.36),
                GradientOrigin = new Point(0.5, 0.36),
                RadiusX = 0.75,
                RadiusY = 0.95,
            },
        };
        card.Measure(new Size(480, 280));
        card.Arrange(new Rect(0, 0, 480, 280));
        card.UpdateLayout();
        // 1.5× so it stays sharp on the usual 125–150% displays.
        var rtb = new RenderTargetBitmap(720, 420, 144, 144, PixelFormats.Pbgra32);
        rtb.Render(card);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        using var fs = File.Create(path);
        enc.Save(fs);
    }

    private static UIElement Place(UIElement e, double left, double top)
    {
        Canvas.SetLeft(e, left);
        Canvas.SetTop(e, top);
        return e;
    }

    private static void RenderElement(FrameworkElement child, double width, string path)
    {
        var e = new Border { Width = width, Child = child };
        e.Measure(new Size(width, double.PositiveInfinity));
        e.Arrange(new Rect(e.DesiredSize));
        e.UpdateLayout();
        var rtb = new RenderTargetBitmap((int)(e.ActualWidth * 2), (int)(e.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
        rtb.Render(e);
        e.Child = null;   // free to be drawn again
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        using var fs = File.Create(path);
        enc.Save(fs);
    }

    /// <summary>
    /// Developer check: EQLPathfinder.exe --meter-snapshot &lt;outDir&gt; &lt;fights.db&gt; "&lt;date time&gt;" draws the fight meter's
    /// views for the session that was running then, from a fight database the CLI made (pathfinder fights --db).
    /// </summary>
    public static void RunMeter(string[] args)
    {
        var outDir = args[1];
        Directory.CreateDirectory(outDir);
        var app = new RenderOnlyApp();
        app.InitializeComponent();
        var logs = LogDiscovery.FindCharacters(LogsDir)[0];
        // A store not built yet (demo logs) is read from the logs first, as the app does on its first run.
        using (var meter = new EqlPathfinder.Engine.Combat.FightMeterService(logs, args[2])) if (meter.NeedsImport) meter.Import();
        using var store = new EqlPathfinder.Engine.Combat.FightStore(args[2]);
        var frame = EqlPathfinder.Engine.Combat.MeterViews.LookBack(store, logs.Key, logs.Name, DateTime.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture))
            ?? throw new InvalidOperationException("no fights before that time");
        var biggest = frame.Fights.Where(f => f.Stint == frame.Stint).MaxBy(f => f.Fighters.Count * 1_000_000L + f.Damage)!;
        foreach (var (name, q) in new (string, EqlPathfinder.Engine.Combat.MeterQuery)[]
                 {
                     ("fight-fighter", new("fight", "fighter")),
                     ("fight-opened", new("place", "fight", FightStart: biggest.Start, FightMob: biggest.Mob)),
                     ("place-fighter", new("place", "fighter")),
                     ("place-spell", new("place", "spell")),
                     ("place-mob", new("place", "mob")),
                     ("session-fight", new("session", "fight")),
                     ("place-me-spells", new("place", "fighter", Fighter: frame.Me)),
                     ("fight-me-spells", new("place", "fight", Fighter: frame.Me, FightStart: biggest.Start, FightMob: biggest.Mob)),
                     ("fight-member-spells", new("place", "fight", Fighter: biggest.Fighters.Where(p => !p.Value.Mine && p.Value.Kind == "other").Select(p => p.Key).FirstOrDefault(), FightStart: biggest.Start, FightMob: biggest.Mob)),
                     ("place-healing", new("place", "fighter", "healing")),
                     ("place-taken", new("place", "fighter", "taken")),
                 })
        {
            var w = new MeterWindow(new AppSettings());
            w.Show(frame, q);
            Render(w, Path.Combine(outDir, $"meter-{name}.png"), "#3A4048");
        }
        // The same crawl on the Kill time clock: the footer then names the other clock, "Fighting".
        var killSettings = new AppSettings();
        killSettings.Overlay(OverlayKinds.Meter).Options["clock"] = "kill";
        var killClock = new MeterWindow(killSettings);
        killClock.Show(frame, new("place", "fighter"));
        Render(killClock, Path.Combine(outDir, "meter-place-kill-clock.png"), "#3A4048");
        // A loadout the app hasn't met: no usual tick or percent, the footer says why (current-loadout).
        var notKnown = new MeterWindow(new AppSettings());
        notKnown.Show(frame with { NotKnown = true, Usual = null, Trio = null }, new("place", "fighter"));
        Render(notKnown, Path.Combine(outDir, "meter-not-known.png"), "#3A4048");
    }

    private static void Render(Window w, string path, string? backdrop)
    {
        var content = (FrameworkElement)w.Content;
        w.Content = null;
        var wrap = new Border
        {
            Background = (Brush)new BrushConverter().ConvertFromString(backdrop ?? "#141920")!,
            Padding = new Thickness(backdrop != null ? 16 : 0),
            Width = double.IsNaN(w.Width) ? double.NaN : w.Width,
            Child = content,
        };
        wrap.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        wrap.Arrange(new Rect(wrap.DesiredSize));
        wrap.UpdateLayout();
        var rtb = new RenderTargetBitmap((int)(wrap.ActualWidth * 2), (int)(wrap.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
        rtb.Render(wrap);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        using var fs = File.Create(path);
        enc.Save(fs);
    }

    /// <summary>Ask's range moved to 35-40 over <see cref="DemoRoute"/>: its legs cut to the range by hand, hours in proportion, answered under the key the page asks with.</summary>
    private const string RangeDemoScript = """
        routeRange = { from: 35, to: 40 };
        { const r = data.route, ls = r.legs.filter(l => l.to > 35 && l.from < 40).map(l => Object.assign({}, l, { from: Math.max(l.from, 35), to: Math.min(l.to, 40) }));
          const part = 5 / (r.to - r.from);
          routePrev = { key: routeAskKey(routeState().draft), route: Object.assign({}, r, { from: 35, to: 40, legs: ls, hours: r.hours * part, t5: r.t5 * part, moves: Math.max(0, ls.length - 1), travelHours: r.travelHours * part, name: r.name }) }; }
        renderAsk(); document.querySelector('#main').scrollTop = 0;
        """;

    /// <summary>
    /// Fills what the engine now works out into the made-up route fields of the shots (<c>RouteAnswer</c>: each card's token line and "less than Most motes", the card of the route in force, the
    /// switch's words, the legs' rates), so a demo shows them as the app does. Idempotent: called again after a script changes the route.
    /// </summary>
    private const string DemoFillScript = """
        window.demoFill = r => {
          for (const l of r.legs) {
            const lp = l.levelsPlayed ?? (l.to - l.from);
            l.levelsPerHour = l.ding ? null : l.hours > 0 ? lp / l.hours : null;
            l.t5PerHour = l.hours > 0 ? l.t5 / l.hours : null;
          }
          const fit = r.token.fit && r.token.extraHours != null, m = fit ? Math.round(r.token.extraHours * 60) : 0;
          const cost = (min, t5) => min > 0 ? `+${min} min${t5 ? ` · −${t5} Major-eq` : ""} for the token` : `${-min} min quicker${t5 ? ` · −${t5} Major-eq` : ""} with the token`;
          const lines = { mostMotes: cost(27, 0), balanced: m === 0 ? null : cost(m, 29), fastest: cost(9, 12) };
          const most = r.choices.find(c => c.choice === "mostMotes");
          for (const c of r.choices) {
            c.token = fit && lines[c.choice] ? { line: lines[c.choice], hours: 0, t5: 0 } : null;
            c.less = c.choice !== "mostMotes" && most.hours - c.hours > 0.05 ? `${(most.hours - c.hours).toFixed(1)} h and ${Math.round(most.t5 - c.t5)} Major-eq less than Most motes` : null;
          }
          const mine = r.choices.find(c => c.choice === r.choice) ?? r.choices[1];
          r.card = { hours: mine.hours, t5: mine.t5, token: mine.token?.line ?? null };
          r.token.switchWords = fit ? (m > 0 ? `+${m} min` : m < 0 ? `${-m} min quicker` : "no extra time") : null;
          return r;
        };
        """;

    /// <summary>A try on <see cref="DemoRoute"/> (routes-explore): Crushbone D4 at 21-24 (1 visit, players who share, a place open today), at the route's own difficulty, 6 min over the place it replaced. Made-up numbers.</summary>
    private const string TryDemoScript = """
        (() => {
          const r = data.route, i = r.legs.findIndex(l => l.place.startsWith("Estate")), e = r.legs[i];
          const words = "a try: 1 visit so far (players who share)";
          r.legs.splice(i, 1, { place: "Crushbone D4", name: "Crushbone D4", difficulty: 4, from: 21, to: 24, hours: 0.57, t5: 40, source: "players who share", pinned: false, token: false, try: true, tryWords: words, price: "≈ +6 min", ratesRough: true },
            { ...e, from: 24, hours: 0.64, t5: 45 });
          r.hours += 0.1; r.tryOn = true; r.tryPrice = "+6 min this relevel";
          r.world = { choice: "seeTheWorld", kind: "mix", hours: 9.1, t5: 323, words: "Places you've been least, at Balanced's difficulties", less: "0.7 h longer and 32 Major-eq less than Balanced", token: null };
          r.try = { place: "Crushbone D4", name: "Crushbone D4", range: "21–24", words, price: "≈ +6 min", switchPrice: "+6 min this relevel", visits: 1 };
          demoFill(r);
        })();
        """;

    /// <summary>
    /// See the world picked on <see cref="DemoRoute"/> (routes-explore): the legs say how well you know each place (own visits, so "new to you" has players who share as its source),
    /// each price is against the Balanced place it replaces, and the prices add up to the card's 0.7 h (25 + 14 + 3 = 42 min). The card's 9.1 h and 323 are Balanced's 8.4 h and 355 plus that.
    /// Made-up numbers.
    /// </summary>
    private const string WorldDemoScript = """
        (() => {
          const r = data.route, L = r.legs;
          r.choice = "seeTheWorld"; r.name = "See the world"; r.hours = 9.1; r.t5 = 323; r.tryOn = true; r.tryPrice = null;
          r.world = { choice: "seeTheWorld", kind: "mix", hours: 9.1, t5: 323, words: "Places you've been least, at Balanced's difficulties", less: "0.7 h longer and 32 Major-eq less than Balanced", token: null };
          r.worldNow = { kind: "mix", why: null, routeLine: "See the world", vsBalanced: "0.7 h longer and 32 Major-eq less than Balanced" };
          const set = (i, o) => Object.assign(L[i], { price: null, note: null }, o);
          set(0, { know: "been 9 times", source: "your visits", note: "nothing newer to you has numbers here" });
          set(1, { place: "Crushbone D4", name: "Crushbone D4", know: "new to you", source: "players who share", hours: 1.1 + 25 / 60, t5: 78, price: "+25 min against Befallen D4" });
          set(2, { place: "Lair of the Splitpaw D4", name: "Lair of the Splitpaw D4", know: "new to you", source: "players who share", hours: 1.1 + 14 / 60, t5: 74, price: "+14 min against Estate of Unrest D4" });
          set(3, { know: "been 5 times", source: "your visits" });
          set(4, { place: "Estate of Unrest D4", name: "Estate of Unrest D4", know: "been twice", source: "your visits" });
          set(5, { know: "new to you", source: "players who share" });
          set(6, { know: "been 4 times", source: "your visits" });
          set(7, { place: "Plane of Fear D0", name: "Plane of Fear D0", know: "been once", source: "your visits", hours: 0.83 + 3 / 60, price: "+3 min against Plane of Hate D0" });
          demoFill(r);
        })();
        """;

    /// <summary>The page data's route field for the Ask shot: the mock-up's player (Balanced to 42, 1 to 50, Kedge Keep and Mistmoore pinned, token at 3 of 5); the legs' 7 moves at 4 min.</summary>
    /// <summary>The demo's band Home as a Fastest answer: D2 all the way, its strip and line (for the shots that show the route in force being Fastest).</summary>
    /// <summary>
    /// The race by levels as the engine answers it for made-up relevels (the spec's cases), serialised as the page gets it: a 10 to 50, a WAR 1 to 10, the typical stopping at 44,
    /// a relevel nobody else covered, Home's open relevel (from the demo's own first stretch and level) and the typical between relevels.
    /// </summary>
    private static string LevelRaceDemos(JsonElement? band)
    {
        var t0 = new DateTime(2026, 11, 1, 12, 0, 0);
        TrioRelevel Rel(string trio, int from, int to, int diff = 4, double hpl = 0.1, int rank = 0, bool done = true, int day = 0, params (int From, int To, int Diff)[] ways)
        {
            var legs = (ways.Length > 0 ? ways : [(from, to, diff)]).Select(w => new JourneyLeg("The Crawl", w.Diff, w.From, w.To, 1, (w.To - w.From) * hpl * 60, w.To - w.From, 0)).ToList();
            var curve = new List<CurvePoint>();
            double h = 0;   // each level takes its own time and the curve adds them up: hours never go back
            for (int l = from; l <= to; l++) { curve.Add(new CurvePoint(Math.Round(h, 6), l)); h += hpl * (1 + 0.15 * Math.Sin(l * 1.7)); }
            return new TrioRelevel(trio, trio, "Human", t0.AddDays(day), t0.AddDays(day).AddHours(5), from, to, done, done ? RelevelEnd.Cap : RelevelEnd.Open)
            { Legs = legs, Curve = curve, Rank = rank, ActiveHours = curve[^1].Hours, Cap = 50 };
        }
        var trios = new[] { "MNK/SHM/MAG", "ENC/DRU/MNK", "RNG/CLR/BST", "SHD/WIZ/BRD", "PAL/NEC/ROG", "BER/CLR/WIZ", "MNK/DRU/BST", "WAR/SHM/ENC", "BRD/CLR/MAG", "DRU/WIZ/ROG", "SHM/MAG/NEC", "CLR/ROG/MNK" };
        var wide = trios.Select((n, i) => Rel(n, 1, 50, hpl: 0.1 + 0.012 * i, rank: i % 3, day: i, ways: [(1, 36, 4), (36, 50, 2)])).ToList();
        // thin: three relevels stopped at 44 and two went on to 50 (D2 from 44), so the typical stops at 44 and 44–50 has 2 relevels and a best
        var thin = trios.Take(5).Select((n, i) => i < 3 ? Rel(n, 1, 44, hpl: 0.1 + 0.01 * i, day: i) : Rel(n, 1, 50, hpl: 0.1 + 0.01 * i, day: i, ways: [(1, 44, 4), (44, 50, 2)])).Append(Rel("MNK/SHM/MAG", 1, 50, hpl: 0.12, day: 6, ways: [(1, 44, 4), (44, 50, 2)])).ToList();
        // shorts: each climbed with its second class alone (a DRU 1 to 10), as relevels that stopped at 10 do
        var shorts = trios.Take(5).Select((n, i) => Rel(n, 1, 10, hpl: 0.06 + 0.012 * i, day: i) with { Climbers = [new ClimberSpan(n.Split('/')[1], false, 1, 10)] }).ToList();
        LevelRace Race(List<TrioRelevel> others, TrioRelevel raced) => LevelRaces.Of(others.Append(raced).ToList(), others.Count, 50)!;
        var from10 = Race(wide, Rel("WAR/DRU/BRD", 10, 50, hpl: 0.15, rank: 2, day: 20, ways: [(10, 36, 4), (36, 50, 2)]));
        var shortRace = Race(shorts, Rel("WAR/CLR/ROG", 1, 10, hpl: 0.08, rank: 2, day: 20) with { Climbers = [new ClimberSpan("WAR", false, 1, 10)] });
        var thinRace = Race(thin.Take(5).ToList(), thin[5] with { Trio = "WAR/DRU/BRD", TrioKey = "WAR/DRU/BRD", Rank = 2 });
        var none = LevelRaces.Of([Rel("WAR/CLR/ROG", 1, 10, rank: 2, day: 20)], 0, 50)!;
        int level = 38, first = 25, diff = 4;
        if (band is { } b && b.GetProperty("verdict").GetProperty("stretches") is { ValueKind: JsonValueKind.Array } st && st.GetArrayLength() > 0)
        {
            level = b.GetProperty("level").GetInt32();
            first = st[0].GetProperty("from").GetInt32();
            diff = st[0].GetProperty("difficulty").GetInt32();
        }
        var others = trios.Take(8).Select((n, i) => Rel(n, 1, 50, diff, 0.1 + 0.012 * i, i % 3, day: i)).ToList();
        var going = Race(others, Rel("SHD/SHM/BRD", first, Math.Max(first + 1, level), diff, 0.15, 2, false, 20));
        var between = LevelRaces.Between(wide.Take(12).ToList(), 50, _ => 1.0, L => L < 36 ? 4 : 2);
        return JsonSerializer.Serialize(new { from10, @short = shortRace, thin = thinRace, none, going, between }, PageJson.Options);
    }

    private const string FastestBand = "(() => { const b = JSON.parse(JSON.stringify(window.bandDemo)); b.toGo.name = 'Fastest'; b.toGo.worldLine = null; b.toGo.runs = [{ difficulty: 2, to: 50 }]; b.toGo.strip.forEach(s => { s.place = s.place.replace(/ D4(?=$| )/, ' D2'); }); return b; })()";
    /** The demo route as it reads after "Fastest from here" on 41: Like you play is saved, Fastest is in force for this relevel. */
    private const string FromHereRoute = "Object.assign(" + DemoRoute + ", { choice: 'fastest', name: 'Fastest', savedChoice: 'likeYouPlay', savedName: 'Like you play', fromHere: { choice: 'fastest', level: 41, words: 'Fastest from 41' } })";
    private const string DemoRoute = "demoFill(" + """
        {"choice":"balanced","name":"Balanced","neverChose":false,"switchLevel":null,"finishedRelevels":3,"from":1,"to":50,"hours":8.63,"t5":326,"moves":7,"travelHours":0.47,"farmRate":50,"maxPins":8,
         "balanced":{"threshold":100,"words":"twice the 50 Major-eq/h a trio farming motes usually earns"},
         "choices":[{"choice":"fastest","hours":7.2,"t5":180,"moves":5,"highTo":null,"words":""},{"choice":"balanced","hours":8.4,"t5":355,"moves":7,"highTo":42,"words":"D4 to 42, then fastest"},{"choice":"mostMotes","hours":10.9,"t5":583,"moves":5,"highTo":50,"words":"D4 all the way"}],
         "like":{"choice":"likeYouPlay","hours":8.7,"t5":234,"price":"+1.5 h"},
         "rows":[{"switchLevel":50,"highDifficulty":4,"hours":10.4,"t5":583,"lostPerHourSaved":null,"name":"D4 all the way","choice":"mostMotes"},{"switchLevel":45,"highDifficulty":4,"hours":9.0,"t5":452,"lostPerHourSaved":94,"name":"D4 to 45, then fastest","choice":null},{"switchLevel":42,"highDifficulty":4,"hours":8.4,"t5":390,"lostPerHourSaved":108,"name":"D4 to 42, then fastest","choice":"balanced"},{"switchLevel":40,"highDifficulty":4,"hours":8.1,"t5":355,"lostPerHourSaved":116,"name":"D4 to 40, then fastest","choice":null},{"switchLevel":35,"highDifficulty":4,"hours":7.6,"t5":318,"lostPerHourSaved":74,"name":"D4 to 35, then fastest","choice":null},{"switchLevel":1,"highDifficulty":4,"hours":6.8,"t5":180,"lostPerHourSaved":173,"name":"Fastest 1–50","choice":"fastest"}],
         "pinOptions":[{"place":"Castle of Mistmoore","difficulties":[0,4]},{"place":"Kedge Keep","difficulties":[0,4]},{"place":"Plane of Sky","difficulties":[0]}],
         "legs":[{"place":"New Sebilis Expedition D4","name":"New Sebilis Expedition D4","difficulty":4,"from":1,"to":10,"hours":0.5,"t5":55,"source":"your visits","pinned":false,"token":false},{"place":"Befallen D4","name":"Befallen D4","difficulty":4,"from":10,"to":21,"hours":1.1,"t5":83,"source":"your visits","pinned":false,"token":false},{"place":"Estate of Unrest D4","name":"Estate of Unrest D4","difficulty":4,"from":21,"to":28,"hours":1.1,"t5":77,"source":"your visits and players who share","pinned":false,"token":false},{"place":"Castle of Mistmoore D4","name":"Castle of Mistmoore D4","difficulty":4,"from":28,"to":35,"hours":1.67,"t5":114,"source":"your visits","pinned":true,"token":false},{"place":"Lair of the Splitpaw D4","name":"Lair of the Splitpaw D4","difficulty":4,"from":35,"to":42,"hours":1.6,"t5":100,"source":"players who share","pinned":false,"token":false},{"place":"Ruins of Old Guk D0","name":"Ruins of Old Guk D0","difficulty":0,"from":42,"to":45,"hours":0.55,"t5":5,"source":"players who share","pinned":false,"token":true},{"place":"Kedge Keep D0","name":"Kedge Keep D0","difficulty":0,"from":45,"to":47,"hours":0.55,"t5":4,"source":"your visits","pinned":true,"token":true},{"place":"Plane of Hate D0","name":"Plane of Hate D0","difficulty":0,"from":47,"to":50,"hours":0.83,"t5":6,"source":"players who share","pinned":false,"token":true}],
         "gaps":[],
         "pins":[{"pin":{"place":"Kedge Keep","difficulty":null},"difficulty":0,"from":45,"to":47,"extraHours":0.1},{"pin":{"place":"Castle of Mistmoore","difficulty":4},"difficulty":4,"from":28,"to":35,"extraHours":0}],
         "travel":{"minutes":4,"moves":7,"yours":true},
         "token":{"done":3,"needed":5,"donePlaces":["Nagafen's Lair","Permafrost Keep","The Ruins of Old Paineel"],"missing":["The Ruins of Old Guk","Kedge Keep","Plane of Fear","Plane of Sky","Plane of Hate"],
          "chips":[{"place":"Nagafen's Lair","short":"Nagafen's Lair","done":true,"pinned":false,"noNumbers":false,"from":null,"to":null},{"place":"Permafrost Keep","short":"Permafrost","done":true,"pinned":false,"noNumbers":false,"from":null,"to":null},{"place":"The Ruins of Old Paineel","short":"Hole","done":true,"pinned":false,"noNumbers":false,"from":null,"to":null},
           {"place":"The Ruins of Old Guk","short":"Guk","done":false,"pinned":false,"noNumbers":false,"from":42,"to":45},{"place":"Kedge Keep","short":"Kedge","done":false,"pinned":true,"noNumbers":false,"from":45,"to":47},{"place":"Plane of Fear","short":"Fear","done":false,"pinned":false,"noNumbers":false,"from":null,"to":null},{"place":"Plane of Sky","short":"Sky","done":false,"pinned":false,"noNumbers":false,"from":null,"to":null},{"place":"Plane of Hate","short":"Hate","done":false,"pinned":false,"noNumbers":false,"from":null,"to":null}],
          "noNumbers":[],"fit":true,"fitted":["The Ruins of Old Guk","Kedge Keep"],"extraHours":0.23}}
        """ + ")";

    /// <summary>
    /// Token runs (docs/specs/token-runs.md), made-up numbers on <see cref="DemoRoute"/>: 3 of 5 done, so 2 places left to fit. Kedge is pinned and levelled through
    /// (45-47); the other is Fear, which isn't on the route, so it is one run at 47 (your visits only): Kedge to Fear to Hate is one more move, the next leg gives up
    /// 0.7 of a level, and the headline and the chip's price carry both. Guk and Hate stay route legs but aren't fitted, so the token chips and the legs agree.
    /// </summary>
    private const string RunDemoScript = """
        (() => {
          const r = data.route;
          r.legs.forEach(l => { if (!l.place.startsWith("Kedge")) l.token = false; });
          const k = r.legs.findIndex(l => l.place.startsWith("Plane of Hate")), hate = r.legs[k], less = 0.7, played = hate.to - hate.from - less;
          const saved = hate.hours * less / (hate.to - hate.from), runHours = 0.37, move = 4 / 60;
          r.legs[k] = { ...hate, levelsPlayed: played, hours: hate.hours - saved, t5: hate.t5 * played / (hate.to - hate.from) };
          r.legs.splice(k, 0, { place: "Plane of Fear D2", name: "Plane of Fear D2", difficulty: 2, from: 47, to: 47, hours: runHours, t5: 22, source: "your visits", pinned: false, token: true, run: true, levelsPlayed: less, share: "70% of a level", words: "One run at 47 · 70% of a level", ding: false, at: "one run at 47" });
          const price = runHours - saved + move;
          r.hours = Math.round((r.hours + price) * 100) / 100; r.moves += 1; r.travelHours = Math.round((r.travelHours + move) * 100) / 100; r.t5 += 22 - hate.t5 * less / (hate.to - hate.from);
          const fear = r.token.chips.find(c => c.short === "Fear"), guk = r.token.chips.find(c => c.short === "Guk");
          Object.assign(fear, { run: true, runWords: "one run at 47", extraHours: price });
          Object.assign(guk, { from: null, to: null });
          r.token.fitted = ["Kedge Keep", "Plane of Fear"]; r.token.extraHours = price; demoFill(r);
        })();
        """;

    /// <summary>A run after the ding (design rule 25), made-up numbers on <see cref="DemoRoute"/>: Fear's run at the cap (a place not on the route, your visits), with room at the bar's right end. Nothing banks its XP, so its price is the whole run and one more move.</summary>
    /// <summary>A token run of Plane of Fear D2 that plays <paramref name="levels"/> levels of the Hate leg or the last leg and reaches the level after them; {f} and {t} in <paramref name="words"/> are its two levels.</summary>
    private static string SpanDemoScript(string leg, int levels, string words) => """
        (() => {
          const r = data.route;
          r.legs.forEach(l => { if (!l.place.startsWith("Kedge")) l.token = false; });
          const k = "__LEG__" === "hate" ? r.legs.findIndex(l => l.place.startsWith("Plane of Hate")) : r.legs.length - 1, was = r.legs[k], n = __N__;
          const f = "__LEG__" === "hate" ? was.from : was.to - n, t = f + n, runHours = 1.13, move = 4 / 60, kept = was.to - t, all = was.to - was.from;
          const run = { place: "Plane of Fear D2", name: "Plane of Fear D2", difficulty: 2, from: f, to: t, hours: runHours, t5: 40, source: "your visits", pinned: false, token: true, run: true, whole: true, levelsPlayed: n, share: "", words: "__WORDS__".replace(/\{f\}/g, f).replace(/\{t\}/g, t), ding: false, at: "one run at " + f };
          const rest = { ...was, from: t, levelsPlayed: kept, hours: was.hours * kept / all, t5: was.t5 * kept / all };
          r.legs.splice(k, 1, ...(f > was.from ? [{ ...was, to: f, levelsPlayed: f - was.from, hours: was.hours * (f - was.from) / all, t5: was.t5 * (f - was.from) / all }] : []), run, ...(kept > 0 ? [rest] : []));
          const price = runHours - was.hours * n / all + move;
          r.hours = Math.round((r.hours + price) * 100) / 100; r.moves += 1; r.travelHours = Math.round((r.travelHours + move) * 100) / 100; r.t5 += 40 - was.t5 * n / all;
          const fear = r.token.chips.find(c => c.short === "Fear"), guk = r.token.chips.find(c => c.short === "Guk");
          Object.assign(fear, { run: true, runWords: "one run at " + f, extraHours: price });
          Object.assign(guk, { from: null, to: null });
          r.token.fitted = ["Kedge Keep", "Plane of Fear"]; r.token.extraHours = price; demoFill(r);
        })();
        """.Replace("__LEG__", leg).Replace("__N__", levels.ToString()).Replace("__WORDS__", words.Replace("\"", "\\\""));

    private const string DingDemoScript = """
        (() => {
          const r = data.route, runHours = 0.52, move = 4 / 60;
          r.legs.forEach(l => { if (!l.place.startsWith("Kedge")) l.token = false; });
          r.legs.push({ place: "Plane of Fear D1", name: "Plane of Fear D1", difficulty: 1, from: 50, to: 50, hours: runHours, t5: 30, source: "your visits", pinned: false, token: true, run: true, levelsPlayed: 0.5, share: "50% of a level", words: "One run at 50, after the ding", ding: true, at: "one run at 50, after the ding" });
          const price = runHours + move;
          r.hours = Math.round((r.hours + price) * 100) / 100; r.moves += 1; r.travelHours = Math.round((r.travelHours + move) * 100) / 100; r.t5 += 30;
          const fear = r.token.chips.find(c => c.short === "Fear"), guk = r.token.chips.find(c => c.short === "Guk");
          Object.assign(fear, { run: true, runWords: "one run at 50, after the ding", extraHours: price });
          Object.assign(guk, { from: null, to: null });
          r.token.fitted = ["Kedge Keep", "Plane of Fear"]; r.token.extraHours = price; demoFill(r);
        })();
        """;

    /// <summary>A new player's route field: no finished relevel (Fastest, nothing saved), the token at 0 of 5 with places that have no numbers, a pin with no numbers, travel a guess, every number the players who share's.</summary>
    /// <summary>The fifth card for a player with no visits (routes-explore): everywhere is new, so it is Balanced's route for now. Made-up numbers.</summary>
    private const string NewPlayerWorld = "data.route.world = { choice: \"seeTheWorld\", kind: \"new\", hours: 9.6, t5: 410, words: \"Everywhere is new to you yet: Balanced's route for now\", less: null, token: null };";

    private const string NewPlayerRoute = "demoFill(" + """
        {"choice":"fastest","name":"Fastest","neverChose":true,"switchLevel":null,"finishedRelevels":0,"from":1,"to":50,"hours":8.2,"t5":210,"moves":3,"travelHours":0.33,"farmRate":50,"maxPins":8,
         "balanced":{"threshold":100,"words":"twice the 50 Major-eq/h a trio farming motes usually earns"},
         "choices":[{"choice":"fastest","hours":8.2,"t5":210,"moves":3,"highTo":null,"words":""},{"choice":"balanced","hours":9.6,"t5":410,"moves":4,"highTo":38,"words":"D4 to 38, then fastest"},{"choice":"mostMotes","hours":11.8,"t5":640,"moves":4,"highTo":50,"words":"D4 all the way"}],
         "rows":[{"switchLevel":50,"highDifficulty":4,"hours":11.4,"t5":640,"lostPerHourSaved":null,"name":"D4 all the way","choice":"mostMotes"},{"switchLevel":45,"highDifficulty":4,"hours":10.4,"t5":520,"lostPerHourSaved":120,"name":"D4 to 45, then fastest","choice":null},{"switchLevel":40,"highDifficulty":4,"hours":9.8,"t5":445,"lostPerHourSaved":125,"name":"D4 to 40, then fastest","choice":null},{"switchLevel":38,"highDifficulty":4,"hours":9.3,"t5":410,"lostPerHourSaved":70,"name":"D4 to 38, then fastest","choice":"balanced"},{"switchLevel":1,"highDifficulty":4,"hours":8.2,"t5":210,"lostPerHourSaved":180,"name":"Fastest 1–50","choice":"fastest"}],
         "pinOptions":[{"place":"Plane of Sky","difficulties":[0]},{"place":"Kedge Keep","difficulties":[0,4]}],
         "legs":[{"place":"Befallen D4","name":"Befallen D4","difficulty":4,"from":1,"to":20,"hours":2.6,"t5":150,"source":"players who share","pinned":false,"token":false},{"place":"Estate of Unrest D4","name":"Estate of Unrest D4","difficulty":4,"from":20,"to":30,"hours":2.2,"t5":120,"source":"players who share","pinned":false,"token":false},{"place":"Castle of Mistmoore D4","name":"Castle of Mistmoore D4","difficulty":4,"from":30,"to":38,"hours":2.1,"t5":110,"source":"players who share","pinned":false,"token":false},{"place":"Kedge Keep D0","name":"Kedge Keep D0","difficulty":0,"from":38,"to":44,"hours":1.4,"t5":15,"source":"players who share","pinned":false,"token":true},{"place":"Plane of Hate D0","name":"Plane of Hate D0","difficulty":0,"from":44,"to":50,"hours":1.0,"t5":15,"source":"players who share","pinned":false,"token":true}],
         "gaps":[],
         "pins":[{"pin":{"place":"Plane of Sky","difficulty":null},"difficulty":null,"from":null,"to":null,"extraHours":null}],
         "travel":{"minutes":5,"moves":1,"yours":false},
         "token":{"done":0,"needed":5,"donePlaces":[],"missing":["Nagafen's Lair","Permafrost Keep","The Ruins of Old Paineel","The Ruins of Old Guk","Kedge Keep","Plane of Fear","Plane of Sky","Plane of Hate"],
          "chips":[{"place":"Nagafen's Lair","short":"Nagafen's Lair","done":false,"pinned":false,"noNumbers":true,"from":null,"to":null},{"place":"Permafrost Keep","short":"Permafrost","done":false,"pinned":false,"noNumbers":true,"from":null,"to":null},{"place":"The Ruins of Old Paineel","short":"Hole","done":false,"pinned":false,"noNumbers":true,"from":null,"to":null},{"place":"The Ruins of Old Guk","short":"Guk","done":false,"pinned":false,"noNumbers":false,"from":null,"to":null},
           {"place":"Kedge Keep","short":"Kedge","done":false,"pinned":false,"noNumbers":false,"from":38,"to":44},{"place":"Plane of Fear","short":"Fear","done":false,"pinned":false,"noNumbers":false,"from":null,"to":null},{"place":"Plane of Sky","short":"Sky","done":false,"pinned":true,"noNumbers":true,"from":null,"to":null},{"place":"Plane of Hate","short":"Hate","done":false,"pinned":false,"noNumbers":false,"from":44,"to":50}],
          "noNumbers":["Nagafen's Lair","Permafrost Keep","The Ruins of Old Paineel","Plane of Sky"],"fit":true,"fitted":["Kedge Keep","Plane of Hate"],"extraHours":0.4}}
        """ + ")";
}
