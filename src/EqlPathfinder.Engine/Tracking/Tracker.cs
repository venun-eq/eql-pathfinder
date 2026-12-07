using EqlPathfinder.Engine.Combat;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Parsing;

namespace EqlPathfinder.Engine.Tracking;

/// <summary>Receives what the tracker finds. All methods are optional.</summary>
public interface ITrackerSink
{
    void OnVisitClosed(Visit visit) { }
    /// <summary>A closed visit changed later: its crawl reward got sized at a ding.</summary>
    void OnVisitUpdated(Visit visit) { }
    void OnKill(KillRecord kill) { }
    void OnLoot(LootRecord loot) { }
    void OnLevel(LevelRecord level) { }
    void OnHighTier(HighTierDrop drop) { }
}

/// <summary>
/// The state machine: visits (instance runs), levels and crawl-reward sizing, kills, loot, damage.
/// Deterministic: the same lines always give the same records, and its state round-trips through JSON.
/// </summary>
public sealed partial class Tracker
{
    private readonly ITrackerSink _sink;
    private int _rewardSeq;

    public Tracker(EngineState state, TrackerOptions options, ITrackerSink sink)
    {
        State = state;
        Options = options;
        _sink = sink;
    }

    public EngineState State { get; }
    public TrackerOptions Options { get; }

    /// <summary>The visit you are inside right now (including a finished crawl you haven't left yet).</summary>
    public Visit? Inside =>
        State.Current is { OpenWorld: false } c && c.Zone == State.Zone && (c.SegmentStart != null || c.Completed) ? c : null;

    /// <summary>Where play is counted right now: the instance you are inside, or the open-world visit you are in (null before its first kill, XP or loot).</summary>
    private Visit? Present => Inside ?? (State.Current is { OpenWorld: true } o ? o : null);

    /// <summary>The instance visit a late line belongs to: the one you are in, or the one you left and may return to.</summary>
    /// <summary>
    /// Every visit a loadout change, a /who or a ding can change: the one you are in, and the instance you left only for the 10
    /// minutes it was the current visit before open-world visits (a death, an errand). It stays returnable for 30 (the return
    /// rule), but another loadout's play 27 minutes on is not its own.
    /// </summary>
    private List<Visit> Open => OpenAtDing(State.LastTime ?? DateTime.MinValue);

    private List<Visit> OpenAtDing(DateTime t) =>
        new[] { State.Current, State.Left }.OfType<Visit>()
            .Where(v => !ReferenceEquals(v, State.Left) || v.PausedAt is not { } pa || (t - pa).TotalMinutes <= 10).ToList();

    private Visit? Instanced => State.Current is { OpenWorld: false } c ? c : State.Left;

    /// <summary>The open-world visit for play at <paramref name="t"/>, made at the first kill, XP or loot of a stay (from the stay's zone line); null in an instance.</summary>
    private Visit? OpenVisit(DateTime t)
    {
        if (State.Current is { OpenWorld: true } open) return open;
        if (State.Current != null || State.StayStart is not { } start) return null;
        var zone = State.Zone ?? "";
        var v = NewVisit("o-" + start.ToString("yyyyMMddHHmmss"), zone, zone, null, null, start);
        v.OpenWorld = true;
        v.LastActivity = t;
        State.StayStart = null;
        State.Current = v;
        return v;
    }

    /// <summary>Call for every timestamped line, before <see cref="Apply"/>.</summary>
    public void OnLine(DateTime t)
    {
        FlushPending(t);
        if (State.LastTime is { } last && (t - last).TotalMinutes > Options.SilentLogMinutes)
            EndForSilence(last);
        if (State.FirstTime == null) State.StayStart = t;   // the log's first line: the zone you are in is not known (an "Unknown zone" visit)
        else if (State.StayPending) { State.StayStart = t; State.StayPending = false; }
        State.FirstTime ??= t;
        State.LastTime = t;
        CheckTimeouts(t);
    }

    /// <summary>End of input (backfill finished): emit anything still waiting.</summary>
    public void Flush() => FlushPending(null);

    /// <summary>Live mode: call about once a second with the wall clock.</summary>
    public void Tick(DateTime wallNow)
    {
        if (State.LastTime is not { } last) return;
        if ((wallNow - last).TotalMinutes > Options.SilentLogMinutes) { EndForSilence(last); return; }
        CheckTimeouts(wallNow < last.AddMinutes(5) ? wallNow : last.AddMinutes(5));
    }

    public void Apply(LogEvent e)
    {
        switch (e)
        {
            case ExperienceGained x: OnExperience(x); break;
            case DamageDealt d: OnDamage(d); break;
            case DamageTaken d:
                if (d.From.Length > 0 && d.From != "yourself") CountFighting(k => k.Touch(d.From, d.Time, false));
                if (Inside is { } inside) inside.Damage.Taken += d.Amount;
                break;
            case MobSlain s: CountFighting(k => k.Died(s.Mob, s.Time)); OnSlain(s); break;
            case SpellCast c: if (Inside is { } casting) casting.Casts[c.Spell] = casting.Casts.GetValueOrDefault(c.Spell) + 1; break;
            case MoteLooted l: OnLoot(l); break;
            case ZoneEntered z: OnZone(z); break;
            case RewardExperience r: OnReward(r); break;
            case LevelGained l: OnLevel(l); break;
            case CrawlCompleted c: OnCompleted(c); break;
            case InstanceRefunded: if (Instanced is { } cur) cur.Refunded = true; break;
            case RemovedFromInstance rm: OnRemoved(rm); break;
            case InstanceCreated ic: State.NewInstanceSinceEntry = true; State.Instance.Created(ic.Time, ic.Zone); break;
            case InstanceInvite ii: State.NewInstanceSinceEntry = true; State.Instance.Invited(ii.Time, ii.Zone); break;
            case PetIdentified p: if (!p.Charmed) State.Pets.Add(p.Pet); break;   // a charmed mob is a pet only while the parser says so
            case WhoSelf w: OnWho(w); break;
            case Reincarnated r: OnReincarnated(r); break;
            case LoadoutSwapped sw: OnSwap(sw); break;
            case LoadoutClassesChanged cc: OnClassesChanged(cc); break;
            case YouDied d: OnDied(d); break;
            case MoteOffered o:
                State.Offered.Add(o.Kind, o.Tier, o.Count, false);
                _sink.OnLoot(new LootRecord(o.Time, null, State.Zone, o.Kind, o.Tier, o.Count, "Constructed Potential", false, true));
                break;
            case VoidTouchedReceived: State.VoidTouchedReceived++; break;
            case TokenLine tl: State.NoteTokenLine(tl); break;
        }
    }

    // ------------------------------------------------------------------ zones and visits

    /// <summary>
    /// A zone entered without a difficulty in its name is still an instance when it's the one just created or offered
    /// (<see cref="InstanceWatch"/>), or a return to an unfinished D0 crawl of the same name, from the open world of that name, within
    /// <see cref="TrackerOptions.ResumeMinutes"/> (after a death, say). Otherwise it's the open world, as before.
    /// </summary>
    private ZoneEntered AsInstance(ZoneEntered z)
    {
        var resolved = State.Instance.Resolve(z);
        if (resolved.Difficulty != null) return resolved;
        if (State.Left is { Difficulty: 0, Completed: false, Removed: false } c && c.PausedAt is { } pa && string.Equals(z.Zone, c.Zone, StringComparison.Ordinal)
            && string.Equals(State.Zone, c.Zone, StringComparison.Ordinal) && (z.Time - pa).TotalMinutes < Options.ResumeMinutes && !State.NewInstanceSinceEntry)
            return InstanceWatch.AsD0(z, c.BaseZone, c.DifficultyLabel);
        return resolved;
    }

