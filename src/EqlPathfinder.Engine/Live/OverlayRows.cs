using System.Globalization;
using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Live;

public enum OverlayRow { Levels, T5, Kills }

/// <summary>Which rows a card draws, in order. <see cref="LevelsToo"/>: a farmed or grouped crawl below the cap, which still levels you.</summary>
public sealed record OverlayPlan(bool ByMotes, bool Raid, bool LevelsToo, IReadOnlyList<OverlayRow> Crawl, IReadOnlyList<OverlayRow> Done);

/// <summary>Levels/h's tick, its bar's tone and its word, with the foot that names the yardstick when players who share are it. <paramref name="Judged"/>: false with no usual to hold it against (the bar is dashed).</summary>
/// <param name="Basis">What the tick is made of in words ("your 5 visits", "5 players who share"); <paramref name="OwnRuns"/>: your visits when it is your usual, null when it is the players who share.</param>
public sealed record LevelsJudge(double? Tick, Tone Tone, string Word, string? Foot, bool Judged, string? Basis = null, int? OwnRuns = null);

/// <summary>
/// What the crawl overlay shows, decided once (docs/specs/overlay-rows.md): the rows of both cards, the XP penalty's words, Levels/h's
/// verdict and the route's words. The window draws them and decides nothing.
/// </summary>
public static class OverlayRows
{
    public static OverlayPlan Plan(bool farming, string? kind, FarmPace? farm)
    {
        bool raid = kind == VisitKinds.Raid;
        bool byMotes = farming || VisitKinds.ByMotes(kind ?? VisitKinds.Leveling);
        bool below = byMotes && !farming && !raid && (farm == null || farm.Levels != null);
        OverlayRow[] crawl = raid ? [OverlayRow.T5, OverlayRow.Kills]
            : below ? [OverlayRow.Levels, OverlayRow.T5, OverlayRow.Kills]
            : byMotes ? [OverlayRow.T5, OverlayRow.Kills]
            : [OverlayRow.Levels];   // D0-D2: Levels/h alone; the why line (Why) says what is off, only when it is
        OverlayRow[] done = byMotes ? (below ? [OverlayRow.Levels, OverlayRow.T5] : [OverlayRow.T5]) : [OverlayRow.Levels];
        return new OverlayPlan(byMotes, raid, below, crawl, done);
    }

    /// <summary>A row with nothing on either side (no rate yet, no usual) is left out, all but the lead; below the cap both judged rows (Levels/h and T5-eq/h, each with its own word) are kept.</summary>
    public static bool Shows(int index, OverlayRow row, bool levelsToo, double? now, double? usual) =>
        index == 0 || levelsToo && row is OverlayRow.Levels or OverlayRow.T5 || now is > 0 || usual is > 0;

    /// <summary>"+20% XP to level": the trio's penalty as players say it (a bigger bar); null at +0%.</summary>
    public static string? Penalty(double? xpMultiplier) =>
        xpMultiplier is > 1.001 ? $"+{(xpMultiplier.Value - 1) * 100:0}% XP to level" : null;

    /// <summary>
    /// Levels/h against its own tick: your usual here, or the players who share when you have none and the routes beta is on. One tone rule for both:
    /// inside the band "on pace" and grey, past it "x% slower" red or "x% faster" green; only the wording differs on routes.
    /// </summary>
    public static LevelsJudge Levels(double? now, RunPace? pace, bool onRoute)
    {
        if (pace == null) return new(null, Tone.None, "no usual yet", null, false);
        if (pace.Verdict == "early") return new(null, Tone.None, "warming up", null, true);
        if (pace.Verdict != "none")
        {
            double? tick = pace.ExpectedLevelsPerHour is > 0 ? pace.ExpectedLevelsPerHour : null;
            if (tick is { } t && now is { } n)
            {
                var (tone, word) = Against(n / t - 1, pace.Band);
                return new(tick, tone, word, $"Against your usual here: your {pace.Runs} visits.", true, $"your {pace.Runs} visits", pace.Runs);
            }
            // No tick to hold the number against: players who share on routes, else no levels verdict (never the kill speed's word, rule 21).
        }
        if (onRoute && pace.Others is { } o && now is { } now2 && o.LevelsPerHour > 0)
        {
            var (tone, word) = Against(now2 / o.LevelsPerHour - 1, pace.Band);
            string foot = $"Against {o.Players} players who share." + (pace.Runs < RunPace.MinRuns ? $" Yours counts from your {Ordinal(RunPace.MinRuns)} visit; this is your {Ordinal(pace.Runs + 1)}." : "");
            return new(o.LevelsPerHour, tone, word, foot, true, $"{o.Players} players who share");
        }
        return new(null, Tone.None, "no usual yet", null, false);
    }

