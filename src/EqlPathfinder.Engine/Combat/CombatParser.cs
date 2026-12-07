using System.Globalization;
using System.Text.RegularExpressions;
using EqlPathfinder.Engine.Parsing;

namespace EqlPathfinder.Engine.Combat;

/// <summary>Someone else's hit: a group member, their pet, or a mob hitting one of them.</summary>
/// <param name="Tick">A damage-over-time tick ("X has taken N damage from <spell> by <actor>.").</param>
public sealed record OtherDamage(DateTime Time, string Actor, string Target, int Amount, string? Ability, bool Critical, bool Tick = false) : LogEvent(Time);

/// <summary>
/// Your cast stopped: "Your Odium X spell is interrupted." or "Your spell fizzles!" / "Your Odium X spell fizzles!".
/// <see cref="Spell"/> is null when the line doesn't name it (the cast last begun).
/// </summary>
public sealed record CastStopped(DateTime Time, string? Spell) : LogEvent(Time);

/// <summary>A heal. <see cref="Actor"/> is "You" for yours; <see cref="Target"/> is "you" when it landed on you.</summary>
public sealed record HealLanded(DateTime Time, string Actor, string Target, int Amount, string Ability) : LogEvent(Time);

/// <summary>A mob's spell hitting you ("a gnoll hit you for 252 points of magic damage by Shock of Spikes.").</summary>
public sealed record SpellHitYou(DateTime Time, string From, int Amount, string Ability) : LogEvent(Time);

/// <summary>
/// A swing that did no damage (a miss, dodge, parry, riposte or block) or a resisted spell: no numbers, but it shows the
/// fight is on. <see cref="Actor"/> is "You" for yours; <see cref="Target"/> is "YOU" when it was at you.
/// </summary>
public enum SwingStop { Miss, Dodge, Parry, Riposte, Block, Resist }

/// <param name="Ability">The row it counts on: the verb's skill ("Kick", "Archery", else "Melee"), or the resisted spell without its rank.</param>
/// <param name="Stop">What stopped it.</param>
public sealed record Swing(DateTime Time, string Actor, string Target, string Ability, SwingStop Stop) : LogEvent(Time);

/// <summary>
/// The fight meter's extra lines, tried only when <see cref="LineParser"/> found nothing: other fighters' damage and
/// every heal. Formats observed 2026-11 (docs/log-formats.md).
/// </summary>
public static partial class CombatParser
{
    private const StringComparison O = StringComparison.Ordinal;
    private static readonly CultureInfo CI = CultureInfo.InvariantCulture;

    /// <summary>
    /// False for a line that can't be a swing, a resist or someone's damage: the crawl's fighting clock reads only those, so
    /// the engine skips the rest (chat, heals, loot) without trying the patterns. True means "maybe": <see cref="Parse"/> decides.
    /// </summary>
    public static bool MayBeFight(string body) =>
        body.Contains(" point", O) || body.Contains(", but ", O) || body.Contains(" resist", O) || body.Contains(" has taken ", O);