    /// <summary>
    /// A zone line ends the visit you are in and starts what the zone is: an instance (a new visit, or the one you left when the
    /// return rule holds) or an open-world stay (a visit from its first kill, XP or loot). Back into the same instance, the same name
    /// with its difficulty, within <see cref="TrackerOptions.ResumeMinutes"/> is one visit with its time outside as a pause, unless
    /// you were removed from it (a Quit), camped, finished it or made a new instance since.
    /// </summary>
    private void OnZone(ZoneEntered z)
    {
        z = AsInstance(z);
        var t = z.Time;
        if (!z.IsInstance && SwapZones.Is(z.Zone)) EnterSwapZone(t);
        CountFighting(k => k.EndAll(t));   // you zoned: every open fight ends, while the visit is still the one you are inside
        State.Zone = z.Zone;
        if (State.Current is { } c) Leave(c, t);
        if (!z.IsInstance) { State.StayStart = t; return; }
        State.StayStart = null;
        if (State.Left is { } left)
        {
            bool hasActivity = left.Kills > 0 || left.Loot.MoteCount + left.Loot.FragmentCount > 0;
            if (z.Zone == left.Zone && !left.Completed && !left.Removed && !State.NewInstanceSinceEntry && hasActivity
                && left.PausedAt is { } pa && (t - pa).TotalMinutes < Options.ResumeMinutes)
            {
                left.Pauses.Add(new PauseSpan(pa, t));
                left.SegmentStart = t;
                left.PausedAt = null;
                left.ExitedAt = null;
                left.ReturnMark = left.Kills + left.Loot.MoteCount + left.Loot.FragmentCount;
                left.LevelEnd = null;   // a ding outside it froze its end; another loadout would have ended the return (EndTheReturn)
                State.Current = left;
                State.Left = null;
                return;
            }
            Close(left);
        }
        StartVisit(z);
    }

    /// <summary>
    /// A level that isn't the next one, or a loadout swap, is another loadout: it ends the right to return, as a removal does. The
    /// log can't say so before it happens, so a return nothing has happened in since (no kill, no loot) is undone: the stay out is
    /// the visit as it ended, and the stay since is a visit of its own (Aug 10: a crawl left at 42 and come back to at 50).
    /// </summary>
    private void EndTheReturn()
    {
        if (State.Left is { } out_) out_.Removed = true;   // read while out: the crawl can't be returned to, the stay since is a visit of its own
        if (State.Current is not { OpenWorld: false, ReturnMark: { } mark, Completed: false } c || c.Pauses.Count == 0) return;
        if (c.Kills + c.Loot.MoteCount + c.Loot.FragmentCount != mark) return;
        var back = c.Pauses[^1];
        c.Pauses.RemoveAt(c.Pauses.Count - 1);
        c.SegmentStart = null;
        c.PausedAt = back.From;
        c.ExitedAt = back.From;
        c.ReturnMark = null;
        Close(c);
        var b = NewVisit("v-" + back.To.ToString("yyyyMMddHHmmss"), c.Zone, c.BaseZone, c.Difficulty, c.DifficultyLabel, back.To);
        double gap = (back.To - back.From).TotalMinutes;
        if (gap >= 0 && gap <= Options.ResetCapMinutes) b.ResetMinutes = gap;
        State.Current = b;
    }

    /// <summary>You zoned out of <paramref name="c"/>: an open-world visit ends there; an instance is left (and may be returned to) unless it is over.</summary>
    private void Leave(Visit c, DateTime t)
    {
        State.Current = null;
        if (c.OpenWorld)
        {
            if (c.SegmentStart is { } os) c.ActiveSeconds += Math.Max(0, (t - os).TotalSeconds);
            c.SegmentStart = null;
            c.ExitedAt = t;
            Close(c);
            return;
        }
        if (c.SegmentStart is { } ss)
        {
            if (!c.Completed) c.ActiveSeconds += Math.Max(0, (t - ss).TotalSeconds);
            c.SegmentStart = null;
            c.PausedAt = t;
            c.ExitedAt = t;
        }
        else if (c.Completed && c.ExitedAt == null) c.ExitedAt = t;
        bool hasActivity = c.Kills > 0 || c.Loot.MoteCount + c.Loot.FragmentCount > 0;
        if (c.Completed || !hasActivity) Close(c);
        else State.Left = c;   // an unfinished visit, out of its instance (death, errand): paused, and it may be returned to unless removed (a /who or ding within 10 minutes is still its own)
    }

    /// <summary>"Standin has been removed from X.": you Quit the instance, so it ends there and you can't return to it. Written in or out of it.</summary>
    private void OnRemoved(RemovedFromInstance e)
    {
        if (Instanced is { } c && string.Equals(c.BaseZone, e.Zone, StringComparison.Ordinal))
        {
            c.Removed = true;   // no return to it; it stays Left for the next 10 minutes' readers, as before open-world visits
        }
    }

    private Visit NewVisit(string id, string zone, string baseZone, int? difficulty, string? label, DateTime start)
    {
        var v = new Visit
        {
            Id = id,
            Zone = zone,
            BaseZone = baseZone,
            Difficulty = difficulty,
            DifficultyLabel = label,
            Start = start,
            SegmentStart = start,
            LastActivity = start,
            Damage = new DamageTally { FightRule = DamageTally.MeterRule, Clock = new() },   // a visit begun now counts fighting the meter's way from its first line
            Trio = State.Trio,
            Race = State.Race,
            LevelStart = State.Level,
            Slot = State.Loadout?.Slot,
            Segment = Seg().Id,
            // A slot's trio is its own source, never "a /who during the crawl"; a slot no /who has named has no trio at all.
            TrioFrom = State.Loadout switch { null => null, { State: "known" } when State.Trio != null => "slot", { State: "known" } => null, _ => "unmet" },
        };
        return v;
    }

    private void StartVisit(ZoneEntered z)
    {
        var v = NewVisit("v-" + z.Time.ToString("yyyyMMddHHmmss"), z.Zone, z.BaseZone, z.Difficulty, z.DifficultyLabel, z.Time);
        if (State.LastVisitExit is { } le)
        {
            double gap = (z.Time - le).TotalMinutes;
            if (gap >= 0 && gap <= Options.ResetCapMinutes) v.ResetMinutes = gap;
        }
        State.Current = v;
        State.NewInstanceSinceEntry = false;
    }

    private static bool WorthKeeping(Visit v) =>
        v.OpenWorld ? v.Kills > 0 || v.Loot.MoteCount + v.Loot.FragmentCount > 0 :   // a stay with no kill and no loot is no row
        v.Kills > 0 || v.Loot.MoteCount + v.Loot.FragmentCount > 0 || v.Completed || v.ActiveSeconds >= 120;

