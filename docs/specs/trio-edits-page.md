# Plan → Leveling: ▲ ▼ and Change… on the page

**Being built in two parts** (12-01): part 1 is the engine's timing (the last Done when line, done); part 2 is the page. It
draws what trio-edits-engine's engine answers and keeps.

**Why:** Plan → Leveling shows Pathfinder's order of trios and the trios as reincarnated or last played, and the player
can change neither ("what if someone wants to renumber them? … What if people want to edit their leveling trios?",
the user on plan-leveling-board). After: ▲ ▼ on each row with the move's price in the tooltip, `Your order ·
Back to Pathfinder's`, the price in the total, `Change…` opening on Pathfinder's cheaper trio with a preview, the
line when play undoes part of an edit, the race first in its trio's group, and the count line naming the race.
**Players:** as trio-edits-engine's.

| A trio moved up, and a trio you made that ENC left by playing elsewhere | Pathfinder's order, `Change…` open on row 3 |
|---|---|
| ![](trio-edits-engine/moved.png) | ![](trio-edits-engine/change.png) |

**The design is done:** [trio-edits-engine.md](trio-edits-engine.md), "What the player sees" (the designer, d70199d8),
every state and the exact words. Its **[page]** lines under "Done when" are this branch's, with their screenshots,
and so are both ideas under "Also in this branch" (the race's tile beside its trio, drawn from the engine's order;
the count line naming the race).

