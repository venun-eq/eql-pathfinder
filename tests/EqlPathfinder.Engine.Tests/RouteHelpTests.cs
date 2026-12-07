using System.Text.Json;
using EqlPathfinder.Engine.Analysis;
using EqlPathfinder.Engine.Pages;

namespace EqlPathfinder.Engine.Tests;

/// <summary>Help's worked example (docs/specs/routes-help.md): the engine says where Balanced's test turns, in the player's numbers, from Balanced's own card.</summary>
public class RouteHelpTests
{
    private static IEnumerable<RouteCell> Place(string place, int difficulty, double hoursPerLevel, double t5PerHour, int from, int to) =>
        Enumerable.Range(from, to - from).Select(l => new RouteCell(l, difficulty, place, hoursPerLevel, t5PerHour, 5, 0, 1));

    private const string Tail = "Balanced keeps D4 while that beats twice the farm rate (2 × 50 Major-eq/h = 100), so ";

    private static RouteInputs Inputs(IEnumerable<RouteCell> cells, int from, int to, params RoutePin[] pins) => new()
    {
        From = from,
        To = to,
        FarmRate = 50,
        Farmed = [3, 4],
        CellsRevision = "r",
        Cells = cells.ToList(),
        Pins = pins,
        FitToken = false,
    };

    /// <summary>The cards for the inputs as the page builds them: Balanced's card is the one the example reads.</summary>
    private static (RouteModel Model, RouteCards Cards, RouteAnswer Balanced) Cards(RouteInputs inputs)
    {
        var three = RouteStrategies.Cards.Select(c => RouteAnswers.RouteFor(inputs with { Choice = c.Word })).ToList();
        var balanced = three.Single(a => a.Choice == RoutePrefs.Balanced);
        return (balanced.Model, RouteCards.Of(three), balanced);
    }

    private static string Example(IEnumerable<RouteCell> cells, int from, int to, params RoutePin[] pins)
    {
        var (model, cards, _) = Cards(Inputs(cells, from, to, pins));
        return RouteHelp.Example(model, cards, 50);
    }

    [Fact]
    public void ExampleNamesTheLevelBalancedLeavesD4()
    {
        // 10-14: D4 earns 175 more Major-eq an hour than D2 (keeps it); 15-19: only 40 (leaves).
        var cells = Place("Befallen D4", 4, 0.3, 150, 10, 15).Concat(Place("Befallen D4", 4, 0.3, 60, 15, 20)).Concat(Place("Guk D2", 2, 0.1, 100, 10, 20));
        Assert.Equal("D4 at 15 earns 40 more Major-eq than D2 for each extra hour it takes. " + Tail + "Balanced leaves D4 at 15.", Example(cells, 10, 20));
    }

    [Fact]
    public void ExampleSaysBalancedKeepsD4ToTheCap()
    {
        var cells = Place("Befallen D4", 4, 0.3, 150, 10, 20).Concat(Place("Guk D2", 2, 0.1, 100, 10, 20));
        Assert.Equal("D4 at 19 earns 175 more Major-eq than D2 for each extra hour it takes. " + Tail + "Balanced keeps D4 up to the cap.", Example(cells, 10, 20));
    }

    [Fact]
    public void ExampleSaysWhatBalancedPlaysInsteadWhenD4IsNeverUsed()
    {
        var cells = Place("Befallen D4", 4, 0.3, 60, 10, 20).Concat(Place("Guk D2", 2, 0.1, 100, 10, 20));
        Assert.Equal("D4 at 10 earns 40 more Major-eq than D2 for each extra hour it takes. " + Tail + "at 10 Balanced plays D2 instead.", Example(cells, 10, 20));
    }

    [Fact]
    public void ARouteThatDipsOffD4AndComesBackLeavesAtTheLevelAfterItsLastD4()
    {
        // D4 pays at 10-14 and 18-19 (Balanced keeps it), not at 15-17 or from 20: the route leaves D4 at 20, not at 15.
        var cells = Place("Befallen D4", 4, 0.3, 150, 10, 15).Concat(Place("Befallen D4", 4, 0.3, 60, 15, 18)).Concat(Place("Befallen D4", 4, 0.3, 150, 18, 20))
            .Concat(Place("Befallen D4", 4, 0.3, 60, 20, 25)).Concat(Place("Guk D2", 2, 0.1, 100, 10, 25));
        var (model, cards, balanced) = Cards(Inputs(cells, 10, 25));
        Assert.Equal(20, balanced.CardHighTo);
        Assert.Equal("D4 at 20 earns 40 more Major-eq than D2 for each extra hour it takes. " + Tail + "Balanced leaves D4 at 20.", RouteHelp.Example(model, cards, 50));
    }

