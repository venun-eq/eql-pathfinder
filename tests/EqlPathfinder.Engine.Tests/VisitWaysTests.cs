using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>History → Visits' Way (docs/specs/visit-ways.md): the engine says how each zone was played, the page only draws it.</summary>
public class VisitWaysTests
{
    private static string L(string hms, string body) => $"[Sun Nov 15 {hms} 2026] {body}";

    private static VisitStats Played(params string[] lines)
    {
        var s = new TrackerTests.Sink();
        var e = new PathfinderEngine("Standin", new TrackerOptions(), s);
        foreach (var l in lines) e.ProcessLine(l);
        e.Flush();
        var v = Assert.Single(s.Closed);
        return VisitStats.From(v, v.EndTime, new TrackerOptions());
    }

    [Fact]
    public void ARaidAnOpenWorldStayACompletedCrawlAndAnInstanceEachHaveTheirWay()
    {
        Assert.Equal("raid", VisitWays.Of(raid: true, openWorld: false, completed: false));
        Assert.Equal("raid", VisitWays.Of(raid: true, openWorld: false, completed: true));
        Assert.Equal("open", VisitWays.Of(raid: false, openWorld: true, completed: false));
        Assert.Equal("crawl", VisitWays.Of(raid: false, openWorld: false, completed: true));
        Assert.Equal("instance", VisitWays.Of(raid: false, openWorld: false, completed: false));
    }

    [Fact]
    public void TheRowCarriesTheWayItWasPlayed()
    {
        string[] inside = [L("10:00:00", "You have entered Nektropos Castle 4 (Refined)."), L("10:01:00", "You gain experience! (2.000%)"), L("10:01:00", "You have slain a ghoul!")];
        var left = Played([.. inside, L("11:00:00", "You have entered Nektropos Castle.")]);
        Assert.Equal("instance", left.Way);
        var done = Played([.. inside, L("10:09:00", "You have completed the Dungeon Crawl and earned reward loot!"), L("11:00:00", "You have entered Nektropos Castle.")]);
        Assert.Equal("crawl", done.Way);
    }
}