**Built (part 2b, 12-01):** new `web/js/leveling.js` (▲ ▼ with the move's price, `Your order · Back to Pathfinder's`, the left-class lines, the save-failed line, the `#lvPop` popover for `Change…`, the five messages with `n` numbering so only the latest answer draws); campaign.js's `campLevelingTab` calls it, draws the price in the total, the Next card's `Moved` line and the count line naming the race. One engine addition: `BoardData.PathfindersFirst`/`MovedHours` (the Next card's non-race `You moved it first` line needs Pathfinder's first trio and its hours; test in TrioEditsTests). Page tests: `LevelingPageTests` (source reads: the harness can't run the page); the shots do the rest: `main-plan-leveling-moved.png`, `-change.png`, `-narrow.png` (the narrow shot now scrolls to the trios).

**Choices for the designer:** (1) Save on a pick that is another row's trio stays enabled and says `X is already 2: … moves there, and this row leaves the order` as designed; the engine's edits then equal Pathfinder's only when nothing else of yours differs, and only then do they clear (the page doesn't warn: the board shows the result at once and Back to Pathfinder's disappears). (2) A save that gets no page data in 8 s unfades the board and shows `Your change wasn't saved. Try again.` (3) The row's action cell is 280 px wide on wide windows so `now`, `Its route →`, ▲ ▼ and `Change…` fit on one line. (4) The change shot's pick (BRD/DRU/ENC) is forced when the made-up paces leave no cheaper trio.

**Tier:** standard (the page draws what the engine decided; nothing new is stored or sent), plus the designer's review.
About 400k est. (with the timing work below).
**Waits for:** trio-edits-engine on main.

## Part 2a built: the plumbing (12-01)

The window's messages reach the engine, with tests in `TrioEditsPageTests.cs`. Nothing is drawn yet (part 2b).
`TrackerService` keeps the board as last sent (`BoardSent`: the input and what the page was told), and its calls answer for that board.

Messages the page posts (`post(kind, {...})`):
- `levelingMove` `{number, up}`: `LevelingBoard.Move` on row `number` (1-based), stored with the plan, page data sent again. A row with no neighbour keeps what was.
- `levelingBack`: stores none; page data again.
- `levelingSave` `{number, picked:[3 codes]}`: stores the preview's `Edits` (nothing when the pick has no row); page data again.
- `levelingPreview` `{number, picked, n}` and `levelingPick` `{number, n}` (beta only): answered as below.

Answers (window posts them to the page): `{kind:"levelingPreview", n, number, answer}` and `{kind:"levelingPick", n, number, answer:{trio}}` (`trio` is a key such as `BRD/DRU/ENC`, or null when no trio is cheaper or no hours are known). Draw only the latest `n`.
`answer` of a preview (`BoardPage.Preview`): `{number, picked, board, row, moves:[{member, from}], gone:[trio keys], hoursBefore, hoursAfter, saves}`: `board` is the full page-data board shape after the pick, `row` the picked trio's row (null: the log hasn't seen a class earn, `saves` false), `moves` who comes from which row, `gone` the rows that leave.

Page data (`reinc.levelingBoard`) already carries `rows[].moveUp/moveDown` (hours more, less when negative, null when even or unknown), `extraHours` (the total's price), `pathfindersOrder` (false: show `Your order · Back to Pathfinder's`), `note` (`Moved` with `movedByRace`), `left[]` `{member, earnedOn, left}`, and the race first in each column's tiles. New: `raceName` (the race by name, for the count line; its tile is `isRace`, with `atCap`).

## Done when

Moved here from trio-edits-engine, whose engine answers they draw.

- [x] After moving a row up: `Your order · Back to Pathfinder's`, the price in the total, the Next card's `You moved it first` line, the left-class line - seen in main-plan-leveling-moved.png (a new shot)
- [x] `Change…` open: 16 classes, three gold, `on <n>` under classes on other rows, `Pathfinder's pick for …` with `Keep …`, the trio's climb, hours, `Your order: … → …` and Save - seen in main-plan-leveling-change.png (a new shot)
- [x] The count line names the race, and the race's tile is first in its trio's group - seen in main-plan-leveling.png
- [x] One row: no ▲ ▼ - seen in main-plan-leveling-new.png
- [x] Under 1,150 px, ▲ ▼ and `Change…` on the row's second line - seen in main-plan-leveling-narrow.png
- [x] `Pick` and `Change` on seven rows and 16 classes answer within the page's wait (the architect's review of trio-edits-engine: up to 105 candidate trios, each with a full order search, about 529k climbs untimed; likely fix: price the candidates in the row's own order) - a timed engine test - `PickAndChangeOnSevenRowsAndSixteenClassesAnswerWithinThePagesWait`: before, 9.7 s a row (66.8 s for seven, Debug); now a fraction of a second for all seven (the full suite was at 4.9 s for the first row after the first fix alone). `Pick` prices a candidate in the row's own order, `Best` keeps its last eight searches, and the search is one shared walk that drops a start already dearer than the best order.

## Reviews

- architect: 12-01, one must fix. **Must fix:** `lvPopHtml` (web/js/leveling.js) says "… is already N: X moves there, and
  this row leaves the order" for every pick that is another row's trio, but `Changed` keeps the row's classes left out
  of the pick on it, so the row stays (own BRD/DRU/ENC, pick ENC/MAG/NEC: BRD and DRU keep row 1) and the preview's
  `gone` says so; two classes also read "BRD and DRU moves". Say "this row leaves the order" only when `a.gone` has the
  row's trio (else draw the `moves`/`gone` lines), with move/moves by count, best as a field of the engine's preview
  (rule 4). **Should fix:** (1) `Exhaust` (LevelingBoard.cs) gives `Search`'s old answer whenever an order's hours are
  known in every order or in none; it drops a start that could have won only when knownness depends on the order (the
  old search then compared levels with hours), and no test pits it against every-order `Play`+`Score`: add one over
  the existing fixtures, unknown paces included. (2) `levelingSave`/`levelingMove` carry only the row's number, and
  `LevelingChange`/`LevelingMove` apply it to whatever board was built last: a ding that re-sends the board while
  Change… is open saves the pick onto another trio. Send the row's trio and do nothing when it no longer matches.
  (3) App.Settings.cs: `SetCampaign`'s `<summary>` now sits above `SetLevelingEdits`' own; move it back. Sound: the
  `Best` cache key (delegates differ per board build, so a re-sent board misses; `Play` reads nothing outside the key),
  `BoardSent`, Pick's rows-order pricing (the preview can only be cheaper), part 2a's tests (real service and engine,
  each would fail if its call broke), the timed test, nothing new sent beyond the feature counts privacy.html lists.

  **Done (12-01, engineer):** M1: the engine's preview now carries `leaves` (`ChangePreview.RowLeaves`: the changed row's trio is in `gone`), and `lvPopHtml` says "this row leaves the order" only then, with move/moves by count and the other trios that leave drawn either way; test `ThePreviewSaysTheChangedRowLeavesOnlyWhen…`. S1: `LevelingBoard.Searches` plays every order whole beside `Exhaust`, and `ExhaustGivesTheOrderOfPlayingEveryOrderWhole…` pits them over the fixtures with unknown paces; they agreed, but `Exhaust` could still drop a start that is dearer in hours when a later level has no pace, so it now prunes only when every level it may climb has a pace. S2: `levelingMove`/`levelingSave` send the row's trio and `LevelingMove`/`LevelingChange` do nothing when the row at that number is another trio (`AMoveOrSaveForARowThatIsAnotherTrioNowDoesNothing`). S3: summary moved back above `SetCampaign`.

