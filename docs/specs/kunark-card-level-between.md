# kunark-card-level-between

Queue row 61. Tier: small.

## Why

On Kunark's first night Home's Where to level card can say "≈ 20 min to 53" and "no hours yet for 53–55" while the
route's only leg ends at 52: the level 52 → 53 is in neither answer (docs/debt.md, chest-xp-in-the-level review,
12-02). A gap at level L in `RoutePlan.Gaps` is the step L → L+1 with no number, but `RouteAnswer.ReachesTo`,
`RouteAnswer.Ahead` and `BandCompare.Ahead` took `Gaps.Min() + 1`, one level past where the hours stop.

## Done when

- [x] The level the hours run to and the level "no hours yet" starts at are the same one, the first gap level
  (`Gaps.Min()`), which is where the legs end.
- [x] The engine names it: `RouteAnswer.ReachesTo`, and `RouteToGo.NoHoursFrom` is that same value; `BandCompare.Ahead`
  gives the same level. The page draws `reachesTo` and `noHoursFrom` as they come (engineering rule 14).
- [x] No new words: the card's lines are unchanged, only the number in them.

## Readers

- `RouteAnswer.ReachesTo` (owner) → `RouteToGo.ReachesTo` → home.js `bandToGoCard` ("≈ 20 min to 52"), Up next
  (home.js ~683, "50 → 52"), `TrackerService.Route` `reachesTo`. Test: `RouteReachesToTests`.
- `RouteToGo.NoHoursFrom` (read from the same `ReachesTo`) → home.js `bandToGo` ("no hours yet for 52–55") and the
  where card's `cap` ("no hours yet for 52–55" under the hours). Test: `RouteReachesToTests`.
- `RouteAhead.NoHoursFrom` (`BandCompare.Ahead`) → same rule. Tests: `RouteReachesToTests`, `BandCompareTests`.

## Cases that have bitten

- One number, one owner (engineering rule 14): the page subtracts or adds nothing; `NoHoursFrom` reads `ReachesTo`.
- An existing test asserted the off-by-one (`BandCompareTests.ToGoRunsTheRouteAndNamesLevelsWithNoHours`, 51–55
  while the hours stop at 50): corrected to 50–55.

## Reviews

- architect: (Sonnet, 12-02) no must or should fix; every Gaps reader already treats a gap at L as L → L+1, and home.js draws `reachesTo`/`noHoursFrom` as they come. A route with no legs and a gap inside a route, plus `BandCompare.Ahead(plan)` called only by tests, went to docs/debt.md. Its release-note wording suggestion was taken.
