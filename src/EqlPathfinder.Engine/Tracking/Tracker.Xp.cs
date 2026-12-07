using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Parsing;

namespace EqlPathfinder.Engine.Tracking;

/// <summary>Where one trio stands: the lowest class's level and place (null while a class there has none), and whether every class there is sure.</summary>
public sealed record TrioSpot(int Level, double? Percent, bool Sure)
{
    /// <summary>The class that sets the percent (the lowest), and whether its place is a floor (<see cref="ClassXp.Floor"/>).</summary>
    public string? Setter { get; init; }
    public bool Floor { get; init; }
    public bool ChestHeld { get; init; }
    public DateTime? From { get; init; }
}

/// <summary>
/// What the trio on is, for the pages (per-character-xp, decision 5). <see cref="State"/>: "sure" (a /who named the trio in this segment and the place rests on nothing
/// guessed), "bestEffort" (a trio, but part of the count rests on a carried or remembered one, a seed, or a ding the log didn't see) or "unknown" (no trio in this
/// segment: no place). <see cref="From"/>: "who", "carried" or "slot". <see cref="Settles"/>: a /who now would make the whole place sure. <see cref="Held"/>: the
/// percent of a bar read in an unknown segment that no class has yet, at <see cref="HeldLevel"/> (0 under half a percent: the pages show no line for it).
/// </summary>
public sealed record TrioNow(string State, string? From, IReadOnlyList<string>? Trio, bool Settles, bool Full, double Held, int HeldLevel)
{
    /// <summary>A class was changed and no /who has named the new trio since: Home's card says "Classes changed", through every swap that follows.</summary>
    public bool ClassChanged { get; init; }
}

/// <summary>Each class's own place in its level (docs/specs/per-character-xp.md): segments, steps, and the one formula for a trio's place.</summary>
public sealed partial class Tracker
{
    private XpSegment Seg() => State.Segment ??= new XpSegment { Id = ++State.SegmentSeq, From = State.LastTime ?? default };

    /// <summary>The trio the XP counts for now: null while the segment's trio isn't known.</summary>
    private List<string>? ActiveTrio() => (State.Segment?.Known ?? "unknown") == "unknown" || State.Classes is not { Count: > 0 } c ? null : c.Select(ClassNames.Abbrev).Distinct().ToList();

    /// <summary>A new segment begins: every class's place so far is its base, and what an unknown segment held and no /who named goes to no class.</summary>
    private void StartSegment(DateTime t, string known) =>
        State.Segment = new XpSegment { Id = ++State.SegmentSeq, From = t, Known = known, Base = ClassXp.CopyOf(State.ClassXp) };

    /// <summary>"You have entered" a swap zone (<see cref="SwapZones"/>) closes the segment: the trio it named, or a slot's, is only carried into the next.</summary>
    private void EnterSwapZone(DateTime t)
    {
        var old = Seg();
        bool unknown = old.Known == "unknown" || State.Classes == null;
        var sizing = unknown ? SinceDing(old) : [];   // sizing a chest counts all XP since the ding, so it crosses the entry
        StartSegment(t, unknown ? "unknown" : "carried");
        State.Segment!.Carried = sizing;
    }

    /// <summary>The steps since the segment's last ding, the carried ones before its own: a ding ends what came before it, and its spill (Percent) starts the level.</summary>
    private static List<XpStep> SinceDing(XpSegment seg)
    {
        var all = seg.Carried.Concat(seg.Steps).ToList();
        return all.Skip(Math.Max(0, all.FindLastIndex(s => s.Kind == "ding"))).ToList();
    }

    private bool AtCapNow(int level) => AtCap(level);

    private bool AtCap(int level, DateTime? t = null) => level >= Options.CapOn(t ?? State.LastTime ?? DateTime.MinValue, level);

    private void NoteXp(ExperienceGained x)
    {
        int level = State.Level ?? 0;
        if (x.Unknown) { if (level > 0 && AtCap(level, x.Time)) AddStep(new XpStep { Kind = "full", Level = level }); return; }
        AddStep(new XpStep { Kind = "xp", Percent = x.Percent, Level = level });
    }

