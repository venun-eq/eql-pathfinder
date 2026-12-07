using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Home's "Where to level" card in every state the spec lists (docs/specs/tonight-card.md), beside HomePageTests so a merge that drops one fails here.
/// Each state is the engine's own beta message with the route's legs set, then read as a player reads Home.
/// </summary>
public sealed class HomeWhereToLevelPages : IAsyncLifetime
{
    internal PageRun Played { get; private set; } = null!;
    internal PageRun ThreePlaces { get; private set; } = null!;
    internal PageRun OnePlace { get; private set; } = null!;
    internal PageRun TryAndToken { get; private set; } = null!;
    internal PageRun Partial { get; private set; } = null!;
    internal PageRun NoRoute { get; private set; } = null!;
    internal PageRun FromHere { get; private set; } = null!;
    internal PageRun OffRoute { get; private set; } = null!;
    internal PageRun OffTheBeta { get; private set; } = null!;
    internal PageRun Unplayed { get; private set; } = null!;
    internal PageRun UnplayedNoRoute { get; private set; } = null!;
    internal PageRun FirstEvening { get; private set; } = null!;
    internal PageRun AtTheCap { get; private set; } = null!;
    internal PageRun Change { get; private set; } = null!;

    internal static JsonObject Leg(string place, int from, int to, double hours, int? perLevel, bool token = false, bool @try = false) => new()
    {
        ["place"] = place,
        ["from"] = from,
        ["to"] = to,
        ["hours"] = hours,
        ["minutesPerLevel"] = perLevel,
        ["token"] = token,
        ["run"] = false,
        ["try"] = @try,
        ["know"] = null,
    };

    private static JsonObject Variant(JsonObject m, Action<JsonObject> set)
    {
        var c = (JsonObject)m.DeepClone();
        var t = c["reinc"]!["bandHome"]!["toGo"]!.AsObject();
        t.Remove("first");
        t.Remove("more");
        set(t);
        t["first"] ??= new JsonArray(t["strip"]!.AsArray().Take(2).Select(x => x!.DeepClone()).ToArray());   // the engine's first two stops, unjoined: as many as the strip here
        return c;
    }

    /// <summary>One relevel a player could have: the trio on at level 1, not played, and the route's legs as the engine gives them (a place's run is false, each with its minutes a level).</summary>
    internal static void OneRelevelAtLevelOne(JsonObject m)
    {
        var r = m["reinc"]!.AsObject();
        var on = r["homeNow"]!["now"]!.AsObject();
        string trio = r["currentTrio"]!.GetValue<string>();
        on["trio"] = trio;
        on["trioKey"] = trio;
        on["level"] = 1;
        r["currentLevel"] = 1;
        m["snapshot"]!["level"] = 1;
        var now = r["now"]!.AsObject();
        now["hours"] = 9.5;
        now["reachesTo"] = 50;
        now["strip"] = new JsonArray(Leg("Befallen D1", 1, 30, 6.0, 12), Leg("Kedge Keep D2", 30, 50, 3.5, 11));
        now["first"] = now["strip"]!.DeepClone();
    }

