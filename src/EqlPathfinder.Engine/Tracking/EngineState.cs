namespace EqlPathfinder.Engine.Tracking;

public sealed class TrackerOptions
{
    /// <summary>
    /// Fragment value in same-tier motes (default 3.56 for +9 gear, 2.0 for spells; see <see cref="Model.Potential.FragmentValue"/>
    /// and docs/motes-and-fragments.md).
    /// </summary>
    public double FragmentValue { get; set; } = Model.Potential.RecommendedFragmentValue;
    /// <summary>Re-entering the same instance within this window continues the visit, unless you were removed from it, camped, finished it or made a new instance (docs/specs/open-world-visits.md).</summary>
    public double ResumeMinutes { get; set; } = 30;
    /// <summary>The difficulties you farm for motes (Settings → How you play): visits there are judged by Major-eq an hour, the rest as leveling.</summary>
    public IReadOnlyCollection<int> FarmDifficulties { get; set; } = Analysis.VisitKinds.DefaultFarmed;
    /// <summary>
    /// Gaps longer than this (zone-in to first kill, between kills, last kill to end) count as idle beyond the threshold.
    /// Default 3 minutes filters real breaks while keeping normal medding, buffing, and travel active.
    /// </summary>
    public double IdleThresholdSeconds { get; set; } = 180;
    /// <summary>No log lines for this long while inside an instance ends the visit (game closed, server restart).</summary>
    public double SilentLogMinutes { get; set; } = 30;
    /// <summary>A gap since the previous instance longer than this is a break, not a reset.</summary>
    public double ResetCapMinutes { get; set; } = 30;
    /// <summary>best: your best farming zone since the 11-10 patch; usual: the median of all that farming; manual: FarmRateManual.</summary>
    public string FarmRateMode { get; set; } = "best";
    /// <summary>The rate you typed; also the fallback until the logs have three farming crawls since the patch.</summary>
    public double FarmRateManual { get; set; } = DefaultFarmRate;
    /// <summary>The farm rate before you set one or farm enough (Major-eq/h). Pages call it the default when it's in use.</summary>
    public const double DefaultFarmRate = 50;
    /// <summary>What you optimize for: balanced (levels against motes), speed (levels/h), motes (Major-eq/h) or rare (above Major drops).</summary>
    public string Goal { get; set; } = "balanced";
    /// <summary>Whether the beta's routes are on, and the choices saved for the tracked character: a mirror the App sets in the statement that saves them (never saved from here), so the overlay and the Next line read the route the page does.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Routes { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public Analysis.RoutePrefs? Route { get; set; }
    /// <summary>The expansions the level cap is read from, by the day of play (<see cref="Tracking.Expansions"/>). Shipped in the release, never saved.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public IReadOnlyList<Expansion> Expansions { get; set; } = Tracking.Expansions.All;
    /// <summary>The app is reading the logs again because the player answered the Kunark question: the page says so while it runs (kunark-owned-choice). Set by the app, never saved.</summary>
    public bool AnswerReading { get; set; }
    /// <summary>The level cap on the day of <paramref name="t"/>; with <paramref name="level"/> above it, the cap that holds the level.</summary>
    public int CapOn(DateTime t, int? level = null) => Tracking.Expansions.CapOn(Expansions, t, level);
    /// <summary>The cap on the day a visit started, at its level.</summary>
    public int CapOn(Visit v) => CapOn(v.Start, v.LevelStart);
    /// <summary>The highest cap in the list, for sizing arrays only.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int MaxCap => Tracking.Expansions.MaxCap(Expansions);
    /// <summary>The first expansion's cap: the levels every XP penalty count is true for (<see cref="Incarnation.RankAt"/>).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public int BaseCap => Expansions.Count == 0 ? 50 : Expansions[0].LevelCap;
    /// <summary>The XP multiplier of the bar at <paramref name="level"/> for the trio's classes (<see cref="Roster.TrioRankAt"/>).</summary>
    public double XpAt(Roster roster, IEnumerable<string>? trioClasses, int level, DateTime? since = null) =>
        Analysis.Planner.XpMultiplier(roster.TrioRankAt(trioClasses, level, BaseCap, since));
    /// <summary>Your priorities for the next trio (the app's Plan page).</summary>
    public Analysis.PlanPrefs Plan { get; set; } = Analysis.PlanPrefs.Default;
    /// <summary>
    /// Reincarnation counts you entered for the tracked character, by <see cref="Roster.Key"/>: what the log can't know
    /// (reincarnations from before logging was on). Reincarnations the log sees after each entry add to it.
    /// </summary>
    public Dictionary<string, EnteredCount> EnteredCounts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>"I've reincarnated this Count times so far", said at AsOf.</summary>
public sealed record EnteredCount(int Count, DateTime AsOf);

/// <summary>One class or race: how many times it has reincarnated and where it is now.</summary>
public sealed class Incarnation
{
    public string Name { get; set; } = "";
    /// <summary>Reincarnations so far: the log's, or your entered count plus the log's since you entered it.</summary>
    public int Rank { get; set; }
    /// <summary>When the log showed each reincarnation.</summary>
    public List<DateTime> Seen { get; set; } = new();
    /// <summary>
    /// Beside <see cref="Seen"/>: the level each reincarnation counts up to, as the log saw it. The highest level the class or race had been seen
    /// at before it, or the cap of that day when the log never saw it there, and never less than the first expansion's cap (a reincarnation
    /// always counts for the levels that were there from the start). See <see cref="RankAt"/>.
    /// </summary>
    public List<int> SeenLevels { get; set; } = new();
    /// <summary>The highest level seen since the last reincarnation; null until a ding or /who with it active (<see cref="Level"/> restarts at 1, which is no sighting).</summary>
    public int? Peak { get; set; }
    /// <summary>When the count typed in Settings was said (<see cref="EnteredCount.AsOf"/>); set whenever <see cref="Rank"/> is.</summary>
    public DateTime? EnteredAsOf { get; set; }
    /// <summary>
    /// The rank the log last stated, and when: a second or later reincarnation says it ("You have improved Class
    /// Reincarnation: Shadow Knight 2"). 0 until such a line; a first ("gained the ability") states none.
    /// </summary>
    public int LoggedRank { get; set; }
    public DateTime? LoggedAt { get; set; }
    public DateTime? Reincarnated { get; set; }
    /// <summary>Highest level seen since its last reincarnation (null until a ding or /who with it active).</summary>
    public int? Level { get; set; }
    public DateTime? ReachedCap { get; set; }
    public DateTime? LastActive { get; set; }
    /// <summary>
    /// Whether the log (or your count) pins <see cref="Rank"/>: false only where the log came late (<see cref="Roster.LogCameLate"/>), nothing was
    /// entered, no line names the class and its count is below 3 (it could be at 3/3 already). Set wherever <see cref="Rank"/> is (<see cref="Roster.SetRank"/>).
    /// </summary>
    public bool Sure { get; set; } = true;
    /// <summary>The times in <see cref="Seen"/> that were counted from two /who's, not read from a line: the game writes none past 3/3 (relevel-model, decision 6). They are not sent.</summary>
    public List<DateTime> Unannounced { get; set; } = new();
    /// <summary>Each time the log first saw it at the cap, one for each life (<see cref="ReachedCap"/> is cleared at the next reincarnation, so nothing else says who was capped help in an earlier relevel).</summary>
    public List<DateTime> CapSeen { get; set; } = new();

