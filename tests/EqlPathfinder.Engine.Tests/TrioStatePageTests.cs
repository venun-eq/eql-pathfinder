using System.Text.Json.Nodes;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// Home's number in the three states of the trio on (docs/specs/per-character-xp.md): sure has no "≈" and no new line, best effort says "≈" and what makes
/// it exact, unknown has no number and asks for a /who. The engine's reinc.trioNow says which; the page only picks words.
/// </summary>
public sealed class TrioStatePages : IAsyncLifetime
{
    internal PageRun Sure { get; private set; } = null!;
    internal PageRun BestAtCap { get; private set; } = null!;
    internal PageRun UnknownAtCap { get; private set; } = null!;
    internal PageRun RosterSure { get; private set; } = null!;
    internal PageRun RosterUnknown { get; private set; } = null!;

    private static JsonObject With(JsonObject m, string state, string? from = null, bool settles = false, double held = 0, int heldLevel = 0)
    {
        m["reinc"]!["trioNow"] = new JsonObject { ["state"] = state, ["from"] = from, ["trio"] = null, ["settles"] = settles, ["full"] = false, ["held"] = held, ["heldLevel"] = heldLevel, ["classChanged"] = false };
        return m;
    }

    public async Task InitializeAsync()
    {
        var sure = With(await PageMessage.FromFixture(), "sure");
        var bestAtCap = With(await PageMessage.FarmingAtTheCap(), "bestEffort", "who");
        bestAtCap["reinc"]!["homeNow"]!["capFill"] = JsonNode.Parse("""{"plan":"levelsOn","run":null,"cap":50,"expansion":"Kunark","day":"2026-12-08","bar":77,"barWords":"77%","full":false,"estimated":false,"floor":false,"leg":null}""");
        var unknownAtCap = With(await PageMessage.FarmingAtTheCap(), "unknown", held: 12.4, heldLevel: 50);
        // The roster is on the pages that aren't farming: the loadout's last trio stays in reinc.currentTrio, which the engine never clears while the trio is unknown.
        var rosterSure = With(await PageMessage.FromFixture(), "sure");
        var rosterUnknown = With(await PageMessage.FromFixture(), "unknown");
        foreach (var m in new[] { rosterSure, rosterUnknown }) m["reinc"]!["currentTrio"] = "SHD/WIZ/ENC";
        var opened = await PageRuns.AtOnce(
            h => h.Open("home", sure.ToJsonString()), h => h.Open("home", bestAtCap.ToJsonString()), h => h.Open("home", unknownAtCap.ToJsonString()),
            h => h.Open("home", rosterSure.ToJsonString()), h => h.Open("home", rosterUnknown.ToJsonString()));
        (Sure, BestAtCap, UnknownAtCap, RosterSure, RosterUnknown) = (opened.Runs[0], opened.Runs[1], opened.Runs[2], opened.Runs[3], opened.Runs[4]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public sealed class TrioStatePageTests(TrioStatePages pages) : IClassFixture<TrioStatePages>
{
    [Fact]
    public void ASureTriosNumberHasNoApproximationAndNoExactAfterLine()
    {
        var hero = pages.Sure.Text("homeHero");
        Assert.DoesNotContain("exact after", hero);
        Assert.DoesNotContain("exact at your", hero);
        Assert.DoesNotContain("exact when", hero);
    }

    [Fact]
    public void ABestEffortBarAtTheCapSaysItIsApproximateAndWhenItIsExact()
    {
        var hero = pages.BestAtCap.Text("homeHero");
        Assert.Contains("Level 50's bar: ≈ 77% full", hero);
        Assert.Contains("exact when the bar is full", hero);   // from a /who: a /who adds nothing, only a full bar settles it
        Assert.Equal(1, hero.Split("exact ").Length - 1);   // one bracket, never two
    }

    [Fact]
    public void HomesRosterMarksNoClassAsOnWhileTheTrioIsUnknown()
    {
        Assert.Equal("SHD WIZ ENC", pages.RosterSure.On("homeRoster"));   // the same page, a trio named: its classes are marked
        Assert.Equal("", pages.RosterUnknown.On("homeRoster"));
    }

    [Fact]
    public void AnUnknownTrioAtTheCapHoldsItsXpAndAsksForAWho()
    {
        var hero = pages.UnknownAtCap.Text("homeHero");
        Assert.Contains("Classes not known yet", hero.Replace("Loadout not known yet", "Classes not known yet"));
        Assert.Contains("12% of level 50's bar earned so far counts once a /who names your trio", hero);
        Assert.DoesNotContain("Level 50's bar", hero);
    }
}