    /// <summary>A ding to <paramref name="level"/>: the trio's classes below it start it at 0.</summary>
    /// <param name="spill">The part of a chest that made this ding, in the new level's bar: it starts the level there, an estimate until the next ding.</param>
    private void NoteDing(int level, DateTime t, double spill = 0) => AddStep(new XpStep { Kind = "ding", Level = level, Percent = spill, Time = t });

    /// <summary>A Reward Chest completes: its estimate lands in every class of the trio at this level, as the crawl's last step (kills after it are not part of it).</summary>
    private void NoteChest(double percent, bool atCap) => AddStep(new XpStep { Kind = atCap ? "capchest" : "chest", Percent = percent, Level = State.Level ?? 0 });

    private void NoteClassReincarnated(string cls) => AddStep(new XpStep { Kind = "reinc", Class = cls });

    private void AddStep(XpStep s)
    {
        var seg = Seg();
        if (seg.Known != "who")   // a segment a /who has named needs no replay: its steps are applied as they come
        {
            if (seg.Steps.Count > 0 && seg.Steps[^1] is { } last && last.Kind == s.Kind && last.Level == s.Level && s.Kind is "xp" or "full") last.Percent += s.Percent;
            else seg.Steps.Add(s);
        }
        if (s.Kind == "reinc") ApplyStep(State.ClassXp, [], s, true);
        else if (ActiveTrio() is { } trio) ApplyStep(State.ClassXp, trio, s, seg.Known == "who");
    }

    /// <summary>One step on the places of <paramref name="trio"/>: the one rule, whether it is read live or replayed when a /who names the trio.</summary>
    private void ApplyStep(Dictionary<string, ClassXp> cx, IReadOnlyList<string> trio, XpStep s, bool sure)
    {
        switch (s.Kind)
        {
            case "xp":
                foreach (var c in trio)
                    if (cx.TryGetValue(c, out var e) && e.Level == s.Level)
                    {
                        if (e.Percent is not { } p)
                        {
                            if (!AtCap(s.Level)) continue;
                            p = 0; e.Floor = true;   // the cap with no place: what the log saw from here is a floor
                        }
                        e.Percent = AtCap(s.Level) ? Math.Min(100, p + s.Percent) : p + s.Percent;
                        if (!sure || e.Floor) e.Sure = false;
                    }
                break;
            case "chest":      // below the cap the estimate is held short of the level's end: no ding means the chest was smaller
            case "capchest":   // at the cap it fills the cap's bar, no more than full
                foreach (var c in trio)
                    if (cx.TryGetValue(c, out var e) && e.Level == s.Level)
                    {
                        if (e.Percent == null)
                        {
                            if (s.Kind != "capchest") continue;
                            e.Percent = 0; e.Floor = true; e.Sure = false;
                        }
                        e.Chest += s.Percent;
                    }
                break;
            case "ding":   // the lowest class's ding: a class above it keeps its place; a chest's spill is the start of the new level
                foreach (var c in trio)
                    if (!cx.TryGetValue(c, out var e) || e.Level < s.Level) cx[c] = new ClassXp { Level = s.Level, Percent = 0, Chest = s.Percent, Sure = sure, From = s.Time };
                break;
            case "full":   // the game writes no percent once the bar is full at the cap
                foreach (var c in trio) cx[c] = new ClassXp { Level = s.Level, Percent = 100, Sure = sure, From = cx.TryGetValue(c, out var was) && was.Level == s.Level ? was.From : null };
                break;
            case "reinc":
                if (s.Class != null) cx[s.Class] = new ClassXp { Level = 1, Percent = 0, Sure = true };
                break;
        }
    }