    private void Close(Visit c)
    {
        c.Closed = true;
        c.Damage.Clock = null;   // a closed visit stores the seconds alone
        c.SegmentStart = null;
        c.ExitedAt ??= c.PausedAt ?? c.CompletedAt ?? State.LastTime;
        c.LevelEnd ??= State.Level;   // a frozen visit (FreezeLevels) keeps the level its own loadout reached
        if (ReferenceEquals(State.Current, c)) State.Current = null;
        if (ReferenceEquals(State.Left, c)) State.Left = null;
        if (!WorthKeeping(c)) return;
        if (!c.OpenWorld) State.LastVisitExit = c.ExitedAt;
        if (c.RewardSizing) State.AwaitingReward[c.Id] = c;
        _sink.OnVisitClosed(c);
    }

    private void OnCompleted(CrawlCompleted e)
    {
        var c = State.Current;
        if (c == null || c.OpenWorld || c.Completed || State.Zone != c.Zone) return;
        if (c.SegmentStart is { } ss) c.ActiveSeconds += Math.Max(0, (e.Time - ss).TotalSeconds);
        c.SegmentStart = null;
        c.Completed = true;
        c.CompletedAt = e.Time;
        c.LastActivity = e.Time;
    }

    private void EndForSilence(DateTime last)
    {
        bool stay = State.StayStart != null || State.Current is { OpenWorld: true };
        if (State.Current is { } c)
        {
            if (c.SegmentStart is { } ss && !c.Completed)
                c.ActiveSeconds += Math.Max(0, (last - ss).TotalSeconds);
            c.SegmentStart = null;
            c.PausedAt ??= last;
            c.ExitedAt ??= last;
            Close(c);
        }
        if (State.Left is { } left) Close(left);
        State.StayStart = null;
        if (stay) State.StayPending = true;   // the next line starts the stay again, in the same zone
    }

    private void CheckTimeouts(DateTime now)
    {
        if (State.Left is { } l && l.PausedAt is { } pa && (now - pa).TotalMinutes > Options.ResumeMinutes) Close(l);
    }

    // ------------------------------------------------------------------ XP, levels, rewards

    /// <summary>
    /// An XP line fills the bar, but it is not a kill (kills-at-cap): a kill is its slain line. It pairs with the slain line in its
    /// second, whichever is written first; one with none is a quest or task reward, its percent kept in the visit as a reward.
    /// </summary>
    private void OnExperience(ExperienceGained x)
    {
        var t = x.Time;
        if (x.Bonus) State.NoteBonusXp(t);
        NoteXp(x);
        State.LastReward = null;
        State.LastRewardTime = null;

        var c = Inside ?? OpenVisit(t);
        if (x.Unknown && State.Level is { } xl && AtCap(xl, t)) c?.CapFullAt ??= t;   // the game's sign that the bar is full
        var xp = new PendingKill
        {
            Time = t,
            Percent = x.Percent,
            Unknown = x.Unknown,
            Party = x.Party,
            VisitId = c?.Id,
            Zone = State.Zone,
            Difficulty = c?.Difficulty,
            Level = State.Level,
        };
        int i = State.PendingSlains.FindIndex(s => Math.Abs((t - s.Time).TotalSeconds) <= 1 && (!s.NeedsParty || x.Party));
        if (i < 0) { State.PendingXp.Add(xp); return; }
        var slain = State.PendingSlains[i];
        State.PendingSlains.RemoveAt(i);
        EmitKill(slain, xp);
    }

    /// <summary>The kill is counted in its visit when its slain line is read; its XP, when the XP line pairs with it.</summary>
    private void EmitKill(PendingSlain s, PendingKill? xp)
    {
        // A kill's level is the level its XP line was read at (the XP line comes before the ding, so the kill whose XP filled the
        // bar counts as below the cap even when its slain line is read after the ding); with no XP line, its slain line's.
        var level = xp?.Level ?? s.Level;
        string? visitId = s.VisitId;
        if (s.CountLater && xp != null && OpenVisit(s.Time) is { } counted)   // another player's kill outside an instance, yours with party XP: counted now
        {
            counted.Kills++;
            counted.KillTimes.Add(s.Time);
            counted.LastActivity = s.Time;
            visitId = counted.Id;
        }
        if (visitId != null && FindVisit(visitId) is { } v)
        {
            if (s.Seconds is { } k && !s.BeganBeforeVisit) v.KillSeconds.Add(k);
            if (xp is { Unknown: true }) v.UnknownXpKills++;
            else
            {
                if (xp != null) v.PercentKills++;
                if (xp != null && level is { } kl) v.KillPercentByLevel[kl] = v.KillPercentByLevel.GetValueOrDefault(kl) + xp.Percent;
                // At the cap the bar fills but no level follows: a kill there is never an XP kill, and its percent is kept as the log
                // says it, not as levels (xp-at-cap).
                if (level >= Options.CapOn(s.Time, level)) { v.CapKills++; v.CapPercent += xp?.Percent ?? 0; }
                else if (xp != null) v.KillPercent += xp.Percent;
            }
        }
        _sink.OnKill(new KillRecord(s.Time, visitId, s.Zone, s.Difficulty, level, s.Mob, xp?.Percent ?? 0, xp?.Party ?? false, s.Seconds, xp?.Unknown ?? false));
    }

    /// <summary>
    /// Settles what has waited more than a second (all of it with <c>null</c>): a slain line with no XP line is a kill that gave
    /// none (another player's outside an instance, with no party XP, is someone else's); an XP line with no slain line is a reward.
    /// </summary>
    private void FlushPending(DateTime? now)
    {
        bool Old(DateTime t) => now is not { } n || (n - t).TotalSeconds > 1;
        foreach (var s in State.PendingSlains.Where(s => Old(s.Time)).ToList())
        {
            State.PendingSlains.Remove(s);
            if (!s.NeedsParty) EmitKill(s, null);
        }
        foreach (var xp in State.PendingXp.Where(x => Old(x.Time)).ToList())
        {
            State.PendingXp.Remove(xp);
            if (xp.Percent <= 0 || xp.VisitId == null || FindVisit(xp.VisitId) is not { OpenWorld: false } v) continue;   // a reward is a crawl's: an open-world visit has none
            // A hand-in at the cap fills the bar and gains no level: it is the bar's percent, not a reward row (at-cap-levels).
            if (xp.Level is { } xl && xl >= Options.CapOn(xp.Time, xl)) { v.CapPercent += xp.Percent; continue; }
            v.Rewards.Add(new VisitReward { Id = $"x-{xp.Time:yyyyMMddHHmmss}-{++_rewardSeq}", Time = xp.Time, Share = xp.Percent, Sizing = false, Level = xp.Level });
        }
    }

    private void OnReward(RewardExperience e)
    {
        var c = Inside ?? State.Left;
        var r = new VisitReward
        {
            Id = $"r-{e.Time:yyyyMMddHHmmss}-{++_rewardSeq}",
            Time = e.Time,
            Level = State.Level,
            BarStart = KillsPlaceNow(),
            KillPercentByLevel = c == null ? new() : new(c.KillPercentByLevel),
        };
        // Read at the cap of its day no ding can size it: closed at once, its part in the cap's bar worked out when shown.
        if (State.Level is { } lv && lv >= Options.CapOn(e.Time, lv))
        {
            r.Sizing = false;
            c?.Rewards.Add(r);
            State.LastReward = null;
            State.LastRewardTime = null;
            if (r.KillPercentByLevel.Count > 0)
                NoteChest(XpBars.Reward(r.KillPercentByLevel, lv, lv, null, 0, false, false, false, false, XpBars.PenalisedBar(State.Roster, State.Trio, e.Time, Options)).CapPercent, true);
            return;
        }
        var rf = new RewardRef(c?.Id ?? "", r.Id);
        c?.Rewards.Add(r);
        State.OpenLevelRewards.Add(rf);
        State.LastReward = rf;
        State.LastRewardTime = e.Time;
        if (State.Level is { } here && r.KillPercentByLevel.Count > 0 && XpBars.Fifth(r.KillPercentByLevel, here) is > 0 and var fifth) NoteChest(fifth, false);
    }

