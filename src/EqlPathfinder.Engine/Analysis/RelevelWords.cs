using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Analysis;

/// <summary>Plan's count of reincarnations made. State: "none" (nothing made), "going" (some made, more to make), "allMade" (all made, classes below the cap) or "done".</summary>
public sealed record PlanMade(int Made, int Of, string State);

/// <summary>A member of a plan reincarnation and its level now: the race by its abbreviation, the classes by theirs.</summary>
public sealed record MemberLevel(string Member, int Level);

/// <summary>The trio on now: the classes climbing as History's row names them ("HUM, BRD, SHM"), and the line for classes at their level that wait for it (null: none).</summary>
public sealed record ClimbNow(string Trio, string Name, string? Helping);

/// <summary>A class below the cap: its level, and the trio it last earned XP on and when, as whole days before now (null: not leveled since it reincarnated).</summary>
public sealed record ClassBelow(string Class, int Level, string? LastTrio, DateTime? LastEarned, int? DaysAgo = null);

/// <summary>The one class whose rank the log can't pin and that the penalty shown follows: "Is it at 3/3?", with the rank the log has for it and the count each answer says (<see cref="Roster.Answer"/>: the page posts one of them).</summary>
public sealed record RankAsk(string Class, int Counted, int Yes, int No);

/// <summary>A trio that levels a class below the cap: the classes and race on it by name, their lowest level now (<c>From</c> and <c>To</c> both), and whether it is the trio on now.</summary>
public sealed record TrioLine(string Trio, string Climbers, int From, int To, bool Now);

/// <summary>
/// What Plan's two parts and Home's words draw (docs/specs/relevel-words.md, part 1): each answer worked out here, once. <c>NextUnsure</c> is the next
/// reincarnation's class the log can't pin and <c>NextAltRank</c> the rank that reincarnation would be if it were at 3/3 (both null when the answer moves nothing);
/// <c>TrioKnown</c>: the loadout's classes are known.
/// </summary>
public sealed record RelevelWordsData(PlanMade Plan, ClimbNow? Now, IReadOnlyList<ClassBelow> Below, RankAsk? Ask, bool Approx, IReadOnlyList<TrioLine> Trios, string? NextUnsure = null, int? NextAltRank = null, bool TrioKnown = false);