    /// <summary>
    /// The reincarnations that make the bar at <paramref name="level"/> (the XP to go from it to the next) bigger: all of them below
    /// <paramref name="baseCap"/> (the first expansion's cap, where <see cref="Rank"/> is the whole truth), and from there only the ones the log
    /// saw made after the class had reached the level above it. Counts typed in Settings and gaps below a stated rank count up to the base cap only.
    /// <paramref name="since"/>: as it stood then (the reincarnations after it left out, with 30 s of slack as <see cref="Roster.TrioRank"/> has).
    /// </summary>
    public int RankAt(int level, int baseCap, DateTime? since = null)
    {
        int upTo = since is { } s ? Seen.Count(t => t <= s.AddSeconds(30)) : Seen.Count;
        if (level < baseCap) return since is null ? Rank : Math.Max(0, Rank - (Seen.Count - upTo));
        int n = 0;
        for (int k = 0; k < upTo; k++)
            if ((EnteredAsOf is not { } e || Seen[k] > e) && (k < SeenLevels.Count ? SeenLevels[k] : baseCap) > level) n++;
        return n;
    }
}

/// <summary>A /who (its trio, race and level) and the reincarnation lines read after it, until the next /who.</summary>
public sealed class WhoPin
{
    public DateTime Time { get; set; }
    public List<string> Classes { get; set; } = new();
    public string? Race { get; set; }
    public int Level { get; set; }
    public List<PinLine> Lines { get; set; } = new();
}

/// <summary>A reincarnation line of a race or of a class (its abbreviation), at a time.</summary>
public sealed record PinLine(DateTime Time, bool Race, string Name);

/// <summary>A class reincarnation line, kept for the burst it may be part of.</summary>
public sealed record BurstClass(DateTime Time, string Name);

public sealed class Roster
{
    /// <summary>A reincarnation's classes (and race) are granted together: lines this close are one burst. The tracker and Relevels share it.</summary>
    public static readonly TimeSpan Burst = TimeSpan.FromSeconds(5);

