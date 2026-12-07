# Plan → Leveling: your own order and trios, kept with the plan (the engine)

**Why:** Plan → Leveling shows Pathfinder's order of trios and the trios as reincarnated or last played, and the
player can change neither: "Also, what if someone wants to renumber them? … What if people want to edit their leveling
trios?" (the user, on plan-leveling-board). After both branches, ▲ ▼ move a row and say what the move costs, `Change…`
regroups a row's classes and offers Pathfinder's cheaper trio first, and play that disagrees with an edit wins. This
branch builds the engine's answers and keeps the edits with the plan; trio-edits-page draws them. Players see one
thing from this branch alone: the race first in its trio's group on the board and in Who levels.
**Players:** the regular with classes spread over levels, most of all one whose fresh reincarnation carries the race
at 1 (a move there costs hours); the new player on a first climb (one row, nothing to move); the Kunark buyer from
12-08 (hours unknown at 51–55, so no prices).
**Decided (the user, 12-01):** two branches; edits go to everyone the board goes to, no flag of their own; a new trio
goes where it costs least, the player's rows keeping their order around it (rule 8, "fewest hours first").

**Notes for the decision** (the architect's: what an edit keeps):
- It must give way **without a clock time** (rule 15). The tests ask only that a class gaining a level on another trio
  leaves its changed row, that a later log time alone doesn't, and that a class reincarnated since (its level now
  below the edit's) isn't held by it. The removed engine's `TrioEdit(Member, TrioKey, At)` with `LastEarned > At` is
  not to come back.
- The tests make edits only through `LevelingBoard.Move` and `Change` and read them only through the board and
  `PlannerSwitch.LevelingEditsFor`, so `BoardEdits` (a stub) can take any shape. The method names are qa's stubs.
- Brought over from the removed engine (git 033abe2d): the order's keys (dropped when they level nothing; a new one
  now goes where it costs least), `Change…`'s preview, `NextNote.Moved`.

## What the player sees

The whole feature, for both branches: this one (trio-edits-engine) gives the engine's answers and keeps the edits in
the stored plan, and trio-edits-page draws them in these words. Edits go out to everyone the board goes to, with no
flag of their own. The base is plan-leveling-board's design and mock-ups (mixed-edit.png there) and the user's four
decisions of 12-01, unchanged.

**Players it touches:** the regular with classes spread over levels (every state below); the new player on a first
climb (one row: no arrows, `Change…` mostly `not seen`); the Kunark buyer from 12-08 (hours `–`, so prices are
unknown and say nothing).

| A trio moved up, and a trio you made that ENC left by playing elsewhere | Pathfinder's order, `Change…` open on row 3 |
|---|---|
| ![](trio-edits-engine/moved.png) | ![](trio-edits-engine/change.png) |

