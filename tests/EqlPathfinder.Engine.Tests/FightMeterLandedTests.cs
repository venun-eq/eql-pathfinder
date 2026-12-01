using EqlPathfinder.Engine.Combat;
using EqlPathfinder.Engine.Parsing;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// The fight meter's Landed column (docs/specs/hit-percentage.md): what share of a row's tries did damage, for you and
/// your pet. Melee by swing, nukes by mob hit or resisted, DoTs by cast. Under 20 tries a row shows its count.
/// </summary>
public class FightMeterLandedTests
{
    private static readonly DateTime T0 = new(2026, 11, 16, 20, 0, 0);

    /// <summary>Each line is "+seconds body", read through the meter's two parsers and its tracker as FightMeterService reads a log.</summary>
    private static List<Fight> Run(IEnumerable<string> lines)
    {
        var closed = new List<Fight>();
        var ctx = new FightContext();
        var tracker = new FightTracker("Venun", ctx, closed.Add);
        var parser = new LineParser("Venun", ctx.Pets, ctx.Charm);
        var last = T0;
        foreach (var l in lines)
        {
            int sp = l.IndexOf(' ');
            var line = new LogLine(T0.AddSeconds(double.Parse(l[..sp], System.Globalization.CultureInfo.InvariantCulture)), l[(sp + 1)..]);
            tracker.OnLine(line.Time);
            var e = parser.Parse(line) ?? CombatParser.Parse(line);
            if (e != null) tracker.Apply(e);
            last = line.Time;
        }
        tracker.OnLine(last.AddSeconds(FightTracker.SameNameSeconds + 1));
        tracker.CloseAll();
        return closed;
    }

    /// <summary>Bodies one second apart from <paramref name="from"/>, so they stay one fight.</summary>
    private static IEnumerable<string> Timed(int from, params IEnumerable<string>[] parts) =>
        parts.SelectMany(p => p).Select((b, i) => $"{from + i} {b}");

    private static IEnumerable<string> N(int n, string body) => Enumerable.Repeat(body, n);
    private static IEnumerable<string> One(string body) => [body];

    private static MeterView Opened(List<Fight> fights, string fighter = "Venun", string scope = "session") =>
        MeterViews.Build(new MeterFrame("Venun", null, null, false, null, T0, T0, fights, [], null), new MeterQuery(scope, "fighter", Fighter: fighter));

    private static MeterRow Row(MeterView v, string label) => Assert.Single(v.Rows, r => r.Label == label);

    [Fact]
    public void YourMissesCountOnTheRowTheirVerbNames()
    {
        var fights = Run(Timed(0,
            One("You begin casting Walking Sleep."),
            One("A gnoll resisted your Walking Sleep!"),
            N(19, "You slash a gnoll for 60 points of damage."),
            One("You try to hit a gnoll, but miss!"),
            N(18, "You kick a gnoll for 20 points of damage."),
            One("You try to kick a gnoll, but a gnoll dodges!"),
            One("You try to kick a gnoll, but miss!"),
            N(3, "You shoot a gnoll for 40 points of damage."),
            One("You try to shoot a gnoll, but miss!"),
            One("A gnoll tries to cast a spell on you, but you are protected."),
            One("You have slain a gnoll!")));
        var v = Opened(fights);
        Assert.True(v.ShowsLanded);
        Assert.Equal("95%", Row(v, "Melee").Landed);      // "hit" is the Melee row's verb, as "slash" is
        Assert.Equal("90%", Row(v, "Kick").Landed);
        Assert.Equal("18 of 20 swings landed: 1 missed, 1 dodged.", Row(v, "Kick").LandedTip);
        Assert.Equal(("3/4", true), (Row(v, "Archery").Landed, Row(v, "Archery").LandedFew));
        // A resisted spell that never did damage adds no row: the slow isn't a damage row.
        Assert.Equal(["Melee", "Kick", "Archery"], v.Rows.Select(r => r.Label));
    }

