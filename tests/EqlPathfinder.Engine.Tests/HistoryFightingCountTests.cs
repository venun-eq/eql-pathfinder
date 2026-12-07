using EqlPathfinder.Engine.Combat;
using EqlPathfinder.Engine.Parsing;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// The stored fighting seconds (<see cref="DamageTally.FightSeconds"/>) count the fight meter's way, so History's Fighting and
/// Fight DPS read what the meter's Fighting time reads for the same crawl (docs/specs/history-fighting-time.md, "The stored count").
/// Every test feeds the same log lines to the crawl tracker and to the meter, and says what the meter reads too, so the
/// reference is on the page and not only in the test's numbers.
/// </summary>
public class HistoryFightingCountTests
{
    private static readonly DateTime T0 = new(2026, 11, 15, 10, 0, 0);

    /// <summary>Within 2% of the meter's seconds on a whole crawl's lines.</summary>
    private const double Tolerance = 0.02;

    internal static (int At, string Body) L(int at, string body) => (at, body);

    internal static (int, string)[] Kill(int at, string mob) =>
        [L(at, "You gain experience! (1.000%)"), L(at, $"You have slain {mob}!")];

    internal static (int, string)[] Hits(string mob, params int[] at) =>
        [.. at.Select(s => L(s, $"You crush {mob} for 300 points of damage."))];

    private static (int, string)[] PetHits(string mob, params int[] at) =>
        [.. at.Select(s => L(s, $"Gobekar hits {mob} for 40 points of damage."))];

    /// <summary>The crawl tracker's stored fighting seconds for one crawl of these lines (zone in at 0, out 60 s after the last).</summary>
    internal static double History(params (int At, string Body)[] lines)
    {
        var all = Crawl(lines);
        var s = new TrackerTests.Sink();
        var e = new PathfinderEngine("Standin", new TrackerOptions(), s);
        foreach (var (at, body) in all)
            e.ProcessLine($"[{T0.AddSeconds(at).ToString("ddd MMM dd HH:mm:ss yyyy", System.Globalization.CultureInfo.InvariantCulture)}] {body}");
        e.Flush();
        var crawls = s.Closed.Where(v => v.Difficulty == 4 && v.Kills > 0).ToList();
        Assert.True(crawls.Count == 1, $"one crawl closed with kills; closed: {string.Join("; ", s.Closed.Select(v => $"{v.Zone} d{v.Difficulty} k{v.Kills}"))}");
        var crawl = crawls[0];
        Assert.True(crawl.Damage.Total > 0, "the tracker read the damage lines");
        return crawl.Damage.FightSeconds;
    }

    /// <summary>The meter's Fighting time for the crawl: its fights' stretches, overlapping time once (<see cref="MeterViews.CombatSeconds"/>).</summary>
    internal static double Meter(params (int At, string Body)[] lines)
    {
        var closed = new List<Fight>();
        var ctx = new FightContext();
        var tracker = new FightTracker("Standin", ctx, closed.Add);
        var parser = new LineParser("Standin", ctx.Pets);
        var last = T0;
        foreach (var (at, body) in Crawl(lines))
        {
            var line = new LogLine(T0.AddSeconds(at), body);
            tracker.OnLine(line.Time);
            var ev = parser.Parse(line) ?? CombatParser.Parse(line);
            if (ev != null) tracker.Apply(ev);
            last = line.Time;
        }
        tracker.OnLine(last.AddSeconds(FightTracker.SameNameSeconds + 1));
        return MeterViews.CombatSeconds(closed, "active");
    }

    private static (int, string)[] Crawl((int At, string Body)[] lines) =>
        [L(-60, "You have gained a level! Welcome to level 30!"), L(0, "You have entered Nektropos Castle 4 (Refined)."), .. lines.OrderBy(l => l.At), L(lines.Max(l => l.At) + 60, "You have entered Nektropos Castle."),
         L(lines.Max(l => l.At) + 60 + (int)(new TrackerOptions().ResumeMinutes + 1) * 60, "You have entered The Commonlands.")];   // past the minutes a crawl waits for you back; OrderBy is stable, so a second's lines keep their order

    [Fact]
    public void AKillEndsTheStretchSoTheWalkToTheNextMobIsNotFighting()
    {
        // A ghoul from 10 to 19, then a skeleton hit 7 s after the kill: two fights of 10 s each. Today the 7 s walk counts.
        (int, string)[] lines = [.. Hits("a ghoul", 10, 13, 16, 19), .. Kill(19, "a ghoul"),
            .. Hits("a skeleton", 26, 29, 32, 35), .. Kill(35, "a skeleton")];
        Assert.Equal(20, Meter(lines));
        Assert.Equal(20, History(lines));
    }

