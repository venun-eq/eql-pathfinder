# History's relevels: classes that leveled together, one row

**Why:** the user, 12-01: "The core of this is that CLASSES relevel. Trios are simply mechanisms to do that. The trios
can be fluid and ephemeral." "Once trios are swapped around, the relevel shouldn't try to resume itself days, weeks or
even months later." On helping: "I like that ... Yes, if we can reliably know that, then I think it's great."
[relevel-model](relevel-model.md) ("Decided (the user, 12-01, second round)") makes a relevel one trio's unbroken
leveling; this is branch 3 of four: History → Relevels' rows and Visits' relevel headers draw it. Also here: report #44
(a relevel not on now is missing from Every relevel; Newest is sorted by one date and labelled by another) and queue
row 14, like-for-like-parked ("Your relevels, like-for-like" says "leveling now" for a relevel nobody is playing).

**Players:** the regular (rows named by trio, stopped relevels listed, Newest by date, like-for-like's words); the
guildmate who rotates (short relevels, helping); new to the app, old to the game (spans that start where the log does).
**Gate:** Beta (rule 24), until all four relevel branches ship; everyone else keeps today's History. **Release:** minor.
**Needs:** relevel-model's engine (each relevel's trio, who climbed from where to where, who helped and where they
joined, how it ended, and the reincarnations as events). Branch 2 (relevel-race-by-levels) owns the race chart,
typical, Splits' Best of each and how part-way relevels are raced; branch 4 (relevel-words) owns Campaign's and Home's
words. Leave those.

## Before

![Every relevel today: one row per reincarnation, "relevel 13", relevel 12 parked at 37 missing](relevel-history/before-relevels.png)

![Visits today: one header per reincarnation, "Relevel 12 · WAR/CLR/BRD"](relevel-history/before-visits.png)

*Rendered from this PC's log at 0.10.61 (history-levelings' pass); Every relevel and Visits' headers are unchanged since.*

## What the player sees

The user's picks, 12-01: class first; **branch and merge** for classes that leveled together; when they part, **the
lanes split on the same row**; the trio on now is what Home races; **the path** end to end (rule 32, relevel-words).
"It all looks good." Pictures are sketches with made-up numbers on the app's app.css
([design-sketch.html](relevel-history/design-sketch.html), views `stitch-a`, `split`, `path-flow`); the engineer builds
from the words below.

![Every relevel, Newest, case 34 opened](relevel-history/stitch-a.png)

![Classes that part again: the lanes split on the same row](relevel-history/split.png)

### Every relevel: a row per group of classes that leveled together