    public async Task InitializeAsync()
    {
        JsonObject drawn = null!;
        await RouteOneAnswerTests.WithTheReportsRelevel(async svc =>
            drawn = RoutePreviewAndUseTests.Node(await svc.Query(s => RoutePreviewAndUseTests.BetaPageData(s, new Analysis.RoutePrefs { Choice = Analysis.RoutePrefs.Balanced }))));
        var a = Variant(drawn, t =>
        {
            t["strip"] = new JsonArray(Leg("Castle of Mistmoore D0", 36, 42, 1.2, 18), Leg("Kedge Keep D2", 42, 50, 2.7, 20));
            t["hours"] = 3.9; t["noHoursFrom"] = null; t["noHoursTo"] = null;
        });
        var three = Variant(a, t => t["strip"] = new JsonArray(Leg("Castle of Mistmoore D0", 36, 42, 1.2, 18), Leg("Kedge Keep D2", 42, 46, 1.4, 20), Leg("Plane of Fear D4", 46, 50, 1.3, 20)));
        var one = Variant(a, t => { t["strip"] = new JsonArray(Leg("Kedge Keep D2", 36, 50, 2.7, 14)); t["hours"] = 2.7; });
        var tryTok = Variant(a, t => t["strip"] = new JsonArray(Leg("Lower Guk D0", 36, 40, 0.6, 18, @try: true), Leg("Kedge Keep D2", 40, 50, 2.7, 14, token: true)));
        var partial = Variant(a, t => { t["strip"] = new JsonArray(Leg("Castle of Mistmoore D0", 36, 45, 3.1, 18)); t["hours"] = 3.1; t["noHoursFrom"] = 45; t["noHoursTo"] = 50; t["reachesTo"] = 45; });
        var none = Variant(a, t => { t["strip"] = new JsonArray(); t["hours"] = 0.0; });
        var change = Variant(a, t =>
        {
            t["strip"] = new JsonArray(Leg("Castle of Mistmoore D0", 36, 46, 2.4, 14));   // the strip joins a place's difficulty change into one box
            t["first"] = new JsonArray(Leg("Castle of Mistmoore D0", 36, 42, 1.2, 12), Leg("Castle of Mistmoore D2", 42, 46, 1.2, 18));
        });
        var fromHere = (JsonObject)a.DeepClone();
        fromHere["route"]!["fromHere"] = new JsonObject { ["choice"] = "fastest", ["level"] = 41, ["words"] = "Fastest from 41" };
        var off = (JsonObject)a.DeepClone();
        off["reinc"]!["bandHome"]!["offRoute"] = new JsonObject { ["sinceLevel"] = 33, ["crawls"] = 3, ["minutes"] = 90.0, ["difficulty"] = 1, ["routeSwitchLevel"] = null, ["routeDifficulty"] = 4 };
        var offBeta = (JsonObject)a.DeepClone();
        offBeta["settings"]!["routes"] = false;
        var unplayed = (await NowStripPages.Message()).With("settings.routes", true);
        OneRelevelAtLevelOne(unplayed);
        var unplayedNone = (await NowStripPages.Message()).With("settings.routes", true);
        unplayedNone["reinc"]!["now"]!["strip"] = new JsonArray();
        unplayedNone["reinc"]!["now"]!["hours"] = null;
        var evening = (await NowStripPages.Message()).With("settings.routes", true);
        evening["reinc"]!["homeNow"]!["now"] = null; evening["reinc"]!["homeNow"]!["mode"] = "leveling";
        evening["reinc"]!["now"] = null;
        var cap = (await PageMessage.FarmingAtTheCap()).With("settings.routes", true);

        DumpForRenders(new Dictionary<string, JsonObject>
        {
            ["where-to-level"] = a,
            ["where-to-level-three"] = three,
            ["where-to-level-partial"] = partial,
            ["where-to-level-change"] = change,
            ["where-to-level-none"] = none,
            ["where-to-level-offroute"] = off,
            ["unplayed"] = unplayed,
            ["off-the-beta"] = offBeta,
            ["first-evening"] = evening,
            ["at-the-cap"] = cap
        });

        var runs = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(a), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(three), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(one), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(tryTok), PageStep.Read("shown")));
        (Played, ThreePlaces, OnePlace, TryAndToken) = (runs.Runs[0], runs.Runs[1], runs.Runs[2], runs.Runs[3]);
        runs = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(partial), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(none), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(fromHere), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(off), PageStep.Read("shown")));
        (Partial, NoRoute, FromHere, OffRoute) = (runs.Runs[0], runs.Runs[1], runs.Runs[2], runs.Runs[3]);
        runs = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(offBeta), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(unplayed), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(unplayedNone), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(evening), PageStep.Read("shown")));
        (OffTheBeta, Unplayed, UnplayedNoRoute, FirstEvening) = (runs.Runs[0], runs.Runs[1], runs.Runs[2], runs.Runs[3]);
        runs = await PageRuns.AtOnce(h => h.Run("home", PageStep.Send(cap), PageStep.Read("shown")), h => h.Run("home", PageStep.Send(change), PageStep.Read("shown")));
        (AtTheCap, Change) = (runs.Runs[0], runs.Runs[1]);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>For the designer's renders: with EQLPATHFINDER_DUMP_HOME_CARD=&lt;folder&gt; each state's message is written there (the app-screenshots skill draws them), the fixture's character named Kestrel.</summary>
    private static void DumpForRenders(Dictionary<string, JsonObject> states)
    {
        if (Environment.GetEnvironmentVariable("EQLPATHFINDER_DUMP_HOME_CARD") is not { Length: > 0 } dir) return;
        Directory.CreateDirectory(dir);
        foreach (var (name, m) in states) File.WriteAllText(Path.Combine(dir, name + ".json"), m.ToJsonString().Replace("Venun", "Kestrel"));
        File.WriteAllText(Path.Combine(dir, "standin.js"), EqlPathfinder.Engine.Pages.WindowStandIn.Script);
    }
}