    [Fact]
    public void UnderTwentyTriesARowShowsItsCountAndFromTwentyAPercentage()
    {
        string[] hits = [.. N(17, "You slash a gnoll for 60 points of damage."), .. N(2, "You try to slash a gnoll, but miss!")];
        var few = Row(Opened(Run(Timed(0, hits, One("You have slain a gnoll!")))), "Melee");
        Assert.Equal(("17/19", true), (few.Landed, few.LandedFew));
        Assert.Equal("17 of 19 swings landed. Too few swings yet: the percentage shows from 20.", few.LandedTip);

        var enough = Row(Opened(Run(Timed(0, hits, One("You try to slash a gnoll, but miss!"), One("You have slain a gnoll!")))), "Melee");
        Assert.Equal(("85%", false), (enough.Landed, enough.LandedFew));
        Assert.Equal("17 of 20 swings landed: 3 missed.", enough.LandedTip);
    }

    [Fact]
    public void AMeleeTooltipSaysHowEachSwingThatDidntLandWasStopped()
    {
        var melee = Row(Opened(Run(Timed(0,
            N(20, "You slash a gnoll for 60 points of damage."),
            N(2, "You try to slash a gnoll, but miss!"),
            One("You try to slash a gnoll, but miss! (Riposte)"),   // your riposte, and it missed
            One("You try to slash a gnoll, but a gnoll dodges!"),
            One("You try to slash a gnoll, but a gnoll parries!"),
            One("You try to slash a gnoll, but a gnoll ripostes!"),
            One("You have slain a gnoll!")))), "Melee");
        Assert.Equal("77%", melee.Landed);
        Assert.Equal("20 of 26 swings landed: 3 missed, 1 dodged, 1 parried, 1 riposted.", melee.LandedTip);   // no blocks: left out
    }

    [Fact]
    public void ItReadsNinetyNineWhileAnythingMissedAndOneWhileAnythingLanded()
    {
        var v = Opened(Run(Timed(0,
            N(399, "You slash a gnoll for 60 points of damage."),
            One("You try to slash a gnoll, but miss!"),
            One("You kick a gnoll for 20 points of damage."),
            N(200, "You try to kick a gnoll, but miss!"),
            One("You have slain a gnoll!"))));
        Assert.Equal("99%", Row(v, "Melee").Landed);   // 99.75% would round to 100% with a miss in it
        Assert.Equal("1%", Row(v, "Kick").Landed);     // 0.5% would round to 0% with a hit in it
    }

    [Fact]
    public void ANukeLandsUnlessResistedAndAnAeNukeCountsEachMob()
    {
        var single = Timed(0, Enumerable.Range(0, 20).SelectMany(i => new[]
        {
            "You begin casting Ignite III.",
            i < 18 ? "You hit a gnoll for 100 points of fire damage by Ignite III." : "A gnoll resisted your Ignite III!",
        }));
        var ae = Timed(40,
            One("You begin casting Fire Storm."),
            One("You hit a gnoll for 80 points of fire damage by Fire Storm."),
            One("You hit a gnoll pup for 80 points of fire damage by Fire Storm."),
            One("A gnoll scout resisted your Fire Storm!"),
            One("You have slain a gnoll!"));
        var v = Opened(Run(single.Concat(ae)));
        Assert.Equal("90%", Row(v, "Ignite").Landed);
        Assert.Equal("18 of 20 casts landed: 2 resisted.", Row(v, "Ignite").LandedTip);
        Assert.Equal("2/3", Row(v, "Fire Storm").Landed);   // one cast, three mobs: each is a try
        Assert.Equal("2 of 3 casts landed. Too few casts yet: the percentage shows from 20.", Row(v, "Fire Storm").LandedTip);
    }