    public static LogEvent? Parse(in LogLine line)
    {
        var b = line.Body;
        // Before the length guard: "Your spell fizzles!" is 19 characters. Observed: "is interrupted"; the fizzle's shape is not (docs/log-formats.md).
        if (b.StartsWith("Your ", O))
        {
            if (b == "Your spell fizzles!") return new CastStopped(line.Time, null);
            if (b == "Your spell is interrupted.") return new CastStopped(line.Time, null);
            if (b.EndsWith(" spell is interrupted.", O)) return new CastStopped(line.Time, LineParser.StripRank(b[5..^22]));
            if (b.EndsWith(" spell fizzles!", O)) return new CastStopped(line.Time, LineParser.StripRank(b[5..^15]));
        }
        if (b.Length < 20 || b.Contains(", '", O)) return null;   // chat
        if (b.Contains(" points of ", O) || b.Contains(" point of ", O))
        {
            if (b.Contains(" damage by ", O))
            {
                var m = SpellRx().Match(b);
                if (!m.Success) return null;
                string actor = LineParser.NormalizeMob(m.Groups["a"].Value), target = m.Groups["t"].Value;
                var spell = LineParser.StripRank(m.Groups["s"].Value);
                if (target is "you" or "YOU") return new SpellHitYou(line.Time, actor, Int(m), spell);
                return new OtherDamage(line.Time, actor, LineParser.NormalizeMob(target), Int(m), spell, Crit(m));
            }
            if (b.Contains(" points of damage", O) || b.Contains(" point of damage", O))
            {
                var m = MeleeRx().Match(b);
                if (!m.Success) return null;
                return new OtherDamage(line.Time, LineParser.NormalizeMob(m.Groups["a"].Value), LineParser.NormalizeMob(m.Groups["t"].Value),
                    Int(m), LineParser.MeleeSkill(m.Groups["v"].Value), Crit(m));
            }
            return null;
        }
        if (b.Contains(", but ", O))
        {
            // "You try to crush a zombie, but miss!" / "A zombie tries to hit YOU, but YOU dodge!" (not "…, but you are protected.")
            var m = SwingRx().Match(b);
            if (!m.Success) return null;
            string k = m.Groups["k"].Value;
            var stop = k.StartsWith("dodge", O) ? SwingStop.Dodge : k.StartsWith("parr", O) ? SwingStop.Parry
                : k.StartsWith("riposte", O) ? SwingStop.Riposte : k.StartsWith("block", O) ? SwingStop.Block : SwingStop.Miss;
            return new Swing(line.Time, LineParser.NormalizeMob(m.Groups["a"].Value), LineParser.NormalizeMob(m.Groups["t"].Value),
                LineParser.MeleeSkill(m.Groups["v"].Value) ?? "Melee", stop);
        }
        if (b.EndsWith('!') && b.Contains(" resist", O))
        {
            // "A gnoll resisted your Ignite!" / "A gnoll resisted Labtik's Strike III!" / "You resist a gnoll's Root!"
            var m = ResistedRx().Match(b);
            if (m.Success)
                return new Swing(line.Time, m.Groups["a"].Value == "your" ? "You" : m.Groups["a"].Value, LineParser.NormalizeMob(m.Groups["t"].Value),
                    LineParser.StripRank(m.Groups["s"].Value), SwingStop.Resist);
            m = YouResistRx().Match(b);
            return m.Success ? new Swing(line.Time, LineParser.NormalizeMob(m.Groups["a"].Value), "YOU", LineParser.StripRank(m.Groups["s"].Value), SwingStop.Resist) : null;
        }
        if (b.Contains(" healed ", O))
        {
            var m = HealRx().Match(b);
            if (!m.Success) return null;
            string actor = LineParser.NormalizeMob(m.Groups["a"].Value), target = m.Groups["t"].Value;
            if (target is "himself" or "herself" or "itself" or "yourself") target = actor;
            return new HealLanded(line.Time, actor, target, Int(m), LineParser.StripRank(m.Groups["s"].Value));
        }
        if (b.Contains(" has taken ", O))
        {
            // Someone else's damage over time: "X has taken 67 damage from Boil Blood by Hellsfury."
            var m = OtherDotRx().Match(b);
            if (m.Success)
                return new OtherDamage(line.Time, m.Groups["a"].Value, LineParser.NormalizeMob(m.Groups["t"].Value), Int(m),
                    LineParser.StripRank(m.Groups["s"].Value), Crit(m), true);
        }
        return null;
    }

    private static int Int(Match m) => int.Parse(m.Groups["n"].ValueSpan, NumberStyles.Integer, CI);

    private static bool Crit(Match m)
    {
        foreach (Capture c in m.Groups["tag"].Captures)
            if (c.Value.Contains("Critical", O)) return true;
        return false;
    }

    [GeneratedRegex(@"^(?<a>.+?) (?<v>hits?|punch(?:es)?|bash(?:es)?|bites?|cleaves?|slash(?:es)?|kicks?|strikes?|claws?|crush(?:es)?|pierces?|slices?|backstabs?|frenzies(?= on)|reaves?|shoots?|smites?|smash(?:es)?|mauls?|gores?|stings?|slams?|rends?)(?:(?<=frenzies) on)? (?<t>.+?) for (?<n>\d+) points? of damage\.(?: \((?<tag>[^)]+)\))*$", RegexOptions.CultureInvariant)]
    private static partial Regex MeleeRx();

    [GeneratedRegex(@"^(?<a>.+?) hits? (?<t>.+?) for (?<n>\d+) points? of [a-z]+ damage by (?<s>.+?)\.(?: \((?<tag>[^)]+)\))*$", RegexOptions.CultureInvariant)]
    private static partial Regex SpellRx();

    [GeneratedRegex(@"^(?<a>.+?) healed (?<t>.+?)(?: over time)? for (?<n>\d+)(?: \(\d+\))? hit points by (?<s>.+?)\.(?: \((?<tag>[^)]+)\))*$", RegexOptions.CultureInvariant)]
    private static partial Regex HealRx();

    [GeneratedRegex(@"^(?<t>.+?) has taken (?<n>\d+) damage from (?<s>.+?) by (?<a>[A-Z][a-z]+)\.(?: \((?<tag>[^)]+)\))*$", RegexOptions.CultureInvariant)]
    private static partial Regex OtherDotRx();

    [GeneratedRegex(@"^(?<a>.+?) tr(?:y|ies) to (?<v>[a-z]+) (?:on )?(?<t>.+?), but (?:miss|.+ (?<k>dodges?|parr(?:y|ies)|ripostes?|blocks?)!)", RegexOptions.CultureInvariant)]
    private static partial Regex SwingRx();

    [GeneratedRegex(@"^(?<t>.+?) resisted (?:(?<a>your)|(?<a>[A-Z][a-z]+)'s) (?<s>.+)!$", RegexOptions.CultureInvariant)]
    private static partial Regex ResistedRx();

    [GeneratedRegex(@"^You resist (?<a>.+?)'s (?<s>.+)!$", RegexOptions.CultureInvariant)]
    private static partial Regex YouResistRx();
}