    private static (Tone, string) Against(double pct, double band)
    {
        if (Math.Abs(pct) < band) return (Tone.None, "on pace");
        string amount = $"{Math.Abs(pct) * 100:0}%";
        bool faster = pct > 0;
        return (faster ? Tone.Good : Tone.Warn, $"{amount} {(faster ? "faster" : "slower")}");
    }

    /// <summary>
    /// The one line of why under a D0-D2 card's Levels/h, only when that row is off its tick (slower): the kill speed against its usual, and what XP per kill
    /// says. Null when all is well. Always the warning's colour.
    /// </summary>
    public static string? Why(RunPace r, LevelsJudge lj)
    {
        if (lj is not { Judged: true, Tone: Tone.Warn }) return null;
        string xp = r.Xp switch { "low" => "XP per kill low for here.", "normal" => "XP per kill normal here.", _ => "" };
        if (r.Verdict == "slow" && r.KillsPerMinute is { } kpm && r.UsualKillsPerMinute is { } usual)
            return $"Slow kills: {kpm.ToString("0.0", CultureInfo.InvariantCulture)} a minute, your usual here {usual.ToString("0.0", CultureInfo.InvariantCulture)}." + (xp.Length > 0 ? " " + xp : "");
        return r.Xp == "low" ? xp : null;
    }

    public const string CompletionNote = "Completion XP lands at the end of the crawl.";

    /// <summary>
    /// The one foot under the rows when Levels/h is judged: the yardstick, always. With T5-eq/h judged too (D3/D4) it says the basis once when both
    /// share it, else names each; a T5-eq/h with no usual says so beside it. Null when Levels/h has no foot (the caller's own note then stands).
    /// </summary>
    public static string? Foot(LevelsJudge? lj, FarmPace? fm)
    {
        if (lj?.Foot is not { } foot || fm == null) return lj?.Foot;
        string levels = lj.Basis ?? "";
        if (fm.Verdict is "early" or "none")
            return $"Levels/h: {levels}. T5-eq/h has {char.ToLowerInvariant(FarmPace.NoUsualNote(fm.Runs, fm.Levels)[0])}{FarmPace.NoUsualNote(fm.Runs, fm.Levels)[1..]}";
        string kind = fm.Basis.StartsWith("crawls you finished, solo") ? "finished solo" : fm.Basis.StartsWith("grouped") ? "grouped" : "unfinished";
        string t5 = $"your {fm.Runs} {kind} visits";
        string tail = lj.OwnRuns == null ? foot[(foot.IndexOf("who share.", StringComparison.Ordinal) + "who share.".Length)..] : "";   // "Yours counts from your 3rd visit; ..."
        if (lj.OwnRuns == fm.Runs) return $"Against your usual here: {t5}.";
        return $"Levels/h: {levels}. T5-eq/h: {t5}.{tail}";
    }

    /// <summary>The yardstick foot, with the completion note beside it only when the unfinished crawl's Levels/h is red (the completion XP may still close the gap); on pace it stays out.</summary>
    public static string? WithCompletion(string? foot, LevelsJudge? lj, bool unfinished) =>
        unfinished && lj is { Tone: Tone.Warn } ? (foot == null ? CompletionNote : foot + " " + CompletionNote) : foot;

    /// <summary>The level footer's right side: "next 7 min", in Compact with the penalty ("· +20% XP to level"; Standard has it under the title), and the time to go from Standard up.</summary>
    public static string LevelRow(int? nextMinutes, bool percentKnown, JourneyView? journey, bool onRoute, bool compact, double? xpMultiplier)
    {
        var parts = new List<string>();
        if (nextMinutes is { } m && m < 600) parts.Add($"next {m} min");
        else if (!percentKnown) parts.Add("% after the next ding");
        if (compact && Penalty(xpMultiplier) is { } penalty) parts.Add(penalty);
        if (!compact && Eta(journey, onRoute) is { } eta) parts.Add(eta);
        return string.Join(" · ", parts);
    }

    private static string Ordinal(int n) => n switch { 1 => "1st", 2 => "2nd", 3 => "3rd", _ => n + "th" };

    /// <summary>The level row's time to go: "≈3.7 h to 50", with "on route" when the snapshot is on the routes beta's route (never the model's own long note).</summary>
    public static string? Eta(JourneyView? j, bool onRoute) =>
        j is { EtaHours: { } eta } ? $"≈{eta:0.0} h to {j.Cap}" + (onRoute ? " on route" : "") : null;

    /// <summary>Between crawls: the heading over the places to go next.</summary>
    public static string NextHeading(bool onRoute, string unit, string? penalty) =>
        onRoute ? "NEXT ON YOUR ROUTE" : $"NEXT · estimated {unit}" + (penalty != null ? $" at {penalty}" : "");
}
