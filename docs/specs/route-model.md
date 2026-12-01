# Route model: your usual per stretch and difficulty, and the route each choice picks

**Why:** Players see nothing new from this branch (beta, engine only). It is the numbers every later routes draft reads:
for each level and difficulty, how long it takes you and what it earns (yours blended with players who share), at your
XP penalty, and the route Most motes, Balanced or Fastest picks from them. Design and decisions:
[routes-design](routes-design.md) ("The numbers", "How the numbers are worked out"); not copied here.

## Done when
- [x] A level's cell at a difficulty blends your visits with players who share: nothing of yours is all shared, 3 visits against a well-covered shared cell count half each, and with no shared cell it is yours - `BlendLeansOnSharedUntilYouHaveVisits`
- [x] A cell is the best place at that difficulty: highest T5-eq/h at a farmed difficulty (D3, D4), fewest hours a level at the others - `CellPicksTheBestPlacePerDifficulty`
- [x] Hours at each level scale by that level's XP penalty, T5-eq with them, levels/h falls - `HoursScalePerLevelByItsOwnPenalty`
- [x] A stretch's usual at a difficulty says its hours, T5-eq, levels/h and which levels have no number or are shared only - `UsualOfAStretchNamesItsGaps`
- [x] Most motes keeps the top difficulty, Fastest the quickest, Balanced switches where extra T5-eq per extra hour falls under twice the farm rate - `MostMotesNeverSwitchesBalancedSwitchesWhereTheTradeFails`, `FastestIsTheQuickestRoute`
- [x] The XP penalty stretches both sides, so Balanced's switch level doesn't move, only the hours - `ThePenaltyMovesHoursNotTheSwitchLevel`
- [x] The most T5-eq per relevel hour, by Dinkelbach's method, equals the best of every route tried by brute force - `DinkelbachFindsTheBestRatePath`
- [x] The switch-level rows (D4 to 45, then fastest ...) have hours, T5-eq and T5-eq lost per hour saved - `SwitchRowsListHoursAndTheTradeEachWay`
- [x] A route from 1 to a cap that isn't 50 works, and levels with no number are gaps, left out of hours - `TheCapIsNotHardCoded`, `LevelsWithNoNumbersAreGapsNotZeros`
- [x] The farm rate is re-measured and its numbers are recorded below (no code)

## Edge cases (docs/quality.md)
- **Nothing yet / too little:** no cell at a level is a gap (listed, never 0 h). One shared visit weighs as one prior
  visit, so a thin cell never dominates a well-visited one. A place with no minutes at a level is not a cell.
- **Play the log never saw / rules change:** the caller picks the slice (all time or since the patch); the model reads
  rank-0 numbers as `PlaceLevels` holds them and applies the penalty itself, per level.
- **Same name, different thing:** a place's difficulty comes from its "D<n>" suffix; open-world and difficulty-less
  places are not leveling cells.
- **Kunark / cap:** levels run `from` to `to` as given; arrays of 49 or 54 both work.
- **Old apps / the job / privacy:** nothing stored, sent or changed. Computed at view time from the `PlaceLevels` the app
  already builds (docs/pace.md).

## The design's choices made here
- Blend weight: yours = n / (n + min(shared visits, 3)). 3 is the 3-visit rule: at your 3rd visit yours and a
  well-covered pool count equally, and a pool of 1 visit weighs as one. Shrinkage toward the pool by visit counts, as in
  the design; no variances are estimated (too few visits a cell).
- Value of an hour = k x farm rate; k = 0 Most motes, 2 Balanced, Fastest = the quickest option. That test is separable
  by level, so one pass is exact. Dinkelbach's method solves the self-referential case, the route with the most T5-eq per
  relevel hour (`BestRate`).
- Seam for later drafts: a level's options are a plain list of cells, so pins, token places and travel
  (routes-you-can-shape) filter and add to it; none are here. Switch detection is compare-by-band's.

## Re-measured 11-25 (farm rate; community-pool and production-data skills)
Fragments at 3.56 T5-eq. Community file (11-25 12:40, 12 players, 3504 crawls): the cap band has no since-patch rows, so
it is all time (pre-patch crawls included). D3/D4 at 50: Plane of Hate D4 23.8 T5-eq/h (29 crawls, 8 players), Plane of
Fear Solo D4 16.9, Nektropos D4 10.1 (97 crawls), Fear Solo D3 9.5, Nagafen Solo D4 9.1; crawl-weighted median 10.1,
hours-pooled 13.2. Own play since 11-10 at the cap (level 50, 3 min+, no raids): D3/D4 4 crawls, pooled 57.8 T5-eq/h
(median 4.0; one Nagafen D4 crawl 110); D0-D4 9 crawls pooled 16.5. So the default of 50 matches this player's pooled
D3/D4 on four crawls and is 4-5x what the shared cap crawls show. Nothing changes here (the model takes the farm rate as
an argument); the question for the user is in the report.
The user decided 11-25: the default farm rate stays at 50 T5-eq/h for now; routes-you-can-shape settles it once Ask shows the number.

## Where
- `src/EqlPathfinder.Engine/Analysis/RouteModel.cs` (new); `tests/EqlPathfinder.Engine.Tests/RouteModelTests.cs`
- `docs/code-map.md`, `docs/calculations.md`, `docs/pace.md`

## Reviews
- architect: (11-25) one must fix, read places through `PlaceLevels.Window` with zone gates (one formula); should fix: keep every place as an option for the switch test, a smallest sample when picking a place, take `Xp`; blend, gaps, Dinkelbach and tests sound; debt line for Ask's second blend (986bda3). All four fixed in 90ccf67 by a fresh engineer.
  Second look (90ccf67): window and gates, every place kept with thin ones ranked behind, `Xp` taken, re-pinned numbers recomputed and right. It asked for a closed-zone test; the lead added `AClosedZoneHasNoCellBelowItsGate` (15 tests pass).
- designer: not needed, the branch draws nothing (engine only, behind beta, no page or wording).
