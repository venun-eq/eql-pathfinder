using System.Text.Json.Nodes;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Home at the 55 cap with the 1.0 card's data on the page (docs/specs/release-1-0.md, "The card waits for a route": past 50, nothing is drawn
/// and nothing is marked seen) and the Kunark card in its states (docs/specs/kunark-day-one-pace.md, "The hero, by state"):
/// numbers arriving, play since 50 with none yet, and nothing played past 50. Also a character at 51 with no numbers yet.
/// </summary>
public sealed class HomeCardsAtFiftyFivePages : IAsyncLifetime
{
    internal PageRun Arriving { get; private set; } = null!;
    internal PageRun Since { get; private set; } = null!;
    internal PageRun Old { get; private set; } = null!;
    internal PageRun At51 { get; private set; } = null!;
    internal PageRun At51Relevel { get; private set; } = null!;

    /// <summary>Home at 50 on 12-09 in a relevel, with <c>#homeRelease</c>'s data (routes for everyone, nothing answered) and the engine's leveling past the old cap.</summary>
    static async Task<JsonObject> Kunark(int level, bool played, bool hours)
    {
        var home = HomeReleasePages.For(KunarkPages.After(await PageMessage.FarmingAtTheCap()));
        home.With("reinc.levelCap", 55).With("reinc.currentLevel", level).With("reinc.homeNow.level", level).With("reinc.homeNow.mode", "relevel");
        home["reinc"]!["homeNow"]!["now"] = new JsonObject { ["trio"] = "MNK/PAL/SHM", ["trioKey"] = "MNK/PAL/SHM", ["race"] = "Iksar", ["number"] = 0, ["level"] = level, ["journeyIndex"] = null, ["pastCap"] = 50, ["toGo"] = 55 - level };
        home["reinc"]!["homeNow"]!["leveling"] = played ? new JsonObject
        {
            ["trioKey"] = "MNK/PAL/SHM",
            ["from"] = 50,
            ["to"] = level,
            ["activeHours"] = 0.2,
            ["levelsPerHour"] = null,
            ["noUsualFrom"] = hours ? level + 1 : 51,
            ["noUsualTo"] = 55,
            ["legs"] = new JsonArray(new JsonObject { ["place"] = "Plane of Fear D4", ["from"] = 50, ["to"] = level + 1 }),
        } : null;
        var leg = new JsonObject { ["place"] = "Plane of Fear D4", ["from"] = level, ["to"] = level + 1, ["hours"] = 0.5 };
        home["reinc"]!["now"] = hours
            ? new JsonObject { ["on"] = true, ["level"] = level, ["name"] = "Fastest", ["hours"] = 0.5, ["strip"] = new JsonArray(leg) }
            : new JsonObject { ["on"] = true, ["level"] = level, ["name"] = "Fastest", ["hours"] = null, ["strip"] = new JsonArray() };
        HomeGoalPages.Put(home, "reinc.home.route.legs", new JsonArray());
        return home;
    }

    public async Task InitializeAsync()
    {
        var at51 = HomeReleasePages.For(KunarkPages.After(await PageMessage.FarmingAtTheCap()));   // a leveling at 51 with no route past 50 (as Kunark cap's Home at 50)
        at51.With("reinc.levelCap", 55).With("reinc.currentLevel", 51).With("reinc.homeNow.level", 51).With("reinc.homeNow.mode", "leveling");
        foreach (var c in at51["reinc"]!["classes"]!.AsArray()) c!["rank"] = 2;   // as KunarkCapPageTests ranks Home at 50
        at51["reinc"]!["trioRank"] = 2;
        HomeGoalPages.Put(at51, "reinc.home.route.legs", new JsonArray());
        var arriving = await Kunark(51, played: true, hours: true);
        var since = await Kunark(51, played: true, hours: false);
        var old = await Kunark(50, played: false, hours: false);
        var noAnswer = await Kunark(51, played: true, hours: false);
        noAnswer["reinc"]!["now"] = null;
        var runs = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(arriving), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(since), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(old), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(at51), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(noAnswer), PageStep.Read("shown")));
        (Arriving, Since, Old, At51, At51Relevel) = (runs.Runs[0], runs.Runs[1], runs.Runs[2], runs.Runs[3], runs.Runs[4]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class HomeCardsAtFiftyFivePageTests(HomeCardsAtFiftyFivePages p) : IClassFixture<HomeCardsAtFiftyFivePages>
{
    static void NoOneOhCardAndNothingSeen(PageRun run)
    {
        Assert.Equal("", run.At("shown").Text("homeRelease"));   // release-1-0: past 50, no route yet, nothing is drawn...
        Assert.Empty(run.PostedAs("notice"));                    // ...and nothing is marked seen
        Assert.Equal("", run.At("shown").Text("homeNotice"));    // no beta notice with routes for everyone
    }

    [Fact]
    public void NumbersArrivingDrawsTheKunarkCardAndNotTheOneOhCard()
    {
        var hero = p.Arriving.At("shown").Text("homeHero");
        Assert.Contains("51 / 55", hero);
        Assert.Contains("since 50", hero);
        Assert.Contains("no hours yet for 52–55", hero);   // kunark-day-one-pace, "Numbers arriving"
        Assert.Contains("No usual at 52–55 yet", hero);
        Assert.DoesNotContain("New in 1.0", hero);
        NoOneOhCardAndNothingSeen(p.Arriving);
    }

    [Fact]
    public void PlayedSince50WithNoNumbersDrawsTheKunarkCardAndNotTheOneOhCard()
    {
        var hero = p.Since.At("shown").Text("homeHero");
        Assert.Contains("51 / 55", hero);
        Assert.Contains("since 50", hero);
        Assert.Contains("No usual at 51–55 yet: your play and players who share fill it in.", hero);
        Assert.Contains("51–55: no numbers yet", hero);
        Assert.DoesNotContain("Where to level ·", hero);
        NoOneOhCardAndNothingSeen(p.Since);
    }

    [Fact]
    public void NothingPlayedPast50KeepsTheOldCardWordsAndNoOneOhCard()
    {
        var hero = p.Old.At("shown").Text("homeHero");
        Assert.Contains("50 / 55", hero);
        Assert.Contains("5 levels to go", hero);   // kunark-day-one-pace, "Nothing yet": as today, no "since", no levels/h
        Assert.DoesNotContain("since 50", hero);
        Assert.DoesNotContain("levels/h", hero);
        NoOneOhCardAndNothingSeen(p.Old);
    }

    [Fact]
    public void At51WithNoNumbersYetSaysNoRouteAndShowsThePastCapChipAndNoOneOhCard()
    {
        var hero = p.At51.At("shown").Text("homeHero");
        Assert.Contains("51 / 55", hero);
        Assert.Contains("No route past 50 yet", hero);       // kunark-cap, Home after launch
        Assert.Contains("No extra XP to level past 50", hero);   // the past-cap chip
        Assert.DoesNotContain("New in 1.0", hero);
        NoOneOhCardAndNothingSeen(p.At51);
    }

    [Fact]
    public void At51InARelevelWithNoRouteAnswerAtAllDrawsNoOneOhCardToo()
    {
        Assert.Contains("51 / 55", p.At51Relevel.At("shown").Text("homeHero"));
        NoOneOhCardAndNothingSeen(p.At51Relevel);
    }
}
