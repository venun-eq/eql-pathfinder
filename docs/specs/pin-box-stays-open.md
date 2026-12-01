# Pin a dungeon: the list stays open to pick from

**Why:** the user, 11-25, on 0.10.38's beta: "Under 'Dungeons you want' there's a drop down with hint: 'Pin a dungeon...'. When I click that, it immediately disappears. I'm unable to actually select something." A click into the box focuses it, and the focus opens the list by redrawing Ask. The redraw replaces the box, the browser tells the old box it lost focus, and the handler took that as the player leaving: it cleared the focus flag, so the new box wasn't focused again, and 150 ms later the list closed.

**Players:** everyone on the routes beta who pins a dungeon with the mouse.

## Done when

- [x] A click into the box opens its list, and it is still open after the close's 150 ms; a click on another control with the list open closes it and keeps the focus there - `ClickingThePinBoxOpensItsListAndAClickElsewhereClosesIt`

## Edge cases (docs/quality.md)

- **A redraw while the box has the focus** (its own click, a data message, typing, the arrow keys): Ask marks its redraw (`askRedrawing`, ask.js), and the replaced box's focus-out is ignored, so the box is focused again after it.
- **Picking with the mouse:** the option's mousedown keeps the focus on the box, as before.
- **Leaving with Tab or a click elsewhere:** the focus is elsewhere after 150 ms, so the list closes.

## Where

`src/EqlPathfinder.App/web/js/askroute.js` (the box's focusout handler), `ask.js` (`askRedrawing` around the redraw). The test's page data comes from `PageMessage.WithRoute` (the fixture with the route in force, as a beta build sends it).

## Reviews
- architect: (sonnet) one must fix, the first fix (close only if the box isn't focused 150 ms later) let a click on another control redraw Ask inside that window and hand the focus back to the box; fixed by ignoring only the focus-out Ask's own redraw causes, with a test step that clicks a route choice (it fails on the first fix). Should fix, a second read at the same moment proved nothing: dropped.
- designer: not needed, the list and box look as they did; only when the list closes changed.
