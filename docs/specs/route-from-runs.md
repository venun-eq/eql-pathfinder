# The route built from runs (part 2 of routes-count-crawls)

**Why:** Part 1 gave the engine one answer for how many runs a place takes (`CrawlMatrix.For` -> `CrawlCount`). The
route still chains stops by levels, prices a token run from the nearest clear however far, and picks token places one
at a time ([routes-count-crawls.md](routes-count-crawls.md), "Found on the user's real route"). This part builds the
route from runs, in the engine only. **Tier:** standard. **Size:** 300k first guess, 0.6M to 0.9M by the route-work rule.
**Nothing new stored, nothing sent.** If the route needs a stored fact it lacks, stop: that is the risky tier.
**Where it differs from part 1's spec:** it doesn't; it fills what crawl-matrix.md's fifth question left to this part.

## What today's pages show after this part alone (architect's line before code)
No page script changes, so pages read the old fields in today's words. What moves: a stop's `hours` is its count's
minutes / 60 (the matrix's guess, not the level time), `to` is where the finished crawl ends (a whole level, never
inside a crawl), and the next stop's `from` is where that count reaches. So times and levels can differ a little
from today and the "to 43" line stays true; no page says a count, "≈ 2 runs" waits for part 3. An open-world stop is a
leg named by its zone with no run marks, in minutes; today's pages draw it as a leg of levels. Parts 2 and 3 go to
the beta together; this look-in-between holds no new words.
Architect: agreed, with two corrections. `from` of stop n+1 is stop n's `to` (whole levels, no gap on the strip);
the reach is `fromAt`, which no page reads yet. The token chips' "+N min" become each run's share of the chosen set
(fault 2), so they can differ from today's one-at-a-time prices. A hunt reads as a leg at difficulty 0, as today's
open-world legs do: the engineer checks Ask and Home draw no "D0" after "open world" (a look at the fixtures, no page
change). All of it is behind the routes beta switch.

## Done when
- [x] A dungeon stop's count, minutes and level reached are `CrawlMatrix.For`'s own answer for its place, difficulty, start and end levels - test: the stop's `Count` equals `For` on the same facts
- [x] A stop's `hours` = `Count.Minutes / 60` whenever there are minutes; none worked out in `RouteShape` - test per reader below
- [x] Each stop starts where the last ended: `fromAt` of stop n+1 = the reach of stop n's count (point 3) - test on a three-stop route
- [x] Fault 1, the far clear: a token run's difficulty and time come from a crawl compared with the level and trio; one far clear is a guess (`guess`), not the deciding number - test fails today (made-up D4 clear 16 levels away priced a 48 run). Architect: a token run is priced by the matrix's one-run answer within `Window` at each difficulty the way allows; the far clear only when no difficulty there has one, then `count.source` FarClear and `guess` true. Tests: a D1 run at 46 beside a D4 clear at 32 prices the run at 48 from the D1 run (today the D4 clear; the engineer shows it red on main first); with the D1 run gone, the D4 clear prices it as FarClear, from 32, `byOthers` true when its trio isn't the asked one
- [x] Fault 2, token places as a set: three places where one-at-a-time cheapest-first costs more than the best set (made-up: the first pick's run reaches the cap, so a run placed after it shortens nothing; each run's XP counted only where it still shortens the route), and the chips' "+N min" add up to the set's cost - test fails today. Not the 12-02 numbers as they stand: there the greedy set (+21) was already the cheapest of the three listed (+44, +45); what was wrong is the Hole's "+26" alone
- [x] An open-world stop has `count` null, a time, and appears only where hunting beats every crawl on the way's measure - tests: appears; absent when a crawl wins
- [x] Motes, Balanced and Fastest choose as today, in runs - tests: same choices on today's fixtures
- [x] Runs left on the stop being played now: a second `For` from where the player stands, in `NowAnswers` - test
- [x] No `.js`/`.mjs` under `src` or the pages changes; `PageDataTests` lists the new fields on `legs`, both strips and `NowStop`