public static class RelevelWords
{
    /// <summary>The game's Reincarnation tab writes a race by these three letters (the page's old copy of this list stays for the old words).</summary>
    private static readonly Dictionary<string, string> RaceCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Human"] = "HUM",
        ["Barbarian"] = "BAR",
        ["Erudite"] = "ERU",
        ["Wood Elf"] = "ELF",
        ["High Elf"] = "HIE",
        ["Dark Elf"] = "DEF",
        ["Half Elf"] = "HEF",
        ["Dwarf"] = "DWF",
        ["Troll"] = "TRL",
        ["Ogre"] = "OGR",
        ["Halfling"] = "HFL",
        ["Gnome"] = "GNM",
        ["Iksar"] = "IKS",
        ["Kerran"] = "KRN",
        ["Froglok"] = "FRG",
        ["Half Dark Elf"] = "HDE",
    };

    public static string RaceCode(string race) => RaceCodes.GetValueOrDefault(race.Trim(), race.Trim().Length > 3 ? race.Trim()[..3].ToUpperInvariant() : race.Trim().ToUpperInvariant());

    /// <summary>
    /// The reincarnations made: the ones played before the plan, and the plan's own that are reincarnated (leveling or done). Between two reincarnations
    /// at the cap it is one lower than the old "run 14": the 14th isn't made yet (rule 5).
    /// </summary>
    public static PlanMade Made(int before, int done, int planRuns, int leveling)
    {
        int made = before + done, of = before + planRuns;
        return new(made, of, made == 0 ? "none" : made >= of ? (leveling > 0 ? "allMade" : "done") : "going");
    }

    /// <summary>A reincarnation's race and classes with the level each is at now: the race first, a member the log never placed left out.</summary>
    public static IReadOnlyList<MemberLevel> MembersOf(string race, IReadOnlyList<string> classes, IReadOnlyList<MemberState> members)
    {
        var list = new List<MemberLevel>();
        if (members.FirstOrDefault(m => m.IsRace && string.Equals(m.Member, race, StringComparison.OrdinalIgnoreCase)) is { Level: { } rl }) list.Add(new(RaceCode(race), rl));
        foreach (var c in classes)
            if (members.FirstOrDefault(m => !m.IsRace && string.Equals(m.Member, c, StringComparison.OrdinalIgnoreCase)) is { Level: { } l }) list.Add(new(c, l));
        return list;
    }

    /// <summary>
    /// What each plan row carries for the page's words: a leveling row's members with their levels, and on every row not made yet whether its XP
    /// to level is "about" (the penalty follows a class the log can't pin, and no class beside it settles the number).
    /// </summary>
    public static IReadOnlyList<CampaignRun> Annotate(IReadOnlyList<CampaignRun> runs, IReadOnlyList<MemberState> members, Roster roster) =>
        runs.Select(r => r.State == "done" ? r : r with
        {
            Members = r.State == "leveling" ? MembersOf(r.Race, r.Classes, members) : null,
            XpUnsure = !roster.TrioRankSure(r.Classes),
        }).ToList();

    public static RelevelWordsData Of(PlanMade plan, int cap, string? trio, IReadOnlyList<TrioRelevel> relevels, IReadOnlyList<MemberState> members, Roster roster,
        IReadOnlyList<string>? nextClasses = null, DateTime? now = null, int? nextRankAfter = null)
    {
        var classes = trio?.Split('/') ?? [];
        string? key = trio == null ? null : ClassNames.TrioKey(trio);
        var (unsure, alt) = NextAlternative(nextClasses, nextRankAfter, roster, now ?? default);
        return new(plan, Now(key, relevels, cap), Below(classes, trio != null, members, cap, now), Ask(classes, roster, now ?? default), classes.Length > 0 && !roster.TrioRankSure(classes), Trios(relevels, members, key, cap),
            unsure, alt, trio != null);
    }

    /// <summary>
    /// The next reincarnation's first unsure class, and the rank it would be at if that class were at 3/3 (<see cref="Roster.Answer"/>'s Yes, then the other classes
    /// as they stand, plus the one the reincarnation adds). Both null when no class is unsure or the answer leaves the rank after as it is.
    /// </summary>
    private static (string? Unsure, int? Alt) NextAlternative(IReadOnlyList<string>? next, int? rankAfter, Roster roster, DateTime asOf)
    {
        if (next is not { Count: > 0 } || roster.TrioRankSure(next)) return (null, null);
        var unsure = next.FirstOrDefault(c => roster.Classes.GetValueOrDefault(c) is { Sure: false });
        if (unsure == null) return (null, null);
        int yes = roster.Answer(roster.Classes[unsure], true, asOf).Count;
        int alt = Math.Max(yes, next.Where(c => c != unsure).Select(c => roster.Classes.GetValueOrDefault(c)?.Rank ?? 0).DefaultIfEmpty(0).Max()) + 1;
        return rankAfter is { } r && alt <= r ? (null, null) : (unsure, alt);
    }

    private static string Name(TrioRelevel r) =>
        string.Join(", ", r.Climbers.OrderBy(c => c.IsRace ? 0 : 1).ThenBy(c => c.Member, StringComparer.Ordinal).Select(c => c.IsRace ? RaceCode(c.Member) : c.Member));

    /// <summary>The trio on now: the latest relevel for its key, while one of its climbers is below the cap. Null with no loadout known or none started.</summary>
    private static ClimbNow? Now(string? key, IReadOnlyList<TrioRelevel> relevels, int cap)
    {
        if (key == null || relevels.LastOrDefault(r => r.TrioKey == key) is not { Done: false } r) return null;
        var helping = r.Helping.OrderBy(w => w.Member, StringComparer.Ordinal).ToList();
        var climber = r.Climbers.OrderBy(c => c.IsRace ? 1 : 0).ThenBy(c => c.Member, StringComparer.Ordinal).FirstOrDefault();
        string? line = helping.Count == 0 || climber == null ? null
            : helping.Count == 1 ? $"{helping[0].Member} {helping[0].At} helps: it levels again once {(climber.IsRace ? RaceCode(climber.Member) : climber.Member)} reaches {helping[0].At}."
            : $"{List(helping.Select(w => $"{w.Member} {w.At}"))} help: they level again as {(climber.IsRace ? RaceCode(climber.Member) : climber.Member)} reaches them.";
        return new ClimbNow(r.Trio, Name(r), line);
    }

    private static string List(IEnumerable<string> items)
    {
        var l = items.ToList();
        return l.Count < 2 ? string.Concat(l) : string.Join(", ", l[..^1]) + " and " + l[^1];
    }

    /// <summary>Classes below the cap and not on the loadout, the latest leveled first; with no loadout known, every class below the cap.</summary>
    private static IReadOnlyList<ClassBelow> Below(string[] on, bool known, IReadOnlyList<MemberState> members, int cap, DateTime? now) =>
        members.Where(m => !m.IsRace && m.Level is { } l && l < cap && !(known && on.Contains(m.Member, StringComparer.OrdinalIgnoreCase)))
            .OrderByDescending(m => m.LastEarned ?? DateTime.MinValue).ThenBy(m => m.Member, StringComparer.Ordinal)
            .Select(m => new ClassBelow(m.Member, m.Level!.Value, m.LastTrio, m.LastEarned, now is { } at && m.LastEarned is { } e ? Math.Max(0, (int)Math.Floor((at - e).TotalDays)) : null)).ToList();

    /// <summary>
    /// The first class of the trio whose rank the log can't pin, while the penalty shown follows it. A class at rank 0 is asked too, once the log has seen a
    /// reincarnation of any class (it could be at 3/3 already); with none seen (new to the app, old to the game) the counts nudge asks, not a question per class.
    /// </summary>
    private static RankAsk? Ask(string[] classes, Roster roster, DateTime asOf)
    {
        if (classes.Length == 0 || roster.TrioRankSure(classes)) return null;
        bool logSaw = roster.Classes.Values.Any(i => i.Seen.Count > 0 || i.LoggedRank > 0);
        foreach (var c in classes.Order(StringComparer.Ordinal))
            if (roster.Classes.GetValueOrDefault(c) is { Sure: false } i && (i.Rank > 0 || logSaw))
                return new RankAsk(c, i.Rank, roster.Answer(i, true, asOf).Count, roster.Answer(i, false, asOf).Count);
        return null;
    }

    /// <summary>The trio a reincarnation was made with: the three classes that reincarnated at that moment (null when they aren't three).</summary>
    internal static string? OwnTrioKey(IReadOnlyList<MemberState> members, DateTime? at)
    {
        if (at == null) return null;
        var cs = members.Where(m => !m.IsRace && m.Reincarnated == at).Select(m => m.Member).ToList();
        return cs.Count == 3 ? ClassNames.TrioKey(string.Join("/", cs)) : null;
    }

    /// <summary>The trio a member levels on by default: the one it last earned on, else its reincarnation's own.</summary>
    internal static string? DefaultTrio(IReadOnlyList<MemberState> members, MemberState m) => m.LastTrio ?? OwnTrioKey(members, m.Reincarnated);

    /// <summary>
    /// The trios that level a class below the cap, each line the classes (and the race) that last earned on that trio, at their level now: a class
    /// not leveled since it reincarnated sits on its reincarnation's own three classes. The trio on now first, then a reincarnation's own, then the
    /// rest by when they last earned, newest first (docs/specs/plan-leveling-clear.md).
    /// </summary>
    private static IReadOnlyList<TrioLine> Trios(IReadOnlyList<TrioRelevel> relevels, IReadOnlyList<MemberState> members, string? key, int cap)
    {
        string? OwnKey(DateTime? at) => OwnTrioKey(members, at);
        var groups = new Dictionary<string, (List<MemberState> Who, bool Own, DateTime When)>();
        foreach (var m in members.Where(m => !m.IsRace && m.Level is { } l && l < cap))
        {
            string? g = m.LastTrio ?? OwnKey(m.Reincarnated);
            if (g == null) continue;
            var when = m.LastEarned ?? m.Reincarnated ?? DateTime.MinValue;
            if (groups.TryGetValue(g, out var cur)) { cur.Who.Add(m); groups[g] = (cur.Who, cur.Own || m.LastTrio == null, when > cur.When ? when : cur.When); }
            else groups[g] = ([m], m.LastTrio == null, when);
        }
        // The race joins the classes on the trio it last earned on, or stands alone there: leveled on a trio of capped classes, that trio levels it.
        foreach (var r in members.Where(m => m.IsRace && m.Level is { } l && l < cap))
            if ((r.LastTrio ?? OwnKey(r.Reincarnated)) is { } g)
            {
                if (groups.TryGetValue(g, out var cur)) cur.Who.Add(r);
                else groups[g] = ([r], r.LastTrio == null, r.LastEarned ?? r.Reincarnated ?? DateTime.MinValue);
            }
        return groups.OrderByDescending(x => x.Key == key).ThenByDescending(x => x.Value.Own).ThenByDescending(x => x.Value.When)
            .Select(x =>
            {
                var who = x.Value.Who.OrderBy(m => m.IsRace ? 0 : 1).ThenBy(m => m.Member, StringComparer.Ordinal).ToList();
                int at = who.Min(m => m.Level!.Value);
                return new TrioLine(relevels.LastOrDefault(r => r.TrioKey == x.Key)?.Trio ?? x.Key, string.Join(", ", who.Select(m => m.IsRace ? RaceCode(m.Member) : m.Member)), at, at, x.Key == key);
            }).ToList();
    }
}