    /// <summary>
    /// A /who (or three classes reincarnated together) names the trio at <paramref name="level"/>. In a segment no /who has named, every class goes back to where the
    /// segment began and what was read since is credited to these three; in one already named, nothing moves (another trio counts from here on). Then the /who's own
    /// rule: a class it shows below this level, or never seen, is at it with no place; classes all above it are stale and start here.
    /// </summary>
    private void NameTrio(IEnumerable<string> classes, int level)
    {
        var trio = classes.Select(ClassNames.Abbrev).Distinct().ToList();
        var seg = Seg();
        if (seg.Known != "who")
        {
            State.ClassXp = ClassXp.CopyOf(seg.Base);
            Replay(State.ClassXp, trio, seg.Steps, level);
            WhoRule(State.ClassXp, trio, level);
            FloorFromSegment(trio, seg.Steps, level);
            seg.Steps.Clear();
            seg.Known = "who";
            State.SegmentTrios[seg.Id] = string.Join('/', trio);   // the first /who names the segment, in the order it gave
        }
        WhoRule(State.ClassXp, trio, level);
        State.ClassesUnnamed = false;
    }

    /// <summary>A class this /who left at the cap with no place takes what its segment read before the /who as a floor: those steps replayed on it alone.</summary>
    private void FloorFromSegment(IReadOnlyList<string> trio, List<XpStep> steps, int level)
    {
        if (!AtCap(level)) return;
        var bare = trio.Where(c => State.ClassXp[c] is { Level: var l, Percent: null } && l == level).ToList();
        if (bare.Count > 0) Replay(State.ClassXp, bare, steps.Where(s => s.Kind is "xp" or "capchest").ToList(), level);
    }

    private void Replay(Dictionary<string, ClassXp> cx, IReadOnlyList<string> trio, IEnumerable<XpStep> steps, int whoLevel)
    {
        int running = 0;
        foreach (var s in steps)
        {
            if (s.Kind == "ding") running = s.Level;
            var st = s.Kind is "xp" or "chest" or "capchest" && s.Level == 0 ? new XpStep { Kind = s.Kind, Percent = s.Percent, Level = running != 0 ? running : whoLevel } : s;   // read before any level was known
            ApplyStep(cx, trio, st, true);
        }
    }

    private static void WhoRule(Dictionary<string, ClassXp> cx, IReadOnlyList<string> trio, int level)
    {
        foreach (var c in trio)
            if (!cx.TryGetValue(c, out var e) || e.Level < level)
                cx[c] = new ClassXp { Level = level };   // a class below the level it is shown at starts that level with no place (a just-reincarnated one is not sure)
        if (!trio.Any(c => cx[c].Level == level)) foreach (var c in trio) cx[c] = new ClassXp { Level = level };
    }

    /// <summary>The one formula for a trio's place: the lowest level among its classes, the lowest percent at it. Null when a class was never seen.</summary>
    public static TrioSpot? TrioPlace(IReadOnlyDictionary<string, ClassXp> cx, IEnumerable<string> classes, Func<int, bool> atCap)
    {
        var list = new List<(string Class, ClassXp Xp)>();
        foreach (var c in classes)
        {
            var abbrev = ClassNames.Abbrev(c);
            if (!cx.TryGetValue(abbrev, out var e)) return null;
            list.Add((abbrev, e));
        }
        if (list.Count == 0) return null;
        int low = list.Min(e => e.Xp.Level);
        var at = list.Where(e => e.Xp.Level == low).ToList();
        if (at.Any(e => e.Xp.Percent == null)) return new TrioSpot(low, null, at.All(e => e.Xp.Sure));
        var setter = at.MinBy(e => e.Xp.Shown(atCap(low))!.Value);
        return new TrioSpot(low, setter.Xp.Shown(atCap(low))!.Value, at.All(e => e.Xp.Sure)) { Setter = setter.Class, Floor = setter.Xp.Floor, ChestHeld = setter.Xp.Chest > 0, From = setter.Xp.From };
    }

    /// <summary>The trio on's place in its level, kills only (no chest); null while the trio isn't known or a class at its level has no place.</summary>
    private TrioSpot? TrioSpotNow() => ActiveTrio() is { } t && TrioPlace(State.ClassXp, t, AtCapNow) is { Percent: not null } spot ? spot : null;