## Settled points (architect's line before code)
1. **Where the next stop starts: `ReachesMost`, taken after the High-th run.** The stop ends on a finished crawl at the
   pool's least XP per run (most runs); the next count then never starts above where play can leave you, and a high
   estimate can't hide a run. Cost: the next stop may count one run more than a lucky player needs. Fewest-runs
   (`ReachesFewest`) would shorten the route by assuming good luck; the rule is a range, never a verdict. The page's
   count still shows the range `Low`-`High`; only the chain uses this one level (`fromAt`).
   Architect: agreed. `ReachesMost[High-1]` is always at or past `To`, so the chain never stops short; it is not the
   lowest end play can give (a mix of runs can end at `To` itself), so call it the slow path, not a floor. The stop's
   `hours` (the range middle) and its reach (the High-th run) differ on purpose: one is the time to expect, the other
   where the next count may safely start. Stop n+1's `from` is stop n's `to`; a stop whose `fromAt` is already at or
   past its own `To` is dropped, not drawn as 0 runs.
2. **The open-world stop's time: the player's own per-level time at that zone** (the `PerLevel` source, `Count` null),
   else the stand-in the design drew; it carries `hunt` true and ends on a whole level, not a crawl. It enters the solve
   as a leg, not as a run, so the next stop starts at its `to`. "Beats every crawl on the way's measure" = fewer hours
   for Fastest, more Major-eq for Most motes, the Balanced trade, each against the best crawl stop for the same levels.
   Architect: changed on one point. No stand-in time in the engine: the design's was a picture's placeholder, and a
   made-up number shown as a time breaks rule 2. The hunt's minutes a level are the zone's own cell, today's owner
   (your hunts there within `Window` levels, else players who share); with neither, no hunt stop. Its `hours` =
   that time x (`to` - `fromAt`), set once where the stop is built; its second line reads `why`, as today's legs do.
   The rest agreed, measured on the same levels (`fromAt` to `to`) for both.

## A stop's page data (the JSON the pages receive; camelCase as `PageJson.Options` writes it)
Final (architect, 12-03). Part 3 builds on this list; a name or null case changed after it is a line in both specs.