public class HomeWhereToLevelPageTests(HomeWhereToLevelPages pages) : IClassFixture<HomeWhereToLevelPages>
{
    /// <summary>The hero as read, with the page's uppercase labels (CSS) put back in the words the spec uses.</summary>
    private static string Hero(PageRun r) => Regex.Replace(r.At("shown").Text("homeHero"), @"\s+", " ")
        .Replace("WHERE TO LEVEL ·", "Where to level ·").Replace("HOW IT'S GOING", "How it's going").Replace("LEVELING NOW", "Leveling now");

    /// <summary>The card's own words: before the "How it's going" half, where it has one.</summary>
    private static string Card(PageRun r) => Hero(r).Split("How it's going")[0];

    [Fact]
    public void HomeOpensOnTheFirstPlaceItsHoursAndTheHoursToTheCap()
    {
        var hero = Hero(pages.Played);
        Assert.Contains("Castle of Mistmoore D0", hero);
        Assert.Contains("to 42 · ≈ 1.2 h", hero);
        Assert.Contains("≈ 3.9 h to 50", hero);
        Assert.Contains("About 18 min a level", hero);
        Assert.Contains("Then Kedge Keep D2 to 50", hero);
        Assert.DoesNotContain("Next: ", hero);
        Assert.True(hero.IndexOf("Where to level", StringComparison.Ordinal) is >= 0 and var at && at < hero.IndexOf("How it's going", StringComparison.Ordinal), hero);   // the move first, then how it's going
    }

    [Fact]
    public void ThreePlacesAheadSayHowManyMore() => Assert.Contains("Then Kedge Keep D2 to 46, and 1 more place", Hero(pages.ThreePlaces));

    [Fact]
    public void OnePlaceToTheCapHasNoThenLine()
    {
        var card = Card(pages.OnePlace);
        Assert.Contains("Kedge Keep D2 to 50 · ≈ 2.7 h", card);
        Assert.Contains("About 14 min a level", card);
        Assert.DoesNotContain(" then ", card.Split("Your route:")[0]);   // the strip's own words: the "Your route" line below names the whole route's difficulties, and its token run now costs a stop there
    }

    [Fact]
    public void ATryAndATokenKeepTheirTagsOnTheCard()
    {
        var card = Card(pages.TryAndToken);
        Assert.Contains("Lower Guk D0 · a try", card);
        Assert.Contains("Then Kedge Keep D2 ◆ to 50", card);
    }

    [Fact]
    public void ARouteThatCoversPartOfTheWaySaysWhereTheHoursStop()
    {
        var card = Card(pages.Partial);
        Assert.Contains("≈ 3.1 h to 45", card);
        Assert.Contains("no hours yet for 45–50", card);
    }

    [Fact]
    public void AnUnplayedRelevelIsOneRelevelWithOneRunNowhereAndTheEnginesMinutesALevel()
    {
        var card = Card(pages.Unplayed);
        Assert.Contains("Befallen D1 to 30 · ≈ 6.0 h", card);
        Assert.Contains("About 12 min a level", card);
        Assert.Contains("Then Kedge Keep D2 to 50", card);
        Assert.DoesNotContain("one run at", card);
        var up = Regex.Replace(pages.Unplayed.At("shown").Text("homeUpNextCard"), @"\s+", " ");
        Assert.Contains("Finish NEC/MAG/BST", up);
        Assert.Contains("1 → 50 in ≈ 9.5 active hours", up);
    }

