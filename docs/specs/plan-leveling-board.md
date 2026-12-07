# Plan → Leveling becomes a board of your classes by level, with the trios in order under it

**Why:** Report #45 on Plan → Leveling: "This is super confusing. What am i looking at?" After the data fix
([plan-leveling-clear](plan-leveling-clear.md), ships first: only classes below the cap, a fresh reincarnation on its
own trio), the user, on its after.png: "I still don't look at this list and think 'oh this makes sense.' And can we
improve the Ux over a simple list?" Of three layouts (plan-leveling-clear, "Layout options") the user picked
**B, Board by level**, with these notes:

> "Kunark day one still needs room for the 1->50 grind as well when people reincarnate at 55. Maybe it changes to a
> 50->54 lane, and a 55 lane on 12/08? The bottom list of what to level could use line breaks, or numbering. Also,
> what if someone wants to renumber them? Also, will the pairings default to what the person used to reincarnate
> as? I assume it'll use class roles much like the reincarnation/campaign planning works/worked. What if people want
> to edit their leveling trios?"

Also decided (12-01): hours per trio and the date back at the cap are in this branch; the per-class climb picture
(relevel-words Part 2) stays its own branch. Rules that shape it: classes relevel and trios are how (design.md 30),
the end-to-end path (32), the cheapest path by default with hand edits priced (8), plans hold only overrides (23).

**Players:** every player with a reincarnation behind them, most of all a veteran with classes spread over levels;
a new player on their first climb; every Kunark buyer on 12-08, when all 16 classes and the race sit at 50 below 55.

## What the player sees

