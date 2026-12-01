# Help explains routes (beta)

**Why:** Routes pick a difficulty level by level, and nothing in the app says how. The design (routes-design.md, "routes-help")
asks for one plain line, how it picks in the player's own numbers, and the math behind an expander.
**Players:** the beta only. With the beta off, Help is as it was.

## What the player sees
A Help card "How your route is picked" (id `help-routes`), only with the beta on and a route in the page data:
1. `Your route is the difficulty you level at, level by level. Home compares each stretch with your usual there.`
2. How it picks: one example in the player's numbers, e.g. `D4 at 40 earns 95 more T5-eq than D2 for each extra hour it takes. Balanced keeps D4 while that beats twice the farm rate (2 × 50 T5-eq/h = 100), so Balanced leaves D4 at 40.`
   Then a line each: Most motes, Balanced, Fastest, Like you play, See the world (and that places you know little are tried now and then).
3. An expander `The math`: the test as a formula (k is 0, 2, and Fastest never keeps D4) and the data behind it (your visits, players who share from 3 players, travel from your logs).
With nothing to weigh the engine says so itself: no place with two difficulties (new character) `No example yet: it needs a few crawls at two difficulties for the levels ahead.`; two difficulties but none harder that also earns more `No example for the levels ahead: none has a harder difficulty that takes longer but earns more, so there's no trade to weigh.` With the beta on and no route yet the card still shows, with the first line.

## Done when
- [x] The engine says the example, from the one model and farm rate: where Balanced leaves D4 - `ExampleNamesTheLevelBalancedLeavesD4`
- [x] It says so when Balanced keeps D4 to the cap, and when D4 is never used - `ExampleSaysBalancedKeepsD4ToTheCap`, `ExampleSaysWhatBalancedPlaysInsteadWhenD4IsNeverUsed`
- [x] It says nothing when no level has D4 against something quicker - `NoExampleWithoutTwoDifficultiesSaysItHasNoDataYet`, `NoExampleWhenNoDifficultyIsHarderAndRicherSaysThereIsNoTradeToWeigh`
- [x] The page data carries it (`route.help.example`) - `RoutePageCarriesTheHelpExample`
- [x] Help shows the card in the beta with the engine's words, the five choices and The math expander - `HelpShowsTheRoutesCardInTheBeta`
- [x] Help shows the fallback line when the engine has no example - `HelpSaysThereIsNoExampleYet`
- [x] Beta off: no card - `HelpHasNoRoutesCardOutsideTheBeta`
- [x] Seen in `help-routes.png`

## Edge cases
- The example is Balanced's, whatever choice is in force: it is the only one with a test to explain.
- It is taken at one level (the level Balanced leaves D4), not a band, so the numbers are exactly the test the solver applied. Decision (user away): design showed "40-45"; one level keeps every word true.
- "D4" is the hardest difficulty up to 4 a level has; the thing compared with is Balanced's pick at that level, else the quickest option.
- D4 not both slower and richer than the other option: no example (the ratio means nothing).
- The farm rate is the engine's (default 50 until the player's own is known).

## Where
`Engine/Analysis/RouteHelp.cs`, `Engine/Pages/RoutePage.cs`, `web/index.html`, `web/js/help.js`, `web/js/core.js` (render call).

## Not doing
Help's structure (help-structure), the public docs link target beyond the existing docs.

## Decisions after review (user away)
- The example reads Balanced's `RouteCard` (pins, token places, travel, try in it): it leaves D4 at the card's `HighTo` (last step at D4 or above + 1), keeps it to the cap when that is the cap, or plays another difficulty from the first level when it never uses D4.
- A ratio that rounds to the threshold is shown with one decimal (`earns 99.6 ... beats 100`).
- The math: your visits count n / (n + at most 3 of theirs), so half yours at the 3rd visit; players who share count from 2 players (`CommunityRules` default, `Blend` adds no floor).
- Farm rate line under the example is `farmRateNote()` (rate, source, Settings link).

- Second review: a sentence is only said at a level where the test and Balanced's card agree (keeps: card plays D4 and ratio beats k × farm rate, exact; leaves or plays instead: card plays another difficulty and ratio does not beat it). The turn level comes first, then the nearest others (ending "Balanced plays D4 at 18"). "D4" is exactly D4, never D3. Where none agree: `RouteHelp.NoSimple` ("Your pins, token places and travel shape this route more than the trade does, so there's no simple example.").
- Rounded numbers that would read the wrong way (or tie) show one decimal on ratio, rate and threshold (farm 50.4: `2 × 50.4 T5-eq/h = 100.8`).
- help.js no longer holds the no-example words: with no route data only the static first line and the choices show (test `HelpShowsTheCardInTheBetaBeforeThereIsARoute` now asserts no "No example").

## Reviews

- architect: first review, 4 must + 1 should (the example re-solved Balanced against rule 14 and took the first non-D4 level; "your route" wording; a test that only checked the key; wrong math bullets; fallback words chosen by the page): all fixed. Second review, 2 must + 3 should (an ending that could contradict its numbers under a pin; D3 named as D4; rounding against the exact threshold; stale test names; a page copy of the no-data line): all fixed in 14ac186, read by the lead from the engineer's report and its tests.
- designer: 3 must + 4 should + ideas (Balanced named, not "your route"; farm rate with unit and its source; the visits/players math corrected; a fallback true in every case; "exact" dropped; "more than D1"; the card shown before there is a route): all fixed. The players-who-share count follows the code (2), not the review's 3.
