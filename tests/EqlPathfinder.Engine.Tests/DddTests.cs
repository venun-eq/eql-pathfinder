using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>The user's rule (11-16): crawls from before the DDD nerf where DDD did most of the damage count for nothing.</summary>
public class DddTests
{
    private static Visit Crawl(DateTime start, long ddd, long other)
    {
        var v = new Visit
        {
            Id = "v" + start.Ticks + ddd,
            Zone = "The Plane of Fear 4 (Refined)",
            BaseZone = "The Plane of Fear",
            Difficulty = 4,
            Start = start,
            Closed = true,
            Completed = true,
            CompletedAt = start.AddMinutes(10),
            ActiveSeconds = 600,
            Kills = 100,
            LevelStart = 47
        };
        v.Damage.Total = ddd + other;
        if (ddd > 0) v.Damage.ByAbility["Denon's Desperate Dirge"] = ddd;
        if (other > 0) v.Damage.ByAbility["melee"] = other;
        return v;
    }

    private static readonly DateTime BeforeNerf = RouteAnalysis.FarmPatch.AddDays(-5), AfterNerf = RouteAnalysis.FarmPatch.AddDays(1);

    [Fact]
    public void ADddCrawlFromBeforeTheNerfIsLeftOutOfEveryRate()
    {
        var v = Crawl(BeforeNerf, ddd: 9_000, other: 1_000);
        Assert.Equal(0.9, RouteAnalysis.DddShare(v), 3);
        Assert.True(RouteAnalysis.PreNerfDdd(v));
        Assert.False(RouteAnalysis.Usable(v, 50));
    }

    [Fact]
    public void DddAfterTheNerfCountsLikeAnyOtherSpell()
    {
        var v = Crawl(AfterNerf, ddd: 9_000, other: 1_000);
        Assert.False(RouteAnalysis.PreNerfDdd(v));
        Assert.True(RouteAnalysis.Usable(v, 50));
    }

    [Fact]
    public void ACrawlWhereDddWasASideshowStillCounts()
    {
        var v = Crawl(BeforeNerf, ddd: 3_000, other: 7_000);
        Assert.False(RouteAnalysis.PreNerfDdd(v));
        Assert.True(RouteAnalysis.Usable(v, 50));
        Assert.True(RouteAnalysis.IsDdd("Denon`s Desperate Dirge X"));
        Assert.False(RouteAnalysis.IsDdd("Denon's Disruptive Discord"));
    }

    [Fact]
    public void ACrawlThatIsPreNerfDddAndDuringABonusEventIsLeftOutOnce()
    {
        var v = Crawl(BeforeNerf, ddd: 9_000, other: 1_000);
        var state = new PathfinderEngine("Venun", new TrackerOptions(), new NullSink()).State;
        state.BonusXp.Add(new BonusXpSpan { Start = v.Start.AddMinutes(-5), End = v.Start.AddMinutes(20) });
        var (segments, ddd, _, bonus) = PlayFacts.From([v], state).Segments([], [], [], new TrackerOptions());
        Assert.Empty(segments);
        Assert.Equal(1, ddd);
        Assert.Equal(0, bonus);
    }

    private static Pages.AskAnswer Ask(Visit v, AskQuery q)
    {
        var state = new PathfinderEngine("Venun", new TrackerOptions(), new NullSink()).State;
        var outs = new List<(string, LevelingSegment)>();
        var (segments, ddd, open, bonus) = PlayFacts.From([v], state).Segments([], [], [], new TrackerOptions(), outs);
        return Pages.AskPage.Build(q, new Pages.AskInputs(segments, ddd, open, new TrackerOptions(), 47, null, 0, null, AfterNerf.AddDays(30), bonus, LeftOutSegments: outs));
    }

    [Fact]
    public void LeftOutCountsOnlyTheVisitsInTheQuestionsLevels()
    {
        var v = Crawl(BeforeNerf, ddd: 9_000, other: 1_000);   // levels from 47
        var inside = Ask(v, new AskQuery("level", 45, 50, null, null, "all", null));
        Assert.Equal(1, inside.DddLeftOut);
        Assert.Equal(1, inside.LeftOut);
        var outside = Ask(v, new AskQuery("level", 10, 20, null, null, "all", null));
        Assert.Equal(0, outside.DddLeftOut);
        Assert.Equal(0, outside.LeftOut);
    }

    [Fact]
    public void LeftOutCountsOnlyTheVisitsTheWhereFilterKeeps()
    {
        var v = Crawl(BeforeNerf, ddd: 9_000, other: 1_000);   // an instance visit
        Assert.Equal(1, Ask(v, new AskQuery("level", 45, 50, null, null, "all", null, "instances")).LeftOut);
        Assert.Equal(0, Ask(v, new AskQuery("level", 45, 50, null, null, "all", null, "open")).LeftOut);
    }

    [Fact]
    public void LeftOutOnTheFarmAnswerCountsOnlyTheVisitsAtItsLevelAndSincePatchWhenAsked()
    {
        var v = Crawl(BeforeNerf, ddd: 9_000, other: 1_000);   // levels from 47, before the patch
        Assert.Equal(0, Ask(v, new AskQuery("farm", null, null, null, 47, "patch", null)).LeftOut);   // "since the patch" reads nothing older
        Assert.Equal(1, Ask(v, new AskQuery("farm", null, null, null, 47, "all", null)).LeftOut);
        Assert.Equal(0, Ask(v, new AskQuery("farm", null, null, null, 20, "all", null)).LeftOut);
    }

    private sealed class NullSink : ITrackerSink
    {
        public void OnVisitClosed(Visit v) { }
        public void OnVisitUpdated(Visit v) { }
        public void OnKill(KillRecord k) { }
        public void OnHighTier(HighTierDrop d) { }
    }
}
