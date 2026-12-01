using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Live;
using EqlPathfinder.Engine.Model;
using EqlPathfinder.Engine.Pages;
using EqlPathfinder.Engine.Tracking;

namespace EqlPathfinder.Engine.Tests;

/// <summary>One rank and one XP to level (docs/specs/penalty-one-answer.md).</summary>
public class PenaltyOneAnswerTests
{
    private static readonly DateTime Day = new(2026, 11, 20, 12, 0, 0);

    private static Roster TwoRanks()
    {
        var r = new Roster();
        r.Classes["WAR"] = new Incarnation { Name = "WAR", Rank = 3, Seen = [Day.AddDays(-5), Day.AddDays(-3), Day.AddDays(1)] };
        r.Classes["CLR"] = new Incarnation { Name = "CLR", Rank = 1, Seen = [Day.AddDays(-5)] };
        return r;
    }

    [Fact]
    public void TrioRankIsTheOneCount()
    {
        var r = TwoRanks();
        Assert.Equal(3, r.TrioRank(["WAR", "CLR"]));
        Assert.Equal(2, r.TrioRank(["WAR", "CLR"], Day));   // the third came after
        Assert.Equal(0, r.TrioRank(["BER"]));
        Assert.Equal(0, r.TrioRank(null));
        Assert.Equal(r.TrioRank(["WAR", "CLR"], Day), r.TrioRankAt(["WAR", "CLR"], 20, 50, Day));
    }

    /// <summary>Ask's "for N reincarnations" and its percent were two inputs: "+0% for 2 reincarnations".</summary>
    [Fact]
    public void AsksCountAndPercentAreOneAnswer()
    {
        var seg = new LevelingSegment("Befallen D4", "Befallen", 4, Day, 30, 30, 0.2, 5, 0, 0, 20, 0, 0, 2) { Trio = "A/B/C" };
        AskAnswer Ask(int rank, Func<int, int> at) => AskPage.Build(new AskQuery("level", null, null, null, null, null, null),
            new AskInputs([seg], 0, 0, new TrackerOptions(), 30, "A/B/C", rank, null, Day.AddHours(1), RankAtLevel: at));
        var drift = Ask(2, _ => 0);
        Assert.Equal(0, drift.XpExtra);
        Assert.Equal(0, drift.Rank);   // it can't say "2" beside "+0%"
        var same = Ask(2, _ => 2);
        Assert.Equal((2, 20), (same.Rank, same.XpExtra));
    }

    [Fact]
    public Task HomesPageDataCarriesTheTrioRank() => RouteOneAnswerTests.WithTheReportsRelevel(async svc =>
    {
        var data = await svc.Query(s => RoutePreviewAndUseTests.Node(RoutePreviewAndUseTests.BetaPageData(s, new RoutePrefs { Choice = RoutePrefs.Balanced })));
        var reinc = data["reinc"]!;
        var trio = reinc["currentTrio"]!.GetValue<string>().Split('/');
        int top = reinc["classes"]!.AsArray().Where(c => trio.Contains((string)c!["key"]!)).Max(c => (int)c!["rank"]!);
        Assert.True(top > 0);
        Assert.Equal(top, (int)reinc["trioRank"]!);
    });

    [Fact]
    public void CampaignXpIsTheTriosClassRank()
    {
        var plan = new CampaignPlan { Loadouts = [new CampaignLoadout { Race = "Troll", Classes = ["WAR", "CLR", "ENC"], Times = 1 }] };
        var cr = ClassNames.All.ToDictionary(c => c.Abbrev, _ => 0);
        var rr = ClassNames.Races.ToDictionary(x => x, _ => 0);
        rr["Troll"] = 2;   // the race is ahead of every class
        var run = Campaign.Evaluate(plan, cr, rr, []).Runs.First(x => x.Race == "Troll" && x.State is "next" or "planned");
        Assert.Equal(1, run.RankAfter);
        Assert.Equal(1.1, run.Xp, 6);
    }
}
