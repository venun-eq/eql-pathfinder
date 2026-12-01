using System.Text.Json.Nodes;
using EqlPathfinder.Engine.Analysis;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// The fixture's page data with the route in force (none saved: neverChose) and the usage notice seen, for Ask's From and
/// To, Settings' How you level and Home's beta notice (docs/specs/routes-shape-settings.md). F is the route's own from
/// (the level you are at), C its to (the cap). The window's half is RouteRangeTests.
/// </summary>
internal sealed record RouteRangeData(JsonObject Data, JsonObject First, int F, int C, string Saved)
{
    public static async Task<RouteRangeData> Load()
    {
        var data = (await PageMessage.WithRoute()).With("settings.noticesSeen", new JsonArray("usage-counts"));
        var route = (JsonObject)data["route"]!;
        int f = (int)route["from"]!, c = (int)route["to"]!;
        Assert.True(f > 1 && f < c - 2, $"the fixture's route runs from a level below the cap ({f}–{c})");
        Assert.True((bool)route["neverChose"]! && ((JsonArray)route["pins"]!).Count == 0 && (bool)route["token"]!["fit"]!, "the fixture has nothing saved");
        return new(data, await PageMessage.Answer(PageMessage.LevelFromHere), f, c, (string)route["choice"]!);
    }

    /// <summary>A copy of the page data, to set a few values on with <c>With</c>.</summary>
    public JsonObject Copy() => (JsonObject)Data.DeepClone();

    /// <summary>The key askroute.js makes for a draft over a moved range: the entry as JSON, then the range (the spec's "For the architect").</summary>
    public static string Key(string choice, int from, int to) =>
        $"{{\"choice\":\"{choice}\",\"switchLevel\":null,\"pins\":[],\"fitToken\":true,\"try\":true,\"from\":{from},\"to\":{to}}}";

    /// <summary>The window's answer to a preview over a range: the route in force with that choice and range, or null (refused).</summary>
    public JsonObject Answer(string choice, int from, int to, bool refused = false) => new()
    {
        ["kind"] = "routePreview",
        ["route"] = refused ? null : ((JsonObject)Data["route"]!.DeepClone()).With("choice", choice).With("from", from).With("to", to),
        ["key"] = Key(choice, from, to),
    };
}

internal static class RouteRangeText
{
    /// <summary>The text with no white space, so a stepper reads "from−35+to−50+" however its parts are laid out.</summary>
    public static string Squash(this string s) => string.Concat(s.Where(ch => !char.IsWhiteSpace(ch)));
    public static List<JsonObject> Setting(this PageRun run, string key) => run.PostedAs("setting").Where(s => (string?)s["key"] == key).ToList();
}

/// <summary>Ask's Your route, five runs: a range moved, picked on, used and left; a ding then a refused range; at the cap; To onto From; Kunark.</summary>
public sealed class RouteRangePages : IAsyncLifetime
{
    internal const string ToLower = "#askBody button[aria-label=\"To one level lower\"]";
    internal const string ToHigher = "#askBody button[aria-label=\"To one level higher\"]";
    internal const string FromLower = "#askBody button[aria-label=\"From one level lower\"]";

    internal RouteRangeData D { get; private set; } = null!;
    /// <summary>A choice that isn't the saved one, to pick while the range is moved, and its name on the cards.</summary>
    internal string Pick => D.Saved == RoutePrefs.Fastest ? RoutePrefs.MostMotes : RoutePrefs.Fastest;
    internal string PickName => Pick == RoutePrefs.Fastest ? "Fastest" : "Most motes";