    [Fact]
    public void ADotLandsByTheCastAndAnInterruptOrAFizzleIsNotATry()
    {
        const string Tick = "A gnoll has taken 50 damage from your Odium X.";
        var v = Opened(Run(
        [
            "0 You slash a gnoll for 60 points of damage.",
            "1 You try to slash a gnoll, but miss!",
            "2 You begin casting Odium X.",                                  // 1: lands
            "3 " + Tick, "9 " + Tick,
            "10 You begin casting Odium X.",                                 // 2: interrupted, not a try
            "11 Your Odium X spell is interrupted.",
            "15 " + Tick,                                                    // the first cast's, still ticking
            "16 You begin casting Odium X.",                                 // 3: fizzled, not a try
            "17 Your spell fizzles!",
            "21 " + Tick,
            "22 You begin casting Odium X.",                                 // 4: lands, the concentration line changes nothing
            "23 You regain your concentration and continue your casting.",
            "27 " + Tick,
            "28 You begin casting Odium X.",                                 // 5: resisted; the tick after it is an earlier cast's
            "29 A gnoll resisted your Odium X!",
            "33 " + Tick,
            "34 You begin casting Odium X.",                                 // 6: no outcome before the next, not a try
            "35 You begin casting Odium X.",                                 // 7: lands
            "39 " + Tick,
            "40 You have slain a gnoll!",
        ]));
        var odium = Row(v, "Odium");
        Assert.Equal(("3/4", true), (odium.Landed, odium.LandedFew));
        Assert.Equal("3 of 4 casts landed. Too few casts yet: the percentage shows from 20.", odium.LandedTip);
        Assert.Equal(7, odium.Hits);   // Hits stays the ticks
    }

    [Fact]
    public void ADotCastIsResistedWhenAnyMobResistsItWhateverTicksAroundIt()
    {
        var v = Opened(Run(
        [
            "0 You slash a gnoll for 60 points of damage.",
            "0 You try to slash a gnoll, but miss!",
            "1 You begin casting Odium X.",                                   // 1: lands on the gnoll
            "3 A gnoll has taken 50 damage from your Odium X.",
            "5 You begin casting Odium X.",                                   // 2: a tick of the first, then the pup resists
            "6 A gnoll has taken 50 damage from your Odium X.",
            "7 A gnoll pup resisted your Odium X!",
            "9 A gnoll has taken 50 damage from your Odium X.",
            "11 You begin casting Odium X.",                                  // 3: the pup resists, then a tick of the first
            "12 A gnoll pup resisted your Odium X!",
            "15 A gnoll has taken 50 damage from your Odium X.",
            "17 You begin casting Odium X.",                                  // 4: an AE one: it lands on the pup, the scout resists
            "18 A gnoll pup has taken 50 damage from your Odium X.",
            "18 A gnoll scout resisted your Odium X!",
            "20 You have slain a gnoll!",
        ]));
        Assert.Equal("1/4", Row(v, "Odium").Landed);   // each cast once, across the three mobs' fights
    }

    [Fact]
    public void RowsThatCantMissAndDotsWithNoCastOfTheirOwnHaveEmptyCells()
    {
        var v = Opened(Run(Timed(0,
            N(5, "You slash a gnoll for 60 points of damage."),
            One("You try to slash a gnoll, but miss!"),
            One("You hit a gnoll for 100 points of fire damage by Ignite III."),
            One("A gnoll resisted your Ignite III!"),
            N(3, "A gnoll is burned by YOUR flames for 5 points of non-melee damage."),
            N(3, "A gnoll has taken 30 damage from your Poison Bite."),          // a weapon's proc: no cast line
            One("You begin singing Chant of Flame."),
            N(3, "A gnoll has taken 20 damage from your Chant of Flame."),       // a song is sung, not cast
            One("You have slain a gnoll!"))));
        Assert.Equal("5/6", Row(v, "Melee").Landed);
        foreach (var label in new[] { "Damage shield", "Poison Bite", "Chant of Flame" })
        {
            Assert.Equal(3, Row(v, label).Hits);
            Assert.Null(Row(v, label).Landed);
        }
    }