    [Fact]
    public void UpNextSaysWhereTheRouteReachesNotTheCapWhenItStopsShort()
    {
        var up = Regex.Replace(pages.Partial.At("shown").Text("homeUpNextCard"), @"\s+", " ");
        Assert.Contains("→ 45 in ≈ 3.1 active hours", up);
        Assert.DoesNotContain("→ 50 in ≈ 3.1", up);
    }

    [Fact]
    public void ADifficultyChangeAtOnePlaceIsTwoMovesOnTheCard()
    {
        var card = Card(pages.Change);
        Assert.Contains("Castle of Mistmoore D0 to 42 · ≈ 1.2 h", card);
        Assert.Contains("About 12 min a level", card);
        Assert.Contains("Then Castle of Mistmoore D2 to 46", card);
        Assert.Contains("Next: Castle of Mistmoore D0 until 42, then Castle of Mistmoore D2", Regex.Replace(pages.Change.At("shown").Text("homeUpNextCard"), @"\s+", " "));
    }

    [Fact]
    public void NoRouteSaysSoWithNoHoursAndTheAskLink()
    {
        var card = Card(pages.NoRoute);
        Assert.Contains("No route yet at these levels", card);
        Assert.Contains("Ask fills one in once you or players who share have played a few places here.", card);
        Assert.Contains("Ask: where to level →", card);
        Assert.DoesNotContain("≈", card);
    }

    [Fact]
    public void AFromHereRouteKeepsItsRouteLine() => Assert.Contains("this relevel only", Card(pages.FromHere));

    [Fact]
    public void TheOffRouteBannerIsGoneAndItsOfferSitsInTheCard()
    {
        var card = Card(pages.OffRoute);
        Assert.Contains("You've played D1 since 33 (1.5 h, 3 crawls).", card);
        Assert.Contains("Fastest from here", card);
        Assert.Contains("Keep my route", card);
        Assert.DoesNotContain("You've leveled at", pages.OffRoute.At("shown").Text("homeNotice"));
        Assert.DoesNotContain("You've played", Card(pages.Played));   // no offer without play off the route
    }

    [Fact]
    public void OffTheBetaHomeIsUnchanged()
    {
        var hero = Hero(pages.OffTheBeta);
        Assert.DoesNotContain("Where to level ·", hero);
        Assert.Contains("Leveling now", hero);
    }

    [Fact]
    public void ARelevelWithNoCrawlShowsTheCardFromTheRouteAnswerAndNoHowItsGoing()
    {
        var hero = Hero(pages.Unplayed);
        Assert.Contains("Where to level ·", hero);
        Assert.Contains("Befallen D1", hero);
        Assert.Contains("≈ 9.5 h to 50", hero);
        Assert.DoesNotContain("How it's going", hero);
    }

    [Fact]
    public void ARelevelWithNoCrawlAndNoRouteSaysNoRouteYet()
    {
        var hero = Hero(pages.UnplayedNoRoute);
        Assert.Contains("No route yet at these levels", hero);
        Assert.DoesNotContain("How it's going", hero);
    }

    /// <summary>A first evening, with no relevel to speak of, is today's card until slice 3 words it: never an empty "Where to level".</summary>
    [Fact]
    public void AFirstEveningKeepsTodaysCardNotAnEmptyOne()
    {
        var hero = Hero(pages.FirstEvening);
        Assert.DoesNotContain("Where to level ·", hero);
        Assert.Contains("LEVELING", hero.ToUpperInvariant());
    }

    /// <summary>At the cap (50 or above, until slice 3) Home's cards are today's: the card shows below the cap only.</summary>
    [Fact]
    public void AtTheCapHomeKeepsTodaysCard()
    {
        var hero = Hero(pages.AtTheCap);
        Assert.DoesNotContain("Where to level ·", hero);
        Assert.True(hero.Length > 40, hero);
    }
}