    /// <summary>By class abbreviation (WAR, CLR, ...).</summary>
    public Dictionary<string, Incarnation> Classes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>By race name.</summary>
    public Dictionary<string, Incarnation> Races { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public Incarnation Class(string abbrev) =>
        Classes.TryGetValue(abbrev, out var i) ? i : Classes[abbrev] = new Incarnation { Name = abbrev };

    public Incarnation Race(string name) =>
        Races.TryGetValue(name, out var i) ? i : Races[name] = new Incarnation { Name = name };

    /// <summary>
    /// Every class's and race's rank, the day its count was typed and whether it is sure, in a fixed order: what the service's saved answers
    /// are keyed on, so an edit that keeps the total (WAR 2 / CLR 1 to WAR 1 / CLR 2) still moves them (docs/specs/cache-keys-follow-ranks.md).
    /// </summary>
    public string RanksKey
    {
        get
        {
            var b = new System.Text.StringBuilder();
            void Add(char kind, Dictionary<string, Incarnation> d)
            {
                foreach (var (name, i) in d.OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase))
                    b.Append(kind).Append(name.ToUpperInvariant()).Append(':').Append(i.Rank).Append(i.Sure ? "" : "?").Append('@').Append(i.EnteredAsOf?.Ticks).Append(',');
            }
            Add('c', Classes);
            Add('r', Races);
            return b.ToString();
        }
    }

    /// <summary>"class:WAR" or "race:Ogre": how entered counts are keyed.</summary>
    public static string Key(bool race, string name) => (race ? "race:" : "class:") + name;

    /// <summary>
    /// The rank: what the log last stated outright when it's newer than your entry (or there's no entry), plus what the log counted after it;
    /// otherwise the count you entered plus what the log saw after you entered it. Without an entry it is also never less than what the log
    /// saw, nor than 3 plus the reincarnations counted from two /who's (the game wrote no line for those, so each was past 3/3 before).
    /// </summary>
    public static int Effective(Incarnation i, EnteredCount? entered)
    {
        int stated = i.LoggedRank > 0 && i.LoggedAt is { } at ? i.LoggedRank + i.Seen.Count(t => t > at) : i.LoggedRank;
        if (entered == null) return Math.Max(Math.Max(i.Seen.Count, stated), i.Unannounced.Count > 0 ? 3 + i.Unannounced.Count : 0);
        if (i.LoggedAt is { } line && line > entered.AsOf) return stated;
        return Math.Max(0, entered.Count) + i.Seen.Count(t => t > entered.AsOf);
    }

