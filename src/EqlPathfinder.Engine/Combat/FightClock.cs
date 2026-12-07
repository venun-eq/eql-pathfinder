namespace EqlPathfinder.Engine.Combat;

/// <summary>One of the clock's fights: a mob's name from its first action to its end (<see cref="Fight"/> without the damage).</summary>
public sealed class ClockFight
{
    public string Mob { get; set; } = "";
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    /// <summary>[first second, last second] from <see cref="Start"/>, as <see cref="Fight.Bursts"/>.</summary>
    public List<int[]> Stretches { get; set; } = [];
    public DateTime? SlainAt { get; set; }
    /// <summary>You or your pet dealt damage in it: only such a fight counts, as the meter drops a fight nobody damaged.</summary>
    public bool Damaged { get; set; }
}

public sealed class ClockSpan
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
}

/// <summary>
/// The seconds you and your pet spent fighting, counted the fight meter's way: a fight per mob name from its first action
/// (<see cref="FightTracker.IsOver"/> says when it ends), its stretches of actual fighting (<see cref="Fight.Touch(List{int[]}, int)"/>), and time
/// in fights at once counted once (<see cref="MeterViews.UnionSeconds"/>). It reads the lines a crawl's tracker already reads
/// plus the swings that missed, and the group's lines never. Kept in the open visit's <see cref="Tracking.DamageTally"/>, so a restart mid-fight
/// continues the same seconds. <c>HistoryFightingCountTests</c> hold it against the meter.
/// </summary>
public sealed class FightClock
{
    /// <summary>Fights still going, by name.</summary>
    public List<ClockFight> Open { get; set; } = [];
    /// <summary>Spans of ended fights that something later could still overlap (kept merged).</summary>
    public List<ClockSpan> Closed { get; set; } = [];
    /// <summary>Seconds of ended fights nothing later can overlap.</summary>
    public double Settled { get; set; }

    /// <summary>An action in <paramref name="mob"/>'s fight (yours, your pet's or the mob's): opens or continues it. <paramref name="damaged"/>: it was damage you or your pet dealt.</summary>
    public void Touch(string mob, DateTime t, bool damaged)
    {
        Advance(t);
        var f = FindOpen(mob);
        if (f == null) Open.Add(f = new ClockFight { Mob = mob, Start = t, End = t });
        else f.SlainAt = null;   // another of the same name
        bool turned = damaged && !f.Damaged;
        if (damaged) f.Damaged = true;
        if (Add(f, t) || turned) _dirty = true;
        Settle(t);
    }

    /// <summary>Something by <paramref name="mob"/> (it hit someone else): keeps its fight going when one is open, opens none.</summary>
    public void Keep(string mob, DateTime t)
    {
        Advance(t);
        if (FindOpen(mob) is { } f) { f.SlainAt = null; if (Add(f, t)) _dirty = true; }
        Settle(t);
    }

    /// <summary>The mob died: its fight stays open for <see cref="FightTracker.SameNameSeconds"/> in case more of its name join.</summary>
    public void Died(string mob, DateTime t)
    {
        Advance(t);
        if (FindOpen(mob) is { } f) { if (Add(f, t)) _dirty = true; f.SlainAt = t; }
        Settle(t);
    }

    /// <summary>You zoned: every open fight ends.</summary>
    public void EndAll(DateTime t)
    {
        foreach (var f in Open.ToList()) Close(f);
        Settle(t);
    }

    /// <summary>The seconds so far, open fights included.</summary>
    public double Total()
    {
        if (!_dirty) return _total;   // no counted fight's stretches moved since: ending a fight or settling spans doesn't change the sum
        _dirty = false;
        if (Closed.Count == 0 && !AnyDamaged()) return _total = Settled;   // no fight to add up
        var spans = new List<(DateTime From, DateTime To)>(Closed.Count + 4);
        foreach (var c in Closed) spans.Add((c.From, c.To));
        foreach (var f in Open) if (f.Damaged) spans.AddRange(SpansOf(f));
        return _total = Settled + MeterViews.UnionSeconds(spans);
    }

    // Not stored: a clock read back from the store adds up once on its first line.
    private double _total;
    private bool _dirty = true;

    private bool AnyDamaged()
    {
        foreach (var f in Open) if (f.Damaged) return true;
        return false;
    }

    private ClockFight? FindOpen(string mob)
    {
        foreach (var f in Open) if (f.Mob == mob) return f;
        return null;
    }

    /// <summary>True when the line moved a stretch of a fight that counts (one you or your pet damaged), so the total must be added up again.</summary>
    private static bool Add(ClockFight f, DateTime t)
    {
        if (t > f.End) f.End = t;
        int n = f.Stretches.Count, end = n > 0 ? f.Stretches[^1][1] : -1;
        Fight.Touch(f.Stretches, Math.Max(0, (int)(t - f.Start).TotalSeconds));
        return f.Damaged && (f.Stretches.Count != n || f.Stretches[^1][1] != end);
    }

    private static IEnumerable<(DateTime From, DateTime To)> SpansOf(ClockFight f) =>
        f.Stretches.Select(b => (f.Start.AddSeconds(b[0]), f.Start.AddSeconds(b[1] + 1)));

    /// <summary>Ends the fights that went quiet by <paramref name="t"/>, before a line at <paramref name="t"/> is counted (as the meter does at every line).</summary>
    private void Advance(DateTime t)
    {
        for (int i = Open.Count - 1; i >= 0; i--)   // no copy of the list on every line; Settle sorts the spans, so the order closed doesn't matter
            if (FightTracker.IsOver(Open[i].SlainAt, Open[i].End, t, FightTracker.DefaultLingerSeconds)) Close(Open[i]);
    }

    private void Close(ClockFight f)
    {
        Open.Remove(f);
        if (f.Damaged) foreach (var (from, to) in SpansOf(f)) Closed.Add(new ClockSpan { From = from, To = to });
    }

    /// <summary>Folds ended spans nothing later can overlap into <see cref="Settled"/>, so the list stays short: a later fight starts at or after the line's time and every open fight's start.</summary>
    private void Settle(DateTime t)
    {
        if (Closed.Count == 0) return;
        var limit = t;
        foreach (var f in Open) if (f.Start < limit) limit = f.Start;
        var merged = new List<ClockSpan>();
        Closed.Sort((a, b) => a.From.CompareTo(b.From));
        foreach (var s in Closed)
        {
            if (merged.Count > 0 && s.From <= merged[^1].To) { if (s.To > merged[^1].To) merged[^1].To = s.To; }
            else merged.Add(new ClockSpan { From = s.From, To = s.To });
        }
        var keep = new List<ClockSpan>();
        foreach (var m in merged)
            if (m.To <= limit) Settled += (m.To - m.From).TotalSeconds;
            else keep.Add(m);
        Closed = keep;
    }
}
