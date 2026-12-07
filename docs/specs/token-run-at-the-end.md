# A token run at the last level ends the route

Tier: small (lead). Queue row: token-run-at-the-end (reports #46 and #48). Closes docs/debt.md's "a stop with no levels draws an empty dashed box".

## Why

On 46 → 50 Fastest, Ask showed "Plane of Hate D0 ◆ · One run at 49 · 1.4 levels · 42 min" and then a second leg
"Plane of Hate D0 ◆ · Levels 49–50 · under 1 min" with no levels/h; the strip drew the 42-minute run as a sliver at 49.
Home said "then Plane of Hate D0 ◆ to 49, and 2 more places", and "Your time at each place" listed 49–49 ≈ 0.8 and
49–50 ≈ 0.0.

Cause: a run is played at the tick of its level and saves at most that level (`RouteShape.Solve`). A run worth a
whole level leaves that level's step a share of 0, and `RoutePlan.Legs` still made it a leg: a leg of nothing. The
run's stop ran from its level to the same level, so every strip drew it as a point, and Home's then-line named a
run's "to".

## Done when

- [x] A level a run plays whole (its step's share is 0) is no leg; the run's stop runs from its level to the next.
- [x] So the route ends on the run when it falls in the last level: Ask's legs, the strip's boxes (Ask, Home, Your time at
  each place), Home's card and "and N more places", the overlay's Next, and the route ahead (Plan's board, Up next:
  difficulty runs and the curve) all end at the cap.
- [x] Ask's bar draws such a run as a box over its level, like a leg, with its ◆; a run worth less than a level keeps
  its 24 px slot on the tick. Its words stay "One run at 49 · 1.4 levels".
- [x] Home's then-line names a run as the first line does: "then Plane of Hate D0 ◆, one run at 49".
- [x] The run stays at its level, and the hours are unchanged (the step had none).

## Edge cases

- **The cap moves with Kunark** (50 without, 55 with): the test runs both caps.
- **A run after the ding** keeps its own room at the bar's end; it plays no level, so its stop stays a point.
- **A run worth a whole level mid-route:** the same rule; the next leg starts after it.
- Others in docs/quality.md's list don't apply (no stored data, nothing sent, no words added).

Test: `tests/EqlPathfinder.Engine.Tests/RouteRunAtTheEndTests.cs`.

## Reviews
- architect: 12-02 (Sonnet), one must fix and three should fix. Must fix: a pin at a level an earlier pinned run plays whole found no leg (`Legs.First` in `RouteShape.Shape` would throw); fixed, the pin holds that level, with a test. Should fix: Ask's bar decided "whole" from from/to on the page, so the engine now marks the stop (`RouteStop.Whole`, `whole` on Ask's legs); a mid-route whole run had no test, now it has one; the race's level-by-level difficulty now reads the run's difficulty at its level, pinned in that test.
- designer: 12-02, no must fix, one should fix. Renders (Ask's route card, Home's Where to level card at 46 and 49, the snapshot's run-legs shot) show the route ends on the run, no empty leg, the run as a box over 49–50, Home's then-line "then Plane of Hate D0 ◆, one run at 49"; a run worth less than a level keeps its slot. Should fix: on a long route the run's box was too narrow for "D0 ◆" and lost its ◆; fixed, a token box under 4% of the bar shows "◆" alone, as Home's strip does. Two findings outside this row went to docs/debt.md.
- lead: 12-02, findings acted on and read by the lead, no second review (no must fix changed how the route is shaped beyond the pin's fallback).