    private void OnLevel(LevelGained l)
    {
        // A ding the held slot's known level rules out: that slot isn't the one played, the swap was the last run's file.
        if (State.PendingSwap is { } held && Slot(held.Slot).Level is { } heldLevel && (l.Level <= heldLevel || l.Level > heldLevel + 1)) State.PendingSwap = null;
        // A ding the slot on can't make but the held slot can: the held slot is the one played, so it counts and the slot left keeps its memory.
        else if (State.PendingSwap != null && State.Level is { } on && l.Level != on + 1 && l.Level != on) ConfirmSwap();
        var t = l.Time;
        // The instance you left more than 10 minutes ago keeps the level it was left at: this ding is play outside it.
        if (State.Left is { } gone && !OpenAtDing(t).Contains(gone)) FreezeLevels(gone);
        var open = State.OpenLevelRewards;
        var lowestAtDing = LowestOrSegment()?.Copy();   // before the ding moves it
        if (open.Count > 0)
        {
            double? at = KillsPlaceNow();   // the lowest of the trio, as the game's bar is, without the chests' estimates: they are what the ding measures
            foreach (var rf in open)
            {
                var r = FindReward(rf);
                if (r == null) continue;
                if (at is { } here)
                {
                    r.Share += Math.Max(0, 100 - here) / open.Count;
                    if (open.Count > 1) r.Estimated = true;
                }
                else r.Unknown = true;
            }
        }

        // A reward that itself caused this ding spills into the new level and keeps sizing there.
        // At the cap's ding nothing sizes the rest: the reward keeps the part to the ding and closes there (at-cap-levels).
        bool dingsCap = l.Level >= Options.CapOn(t, l.Level);
        bool spill = !dingsCap && State.LastReward != null && State.LastRewardTime is { } rt && (t - rt).TotalSeconds <= 1.5;
        var keep = new List<RewardRef>();
        double spilled = 0;   // what the chest that made this ding leaves past the level's end: kills and every chest since the last ding, past 100, in the new level's bar (or the cap's)
        if (lowestAtDing is { Percent: { } kp } low && State.LastRewardTime is { } rt2 && (t - rt2).TotalSeconds <= 1.5 && State.Level is { } prevLevel)
        {
            var b = dingsCap ? XpBars.PenalisedBar(State.Roster, State.Trio, t, Options) ?? XpBars.Bar : XpBars.Bar;
            spilled = Math.Max(0, kp + low.Chest - 100) * b(prevLevel) / b(l.Level);
        }
        foreach (var rf in open)
        {
            if (spill && rf == State.LastReward) { keep.Add(rf); continue; }
            FinishReward(rf);
        }
        State.OpenLevelRewards = keep;
        if (State.Level is { } prev && l.Level != prev + 1 && l.Level != prev)
        {
            EndTheReturn();
            // A slot's memory (its last /who) that this level contradicts is stale (reincarnated, or set up again unseen): its
            // trio isn't this play's, so the levels wait for the next /who to name them (login-swap).
            if (State.Loadout is { State: "known" } known)
            {
                foreach (var mem in Open) if (mem is { TrioConfirmed: false, TrioFrom: "slot" }) mem.TrioFrom = null;   // not "unmet": the next /who may still name it back (TrioInference)
                var m = Slot(known.Slot);
                // A level can't tell a swap the files missed from a memory gone stale, so the memory is set aside, not lost: a swap
                // row back to this slot brings it back. One brought back and not yet proven by a ding was stale (loadout-swap-relevel).
                if (m.Unproven) (m.Aside, m.AsideAt) = (null, null);
                else m.SetAside(l.Time);
                m.Unproven = false;
                (m.Classes, m.Race, m.Level, m.Known, m.ClassesChanged, m.WhoAt) = (null, null, null, false, false, null);
                State.Loadout = new LoadoutOn(known.Slot, "new");
            }
            ForgetLoadout();
            StartSegment(t, "unknown");   // a level that jumps is another loadout: no trio until a /who
            // The level the crawl started at belonged to the old loadout; one already confirmed is over for levels.
            foreach (var swapped in OpenAtDing(t))
            {
                if (swapped.TrioKnown) FreezeLevels(swapped);
                else swapped.LevelStart = l.Level - 1;
            }
        }
        else if (State.Loadout is { } fit && Slot(fit.Slot) is { Unproven: true } proven) proven.Unproven = false;   // a ding that fits the memory brought back
        State.Level = l.Level;
        SyncSlotLevel();
        TouchRoster(l.Level, t);
        NoteDing(l.Level, t, spilled);
        foreach (var cur in OpenAtDing(t)) if (cur.LevelEnd == null) cur.LevelStart ??= l.Level - 1;
        if (Present is { } c) c.LastActivity = t;
        if (dingsCap && Present is { } capVisit) capVisit.CapDingAt ??= t;
        _sink.OnLevel(new LevelRecord(t, "ding", l.Level, State.Trio));
    }

    /// <summary>
    /// The place inside the level (<see cref="LevelPlace"/>); null while the log cannot place the player in it. It is the trio's lowest class's place (<see cref="TrioPlace"/>), which holds
    /// the kills and each Reward Chest at the line that completed its crawl (<see cref="NoteChest"/>), the one owner of a chest's XP: a ding replaces the estimate with the real size.
    /// The mark and the chest's percent are the part of it no ding has sized; at the cap itself the cap bar is the card's, so it carries no mark until the cap rises.
    /// </summary>
    public LevelPlace? PlaceInLevel(int? cap = null)
    {
        if (TrioSpotNow() is not { } spot || ActiveTrio() is not { } trio) return null;
        int lv = spot.Level;
        var setter = trio.Select(c => State.ClassXp[c]).First(e => e.Level == lv && e.Shown(AtCap(lv)) == spot.Percent);   // the class whose place it is
        double chest = spot.Percent!.Value - setter.Percent!.Value;   // what its chests add, as held
        int capNow = cap ?? (State.LastTime is { } now ? Options.CapOn(now) : lv);
        double kept = Math.Min(spot.Percent.Value, 99.99);
        return new LevelPlace(lv + kept / 100, chest > 0 && lv < capNow, lv < capNow ? (int)Math.Round(chest) : 0) { Sure = spot.Sure, Full = AtCap(lv) && spot.Percent >= 100, Floor = spot.Floor, ChestHeld = spot.ChestHeld, Setter = spot.Setter, From = spot.From };
    }

    private VisitReward? FindReward(RewardRef rf)
    {
        var v = FindVisit(rf.VisitId);
        return v?.Rewards.Find(x => x.Id == rf.RewardId);
    }

    private Visit? FindVisit(string id)
    {
        if (id.Length == 0) return null;
        if (State.Current is { } c && c.Id == id) return c;
        if (State.Left is { } l && l.Id == id) return l;
        return State.AwaitingReward.GetValueOrDefault(id);
    }

