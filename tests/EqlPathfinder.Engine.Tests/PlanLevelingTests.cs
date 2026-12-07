using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;
using static EqlPathfinder.Engine.Tests.RotationRelevelTests;
using static EqlPathfinder.Engine.Tests.TrioRelevelTests;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// docs/specs/plan-leveling-clear.md (report #45): Plan → Leveling's "Trios to level with" says where each class is now. A line stands
/// for the classes and race below the cap that last leveled on that trio, at their level now; a relevel whose climbers have since reached
/// the cap on another trio, or reincarnated, is history (History's to draw), not a trio to level with. Real log lines through the engine.
/// </summary>
public class PlanLevelingTests
{
    /// <summary>WAR, DRU, SHM, BER, PAL, ROG at 50 under a Human; then an Ogre with BRD, CLR and ENC at 1.</summary>
    private static IEnumerable<string> OgreBurst() =>
        Capped("WAR/DRU/SHM", "BER/PAL/ROG").Concat(Reincarnate(D(11, 19, 9), "Ogre", "Bard", "Cleric", "Enchanter"));

    /// <summary>The Ogre's four to 48 on BRD/CLR/ENC, then OGR and BRD to 50 on WAR/DRU/BRD, then CLR and ENC to 50 on WAR/CLR/ENC.</summary>
    private static IEnumerable<string> AllBackToFifty() =>
        OgreBurst().Concat(Crawl(D(11, 20, 10), "BRD/CLR/ENC", "Ogre", 1, 48))
            .Concat(Crawl(D(11, 20, 14), "WAR/DRU/BRD", "Ogre", 48, 50))
            .Concat(Crawl(D(11, 20, 16), "WAR/CLR/ENC", "Ogre", 48, 50));

    /// <summary>The trios Leveling lists, each as "its key · who climbs it · their level", and "now" on the trio on now.</summary>
    private static string[] Trios(IEnumerable<string> lines, string? trioOn)
    {
        var (e, v) = Play(lines);
        var facts = PlayFacts.From(v, e.State);
        var relevels = TrioRelevels.Of(facts, e.State, new TrackerOptions());
        var members = TrioRelevels.Members(facts, e.State, new TrackerOptions());
        return RelevelWords.Of(new PlanMade(1, 48, "going"), 50, trioOn, relevels, members, e.State.Roster).Trios
            .Select(l => $"{Key(l.Trio)} · {l.Climbers} {l.To}{(l.Now ? " now" : "")}").ToArray();
    }

    [Fact]
    public void ATrioLineNamesOnlyTheClassesThatLastLeveledOnItAtTheirLevelNow()
    {
        // The four climb 1→3 on BRD/CLR/ENC; then OGR and BRD go on to 5 on WAR/DRU/BRD. CLR and ENC wait at 3 where they left off.
        var lines = OgreBurst().Concat(Crawl(D(11, 19, 10), "BRD/CLR/ENC", "Ogre", 1, 3)).Concat(Crawl(D(11, 19, 12), "WAR/DRU/BRD", "Ogre", 3, 5));
        Assert.Equal([$"{Key("WAR/DRU/BRD")} · OGR, BRD 5 now", $"{Key("BRD/CLR/ENC")} · CLR, ENC 3"], Trios(lines, "WAR/DRU/BRD"));
    }

    [Fact]
    public void ATrioWhoseClimbersAllReachedTheCapSinceIsNotListed()
    {
        // BRD/CLR/ENC stopped at 48 when another trio was played, and all four reached 50 on other trios after: nothing is left to level.
        Assert.Equal([], Trios(AllBackToFifty(), null));
    }

    [Fact]
    public void AReincarnationNotLeveledSinceIsListedOnItsOwnTrioFromOne()
    {
        // Report #45: all back at 50, then a High Elf with BER, PAL and ROG, with no kill since and no loadout known. The one trio to
        // level with is the reincarnation's own, all four at 1; the old BRD/CLR/ENC stop at 48 is not.
        var lines = AllBackToFifty().Concat(Reincarnate(D(11, 21, 9), "High Elf", "Berserker", "Paladin", "Rogue"));
        Assert.Equal([$"{Key("BER/PAL/ROG")} · HIE, BER, PAL, ROG 1"], Trios(lines, null));
    }

    [Fact]
    public void ARaceLeveledOnATrioOfCappedClassesIsListedOnThatTrio()
    {
        // The High Elf earns alone on WAR/DRU/SHM, all three at 50 (rule 30): that trio levels it, so it is listed, on now; BER, PAL and ROG wait on their own trio.
        var lines = AllBackToFifty().Concat(Reincarnate(D(11, 21, 9), "High Elf", "Berserker", "Paladin", "Rogue")).Concat(Crawl(D(11, 21, 10), "WAR/DRU/SHM", "High Elf", 1, 10));
        Assert.Equal([$"{Key("WAR/DRU/SHM")} · HIE 10 now", $"{Key("BER/PAL/ROG")} · BER, PAL, ROG 1"], Trios(lines, "WAR/DRU/SHM"));
    }
}