    /// <summary>The class of the trio on that sets its place (the lowest level, then the lowest kills' percent, chests left out): what a ding measures the chests against; null with no place.</summary>
    private ClassXp? LowestNow()
    {
        if (TrioSpotNow() is not { } spot || ActiveTrio() is not { } trio) return null;
        return trio.Select(c => State.ClassXp[c]).Where(e => e.Level == spot.Level).MinBy(e => e.Percent!.Value);
    }

    /// <summary>The kills' place of <see cref="LowestNow"/>, the chests left out: where a chest's own share of the level starts.</summary>
    private double? KillsPlaceNow() => LowestOrSegment()?.Percent;

    /// <summary>The XP read since the segment's last ding, for the level on: what fills the game's bar (the lowest class's) whichever trio it is, so it sizes a chest while no /who has named one.</summary>
    private ClassXp? LowestOrSegment()
    {
        if (LowestNow() is { } low) return low;
        if (ActiveTrio() != null || State.Segment is not { } seg || State.Level is not { } lv) return null;
        var since = SinceDing(seg);   // starts at the ding itself, whose Percent is the spill of the chest that made it
        return new ClassXp { Level = lv, Percent = since.Where(s => s.Kind == "xp").Sum(s => s.Percent), Chest = since.Where(s => s.Kind is "ding" or "chest" or "capchest").Sum(s => s.Percent) };
    }

    /// <summary>One class's own place in its level, from its own XP since its own ding (docs/specs/per-character-xp.md); null while the log can't place it.</summary>
    public LevelPlace? ClassPlace(string cls) =>
        State.ClassXp.TryGetValue(ClassNames.Abbrev(cls), out var e) && e.Shown(AtCap(e.Level)) is { } p   // the chests counted, as the trio's place counts them
            ? new LevelPlace(e.Level + Math.Min(p, 99.99) / 100, false, 0) { Sure = e.Sure, Full = AtCap(e.Level) && p >= 100 }
            : null;

    /// <summary>What the trio on is (decision 5): sure, best effort or unknown, and whether a /who now would settle it.</summary>
    public TrioNow TrioState() => TrioStateCore() with { ClassChanged = State.ClassesUnnamed };

    private TrioNow TrioStateCore()
    {
        var seg = State.Segment;   // read-only: a page query creates nothing
        if (ActiveTrio() is not { } trio || seg == null)
        {
            // Only the XP since the segment's last ding is in the bar a /who would give: what came before it filled the level that ding ended.
            var steps = seg?.Steps ?? [];
            var held = steps.Skip(steps.FindLastIndex(s => s.Kind == "ding") + 1).Where(s => s.Kind == "xp").ToList();
            return new TrioNow("unknown", null, null, true, false, held.Sum(s => s.Percent) is var heldSum and >= 0.5 ? heldSum : 0, held.Count == 0 ? State.Level ?? 0 : held[^1].Level != 0 ? held[^1].Level : State.Level ?? 0);
        }
        var spot = TrioPlace(State.ClassXp, trio, AtCapNow);
        bool full = spot is { Percent: >= 100 } sp && AtCap(sp.Level);
        if (seg.Known == "who" && spot is { Percent: not null, Sure: true }) return new TrioNow("sure", "who", trio, false, full, 0, 0);
        // A /who now: the segment's steps go to this trio from its base, and what that leaves is sure only when everything older was.
        bool settles = seg.Known != "who" && Settled(seg, trio);
        return new TrioNow("bestEffort", seg.Known, trio, settles, full, 0, 0);
    }

    private bool Settled(XpSegment seg, IReadOnlyList<string> trio)
    {
        var cx = ClassXp.CopyOf(seg.Base);
        Replay(cx, trio, seg.Steps, State.Level ?? 0);
        WhoRule(cx, trio, State.Level ?? 0);
        return TrioPlace(cx, trio, AtCapNow) is { Percent: not null, Sure: true };
    }
}