    private void FinishReward(RewardRef rf)
    {
        var v = FindVisit(rf.VisitId);
        var r = v?.Rewards.Find(x => x.Id == rf.RewardId);
        if (v == null || r == null) return;
        r.Sizing = false;
        if (v.Closed)
        {
            if (!v.RewardSizing) State.AwaitingReward.Remove(v.Id);
            _sink.OnVisitUpdated(v);
        }
    }

    /// <summary>The level's starting point is no longer known: open rewards can't be sized.</summary>
    private void ForgetLevelPosition()
    {
        foreach (var rf in State.OpenLevelRewards)
        {
            if (FindReward(rf) is { } r) r.Unknown = true;
            FinishReward(rf);
        }
        State.OpenLevelRewards = new();
        State.LastReward = null;
    }

    /// <summary>
    /// Freezes an open crawl's level range on loadout swap or reincarnation so another loadout's level does not
    /// overwrite it, while keeping the visit open so visit IDs and sequence numbers remain stable.
    /// </summary>
    private void FreezeLevels(Visit c)
    {
        if (c.Closed || c.LevelEnd != null || State.Level is not { } lv) return;
        c.LevelEnd = lv;
    }

    private void OnWho(WhoSelf w)
    {
        // A /who of the slot on proves nothing of the held one: only a trio its memory names, or another trio when it has none, confirms it.
        if (State.PendingSwap is { } held)
        {
            var mem = Slot(held.Slot).Classes;
            bool ofSlotOn = State.Classes is { Count: > 0 } on && ClassNames.TrioKey(on) == ClassNames.TrioKey(w.Classes);
            if (mem is { Count: > 0 } && ClassNames.TrioKey(mem) == ClassNames.TrioKey(w.Classes)) ConfirmSwap();
            else if (ofSlotOn) State.PendingSwap = null;   // the held slot has no memory, or another trio: the play was the slot on's
            else if (mem is not { Count: > 0 }) ConfirmSwap();
        }
        ApplyWho(w);
    }

    private void ApplyWho(WhoSelf w)
    {
        CountDropsToOne(w);
        // Left over 10 minutes ago: the level it was left at, not another loadout's /who. The same loadout's /who leaves a return open.
        if (State.Left is { } gone && !OpenAtDing(w.Time).Contains(gone)
            && (State.Level is { } cur && cur != w.Level
                || ClassNames.TrioKey(w.Classes) != ClassNames.TrioKey(gone.Trio ?? State.Trio ?? ""))) FreezeLevels(gone);
        if (State.Level is { } was && was != w.Level) EndTheReturn();
        foreach (var cv in Open)
            if (cv is { TrioKnown: true, LevelEnd: null } &&
                (State.Level is { } sl && sl != w.Level || ClassNames.TrioKey(w.Classes) != ClassNames.TrioKey(cv.Trio ?? "")))
                FreezeLevels(cv);
        int? carried = State.Level;
        State.Classes = w.Classes.ToList();
        if (ClassNames.IsPlayableRace(w.Race)) State.Race = w.Race;
        if (State.Level != w.Level)
        {
            ForgetLevelPosition();
            State.Level = w.Level;
        }
        NameTrio(w.Classes, w.Level);
        TouchRoster(w.Level, w.Time);
        NoteWho(w);
        State.Pin = new WhoPin { Time = w.Time, Classes = w.Classes.Select(ClassNames.Abbrev).ToList(), Race = State.Race, Level = w.Level };
        foreach (var c in Open.Where(x => x.LevelEnd == null))
        {
            if (!c.TrioConfirmed)
            {
                c.Trio = State.Trio;
                c.Race = State.Race ?? c.Race;
                c.TrioConfirmed = true;
                c.TrioFrom = null;
                // The level carried in was another loadout's when this /who shows a different one.
                if (carried is { } cl && cl != w.Level) c.LevelStart = w.Level;
            }
            c.LevelStart ??= w.Level;
        }
    }

    /// <summary>
    /// The lowest members of the loadout gain the XP (design rule 30: each race and class levels on its own, and the trio is only
    /// who's paired today), and the shown level is the lowest of them, so each active member is at least at this level.
    /// </summary>
    private void TouchRoster(int level, DateTime t)
    {
        if (State.Classes is not { Count: > 0 } classes) return;
        foreach (var c in classes) { var abbrev = ClassNames.Abbrev(c); Touch(State.Roster.Class(abbrev), Roster.Key(false, abbrev), level, t); }
        if (State.Race is { } race) Touch(State.Roster.Race(race), Roster.Key(true, race), level, t);
    }

    private void Touch(Incarnation i, string key, int level, DateTime t)
    {
        // The first sighting above level 1 means the log came after the climb began: no count below 3 can be trusted (Roster.LogCameLate).
        if (i.Level is null)
        {
            if (level > 1) State.Roster.LogCameLate = true;
            SetRanks();
        }
        if (i.Level is not { } l || level > l) i.Level = level;
        if (i.Peak is not { } pk || level > pk) i.Peak = level;
        i.LastActive = t;
        if (i.Level is { } il && il >= Options.CapOn(t, il))
        {
            if (i.ReachedCap == null) i.CapSeen.Add(t);
            i.ReachedCap ??= t;
        }
    }

    /// <summary>Every rank and whether it is sure, from the log and the entered counts: after something that can change <see cref="Roster.LogCameLate"/> or a count.</summary>
    private void SetRanks()
    {
        foreach (var (name, i) in State.Roster.Classes) Roster.SetRank(i, Options.EnteredCounts.GetValueOrDefault(Roster.Key(false, name)), State.Roster.LogCameLate);
        foreach (var (name, i) in State.Roster.Races) Roster.SetRank(i, Options.EnteredCounts.GetValueOrDefault(Roster.Key(true, name)), State.Roster.LogCameLate);
    }

    /// <summary>
    /// A reincarnation the game wrote no line for is counted from two /who's that pin the loadout (relevel-model, decision 6): the last /who named
    /// the trio and race at the cap of the day, this one names the same three classes, and no swap row lies between (rows only ever refuse a count).
    /// (a) A burst between them of fewer than four lines, each naming one of the loadout's four, was this loadout's: the members it left out are counted
    /// at its time (the game wrote a line that second, so each was past 3/3). A burst of four lines, or one naming another class, was not.
    /// (b) No line at all, the same race and this /who at level 1 (a death's 49 is no drop): all four are counted at this /who.
    /// </summary>
    private void CountDropsToOne(WhoSelf w)
    {
        if (State.Pin is not { } pin || pin.Level < Options.CapOn(pin.Time, pin.Level) || w.Level >= Options.CapOn(w.Time, w.Level)) return;
        if (ClassNames.TrioKey(pin.Classes) != ClassNames.TrioKey(w.Classes) || pin.Race is not { } race) return;
        var members = pin.Classes.Select(c => (Race: false, Name: c)).Append((Race: true, Name: race)).ToList();
        if (pin.Lines.Count == 0)
        {
            if (w.Level != 1 || !string.Equals(w.Race, race, StringComparison.OrdinalIgnoreCase)) return;
            foreach (var m in members) CountDrop(m.Race, m.Name, w.Time);
            return;
        }
        var lines = pin.Lines.OrderBy(l => l.Time).ToList();
        var burst = new List<PinLine>();
        for (int k = 0; k <= lines.Count; k++)
        {
            if (k < lines.Count && (burst.Count == 0 || lines[k].Time - burst[^1].Time <= Roster.Burst)) { burst.Add(lines[k]); continue; }
            if (burst.Count < 4 && burst.All(l => members.Contains((l.Race, l.Name))))
                foreach (var m in members.Where(m => !burst.Any(l => l.Race == m.Race && l.Name == m.Name)))
                    CountDrop(m.Race, m.Name, burst[0].Time);
            burst.Clear();
            if (k < lines.Count) burst.Add(lines[k]);
        }
    }