    /// <summary>Sets one rank (<see cref="Effective"/>), when the count behind it was typed, and whether it is <see cref="Incarnation.Sure"/>.</summary>
    public static void SetRank(Incarnation i, EnteredCount? entered, bool logCameLate = false)
    {
        i.Rank = Effective(i, entered);
        i.EnteredAsOf = entered?.AsOf;
        i.Sure = entered != null || i.Seen.Count > 0 || i.Rank >= 3 || !logCameLate;
    }

    /// <summary>The trio's count at a bar: its most-reincarnated class there (classes only, docs/pace.md).</summary>
    public int TrioRankAt(IEnumerable<string>? classes, int level, int baseCap, DateTime? since = null) =>
        (classes ?? []).Select(c => Classes.GetValueOrDefault(c) is { } i ? i.RankAt(level, baseCap, since) : 0).DefaultIfEmpty(0).Max();

    /// <summary>
    /// The trio's count below the first cap, where <see cref="Incarnation.Rank"/> is the whole truth: its most-reincarnated class (classes only, docs/pace.md);
    /// <paramref name="since"/>: as it stood then. The one count every page and the planner's "+N% XP to level" read.
    /// </summary>
    public int TrioRank(IEnumerable<string>? classes, DateTime? since = null) => TrioRankAt(classes, 1, int.MaxValue, since);

    /// <summary>
    /// The log started after the character was already leveling: a member first seen above level 1, or a reincarnation line for one the log never saw at
    /// the cap. Only then can a count below 3 be wrong (<see cref="Incarnation.Sure"/>), so a new character is never asked.
    /// </summary>
    public bool LogCameLate { get; set; }

    /// <summary>
    /// The count each answer to "Is it at 3/3?" says, as an entered count (the one writer): Yes is 3 (or the log's count when that is higher),
    /// No is the log's count as it stands. Both are sure from <paramref name="asOf"/> on, and the log's reincarnations after it add as for any entry.
    /// </summary>
    public EnteredCount Answer(Incarnation i, bool atThree, DateTime asOf) => new(atThree ? Math.Max(3, i.Rank) : i.Rank, asOf);

    /// <summary>Whether <see cref="TrioRank"/> is sure: reading each unsure class as 3 would not raise it. The "about" before the penalty is drawn from it.</summary>
    public bool TrioRankSure(IEnumerable<string>? classes, DateTime? since = null)
    {
        var list = (classes ?? []).ToList();
        return list.All(c => Classes.GetValueOrDefault(c) is not { Sure: false }) || TrioRank(list, since) >= 3;
    }

