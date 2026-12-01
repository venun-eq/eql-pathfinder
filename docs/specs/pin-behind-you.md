# A pin you've leveled past says so

**Draft** (routes-audit, 11-26). Small.

**Why:** Pins carry into the next relevel and stay until changed (routes-design). Pin Castle Mistmoore D4 at 30,
play elsewhere to 36, and its chip in Ask reads "Castle Mistmoore: pinned. Placed once there are numbers." There
are numbers (28–35, yours); they're behind you, and no numbers will come this relevel. The chip should say the
place is behind this relevel and where it will be on the next.

**Players:** anyone who pins; worst for a pin made for the token or a quest mid-relevel.

```text
Before:  Castle Mistmoore: pinned. Placed once there are numbers.
After:   Castle Mistmoore D4 · behind you this relevel (28–35) · next relevel ✕     (words for the designer)
```

## Cause
- `RouteShape` places a pin only at levels From..To; a pin with no cell there gets `PinPlace.From == null`, and
  askroute.js reads null as "Placed once there are numbers." (or, with a moved range, "No numbers for it at …").

## Proposal
- `PinPlace` carries the last level the place has numbers for below the route's start (`BehindTo`, or a name
  the engineer picks), and the page draws the designer's words from it. Nothing works it out on the page.

## Done when (failing test, skipped until built, in RoutesAuditTests)
- A pin with numbers only below the route's start says it is behind you - `APinYouLeveledPastSaysItIsBehindYou`
- Ask's chip reads the designer's words - an `AskRoutePinPageTests` case

## Edge cases
- **A look at other levels** (From and To moved): the range's start is the route's start.
- **Numbers both behind and ahead:** placed ahead, as today.

## Where
- `src/EqlPathfinder.Engine/Analysis/RouteShape.cs` (`PinPlace`, the pins' placing), `src/EqlPathfinder.App/web/js/askroute.js` (the chip)

**Tier:** small, est. 120k, designer (new words). **Waits for:** nothing. **Holds 1.0:** no.

## Reviews
