# Page tests pass every run

Queue #95, small. Nothing players see: a finish and a release run stop failing at random.

## Why

A full run of the engine tests went red at random and green on the same code: on 12-03
`KunarkRehearsalPageTests.AsksSourcesCardSaysTheSharedCountsAreNotAtTheRoutesLevels`, with no failure message kept,
and twice on 12-05. This branch ran full runs one after another with each run's TRX kept
(`dotnet test … --logger trx`), so a red run keeps its message.

## The cause found

Run 3 of 10 went red in `StopsReadInRunsPageTests.TheCountsInfoOpensWithTheEnginesWords`: the (i) popover read as ""
after its click. The test scrolls `#main` 573 px (`PageStep.Scroll(573)`), then clicks the (i). The harness's scroll
step set `scrollTop` and sent the page a scroll event at once. Setting `scrollTop` also makes the browser send its own
scroll event, at its next frame. The page's clock is virtual (`--virtual-time-budget`): a step's 200 ms settle takes
almost no time on the wall, so whether that frame comes before the next step depends on how busy the PC is. When it
came after the click, core.js's "scrolling closes the popover" (`core.js`, the `#main` scroll listener) closed it,
and the reading found it empty.

## The fix

The harness's opening script (`PageHarness.cs`, `ComposedPage.Opening`): a scroll step that moved `#main` marks one
browser scroll event as owed, and a capturing listener on `window` drops the next trusted scroll event of `#main`
(scroll events don't bubble, but they are captured). The page hears one scroll event for the move, in the move's own
step, however late the browser's comes. A scroll step that moved nothing (`Scroll()`, a late event on purpose, or a
scroll past the end) owes nothing.

## Done when

- `PageHarnessTests.AScrollThatMovesTheMainAreaIsOneScrollEventForThePage`: a page copy counts the scroll events
  `#main` hears; one `Scroll(573)` is one event, at its step and at the run's end. Before the fix it heard two.
- 20 full runs in a row are green (each run's TRX kept, so a red one names its test and message).
- The Kunark test's own cause: named below if a run reproduces it, or the runs say it didn't come back.

## Readers

No number or fact players see. The harness's scroll step is read by every page test that uses `PageStep.Scroll(by)`:
`CampaignRaceGoalsPageTests` (40), `CampaignTimersPageTests` (-100000, 600), `StopsReadInRunsPageTests` (573).
`Scroll()` with no move is unchanged.

## Cases that have bitten (docs/quality.md)

- A page test that waits on the browser's own timing (an animation frame, a late event) passes on a quiet PC and fails
  on a busy one: the harness decides when the page hears an event, not the browser's frame.

## Runs

- Before the fix (12-05, this worktree, full engine runs one after another, a TRX each): 10 runs, 1 red, run 3,
  `TheCountsInfoOpensWithTheEnginesWords` (`Assert.Contains` found "" in `infoPop`). The new harness test was red 3 of 3
  ("2" scroll events for one move).
- With the fix: 20 full runs in a row green (runs 11 to 30, 3½ to 11 minutes each, some with the PC busy).
- The Kunark test (`AsksSourcesCardSaysTheSharedCountsAreNotAtTheRoutesLevels`) didn't fail in any of the 30 runs, so
  its cause is not named. It uses no scroll step, so this fix doesn't explain it. When it fails again, the TRX
  (`dotnet test … --logger trx`) keeps its message: start from there.

## Reviews

- architect (Sonnet, small): no must fix. Should fix 1, the test checks the symptom too: done (the (i) still reads its
  words after the click). Should fix 2, an `owed` left set by a move the browser sends no event for: noted as the limit
  in the harness's comment, since clearing it at the next step would bring the late event back. It said plainly
  that the Kunark test is not covered: the spec says so above.
- designer: not needed, tests only (nothing under `src/`, nothing drawn changes).