Mock-ups drawn in the real window on app.css, made-up data. Changed from plan-leveling-board's mixed-edit.png, and why:
- **`Your order` beside `Back to Pathfinder's`** (rule 9: a choice shows that it's chosen). After a `Change…` that
  saves hours, nothing else on the page would say the order is the player's.
- **`Change…` says it opened on Pathfinder's pick**, with `Keep ENC/MAG/NEC` to go back to the row's own trio
  (decision 2: the cheaper regrouping first, with its hours). The mock-up had it picked with no word why.
- **One line when play undoes part of an edit** (`You leveled ENC on ENC/MAG/NEC, so it left your ENC/SHM/WIZ.`): a
  choice of the player's changed without them, so it gets words (rule 22; it is not an all-is-well line).
- **The race first in its trio's group**, on the board and in Who levels (the "Also" idea below).

### ▲ ▼ on each row
- `.iconbtn` ▲ and ▼ in the row's right-hand cell, after `now` and `Its route →`, before `Change…`, as on Class roles'
  carries. Row 1's ▲ and the last row's ▼ are disabled. One row: no arrows.
- The tooltip (`title` and `aria-label`) says the move's price against the order as it is now, from the engine, in
  core.js `timeWords`: `Move up: 40 min more`, `Move down: 1.5 h less`. A move that rounds to even (rule 27), or one
  whose hours aren't known (51–55 on Kunark day), says only `Move up` / `Move down`.
- A click moves the row at once and keeps the move in the plan. The trio on now keeps `now` and `Its route →` wherever
  it is (decision 3).

### The order's heading
- No edits: `Pathfinder's order: the fewest hours` (as today).
- Once the player has moved a row or changed a trio: `.dim` `Your order` · `Back to Pathfinder's` (`.link`). The link
  clears both the order and every changed trio at once, and the plan then holds none (rule 23). No confirm: the
  page shows Pathfinder's order at once (rule 9).
- While an answer is on its way: `updating…` (`.chip`) after the link, and the board and the order stay as they were,
  faded (rule 9).

### The price in the total
`≈ 24.2 h, 6.0 h more than Pathfinder's order · at your pace …` (plain text, a price: rule 21). In `timeWords`:
`40 min more`. An order that costs the same as Pathfinder's (even) says nothing more. Hours unknown: no price.

### The Next card
Only when the player's row 1 is not Pathfinder's row 1 and it costs more, one `.dim` line, in place of the other
Next notes:
- the race is why: `You moved it first. High Elf earns first on any trio, so it climbs 1→34 alone before DRU and BRD
  earn.` (the race by name, the levels from the engine's row);
- anything else: `You moved it first. Pathfinder's order plays BER/PAL/ROG first, 1.5 h less in all.`

A move further down the order says nothing here: the total carries its price.

### Change… (one row)
Opens under its row in `.camp-pop` (as Swap…), the row's button reading `Close` while open. Top to bottom:
- `Change ENC/MAG/NEC`, and right, `.dim`: `Pick three classes`; `Pick 1 more` with two picked; `Three picked: click
  one to drop it` with three (a fourth click does nothing).
- **When Pathfinder has a cheaper trio for this row's classes** (by more than even), it opens with that trio picked,
  and a `.dim` line: `Pathfinder's pick for ENC: the fewest hours.` (`for DRU and BRD` with two) and
  `Keep ENC/MAG/NEC` (`.link`, picks the row's own three). Otherwise it opens on the row's own three, with no line.
  A cheaper trio keeps every class of the row that is below the cap; when all three are, there is none.
- The 16 classes as `.cell` buttons, 8 to a row (4 under 800 px), each `WAR 50`; the picked three gold (rule 29).
  Under a class: `on 2` when it levels on another row; `no trio yet` when it has none; nothing when it is at the cap
  or on this row. A class the log has never seen earn shows `WAR –`, `not seen` under it, disabled, with the tooltip
  `Pathfinder hasn't seen this class earn XP yet.` (rule 2). The race is not in the picker: it rides every row.
- The preview, from the engine, after each pick (`updating…` beside the title while it comes, the last preview faded):
  - `ENC/DRU/BRD: DRU and BRD 34→38, then ENC, DRU and BRD 38→50 · ≈ 4.0 h` (no hours part when unknown);
  - `.dim`, only what happens to other rows: `DRU and BRD move here from 2.` `WAR/DRU/BRD leaves the order: nothing
    below 50 is left on it.` A pick that is another row's trio: `BER/PAL/ROG is already 2: ENC moves there, and this
    row leaves the order.`
  - `.dim` `Your order: ≈ 18.6 h → ≈ 17.1 h`, only when the hours change and are known.
  - Three classes at the cap: `All three are at 50: this trio has nothing to level.` and Save stays disabled.
- `Save` (`.btn.primary.sm`) and `Cancel` (`.btn.sm`). Save is disabled until three are picked that differ from the
  row's own three. Save closes the popover and the page shows the new board and order at once, faded until the answer.

### When play disagrees with an edit
A class that earns XP on a trio other than its changed row's leaves that row, and the rest of the edit stays: the
row keeps its trio and its other classes. If nothing below the cap is left on it, it leaves the order. The board
shows the class under the trio it earned on. Under the order's heading, one `.dim` line:
`You leveled ENC on ENC/MAG/NEC, so it left your ENC/SHM/WIZ.` (two classes: `ENC and DRU`; two rows: two lines).
It shows until the player's next edit or `Back to Pathfinder's`. A trio that the player's order names and that no
longer levels anything drops out of the order with no line (nothing of theirs was lost).

**A new trio in the player's order** (a reincarnation made after they moved rows) goes where it costs least,
the player's rows keeping their order around it (rule 8). *Changed from the draft* ("a new one goes last"): last puts
a fresh reincarnation's race at 1 behind every other row, the costly case in moved.png, for an order the player set
before that trio existed. (Decided by the user, 12-01.)

### The board's tiles: the race beside its trio (the first "Also" idea)
In each column the tiles group by their trio's number (as today), and within a group the race comes first, then its
classes by level and code: `HIE 1, BER 1, PAL 1, ROG 1`, not `BER, HIE, PAL, ROG`. Who levels follows the same order,
`HIE, BER, PAL, ROG 1→50`, as plan-leveling-board first designed it, so a row and its tiles read alike. A race in
another column than its trio's classes (moved.png: HIE at 1, DRU and BRD at 34) is first in its own column's group.

### The count line names the race (the second "Also" idea)
Right of `Your classes by level`, `.muted`, the race by name (rule 14: names in sentences):

| Case | Words |
|---|---|
| Some classes below, the race below | `7 of 16 classes and High Elf below 50, 9 at 50` |
| Some below, the race at the cap | `7 of 16 classes below 50, 9 and High Elf at 50` |
| All below, the race below (first climb; Kunark day, a buyer) | `3 classes and Human, all below 50` · `16 classes and High Elf, all below 55` |
| All below, the race at the cap | `3 classes below 50, Human at 50` |
| All at the cap, the race below | `16 classes at 50, High Elf below` |
| All at the cap, the race too | `16 classes and High Elf, all at 50` |

No race known: the same without it. One class: `1 class`.

### Every state
- **Nothing yet / too little:** a first climb has one row: no arrows; `Change…` is there, most classes `not seen`.
- **Plenty:** up to seven rows, each with its arrows; the popover's grid stays 2 × 8.
- **Waiting:** after ▲, ▼, Save or `Back to Pathfinder's`, the board and the order stay as they were, faded, with
  `updating…`; the popover's preview the same.
- **Wrong:** a save that fails puts the board and order back as they were, and under the order's heading, `.warn`:
  `Your change wasn't saved. Try again.`
- **Kunark day, a buyer:** hours `–`, so the tooltips say only `Move up`, the total no price, `Change…` no hours or
  `Your order` line, and opens on the row's own three (nothing is cheaper when nothing is known).
- **The window:** under 1,150 px the row's buttons go to its second line (as today), ▲ ▼ `Change…` together; the
  popover's grid 4 to a row under 800 px. At 150% the same.

## Done when

The five **[page]** lines moved to trio-edits-page's spec.

- [x] ▲ ▼ on a row say the move's price: the order's hours with the two rows swapped, less the order as it is; the total says the board's hours over Pathfinder's; even (under 30 s, rule 27) and unknown say nothing - `AMovedRowsPriceIsTheOrderWithTheRowsSwappedLessTheOrderAsItIsAndEvenOrUnknownSaysNothing`
- [x] With no edits stored the board is Pathfinder's order; moving back to it stores none (rule 23); a move that costs nothing is still the player's - `WithNoEditsStoredTheBoardIsPathfindersOrderAndBackToPathfindersStoresNone`
- [x] A class that earns a level on another trio leaves its changed row and the rest of the edit stays; the board names the class, the trio it earned on and the row it left; a row with nothing below the cap leaves the order; the player's next edit clears the lines - `AClassThatEarnsOnAnotherTrioLeavesItsChangedRowTheRestStaysAndARowWithNothingBelowTheCapLeaves`
- [x] The edit gives way by levels, not a clock time, and a reincarnated class isn't held by an edit from its last climb; what's kept holds no time (rule 15) - `TheStoredEditGivesWayByLevelsNotByAClockTime`
- [x] A new trio goes where it costs least in the player's order, their rows keeping their order; a trio that levels nothing drops with no line - `ANewTrioGoesWhereItCostsLeastInThePlayersOrderAndATrioThatLevelsNothingDrops`
- [x] `Change…` opens on Pathfinder's cheaper trio keeping the row's classes below the cap, or none; its preview has the trio's climb, the classes it takes and from which row, the rows that leave, the order's hours before and after, and what Save keeps - `ChangeOpensOnPathfindersCheaperTrioAndPreviewsTheClimbTheMovesTheRowsThatLeaveAndTheHours`
- [x] The Next card's `Moved` note, with the race as its reason, only when row 1 is not Pathfinder's row 1 and costs more - `TheNextCardSaysMovedWithItsReasonOnlyWhenRowOneMovedAndCostsMore`
- [x] The race first in its trio's group, on the board and in Who levels - `TheRaceIsFirstInItsTriosGroupOnTheBoardAndInWhoLevels`
- [x] The edits are kept with the character's plan through a save and load, a save of the reincarnation plan keeps them, and `Back to Pathfinder's` leaves the plan as it was before any edit - `TheEditsAreKeptWithThePlanThroughSaveAndLoadAndBackToPathfindersKeepsNone`

## Edge cases
- **Nothing yet / one row:** no row to move; `Move` on a row with no neighbour keeps nothing new. A class the log has
  never seen earn can't be picked: `Change` with one gives no row and keeps nothing.
- **Too little / unknown hours** (no pace; 51–55 on Kunark day): no prices, no `ExtraHours`, no `Pick`; a new trio's
  place is judged by levels, as Pathfinder's order already is.
- **A state the app never builds:** edits come only from `Move` and `Change`, as the tests make them. A class that
  reached 50 on its changed trio and reincarnated is at 1 on its new reincarnation's trio, not the old edit's.
- **XP on another trio without a ding:** the edit holds until the level rises (only levels are kept).
- **Starting and stopping:** the board's cache (`_boardCache`) keys on play and the hour: it must key on the edits too,
  or a move shows an hour late. A move during the first read, with no board yet, keeps nothing.
- **Same name:** trio keys are the sorted codes (`ClassNames.TrioKey`); the character is matched in any case.
- **The rules change (Kunark, 12-08):** classes at 50 are below 55 and get rows; edits kept before still hold by level.
- **Old versions in the field:** an older app (a `-Promote` rollback) ignores the new field, and its next save of the
  plan drops it (`NewCampaignPlan` has no extension data): back on Pathfinder's order. Architect: accept it or keep it.
- **A message that isn't the page data:** Change…'s preview is an answer of its own name, as `campaignOptions` is.
- **Something leaving the PC:** nothing; the edits stay in settings.json and nothing new is sent.
- **Too much:** seven rows are 5,040 orders each; `Pick` tries up to 105 trios: it must answer within the page's wait.
- **Which "Pathfinder's":** the total's price is against what `Back to Pathfinder's` gives (no edits); `Moved`'s
  hours against Pathfinder's order of the same trios. With ▲ ▼ only, they are one number.
- **A changed row** keeps its place in the player's order; with none stored, Pathfinder's order places it. A pick that
  is another row's trio merges into it, and this row leaves.
- **The trio on now** keeps Home's hours (`HoursToGo`) wherever it is moved (decision 3).

## Not doing
- The page, its words and the window's messages: trio-edits-page.
- Moving or picking the race: it rides every row.
- Sending edits anywhere: they are the player's plan, on this PC.

## Where
- `src/EqlPathfinder.Engine/Analysis/LevelingBoard.cs`: `BoardEdits`, `Move`, `Pick`, `Change`, `ChangePreview`,
  the edits applied in `TriosOf` and the order in `Of`, `BoardRow.MoveUp`/`MoveDown`, `BoardData.ExtraHours`,
  `PathfindersOrder`, `Left`, `MovedByRace`, `NextNote.Moved`; the race first in the tiles' sort and `Play`'s `names`.
- `src/EqlPathfinder.Engine/Analysis/PlannerSwitch.cs`: the new field on `NewCampaignPlan`, `LevelingEditsFor`, `StoreLevelingEdits`.
- `src/EqlPathfinder.Engine/Live/TrackerService.LevelingBoard.cs`: the edits into `BoardInput`, the cache key, the
  calls the window makes (move, change, back, the preview).
- `src/EqlPathfinder.Engine/Analysis/BoardPage.cs`: what the page is told; new fields in `PageDataTests`' list.
- `tests/EqlPathfinder.Engine.Tests/TrioEditsTests.cs`.

## Decisions

The architect's, 12-01, before code. The change touches what's stored, who else reads it and taking it back. Nothing
is sent, and the server, how updates arrive and `site/privacy.html` are untouched.

1. **What's stored: one new field, `NewCampaignPlan.Leveling`, holding a `BoardEdits`. Absent or null is "none".**
   `BoardEdits` is an immutable record of choices only (rule 15): `V` (1); `Order`, the trio keys in the player's
   order, null when they moved no row; `Trios`, a list of `TrioChoice(Class, Trio, Level, Rank)`: the class's code,
   the trio key the player put it on, and the class's level and reincarnation count (`MemberState.Rank`) when they
   did. No time, no hours, no name, no race. settings.json is no database: no migration, no re-read
   (`reread: false`), `EngineState.CurrentVersion` stays.
   - `LevelingEditsFor` gives null for no entry, no field, or a `V` above this app's (never a guess at a later
     shape). An entry it can't trust (a code that is no class, a key that isn't three classes sorted) is skipped:
     the file can be edited by hand.
   - `StoreLevelingEdits(null)` sets the field null and removes an entry that only the edits had made (no plan, no
     carries, no toggle, no `Lists`), so the plan is as it was. With edits and no entry it makes one as `StoreRoles`
     does (`Plan = null`). `Store` already keeps every other field of an entry.
   - `BoardEdits.Key` is text made from every field in stored order, "" for none: the value written down, for a
     cache key now and a code later.
2. **A class's choice gives way by its level and its count, read against today's `MemberState`. A read writes
   nothing.** For a class at level L with count R that last earned on LT, and its choice (T, L0, R0):
   - R ≠ R0, or L < L0: the choice is from an earlier climb. It does nothing and says nothing. The count closes
     what the level can't: a choice made at level 1, climbed to the cap and reincarnated, is at 1 again. A count
     typed in Settings lapses a choice too, which is the mild direction.
   - otherwise L > L0 and LT is a trio other than T: it gave way. The class is on LT (`DefaultTrio`).
   - otherwise it holds: the class's trio is T. XP elsewhere with no ding holds (L = L0), as the edge case says.
     Only L0 is kept, so a class that gained levels on T and then earned elsewhere gives way one ding early:
     accepted, since exact needs a write while play goes on.
   - `TrioEdit(Member, TrioKey, At)` and any comparison with `LastEarned` stay out.
   - `Move` and `Change` each return a new value without the choices that no longer hold. That is what clears the
     `Left` lines, and the only place a stale choice leaves the store.
3. **The order's keys are trio keys (`ClassNames.TrioKey`).** `Move` writes the whole order as shown with two rows
   swapped. `Change` rewrites it only when one is stored: the picked trio takes the changed row's place, and a pick
   that is another row's trio keeps that row's place. On a read, a key that levels nothing is skipped, and each
   trio not in the order goes in one at a time, in key order, at the place `Score`/`Better` rank best (the judge
   Pathfinder's own order uses, so levels where hours are unknown: rule 8), the stored keys keeping their order.
   Fewer than two keys is no order and is stored as null.
   - `Move` returns null when its result is `Best`'s order, key for key, and no choice holds (rule 23). It compares
     keys, never hours: an even move is still the player's.
   - A stored order that later equals Pathfinder's stays the player's: it pins the order when the paces change.
     `PathfindersOrder` is true when no order of two or more live keys, no holding choice and no `Left` line is in force.
   - A skipped key comes back at its stored place if the same three reincarnate before the player's next edit.
     Accepted: the total prices it and the link undoes it. A count beside each key would close it, in `V` 2.
4. **The board's cache key gains `BoardEdits.Key`,** and nothing else in it changes. The edits reach the service
   from the app with the ask, as the plan and the carries do: the service reads no settings file. The value is
   immutable and swapped whole, so a read beside the window's save sees the old one or the new one. `Pick` and
   `Change` run when the window asks, never in the page data (105 trios, each with its own order).
5. **Which "Pathfinder's" (qa's first choice): confirmed.** `ExtraHours` is this board's hours less
   `Of(i with { Edits = null })`'s, which is what the link gives. `MoveUp`, `MoveDown` and `Moved`'s hours are
   against the same trios in another order. Each is one function, and all of them take the rows' hours as shown
   (Home's for the trio on now) and rule 27's even.
6. **An older app drops the edits (qa's second choice): accepted.** The older build is already out, so nothing in
   this branch can make it keep a field it doesn't know, and no field of settings.json survives it today. What is
   lost is a few clicks: the board is Pathfinder's order again and nothing is corrupted. Taking the feature back is
   the same: a build without the reader ignores the field, and nothing was sent, so nothing outlives the PC.
7. **An edit never changes who earns on a row (rule 30; the user, 11-29: the plan never overrides the mechanic). Answered (a), the user, 12-01.**
   `Play` stays as it is: every class a row's key names earns there, lowest first. An edit changes which trios are
   rows and their order. The made trio stays a row and levels everyone it names, Pathfinder orders the rows, and a
   `Left` line shows only when the board has the class on another row. The edit visibly ends when its last class has
   left. Two tests asked for a board the game can't play (DRU gaining 34→36 on BRD/DRU/WAR while BRD stayed at 34),
   so qa's two tests were restated with DRU and BRD gaining together, and a player's order that puts the old trio
   first (which is when the class is on another row).

## Reviews

- designer: 12-01, approved, nothing to fix before finish. Rendered from this worktree (main-plan-leveling,
  -new, -narrow, -kunark): with no edits stored the board reads as before except the race, which is now first in its
  trio's group on the tiles (`HIE 1, BER 1, PAL 1, ROG 1`) and in Who levels and the Next card (`HIE, BER, PAL, ROG
  1→50`), on wide, narrow, first-climb and Kunark alike. Nothing touches, no state blanks, `main-js-errors.txt` is `[]`.
  Should fix (small): the release note says `player: false`, but beta players see the new order. Either give it one
  line for players or say in the PR that trio-edits-page's note carries it. For the page branch: the count line
  naming the race isn't built (still `8 of 10 classes below 50, 2 at 50`, `3 classes and the race, all below 50`),
  as intended: it is the third Done when line in trio-edits-page.md. Not this change (docs/debt.md):
  main-plan-leveling-real.png draws "Your classes show here once your log sees them earn XP" for a copy with years of
  history, because the shot sets only the page's beta flag and the engine builds the board only on the beta.

- architect: 12-01, review of 0cd972c6. Built to decisions 1-7. The two restated tests keep their meaning: with the clock
  rule or no give-way, `late` and `early` each fail, and the order `[BRD/DRU/WAR, BRD/DRU/ENC]` fails if the rest of the edit
  is dropped. Must fix: decision 2's count (`m.Rank != c.Rank` in `TriosOf`) has no test, so a choice made at level 1
  holds again after a reincarnation and nothing fails. Should fix: the release note says `player: false`, but the beta sees
  the race first. `Pick`'s time (up to 105 trios × 5,040 orders at seven rows) goes in trio-edits-page's Done when,
  since that branch is the first to call it.

- lead: 12-01. The release note now says the race comes first; `Pick`'s timing is a Done when line in trio-edits-page.md.
  Decision 7 (a) was the lead's call on the user's rules "the plan never overrides the mechanic" and "fewest hours
  first", told to the user. The count's test went to a fresh engineer (see below).

- engineer: the architect's must fix (decision 2's count check): `AChoiceMadeAtLevel1DoesNotHoldAgainAfterTheNextReincarnationBroughtTheClassBackToLevel1` makes a choice through Move and Change at level 1, rank 1, then shows the same classes at level 1, rank 2, `Left` empty: the choice no longer holds. Mutation: with `m.Rank != c.Rank` deleted from `TriosOf` the test fails; restored, it passes. (A lone level-1 choice only places when its row comes before the class's own row, hence the Move first.)

## Also in this branch

Two ideas the designer left open in plan-leveling-board's review (12-01), designed above: the first (the race beside
its trio) is this branch's engine and trio-edits-page's drawing; the second (the count line names the race) is
trio-edits-page's.

- The race's tile sits beside its trio's tiles on the board, so you can see which trio levels it.
- The count line names the race, as the first-climb line already does: "8 of 10 classes and the race below 50"
  instead of "8 of 10 classes below 50, 2 at 50".
