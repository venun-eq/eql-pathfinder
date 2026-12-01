# Balanced holds a difficulty and a place, and switches only when it pays

**Why:** The user asked "it bounces difficulties a bunch, why?" (report #28, levels 35-50). Balanced played Kedge D0, Guk D1,
Kedge D2, D4 at 39-43, D2, D3, Nagafen D1, Fear D0, then D4: D0-D3 at 8 of its 15 levels, switching level by level. Cause: the
solver charged travel only when the *place* changed, so a change of difficulty at the same place (Kedge D4 to D2 and back)
was free, and any level where a lower difficulty scored a few T5-eq better flipped the route. Each difficulty is its own zone
you leave and enter again, so Balanced charges a change of difficulty as a switching cost (one move's minutes, in the solve only).

## What the player sees
Before (35-50): Kedge D0 35-37, Guk D1, Kedge D2, Kedge D4 39-43, Kedge D2, Kedge D3, Nagafen D1, Fear D0, Hate D4 47-50: nine legs.
After: Kedge D4 35-44, then the legs the token needs (Hole D0, Nagafen D1, Fear D0, one level each), Hate D4 47-50. Balanced stays
on D4 until a lower difficulty saves more than the switching cost. The moves and hours shown count only real moves between places.
Nothing on screen is new: the cards, legs and words draw as before, from the steadier route. Where no lower difficulty pays for its
switch, Balanced's card reads as Most motes' does ("D4 all the way", the same hours; "quicker places ..." only where its places
differ): that is the answer for this player, not a fault.

## Done when
- [x] A change of difficulty at the same place costs a switching cost (one move's minutes in the solve), so a level where a lower difficulty scores a little better does not flip the route - `BalancedHoldsADifficultyWhenASwitchWouldNotPayForItsMoves`
- [x] A lower difficulty that earns more than its moves cost is still taken - same test, second half
- [x] The switching cost is not in `Moves` or the hours shown - same test
- [x] Release note, docs/calculations.md row

## Edge cases
- **No travel minutes (0):** the switching cost is 0, as a move between places is; ties go to fewer moves.
- **Like you play / pins / token / rows:** forced levels still hold their place; a played stretch that changes difficulty now
  pays the switching cost. Token and pin placement are untouched (token-runs owns them).
- **Most motes / Fastest:** same rule; Most motes keeps D4 so nothing moves, Fastest weighs a change against the switching cost.

## Where
- `src/EqlPathfinder.Engine/Analysis/RouteShape.cs` (`Solve`: the state key), `tests/EqlPathfinder.Engine.Tests/RouteShapeTests.cs`
- `docs/calculations.md`, `docs/releases/next/balanced-steady.md`

## Reviews
- architect: no must fix; should fix: a difficulty change worded as travel (now a switching cost, kept out of the hours and moves shown, the lead's call), Solve's states x5 (top-two predecessor, exact); fixed in the commit after 7d0664f
- designer: no must fix. Checked the spec, the release note and calculations.md against design.md (rules 1, 2, 18, 19, plain words) as the regular and the new player: hours stay plain hours, and the switch never shows as a move or as time. Fixed: the release note named a cost the player never sees ("more than the switch costs") and only Balanced, though Fastest changes too; calculations.md's "in the choice only"; the spec now says Balanced's card can read as Most motes'. Not rendered: Ask's route shots draw a made-up route, and the lead checked the user's data
