using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// A relevel's stretch words, folded once in the engine by the six steps of docs/specs/relevels-how-it-went.md ("The rule"):
/// pages show <see cref="Journey.StretchWords"/> as given and never fold it.
/// </summary>
public class RelevelStretchesTests
{
    private static readonly DateTime T0 = new(2026, 11, 10, 8, 0, 0);

    private static JourneyLeg Crawl(int diff, int from, int to, string zone = "Befallen") =>
        new(zone, diff, from, to, 1, 60, to - from, 0) { Kills = 50, Finished = true };

    private static JourneyLeg Open(int from, int to) => new("Open world", null, from, to, 1, 60, to - from, 0, "open world") { Kills = 50 };

    /// <summary>A relevel that played <paramref name="legs"/>: from its first leg's level, to the cap when done, else to <paramref name="now"/>.</summary>
    private static Journey Relevel(IReadOnlyList<JourneyLeg> legs, bool done = true, int? now = null) =>
        new("WAR/CLR/ROG", "CLR/ROG/WAR", null, T0, T0, T0.AddHours(5), legs[0].LevelFrom!.Value, done ? 50 : now ?? legs[^1].LevelTo!.Value, done,
            4, 5, 3, 180, 0, 0, 30, 0, legs, null, null, null, []);

    [Fact]
    public void Step1_AnInstanceWithNoDifficultyIsSaidInstanceNotD0()
    {
        var solo = new JourneyLeg("Crushbone", null, 1, 10, 1, 60, 9, 0, "instance") { Kills = 50, Finished = true };
        Assert.Equal("instance 1–10 · D4 10–40", Relevel([solo, Crawl(4, 10, 40)], done: false, now: 40).StretchWords);
    }

    [Fact]
    public void Step1_EachLevelTakesTheWayMostOfItsXpWasEarned()
    {
        // Level 5 earned 0.3 of its bar at D4 and 0.98 at D2: D2. The open world is a way of its own.
        var legs = new List<JourneyLeg>
        {
            Open(1, 5),
            new("Befallen", 4, 5, 6, 1, 60, 0.3, 0) { Kills = 50, Finished = true },
            new("Kedge Keep", 2, 5, 20, 1, 60, 14.7, 0) { Kills = 50, Finished = true },
            Crawl(4, 20, 50),
        };
        Assert.Equal("open world 1–5 · D2 5–20 · D4 20–50", Relevel(legs).StretchWords);
    }

    [Fact]
    public void Step2_LevelsSideBySideWithTheSameWayAreOneStretch()
    {
        var legs = new List<JourneyLeg> { Crawl(4, 1, 10, "Befallen"), Crawl(4, 10, 35, "Kedge Keep"), Crawl(2, 35, 50) };
        Assert.Equal("D4 1–35 · D2 35–50", Relevel(legs).StretchWords);
    }

    [Fact]
    public void Step3_AStretchUnderThreeLevelsJoinsTheNeighbourWithMoreLevels()
    {
        // D2 22 is two levels; before it D4 has 19 levels, after it D3 has 18: it joins D4.
        Assert.Equal("D4 1–22 · D3 22–40", Relevel([Crawl(4, 1, 20), Crawl(2, 20, 22), Crawl(3, 22, 40)], done: false, now: 40).StretchWords);
        // Equal neighbours: the one before.
        Assert.Equal("D4 1–13 · D3 13–23", Relevel([Crawl(4, 1, 11), Crawl(2, 11, 13), Crawl(3, 13, 23)], done: false, now: 23).StretchWords);
        // A lone stretch of two levels stays: a relevel two levels in.
        Assert.Equal("D4 1–3", Relevel([Crawl(4, 1, 3)], done: false, now: 3).StretchWords);
    }

    [Fact]
    public void Step4_D0D1AndD2SideBySideJoinNamedByTheirLowestAndHighest()
    {
        Assert.Equal("D0–D1 1–20 · D4 20–40", Relevel([Crawl(0, 1, 10), Crawl(1, 10, 20), Crawl(4, 20, 40)], done: false, now: 40).StretchWords);
        Assert.Equal("D4 1–10 · D1–D2 10–30", Relevel([Crawl(4, 1, 10), Crawl(1, 10, 20), Crawl(2, 20, 30)], done: false, now: 30).StretchWords);
        // D0 and D3 are not side by side lows: they stay apart.
        Assert.Equal("D0 1–10 · D3 10–20", Relevel([Crawl(0, 1, 10), Crawl(3, 10, 20)], done: false, now: 20).StretchWords);
    }

    [Fact]
    public void Step5_AtMostThreeStretches_TheShortestJoinsItsLargerNeighbour()
    {
        // Four of 10 levels each: the shortest (the first of the equals) joins its only neighbour, and the two D3s are then one stretch.
        Assert.Equal("D3 1–21 · D4 21–31 · D3 31–41", Relevel([Crawl(4, 1, 11), Crawl(3, 11, 21), Crawl(4, 21, 31), Crawl(3, 31, 41)], done: false, now: 41).StretchWords);
        // Three stay as they are (the longest line the page draws).
        Assert.Equal("D0–D2 1–35 · D4 35–41 · D1 41–50", Relevel([Crawl(0, 1, 20), Crawl(2, 20, 35), Crawl(4, 35, 41), Crawl(1, 41, 50)]).StretchWords);
    }

    [Fact]
    public void Step6_TheFirstStretchStartsWhereTheLogBegan_TheLastEndsAtTheCapOrTheWholeLevelNow()
    {
        Assert.Equal("D4 12–50", Relevel([Crawl(4, 12, 50)]).StretchWords);
        // Not done, at 43.6: the whole level.
        var now = Relevel([Crawl(4, 1, 35), Crawl(2, 35, 43)], done: false, now: 43) with { Curve = [new(0, 1), new(9, 43.6)] };
        Assert.Equal("D4 1–35 · D2 35–43", now.StretchWords);
    }

    [Fact]
    public void ARelevelPlayedOnlyInTheOpenWorldReadsOpenWorld_AndOneWithNoPlayHasNoWords()
    {
        Assert.Equal("open world 1–4", Relevel([Open(1, 4)], done: false, now: 4).StretchWords);
        var none = Relevel([Crawl(4, 1, 5)]) with { Route = [] };
        Assert.Null(none.StretchWords);
    }
}
