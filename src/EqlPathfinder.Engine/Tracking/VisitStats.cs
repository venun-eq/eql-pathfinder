using EqlPathfinder.Engine.Model;

namespace EqlPathfinder.Engine.Tracking;

/// <summary>The numbers shown for one visit. Rates use active minutes: time inside minus idle; Fight DPS alone divides by <see cref="FightMinutes"/>, the seconds you or your pet were hitting.</summary>
public sealed record VisitStats(
    string Id, DateTime Start, string Zone, string BaseZone, int? Difficulty, string? Trio, string? Race,
    int? LevelStart, int? LevelEnd, string State,
    double Minutes, double IdleMinutes, double ActiveMinutes, double? ResetMinutes,
    double KillLevels, double RewardLevels, bool RewardSizing, bool RewardEstimated, double? LevelsPerHour,
    double T5, double MoteT5, double FragmentT5, double ChestT5, double HighTierT5, double? T5PerHour, double? MotesOnlyPerHour,
    int Motes, int Fragments, string Tiers,
    int Kills, double? KillsPerMinute, double? MedianKillSeconds, int Deaths,
    long Damage, double? Dps, double? FightDps, double? FightMinutes, IReadOnlyList<KeyValuePair<string, long>> TopAbilities,
    bool Completed, bool Refunded, DateTime End)
{
    public double LevelsGained => KillLevels + RewardLevels;

    /// <summary>A stay outside any instance (<see cref="Visit.OpenWorld"/>): judged against your open-world visits to that zone, never an instance of the same name.</summary>
    public bool OpenWorld { get; init; }

    /// <summary>An open-world visit from the log's first line, in a zone the log never named (/log on came mid-hunt): its Time reads "From your log's first line", its zone "Unknown zone", and it is compared with nothing.</summary>
    public bool UnknownZone => OpenWorld && BaseZone.Length == 0;

    /// <summary>No rate, and not a raid or a cap visit: what "Hide visits too short to judge" hides (the page reads this, it does not recompute it).</summary>
    public bool TooShort { get; init; }
    /// <summary>The loadout slot the visit was played on, when the game's files named one; History's trio tooltip says "loadout 6" from it.</summary>
    public int? Slot { get; init; }

    /// <summary>How the trio is known: "who", "spells", "partial", "carried" or "none" (see <see cref="Analysis.TrioCall"/>).</summary>
    public string? TrioSource { get; init; }

    /// <summary>Leveling crawls, History: kill speed against your usual, "pace", "slow", "fast" or "none" (<see cref="Analysis.RunPace"/>).</summary>
    public string? Pace { get; init; }
    /// <summary>This crawl's kills a minute over your usual there (1.0 = the same).</summary>
    public double? KillSpeed { get; init; }
    /// <summary>"normal", "low" or "high": XP per kill against what the place gives at that level, at that XP penalty.</summary>
    public string? XpVerdict { get; init; }
    /// <summary>"fading" or "slower" when another place was clearly better at that level (<see cref="Analysis.PlaceCheck"/>).</summary>
    public string? PlaceVerdict { get; init; }
    public string? BetterPlace { get; init; }

    /// <summary>A farmed or grouped visit below the cap, in the beta: the leveling verdict it carries beside its Major-eq/h one (<see cref="Analysis.LevelsToo"/>). Kept apart from <see cref="Pace"/> and <see cref="KillSpeed"/>, which the Kill speed tile reads.</summary>
    public LeveledToo? Leveled { get; init; }

    /// <summary>A raid instance (" - Solo", " - Group" in its name): judged by its boss, not a pace.</summary>
    public bool Raid => BaseZone.EndsWith(" - Solo", StringComparison.Ordinal) || BaseZone.EndsWith(" - Group", StringComparison.Ordinal);
    /// <summary>Kills whose XP the log sizes (a kill whose XP line had no percent is left out): where XP per kill divides.</summary>
    public int XpKills { get; init; }
    /// <summary>This visit's kill XP per kill (<see cref="Rates.XpPerKill"/>): what the overlay shows.</summary>
    public double? XpPerKill => Rates.XpPerKill(KillLevels, XpKills);
    /// <summary>The kills' share of Levels/h, as the equation reads it: kills a minute x 60 x XP per kill / 100. Null unless every kill's XP is known and both rates exist.</summary>
    public double? KillLevelsPerHour => LevelsPerHour != null && XpKills == Kills && KillsPerMinute is { } kpm && XpPerKill is { } xpk ? kpm * 60 * xpk / 100 : null;
    public bool AtCap { get; init; }
    /// <summary>The percent of the cap's bar this visit filled: XP at the cap, kept toward the next cap, never levels (at-cap-levels). Includes the completion XP's estimate.</summary>
    public double CapBar { get; init; }
    /// <summary>
    /// How the row's Gained cell reads, one word for every page (at-cap-levels): "levels" (sized by a ding), "estimate" (the completion XP not
    /// sized yet, shown as "≈"), "unsized" (no kill XP to estimate from: "+?"), "ding" (levels then the cap's bar), "bar" (at the cap, kept),
    /// "carried" (the cap has since risen) and "lost" (<see cref="CapBank.LostAt"/>, set where History's rows are built).
    /// </summary>
    public string Gain { get; init; } = "levels";
    /// <summary>The reincarnation that lost this visit's bar before the cap rose; null when not.</summary>
    public DateTime? LostAt { get; init; }
    /// <summary>The classes of the trio that lost the cap's bar to their own reincarnation (<see cref="CapBank.LostClasses"/>); a page reads <see cref="LostAt"/>.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlySet<string>? LostClasses { get; init; }
    /// <summary>The visit read an XP line with no percent at the cap: the bar was full (per-character-xp).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool CapFull { get; init; }
    /// <summary>True when the cap has risen since this visit: its bar is carried into the new cap (a dinging visit keeps "ding" and the page reads this).</summary>
    public bool CapRose { get; init; }
    /// <summary>The fighting seconds were counted the older way (the logs for the visit are gone, so no re-read could count them the meter's way): joined across kills, so they read high. The page shows "≈" on Fighting, Fight DPS, Taken/s and Between s, and leaves the visit out of anyone's usual.</summary>
    public bool FightOldCount { get; init; }
    /// <summary>Seconds between kills: Active outside Fighting, over the kills. Null when Fighting is blank or there are no kills.</summary>
    public double? BetweenSeconds { get; init; }
    /// <summary>Damage that hit you a second of Fighting (you only: the log has no damage taken by your pet); null when Fighting is blank, or under the rate rule's kills.</summary>
    public double? TakenPerSecond { get; init; }
    /// <summary>Your usual Fight DPS here (<see cref="Analysis.FightUsual"/>) and how many earlier visits it is made of; the usual is null under <see cref="Analysis.RunPace.MinRuns"/>. Null for a visit with no Fight DPS or the older count.</summary>
    public double? FightUsual { get; init; }
    public int FightUsualRuns { get; init; }
    /// <summary>The levels the usual covers ("levels 36–40").</summary>
    public string? FightUsualLevels { get; init; }
    /// <summary>Fight DPS as a percent of <see cref="FightUsual"/>, whole percents as shown; null with no usual.</summary>
    public int? FightUsualPercent { get; init; }
    /// <summary>The share of Active spent in fights, whole percents as shown (Fighting's hover); null when Fighting is blank.</summary>
    public int? FightingPercent { get; init; }
    /// <summary>The top four abilities by whole percent of the visit's damage, as the Fight DPS hover lists them; empty with no damage.</summary>
    public IReadOnlyList<KeyValuePair<string, int>> AbilityPercents { get; init; } = [];
    /// <summary>The share of the damage the top four left out, whole percents; the hover shows it as "other" when above 0.</summary>
    public int OtherAbilityPercent { get; init; }

    /// <summary>True when History starts on the below-the-cap columns: the newest visit ended below its own day's cap, or there is none.</summary>
    public static bool NewestBelowCap(IEnumerable<VisitStats> rows)
    {
        VisitStats? newest = null;
        foreach (var v in rows) if (newest == null || v.Start > newest.Start) newest = v;
        return newest == null || newest.Gain is not ("ding" or "bar" or "carried" or "lost");
    }

    /// <summary>This row with your usual Fight DPS (<see cref="Analysis.FightUsual"/>) and how far its own Fight DPS sits from it.</summary>
    public VisitStats WithUsual(double? usual, int runs, string levels) => this with
    {
        FightUsual = usual,
        FightUsualRuns = runs,
        FightUsualLevels = levels,
        FightUsualPercent = usual > 0 && FightDps is { } d ? Percent(d, usual.Value) : null,
    };

    private static int Percent(double part, double whole) => (int)Math.Round(part / whole * 100, MidpointRounding.AwayFromZero);

    /// <summary>A visit that dings the cap: the active minutes up to the ding, which Levels/h divides by; null otherwise.</summary>
    public double? DingMinutes { get; init; }

    /// <summary>This row with its bar lost to the reincarnation at <paramref name="at"/> (null leaves it as it is).</summary>
    public VisitStats WithLost(DateTime? at) => at == null ? this : this with { LostAt = at, Gain = Gain is "ding" ? Gain : "lost" };

    /// <summary>What a visit's rewards come to as shown (<see cref="XpBars.Reward"/>): percent of levels' bars, of the cap's bar, whether it holds an estimate no ding will replace, and whether any was estimated.</summary>
    internal readonly record struct RewardView(double Percent, double CapPercent, bool Estimated, bool Has);

    internal static RewardView RewardsOf(Visit v, TrackerOptions o, Roster? roster = null, string? trio = null)
    {
        double pct = 0, cap = 0;
        bool estimated = false, has = false;
        var bar = XpBars.PenalisedBar(roster, trio ?? v.Trio, v.Start, o);   // the cap bar's chest is a fifth of the kills at their own penalty
        foreach (var r in v.Rewards)
        {
            // A visit from before the re-read has no kills by level, so no estimate: its measured share, as before.
            if (Shown(v, r, o, bar) is not { } c) { pct += r.Share; estimated |= r.Estimated || r.Unknown; continue; }
            pct += c.Percent; cap += c.CapPercent;
            has |= c.Has;
            // Final: an estimate no ding will replace (at the cap, past the cap's ding, two in a level, a level whose start wasn't known).
            estimated |= r.Estimated || r.Unknown || (c.Has && !r.Sizing && (c.CapPercent > 0));
        }
        return new(pct, cap, estimated, has);
    }

    /// <summary>One reward as shown (<see cref="XpBars.Reward"/>); null for a visit from before the re-read (no level, no kills by level).</summary>
    private static XpBars.Completion? Shown(Visit v, VisitReward r, TrackerOptions o, Func<int, double>? bar = null)
    {
        if (r.Level is not { } lv || r.KillPercentByLevel.Count == 0) return null;
        bool dingedCap = !r.Sizing && (r.Share > 0 || r.Unknown) && v.CapDingAt is { } cd && Math.Abs((cd - r.Time).TotalSeconds) <= 1.5;
        return XpBars.Reward(r.KillPercentByLevel, lv, o.CapOn(r.Time, lv), r.BarStart, r.Share, r.Sizing, dingedCap, r.Estimated && !r.Sizing, r.Unknown, bar);
    }

    /// <summary>
    /// What a visit's rewards come to as raw XP, each part at its own bar (<paramref name="bar"/> gives a level's raw XP): a reward's percent is the
    /// level it was read at plus, when it dinged, a spill into the next, so the part that fills the bar goes at that level's bar and the rest at the
    /// next one's. A reward with no level goes at <paramref name="landing"/>; the cap's bar part at the cap's.
    /// </summary>
    internal static double RewardsRaw(Visit v, TrackerOptions o, Func<int, double> bar, int landing)
    {
        double raw = 0;
        foreach (var r in v.Rewards)
        {
            if (Shown(v, r, o) is not { } c) { raw += r.Share / 100 * bar(landing); continue; }
            double fill = Math.Min(c.Percent, r.BarStart is { } b ? Math.Max(0, 100 - b) : double.PositiveInfinity);
            double measured = fill / 100 * bar(r.Level!.Value) + (c.Percent - fill) / 100 * bar(r.Level.Value + 1);
            raw += measured;
            // The cap's bar part is a fifth of the kills as they were played (their own penalty), not the cap bar's own pricing of it: past the cap's ding, what the measured part (fill and spill, each at its own bar) left of it.
            if (c.CapPercent > 0)
            {
                double fifth = XpBars.FifthRaw(r.KillPercentByLevel, bar);
                raw += o.CapOn(r.Time, r.Level.Value) <= r.Level.Value ? fifth : Math.Max(0, fifth - measured);
            }
        }
        return raw;
    }
    /// <summary>The boss slain in a raid, from the log.</summary>
    public string? Boss { get; init; }
    /// <summary>"raid", "open", "crawl" or "instance": how the zone was played (<see cref="Analysis.VisitWays"/>).</summary>
    public string Way => Analysis.VisitWays.Of(this);
    /// <summary>"raid", "grouped", "farming" or "leveling": how this visit is judged (<see cref="Analysis.VisitKinds"/>); null when not judged.</summary>
    public string? Kind { get; init; }
    /// <summary>Farming and grouped: "more", "usual", "less", "none" or "early" against your usual Major-eq/h of the same kind here (<see cref="Analysis.FarmPace"/>).</summary>
    public string? FarmVerdict { get; init; }
    /// <summary>How far above (+) or below (-) your usual Major-eq/h, as a fraction.</summary>
    public double? FarmPct { get; init; }
    public double? FarmUsual { get; init; }
    public int FarmRuns { get; init; }
    /// <summary>What the usual is of: "crawls you finished, solo", "instances you didn't finish" or "grouped".</summary>
    public string? FarmBasis { get; init; }
    /// <summary>The levels that usual is made of ("levels 38–42"), below the cap; null at the cap.</summary>
    public string? FarmLevels { get; init; }
    /// <summary>The band that verdict used (a visit's normal swing of Major-eq an hour here).</summary>
    public double? FarmBand { get; init; }
    /// <summary>The whole stop this visit is in (consecutive visits at one place judged by motes), judged as one against the same usual; null for a leveling or raid visit.</summary>
    public Analysis.FarmPace? StopFarm { get; init; }
    /// <summary>The stretch of History this visit is in (<see cref="Analysis.Stretches"/>).</summary>
    public int Stretch { get; init; }
    /// <summary>The clock a visit took, zone-in to zone-out (to now while inside): Active + Idle + After + Outside, so the parts add up to it.</summary>
    public double WholeMinutes { get; init; }
    /// <summary>Inside after the crawl completed with no kill to count (looting, walking out); 0 for a raid, which never completes.</summary>
    public double AfterMinutes { get; init; }
    /// <summary>Out of the instance mid-visit (a death, an errand): the visit's pauses.</summary>
    public double OutsideMinutes { get; init; }
    /// <summary>When the visit zoned out; null while it is still inside.</summary>
    public DateTime? ZonedOut { get; init; }
    /// <summary>Kill speed over the whole stop: consecutive crawls at one place and difficulty in one stretch (<see cref="Analysis.KillSpeeds"/>).</summary>
    public Analysis.KillPace? StopPace { get; init; }
    /// <summary>Kill speed over the whole stop by the leveling verdicts its farmed visits carry (<see cref="Leveled"/>); null when none has one.</summary>
    public Analysis.KillPace? StopLevelPace { get; init; }
    /// <summary>How many of the stop's runs the leveling verdict called slow, when the stop's own pace is within 15% of usual; else 0 (Home's place-by-place note).</summary>
    public int StopLevelSlow { get; init; }

    /// <param name="roster">With it the cap bar's chest reads the trio's penalty (<paramref name="trio"/>, else the visit's); without, none.</param>
    public static VisitStats From(Visit v, DateTime now, TrackerOptions o, bool isCurrent = false, Roster? roster = null, string? trio = null)
    {
        double secs = v.CrawlSeconds(now);
        double min = secs / 60;
        double idle = v.IdleSeconds(o.IdleThresholdSeconds, now) / 60;
        double active = ActiveTime.Minutes(v, o.IdleThresholdSeconds, now);
        var clock = Clock(v, now, min, idle, active);
        double fv = o.FragmentValue;
        // One rule for every rate (Rates): a finished crawl or 8 kills, else no rate. Never 0, never a 1-minute floor.
        double? Hourly(double x) => Rates.PerHour(x, active, v.Completed, v.Kills);
        double t5 = v.Loot.T5(fv);
        string state = v.Completed ? "finished"
            : v.Closed ? "left"
            : v.SegmentStart != null ? "in progress"
            : "paused";
        // The seconds the damage flowed (the meter's Fighting time over the visit), never more than Active; null when you dealt none (a healer in a group).
        double? fightMin = v.Damage.FightSeconds > 0 ? Math.Min(v.Damage.FightSeconds / 60, active) : null;
        var top = v.Damage.ByAbility.OrderByDescending(x => x.Value).Take(4).ToList();
        var rw = RewardsOf(v, o, roster, trio);
        bool atCap = v.LevelStart is { } ls0 && ls0 >= o.CapOn(v);
        double capBar = v.CapPercent + rw.CapPercent;
        double levels = v.KillPercent / 100 + rw.Percent / 100;
        // A visit that dings the cap: its Levels/h is what it did up to the ding (the rest is bar, which has no rate); under the kills a rate needs, none.
        double? dingMin = !atCap && v.CapDingAt is { } cd2 ? ActiveTime.MinutesTo(v, o.IdleThresholdSeconds, now, cd2) : null;
        double? rate = dingMin != null
            ? (v.KillTimes.Count(t => t <= v.CapDingAt) >= Rates.MinKills ? Rates.PerHour(levels, dingMin.Value) : null)
            : Hourly(levels);
        string gain = atCap ? (o.CapOn(now) > o.CapOn(v) ? "carried" : "bar")
            : dingMin != null && capBar > 0 ? "ding"
            : v.RewardSizing ? (rw.Has ? "estimate" : "unsized")
            : rw.Has && rw.Estimated ? "estimate"
            : "levels";
        var s = new VisitStats(
            v.Id, v.Start, v.Zone, v.BaseZone, v.Difficulty, v.Trio, v.Race, v.LevelStart, v.LevelEnd, state,
            min, idle, active, v.ResetMinutes,
            v.KillPercent / 100, rw.Percent / 100, v.RewardSizing, rw.Estimated,
            rate,
            t5, v.Loot.MoteT5, v.Loot.FragmentBaseT5 * fv, v.Loot.ChestT5(fv), v.Loot.HighTierT5(fv),
            Hourly(t5), Hourly(v.Loot.MoteT5),
            v.Loot.MoteCount, v.Loot.FragmentCount, FormatTiers(v.Loot),
            v.Kills, Rates.PerMinute(v.Kills, active, v.Completed, v.Kills), v.MedianKillSeconds, v.Deaths,
            v.Damage.Total, v.Damage.Total > 0 ? Rates.PerSecond(v.Damage.Total, active, v.Completed, v.Kills) : null,
            fightMin is { } fm ? Rates.PerSecond(v.Damage.Total, fm, v.Completed, v.Kills) : null, fightMin, top,
            v.Completed, v.Refunded, v.EndTime)
        {
            OpenWorld = v.OpenWorld,
            Boss = v.BossKilled,
            XpKills = v.XpKills,
            WholeMinutes = clock.Whole,
            AfterMinutes = clock.After,
            OutsideMinutes = clock.Outside,
            ZonedOut = clock.ZonedOut,
            AtCap = atCap,
            CapBar = capBar,
            CapFull = v.CapFullAt != null,
            Gain = gain,
            DingMinutes = dingMin,
            CapRose = o.CapOn(now) > o.CapOn(v),
            FightOldCount = fightMin != null && !v.Damage.MeterCounted,
            // What the rest of the time a kill took was: Active outside fights, a kill. Whole seconds are the page's to round.
            BetweenSeconds = fightMin is { } fm2 && v.Kills > 0 ? (active - fm2) * 60 / v.Kills : null,
            FightingPercent = fightMin is { } fm4 && active > 0 ? Percent(fm4, active) : null,
            AbilityPercents = v.Damage.Total > 0 ? top.Select(a => new KeyValuePair<string, int>(a.Key, Percent(a.Value, v.Damage.Total))).ToList() : [],
            OtherAbilityPercent = v.Damage.Total > 0 && top.Count > 0 ? Percent(v.Damage.Total - top.Sum(a => a.Value), v.Damage.Total) : 0,
            TakenPerSecond = fightMin is { } fm3 ? Rates.PerSecond(v.Damage.Taken, fm3, v.Completed, v.Kills) : null,
        };
        // Controls "Hide visits too short to judge": true when below rate threshold (except raids, judged by boss).
        return s with { TooShort = Rates.Early(v.Completed, v.Kills) && !s.Raid, Slot = v.Slot };
    }

    /// <summary>
    /// The visit's whole clock and where it went: inside (active and idle), outside on its pauses, and what is left after the crawl
    /// completed. After is the remainder floored at 0 and the whole is the sum of the four, so the parts always add up to it.
    /// </summary>
    private static (double Whole, double After, double Outside, DateTime? ZonedOut) Clock(Visit v, DateTime now, double inside, double idle, double active)
    {
        bool open = !v.Closed && v.ExitedAt == null;
        var end = open ? now : v.ExitedAt ?? v.EndTime;
        double outside = v.Pauses.Sum(p => Math.Max(0, (Min(p.To, end) - Max(p.From, v.Start)).TotalMinutes));
        double after = Math.Max(0, (end - v.Start).TotalMinutes - outside - inside);
        return (active + idle + after + outside, after, outside, open ? null : end);
    }
    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;
    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;

    /// <summary>"Gr 1  Maj 6  frag Maj 4" — highest tier first.</summary>
    public static string FormatTiers(LootTally t)
    {
        var parts = new List<string>();
        for (int i = 10; i >= 1; i--) if (t.Motes[i] > 0) parts.Add($"{MoteTiers.Abbrev((MoteTier)i)} {t.Motes[i]}");
        for (int i = 10; i >= 1; i--) if (t.Fragments[i] > 0) parts.Add($"frag {MoteTiers.Abbrev((MoteTier)i)} {t.Fragments[i]}");
        return string.Join("  ", parts);
    }
}