    [Fact]
    public void APinThatChangesBalancedsCardChangesTheExample()
    {
        // Level 19 is where a pinned D2 stop costs least (D4 only just beats the threshold there), so the pin takes it and Balanced's card leaves D4 at 19.
        var cells = Place("Befallen D4", 4, 0.3, 150, 10, 19).Concat(Place("Befallen D4", 4, 0.3, 100.6666667, 19, 20)).Concat(Place("Guk D2", 2, 0.1, 100, 10, 20)).ToList();
        Assert.Equal("D4 at 19 earns 101 more Major-eq than D2 for each extra hour it takes. " + Tail + "Balanced keeps D4 up to the cap.", Example(cells, 10, 20));
        // The card leaves D4 at 19 but the test there says keep: the sentence moves to a level where they agree.
        Assert.Equal("D4 at 18 earns 175 more Major-eq than D2 for each extra hour it takes. " + Tail + "Balanced plays D4 at 18.", Example(cells, 10, 20, new RoutePin("Guk", 2)));
    }

    [Fact]
    public void ExampleNeverNamesADifficultyBelowD4WhereD4HasNoData()
    {
        // D4 data stops at level 18 while D3 goes on: at 19 the card plays D3, and "Balanced leaves D3 at 19" would be wrong.
        var cells = Place("Befallen D4", 4, 0.3, 150, 10, 19).Concat(Place("Befallen D3", 3, 0.2, 120, 10, 20)).Concat(Place("Guk D2", 2, 0.1, 100, 10, 20));
        var text = Example(cells, 10, 20);
        Assert.StartsWith("D4 at ", text);
        Assert.DoesNotContain("D3 at", text);
        Assert.DoesNotContain("leaves D3", text);
    }

    [Fact]
    public void ExampleShowsDecimalsWhenTheFarmRateMakesRoundedNumbersReadTheWrongWay()
    {
        // Farm 50.4: the ratio 100.6 beats the rounded 100 but not the exact 100.8, so every number shows its decimal.
        var cells = Place("Befallen D4", 4, 1.0, 100.3, 10, 20).Concat(Place("Guk D2", 2, 0.5, 100, 10, 20));
        var (model, cards, _) = Cards(Inputs(cells, 10, 20) with { FarmRate = 50.4 });
        var text = RouteHelp.Example(model, cards, 50.4);
        Assert.Contains("earns 100.6 more", text);
        Assert.Contains("2 × 50.4 Major-eq/h = 100.8", text);
    }
    [Fact]
    public void TheRatioAndTheThresholdReadTheSameWayWhenTheyRoundTogether()
    {
        // 99.6 earned against 100 asked: "earns 100 ... beats 100" would read as a tie; the decimal shows it is just under.
        var cells = Place("Befallen D4", 4, 1.0, 99.8, 10, 20).Concat(Place("Guk D2", 2, 0.5, 100, 10, 20));
        Assert.Contains("earns 99.6 more Major-eq than D2", Example(cells, 10, 20));
    }

    [Fact]
    public void NoExampleWithoutTwoDifficultiesSaysItHasNoDataYet()
    {
        Assert.Equal(RouteHelp.NoDataYet, Example(Place("Befallen D4", 4, 0.3, 150, 10, 20), 10, 20));
        Assert.Equal(RouteHelp.NoDataYet, Example(Place("Guk D2", 2, 0.1, 100, 10, 20), 10, 20));
        Assert.Equal(RouteHelp.NoDataYet, Example([], 10, 20));
    }

    [Fact]
    public void NoExampleWhenNoDifficultyIsHarderAndRicherSaysThereIsNoTradeToWeigh()
    {
        // D4 here is slower and poorer than D2: two difficulties, but nothing to trade.
        var cells = Place("Befallen D4", 4, 0.3, 20, 10, 20).Concat(Place("Guk D2", 2, 0.1, 100, 10, 20));
        Assert.Equal(RouteHelp.NoTrade, Example(cells, 10, 20));
    }

    [Fact]
    public void RoutePageCarriesTheHelpExample()
    {
        var cells = Place("Befallen D4", 4, 0.3, 150, 10, 15).Concat(Place("Befallen D4", 4, 0.3, 60, 15, 20)).Concat(Place("Guk D2", 2, 0.1, 100, 10, 20));
        var (_, cards, balanced) = Cards(Inputs(cells, 10, 20));
        var route = JsonSerializer.SerializeToNode(RoutePage.Of(balanced, cards, false))!.AsObject();
        Assert.Equal("D4 at 15 earns 40 more Major-eq than D2 for each extra hour it takes. " + Tail + "Balanced leaves D4 at 15.", route["help"]!["example"]!.GetValue<string>());
    }
}
