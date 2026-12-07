# The overlay's "then" legs are the route's stops only

**Why:** the user, 12-01, on Fastest: "my overlay just said Next Kedge D0 then Kedge D4 then fear D0. But on my Home and
Ask, there's no Kedge D4."
**Players:** anyone on a route (the beta), between crawls.

## What the player sees

Before, between crawls on a route:

```
NEXT
Kedge D0
then Kedge D4        ← Ask's second-fastest place at this level, not on the route
then Fear D0 41+
```

After: `Kedge D0`, `then Fear D0 41+`, the same stops Home and Ask show. Nothing new is drawn.

## The cause

`NextRanking.Leveling` built its list as the route's first stop, the runner-up place at this level (`here.Take(2)`),
then the route's second stop. Off a route the overlay draws them as ranked bars, where a runner-up belongs; on a route it
draws each as a "then" leg (`OverlayWindow.xaml.cs`), so the runner-up read as a stop. One engine answer per shown
number (docs/engineering.md): on a route the overlay shows the route answer's stops and nothing else.

## Done when

- [x] With route stops, the options are the first stop and the second (when it starts within 2 levels) - `OnARouteOnlyTheRoutesOwnStopsAreOffered`
- [x] A stop with no row in Ask's tables (new to you, a try) is still its leg, with the route answer's note, and no other place takes its slot - `OnARouteAStopNewToYouIsStillItsLegWithItsNote`
- [x] Off a route nothing changes: the two best places and Ask.Chain's next place - the existing NextRanking tests

## Cases that have bitten

- A view that adds its own choice to the engine's answer: this was one.

## Reviews

- architect: two reviews (sonnet), no must fix in either. First review's should fix (second stop drawn as "next" with the first missing) went moot when the designer's must fix made every route stop a leg. Second review (12-01, after 88f1747a): the off-route path (`stops == null`) is the same as before; on a route a zero-rate leg is read only by the route branch of `OverlayWindow`, which draws label, `Again`/`from+` and note and never the number, bars or `max`; `OnRoute` and `stops != null` both follow `where.Route`; no other reader of `Next.Options`.
- designer: review 12-01, from the code and a render ( no shot runs `NextRanking` on a route: `overlay-done-leveling`
  and `overlay-rows-done-d4-route` carry made-up options). Two legs and one leg read right: `NEXT ON YOUR ROUTE`,
  `Kedge Keep D0`, `then Fear D0 41+`, and a lone `Kedge Keep D0` when the second stop starts more than 2 levels on.
  **Must fix:** the empty case blanks. With no options the overlay draws no heading and no line, so NEXT just vanishes
  between crawls (rule 9, and routes-design: "NEXT follows the route"). It happens whenever the first stop has no own
  visit at this level: every "new to you" stop on See the world and a try with no visit of yours, the very stops whose
  notes (`new to you · to 45`, `a try · to 45`) were written for this list. A route leg draws no number, so it needs
  none: on a route, build each leg from the route answer's stop (place, from, note, "again" when it's the place just
  played) with zero rates when Ask's tables have nothing, and keep the second-stop rule as it is. Test: a See the world
  route whose first stop is new to you offers it, with its note. Only a route with no stops left then shows nothing,
  as today. **Should fix:** none. **Idea, not this change:** the first leg has no "to 44" unless it's a try or See the
  world stop, where routes-design draws `to 40 · 13 min a level`.
  Fixed: on a route each leg is built from the route answer's stop (Ask's numbers when it has them, else a zero-rate leg
  with the stop's note); the architect's guard became moot and its test was replaced by
  `OnARouteAStopNewToYouIsStillItsLegWithItsNote`. The idea goes to the queue's Inbox.