- **Who shares a row** (the game's mechanic, rule 30, and nothing else). From its reincarnation, or where the log first
  saw it, each class and the race has one climb, and each climb sits on exactly one row. Climbs that earned in one trio
  at the same levels share a row from that level on. The plan, the reincarnation they were made in, or a trio that held
  them while one helped never groups them.
  - Case 34: one row, `HUM, WAR, DRU, BRD · 1→50`. Your example: one row, `HUM, BRD, SHM · 1→38`. MNK/SHM/MAG 1→50
    together: one row, one lane. A class that only ever climbed alone: a row of its own, `ROG · 1→50`.
  - A class that reincarnates again starts a new climb, so a new row.
- **The strip** (where `.rstrip` is today). One 16 px lane for each class, with 3 px between lanes, until the level
  where it leveled together with the others. The race shares a lane with the classes that came the same way. Each lane
  is labelled where its trio changes, who first, then the trio: `HUM, BRD · WAR/DRU/BRD`, `SHM · CLR/ENC/SHM`, then
  `SHD/SHM/BRD` at 10. From that level, one block runs the height of all the lanes, drawn once, with today's zone
  segments (D1–D3 hatched, as today). Under the block: `together from 25 on SHD/SHM/BRD`. One lane and no block when
  they climbed together from the start (MNK/SHM/MAG).
- **When they part, the lanes split on the same row** (`split.png`). When classes that leveled together go on in
  different trios, or one stops, the block ends and each way they went gets a lane of its own again:
  `HUM, ENC, MNK · PAL/ENC/MNK` goes on, and `CLR · parked at 22` ends. If another trio picks the CLR up later, its lane
  goes on from 22, on the same row.
- **Helping**, only where the engine is certain. A 2 px dotted `--text` mark on the lane at the level where it waited,
  and a second `.rwords` line: `HUM and BRD helped at 25 while SHM leveled 10→25 (not in their hours)`. Its title:
  `It earned nothing then: XP goes to the lowest in the group first.` If a member's level isn't known, there is no
  mark and no line.
- **The name** (line 1, bold, gold while on now; best of Fastest gets the ★ as today): the classes, race first, in
  the game's abbreviations, then `· 1→38` in `--soft` normal weight. The span runs from the lowest climber's start to
  the row's level now. Log came late: `· 31→50`, with line 2 ending `· started before your log`. The start is never
  guessed.
- **Line 2** (`.dim`, 11.5 px): race in full · first day · state · trios: `Human · Nov 19 · now, level 38 · 3 trios`.
  - `now, level 38`: a class on the row climbs on the trio on now.
  - `parked at 31`: every class on the row is below the cap and none is on now. When lanes stopped at different
    levels, each lane says where (`CLR · parked at 22`), and line 2 reads just `parked`.
  - Every class reached the cap: no state, because the span already ends at the cap.
  - There is no "stopped". A class stays parked until it climbs again (Home's Parked list uses the same word).
- **Active** (104 px column, right-aligned): each class's own hours, which are the active hours of the trios it
  earned in, minus the hours it helped.
  - Each class gets a line, `BRD 13.8 h +≈7.4` / `SHM 9.0 h +≈7.4`. Classes with equal hours share one,
    `ENC, MNK 7.9 h`. All equal: `each 6.5 h`. One climb: plain `7.6 h`.
  - The group gets no number of its own.
  - `+≈` appears only for classes on the trio on now. It is Home's hours to go, the same answer. A parked class gets
    none (rule 2).
  - The title: `BRD's active hours from 1 to 38, on 2 trios. The hours it helped at 25 aren't counted.`
- **Kill speed** is the latest block's trio (or the one trio's). **T5-eq** and **Deaths** are the row's, one engine
  answer each.
- **The words line** (`.rwords`) tells each part in order:
  `HUM, BRD 1→25 on WAR/DRU/BRD, 8.6 h · SHM 1→10 on CLR/ENC/SHM, 0.7 h, 10→25 on SHD/SHM/BRD, 3.1 h · together 25→38, 5.2 h`.
  Case 34: `Apart 1→10: WAR on WAR/CLR/ROG, DRU on ENC/DRU/MNK, BRD on SHD/WIZ/BRD, 0.4 h each · together 10→50 on WAR/DRU/BRD, 6.1 h`.
  It wraps, to two lines at most, then ellipsizes, with the full words in its title.
- **Column heads:** `Classes` (was `Trio`), then Active, Kill speed, the level axis, T5-eq, Deaths. Under the heading:
  `A row per group of classes that leveled together · each class's own hours · +≈ is hours still to go`.
- **Reincarnations are events, not rows.** In Newest only, there is a `.evt` line where the reincarnation happened:
  `◆ Reincarnated Human, BRD, SHM, ROG to 1 · Nov 19` (11.5 px, `--muted`, not bold, the ◆ `--faint`, no gold, not a link).
- **Newest** sorts by each row's first day, newest first, so the date on the row is the one it's sorted by (#44).
  **Fastest**:
  1. The row on now.
  2. Rows where every class reached the cap, by their slowest class's hours.
  3. Under a `.divh` `Part-way`, the rest, newest first.
- **Every row is listed** (#44), parked and part-way ones included. **Nothing says "relevel N"** in History.

### A row opened

Click a row and the `.panel` opens under it (stitch-a.png, case 34).
- **Left:** `HUM, WAR, DRU, BRD · 1→50: 6.5 h each, on 4 trios.`, then a `table.st` with one line per trio, oldest
  first. The columns:
  - `Trio`.
  - `Leveled`: the members that earned (`HUM, WAR`, or `all four`).
  - `Levels`: `1→10`.
  - `Active`: that trio's own hours.
  - `Levels/h`: `·` until the engine has a rate.
  - `Against your usual`: the trio's verdict, green or red only as a verdict (rule 21), `even` (rule 27), `·` with
    no usual.
  - `XP to level`: that trio's penalty, `+30%`.

  Under the table: `Each trio is raced on its own, from the level it started. Click one to race it.`
- **Right:** the race of the line picked (a gold `tr.sel`; the latest trio when the row opens), reached by clicking a
  past one as well:
  - Heading: `WAR/DRU/BRD's race from 10 to 50, at your +30% XP to level`.
  - Verdict: `12 min ahead of your usual`.
  - Line: `6.1 h from 10 to 50. Your usual at these levels and difficulties: 6.3 h. Your best played this way: 5.9 h (MNK/SHM/MAG, its 10→50).`
  - The chart and legend are relevel-race-by-levels' race, handed this trio's record.
- **A line too short to race** (below the kills a rate needs): `Levels/h` `·`, verdict `too short to race`
  (`.dim`), and a click does nothing.
- **`In your plan →`** (gold link, after the left heading) goes to Plan's Leveling for the reincarnation the row's
  classes came from. If the plan doesn't hold that reincarnation (made before the plan, or not in it), there is no
  link.

### Your relevels, like-for-like (queue row 14)

Its lines are trio records, the same ones the opened row lists and races, named `WAR/DRU/BRD · HUM, BRD 1→25`. The
first words:
- the trio on now, still earning: `leveling now`, and only that one;
- one that ended below the cap: `3.2 h to 25`, with no "stopped" or "parked" (the classes' state is the row's);
- one that reached the cap: `7.6 h to 50`, as today.

### Visits: a relevel's header

Visits stay grouped by trio record (a visit is one trio's).
- The header reads `SHD/SHM/BRD · SHM 10→38, HUM and BRD 25→38 · Human`, then today's parts. `now` sits where it sits
  today; an ended one has no state word. The helping words follow the stretch words.
- Sorted by Start, a reincarnation is a `tr.grp` line of its own: `◆ Reincarnated Human, BRD, SHM, ROG to 1 · Nov 19`.

### Every state

- **Nothing yet:** `Your relevels show here once a class gains a level with /log on.`
- **Too little:** a one-visit row has its lane, and `·` for kill speed. Opened, its line reads `too short to race`.
- **Plenty:** a row grows a lane for each way its classes came, with no limit (six lanes are 111 px). Newest keeps
  rows in the order played. Fastest puts part-way rows under `Part-way`.
- **New to the app, old to the game:** lanes start where the log saw them, and the span says
  `started before your log`. There are no helping marks where a member's level isn't known.
- **Waiting:** a re-read keeps the rows, faded (rule 9).
- **Wrong:** nothing new, because History reads only the local log.
- **Narrow / 150%:**
  - A lane label drops its trio before its classes.
  - Line 2 is cut before the span.
  - The words line ellipsizes.
  - The opened panel stacks the race under the table below 1100 px.
- **Off the beta:** today's History (rule 24).

## Done when

- [x] Case 34 is one row `HUM, WAR, DRU, BRD · 1→50`, three lanes into one block, `together from 10 on WAR/DRU/BRD`, `each 6.5 h` - seen in main-relevels-rotation.png (a fixture render; its invented hours are `each 2.5 h`)
- [x] The user's example is one row `HUM, BRD, SHM · 1→38`, `BRD 13.8 h +≈`, `SHM 9.0 h +≈`, the helping mark and line - seen in main-relevels-helping.png (a fixture render, with equal invented hours: `each 1.9 h +≈7.4`; the per-class lines are `ARowTellsEachPartInOrderWhole`'s)
- [x] Classes that part split into lanes on the same row, the stopped one `CLR · parked at 22` - seen in main-relevels-split.png (a fixture render)
- [x] Newest is in the order of the dates on the rows, with `◆ Reincarnated …` lines; every row is listed, no "relevel N" - seen in main-relevels-rotation.png and main-relevels-split.png, and `NewestIsARowForEachGroupOfClassesWithTheReincarnationsBetweenAndNoRelevelNumber`
- [x] Fastest: the row on now, then rows at the cap, then `Part-way` - `FastestListsTheRowOnNowThenTheOnesAtTheCap` (the helping fixture is Fastest)
- [x] A row opened lists its trios (Trio, Leveled, Levels, Active, Levels/h, Against your usual, XP to level) and races the one picked; a past one clicked races it - seen in main-relevels-opened.png and main-relevels-opened-past.png (fixture renders), and `AnOpenedRowListsItsTriosAndRacesTheLatestOne`, `ClickingAPastTrioRacesItAndOneTooShortDoesNothing`
- [x] `In your plan →` on the opened row - seen in main-relevels-opened.png
- [x] Like-for-like says `leveling now` for the trio on only, no `stopped`/`parked` - `LikeForLikeSaysLevelingNowForTheTrioOnAndHoursToTheLevelForOneSetDown`
- [x] Visits' header reads `trio · who span · race`, a reincarnation line sorted by Start - `VisitsHeaderIsTheTriosLineAndAReincarnationIsALineOfItsOwn`
- [x] Off the beta, History is today's - `OffTheBetaHistoryIsToday`, and main-relevels.png (the real log, off the beta)

**Left out on purpose:** By hours (the axis toggle) is hidden while the rows are classes; it still works for today's History off the beta. The lanes and blocks are drawn by level only. A later branch can draw them by hours.

**Left for relevel-words part 2:** Home's `In History →` landing: Relevels in Newest with the row open and scrolled into view. `openRelevelRow(key)` in race.js is that landing, built and not yet wired to a link.

## What the engine adds over `TrioRelevels`, and the size

`TrioRelevels.Of` (relevel-model, on main) gives the trio records: climbers, helping, levelings, hours, kills, rates,
T5, deaths, rank, key. `TrioRelevels.Members` gives each class's level, rank and last reincarnation. This branch adds
**`ClassClimbs.Of(relevels, members)`**: one pure pass, worked out when shown, with nothing stored, no new unit sent
and no re-read.
1. **A climb per class and race.** It runs from its reincarnation (or the log's first sight, marked) to now or the
   cap, with each stretch it earned in: the trio record, from, to, and the hours it earned. The hours of a leveling it
   only waited through don't count. A `Leveling` gets its active hours if it lacks them.
2. **The together rule and the lanes.** Climbs that earn in one leveling at the same levels join from that level.
   Rows are the connected groups. Between joins and partings, lanes are the members that went the same way. Blocks
   are where every lane earns together. A parting ends the block and opens lanes again.
3. **Per class:** its hours, its state (`now`, `parked at N`, at the cap), and `+≈` taken from Home's hours-to-go
   answer for the trio on now, never re-solved (rule 14).
4. **Per row:**
   - its first day, span, number of trios and helping marks;
   - kill speed of the latest block's trio, and T5-eq and deaths;
   - the keys for Newest, Fastest (slowest class's hours) and `Part-way`;
   - the reincarnation events between rows.
5. **Tests over fixtures:** case 34, the user's example, MNK/SHM/MAG, the split, a helper, a log that came late, a
   parked class picked up later (its lane goes on), and one class reincarnating mid-row (a new row for it).

- **Engine part: about 140k.** It needs only relevel-model (on main).
- **Page part: about 100k.**
  - In History: Relevels' rows (lanes, blocks, split, labels, the hours column, words, events, sorts), the opened
    panel and click-to-race, Visits' headers, like-for-like's words, and `In your plan →`.
  - Five fixture shots.
  - It races with relevel-race-by-levels' race. If that branch isn't on main when this part starts, the opened row
    races with today's chart from the trio's start level, and the race branch swaps its own in.
- **The designer's review:** about 100k. **Total: about 340k.** relevel-words' Plan picture and Home's picture build on
  this engine part.

### Engine part: done when (`ClassClimbs.Of`, Analysis/ClassClimbs.cs, tests in ClassClimbsTests.cs)

- [x] The user's example is one row, each class's own hours without the hours it helped, the helped-at marks only where the level is known - `BardAndRaceOneToTwentyFiveThenAShamanAloneThenAllThreeIsOneRowWithEachOwnHoursAndHelpingLeftOut`, `TheMembersThatWaitedAreMarkedWhereTheEngineKnowsTheirLevel`
- [x] Its strip is lanes then one block; its state is `now, level 38` with Home's hours to go on each class, else parked - `ThePiecesAreLanesThenOneBlock`, `TheRowOnNowIsNowAtItsLevelWithTheHoursToGoOnEachClassAndTheOneSetDownIsParked`
- [x] Case 34 is one row, three lanes into one block, equal hours for each - `CaseThirtyFourIsOneRowThreeLanesIntoOneBlockAndEachClassHasTheSameHours`
- [x] Three classes together from the start are one row, one lane - `ThreeClassesTogetherFromTheStartIsOneRowAndOneLane`
- [x] Classes that part split into lanes on the row, the one set down parked at its level; picked up later, its lane goes on - `ClassesThatPartSplitIntoLanesOnTheSameRowAndTheOneSetDownIsParkedAtItsLevel`, `AClassPickedUpLaterGoesOnFromWhereItWasSetDownOnTheSameRow`
- [x] A log that came late starts where it first saw them, marked - `ALogThatCameLateHasARowFromWhereItFirstSawTheClasses`
- [x] A class that reincarnates again starts a new row; reincarnations come out as events - `AClassThatReincarnatesAgainStartsANewRowAndTheOldClimbStaysParked`
- [x] Newest and Fastest keys - `NewestGoesByTheDateOnTheRowAndFastestPutsTheRowOnNowThenTheOnesAtTheCapThenPartWay`

## Replaced: option A, trio first (12-01, kept for the record)

*Replaced by the picks above. Nothing below is built. Report #44 (Newest by its own date, every row listed) and queue
row 14 (`leveling now` only for the one on) carried into the design above.*

### Every relevel: a row per trio's leveling

![The regular, Dec 1, Newest](relevel-history/after-a.png)

*Sketch (HTML on the app's own app.css, [sketch.html](relevel-history/sketch.html), `#a`), not the running app.*

- **One row per relevel**: one trio's unbroken leveling. A relevel played across several days is one row; a trio picked
  up again after another trio levelled is a new row.
- **The name** (line 1, bold trio, the span in `--soft` normal weight): `WAR/DRU/BRD · BRD 1→23`.
  - The span is the lowest climber's, from where it started to where it is (the lowest always earns, so this is the
    relevel's whole span).
  - The climbers are named in the game's abbreviations, race first: `HUM, BRD 1→25`, `HUM, WAR 1→10`, `DRU 1→10`. When
    the race and all three classes climbed the whole span, no names: `MNK/SHM/MAG · 1→50`, `WAR/DRU/BRD · 50→55`.
  - The log came late (the first level seen is 31, nothing before): `WAR/DRU/BRD · 31→50` with line 2 ending
    `· started before your log`. Never a guessed start.
- **Line 2** (`.dim`, 11.5 px): race (full name) · first day · its state:
  - the one being played: `now, level 31` (the row is gold, as today);
  - the last relevel, its climbers below the cap, its trio set down and no other trio levelling since: `parked at 31`
    (rule 16's word: this one goes on if its trio is picked up next);
  - ended below the cap because another trio levelled: `stopped at 25`. Never "done" or "parked": it won't resume. Its
    title (hover) says `Another trio levelled after this one. Playing WAR/DRU/BRD again starts a new relevel from 25.`
  - reached the cap: nothing more (the span already ends at the cap).
- **Helping**, where the levels say so for certain: a second `.rwords` line under the strip, after the stretch words.
  - A climber below the cap in the trio that earned nothing while a lower one climbed: `HUM and BRD helped at 25 while
    CLR climbed 1→25 · all three climb from 25`; on a short one, `HUM helped at 10`.
  - Several climbers at different levels (case 11): `ENC helped at 20 and WAR at 25 until BRD reached them, then
    climbed with it`.
  - The strip gets a 2 px `--text` mark (`.rhere`'s look) at each level where helpers start to climb; the legend adds
    `▏ a helper starts to climb` only when a mark is on screen.
  - The helping line's title: `It earned nothing then: XP goes to the lowest in the group first.`
  - Unknown member levels (new to the app, old to the game): no helping line and no mark, never a guess.
- **Reincarnations are events, not rows.** In Newest only, a thin line between rows where it happened (`.evt`, new: 11.5
  px, `--muted`, a `.dim` ◆, no gold): `◆ Reincarnated Human, BRD, CLR, ENC to 1 · Nov 28`. It names the race in full,
  then the classes. It is not a link and has no numbers. Fastest has no event lines.
- **Newest** sorts by each relevel's first day, newest first: the date on the row is the date it's sorted by (#44).
- **Fastest**: the one on now first; then relevels that ran from 1 to the cap, by the race's hours as today; then, under
  a `.divh` line `Part-way relevels`, the rest (stopped, parked, short and 50→55 ones), newest first. Branch 2 may race
  these by levels and change this order.
- **Every relevel is listed** (#44): stopped and parked ones included, each with its strip, Active, kill speed, T5-eq
  and deaths. A parked one has `+≈` hours to go as the one on has; a stopped one has none.
- **Columns**: the trio column widens from 190 to 230 px (rule 26) so `WAR/CLR/ROG · HUM, WAR 1→10` fits whole at
  100%; everything else keeps its width. Where a name still doesn't fit, the race and day on line 2 are cut, never the
  span.
- **Splits**: a part-way row shows minutes only in the columns its span covers, `·` in the rest, and its Total.
- **Nothing on screen says "relevel N"** in History: the row's date line drops `relevel 13 ·`. Campaign's counts are
  branch 4's.

### The guildmate who rotates, and Kunark

![Case 34 and a 50→55, Newest](relevel-history/after-b.png)

*Sketch, `#b`.* Each class's 1→10 on another trio is its own short row (`SHD/WIZ/BRD · BRD 1→10`, `ENC/DRU/MNK · DRU
1→10`, `WAR/CLR/ROG · HUM, WAR 1→10`); `WAR/DRU/BRD · 10→50` is a new relevel. Kunark's `WAR/DRU/BRD · 50→55` is a
plain row, its stretch words ending `· +0% XP to level`; the axis runs to 55 once the cap is 55. The 50→55 is a sliver
on By level: By hours draws it at its length.

### Your relevels, like-for-like (queue row 14)

On the same picture, below Every relevel. Each row's name is the same as Every relevel's (`WAR/DRU/BRD HUM, BRD 1→25`
in place of `WAR/DRU/BRD relevel 13`). The first words of its line:
- the relevel being played: `leveling now`, and only that one;
- parked: `parked at 31`;
- stopped: `3.2 h to 25 · stopped`;
- reached the cap: `7.6 h to 50`, as today.

### Visits: a relevel's header

![Visits, newest first](relevel-history/after-c.png)

*Sketch, `#c`.*
- The header's title is the row's name and race: `WAR/CLR/BRD · CLR 1→31 · Human`, then today's parts. `now`, `parked
  at 31` or `stopped at 25` sit where ` · now` sits today. The helping words follow the stretch words.
- Sorted by Start, a reincarnation is a `tr.grp` line of its own where it happened: `◆ Reincarnated Human, BRD, CLR, ENC
  to 1 · Nov 28`. Sorted by any other column, no event lines (as the headers today).
- Headers come one per relevel, so a reincarnation played on several trios is several headers, each with its own numbers.

### Every state

- **Nothing yet:** `Your relevels show here once a trio gains a level with /log on.` (was "…once a reincarnated trio
  reaches the cap": stopped, parked and short relevels list now).
- **Too little:** a relevel with one visit has its row, its strip and `·` for kill speed.
- **Plenty:** a player who swaps often has many short rows; Newest keeps them in the order played, Fastest puts them under
  Part-way relevels.
- **New to the app, old to the game:** spans start where the log does; no helping where a member's level isn't known.
- **Waiting:** a re-read keeps the rows, faded (rule 9).
- **Wrong:** nothing new; History reads only the local log.
- **Narrow / 150%:** the name cuts line 2 first; the helping line ellipsizes (`.rwords`) with its full words in the title.

*(Option A's "Done when" list is gone. The list that counts is under "Done when" after the design.)*

## The user's answers (12-01, third round)

- **Stopped vs parked:** open. The user: "CLASSES relevel. Trios are just the mechanism. In this example the BRD is releveling from 1->50 ... I think I'm flip flopping. Let me see two different UX's. One where the trio is a first class citizen. One where the class is the first class citizen and trios are invariants to support it." A designer options pass shows both (this branch's worktree, `options.html`); this spec waits for the pick.
- **Clicking a past relevel races it:** yes, in this branch (moved from relevel-race-by-levels).
- **Report #44, queue row 14:** as designed.

## Options: trio first or class first

The user, 12-01: "CLASSES relevel. Trios are just the mechanism ... Let me see two different UX's. One where the trio is
a first class citizen. One where the class is the first class citizen and trios are invariants to support it." And on
the planning page (Campaign today): "There is value in tracking reincarnations. There is value in planning and tracking
trio leveling progress ... There is missing a clear separation between those two, and an integration point between
them." Choices page: [options.html](relevel-history/options.html) (ids `unit`, `race`, `rows`; `changes` is notes only).
Sketches: [options-sketch.html](relevel-history/options-sketch.html), made-up numbers, the app's app.css. This spec's
"What the player sees" above is option A and waits for the pick.

**The cases, in every picture:** the user's example with helping inside it (WAR/DRU/BRD takes HUM, BRD 1→25;
CLR/ENC/SHM the SHM 1→10; SHD/SHM/BRD the SHM 10→25 while HUM and BRD help at 25, then all three, at 38 now);
MNK/SHM/MAG leveling three classes 1→50 together; case 34 (three 1→10s on their own trios, then WAR/DRU/BRD 10→50).

| | A. Trio first (today's design) | B. Class first (designer's pick) |
|---|---|---|
| History's row | One trio's unbroken leveling: `SHD/SHM/BRD · SHM 10→38` | One class's climb from its reincarnation, the race beside it when it climbed the same way: `HUM, BRD · 1→38`, its trios on a bar under the strip |
| A row opened | The trio's race from where it started | Each trio's line (levels, hours, levels/h, verdict, XP to level), the helping hours left out; click one to race it |
| "How fast was my BRD's relevel?" | No one number: two rows, and the 25→38 is inside a row named by the SHM | `13.8 h` from 1 to 38, on its row and on Home |
| "How fast is WAR/DRU/BRD?" | Its row: `8.6 h`, 1→25 | Its line in the BRD's opened row: `8.6 h · 2.8 levels/h · 12 min ahead` |
| Ends below 50 | `stopped at 25` (the open stopped-vs-parked question) | A trio's part just ends; the class is `parked at 25`, Home's word for classes |
| Planning page, Leveling | Trios to level with, one line each; plan line = History row | Climbs to 50, each with the trios that carry it; the trios listed once below |
| Where it meets Reincarnations | A reincarnation lists the trios that level its classes | The class: a reincarnation starts its classes' climbs, each climb names its trios |
| Raced, compared with sharers | The trio relevel by levels (the engine's record) | Question `race`; sharers compare the same trio records, and later climbs too |
| Engine | `TrioRelevels.Of` as built | Adds a climb per class and race over those records (from its reincarnation or the log's first sight to the cap or now, the records it earned in, hours without helping, state); worked out when shown, nothing stored |

![A: History](relevel-history/opt-a-history.png) ![B: History](relevel-history/opt-b-history.png)
![A: Home](relevel-history/opt-a-home.png) ![B: Home](relevel-history/opt-b-home.png)
![A: planning page](relevel-history/opt-a-plan.png) ![B: planning page](relevel-history/opt-b-plan.png)

**Follow-ups, if class first:**
- `race`: Home's race and verdict judge **the trio on now, from where it started** (pick; the race-by-levels design
  stands, one trio is one race even when classes with different pasts climb together) or **the class's climb from 1**
  (![](relevel-history/opt-b-home-climb.png): a verdict that includes trios set down, Home races one of two climbing
  classes, and a best climb played the same way rarely exists).
- `rows`: **a row per class, shared only by classes that climbed exactly the same way** (pick; case 34 is three rows
  of 6.5 h) or **classes that climb on together share a row** (case 34 one row of 7.3 h, a group's number no class has,
  and a rule for when a group forms).

**Why B:** it is the user's own words (classes relevel; trios carry them), and the rest of the design already leans
that way: Home's Parked list is classes (yes, 12-01), a reincarnation is an event on classes, and the class's climb is
the natural meeting point between Reincarnations (which starts it) and Leveling (whose trios carry it). The trio keeps
every number it earned, on each climb's line and as what Home races, so nothing A offers is lost. Its cost: a trio
that carried several classes is drawn on several rows (counted once in typical), and A fits the planned-trios list one
to one where B lists trios under climbs. If B is picked, "What the player sees" is redone around climbs in this branch,
about 100k more for the per-class climb.

- **The end-to-end path (the user, 12-01).** "Planning reincarnations, and planning trios, and ask routes, all connect for an end-to-end experience to get users from where they are to where they want to be. Our mission statement is to provide EFFICIENT paths/routes to re-leveling, so it's important to find a smooth transition and integration point between all of these, without building a complex abstraction over the core game mechanics and semantics." So: plan the reincarnation, then the trios that carry the classes back up, then Ask's route for the trio on now, each handing to the next. Every word and unit on screen is one the game already has (class level, reincarnation, trio, zone, difficulty).

## The user's picks (12-01, fourth round)

`unit` = class first, with a note: "The separate lines for BRD / HUM,WAR / DRU I find confusing, because they leveled
together from 10+ ... We need to play with ideas of how to stitch things together. (This is where I start to lean
towards trio, but I still like the class-first mentality)". `race` = the trio on now. `rows` = a row per class, which
the note reopens. And the path end to end (design rule 32, branch relevel-words).

## Options: stitching classes that leveled together, and the path end to end

Choices page: [stitch.html](relevel-history/stitch.html) (ids `stitch`, `part`, `path`). Sketches:
[stitch-sketch.html](relevel-history/stitch-sketch.html), made-up numbers, the app's app.css, the same cases as the
options above. Class first holds in all three: every class keeps its own hours, every trio its own numbers and race.

| | A. Branch and merge (designer's pick) | B. Trio rows, class lens | C. Class rows, joined |
|---|---|---|---|
| A row | The classes that ended up leveling side by side in one trio: a 16 px lane per class (or race with the classes that came the same way) until the level they leveled together, then one block for all, drawn once | One trio's leveling, the classes it leveled under its name; `Show BRD` above the list turns it into that class's total since each reincarnation and its trios | A class's levels on one trio; lines at the left join classes into the row where they went on together |
| Your example | 1 row `HUM, BRD, SHM · 1→38`, `BRD 13.8 h`, `SHM 9.0 h` | 3 rows; the lens: `BRD · 1→38 · 13.8 h` | 4 rows joined at 25 |
| Case 34 | 1 row, 3 lanes into `together from 10 on WAR/DRU/BRD`, `6.5 h each` | 4 rows | 4 rows, three joining one |
| A member helping | ▏ on its lane where it waited; `HUM and BRD helped at 25 while SHM leveled 10→25` | Words line on the trio's row | Words line on the row it helped |
| MNK/SHM/MAG 1→50 | 1 row, 1 lane | 1 row | 1 row |
| "How fast was my BRD?" | On the row | One click (the lens) | On the joined row, `from 1: BRD 13.8 h` |
| "How fast is WAR/DRU/BRD?" | Its block's words, `6.1 h`; opened, its line and race | Its row | The joined row's own `6.1 h` |
| Costs | A row grows a lane per class before they meet; Fastest orders rows by their slowest class's hours to 50 | First look is trios | Case 34 is still four rows; the class's number sits on another row |

![A: branch and merge](relevel-history/stitch-a.png)
![B: trio rows, class lens](relevel-history/stitch-b.png)
![C: class rows, joined](relevel-history/stitch-c.png)

**Why A:** it draws the user's sentence (apart, then together from 10), keeps each class's hours with no number for the
group, and is one picture the plan, Home and History can all show. Opened, it lists each trio's own line (levels, hours,
levels/h, verdict, XP to level) and races the one clicked; Kill speed on the row is the together block's trio. Rule:
classes that earn in one trio at the same levels after their reincarnation share a row from there (the game's own
mechanic, rule 30); nothing groups them by plan or by reincarnation. Follow-up `part`: when they part again, the lanes
split on the same row (pick) or a new row starts.

**The path, for A** ([path-flow](relevel-history/path-flow.png), [path-plan](relevel-history/path-plan.png)):
1. Plan, Reincarnations: row 13 shows `HUM 38 · BRD 38 · SHM 38 · ROG 1` and `Leveling back to 50 →`, which lands on
   Plan's Leveling part: the same lanes and blocks, played solid, planned dashed (`+≈7.4 h`, Ask's route; a trio never
   played gets no hours, rule 2), and `Trios to level with, from your class roles`.
2. A trio's `Its route →` lands on Ask's route for that trio from its level to 50. Playing it needs no click: log it in,
   and Home follows (rule 16).
3. Home: `Leveling now · on SHD/SHM/BRD` over `HUM, BRD, SHM`, the picture small, `BRD 1→38 · 13.8 h · SHM 1→38 ·
   9.0 h`, the trio on now's race, and today's `Your route · Change →`.
4. Home's `In History →` lands on the row, opened.
5. History's `In your plan →` lands on Plan's Leveling for that reincarnation.

Only the game's nouns on screen (reincarnation, race, class, level, trio, zone, difficulty) and Ask's route. Every
number on the picture is one engine answer, so `+≈7.4 h` is the same on Plan, Home, Ask and History.

**Size, if A and the path:** this branch's History (engine: per-class lanes and the together rule over the trio records,
about 140k with the climbs; page: lanes in the strip, about 60k); relevel-words takes Plan's Leveling picture, Home's
small one and the links (about 80k more there); Ask's route for a trio not on now is new (about 60k, a branch of its own).
This spec's "What the player sees" is redone around A once the user picks.

## Reviews

- architect: (12-01) one must fix (Help merged marks across trios; tests 28328cdb had been changed to the code), three should fix (like-for-like names, openRelevelRow unwired, TrioVerdictOf cache); the Visits join stays as debt. All fixed (8eb33829, 0a5e7de9, 8fb1782c): helping sentences per climb with the spec's `10→25` restored in both tests, lines named by trio and who climbed, the verdict cache one stamped value, `In History →` left for relevel-words part 2.
- designer: (12-01) 4 must fix (helping spans merged, opened shot = past shot, verdict disagreed with its hours, "relevel N" in Where the hours went), 6 should fix (Active overflow, split lane labels, blank Deaths, words wrap vs spec, like-for-like names, legend words); all fixed and re-rendered (scratchpad hist\out3). Rows, lanes, blocks, events, line 2 and the opened table matched the spec.