    [Fact]
    public void AnotherOfTheSameNameHitAfterSixSecondsIsANewFight()
    {
        // The meter joins a same-named hit only within 6 s of the death (more of them); 9 s later is the next pull.
        (int, string)[] lines = [.. Hits("a ghoul", 10, 13, 16), .. Kill(16, "a ghoul"),
            .. Hits("a ghoul", 25, 28, 31), .. Kill(31, "a ghoul")];
        Assert.Equal(14, Meter(lines));
        Assert.Equal(14, History(lines));
    }

    [Fact]
    public void TheSameNameHitWithinSixSecondsOfItsDeathIsTheSameFight()
    {
        // Two zombies fought together, you and your pet: the first dies at 48, the second is hit at 50 and dies at 55.
        // The log can't tell them apart, so the meter keeps one fight, 41 to 55, and so does History: the 2 s count.
        (int, string)[] lines = [L(40, "Gobekar told you, 'Attacking a zombie Master.'"),
            .. Hits("a zombie", 41, 45, 48), .. PetHits("a zombie", 42, 44), .. Kill(48, "a zombie"),
            .. Hits("a zombie", 50), .. PetHits("a zombie", 52, 55),
            L(55, "You gain experience! (1.000%)"), L(55, "A zombie has been slain by Gobekar!")];
        Assert.Equal(15, Meter(lines));
        Assert.Equal(15, History(lines));
    }

    [Fact]
    public void AMobsHitOnYouBeforeYourFirstIsPartOfTheFight()
    {
        // The ghoul reaches you and hits at 8; your first hit is at 10. The meter's fight starts at 8.
        (int, string)[] lines = [L(8, "A ghoul hits YOU for 40 points of damage."), .. Hits("a ghoul", 10, 13, 16, 19), .. Kill(19, "a ghoul")];
        Assert.Equal(12, Meter(lines));
        Assert.Equal(12, History(lines));
    }

    [Fact]
    public void DamageAfterTheLastKillCountsAsItsOwnStretch()
    {
        // A skeleton hit twice and left alive (you zone out): 2 s after a 10 s kill, 30 s later.
        (int, string)[] lines = [.. Hits("a ghoul", 10, 13, 16, 19), .. Kill(19, "a ghoul"), .. Hits("a skeleton", 50, 52)];
        Assert.Equal(13, Meter(lines));
        Assert.Equal(13, History(lines));
    }

    [Fact]
    public void HistorysFightingSecondsAreTheMetersFightingTimeOnACrawlsLines()
    {
        // A crawl's worth of the shapes above, in a row: a mob that hits first, the walk to a new name, two of one name with
        // the pet, the next of a name 9 s on and another 4 s after that (chain pulling), damage left after the last kill.
        (int, string)[] lines =
        [
            L(8, "A ghoul hits YOU for 40 points of damage."), .. Hits("a ghoul", 10, 13, 16, 19),
            L(15, "A ghoul hits YOU for 40 points of damage."), .. Kill(19, "a ghoul"),
            .. Hits("a skeleton", 26, 29, 32, 35), .. Kill(35, "a skeleton"),
            L(40, "Gobekar told you, 'Attacking a zombie Master.'"),
            .. Hits("a zombie", 41, 45, 48), .. PetHits("a zombie", 42, 44), .. Kill(48, "a zombie"),
            .. Hits("a zombie", 50), .. PetHits("a zombie", 52, 55),
            L(55, "You gain experience! (1.000%)"), L(55, "A zombie has been slain by Gobekar!"),
            .. Hits("a ghoul", 64, 67, 70), .. Kill(70, "a ghoul"),
            .. Hits("a ghoul", 74, 77, 80), .. Kill(80, "a ghoul"),
            .. Hits("a skeleton", 90, 92),
        ];
        double meter = Meter(lines), history = History(lines);
        Assert.InRange(history, meter * (1 - Tolerance), meter * (1 + Tolerance));
    }

    [Fact]
    public void AVisitWhoseFirstLineIsASourcelessDamageTakenStillCountsItsFighting()
    {
        (int, string)[] fight = [.. Hits("a ghoul", 12, 15, 18), .. Kill(18, "a ghoul")];
        (int, string)[] lines = [L(10, "You have taken 20 damage."), .. fight];
        Assert.True(Meter(fight) > 0);
        Assert.Equal(Meter(fight), History(lines));
    }

    [Fact]
    public void YourPetsHitOnAOneWordNameCountsWhenYourFightOfThatNameIsOpen()
    {
        // "Bob" reads as a player's name, but you hit it first, so the meter's fight of that name is open and the pet's hits carry it on.
        (int, string)[] lines = [L(5, "Gobekar told you, 'Attacking Bob Master.'"), L(10, "You crush Bob for 300 points of damage."), .. PetHits("Bob", 14, 18, 22), .. Kill(22, "Bob")];
        Assert.Equal(Meter(lines), History(lines));
        Assert.True(History(lines) >= 12);
    }
}