    /// <summary>One member counted as reincarnated at <paramref name="t"/>, as a line for it would have (<see cref="OnReincarnated"/>), marked as counted.</summary>
    private void CountDrop(bool race, string name, DateTime t)
    {
        var inc = race ? State.Roster.Race(name) : State.Roster.Class(name);
        inc.Seen.Add(t);
        inc.Unannounced.Add(t);
        while (inc.SeenLevels.Count < inc.Seen.Count - 1) inc.SeenLevels.Add(Options.BaseCap);
        inc.SeenLevels.Add(Math.Max(inc.Peak ?? Options.CapOn(t), Options.BaseCap));
        inc.Peak = null;
        inc.Reincarnated = t;
        inc.Level = 1;
        inc.ReachedCap = null;
        if (race) State.Reincarnations++;
        SetRanks();
    }

    /// <summary>A level change that isn't the next level means a loadout swap: the trio we knew is gone.</summary>
    private void ForgetLoadout()
    {
        State.Classes = null;
        State.Race = null;
        foreach (var c in Open) if (c is { TrioKnown: false }) { c.Trio = null; c.Race = null; }
    }

    private void OnReincarnated(Reincarnated r)
    {
        bool race = r.Kind == ReincarnationKind.Race;
        var name = race ? r.Name : ClassNames.Abbrev(r.Name);
        var inc = race ? State.Roster.Race(name) : State.Roster.Class(name);
        // A line for one the log never saw at the cap: the climb was before the log (Roster.LogCameLate).
        if (inc.ReachedCap == null) State.Roster.LogCameLate = true;
        State.Pin?.Lines.Add(new PinLine(r.Time, race, name));
        inc.Seen.Add(r.Time);
        while (inc.SeenLevels.Count < inc.Seen.Count - 1) inc.SeenLevels.Add(Options.BaseCap);
        inc.SeenLevels.Add(Math.Max(inc.Peak ?? Options.CapOn(r.Time), Options.BaseCap));
        inc.Peak = null;
        if (r.Rank is { } stated) { inc.LoggedRank = stated; inc.LoggedAt = r.Time; }
        inc.Reincarnated = r.Time;
        inc.Level = 1;
        inc.ReachedCap = null;
        SetRanks();
        if (r.Kind == ReincarnationKind.Race) State.Reincarnations++;
        // With the game's files naming the slot, you reincarnate inside it: the slot's level drops, its trio stays.
        bool slotted = State.Loadout != null;
        bool affectsActive = slotted || r.Kind == ReincarnationKind.Race ||
                             State.Classes == null ||
                             State.Classes.Contains(ClassNames.Abbrev(r.Name));
        if (affectsActive)
        {
            foreach (var open in Open) FreezeLevels(open);
            ForgetLevelPosition();
            State.Level = 1;
        }
        if (!race) NoteClassReincarnated(name);
        // Reincarnating often coincides with a loadout swap, so treat the active trio as unknown until the next /who.
        if (State.Loadout is { } lo)
        {
            if (race) { if (ClassNames.IsPlayableRace(name)) State.Race = name; }
            else if (State.Classes is { } cl && !cl.Contains(name)) MarkClassesChanged(lo.Slot, r.Time);   // its classes changed unseen
            var m = Slot(lo.Slot);
            (m.Race, m.Level) = (State.Race, State.Level);
            if (!race) NoteBurstClass(lo.Slot, name, r.Time);
        }
        else ForgetLoadout();
        _sink.OnLevel(new LevelRecord(r.Time, r.Kind == ReincarnationKind.Race ? "reincarnate-race" : "reincarnate-class", 1, r.Name));
    }