/// <summary>A run of visits to the same zone and difficulty with short gaps: "tonight's Kedge D4".</summary>
public sealed record SessionStats(
    string? Zone, int? Difficulty, int Visits, double T5, double MoteT5, double CrawlMinutes, double WallMinutes,
    double Levels, double? T5PerHourCrawl, double? T5PerHourWall, double? LevelsPerHourCrawl, double? LevelsPerHourWall,
    int Kills, int HighTierDrops, bool Finished = false)
{
    /// <summary>The percent of the cap's bar the session filled, and whether it holds a completion XP no ding will size (at-cap-levels).</summary>
    public double CapBar { get; init; }
    public bool CapEstimated { get; init; }

    /// <summary>True when the session has visits but not yet a completed crawl or enough kills for a rate (<see cref="Rates"/>).</summary>
    public bool Early => Visits > 0 && Rates.Early(Finished, Kills);

    /// <summary><see cref="Rates.MinKills"/>, for the page to say when the rates start.</summary>
    public int RateFromKills => Rates.MinKills;

    public static SessionStats From(IReadOnlyList<Visit> visits, DateTime now, TrackerOptions o, Roster? roster = null, Func<Visit, string?>? trioOf = null)
    {
        if (visits.Count == 0) return new(null, null, 0, 0, 0, 0, 0, 0, null, null, null, null, 0, 0);
        double t5 = 0, mt5 = 0, crawl = 0, lv = 0, bar = 0;
        bool barEst = false;
        int kills = 0, hi = 0;
        bool finished = false;
        DateTime first = visits.Min(v => v.Start), last = DateTime.MinValue;
        foreach (var v in visits)
        {
            t5 += v.Loot.T5(o.FragmentValue);
            mt5 += v.Loot.MoteT5;
            crawl += ActiveTime.Minutes(v, o.IdleThresholdSeconds, now);
            finished |= v.Completed;
            var rw = VisitStats.RewardsOf(v, o, roster, trioOf?.Invoke(v));
            lv += v.KillPercent / 100 + rw.Percent / 100;
            bar += v.CapPercent + rw.CapPercent;
            barEst |= rw.CapPercent > 0;
            kills += v.Kills;
            hi += v.HighTier.Sum(h => h.Count);
            var end = !v.Closed && v.SegmentStart != null ? now : v.EndTime;
            if (end > last) last = end;
        }
        double wall = Math.Max(0, (last - first).TotalMinutes);
        // Both rates follow the one rule over the session (Rates); the wall-clock one divides by time between crawls too.
        double? Rate(double x, double min) => Rates.PerHour(x, min, finished, kills);
        var z = visits[^1];
        return new(z.BaseZone, z.Difficulty, visits.Count, t5, mt5, crawl, wall, lv,
            Rate(t5, crawl), Rate(t5, wall), Rate(lv, crawl), Rate(lv, wall), kills, hi, finished)
        { CapBar = bar, CapEstimated = barEst };
    }

    /// <summary>
    /// Crawls (open-world visits left out) ending the list that share its zone and difficulty, each starting within the gap of the previous end. With
    /// <paramref name="counts"/>, the session stops at the first visit (going back) it refuses: a farming session leaves out the relevel crawl before it.
    /// </summary>
    public static List<Visit> CurrentSession(IReadOnlyList<Visit> chronological, double gapMinutes = 30, Func<Visit, bool>? counts = null)
    {
        var result = new List<Visit>();
        for (int i = chronological.Count - 1; i >= 0; i--)
        {
            var v = chronological[i];
            if (v.OpenWorld) continue;   // an open-world visit is not a crawl: it is no part of the session, and doesn't end it
            if (counts != null && !counts(v)) break;
            if (result.Count > 0)
            {
                var next = result[0];
                if (v.BaseZone != next.BaseZone || v.Difficulty != next.Difficulty) break;
                if ((next.Start - v.EndTime).TotalMinutes > gapMinutes) break;
            }
            result.Insert(0, v);
        }
        return result;
    }
}

/// <summary>What <see cref="VisitStats.Leveled"/> holds: the same words as <see cref="VisitStats.Pace"/>, <see cref="VisitStats.KillSpeed"/>, <see cref="VisitStats.XpVerdict"/>, <see cref="VisitStats.PlaceVerdict"/> and <see cref="VisitStats.BetterPlace"/>.</summary>
public sealed record LeveledToo(string Pace, double? KillSpeed, string? Xp, string? Place, string? Better);
