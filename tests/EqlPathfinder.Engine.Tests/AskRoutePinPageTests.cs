namespace EqlPathfinder.Engine.Tests;

/// <summary>Ask's Your route in the beta, in headless Edge: the "Pin a dungeon…" box (docs/specs/pin-box-stays-open.md).</summary>
public class AskRoutePinPageTests
{
    /// <summary>
    /// A click into the box opens its list, and the list stays open to pick from: the read comes after the step's
    /// 200 ms settle, past the 150 ms close. The click's focus redraws Ask, which replaces the box, and 0.10.38 heard
    /// that as the box losing focus and closed the list. A click on another control with the list open closes it and
    /// leaves the focus on what was clicked, though that click redraws Ask too.
    /// </summary>
    [Fact]
    public async Task ClickingThePinBoxOpensItsListAndAClickElsewhereClosesIt()
    {
        var run = new PageHarness().Run("ask", PageStep.Send(await PageMessage.WithRoute()), PageStep.Send(await PageMessage.Answer(PageMessage.LevelFromHere)),
            PageStep.Click("#routePinBox"), PageStep.Read("clicked"),
            PageStep.Click("#askBody [data-route-choice]"), PageStep.Read("clicked elsewhere"));
        Assert.NotEqual("", run.At("clicked").Text("routePinList"));
        Assert.Equal("", run.At("clicked elsewhere").Text("routePinList"));
    }
}