    /// <summary>Sets every rank from the log and your entered counts. Safe to repeat.</summary>
    public void Apply(IReadOnlyDictionary<string, EnteredCount>? entered)
    {
        if (entered != null)
            foreach (var key in entered.Keys)
            {
                if (key.StartsWith("race:", StringComparison.OrdinalIgnoreCase)) Race(key[5..]);
                else if (key.StartsWith("class:", StringComparison.OrdinalIgnoreCase)) Class(key[6..]);
            }
        foreach (var (name, i) in Classes) SetRank(i, entered?.GetValueOrDefault(Key(false, name)), LogCameLate);
        foreach (var (name, i) in Races) SetRank(i, entered?.GetValueOrDefault(Key(true, name)), LogCameLate);
    }
}

/// <summary>
/// Everything the tracker needs to continue where it stopped. Serialized into the checkpoint so a
/// restart never re-reads the whole log.
/// </summary>
public sealed class EngineState
{
    /// <summary>
    /// Bump whenever the engine starts tracking something new from lines it has already read
    /// (2 = reincarnation roster, 3 = when each reincarnation happened, 4 = spells cast per visit, 5 = charmed pets,
    /// 6 = D0 instances, which enter without a difficulty in their name, 7 = second and later reincarnations, "You have
    /// improved Class Reincarnation: X 2", 8 = time outside the instance mid-visit, so idle time can leave it out, 9 = XP
    /// "with a bonus", which the parser missed, and the bonus-XP events it marks). A
    /// checkpoint from an older version is rebuilt from the logs.
    /// </summary>
    public const int CurrentVersion = 32;   // 32 = a crawl's fighting seconds are the fight meter's count: a kill ends the stretch, the next of a name 6 s on is a new fight, a mob's first hit starts it, swings that missed count (history-fighting-time); 31 = a class at the cap with no place keeps what the log saw as a floor, and each bar remembers when its ding was (one-xp-model); 30 = every class keeps its own place in its level, and a trio's bar is its lowest; the cap's bar is each class's own from its own ding (per-character-xp); 29 = a reincarnation the game wrote no line for is counted from two /who's of the loadout (at the cap, then at 1), the roster keeps when each class was seen at the cap, which reincarnations were counted and whether the log came late, and a stated rank counts what the log saw after it (relevel-model); 28 = a loadout swap row stamped one swap early is read at the time the swap happened (swap-pair-misread); 27 = every stay in the open world is a visit, and leaving an instance and coming back follows one rule: the same name back within 30 minutes with no removal, camp, new instance or crawl done is the same visit (open-world-visits); 26 = every log the game moved aside is read once, oldest first (log-moved-aside); 25 = a charmed pet fighting a mob of its own name stays charmed (only a target noted since the charm began counts), and a /who of the slot on drops a held login swap its slot has no memory of (visit-after-complete); 24 = a jump in levels sets the slot's memory aside, and a swap row back to it brings it back (loadout-swap-relevel, #38-#40); 23 = three classes reincarnated in one burst name the loadout you are in (burst-names-loadout); 22 = a summoned pet is yours only until the next session, another pet, its death or a reincarnation (forget-old-pets); 21 = a visit keeps its kills' percent by level, the ding to the cap, and where each reward stood; a hand-in or reward at the cap is the bar, not levels (at-cap-levels); 20 = the reincarnation token's quest lines are kept (routes-you-can-shape); 19 = a swap seen at login counts once the game confirms it (login-swap); 18 = each reincarnation keeps the level it counts up to, for the XP penalty by level (kunark-cap); 17 = the level cap is read by the day of play, Kunark 55 from 12-08 (kunark-cap); 16 = a /who and the loadout state it fills (the slot on, each slot met), read from logs (current-loadout); 15 = a way back into a D0 instance goes through its open world, and 1-point hits are read (visit-boundaries); 14 = a kill at the cap is never an XP kill, and a kill's level is its XP line's (numbers-check-cap); 13 = XP lines at the cap are not levels (xp-at-cap); 12 = a kill is its slain line, not its XP line (kills-at-cap); 11 = a raid's boss kill is kept (judge-by-play); 10 = a crawl's levels belong to the loadout that played it (report #8)
    public int Version { get; set; } = CurrentVersion;
    public string Character { get; set; } = "";
    /// <summary>The first line in the logs: nothing before it can be known.</summary>
    public DateTime? FirstTime { get; set; }
    public DateTime? LastTime { get; set; }