    internal PageRun Moved { get; private set; } = null!;
    internal PageRun Refused { get; private set; } = null!;
    internal PageRun AtCap { get; private set; } = null!;
    internal PageRun Push { get; private set; } = null!;
    internal PageRun Kunark { get; private set; } = null!;
    internal PageRun Back { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        D = await RouteRangeData.Load();
        int f = D.F, c = D.C;
        var opened = await PageRuns.AtOnce(
            h => h.Run("ask", PageStep.Send(D.Copy()), PageStep.Send(D.First), PageStep.Read("opened"),
                PageStep.Click(ToLower), PageStep.Read("stepped"),
                PageStep.Send(D.Answer(D.Saved, f, c - 1)), PageStep.Read("moved"),
                PageStep.Click($"#askBody [data-route-choice=\"{Pick}\"]"),
                PageStep.Send(D.Answer(Pick, f, c - 1)), PageStep.Read("picked"),
                PageStep.Click("#askBody [data-route-use]"), PageStep.Read("used"),
                PageStep.Click("nav.rail [data-page=\"home\"]"), PageStep.Click("nav.rail [data-page=\"ask\"]"), PageStep.Read("back")),
            h => h.Run("ask", PageStep.Send(D.Copy()), PageStep.Send(D.First), PageStep.Send(D.Copy().With("route.from", f + 1)), PageStep.Read("dinged"),
                PageStep.Click(ToLower), PageStep.Send(D.Answer(D.Saved, f + 1, c - 1, refused: true)), PageStep.Read("refused")),
            h => h.Run("ask", PageStep.Send(D.Copy().With("route.from", 1)), PageStep.Send(D.First), PageStep.Read("atcap"),
                PageStep.Click(FromLower), PageStep.Click(ToHigher), PageStep.Read("clicked")),
            h => h.Run("ask", PageStep.Send(D.Copy().With("route.from", c - 1)), PageStep.Send(D.First), PageStep.Click(ToLower)),
            h => h.Run("ask", PageStep.Send(D.Copy().With("route.to", 55)), PageStep.Send(D.First)),
            h => h.Run("ask", PageStep.Send(D.Copy()), PageStep.Send(D.First), PageStep.Click(ToLower), PageStep.Click(ToHigher),
                PageStep.Send(D.Copy().With("route.from", f + 1)), PageStep.Read("dinged")));
        (Moved, Refused, AtCap, Push, Kunark, Back) = (opened.Runs[0], opened.Runs[1], opened.Runs[2], opened.Runs[3], opened.Runs[4], opened.Runs[5]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

/// <summary>Ask's From and To: what a step asks the window, what the page says while the range is moved, and what Use saves.</summary>
public class RouteRangePageTests(RouteRangePages p) : IClassFixture<RouteRangePages>
{
    private int F => p.D.F;
    private int C => p.D.C;

    [Fact]
    public void YourRouteOpensOnYourLevelToTheCapWithTheTryRow()
    {
        var shown = p.Moved.At("opened").Text("askBody");
        Assert.Contains($"Yourroutefrom−{F}+to−{C}+", shown.Squash());
        Assert.Matches(@"Try[0-9]", shown.Squash());   // the range row, not the try switch
        Assert.Contains($"1–{C}", shown);   // the whole relevel beside the default chip
        Assert.Empty(p.Moved.At("opened").PostedAs("routePreview"));   // opening asks nothing: the page data is the default's route
    }

    [Fact]
    public void MovingToAsksForThatRangeAndWaits()
    {
        var asked = Assert.Single(p.Moved.At("stepped").PostedAs("routePreview"));
        Assert.Equal(F, (int?)asked["from"]);
        Assert.Equal(C - 1, (int?)asked["to"]);
        Assert.Equal(RouteRangeData.Key(p.D.Saved, F, C - 1), (string?)asked["key"]);
        Assert.Contains("Working it out…", p.Moved.At("stepped").Text("askBody"));
    }

    [Fact]
    public void AMovedRangeSaysItIsALookAndWhatHomeFollows() =>
        Assert.Contains($"A look at {F}–{C - 1}: Home follows your route from {F} to {C}.", p.Moved.At("moved").Text("askBody"));

    [Fact]
    public void APickOnAMovedRangeSaysWhatHomeWillFollow()
    {
        var asked = p.Moved.At("picked").PostedAs("routePreview").Last();
        Assert.Equal(RouteRangeData.Key(p.Pick, F, C - 1), (string?)asked["key"]);   // the pick previews over the moved range
        Assert.Contains($"A look at {F}–{C - 1}: once you use it, Home follows {p.PickName} from {F} to {C}.", p.Moved.At("picked").Text("askBody"));
    }

    [Fact]
    public void UseOnAMovedRangeSavesThePickAndNeverTheRange()
    {
        var used = Assert.Single(p.Moved.At("used").Setting("route"));
        var value = (JsonObject)used["value"]!;
        Assert.Equal(p.Pick, (string?)value["choice"]);
        Assert.False(value.ContainsKey("from"), "Use saves the choice, never the range");
        Assert.False(value.ContainsKey("to"), "Use saves the choice, never the range");
        Assert.Contains($"A look at {F}–{C - 1}", p.Moved.At("used").Text("askBody"));   // the range stays where it was put
    }

    [Fact]
    public void LeavingAskPutsTheRangeBack()
    {
        var back = p.Moved.At("back").Text("askBody");
        Assert.Contains($"Yourroutefrom−{F}+to−{C}+", back.Squash());
        Assert.DoesNotContain("A look at", back);
    }

    [Fact]
    public void ARangeAtItsDefaultFollowsADing()
    {
        Assert.Contains($"Yourroutefrom−{F + 1}+to−{C}+", p.Refused.At("dinged").Text("askBody").Squash());
        Assert.Empty(p.Refused.At("dinged").PostedAs("routePreview"));
    }

    [Fact]
    public void ARangePutBackOnItsDefaultFollowsADingToo()
    {
        var shown = p.Back.At("dinged").Text("askBody");
        Assert.Contains($"Yourroutefrom−{F + 1}+to−{C}+", shown.Squash());
        Assert.DoesNotContain("Working it out…", shown);
    }

    [Fact]
    public void ARangeTheWindowRefusesGoesBackWithAWarning()
    {
        var shown = p.Refused.At("refused").Text("askBody");
        Assert.Contains($"Couldn't work out levels {F + 1}–{C - 1}, so Ask is back on {F + 1}–{C}.", shown);
        Assert.Contains($"Yourroutefrom−{F + 1}+to−{C}+", shown.Squash());
        Assert.DoesNotContain("Working it out…", shown);
    }

    [Fact]
    public void SteppingToOntoFromPushesFromDown()
    {
        var asked = Assert.Single(p.Push.PostedAs("routePreview"));
        Assert.Equal(C - 2, (int?)asked["from"]);
        Assert.Equal(C - 1, (int?)asked["to"]);
    }

    [Fact]
    public void AtTheCapTheHardEndsDoNothingAndThereIsNoTryRow()
    {
        var shown = p.AtCap.At("atcap").Text("askBody");
        Assert.Contains($"Yourroutefrom−1+to−{C}+", shown.Squash());
        Assert.DoesNotMatch(@"Try[0-9]", shown.Squash());   // one chip, 1 to the cap: no row
        Assert.Empty(p.AtCap.At("clicked").PostedAs("routePreview"));   // From's − and To's + are at their ends
        Assert.Contains($"Yourroutefrom−1+to−{C}+", p.AtCap.At("clicked").Text("askBody").Squash());
    }

    [Fact]
    public void FromKunarkTheTryRowHasTheNewLevels()
    {
        var shown = p.Kunark.Text("askBody");
        Assert.Matches(@"Try[0-9]", shown.Squash());   // the range row, not the try switch
        Assert.Contains("1–55", shown);
        Assert.Contains("50–55", shown);
    }
}

/// <summary>Settings → How you play, two runs: the choice clicked, and a saved row.</summary>
public static class FromHereData
{
    /// <summary>The page data with this relevel's from-here, as the engine writes it when one is in force (the fixture has none).</summary>
    public static JsonObject WithFromHere(this JsonObject message)
    {
        message["route"]!["fromHere"] = new JsonObject { ["choice"] = "fastest", ["level"] = 41, ["words"] = "Fastest from 41" };
        return message;
    }
}

public sealed class HowYouLevelSettingsPages : IAsyncLifetime
{
    internal PageRun Picked { get; private set; } = null!;
    internal PageRun Row { get; private set; } = null!;
    internal PageRun RowFromHere { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var d = await RouteRangeData.Load();
        var opened = await PageRuns.AtOnce(
            h => h.Run("settings", PageStep.Send(d.Copy().With("route.choice", RoutePrefs.Fastest).With("route.name", "Fastest").With("route.savedChoice", RoutePrefs.Row).With("route.savedName", "D4 to 45").With("route.neverChose", false).WithFromHere()), PageStep.Click("[data-from-here-end]")),
            h => h.Run("settings", PageStep.Send(d.Copy()), PageStep.Read("shown"), PageStep.Click("#settingsBody [data-route-choice=\"mostMotes\"]")),
            h => h.Run("settings", PageStep.Send(d.Copy().With("route.choice", RoutePrefs.Row).With("route.savedChoice", RoutePrefs.Row).With("route.name", "D4 to 45").With("route.savedName", "D4 to 45").With("route.neverChose", false))));
        (RowFromHere, Picked, Row) = (opened.Runs[0], opened.Runs[1], opened.Runs[2]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class HowYouLevelSettingsPageTests(HowYouLevelSettingsPages p) : IClassFixture<HowYouLevelSettingsPages>
{
    [Fact]
    public void SettingsHowYouLevelSavesTheWordItShows()
    {
        var shown = p.Picked.At("shown").Text("settingsBody");
        Assert.Contains("How you level", shown);
        Assert.Contains("Like you play", shown);
        Assert.Contains("Fastest", shown);
        var saved = Assert.Single(p.Picked.Setting("routeChoice"));
        Assert.Equal(RoutePrefs.MostMotes, (string?)saved["value"]);
    }

    [Fact]
    public void SettingsShowsASavedRowAsAFifthButton() =>
        Assert.Contains("Yours: D4 to 45", p.Row.Text("settingsBody"));

    /// <summary>A saved row under a from-here: the row keeps its button, named by the saved name, and Back to posts the end once.</summary>
    [Fact]
    public void ASavedRowUnderAFromHereKeepsItsNameAndBackToPostsOnce()
    {
        Assert.Contains("Yours: D4 to 45", p.RowFromHere.Text("settingsBody"));
        Assert.DoesNotContain("Yours: Fastest", p.RowFromHere.Text("settingsBody"));
        Assert.Single(p.RowFromHere.PostedAs("setting"), s => (string?)s["key"] == "routeFromHereEnd");
    }
}

/// <summary>Home's one-time beta notice, three runs: a choice clicked, Later clicked, and a player who has chosen.</summary>
public sealed class HowYouLevelNoticePages : IAsyncLifetime
{
    internal PageRun Picked { get; private set; } = null!;
    internal PageRun Later { get; private set; } = null!;
    internal PageRun Chosen { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var d = await RouteRangeData.Load();
        var opened = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(d.Copy()), PageStep.Read("shown"), PageStep.Click("#homeNotice [data-notice=\"mostMotes\"]")),
            h => h.Run("home", PageStep.Send(d.Copy()), PageStep.Click("#homeNotice [data-notice=\"later\"]")),
            h => h.Run("home", PageStep.Send(d.Copy().With("route.neverChose", false))));
        (Picked, Later, Chosen) = (opened.Runs[0], opened.Runs[1], opened.Runs[2]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class HowYouLevelNoticePageTests(HowYouLevelNoticePages p) : IClassFixture<HowYouLevelNoticePages>
{
    [Fact]
    public void TheBetaNoticeAsksHowYouLevelWhenYouNeverChose()
    {
        var shown = p.Picked.At("shown").Text("homeNotice");
        Assert.Contains("New in the beta: your route", shown);
        Assert.Contains("Later", shown);
    }

    [Fact]
    public void PickingInTheBetaNoticeSavesItAndMarksItSeen()
    {
        var seen = Assert.Single(p.Picked.PostedAs("notice"));
        Assert.Equal("how-you-level", (string?)seen["id"]);
        var saved = Assert.Single(p.Picked.Setting("routeChoice"));
        Assert.Equal(RoutePrefs.MostMotes, (string?)saved["value"]);
        Assert.Equal("", p.Picked.Text("homeNotice"));     // gone once answered...
        Assert.NotEqual("", p.Picked.Text("homeHero"));    // ...on a Home that's drawn
    }

    [Fact]
    public void LaterInTheBetaNoticeSavesNothing()
    {
        var seen = Assert.Single(p.Later.PostedAs("notice"));
        Assert.Equal("how-you-level", (string?)seen["id"]);
        Assert.Empty(p.Later.Setting("routeChoice"));
    }

    /// <summary>A guard on the notice's "no entry" rule: it would pass with no notice at all, so whoever builds the notice sees it fail once by dropping the neverChose check.</summary>
    [Fact]
    public void NoBetaNoticeOnceYouHaveChosen()
    {
        Assert.NotEqual("", p.Chosen.Text("homeHero"));
        Assert.Equal("", p.Chosen.Text("homeNotice"));
    }
}

/// <summary>The same notice once routes are for everyone (docs/specs/routes-one-gate.md): no "beta", and words that hold at the cap.</summary>
public class HowYouLevelNoticeForEveryonePageTests
{
    [Fact]
    public async Task TheNoticeSaysNewYourRouteWhenRoutesAreForEveryone()
    {
        var d = await RouteRangeData.Load();
        var run = (await PageRuns.AtOnce(h => h.Run("home", PageStep.Send(d.Copy().With("settings.routesForEveryone", true)), PageStep.Read("shown")))).Runs[0];
        var shown = run.At("shown").Text("homeNotice");
        Assert.Contains("New: your route", shown);
        Assert.DoesNotContain("beta", shown);
        Assert.Contains("Pathfinder now plans each relevel as a route and compares each stretch of levels with your usual there. How do you like to relevel?", shown);
        Assert.Contains("Later", shown);
    }
}
