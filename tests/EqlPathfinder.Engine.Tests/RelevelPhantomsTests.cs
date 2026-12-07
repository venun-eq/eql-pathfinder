using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Home and History show only what you played (docs/specs/relevel-phantoms.md). The demo log of 12-01, cut to what matters:
/// an Ogre reincarnates into High Elf PAL/ROG/BER at 02:45:31, crawls 1→15 with no /who, and the first /who comes at 15:24.
/// The crawls before it cast a few spells PAL/ROG/BER can't (Strike, Bramblecoat), and the spell check swapped them to
/// PAL/RNG/MNK Ogre, an old loadout a /who once showed: a relevel nobody reincarnated into.
/// </summary>
public sealed class RelevelPhantomsTests
{
    static readonly DateTime Day = new(2026, 12, 1);
    static readonly DateTime Reincarnated = Day.AddHours(2).AddMinutes(45).AddSeconds(31);
    static int _id;

    /// <summary>The spells as the game's table gives them, cut to the casts that matter here.</summary>
    static readonly Dictionary<string, int> Spells = new()
    {
        ["Strike"] = TrioInference.Mask("MNK"),
        ["Bramblecoat"] = TrioInference.Mask("RNG/DRU"),
        ["Thrash"] = TrioInference.Mask("WAR/MNK/BER"),
        ["Starfire"] = TrioInference.Mask("DRU"),
    };

    static Visit V(DateTime start, int from, int to, string? trio, string? race, bool who, bool openWorld = false,
        params (string Spell, int Casts)[] casts) => new()
        {
            Id = $"p-{++_id}",
            Zone = openWorld ? "West Commonlands" : "Befallen 1 (Awakened)",
            BaseZone = openWorld ? "West Commonlands" : "Befallen",
            Difficulty = openWorld ? null : 1,
            OpenWorld = openWorld,
            Start = start,
            ActiveSeconds = 600,
            Closed = true,
            Completed = !openWorld,
            Trio = trio,
            TrioConfirmed = who,
            Race = race,
            LevelStart = from,
            LevelEnd = to,
            Kills = 60,
            Casts = casts.ToDictionary(c => c.Spell, c => c.Casts),
        };

    static DateTime At(int h, int m) => Day.AddHours(h).AddMinutes(m);

    /// <summary>
    /// The roster: PAL/RNG/MNK Ogre long ago, WAR/DRU/BRD Ogre after it (played to 50 this morning), then High Elf PAL/ROG/BER
    /// at 02:45:31. The visits: a /who on PAL/RNG/MNK once, the WAR/DRU/BRD crawls, then the relevel's.
    /// </summary>
    static (EngineState State, List<Visit> Visits, List<Visit> Relevel) DemoLog()
    {
        var r = new Roster();
        void Reinc(DateTime t, string race, string[] classes, int level)
        {
            r.Race(race).Seen.Add(t);
            foreach (var c in classes) { var i = r.Class(c); i.Seen.Add(t.AddSeconds(1)); i.Level = level; }
        }
        Reinc(Day.AddDays(-20), "Ogre", ["PAL", "RNG", "MNK"], 50);
        Reinc(Day.AddDays(-10), "Ogre", ["WAR", "DRU", "BRD"], 50);
        Reinc(Reincarnated.AddSeconds(-1), "High Elf", ["PAL", "ROG", "BER"], 18);

        var before = new List<Visit>
        {
            V(Day.AddDays(-15), 30, 33, "PAL/RNG/MNK", "Ogre", who: true, casts: ("Strike", 4)),
            V(Day.AddDays(-2), 30, 33, "WAR/DRU/BRD", "Ogre", who: true, casts: ("Starfire", 30)),
            V(At(2, 4), 48, 49, "WAR/DRU/BRD", "Ogre", who: false, casts: ("Starfire", 48)),
        };
        var relevel = new List<Visit>
        {
            V(At(14, 24), 1, 5, null, null, who: false, casts: [("Thrash", 2), ("Strike", 1)]),
            V(At(14, 34), 5, 7, null, null, who: false, casts: [("Strike", 3), ("Bramblecoat", 2)]),
            V(At(14, 41), 7, 7, null, null, who: false, openWorld: true),
            V(At(14, 46), 7, 12, null, null, who: false),
            V(At(15, 1), 12, 15, null, null, who: false, casts: ("Thrash", 2)),
            V(At(15, 24), 15, 17, "PAL/ROG/BER", "High Elf", who: true, casts: ("Thrash", 2)),
            V(At(15, 35), 17, 18, "PAL/ROG/BER", "High Elf", who: false),
        };
        return (new EngineState { Roster = r }, [.. before, .. relevel], relevel);
    }