    // Level and reward sizing
    public int? Level { get; set; }
    /// <summary>The one number of version 29 and before, kept so <see cref="SeedClassXp"/> can seed the trio on; the place in the level is <see cref="ClassXp"/>'s now.</summary>
    public bool LevelPositionKnown { get; set; }
    /// <summary>As <see cref="LevelPositionKnown"/>.</summary>
    public double KillPercentInLevel { get; set; }
    /// <summary>Each class's own place in its level, by abbreviation (per-character-xp). No entry: the log never saw the class.</summary>
    public Dictionary<string, ClassXp> ClassXp { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>The segment being played (null before the first line of play).</summary>
    public XpSegment? Segment { get; set; }
    public int SegmentSeq { get; set; }
    /// <summary>The trio a /who named in each segment, by segment id: what a visit with no /who of its own takes for the pages.</summary>
    public Dictionary<int, string> SegmentTrios { get; set; } = new();
    /// <summary>A class changed in a loadout (or was reincarnated unseen) and no /who has named the trio since: every swap that follows stays unknown.</summary>
    public bool ClassesUnnamed { get; set; }

    /// <summary>
    /// A checkpoint of version 29 or before has one number for the whole character: the trio on now gets it as its classes' place, never sure, and every
    /// other class waits for its next ding or /who (per-character-xp, decision 3). Used where the logs no longer hold the history to read again.
    /// </summary>
    public void SeedClassXp()
    {
        if (ClassXp.Count > 0 || Segment != null) return;
        var trio = Classes?.Select(Model.ClassNames.Abbrev).ToList();
        if (trio != null && Level is { } lv)
            foreach (var c in trio) ClassXp[c] = new ClassXp { Level = lv, Percent = LevelPositionKnown ? KillPercentInLevel : null };
        Segment = new XpSegment { Id = ++SegmentSeq, Known = trio != null ? "carried" : "unknown", Base = Tracking.ClassXp.CopyOf(ClassXp) };
    }
    /// <summary>Rewards that landed in the open level: (visit id, reward id).</summary>
    public List<RewardRef> OpenLevelRewards { get; set; } = new();
    public RewardRef? LastReward { get; set; }
    public DateTime? LastRewardTime { get; set; }

    // Character
    public List<string>? Classes { get; set; }
    public string? Race { get; set; }
    public HashSet<string> Pets { get; set; } = new(StringComparer.Ordinal);
    /// <summary>Your charmed pet, if any, as the parser left it (so a restart mid-charm keeps it).</summary>
    public EqlPathfinder.Engine.Parsing.CharmState Charm { get; set; } = new();
    public int Reincarnations { get; set; }
    public Roster Roster { get; set; } = new();

    /// <summary>
    /// When XP came "with a bonus" (a server event): Ask and the pace checks leave play from then out, since a bonus makes
    /// a place look faster than it is (<see cref="Analysis.PlayFacts.DuringBonus"/>). Kept as the log says.
    /// </summary>
    public List<BonusXpSpan> BonusXp { get; set; } = new();

    /// <summary>A bonus-XP line at <paramref name="t"/>: it extends the latest span when it comes within an hour of it.</summary>
    public void NoteBonusXp(DateTime t)
    {
        if (BonusXp.Count > 0 && BonusXp[^1] is { } last && t >= last.Start && t - last.End <= TimeSpan.FromHours(1)) { if (t > last.End) last.End = t; return; }
        BonusXp.Add(new BonusXpSpan { Start = t, End = t });
    }

    // Zones and visits
    public string? Zone { get; set; }
    /// <summary>The visit you are in: an instance (a finished crawl until you leave it) or the open-world visit once its first kill, XP or loot is read.</summary>
    public Visit? Current { get; set; }
    /// <summary>The instance you left and may come back to (one visit: only the last instance left can be returned to). Closes when the return rule rules it out.</summary>
    public Visit? Left { get; set; }
    /// <summary>When the open-world stay you are in began (its zone line, or the log's first line); null in an instance and after a login until the zone line. The visit is made at the stay's first kill.</summary>
    public DateTime? StayStart { get; set; }
    /// <summary>A silence ended the stay: the next line starts it again, in the same zone.</summary>
    public bool StayPending { get; set; }
    public DateTime? LastVisitExit { get; set; }
    public bool NewInstanceSinceEntry { get; set; }
    /// <summary>The instance just created or offered: D0 enters under the plain zone name (<see cref="InstanceWatch"/>).</summary>
    public EqlPathfinder.Engine.Parsing.InstanceWatch Instance { get; set; } = new();
    /// <summary>Closed visits whose crawl reward hasn't been sized yet.</summary>
    public Dictionary<string, Visit> AwaitingReward { get; set; } = new();

    // Kill attribution (kills-at-cap): a kill is its slain line. The game writes the XP line first, then the slain line, in the
    // same second (older clients the other way round), so each waits a second for the other. An XP line nothing pairs with is
    // a quest or task reward; a slain line nothing pairs with is a kill that gave no XP.
    public List<PendingKill> PendingXp { get; set; } = new();
    public List<PendingSlain> PendingSlains { get; set; } = new();
    public Dictionary<string, DateTime> Engaged { get; set; } = new(StringComparer.Ordinal);

    // Mote bank: everything looted and offered at Construct Potential since tracking began
    public LootTally Looted { get; set; } = new();
    public LootTally Offered { get; set; } = new();
    public int VoidTouchedReceived { get; set; }

    /// <summary>The reincarnation token's quest lines, one entry for each log second that holds any (about 6 a token), kept wherever the player is: the lines name no place, so <see cref="ReincToken"/> pairs them with crawls when shown.</summary>
    public List<TokenSecond> TokenLines { get; set; } = new();

    public void NoteTokenLine(EqlPathfinder.Engine.Parsing.TokenLine e)
    {
        if (TokenLines.Count == 0 || TokenLines[^1].Time != e.Time) TokenLines.Add(new TokenSecond { Time = e.Time });
        var s = TokenLines[^1];
        if (e.Kind == EqlPathfinder.Engine.Parsing.TokenLineKind.Assigned) s.Assigned = true;
        else if (e.Kind == EqlPathfinder.Engine.Parsing.TokenLineKind.Updated) s.Updated++;
        else s.Given = true;
    }

    public string? Trio => Classes is { Count: > 0 } ? string.Join("/", Classes) : null;

    /// <summary>
    /// The loadout slot on and how its trio is known (current-loadout); null while no slot file has named one. Kept in step
    /// with <see cref="Classes"/>, <see cref="Race"/> and <see cref="Level"/>, which are the slot's while it is on.
    /// </summary>
    public LoadoutOn? Loadout { get; set; }
    /// <summary>What each slot's last /who named (and its level since), by slot number. Worked out from the swaps, so a re-read rebuilds it.</summary>
    public Dictionary<int, SlotMemory> Slots { get; set; } = new();
    /// <summary>Each swap and class change, for the fight meter's timeline: from when, which slot, and the trio then (null: not known).</summary>
    public List<LoadoutStint> Stints { get; set; } = new();
    /// <summary>The class reincarnation lines of the last <see cref="Roster.Burst"/>, in line order: three different ones name the slot on (burst-names-loadout).</summary>
    public List<BurstClass> BurstClasses { get; set; } = new();
    /// <summary>
    /// The last /who, and the reincarnation lines read since it: what a reincarnation with no line (or a race's line alone) is counted from at the next /who
    /// (<see cref="Tracker"/>, relevel-model decision 6). Dropped by any swap row: rows only ever refuse a count.
    /// </summary>
    public WhoPin? Pin { get; set; }
    /// <summary>The last /who seen, or the last burst that named the slot, so a swap read late (an app start reads the log before the files) can take it.</summary>
    public SlotMemory? LastWho { get; set; }
    public DateTime? LastWhoTime { get; set; }
    /// <summary>Highest <c>loadout_events</c> row ID already ingested by the engine (idempotent cursor).</summary>
    public long LoadoutRow { get; set; }
    /// <summary>The last login line ("Welcome to EverQuest Legends!"); a swap the files show around it is a guess (login-swap).</summary>
    public DateTime? LoginAt { get; set; }
    /// <summary>The swap seen at the last login, held until a /who, a zone or a later swap confirms it; a ding its slot's level rules out drops it.</summary>
    public Parsing.LoadoutSwapped? PendingSwap { get; set; }
    /// <summary>A swap has been taken since the last login: only the first can be the login's.</summary>
    public bool SwappedSinceLogin { get; set; }
}

/// <summary>What one loadout slot is known to be: the classes and race its last /who named, and its level since.</summary>
public sealed class SlotMemory
{
    public List<string>? Classes { get; set; }
    public string? Race { get; set; }
    public int? Level { get; set; }
    /// <summary>A /who has named this slot.</summary>
    public bool Known { get; set; }
    /// <summary>A class changed in it since that /who.</summary>
    public bool ClassesChanged { get; set; }
    /// <summary>When the /who that last named it was typed: one after a swap away from it was meant for the slot swapped to.</summary>
    public DateTime? WhoAt { get; set; }
    /// <summary>The memory a jump in levels set aside (loadout-swap-relevel): a swap row back to this slot brings it back. Null when nothing is doubted.</summary>
    public SlotMemory? Aside { get; set; }
    /// <summary>When the memory was set aside (the ding's time): a row timed at or before it says what was already known.</summary>
    public DateTime? AsideAt { get; set; }
    /// <summary>The memory was brought back and no ding has fitted it yet: a jump now means it was stale, and none is kept.</summary>
    public bool Unproven { get; set; }

