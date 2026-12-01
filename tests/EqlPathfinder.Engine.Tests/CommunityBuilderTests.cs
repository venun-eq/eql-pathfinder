using EqlPathfinder.Engine.Community;
using EqlPathfinder.Engine.Sharing;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

// kunark-owned-community: the job reads each sharer's cap from the facts it already receives (OwnershipEvidence.Of and
// Expansions.CapOn, as the app does), nothing new sent. Every day is fixed: nothing here reads today's date.
public class CommunityBuilderTests
{
    static readonly DateTime Now = new(2026, 12, 15, 12, 0, 0);
    static readonly CommunityRules OnePlayer = new(MinPlayers: 1, MinCrawls: 1);

    /// <summary>A Befallen D4 crawl of <paramref name="kills"/> kills at one level. <paramref name="xp"/> is each kill's XP %: 0 is a kill with no XP line, as <c>SharePayload.KillRow</c> sends it.</summary>
    static SharedCrawl Crawl(string day, int level, double xp, int? levelEnd = null, int kills = 20) =>
        new("c" + Guid.NewGuid().ToString("N")[..8], day, 1, "crawl", "Befallen", 4, "WIZ/ENC/CLR", true, "who", "Ogre", 0, level,
            levelEnd ?? level, 1800, true, false, null,
            Enumerable.Range(0, kills).Select(i => new CompactRow(FormattableString.Invariant($"[{i * 60},{xp},0,8,{level}]"))).ToList(), [], [], [],
            new SharedDamage(1000, 900, 0, new Dictionary<string, long>(), new Dictionary<string, long> { ["Fireball"] = 1000 }), new Dictionary<string, int>(),
            new SharedLoot(new Dictionary<int, int> { [5] = 4 }, new Dictionary<int, int>(), new Dictionary<int, int>(), new Dictionary<int, int>()),
            End: 0);

    /// <summary>An open-world hunt of 20 kills at one level, its trio given (an app from after 0.9.3).</summary>
    static SharedStretch Stretch(string day, int level, double xp) =>
        new("s" + Guid.NewGuid().ToString("N")[..8], day, 2, "Lake Rathetear",
            Enumerable.Range(0, 20).Select(i => new CompactRow(FormattableString.Invariant($"[{i * 60},{xp},0,8,{level}]"))).ToList(), "WIZ/ENC/CLR", 0);

    /// <summary>Levels 45 with XP lines on 12-01: the sharer's log prints them, so a silent bar later says something.</summary>
    static SharedCrawl Leveling() => Crawl("2026-12-01", 45, 4, 45);

    /// <summary>Each band at 50 for one place, all play, with its players and crawls.</summary>
    static List<(string Band, int Players, int Crawls)> At50(CommunityFile f, string place) =>
        f.Bands.Where(b => b.Place.StartsWith(place) && !b.SincePatch && (b.Band == "50" || b.Band.StartsWith("50-")))
            .Select(b => (b.Band, b.Players, b.Crawls)).OrderBy(b => b.Band, StringComparer.Ordinal).ToList();

    [Fact]
    public void AtFiftyAfterKunarksDayEachSharerIsReadAtTheirOwnCap()
    {
        // A non-buyer: a full bar at 50 from 12-10 (20 kills with no XP line). A buyer still filling the bar to 51. One with
        // only 5 silent kills (a few grey mobs, too few to tell), and one whose log never printed an XP line: both assumed.
        var crawls = new List<PlayerCrawl>
        {
            new("nonbuyer", Leveling()), new("nonbuyer", Crawl("2026-12-10", 50, 0)),
            new("buyer", Leveling()), new("buyer", Crawl("2026-12-10", 50, 2.5)),
            new("fewkills", Leveling()), new("fewkills", Crawl("2026-12-10", 50, 0, kills: 5)),
            new("nolines", Crawl("2026-12-10", 50, 0)),
        };
        var stretches = new List<PlayerStretch> { new("nonbuyer", Stretch("2026-12-11", 50, 0)), new("buyer", Stretch("2026-12-11", 50, 2)) };
        var f = CommunityBuilder.Build(crawls, stretches, OnePlayer, Now);
        Assert.Equal([("50", 1, 1), ("50-54", 3, 3)], At50(f, "Befallen D4"));
        Assert.Equal([("50", 1, 1), ("50-54", 1, 1)], At50(f, "Lake Rathetear"));   // an older app's open-world kills at 50 read the same
    }

    [Fact]
    public void AnXpLineAt50AfterASilentRunIsNoProofOfKunark()
    {
        // kunark-evidence-relevel: a relevel back to 50 earns XP lines again until the bar is full. Only a level past 50
        // or a Kunark zone proves it, so the 12-12 crawl is still play at the old cap.
        var crawls = new List<PlayerCrawl>
        {
            new("nonbuyer", Leveling()), new("nonbuyer", Crawl("2026-12-10", 50, 0)), new("nonbuyer", Crawl("2026-12-12", 50, 3)),
        };
        Assert.Equal([("50", 1, 2)], At50(CommunityBuilder.Build(crawls, [], OnePlayer, Now), "Befallen D4"));
    }

    [Fact]
    public void ASharerWhoBuysKunarkLaterIsAtTheOldCapUntilTheirFirstLevelPast50()
    {
        // A silent bar on 12-10, then the ding to 51 on 12-14: owned from 12-14, not from the launch (Ownership.Of, the user 11-30).
        var crawls = new List<PlayerCrawl>
        {
            new("late", Leveling()), new("late", Crawl("2026-12-10", 50, 0)),
            new("late", Crawl("2026-12-14", 50, 5, levelEnd: 51)), new("late", Crawl("2026-12-14", 51, 2)),
        };
        Assert.Equal([("50", 1, 1), ("50-54", 1, 2)], At50(CommunityBuilder.Build(crawls, [], OnePlayer, Now), "Befallen D4"));
    }

    [Fact]
    public void ANonBuyersReincarnationAt50OnTheTwelfthIsAtTheirCap()
    {
        // What penalty-by-level-shared reads a reincarnation unit's level against: a non-buyer's 50 on 12-12 is a finished
        // run, a buyer's is one short of 55.
        var nonBuyer = CommunityBuilder.SharerList([Leveling(), Crawl("2026-12-10", 50, 0)], []);
        var buyer = CommunityBuilder.SharerList([Leveling(), Crawl("2026-12-10", 50, 2.5)], []);
        var twelfth = new DateTime(2026, 12, 12);
        Assert.Equal((50, 55), (Expansions.CapOn(nonBuyer, twelfth, 50), Expansions.CapOn(buyer, twelfth, 50)));
        Assert.Equal(50, Expansions.CapOn(nonBuyer, new DateTime(2026, 12, 5), 50));   // before the launch, the old cap for everyone
        // A ding row is [t, level]: a non-buyer's ding to 50 two minutes in is no level past 50 (reading its time would prove Kunark).
        var dingTo50 = CommunityBuilder.SharerList([Leveling(), Crawl("2026-12-10", 50, 0) with { Dings = [new CompactRow("[120,50]")] }], []);
        Assert.Equal(50, Expansions.CapOn(dingTo50, twelfth, 50));
    }
}