| Before (plan-leveling-clear's after) | After: mixed roster |
|---|---|
| ![Before](plan-leveling-board/before.png) | ![After](plan-leveling-board/mixed.png) |

| New player | Kunark day one (a buyer) | Mixed roster, after two edits |
|---|---|---|
| ![](plan-leveling-board/new.png) | ![](plan-leveling-board/kunark.png) | ![](plan-leveling-board/mixed-edit.png) |

Static mock-ups on the app's app.css, made-up data. Changed from option B's pictures, and why:
- **The list under the board is a numbered table, one trio per line** (the user: "could use line breaks, or
  numbering"), with its hours and the date back at the cap on each line, and ▲ ▼ and `Change…` on each.
- **Each tile carries its trio's number** (`1 BER/PAL/ROG`), so the board and the order read as one thing.
- **An empty level column shrinks to a slim one**: on Kunark day the 17 tiles get the width and the five empty
  columns no longer fill the card with "none" (B's weak point). The cap column holds small chips, not full tiles.
- **After 12-08 a buyer's board has seven columns**, `1–9 … 40–49`, `50–54`, `At 55` (the user's lanes).

The page, top to bottom: the heading, the Next card, the board, the order. The climb cards and the trio card of
today's Leveling tab go; the Kunark line moves into the order's totals.

### Heading
`Leveling`, then `.dim`: `Each class's level, the trio that levels it, and the order to play them in, back to 50.`
(a first climb: `…, to 50.`; a buyer from 12-08: `Kunark raised the cap to 55 on 12-08. Each class's level, the trio
that levels it, and the order to play them in.`). The cap is `cap()`, never a literal.

### Next card (`section.card`, as option B)
`NEXT  BER/PAL/ROG with High Elf · HIE, BER, PAL, ROG 1→50 · ≈ 9.5 h (i)  [now]` and `Its route →` (`.btn.primary.sm`,
Ask's level answer, as today's `data-ask-q="level"`). It is row 1 of the order. Under it, one `.dim` line, only when
there is something to explain:
- the race below every class: `High Elf is at 1 and earns first on any trio, so it levels fastest beside
  reincarnation 14's own classes, all at 1.`
- full bars at the cap's level: `Their bars filled at 50, so all four reach 51 on the first kill.` (rule 25)
- the player moved row 1 and it costs: `You moved it first. High Elf earns first on any trio, so it climbs 1→34
  alone before DRU and BRD earn.`
- the trio on now isn't known: `Which trio you're on isn't known yet. Type /who in game and Home follows it.`
  (plan-leveling-clear's words). No `now` chip, and no `Its route →`.

`now` and `Its route →` show only when row 1 is the trio on now. When the trio on now is another row, the Next card
has neither, and that row has both.

### The board: `Your classes by level`
Right of the heading, `.muted`: `7 of 16 classes below 50, 9 at 50` (`3 classes and Human, all below 50`;
`16 classes and High Elf, all at 50, below 55`).

- **Columns** (new `.lboard`, `.lcol`): `1–9`, `10–19`, `20–29`, `30–39`, `40–49`, `At 50`. For a Kunark buyer from
  12-08 (the cap the data gives is 55): `1–9` … `40–49`, `50–54`, `At 55`, so a class reincarnated at 55 climbs
  through the same lanes from 1. A non-buyer's board stays at `At 50`, as does everyone's before 12-08. A player whose
  Kunark isn't known yet is treated as a buyer (decided 11-29), as everywhere else.
- **Widths:** a column with tiles takes a share of the width by its count; an empty one is 78 px with its label and
  `none`. The cap column is narrower than a full one.
- **A tile** (`.cell`, new `.ltile` for its padding and second line): the class, or the race by its code (HIE, HUM,
  rule 14), and its level; under it, the gold order number and the trio: `1 BER/PAL/ROG`. `50+` when its bar at 50 is
  full (rule 25). The trio on now's tiles are `.cell.now` (gold outline and text). The race's tile is the trio it
  climbs on first.
- **At the cap:** small chips `WAR 50` (new `.capchip`), no trio: nothing to level.
- **A class below the cap with no trio** (/who placed it, the log never saw it earn, plan-leveling-clear's edge case):
  its tile reads `no trio yet` under it, and it has no number. `Change…` on any row can add it.
- Legend, `.dim` 12px: `Under each class: its trio and that trio's place in the order below. Gold: the trio you're
  on.` plus, when a tile shows `50+`, `50+: its bar at 50 is full, so 51 comes on the first kill.` and, for a player
  with only their first trio, `Your other classes show here once your log sees them earn XP.`

### The order: `The trios, in order`
Right of the heading: `Pathfinder's order: the fewest hours` (`.dim` 12px), or, once the player has moved a row or
changed a trio, `Back to Pathfinder's` (`.link`, as on Class roles), with `updating…` (`.chip`) beside it while an
answer is on its way.

A header row in `.lbl`: `Trio`, `Who levels`, `Hours`, `Back at 50` (`Back at 55` for a buyer from 12-08). Then one
row per trio (new `.lrow`, a grid; a line between rows):
- the number (`.num`, gold), the trio (bold), who levels and from where to where: `HIE, BER, PAL, ROG 1→50`;
  `DRU, BRD 34→50`; a race below the rest: `HIE 1→34, then HIE, DRU, BRD 34→50`; helpers named only when the row
  levels one class: `BER 50→55 · PAL and MNK help` (`.dim`).
- `≈ 9.5 h`, or `–` where no hours are known (51–55 until someone has leveled them).
- `about 12-03`: the day the row's classes are back at the cap, counting the rows above it, at the player's hours a
  day. `–` until a week of play.
- right-aligned: on the trio on now, `now` (`.chip.gold`) and `Its route →` (`.link`); then ▲ and ▼ (`.iconbtn`, as
  Class roles' carries: the first ▲ and the last ▼ disabled; no arrows with one row); then `Change…` (`.btn.sm`,
  `Close` while open).

Under the rows, three lines:
- `259 levels to go (210 class levels, 49 for High Elf) · ≈ 18.6 h at your pace on your last 5 relevels (i)`. The
  part in brackets is `.dim`. New player: `… ≈ 14 h at the pace of players who share, at 23–50 (i)`. When the player's
  order costs more: `≈ 24.6 h, 6 h more than Pathfinder's order · at your pace …` (plain text: a price, rule 21).
  The (i): `Each level's hours at your pace at that level, on any trio, from your last 5 relevels, with that level's
  XP penalty. Where you have fewer than 3 relevels at a level, players who share fill it in.`
- `All back at 50 about 12-06, before Kunark on 12-08, at the 3.8 h a day you've releveled in the last 14 days (i)`
  (the (i) is today's `campDeadlineLine` one). After 12-08, or for a non-buyer, no Kunark part. Under a week of play:
  `A date for 50 shows after a week of your play.` Kunark day: `Hours and dates show once you or players who share
  have leveled 51–55. (i)`
- `Then: reincarnation 15 · Reincarnations →` (`.dim`; the link opens Plan → Reincarnations). First climb: `Then:
  your first reincarnation · Reincarnations →`. Buyer from 12-08: `Then: reincarnation 15, at 55 · Reincarnations →`.
  This is where the trios hand back to the reincarnation plan (rule 32).

### Change… (one trio)
Opens under its row, in `.camp-pop` as Swap… does (mixed-edit.png):
- `Change ENC/MAG/NEC`, and right, `.dim`: `Pick three classes`.
- The 16 classes as `.cell` buttons, 8 to a row, each with its level; the three picked are gold (chosen, rule 29).
  A class below the cap that levels on another row says so under it: `on 2`. Picking it moves it here.
- What the trio does, from the engine, as the player picks: `ENC/DRU/BRD: DRU and BRD 34→38, then ENC, DRU and BRD
  38→50 · ≈ 4.0 h`, and `.dim`: `DRU and BRD move here from 2. WAR/DRU/BRD leaves the order: nothing below 50 is left
  on it.` and `Your order: ≈ 24.6 h → ≈ 23.1 h` (only when the hours change).
- `Save` (`.btn.primary.sm`), `Cancel` (`.btn.sm`). Save is disabled until three are picked.

## Where the trios and the order come from

| | What it is | Exists or new |
|---|---|---|
| **Each class's trio, by default** | The trio its reincarnation was made with, until it earns on another; then the trio it last earned on. So yes: a fresh reincarnation levels with the classes it reincarnated with | Exists after plan-leveling-clear |
| **Class roles** (carries, the survival check) | Seat the classes of each reincarnation in Reincarnations, before it is made. They reach Leveling through that reincarnation's trio, and only there: the one place the two meet | Exists, unchanged |
| **Swap… on a reincarnation** | Changes which classes reincarnate together, before the reincarnation. Leveling no longer links to it | Exists, unchanged |
| **Pathfinder's order** | The fewest hours: the race climbs beside the most classes at its level (a fresh reincarnation's own trio), then the rest, those back at the cap soonest first | New (engine) |
| **Hours per row, the date per row, the totals** | Per level: the player's pace there with that level's penalty, players who share where thin | New (engine) |
| **▲ ▼ and Back to Pathfinder's** | The player's own order; its price shows in the total, and before the click in ▲'s and ▼'s tooltip (`Move up: 6 h more`; nothing when it costs nothing) | New here; the same controls as Class roles' carries |
| **Change…** | The player's own trio for a row; its hours and what it moves show before Save | New; the same popover as Swap… |
| **When play disagrees** | A class that earns on a trio other than its row's moves to the trio it earned on, and a hand edit for that class gives way. The rest of the player's order and trios stay | New |

The order and the trios a player changes are kept with the plan, beside Swap…'s pins; the plan holds only what the
player overrides (rule 23). A fresh player, and one who clicks `Back to Pathfinder's`, holds none.

## Every state
- **Nothing yet:** no class known: the board card reads `Your classes show here once your log sees them earn XP.
  Type /who in game.` No Next card, no order.
- **Too little:** hours from players who share, said so in the total; no date until a week of play.
- **Plenty:** 16 classes and the race; up to 6 rows (Kunark day). The board grows a row of tiles, never a scroll.
- **Every class at the cap** (before 12-08, or a non-buyer): no Next card; the board holds only the cap column's
  chips; the order card reads `Every class is at 50.` and `Then: reincarnation 15 · Reincarnations →`.
- **Kunark day, a buyer:** kunark.png. **A non-buyer after 12-08:** as before 12-08, cap 50.
- **Waiting:** after ▲, ▼ or Save, the board and the order stay as they were, faded, with `updating…`, until the
  answer arrives (rule 9).
- **The window:** under 1,150 px the board's columns become rows (the label left, the tiles wrapping right; an empty
  one is one short line), and an order row puts its buttons on a second line. At 150% the same.

## Done when
- [x] The board shows every class and the race by level, each tile with its trio's number and name, the trio on now gold - seen in main-plan-leveling.png
- [x] The trios are numbered rows, one per line, each with who levels, `≈ … h` and `about <date>` (▲ ▼ and `Change…` are leveling-trio-edits') - seen in main-plan-leveling.png
- [x] The total names its levels, hours and source, and the date line names Kunark on 12-08 - seen in main-plan-leveling.png
- [x] `Then: reincarnation <n> · Reincarnations →` ends the order - seen in main-plan-leveling.png
- [x] A first climb: one row, hours from players who share, `A date for 50 shows after a week of your play.` - seen in main-plan-leveling-new.png (a new shot)
- [x] A buyer on 12-08: columns `1–9` … `40–49`, `50–54`, `At 55`, every tile in 50–54 with `50+` where its bar is full, the five empty columns slim, hours `–` and the 51–55 line - seen in main-plan-leveling-kunark.png (a new shot)
- [x] Every class at the cap: `Every class is at 50.` - seen in main-plan-leveling-capped.png (a new shot)
- [x] Pathfinder's order levels the race beside a fresh reincarnation's own classes - an engine test
- [x] A row's hours add each level's pace per XP times that trio's penalty at that level - engine tests

## Size of the engineer's part
- **Engine** (new `LevelingBoard`, from what `RelevelWords.Trios` gives after plan-leveling-clear): tiles, Pathfinder's
  order, hours per row from per-level pace and penalty, dates, the price of each ▲ ▼ move, Change…'s preview (a window
  round trip like `campaignOptions`), the overrides applied and given way to by play; tests. About 350k.
- **Page** (campaign.js's Leveling tab, app.css `.lboard` `.lcol` `.ltile` `.capchip` `.lrow`, the popover, the
  narrow layout, five new DevSnapshots shots): about 250k.
- **Stored:** the order and trio overrides are new fields in the stored plan. If the lead counts that as "what's
  stored", the floor is risky: qa and the architect before code, about 200k more.
- Standard, about 600k, plus the designer's review.

## Not doing
- The per-class climb picture: relevel-words Part 2.
- `Its route →` on a trio that isn't on now: ask-route-any-trio.
- Pathfinder regrouping classes into new trios by default (question 1).

## Decided (the user, 12-01)
1. **Scope:** the engine first (branch plan-leveling-board), then the board page as its own branch. ▲▼ reordering, `Change…`
   and the saved order and trio edits are a third branch, [leveling-trio-edits](../queue.md) (standard→risky: new fields in
   the stored plan, about 450k), after the page.
2. **Regrouping:** the board keeps the trios as reincarnated or last played; `Change…` (later) offers the cheaper regrouping first, with its hours.
3. **Pathfinder's order holds while you are on another trio;** Home follows whatever trio is on.
4. **Hours for a trio that hasn't played those levels:** your pace at those levels on any trio (players who share where you have fewer than 3
   relevels there), said so in the (i); that trio's own pace once it has played them. Always `≈`. This brings back, on purpose and with its
   source named, what 0.9.37 removed as a guess.

Engine, as built (`Analysis/LevelingBoard.cs`): `LevelingBoard.Of` (columns, tiles, rows, totals, dates, the Next note); `PaceTable` is the three
layers of decision 4, hours per XP at multiplier 1, and `BoardInput.Multiplier` gives each trio's penalty per level. Each row is simulated by rule 30
with one level per member across the rows: the lowest-level members of the row's three earn, the race rides every row it is below the cap on; a step
whose bar is full costs nothing; the trio on now's hours are Home's hours to go (`HoursToGo`). Pathfinder's order tries every order (up to seven
rows) for the fewest hours, ties to the row back at the cap soonest. Hand edits (▲▼, Change…) are leveling-trio-edits': see
[its spec](trio-edits-engine.md).

## Questions for the user (answered above)
1. **Should Pathfinder suggest regrouping classes?** ENC 38 alone on ENC/MAG/NEC might level faster beside DRU and
   BRD at 34. *Recommended:* the default stays the trios you reincarnated with or last played, and `Change…` opens on
   Pathfinder's best regrouping for that row, with its hours, as the first choice.
2. **Order when you're on another trio:** Pathfinder's order is the fewest hours even when the trio on now is row 3
   (row 3 gets `now`, and Home follows what's on). *Recommended:* yes, because the race makes order costly (6 h in
   mixed-edit.png).
3. **Hours from your pace at those levels, on any trio** (0.9.37 removed hours for a trio never played as a guess).
   *Recommended:* yes, said in the (i), with that trio's own pace once it has played those levels.

## Reviews
- architect: approved. Engine (c965c865) and page (to 6d4430f0): one answer per number (the trio on now's row is Home's hours with their source), nothing new stored or sent, the cache keyed on play, hour, Home's hours, cap and the community file. Players who share are at multiplier 1 already (the community's minutes are rank 0, `RouteModel` with no `Xp` multiplies by 1), so decision 4 holds with no double penalty. Fixed myself: "your pace" is now your last 5 relevels at a level as the (i) says (`BoardPace.YourLast`, tested), and the count line for capped classes with the race below no longer says "all at 49". Should: the Next card's (i) describes per-level pace while its hours are Home's route; the first-climb, Kunark and capped states are proven by shots only.
- engineer: all three musts and the shoulds done, tests first where the shape allowed: one level per member across rows (a class below the cap earns on the first row it is in, helps only from the cap); pace per XP with `BoardInput.Multiplier` per trio and level; hand edits (`BoardEdits`, `TrioEdit`, `Change`, ▲▼ prices, `NextNote.Moved`) and their tests and Done-when lines moved to leveling-trio-edits; `HoursToGo` for the trio on now; full-bar steps free; a test with eight rows.
- designer: approved. Re-checked my nine findings on the engine-built shots (main-plan-leveling, -narrow, -new, -kunark, -kunark-totals, -capped, copied into plan-leveling-board/): (1) "all four reach 51 on the first kill" and "51 comes on the first kill"; (2) the total names its source (Home's route for the trio on now, your pace, players who share) with an (i), and a first climb says only "at the pace of players who share"; (3) no race note on a first climb; (4) row 1 reads "BER, HIE, PAL, ROG 1→50" and 215 + 49 = 264 adds up; (5) High Elf by name in sentences, HIE in tiles and Who levels; (6) an (i) on the date line and the 51–55 line; (7) capped has no legend and no order line; (8) "At 50" on a first climb; (9) the narrow, Kunark-totals and `50+`-on-the-trio-on-now shots. Fixed myself: the total read "≈ 20.0 h Home's route for the trio on now…", now "≈ 20.0 h from Home's route…" (campaign.js; the copied shot predates it). Idea, still open: the race's tile beside its trio's tiles, and the count line could name the race ("8 of 10 classes and the race below 50") as the first-climb one does.
- engineer (review fixes, page): designer 1-9 and architect 10-11 done. Full bar: "so all four reach 51" and legend "51 comes on the first kill" (`OLD + 1`). The source of hours is now `PaceSource.Home` for the trio on now (the service no longer looks for "your" in the route text), with an (i) sentence of its own; an all-shared total says "at the pace of players who share" and its (i) says only that; "your pace" names "your last 5 relevels at each level" (what `BoardPace.YourLast` uses). No race note with one row (engine) or on a first climb (page). The race by name in sentences (`BoardTile.Name`), code in tiles and Who levels. An (i) on the date line and the 51-55 line. All-at-cap: no legend, no "Pathfinder's order". First climb: column "At 50". `BoardPage.Of` is the one page shape: DevSnapshots builds its four boards with `LevelingBoard.Of` from made-up members, so the mixed shot's row 1 reads "BER, HIE, PAL, ROG 1→50" and the Kunark shot has `50+` only on the trio on now. New shots: plan-leveling-narrow, plan-leveling-kunark-totals. Tests: an engine test for a race at 1 beside classes at 1 (rule 30), one for no note on one row, and three page tests (first climb, Kunark, capped) on boards the engine made. Not done: the Idea (the race's tile beside its trio's tiles) is left for a later pass.