    [Fact]
    public void YourPetsRowAndYourPetOpenedCountItsMissesAndResists()
    {
        var fights = Run(Timed(0,
            One("Gobekar told you, 'Attacking a gnoll Master.'"),
            N(5, "You slash a gnoll for 60 points of damage."),
            One("You try to slash a gnoll, but miss!"),
            N(18, "Gobekar hits a gnoll for 20 points of damage."),
            One("Gobekar tries to hit a gnoll, but misses!"),
            One("Gobekar tries to kick a gnoll, but a gnoll dodges!"),        // a pet's kicks are its melee too
            One("Gobekar hit a gnoll for 100 points of fire damage by Burst of Flame."),
            One("A gnoll resisted Gobekar's Burst of Flame!"),
            N(2, "A gnoll has taken 30 damage from Pet Venom by Gobekar."),
            One("You have slain a gnoll!")));
        var pet = Opened(fights, "Gobekar");
        Assert.True(pet.ShowsLanded);
        Assert.Equal("90%", Row(pet, "Melee").Landed);
        Assert.Equal("1/2", Row(pet, "Burst of Flame").Landed);
        Assert.Equal(2, Row(pet, "Pet Venom").Hits);
        Assert.Null(Row(pet, "Pet Venom").Landed);   // the log doesn't say what a pet begins casting

        var mine = Row(Opened(fights), "Gobekar (pet)");
        Assert.Equal("86%", mine.Landed);   // 18 + 1 of 20 swings and 2 casts
        Assert.Equal("19 of 22 tries landed: 1 missed, 1 dodged, 1 resisted.", mine.LandedTip);
    }

    [Fact]
    public void ACharmedPetsMissesCountOnTheRowItsHitsGoTo()
    {
        var fights = Run(Timed(0,
            One("You begin casting Cajole Undead VI."),
            One("A cauldron shark told you, 'Attacking a gnoll Master.'"),
            N(3, "A cauldron shark slashes a gnoll for 20 points of damage."),
            One("A cauldron shark tries to slash a gnoll, but misses!"),
            One("You have slain a gnoll!")));
        var f = Assert.Single(fights);
        var shark = Assert.Single(f.Fighters, kv => kv.Value.Kind == "pet");
        Assert.Equal(3, shark.Value.Abilities["Melee"].Hits);
        Assert.Equal(1, shark.Value.Abilities["Melee"].Missed);
    }

    [Fact]
    public void TheLandedHeadTipSaysWhyItMayBeEmpty() =>
        Assert.Contains("chat filter", new MeterView("", 0, 0, "DPS", null, "", false, [], "", "").LandedHeadTip);

    [Fact]
    public void AGroupMembersOpenedViewHasNoLandedColumn()
    {
        var fights = Run(Timed(0,
            N(10, "You slash a gnoll for 60 points of damage."),
            One("You try to slash a gnoll, but miss!"),
            N(10, "Hellsfury slashes a gnoll for 30 points of damage."),
            One("Hellsfury tries to slash a gnoll, but misses!"),
            One("You have slain a gnoll!")));
        var hellsfury = Opened(fights, "Hellsfury");
        Assert.Equal(10, Row(hellsfury, "Melee").Hits);
        Assert.False(hellsfury.ShowsLanded);
        Assert.Null(Row(hellsfury, "Melee").Landed);
        var mine = Opened(fights);
        Assert.True(mine.ShowsLanded);
        Assert.Equal("10/11", Row(mine, "Melee").Landed);
    }

