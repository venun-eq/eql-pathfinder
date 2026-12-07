using System.Text.Json.Nodes;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// kunark-rehearsal (docs/specs/kunark-rehearsal.md): what the pages draw at 50–55 on 12-09 before any place past 50 has enough
/// players. Home's 50 → 55 strip, and Ask's route beside its "Where this answer comes from" card.
/// </summary>
public sealed class KunarkRehearsalPages : IAsyncLifetime
{
    internal PageRun Strip { get; private set; } = null!;
    internal PageRun SharedElsewhere { get; private set; } = null!;
    internal PageRun NotArrived { get; private set; } = null!;
    internal PageRun SomeLevels { get; private set; } = null!;
    internal PageRun CapBar { get; private set; } = null!;

    /// <summary>The shared numbers as Ask's answer carries them (AskPool): 24 players and 4,972 crawls, none of them at 51–55.</summary>
    static JsonObject Pool() => new()
    {
        ["players"] = 24,
        ["crawls"] = 4972,
        ["generated"] = "2026-12-09T00:10:00",
        ["places"] = 31,
        ["minPlayers"] = 2,
        ["minCrawls"] = 5,
        ["maxShare"] = 0.2,
        ["stretches"] = 0,
        ["hasSoloGroup"] = true,
        ["leftYouOut"] = false,
        ["youAndOne"] = new JsonArray(),
    };

