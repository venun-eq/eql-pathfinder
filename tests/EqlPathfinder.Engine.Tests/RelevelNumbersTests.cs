using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// One number for one relevel, everywhere, Campaign's (docs/specs/relevels-how-it-went.md, feedback #37): the runs your ranks hold that
/// the log never saw first, then every reincarnation the log saw in Campaign's order. The engine numbers once; pages read it.
/// </summary>
public class RelevelNumbersTests
{
    private static readonly DateTime T0 = new(2026, 11, 11, 9, 0, 0);
    private static readonly IReadOnlyList<string> Pal = ["PAL", "MNK", "ENC"], Cle = ["WAR", "CLR", "ROG"], Rng = ["RNG", "DRU", "BRD"], Nec = ["NEC", "MAG", "BST"];

    private static Journey Played(string race, IReadOnlyList<string> trio, DateTime at, bool done) =>
        new(string.Join("/", trio), ClassNames.TrioKey(trio), race, at, at, at.AddHours(1), 1, done ? 50 : 20, done, 1, 1, 1, 10, 0, 0, 5, 0, [], null, null, null, []);

    // The user's Nov 11 sitting as the log has it: four reincarnations seconds apart (races at these times, each with its classes a second after),
    // Campaign's class groups differ from the trios played, and the journeys carry burst times: Iksar's 11:59:00, the other three share 12:00:00.
    private static readonly DateTime Ogre = new(2026, 11, 11, 11, 58, 15), Iksar = Ogre.AddSeconds(44), Froglok = Ogre.AddSeconds(84), Erudite = Ogre.AddSeconds(162);

    private static (CampaignView View, List<Relevel> Relevels, List<Journey> Journeys) Sitting(int ranksHeld, params Journey[] journeys)
    {
        var roster = new Roster();
        void Burst(string race, DateTime at, params string[] classes)
        {
            roster.Race(race).Seen.Add(at);
            foreach (var c in classes) { var i = roster.Class(c); i.Seen.Add(at.AddSeconds(1)); i.Level = 50; }
        }
        Burst("Ogre", Ogre, "ROG", "RNG", "WAR");
        Burst("Iksar", Iksar, "PAL", "MNK", "ENC");
        Burst("Froglok", Froglok, "CLR", "DRU", "BRD");
        Burst("Erudite", Erudite, "NEC", "MAG", "BST");
        var plan = Campaign.Preset("all");
        plan.Loadouts = Campaign.Generate(plan, new Dictionary<string, int>(), new Dictionary<string, int>());
        var races = ClassNames.Races.ToDictionary(r => r, _ => 0);
        races["Human"] = ranksHeld;
        var events = Campaign.Events(roster);
        var relevels = Relevels.Of(roster, journeys, 50);
        return (Campaign.Evaluate(plan, ClassNames.All.ToDictionary(c => c.Abbrev, _ => 0), races, events, relevels), relevels, journeys.ToList());
    }

    private static Journey[] November11() =>
    [
        Played("Iksar", Pal, new(2026, 11, 11, 11, 59, 0), true) with { Start = new(2026, 11, 11, 12, 0, 15) },
        Played("Ogre", Cle, new(2026, 11, 11, 12, 0, 0), true) with { Start = new(2026, 11, 11, 12, 0, 10) },
        Played("Froglok", Rng, new(2026, 11, 11, 12, 0, 0), true) with { Start = new(2026, 11, 11, 12, 0, 20) },
        Played("Erudite", Nec, new(2026, 11, 11, 12, 0, 0), false) with { Start = new(2026, 11, 11, 12, 0, 30) },
    ];

    private static Dictionary<string, int> ByRace(RelevelNumbers numbers, IReadOnlyList<Relevel> relevels) => relevels.ToDictionary(r => r.Race!, numbers.For);

    [Fact]
    public void TheNov11SittingReads2To5_AfterTheRunTheLogNeverSaw()
    {
        // The ranks hold five reincarnations, the log saw four: the unseen one is 1. Each journey is its race's run, not the nearest burst time.
        var (view, relevels, _) = Sitting(5, November11());
        var by = ByRace(RelevelNumbers.Of(view, relevels), relevels);
        Assert.Equal(new() { ["Ogre"] = 2, ["Iksar"] = 3, ["Froglok"] = 4, ["Erudite"] = 5 }, by);
    }

    [Fact]
    public void SettingTheCountsOnRosterMovesEveryNumberAtOnce()
    {
        var (view, relevels, _) = Sitting(8, November11());
        var by = ByRace(RelevelNumbers.Of(view, relevels), relevels);
        Assert.Equal(new() { ["Ogre"] = 5, ["Iksar"] = 6, ["Froglok"] = 7, ["Erudite"] = 8 }, by);
    }

    [Fact]
    public void NoCountsSetAndTheLogSawEveryRunNumbersFromOne()
    {
        var (view, relevels, _) = Sitting(4, November11());
        var by = ByRace(RelevelNumbers.Of(view, relevels), relevels);
        Assert.Equal(new() { ["Ogre"] = 1, ["Iksar"] = 2, ["Froglok"] = 3, ["Erudite"] = 4 }, by);
    }

    [Fact]
    public void AReincarnationPlayedOnSeveralLoadoutsKeepsOneNumberOnEachJourney()
    {
        // The Erudite burst played apart: one on its own trio, one on a loadout of two of its classes and another.
        var apart = Played("Erudite", ["NEC", "MAG", "WAR"], new(2026, 11, 11, 12, 0, 0), false) with { Start = new(2026, 11, 11, 12, 1, 0) };
        var all = November11().Concat([apart]).ToArray();
        var (view, relevels, journeys) = Sitting(5, all);
        var numbered = RelevelNumbers.Of(view, relevels).Apply(journeys, relevels);
        Assert.Equal([5, 5], numbered.Where(j => j.Race == "Erudite").Select(j => j.Number));
        Assert.Equal([2, 3, 4], numbered.Where(j => j.Race != "Erudite").Select(j => j.Number).Order());
    }

    [Fact]
    public void TheNextRunToReincarnateIsCampaignsOwnNumber()
    {
        var (view, relevels, _) = Sitting(5, November11());
        Assert.Equal(6, RelevelNumbers.Of(view, relevels).Next);
    }
}