    [Fact]
    public void CrawlsBeforeTheFirstWhoBelongToTheReincarnatedTrio()
    {
        var (state, visits, relevel) = DemoLog();
        var facts = PlayFacts.From(visits, state, Spells);
        Assert.All(relevel, v => Assert.Equal(("PAL/ROG/BER", "High Elf"), facts.Pairs[v.Id]));
    }

    [Fact]
    public void AParkedRelevelIsOneTheLogSaw()
    {
        var (state, visits, _) = DemoLog();
        var o = new TrackerOptions();
        var journeys = Journeys.Build(visits, state, o, null, Spells);
        Assert.DoesNotContain(journeys, j => j.Reincarnated >= Reincarnated && j.TrioKey != ClassNames.TrioKey("PAL/ROG/BER"));
        var home = HomeState.Of(18, "PAL/ROG/BER", "High Elf", 50, state.Roster, journeys, []);
        Assert.Equal("PAL/ROG/BER", home.Now?.Trio);
        Assert.Empty(home.Parked);
    }

    [Fact]
    public void TheRelevelOnNowRunsFromItsFirstLevel()
    {
        var (state, visits, relevel) = DemoLog();
        var journeys = Journeys.Build(visits, state, new TrackerOptions(), null, Spells);
        var on = Assert.Single(journeys, j => j.TrioKey == ClassNames.TrioKey("PAL/ROG/BER"));
        Assert.Equal((1, 18), (on.LevelFrom, on.LevelNow));
        Assert.Equal(relevel.Select(v => v.Id), on.CrawlIds);
    }

    /// <summary>
    /// N2 (the demo log of 11-24): a 49→50 crawl with no /who that cast only wizard spells, between PAL/WIZ/BER's end and
    /// RNG/ENC/BST's start at 1. The spells name one class, so the guess ("partial") took BRD/WIZ/ENC, an old loadout that
    /// shares ENC with the next /who, and it became a finished relevel of 0.17 h: the "best" every pace compares with.
    /// </summary>
    [Fact]
    public void ALoadoutGuessedFromSpellsMakesNoRelevel()
    {
        var r = new Roster();
        void Reinc(DateTime t, string race, string[] classes, int level)
        {
            r.Race(race).Seen.Add(t);
            foreach (var c in classes) { var i = r.Class(c); i.Seen.Add(t.AddSeconds(1)); i.Level = level; }
        }
        Reinc(Day.AddDays(-30), "Half Dark Elf", ["BRD", "WIZ", "ENC"], 50);
        Reinc(Day.AddDays(-2), "Erudite", ["PAL", "WIZ", "BER"], 50);
        Reinc(Day.AddHours(3), "Iksar", ["RNG", "ENC", "BST"], 4);
        var spells = new Dictionary<string, int> { ["Conflagration"] = TrioInference.Mask("WIZ"), ["Frost Storm"] = TrioInference.Mask("WIZ") };
        var guessed = V(Day.AddHours(2), 49, 50, null, null, who: false, casts: [("Conflagration", 50), ("Frost Storm", 19)]);
        var visits = new List<Visit>
        {
            V(Day.AddDays(-29), 20, 22, "BRD/WIZ/ENC", "Half Dark Elf", who: true),
            V(Day.AddDays(-1), 47, 49, "PAL/WIZ/BER", "Erudite", who: true, casts: ("Conflagration", 30)),
            guessed,
            V(Day.AddHours(4), 1, 4, "RNG/ENC/BST", "Iksar", who: true),
        };
        var journeys = Journeys.Build(visits, new EngineState { Roster = r }, new TrackerOptions(), null, spells);
        Assert.DoesNotContain(journeys, j => j.CrawlIds.Contains(guessed.Id) && j.TrioKey != ClassNames.TrioKey("PAL/WIZ/BER"));
        // Leaving the guessed crawl out doesn't cost the relevel its ding: it still reached 50.
        var palWizBer = Assert.Single(journeys, j => j.TrioKey == ClassNames.TrioKey("PAL/WIZ/BER"));
        Assert.True(palWizBer.Done);
        Assert.Equal(50, palWizBer.LevelNow);
    }
}
