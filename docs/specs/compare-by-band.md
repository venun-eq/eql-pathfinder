# Compare by band: Home judges each stretch of levels against your usual there

**Why:** Home and the overlay give a whole relevel one word ("mostly D4", "mixed") and race it only against relevels with
that word, so a relevel played D4 to 32 and then D0 (report #26, relevel 8) has nothing to compare against. The design is
signed off in [routes-design](routes-design.md) ("Home, releveling", "Off your route", "The overlay"); not copied here.
Built behind the beta (Join the beta + a beta build); everyone else keeps today's Home and overlay.

## Done when
- [x] Relevel 8 (D4 10-32 with 27-28 never gained, then D0 to 44) is judged place by place over the levels gained, each against `RouteModel.Usual`: 12 min behind on D4, 21 on D0, 33 together; the verdict carries both totals - `Relevel8IsJudgedPlaceByPlaceAtItsOwnDifficultyOverTheLevelsGained`, `TheVerdictCarriesBothTotalsOverTheJudgedLevels`
- [x] The route Home names is read from the route ahead, run by run (a route that leaves D4 and comes back says so), and the off-route notice names the route's own switch level - `ARouteThatLeavesD4AndComesBackIsDescribedRunByRun`, `TheOffRouteNoticeNamesTheRoutesDifficultyAndWhereItChanges`
- [x] A crawl that gained no level joins the stretch before it, its minutes counted there - `AZeroLevelCrawlJoinsTheStretchBeforeIt`
- [x] A stretch with no usual at all says so and stays out of the verdict; one with part of its levels covered is judged on those - `LevelsWithNoUsualAreNamedAndLeftOut`
- [x] A stretch that rests on players who share is tagged shared - `AStretchOnSharedNumbersIsTagged`
- [x] "To go" is your usual along the route ahead at your XP; a cap past the numbers (Kunark 55) gives hours to 50 and names 51-55 with no hours - `ToGoRunsTheRouteAndNamesLevelsWithNoHours`
- [x] The switch is found where the new run of crawls began (CUSUM over crawl difficulty), not a fixed window: relevel 8 gives level 32 - `ChangePointFindsWhereTheNewRunBegan`
- [x] Off route needs an hour and 2 crawls: one stray crawl, or 59 min, shows nothing - `OneStrayCrawlIsNotASwitch`, `UnderAnHourIsNotYetOffRoute`
- [x] A difficulty the route has at those levels, and a relevel played one way from the start, are on route - `PlayThatMatchesTheRouteIsOnRoute`, `ASteadyRelevelHasNoChangePoint`
- [x] Home (beta only) reads "N min ahead of your usual", "to go on your route" (travel included), the route line, one split row per place, and the off-route notice (gold; "Fastest from here" and "Keep my route") - seen in home-band, home-band-lower and home-off-route
- Not built here: the overlay (its WPF rows stay with overlay-rows, docs/queue.md Next #8); Home only

## Edge cases (docs/quality.md)
- **Nothing yet / too little:** no usual at a level is listed, never 0; the verdict covers the levels that have one; none at all: no verdict, grey.
- **Same name, different thing:** "usual" = `RouteModel.Usual` (yours blended with players who share, all trios, at this trio's XP per level).
- **Cap (docs/design.md 25):** the level never passes the cap: a relevel ends at the ding, a crawl 48-50 counts to the ding (its minutes after it, when known, count for nothing) and a crawl 50-50 counts for nothing - `ARelevelEndsAtTheDingCapBarCrawlsCountForNothing`. Every range runs to `CapNow`; levels past the numbers (51-55 on 12-08) are gaps, "no hours yet".
- **A crawl that gained nothing / out of order:** folded into its neighbour; crawls are taken in time order.
- **Off the beta / old apps / the job / privacy:** nothing stored or sent; computed at view time.

## The design's choices made here
- The route Home follows is Balanced (the design's default with no finished relevel) until routes-you-can-shape saves a choice; "Like you play" and pins are its.
- "Fastest from here" and "Keep my route" are this relevel's, kept on the page (localStorage), not in settings; the engine sends the Balanced and the Fastest route ahead and the page picks.
- Change-point: single-shift CUSUM, split again on the tail; off route = the last run has >= 2 crawls, >= 60 min, in a difficulty class (D3-D4 vs D0-D2) the route doesn't have at that level; a relevel with no change-point is never off route.
- Not built here: "Your best played this way", the shared-usual footnote's player counts (the race keeps today's best).

## Where
- `src/EqlPathfinder.Engine/Analysis/BandCompare.cs` (new: `BandCompare`, `SwitchDetector`), `tests/EqlPathfinder.Engine.Tests/BandCompareTests.cs`
- `TrackerService.Queries.cs` (`reinc.bandHome`, beta only), `web/js/home.js`, overlay, `docs/code-map.md`, `docs/calculations.md`, `docs/pace.md`

## Reviews
- architect: (11-25) two must fix: Judge charged the usual for levels no counted crawl gained (relevel 8's hole at 27-29, so "ahead on D4" was really 12 min behind); the route line's `hardUntil` said "D4 all the way" and the off-route notice ignored `RouteSwitchLevel`. Should fix: the cap test couldn't happen in play; the page did its own sums. All four fixed by a fresh engineer (55a32a7).
  Second look (55a32a7): A1-A4 fixed, relevel 8 worked by hand (D4 12 behind, D0 21, 33 together), the four rewritten tests keep their meaning. No must fix. Debt lines: off-route judged against Balanced after "Fastest from here"; the run-by-run test doesn't pin travel minutes (4ac3866).
- designer: (11-25) four must fix: Home's hero, Up next and race disagreed (6.7 h vs 6.4 h); "3.9 h to 34" beside "4.3 h so far"; one split row lumped four places; the off-route button opened Ask instead of "Fastest from here", and had no render. Seven should fix (strip labels, units, the to-go (i), shared tags, rounding, wrapping, "No usual yet"). All fixed by the same engineer, re-rendered with `home-off-route` added. The user chose the architect alone for the second look. Debt: place-by-place judges D4 in T5-eq/h; the verdict sits below Parked relevel.