    /// <summary>
    /// Exactly three different classes reincarnated within <see cref="Roster.Burst"/> of the latest are a full reincarnation, and you
    /// reincarnate inside the loadout you are in: they name the slot as a /who would (burst-names-loadout). Not while a login swap
    /// is held: the slot on isn't known then.
    /// </summary>
    private void NoteBurstClass(int slot, string cls, DateTime t)
    {
        var lines = State.BurstClasses;
        lines.RemoveAll(b => (t - b.Time) > Roster.Burst);
        lines.Add(new BurstClass(t, cls));
        if (State.PendingSwap != null) return;
        var names = lines.Select(b => b.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (names.Count != 3) return;
        State.Classes = names;
        NameTrio(names, State.Level ?? 1);
        State.LastWho = new SlotMemory { Classes = names.ToList(), Race = State.Race, Level = State.Level, Known = true };
        State.LastWhoTime = t;
        var m = Slot(slot);
        (m.Classes, m.Race, m.Level, m.Known, m.ClassesChanged, m.WhoAt) = (names.ToList(), State.Race, State.Level, true, false, t);
        m.DropAside();
        State.Loadout = new LoadoutOn(slot, "known");
        if (State.Stints.Count > 0 && State.Stints[^1] is { } last && last.Slot == slot && last.Trio == null)
            State.Stints[^1] = last with { Trio = State.Trio };
        else if (State.Stints.Count == 0 || State.Stints[^1].Trio != State.Trio)
            AddStint(t, slot, State.Trio);
    }

    // ------------------------------------------------------------------ the loadout on (current-loadout)

    private SlotMemory Slot(int slot)
    {
        if (!State.Slots.TryGetValue(slot, out var m)) State.Slots[slot] = m = new SlotMemory();
        return m;
    }

    private static string StateOf(SlotMemory m) => m.ClassesChanged ? "classes" : m.Known ? "known" : "new";

    /// <summary>The slot on has the level the engine has: a ding or a level the log gave moves the slot's, not another's.</summary>
    private void SyncSlotLevel()
    {
        if (State.Loadout is { } lo) Slot(lo.Slot).Level = State.Level;
    }

    private void AddStint(DateTime t, int slot, string? trio) => State.Stints.Add(new LoadoutStint(t, slot, trio));

    /// <summary>
    /// The first swap the files show from 2 min before to 30 s after a login is held, not taken: the game writes a slot file
    /// only on swap, zone and camp, so the newest at launch can be the slot of the run before (login-swap). A /who
    /// or a later swap row confirms it (a zone writing another slot's file is a later swap row); a ding its slot's level rules out drops it.
    /// </summary>
    private void OnSwap(LoadoutSwapped sw)
    {
        State.Pin = null;   // a swap row between two /who's: the loadout can't be pinned (relevel-model, decision 6)
        if (State.PendingSwap is { } held)
        {
            if (held.Slot == sw.Slot) State.PendingSwap = null;   // the file written again: the row counts from its own time, not the held one's
            else ConfirmSwap();
        }
        bool atLogin = State.LoginAt is { } la && !State.SwappedSinceLogin && sw.Time >= la.AddMinutes(-2) && sw.Time <= la.AddSeconds(30);
        if (atLogin && State.Loadout?.Slot != sw.Slot) State.PendingSwap = sw;
        else ApplySwap(sw, atLogin);
    }

    /// <summary>The held swap counts, from its own time.</summary>
    private void ConfirmSwap()
    {
        if (State.PendingSwap is not { } held) return;
        State.PendingSwap = null;
        ApplySwap(held, true);   // a login's row never brings a doubted memory back
    }

    /// <summary>The engine reads a login line: what was held for the login before is dropped.</summary>
    public void NoteLogin(DateTime t)
    {
        // A new session is a camp: what was open ends at the last line before it, and nothing is returned to (docs/specs/open-world-visits.md).
        EndForSilence(State.LastTime ?? t);
        State.StayPending = false;
        State.LoginAt = t;
        State.PendingSwap = null;
        State.SwappedSinceLogin = false;
    }

    /// <summary>
    /// The game wrote the loadout file of <paramref name="sw"/>.Slot: that slot is on, with what a /who once named it, or with
    /// nothing from the loadout left when none has. A /who read before this swap but typed after it (an app start reads the
    /// log first, and the files after) names the slot.
    /// </summary>
    private void ApplySwap(LoadoutSwapped sw, bool fromLogin = false)
    {
        State.SwappedSinceLogin = true;
        var m = Slot(sw.Slot);
        bool late = State.LastWho != null && State.LastWhoTime is { } wt && sw.Time <= wt;
        // A row after the jump that set this slot's memory aside brings it back, even with the slot already on (loadout-swap-relevel).
        bool restore = !fromLogin && !late && m is { Aside: not null, AsideAt: { } aside } && sw.Time > aside;
        if (State.Loadout?.Slot == sw.Slot && !restore) return;
        EndTheReturn();
        if (State.Left is { } stale && !OpenAtDing(sw.Time).Contains(stale)) FreezeLevels(stale);
        foreach (var cur in Open)
            if (cur is { Closed: false, LevelEnd: null })
            {
                if (cur.TrioKnown) FreezeLevels(cur);
                else { cur.Trio = null; cur.Race = null; }
            }
        // A /who typed after this swap but read before it (inside the settle window) was written to the slot left: undo that.
        if (State.Loadout is { } left && left.Slot != sw.Slot && Slot(left.Slot) is { WhoAt: { } at } lm && at >= sw.Time)
            (lm.Classes, lm.Race, lm.Level, lm.Known, lm.ClassesChanged, lm.WhoAt) = (null, null, null, false, false, null);
        // That /who, read before this swap, names the slot swapped to. Its level may be stale (a ding since), so the state's own
        // classes, race and level stay as they are.
        if (late)
        {
            (m.Classes, m.Race, m.Level, m.Known, m.ClassesChanged, m.WhoAt) = (State.Classes?.ToList(), State.Race, State.Level, true, false, State.LastWhoTime);
            m.DropAside();
        }
        else if (restore)
        {
            var a = m.Aside!;
            (m.Classes, m.Race, m.Level, m.Known, m.ClassesChanged, m.WhoAt) = (a.Classes?.ToList(), a.Race, a.Level, a.Known, a.ClassesChanged, a.WhoAt);
            (m.Aside, m.AsideAt) = (null, null);
            m.Unproven = true;
        }
        State.Classes = m.ClassesChanged ? null : m.Classes?.ToList();
        State.Race = m.Race;
        if (!late && State.Level != m.Level)
        {
            ForgetLevelPosition();
            State.Level = m.Level;
        }
        State.Loadout = new LoadoutOn(sw.Slot, StateOf(m));
        AddStint(sw.Time, sw.Slot, State.Trio);
        // A swap is a new segment; the trio it names is the slot's last /who, unless a class changed and no /who has named the trio since (12-04).
        StartSegment(sw.Time, State.ClassesUnnamed || State.Classes == null ? "unknown" : "slot");
    }

    private void OnClassesChanged(LoadoutClassesChanged cc)
    {
        if (State.Loadout is not { } lo || lo.State == "classes") return;
        foreach (var cur in Open) if (cur is { Closed: false, LevelEnd: null, TrioKnown: true }) FreezeLevels(cur);
        MarkClassesChanged(lo.Slot, cc.Time);
    }

    private void MarkClassesChanged(int slot, DateTime t)
    {
        var m = Slot(slot);
        (m.Classes, m.ClassesChanged) = (null, true);
        State.Classes = null;
        State.ClassesUnnamed = true;
        StartSegment(t, "unknown");
        State.Loadout = new LoadoutOn(slot, "classes");
        AddStint(t, slot, null);
    }

    /// <summary>A /who names the slot on: it is met, and its stint has a trio.</summary>
    private void NoteWho(WhoSelf w)
    {
        State.LastWho = new SlotMemory { Classes = w.Classes.ToList(), Race = State.Race, Level = w.Level, Known = true };
        State.LastWhoTime = w.Time;
        if (State.Loadout is not { } lo) return;
        var m = Slot(lo.Slot);
        (m.Classes, m.Race, m.Level, m.Known, m.ClassesChanged, m.WhoAt) = (w.Classes.ToList(), State.Race, w.Level, true, false, w.Time);
        m.DropAside();
        State.Loadout = new LoadoutOn(lo.Slot, "known");
        if (State.Stints.Count > 0 && State.Stints[^1] is { } last && last.Slot == lo.Slot && last.Trio == null)
            State.Stints[^1] = last with { Trio = State.Trio };
        else if (State.Stints.Count == 0 || State.Stints[^1].Trio != State.Trio)
            AddStint(w.Time, lo.Slot, State.Trio);
    }

    private void OnDied(YouDied d)
    {
        if (Present is { } c) c.Deaths++;
        _sink.OnLevel(new LevelRecord(d.Time, "death", State.Level, d.Killer));
    }

    // ------------------------------------------------------------------ combat and loot

    private void OnSlain(MobSlain s)
    {
        double? secs = State.Engaged.Remove(s.Mob, out var first)
            ? Math.Max(1, (s.Time - first).TotalSeconds)
            : null;
        if (Inside is { } c0) c0.LastActivity = s.Time;
        if (Inside is { } raid && raid.BossKilled == null && IsRaidBoss(raid.BaseZone, s.Mob)) raid.BossKilled = s.Mob;

        // A kill is its slain line (kills-at-cap): yours or your pet's; another player's inside an instance (everyone in it is in
        // your group), and outside one only with party XP in its second. A player's death isn't a kill.
        bool inside = Inside != null;
        if (!s.ByYou && (!IsPlayerName(s.Killer) || IsPlayerName(s.Mob, false))) return;
        bool needsParty = !s.ByYou && !inside;
        var c = Inside ?? (needsParty ? null : OpenVisit(s.Time));   // another player's kill outside an instance makes no visit until its party XP pairs
        bool beganBefore = c is { OpenWorld: true } ow && secs != null && first < ow.Start;   // the fight began before the visit did
        if (c != null)
        {
            if (c.Completed && c.CompletedAt is { } done)
            {
                // Finishing off stragglers after the crawl completed: real fighting, so count the time too.
                var from = c.ActiveUntil ?? done;
                c.ActiveSeconds += Math.Max(0, (s.Time - from).TotalSeconds);
                c.ActiveUntil = s.Time;
            }
            c.Kills++;
            c.KillTimes.Add(s.Time);
            c.LastActivity = s.Time;
        }
        var slain = new PendingSlain
        {
            Time = s.Time,
            Mob = s.Mob,
            Seconds = secs,
            BeganBeforeVisit = beganBefore,
            NeedsParty = needsParty,
            CountLater = needsParty,
            VisitId = c?.Id,
            Zone = State.Zone,
            Difficulty = c?.Difficulty,
            Level = State.Level,
        };
        int i = State.PendingXp.FindIndex(x => Math.Abs((s.Time - x.Time).TotalSeconds) <= 1 && (!slain.NeedsParty || x.Party));
        if (i < 0) { State.PendingSlains.Add(slain); return; }
        var xp = State.PendingXp[i];
        State.PendingXp.RemoveAt(i);
        EmitKill(slain, xp);
    }

    /// <summary>
    /// Matches a player name (single capitalized word) or player pet ("Groupmate`s warder").
    /// Set <paramref name="orPet"/> false to match plain player names only.
    /// </summary>
    private static bool IsPlayerName(string? name, bool orPet = true)
    {
        if (string.IsNullOrEmpty(name) || !char.IsUpper(name[0])) return false;
        int end = name.IndexOf(' ');
        if (end < 0) return name.All(char.IsLetter);
        var word = name[..end];
        return orPet && word.Length > 2 && word.EndsWith("`s", StringComparison.Ordinal) && word[..^2].All(char.IsLetter);
    }

    /// <summary>The bosses of the raid instances seen so far (docs/log-formats.md, "What kind of instance"); a raid's kill is the one the Crawls verdict names.</summary>
    private static readonly string[] RaidBosses = ["Lord Nagafen", "Innoruuk, the Prince of Hate", "Lady Vox", "Master Yael"];

    private static bool IsRaidBoss(string zone, string mob) =>
        (zone.EndsWith(" - Solo", StringComparison.Ordinal) || zone.EndsWith(" - Group", StringComparison.Ordinal))
        && RaidBosses.Any(b => string.Equals(b, mob, StringComparison.OrdinalIgnoreCase));

    private void OnDamage(DamageDealt d)
    {
        if (!State.Engaged.ContainsKey(d.Target))
        {
            if (State.Engaged.Count > 300)
            {
                var stale = d.Time.AddMinutes(-10);
                foreach (var k in State.Engaged.Where(kv => kv.Value < stale).Select(kv => kv.Key).ToList())
                    State.Engaged.Remove(k);
            }
            State.Engaged[d.Target] = d.Time;
        }

        var c = Inside;
        if (c == null) return;
        if (d.Target.Length > 0 && d.Target != "yourself" && !(d.Source == DamageSource.Pet && PetHitsPlayerName(d.Target)))
            CountFighting(k => k.Touch(d.Target, d.Time, true));
        var dt = c.Damage;
        dt.Total += d.Amount;
        dt.Hits++;
        if (d.Critical) dt.Crits++;
        var src = d.Source.ToString();
        dt.BySource[src] = dt.BySource.GetValueOrDefault(src) + d.Amount;
        var ab = d.Ability ?? (d.Source == DamageSource.Pet ? "pet melee" : "melee");
        dt.ByAbility[ab] = dt.ByAbility.GetValueOrDefault(ab) + d.Amount;
        c.LastActivity = d.Time;
    }

    /// <summary>
    /// The fighting seconds (<see cref="FightClock"/>): your hit and your pet's open or continue the target's fight, a mob's hit on you
    /// opens or continues its own, a death keeps its fight open a moment for more of its name, a zone ends them all. Call before the line's
    /// damage is added, so a tally begun by an older version isn't mistaken for a new one.
    /// </summary>
    private void CountFighting(Action<FightClock> act)
    {
        if (Inside is not { } c) return;
        if (c.Damage.ClockToCount() is not { } clock) return;
        act(clock);
        c.Damage.FightSeconds = clock.Total();
    }

    /// <summary>A line only the fighting clock reads (a swing that missed, a spell that was resisted, a mob's spell on you, someone's hit): nothing of it is stored but the seconds.</summary>
    public void ApplyToClock(LogEvent e)
    {
        switch (e)
        {
            case Swing w when w.Actor == "You": if (w.Target != "YOU") CountFighting(k => k.Touch(w.Target, w.Time, false)); break;
            case Swing w when w.Target == "YOU": CountFighting(k => k.Touch(w.Actor, w.Time, false)); break;
            case Swing w when IsMyPet(w.Actor): if (!PetHitsPlayerName(w.Target)) CountFighting(k => k.Touch(w.Target, w.Time, false)); break;
            case Swing w: CountFighting(k => k.Keep(w.Actor, w.Time)); break;
            case SpellHitYou s: CountFighting(k => k.Touch(s.From, s.Time, false)); break;
            case OtherDamage o: CountFighting(k => k.Keep(o.Actor, o.Time)); break;
        }
    }

    /// <summary>
    /// False when a line can't change the fighting clock, so the engine skips its patterns: <see cref="ApplyToClock"/> acts only on a line
    /// that names you (a swing of yours, one at you, a spell on you), your pet, or a mob whose fight is open. A superset: the patterns decide.
    /// </summary>
    public bool MayTouchClock(string body)
    {
        if (Inside is not { } c || c.Damage.Clock is not { } clock) return true;   // no clock yet: the first line counted starts it
        if (body.Contains("You", StringComparison.Ordinal) || body.Contains("YOU", StringComparison.Ordinal) || body.Contains(" you", StringComparison.Ordinal)) return true;
        bool dot = body.Contains(" has taken ", StringComparison.Ordinal);   // "...by Actor." names the actor last
        foreach (var f in clock.Open)
            if (dot ? body.Contains(f.Mob, StringComparison.OrdinalIgnoreCase) : body.StartsWith(f.Mob, StringComparison.OrdinalIgnoreCase)) return true;   // Keep takes the actor, the line's start
        foreach (var pet in State.Pets) if (body.StartsWith(pet, StringComparison.OrdinalIgnoreCase)) return true;
        return State.Charm.Pet != null && body.StartsWith(State.Charm.Pet, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Your pet's hit on a one-word name is a player's (pets hit them in a duel), not a mob's, unless a fight of that name is already open: the meter counts a name it has seen as a mob.</summary>
    private bool PetHitsPlayerName(string target) =>
        FightTracker.IsPlayerName(target) && !(Inside?.Damage.Clock?.Open.Any(f => f.Mob == target) ?? false);

    private bool IsMyPet(string name) => State.Pets.Contains(name) || (State.Charm.Pet != null && string.Equals(State.Charm.Pet, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>True while a crawl's fighting clock may take lines (an instance visit is open): the engine reads the group's and the misses' lines only then.</summary>
    public bool CountsFighting => Inside != null;

    private void OnLoot(MoteLooted l)
    {
        State.Looted.Add(l.Kind, l.Tier, l.Count, l.FromChest);
        var c = Inside ?? OpenVisit(l.Time);
        c?.Loot.Add(l.Kind, l.Tier, l.Count, l.FromChest);
        if (c != null) c.LastActivity = l.Time;
        _sink.OnLoot(new LootRecord(l.Time, c?.Id, State.Zone, l.Kind, l.Tier, l.Count, l.Source, l.FromChest, false));
        if (MoteTiers.IsHighTier(l.Tier))
        {
            var drop = new HighTierDrop
            {
                Time = l.Time,
                Kind = l.Kind,
                Tier = l.Tier,
                Count = l.Count,
                Source = l.Source,
                FromChest = l.FromChest,
                VisitId = c?.Id,
                Zone = State.Zone,
            };
            c?.HighTier.Add(drop);
            _sink.OnHighTier(drop);
        }
    }
}