    public async Task InitializeAsync()
    {
        // Home at 50 on 12-09, a crawl past 50 begun: the engine's leveling names 51–55 as the levels with no usual (KunarkDayOnePaceTests builds it from a log).
        var home = KunarkPages.After(await PageMessage.FarmingAtTheCap());
        home.With("reinc.levelCap", 55).With("reinc.currentLevel", 50).With("reinc.homeNow.level", 50).With("reinc.homeNow.mode", "relevel");
        home["reinc"]!["homeNow"]!["now"] = new JsonObject { ["trio"] = "MNK/PAL/SHM", ["trioKey"] = "MNK/PAL/SHM", ["race"] = "Iksar", ["number"] = 0, ["level"] = 50, ["journeyIndex"] = null, ["pastCap"] = 50, ["toGo"] = 5 };   // the relevel with nothing played yet, as the engine lists it past the old cap
        home["reinc"]!["homeNow"]!["leveling"] = new JsonObject
        {
            ["trioKey"] = "MNK/PAL/SHM",
            ["from"] = 50,
            ["to"] = 50,
            ["activeHours"] = 0.2,
            ["levelsPerHour"] = null,
            ["noUsualFrom"] = 51,
            ["noUsualTo"] = 55,
            ["legs"] = new JsonArray(new JsonObject { ["place"] = "Plane of Fear D4", ["from"] = 50, ["to"] = 51 }),
        };

        var leg = new JsonObject { ["place"] = "Plane of Fear D4", ["from"] = 50, ["to"] = 51, ["minutes"] = 30, ["perLevel"] = 30, ["crawls"] = 1 };
        HomeGoalPages.Put(home, "reinc.home.route.legs", new JsonArray(leg.DeepClone()));
        home["reinc"]!["now"] = new JsonObject
        {
            ["on"] = true,
            ["level"] = 50,
            ["name"] = "Balanced",
            ["hours"] = 0.5,
            ["strip"] = new JsonArray(new JsonObject { ["place"] = "Plane of Fear D4", ["from"] = 50, ["to"] = 51, ["hours"] = 0.5 })
        };

        // Ask's route from 50 to 55 with no place yet, and the answer beside it with the shared numbers in, or not arrived.
        var route = KunarkPages.After(await PageMessage.WithRoute());
        route.With("route.from", 50).With("route.to", 55).With("route.legs", new JsonArray()).With("route.gaps", new JsonArray());
        var withPool = (await PageMessage.Answer(PageMessage.LevelFromHere)).With("levelCap", 55);
        withPool["community"] = Pool();
        var noPool = (await PageMessage.Answer(PageMessage.LevelFromHere)).With("levelCap", 55);

        // A place at 50–52 and none at 53–55: the route has a leg and a gap, so the card adds nothing.
        var some = KunarkPages.After(await PageMessage.WithRoute());
        some.With("route.from", 50).With("route.to", 55)
            .With("route.legs", new JsonArray(new JsonObject { ["place"] = "Plane of Fear D4", ["from"] = 50, ["to"] = 52, ["minutes"] = 90, ["perLevel"] = 30, ["crawls"] = 6 }))
            .With("route.gaps", new JsonArray(new JsonObject { ["from"] = 53, ["to"] = 55 }));

        // At the cap, farming toward the next cap's bar: Ask draws the bar's leg in place of a route, so the card adds nothing.
        var farming = await PageMessage.FarmingAtTheCap();
        farming["reinc"]!["homeNow"]!.AsObject()["capFill"] = JsonNode.Parse("""{"plan":"levelsOn","run":null,"cap":50,"expansion":"Kunark","day":"2026-12-08","bar":40,"barWords":"40%","full":false,"estimated":false,"floor":false}""");
        var capLeg = new JsonObject { ["zone"] = "Plane of Fear", ["difficulty"] = 4, ["since"] = null };
        var atCap = KunarkPages.After(await PageMessage.WithRoute());
        atCap.With("route.from", 50).With("route.to", 50).With("route.legs", new JsonArray()).With("route.gaps", new JsonArray())
;
        HomeGoalPages.Put(atCap, "route.capLegs", new JsonObject { ["balanced"] = capLeg });
        atCap.With("reinc.homeNow.mode", "farming");
        atCap["reinc"]!["homeNow"]!.AsObject()["capFill"] = farming["reinc"]!["homeNow"]!["capFill"]!.DeepClone();

        var opened = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(home), PageStep.Read("home")),
            h => h.Run("ask", PageStep.Send(route), PageStep.Send(withPool), PageStep.Read("pool")),
            h => h.Run("ask", PageStep.Send(route), PageStep.Send(noPool), PageStep.Read("nopool")),
            h => h.Run("ask", PageStep.Send(some), PageStep.Send(withPool), PageStep.Read("some")),
            h => h.Run("ask", PageStep.Send(atCap), PageStep.Send(withPool), PageStep.Read("bar")));
        (Strip, SharedElsewhere, NotArrived, SomeLevels, CapBar) = (opened.Runs[0], opened.Runs[1], opened.Runs[2], opened.Runs[3], opened.Runs[4]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class KunarkRehearsalPageTests(KunarkRehearsalPages pages) : IClassFixture<KunarkRehearsalPages>
{
    /// <summary>Inbox day-one-strip-title (docs/specs/routes-words-pass.md, the designer's words): the gap's title says it once and stops.</summary>
    [Fact]
    public void HomesStripSaysNoNumbersAt51To55YetAndStopsThere()
    {
        var run = pages.Strip.At("home");
        Assert.True(run.Text("homeHero").Contains("51–55: no numbers yet"), run.Text("homeHero") + " --- " + run.Hover("homeHero"));             // the strip is drawn, its gap labelled
        var titles = run.Hover("homeHero").Split('\n');
        Assert.Contains("No numbers at 51–55 yet.", titles);
    }

    /// <summary>The side card's "Players who share" line is one of two: the counts, or "Not here yet". Never both on one answer.</summary>
    [Fact]
    public void AsksSourcesCardShowsTheCountsOrNotHereYetNeverBoth()
    {
        var with = pages.SharedElsewhere.At("pool").Text("askBody");
        Assert.Contains("24 players · 4,972 crawls", with);
        Assert.DoesNotContain("Not here yet", with);
        var without = pages.NotArrived.At("nopool").Text("askBody");
        Assert.Contains("Not here yet: Pathfinder looks for them every 30 minutes.", without);
        Assert.DoesNotContain("players ·", without);
    }

    /// <summary>
    /// N11, confirmed: with nothing shared at 51–55, the route says neither your logs nor the players who share have numbers there,
    /// and the card beside it says "24 players · 4,972 crawls" with nothing to say those are other levels. A line under the counts names
    /// the route's levels when none of its players reach them. The words are the designer's (spec, What the player sees).
    /// </summary>
    [Fact]
    public void AsksSourcesCardSaysTheSharedCountsAreNotAtTheRoutesLevels()
    {
        var t = pages.SharedElsewhere.At("pool").Text("askBody");
        Assert.Contains("No route yet", t);
        Assert.Contains("24 players · 4,972 crawls", t);
        Assert.Contains("No numbers at 50–55 yet.", t);
    }

    /// <summary>Some levels have a place and others don't: the route's own warn line and bar say which, so the card adds nothing.</summary>
    [Fact]
    public void AsksSourcesCardAddsNothingWhenTheRouteHasAPlaceAtSomeLevels()
    {
        var t = pages.SomeLevels.At("some").Text("askBody");
        Assert.Contains("24 players · 4,972 crawls", t);
        Assert.Contains("Updated", t);
        Assert.DoesNotContain("No numbers at 50–55 yet.", t);
        Assert.DoesNotContain("No route yet", t);
    }

    /// <summary>At the cap, Ask draws the bar's leg (the architect's review): the card's counts stand, with no "No numbers at 50–50 yet." line.</summary>
    [Fact]
    public void AsksSourcesCardAddsNothingBesideTheCapBar()
    {
        var t = pages.CapBar.At("bar").Text("askBody");
        Assert.Contains("'s bar", t);
        Assert.Contains("24 players · 4,972 crawls", t);
        Assert.DoesNotContain("No numbers at 50–50 yet.", t);   // the card's line for this route; the bar keeps its own "No numbers at 50 yet"
        Assert.DoesNotContain("No route yet", t);
    }
}