**Ask's `legs` (`RoutePage`), from `RouteStop`.** Today's, unchanged: `place` (never null; a hunt: "Zone · open
world"), `name`, `difficulty` (0 on a hunt), `from`, `to` (ints; `from` = the last stop's `to`), `hours`, `t5`,
`levelsPerHour`, `t5PerHour` (null with no rate), `run`, `token`, `pinned`, `source`, `levelsPlayed`, `share`, `words`
(today's, until part 3), `ding`, `at` (null when no place yet), `try`, `tryWords`, `price`, `know`, `note` (each null
unless a try or See the world), `ratesRough`, `whole`, `why` (string, null on a token run, a try, a pin), `nextBest`
(string, null as today).
New:
- `count` (`CrawlCount`, `For`'s answer as given): source Here/OtherDifficulty/OneRun/Shared with `low`/`high`/
  `minutes`; PerLevel with those null (source 4: "no runs counted here yet"); **null on a hunt** and where `For` gives
  none. A token run's is the matrix's one-run answer (`low` = `high` = 1), FarClear when it comes from a clear outside
  `Window`.
- `fromAt` (double, where the stop starts: the bar's own fraction on the first stop, else the last stop's `reachesAt`).
- `reachesAt` (double: `count.reachesMost[high-1]`; `to` on a hunt and where `count` is null or PerLevel).
- `hunt` (bool: an open-world stop; `count` null).
- `guess` (bool: the count is shown with "≈": source OtherDifficulty, OneRun, Shared or FarClear; false on Here,
  PerLevel and a hunt).
- `byOthers` (bool: the counted crawls are none of them the asked trio's; "by other classes" on a far clear).
`count`'s members are part 1's (`source`, `low`, `high`, `minutes`, `minutesLow`, `minutesHigh`, `reachesFewest`,
`reachesMost`, `crawls`, `fromLevel`, `toLevel`, `difficulty`, `timeMayBeOff`); `check` never sent. `CrawlSource`
gains `FarClear` last (written by name). `hours` = `count.minutes / 60` when `minutes` isn't null, else the level time.

**Strip boxes (`StripBox`: Ask's `strip`, Home's `strip` in `TrackerService.Route`, `RouteAnswer.First`).** Gain
`count` (the box's stop's; null on a box joined from two stops, a hunt, and as above), `hunt`, `guess`, and `runsLow`
/ `runsHigh` (int?: the joined stops' `low` and `high` summed in `Strip`, the only sum; null when any has no runs):
the strip's ticks read these, no page adds counts.

**`NowStop` (Home's Where to level and Up next, the overlay's Next).** Gains `count`, `hunt`, `guess`, `byOthers`
(as the stop's), `hours` (double?, the `First` box's, travel included: the overlay's "Hunt to 26 · ≈ 25 min"), and
`runsLeft` (`CrawlCount`: `For` from where the player stands to the stop's `to`; on the first stop only, null on the
rest, on a hunt, and where `For` gives none or PerLevel).

## Readers (one owner per number; a test that each reads the owner)
| Number | Owner | Read by (test each) |
|---|---|---|
| Runs, minutes, level reached, source | `CrawlMatrix.For` via the stop's `Count` | Ask legs, Home, Up next, overlay, token chips (part 3 only reads `count`) |
| A stop's hours | `Count.Minutes / 60`, set once where the stop is built | Strip, `RouteAnswer.Hours`, way cards, Plan board |
| Where a stop starts / ends | `fromAt` / `reachesAt` set in the solve | the next stop, `NowAnswer`, `ReachesTo` |
| Runs left on now | `NowAnswers` second `For` | Home, overlay |
| Run ticks on a joined strip box | `Strip` (`runsLow`/`runsHigh`, the one sum of counts) | Ask's and Home's strip |
| A token run's one run | the matrix's one-run member (part 1's class, its own test) | token chips, `legs` |

## Kunark day one: what a player at 51 and up sees (lead's requirement, 12-03)
Today (route-kunark-day-one): a trio at 51 whose new open-world zones have no per-level numbers gets a relevel 51 to 55
and a route with **no stops**: the levels with no numbers are gaps ("no numbers yet"), no hours, no strip box, "to go"
counts levels. After part 2 the same: a stop is built only from a leg with numbers (a count, or per-level time) or a hunt
that has the zone's own per-level time, and a day-one zone has neither, so **nothing is drawn, no hunt, no invented
count**; nothing changes for them. Held by `KunarkDayOneStopsKeptWithoutNumbers` (made-up cells up to 50 only).

## Edge cases (Cases that have bitten)
- **Nothing yet / too little:** no crawl at a place: `count` source PerLevel or none, `hours` from the level time, no
  invented count. A first-run player: no stop shows "0 runs".
- **A crawl's time in a test:** made-up crawls span several levels with short crawls of other places beside them.
- **Rules change:** pre-nerf clears stay raw as part 1 has them; a token run is still one whole crawl.
- **Relevel changes the bar:** a stop's count is asked per trio and rank; nothing cached across them.
- **Cap and Kunark:** `To` held at the cap; at 51-55 only runs started at 51 and up count; XP at the cap is banked.
- **Old versions / sharing:** nothing sent or downloaded; shared-runs seam stays empty.
- **Window/150%:** none, no page changes.

## Where
`Analysis/RouteShape.cs` and `RouteAnswer.cs` (stop built from `For`, set pick, hunts, `fromAt`/`reachesAt`),
`RouteModel.cs` (`ClearFor`, `TokenDifficulties`: the far clear), `NowAnswer.cs` (`runsLeft`), `TrackerService.Route.cs`
(the matrix and `RankByLevel` into the inputs). Tests: `RouteShapeTests`, `RouteRunTests`, `NowAnswerTests`,
`PageDataTests`. Release note `docs/releases/next/route-from-runs.md`; code-map and docs/pace.md lines.

## Decisions
- **Tier: stays standard.** Nothing stored (no column, no re-read), nothing sent or downloaded, no server, no update
  path; `FarClear` and the new fields reach only this PC's pages. Taking it back is a revert. If the solve needs a fact
  the store lacks, stop: risky.
- **The one-run member.** A token run is one crawl, not a count to a level, so `For` can't price it without a second
  formula (`minutes` / middle count). The matrix gets one member for a single run at a place and difficulty from a
  fractional level (its median crawl, its reach at least and most XP), with part 1's sources and window; the far clear
  is its last source. One owner for a run's length.
- **Part 3 starts on the list above,** under the fifth question's four conditions: no page script here, part 3 not in
  `RouteShape`/`RouteAnswer`/`RouteToGo`, the source line one engine member reading `CrawlCount` (and `byOthers`,
  `hunt`'s `why`). Home's "1 done here" has no owner in this list: part 3 names it (today's crawls-here count on Home,
  or part 4's record) before it draws it.

## Built so far (engineer, 12-03)
Red before green on the unfixed code (stubs only, wiring off): every test of `RouteFromRunsTests` but the Kunark one failed
on its assertion, among them fault 1 (`ATokenRunIsPricedFromTheRunWithinTheWindowNotFromAFarClear`: D4 clear 5 min won over the
D1 run's 20).

Status at hand-back (committed, `RouteFromRunsTests` 8/8 green): done = matrix `OneRun` + `CrawlSource.FarClear`; `RouteInputs`
`Crawls`/`RankByLevel`/`BaseCap`; token cells repriced by `RouteModel.Repriced` (fault 1); stops carry `count`, `fromAt`, `reachesAt`,
`guess`, `byOthers`, `hunt` (never true yet); `RouteAnswer.Hours`/`HoursToReach` sum the stops; strip `count`/`runsLow`/`runsHigh`;
`NowStop` `count`, `hours`, `runsLeft`; TrackerService wiring; Kunark day one held.
Left: (1) three older tests red because the cards' and the token's hours are still level-based while the answer's stops are
counts: `WhereToLevelTests.HomeAndTheOverlayNameOneFirstPlace...`, `RouteOneAnswerTests.ACardAndItsTokenLineAddUpToThePick`
(6.04 vs 6.16), `ChestInTheLevelTests.TheRoutesHoursStartFromThePlaceWithTheChest`: cards/`Card`/`TokenCost` must read the same
counted hours; (2) fault 2 (token set) not built or tested; (3) hunt stops (needs the zone's own cell as an input) not built;
(4) `PageDataTests` field list, `NowAnswerTests`, release note, code-map and pace.md lines; (5) `runsDone` on `NowStop` waits for part 3's designer.

## Built, second engineer (12-03)
Done: one owner for hours (`RouteAnswer.CardStops`/`CardHours`/`CardHoursReaching`, token cost from the stops); fault 2 (swap search, `TokenPlacesAreChosenAsASetNotOneAtATime`); hunt stops (`HuntOver`, tests); page fields (sourceLine, countInfo, hunts null-or-set, chip count/hours, strip runsLeft, noCrawls); release note, code-map, pace.md.
Left: red after the last run: `MidLevelToGoTests.TheFirstLegsTimeCountsOnlyWhatIsLeft...` (expects level-based 1.1495 h), `OneRelevelNumberTests.EveryViewShowsTheSameHoursToGo(mostMotes)`, `RouteFromRunsTests.TheFirstBoxAndTheFirstNextStopCarry...` (my new test; RunsLeftNow null in its made-up case), `EveryFieldMovesTheKey` (fixed in the last commit, not rerun). Not built: runsDone (dropped), way's choice still on level-based hours (debt), hunts do not fill gaps with no dungeon numbers, the shared open-world list comes from `community.For("open", ...)` (untested).

## Closed out (third engineer, 12-03)
Red before green, fault 1: `ATokenRunIsPricedFromTheRunWithinTheWindowNotFromAFarClear` failed on its assertion with the stubs only (D4 clear 5 min won over the D1 run's 20 min; see "Built so far"). Fault 2: `TokenPlacesAreChosenAsASetNotOneAtATime` run against `RouteShape.cs` of 81c745ac's parent (only `ValueOfHour` made internal so it builds): Failed, Expected places B and C, Actual A and B (the one-at-a-time pick); with the set search it passes.
Hours to reach: with no gap every stop counts (`HoursToReach`, `CardHoursReaching`), so a token run at the cap is in the overlay's hours as in Ask's and Home's (`EveryViewShowsTheSameHoursToGo(mostMotes)` was 6.04 vs 5.25).
`MidLevelToGoTests` re-baselined to 0.575 h (counted runs; a quarter of a level never shortens a crawl); its point, what is left never costs more than the whole level, is asserted.

## Review fixes (architect's four must fix, done 12-03)
1. **Done: the way's choice.** For Fastest and Balanced, `RouteFor` counts the other two ways' routes (Choice only changed) and keeps the best on the way's own measure. Tests: `FastestAndBalancedKeepTheBestCountedRouteOfTheThreeWays` (32.00 h before, 4.33 h after) and the seeded gate `RouteWaysMeasure.TheWaysNeverContradictEachOtherInCountedHours`; the measure now finds 0 of 300 with Fastest slower (was 58).
2. **Done: token chips.** `RouteAnswer.TokenChipHours`: each chip's share of the counted `Token.Hours`. Test `TheTokenChipsExtrasAddUpToTheCountedTokenLine` (0.159 h before, 0.333 h after).
3. **Done: Major-eq has one owner.** `T5`, `CardT5`, `CardT5Reaching` sum the stops. Test `MajorEqIsTheSumOfTheStopsWhenAHuntReplacesAStop` (600 before, 25 after).
4. **Done: the two hour differences.** The try's `ExtraHours` and See the world's `HoursVsBalanced`/`T5VsBalanced`/`VsBalanced` come from the counted stops. Tests `ATryYouHoldCostsTheCounted...`, `ADrawnTryCostsTheCounted...`, `SeeTheWorldsHoursAgainstBalancedAreTheCountedHours`. The try's draw limit stays the solver's decision. The cost of the search itself (a way's card chosen among three) is not priced in counted hours: debt.

5. **Done: the player's way stays theirs.** `RouteFor` keeps `ask` as the player's; only the card's and token route's shapes use the winning way's Choice, and the alternatives are counted with the player's ask. Test `FastestAndBalancedKeepTheBestCountedRouteOfTheThreeWays` (Ask.Choice was MostMotes) and guard `AHuntIsWeighedByTheWaysOwnMeasure...` (not red before: it passed on the old code too).
6. **Done: one `Best(ask)`.** The card, the try's comparator and See the world's Balanced all take the kept shape from it; `Measure` runs once per alternative. Test `ATrysCostIsAgainstTheKeptRouteNotTheSolversOwnShape` (Fastest: -16.3 h against 7 h after fix 5 alone); `SeeTheWorldsDifferenceIsAgainstTheBalancedCardsCountedHours` (review: Quick Keep at 35 Major-eq an hour so Balanced's kept shape flips; red without `Best` there, 0 h against 27.67 h).

## Open points (debt, not this branch)
- (Fixed above, review fix 1; the measurement below is from before it.) The way's choice compared level-based hours inside the solver. Measured (`RouteWaysMeasure`, skipped, run by name): 300 made-up scenarios (seeded; 7 places, 1-2 difficulties each, 0-3 crawls each at random lengths and minutes, start 10-45, 6-14 levels): Fastest shows more counted hours than the better of Most motes and Balanced in 58 (19%); worst gap 8.27 h = 59% of the 13.97 h shown, against that route's own minute range of 12.0 h; the gap is inside the range in 30 of the 58, so not always. The made-up crawl times are wilder than a real player's, so read the rate as an upper bound; the real database was not used.
- Hunts are a replacement made after the solve (`HuntOver`), not a leg in the solve: they never fill a gap with no dungeon numbers, and the choice above does not weigh them.
- The shared open-world list comes from `community.For("open", ...)`, untested.

## Reviews
- architect: four must fix. (1) The way is picked on level-based hours while every number shown is counted, so Fastest can show more hours than Balanced (19% of 300 made-up cases): in `RouteAnswers.RouteFor`, for Fastest and Balanced, shape the other ways' asks (Choice only changed), count each with `StopsOf`, keep the best counted card on the way's measure, its own on a tie; a fixed case from `RouteWaysMeasure` as the test. (2) The token chips' `extraHours` (`TokenFit.ExtraHours`, `RoutePage`, read by askroute.js and leveling.js) are solver hours, while the card's token line (`Token.Hours`) is counted: with crawls handed in they no longer add up, and `TokenPlacesAreChosenAsASetNotOneAtATime` has no crawls so can't see it; give each chip its share of the counted `Token.Hours` from the engine. (3) Major-eq has two owners: `RouteAnswer.T5`, `Card.T5Reaching` (cards, Less) are the solver's, while the stops' T5 changes when a hunt replaces a stop or a stop is dropped; sum the stops, as `Hours`/`CardHoursReaching` do. (4) Two hours deltas still read the solver: the try's `ExtraHours` (RouteFor, both try branches) and See the world's `dh` (`RouteExplore.WorldOf`); give them the counted stops' hours (the try's draw limit may stay a solver decision). Should fix: `MidLevelToGoTests` now passes with the start fraction ignored; also assert the first leg's `fromAt` is about 36.25. Fixed here: the release note's `job: false`. Sound: nothing stored or sent, no page script, key exemptions for `Crawls`/hunts backed by `CellsRevision` and `_routeCrawls`, swap search one round of need x places-left fills, hunts gated on the zone's own cells, Kunark day one held.
- architect, second review (12-03): fixes 2 (token chips) and 3 (Major-eq) hold and their tests fail without them; 1 and 4 leave two must fix open. (a) `RouteAnswers.RouteFor` sets `ask = alt`, so a Fastest or Balanced answer's `Ask.Choice` can be another way's: Home's cap leg (`TrackerService.LegAsk`) is then planned for Most motes, `HuntOver` weighs hunts by that way's value of an hour, `StopFacts` prices the next best with Major-eq on a Fastest card, and the token route is shaped for the other way. Keep `ask` as the way's, carry the winning Choice only into the card's and the token route's shapes, and count the alternatives with the way's ask; test that the fixed case's Fastest answer keeps `Ask.Choice` Fastest. (b) The try's comparator (`model.Shape(ask with { Held = null })`) and See the world's `balanced` (`model.Shape(ask)`) are one way's solver shape, while the answers they are compared with keep the best of three: when the kept shape differs, `ExtraHours` is not the try-off route's difference (RouteTry's own contract) and `HoursVsBalanced` is not the Balanced card's (two owners, beside `RouteCards`' world `Less`). Factor the choice into one `Best(ask)` and use it for the card, the try-off comparator and See the world's Balanced; test each with a case where the kept shape flips. Cost: about 1.5 ms an answer on the gate's 7-place cases, and answers are kept by inputs key: acceptable; if a real profile says otherwise, shape the three ways once per inputs (`CardsFor`). Fixed here: #46 now asserts a share run sits on its tick (to == from) instead of skipping it. Sound: MidLevelToGoTests' 0.825 h is Balanced's kept route and `fromAt` proves the start fraction is read.
- architect, third review (12-03): pass. Both must fix closed: `ask` is never replaced (`Best` returns the winning Choice only to the card and the token route, and `LegAsk`, `HuntOver`, `StopFacts` and the counts read the player's ask), and the card, the try-off comparator and See the world's Balanced all come from `Best`. The token route shaped with the winning Choice is right: it is the card plus the token's runs, counted with the same ask, so the chips (shares of the counted `Token.Hours`) add up. `RouteWaysMeasure` (run by name, Skip lifted locally): Fastest slower than the better of the other two in 0 of 300. Fixed here: the See the world guard was not red without `Best` (Balanced's solver shape already was its kept one); Quick Keep at 35 Major-eq an hour flips it, red without the fix (0 h against 27.67 h). The hunt guard is never red (also with `shapedAsk` passed to `StopsOf`), but the `Ask.Choice` assertion covers every reader of the one `ask`: kept as a guard. Should fix: See the world's own card is still the solver's shape (`world != null ? model.Shape(ask)`), so on the flipped case it shows 27.67 h over Balanced from the level-time pick, not from the new places, and its per-stop prices compare level hours; shape it with `Best(ask)` (Held carried) and build `WorldOf` from that card.