    [Fact]
    public void WhenTheSessionHasNoneOfYourMissesTheCellsStayEmpty()
    {
        // The game's chat filter can hide your misses: then nothing reads as 100%.
        var hidden = Opened(Run(Timed(0,
            N(25, "You slash a gnoll for 60 points of damage."),
            N(20, "You hit a gnoll for 100 points of fire damage by Ignite III."),
            One("You have slain a gnoll!"))));
        Assert.True(hidden.ShowsLanded);
        Assert.Equal(25, Row(hidden, "Melee").Hits);
        Assert.Null(Row(hidden, "Melee").Landed);
        Assert.Null(Row(hidden, "Ignite").Landed);

        // One miss earlier in the session is enough for melee; spells and your pet are each on their own.
        var lines = Timed(0,
                One("Gobekar told you, 'Attacking a rat Master.'"),
                One("You slash a rat for 60 points of damage."),
                One("You try to slash a rat, but miss!"),
                One("You have slain a rat!"))
            .Concat(Timed(60,
                N(20, "You slash a gnoll for 60 points of damage."),
                N(20, "You hit a gnoll for 100 points of fire damage by Ignite III."),
                N(20, "Gobekar hits a gnoll for 20 points of damage."),
                One("You have slain a gnoll!")));
        var fights = Run(lines);
        Assert.Equal(2, fights.Count);
        var thisFight = Opened(fights, scope: "fight");
        Assert.Equal("100%", Row(thisFight, "Melee").Landed);
        Assert.Equal(20, Row(thisFight, "Ignite").Hits);
        Assert.Null(Row(thisFight, "Ignite").Landed);
        Assert.Null(Row(thisFight, "Gobekar (pet)").Landed);
    }

    [Fact]
    public void WhatLandedSurvivesTheStore()
    {
        var fights = Run(Timed(0,
            N(20, "You slash a gnoll for 60 points of damage."),
            N(2, "You try to slash a gnoll, but miss!"),
            One("You try to slash a gnoll, but a gnoll blocks!"),
            One("You begin casting Odium X."),
            One("A gnoll has taken 50 damage from your Odium X."),
            One("You begin casting Ignite III."),
            One("A gnoll resisted your Ignite III!"),
            One("You hit a gnoll for 100 points of fire damage by Ignite III."),
            One("You have slain a gnoll!")));
        var path = Path.Combine(Path.GetTempPath(), "pf-fights-" + Guid.NewGuid().ToString("N") + ".db");
        try
        {
            List<Fight> back;
            using (var store = new FightStore(path))
            {
                store.Save("Venun_oggok", fights, null);
                back = store.Session("Venun_oggok", T0);
            }
            var before = Opened(fights).Rows.Select(r => (r.Label, r.Landed, r.LandedTip)).ToList();
            var after = Opened(back).Rows.Select(r => (r.Label, r.Landed, r.LandedTip)).ToList();
            Assert.Equal("20 of 23 swings landed: 2 missed, 1 blocked.", Assert.Single(before, r => r.Label == "Melee").LandedTip);
            Assert.Equal("1/1", Assert.Single(before, r => r.Label == "Odium").Landed);
            Assert.Equal(before, after);
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); foreach (var p in Directory.GetFiles(Path.GetTempPath(), Path.GetFileName(path) + "*")) File.Delete(p); }
    }

    [Fact]
    public void AFightStillOpenShowsItsLandedToo()
    {
        // The fight you're watching is the tracker's open one, cloned into the frame: a count missing from Fight.Clone fails here.
        var ctx = new FightContext();
        var tracker = new FightTracker("Venun", ctx, _ => { });
        var parser = new LineParser("Venun", ctx.Pets, ctx.Charm);
        string[] bodies =
        [
            .. N(20, "You slash a gnoll for 60 points of damage."),
            .. N(2, "You try to slash a gnoll, but a gnoll dodges!"),
            "You begin casting Odium X.",
            "A gnoll has taken 50 damage from your Odium X.",
            "You begin casting Odium X.",
            "A gnoll resisted your Odium X!",
        ];
        for (int i = 0; i < bodies.Length; i++)
        {
            var line = new LogLine(T0.AddSeconds(i), bodies[i]);
            tracker.OnLine(line.Time);
            var e = parser.Parse(line) ?? CombatParser.Parse(line);
            if (e != null) tracker.Apply(e);
        }
        var open = tracker.Open.Select(f => f.Clone()).ToList();
        Assert.Single(open);
        var v = MeterViews.Build(new MeterFrame("Venun", null, null, false, null, T0, T0, [], open, null), new MeterQuery("fight", "fighter", Fighter: "Venun"));
        Assert.Equal("20 of 22 swings landed: 2 dodged.", Row(v, "Melee").LandedTip);
        Assert.Equal("1/2", Row(v, "Odium").Landed);
    }
}