- designer: 12-01, two must fix. Checked main-plan-leveling, -moved, -change, -narrow, -new (`main-js-errors.txt`
  `[]`) against trio-edits-engine's "What the player sees" and design.md, as the regular, the first climb and the
  Kunark buyer. Right as designed: ▲ ▼ with row 1's ▲ and the last ▼ disabled, none on one row; `Your order · Back to
  Pathfinder's`; the left-class line; the Next card's `You moved it first. High Elf earns first…`; the race first in
  its group; the count line naming the race; 16 classes with `on <n>` and `not seen`; the narrow second line. Nothing
  touches. Waiting, Wrong, Kunark, the popover under 800 px and `Pick 1 more` aren't rendered (my mock didn't reach
  the tab), so Wrong is judged from leveling.js.
  **Must fix:** (1) main-plan-leveling-change.png, the forced pick (choice 4): it draws a state the engine never makes.
  `Pathfinder's pick for BRD and DRU: the fewest hours` sits on BRD/DRU/ENC at the same ≈ 5.9 h as BRD/DRU/WAR, there
  is no `Your order: ≈ … → ≈ …` line (unticked above), and `ENC moves here from 2` sits beside a climb without ENC.
  Give the shot's made-up paces a real cheaper trio, as the mock-up does (ENC alone below 50 on its row, so DRU and BRD
  join it), so the engine's own pick, its climb and the Your order line render. (2) leveling.js: after the 8 s
  timeout, a late answer that did save leaves `Your change wasn't saved. Try again.` under the board that shows the
  change. The player can't tell what happened. `lvOnData` should clear `lvFail` when the page data arrives. It should
  also unfade only on the answer to the posted change, not on any refresh: Campaign's `campAnswered`/`campSent` does
  this. With that fix, 8 s is fine (choice 2).
  **Should fix:** (3) main-plan-leveling-moved.png, the total: `≈ 28.3 h, 8.3 h more than Pathfinder's order from
  Home's route for the trio on now…` reads as if the source describes Pathfinder's order. Put the price after the
  source sentence, as `· 8.3 h more than Pathfinder's order`. (4) -change.png: the popover opened above row 3 and
  covers rows 1–2's hours and buttons, while its lines name row 2. The design says under its row. Scroll the row up
  before opening, and open above only when the window is too short. (5) Check the preview's answer when a class moves to
  a later row: its old row's trio still plays it to 50 first, so "moves here" isn't what happens. If it's the
  engine's answer, it goes to debt as trio-edits-engine's.
  Choices: (1) Save stays enabled, with its line: agreed. (3) 280 px: agreed, nothing touches wide or narrow. (4): no,
  see must fix 1. Release note and `bump: minor` fit a new feature.

  **Done (12-01, engineer):** M1: the change shot has its own made-up roster (ENC alone below 50 on its row, DRU and BRD on another, as the mock-up) and draws the engine's own pick, BRD/DRU/ENC, with its `Your order` line; the Done when line is ticked. M2: each edit carries a number (`n`), the window answers it in `settings.levelingAnswered` (like `campaignAnswered`, also when nothing was kept), and `lvOnData` unfades and clears "wasn't saved" only on that answer. S3: the price follows the source sentence (`· 8.3 h more than Pathfinder's order`). S4: the page scrolls the row up (never past the header) before the popover opens, and it opens above only when that is not enough. S5: the engine's answer, not this branch's code (a trio's three classes all earn on it wherever each is assigned, so an earlier row naming the class plays it first): a line in docs/debt.md under trio-edits-engine.