    public void SetAside(DateTime t)
    {
        Aside = new SlotMemory { Classes = Classes?.ToList(), Race = Race, Level = Level, Known = Known, ClassesChanged = ClassesChanged, WhoAt = WhoAt };
        AsideAt = t;
    }

    /// <summary>A /who or a full burst named the slot: it is stronger than a level, so the doubt ends.</summary>
    public void DropAside() => (Aside, AsideAt, Unproven) = (null, null, false);
}

/// <summary>A stretch on one loadout: from a swap or class change, until the next. A null trio is "not known".</summary>
public sealed record LoadoutStint(DateTime From, int Slot, string? Trio);

/// <summary>
/// The loadout slot on (1 to 9, as the game's loadout window numbers them) and <paramref name="State"/>: "known" (a /who
/// named it, now or before a swap back to it), "new" (no /who has named it) or "classes" (a class changed in it since).
/// </summary>
public sealed record LoadoutOn(int Slot, string State)
{
    /// <summary>The one rule for "a loadout not met, or whose classes changed": nothing is judged by another loadout's usual.</summary>
    public static bool IsNotKnown(LoadoutOn? l) => l is { State: "new" or "classes" };
}

public sealed record RewardRef(string VisitId, string RewardId);

/// <summary>A slain line that counts as a kill and waits a second for its XP line.</summary>
public sealed class PendingSlain
{
    public DateTime Time { get; set; }
    public string Mob { get; set; } = "";
    public double? Seconds { get; set; }
    /// <summary>The fight began before the open-world visit did: the shared kill row keeps its seconds as it always had, the visit's median does not count them.</summary>
    public bool BeganBeforeVisit { get; set; }
    /// <summary>Another player's kill outside an instance: yours only with party XP in its second.</summary>
    public bool NeedsParty { get; set; }
    public string? VisitId { get; set; }
    /// <summary>The kill is counted in its open-world visit when it pairs (another player's kill with party XP), not when its slain line is read.</summary>
    public bool CountLater { get; set; }
    public string? Zone { get; set; }
    public int? Difficulty { get; set; }
    public int? Level { get; set; }
}

/// <summary>An XP line waiting a second for a slain line.</summary>
public sealed class PendingKill
{
    public DateTime Time { get; set; }
    public double Percent { get; set; }
    /// <summary>The line had no (x%): the XP isn't sized.</summary>
    public bool Unknown { get; set; }
    public bool Party { get; set; }
    public string? VisitId { get; set; }
    public string? Zone { get; set; }
    public int? Difficulty { get; set; }
    public int? Level { get; set; }
}

/// <summary>A stretch of time the log gave XP "with a bonus": from the first such line to the last, gaps under an hour joined.</summary>
public sealed class BonusXpSpan
{
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
}
