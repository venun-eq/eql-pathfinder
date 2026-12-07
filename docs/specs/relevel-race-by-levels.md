# The race and typical by levels

**Designed 12-01** (the designer). Branch 2 of the four in [relevel-model](relevel-model.md) ("The branches"): typical
and the race by level range, short relevels in. Gate: **Beta** (rule 24: behind the beta until all four branches
ship). Release: **minor**.

**Why:** the user, 12-01: "A partial relevel counts for the levels it covers", picked on the relevel-model options
page as "Level by level: every relevel counts for the levels it covered" (question 3, A). Under the new model a
relevel is one trio's unbroken leveling, and most are short: WAR/CLR/ROG takes the WAR 1→10, then WAR/DRU/BRD takes
all four 10→50 (relevel-model, case 34). Today's race takes only relevels that reached 50 from level 1, so a 1→10 is
never raced and never counts, and a 10→50 has nothing that started where it did.

**Players:** the regular (many relevels, most of them short from now on); new, log just turned on (one or two
relevels: nothing or too little to race); new to the app, old to the game (the log came in mid-way: a relevel first
seen at 30 counts from 30, the same rule). Not sharing and few sharers: typical and best are your own plays only, as
today; Home's usual keeps its shared fill, unchanged.

## Before

History → Relevels' race today: every relevel drawn from level 1 at 0 h, best and typical are whole relevels that
reached 50 ([relevels-how-it-went/main-relevels.png](relevels-how-it-went/main-relevels.png)). Home on routes (beta)
races your usual only: no best ([band-best-this-way/main-home-band.png](band-best-this-way/main-home-band.png)).

![History's race today](relevels-how-it-went/main-relevels.png)

## What the player sees

Sketches in the app's colours, made-up numbers, from [sketches.html](relevel-race-by-levels/sketches.html)
(`?shot=<name>`, headless Edge). Nothing here is drawn by the app yet.

### The rules every picture follows

- **A race starts where the relevel did.** Its chart runs from the relevel's first level to the cap (or to where a
  finished one stopped), and hours count from 0 at that first level. A 10→50 is raced from 10, a WAR 1→10 from 1 to 10.
  The first level is the relevel's, as the model names it (its lowest earning member, relevel-model case 34).
- **Typical at a level** is the middle of the hours your other relevels took for that level at the same difficulty
  (D0 to D2 count as one, as routes do), each re-figured to this relevel's XP to level at that level (each relevel
  carries its own penalty; docs/pace.md: facts stay facts, the view compares). Every relevel counts for the levels it
  covered, short ones and the levels a relevel still going has finished; the relevel being raced never counts toward
  its own typical. A range's typical adds its levels. Typical at a level needs **3 relevels** there (Ask's "under 3
  visits" rule); the typical line and the table's typical stop at the last level that has them.
- **The middle half** (History's grey band) is the 25th to 75th percentile of the same hours, level by level, added up
  the same way.
- **Your best played this way** is one real relevel, never pieced together: the fastest one that played every level
  from this relevel's first to the level it's at now (or to its end, when done) at the same difficulties, timed from
  its own first level here and cut where this one stops, re-figured to this relevel's XP. Its line goes on past "now"
  as far as it went. With none, the best's line, legend and words are left out (band-best-this-way: the sentence ends
  after the usual).
- **Rows of the table** are the split levels (10, 20, 30, 40, 46, 50, as today's splits) inside the relevel's span,
  split again where the difficulty it played changes. A relevel with one row (a 1→10 at D4) has no table.
- Grouped levels race grouped levels and solo race solo, as every pace does (docs/pace.md).

### Home, a relevel still going (beta)

SHD/SHM/BRD · BRD 25→38 so far, at D4. The trio's header is relevel-words' (branch 4) and is not changed here.

![Home, a relevel still going](relevel-race-by-levels/home-going.png)

- Verdict, unchanged: `4 min ahead of your usual` (i).
- Its line: `2.0 h from 25 to 38. Your usual at these levels and difficulties: 2.1 h. Your best played this way:
  1.8 h (MNK/SHM/MAG, its 25→38).` Today's `6.4 h played at the levels that have a usual` becomes `2.0 h from 25 to
  38` when every level has a usual; with a gap it keeps today's words.
- The race's title: `The race from 25 to 50, all at your +30% XP to level` (from 1: `The race to 50`, as today; the
  XP part only when relevels were re-figured, as today).
- Legend: `You · dashed = projected` · `Your usual at the same difficulties` · `Your best played this way:
  MNK/SHM/MAG, from its 25` (grey dotted, as band-best-this-way signed off) · `4 min ahead at 38` (the verdict's
  colour). Footnote: `Your usual: the middle of your visits at those levels and difficulty. Your best: a relevel of
  yours that played 25–38 at the same difficulties, timed from its own 25.`
- The usual is today's (visits by level, players who share fill in): it already counts every level played, so it
  doesn't change. **New on Home:** the best line and its sentence, and the chart starting at the relevel's first level.

### History → Relevels, a relevel that started at 10

WAR/DRU/BRD · 10→50, done. The race follows the relevel on now, else the latest one; picking another from the rows is
relevel-history's (branch 3) rows.

![History's race, from 10](relevel-race-by-levels/history-from-10.png)

- Title `The race · WAR/DRU/BRD · 10→50`, line `Raced from 10, all at its +20% XP to level · 5.9 h · typical 6.6 h ·
  best played this way 5.4 h` (`Raced from 10` only when the first level isn't 1).
- Legend: the trio (gold) · `Your best played this way: MNK/SHM/MAG, from its 10` (blue, as today's best) · `Middle
  half of your relevels at these levels` · `Typical` (dashed) · `0.5 h behind your best at 50` (the race's own word
  and colour, as today's `1.6 h behind your best at 43`).
- The table under the chart, `Levels · Played at · This relevel · Typical · Your best this way · Typical from`, one
  row per range (`10–20 · D4 · 1.1 h · 1.2 h · 1.0 h · 11 relevels`), a total row `10→50 · 5.9 h · 6.6 h · 5.4 h`.
  Times by rule 27 (`54 min`, `1.2 h`). "Typical from" counts the relevels at the range's thinnest level.
- Under it: `Every relevel counts for the levels it covered` (i) · `Typical: the middle of your relevels at each
  level, at the difficulty this one played it. Your best: MNK/SHM/MAG, D4 to 36 then D2, as played 4.9 h at +10% XP
  to level.` (the best's hours as played, as Home's sentence gives them today).

### History → Relevels, a short relevel, and the thin states

WAR/CLR/ROG · WAR 1→10, done, at D4 New Sebilis.

![History's race, a short relevel, and the thin states](relevel-race-by-levels/history-short.png)

- `The race · WAR/CLR/ROG · WAR 1→10`, `All at its +20% XP to level · 41 min · typical 46 min · best played this way
  34 min`; legend `Your best played this way: ENC/DRU/MNK, its DRU 1→10`, `7 min behind your best at 10`; the chart
  runs 1 to 10 in minutes. No table (one range); the line under it: `Every relevel counts for the levels it covered`
  (i) `· Typical 1→10 at D4: from 5 relevels.`
- **Too little:** typical where 3 relevels played a level, then it stops: `Typical to 44: under 3 relevels played
  44–50 at D2.` under the chart; the line, the band and the table's typical cells stop at 44 (`·` past it), the best
  runs on. The sub-line drops `typical` when it doesn't reach the end.
- **Nothing yet** (no other relevel played these levels): only the relevel's line, the sub-line its hours, and `No other
  relevel of yours has played 1–10 yet. Each one counts for the levels it covers.` Home's usual still fills from
  players who share, as today.
- **Kunark, 50→55** (a relevel like any, relevel-model 5): `The race · WAR/DRU/BRD · 50→55`, its XP from the levels
  (`+0% XP to level from 51`, rule 10), and before anyone has played 51–55 the Nothing-yet words. The cap is the
  data's (rule 16).
- **Waiting:** the race fades while an answer is on its way (`staleIf`, as today), never blanks.
- **The window:** the table is six columns of short numbers; narrow, "Typical from" wraps under the row's levels
  first. Charts scale as today.

### The (i): how typical is built

![The (i) beside "Every relevel counts for the levels it covered"](relevel-race-by-levels/typical-built.png)

`A WAR 1→10 counts at 1–10. A 10→50 counts from 10. One still going counts for the levels it has finished. Each
level's typical is the middle of your relevels that played it at the same difficulty, each re-figured to this
relevel's XP to level at that level. A range's typical adds its levels.` / `Your best is one real relevel: the fastest
that played every level from this one's first at the same difficulty (D0 to D2 count as one), timed from its own first
level here. It's never pieced together from several.` Help's "Am I going at a proper speed?" card gets the same two
paragraphs.

### Between relevels, and Campaign's count

- **Home's "To beat"** (between relevels): the best is the fastest relevel that played 1 to the cap the way the route
  ahead plays it, by the rule above. With none (likely, once relevels are short): `Typical 1→50 the way your route
  goes: ≈ 9.8 h, from 12 relevels at the levels each covered.` with "≈" because it adds levels no one relevel played
  together; with under 3 at some level, today's `Nothing to beat … yet` words.
- **Campaign's count of relevels that fit before a cap's day** takes "your typical relevel" as the sum of typical at
  every level 1 to the cap, every difficulty (rule 22: it never assumes a difficulty for runs to come). Its words are
  relevel-words' (branch 4) and don't change here.

### Reused and new

**Reused:** `drawGhost` (best line, middle-half band, typical dash), `.legend`, the race card, `bandVerdict`'s line,
`splitmini` rows for the table, `infoTip`, `timeWords`, `xpWords`, `wayClass`. **New:** the chart's lower bound at the
relevel's first level; the table under History's race; the (i) `raceByLevels`; Home's best line and sentence
(band-best-this-way's design, absorbed here: queue row 19).

**Not in this branch:** History's relevel rows and picking a row to race (relevel-history), the trio header, "Up
next" and Campaign words (relevel-words), stitching a class's way from 1 to the cap (not built, relevel-model 2),
comparing with sharers' same trio (later, risky).

## Done when
- [x] Home's race for a relevel that started at 25 runs from 25, its title says `The race from 25 to 50` - seen in home-race-going.png
- [x] Home's line names your best played this way, with its trio and levels, and the race draws it grey dotted - seen in home-race-going.png
- [x] With no relevel played the same way, Home's sentence ends after the usual and the race has no best - seen in home-race-nobest.png
- [x] History's race for a 10→50 runs from 10 at 0 h, says `Raced from 10`, and its best is cut from a 1→50 at 10 - seen in relevels-race-from-10.png
- [x] History's table has a row per range and difficulty, typical and best beside this relevel, a total, and "Typical from" counts - seen in relevels-race-from-10.png
- [x] A WAR 1→10 is raced 1 to 10 in minutes, against typical from the short relevels that covered 1–10, with no table - seen in relevels-race-short.png
- [x] Typical stops at the last level with 3 relevels and says so; the best runs on - seen in relevels-race-thin.png
- [x] A relevel no other one covered shows only its own line and the Nothing-yet words - seen in relevels-race-none.png
- [x] The (i) beside "Every relevel counts for the levels it covered" has the two paragraphs - seen in relevels-race-info.png
- [x] Between relevels with no relevel from 1 to the cap, "To beat" gives typical 1→50 with ≈ and its count - proven by LevelRaceTests (`Between`) and HomeLevelRacePageTests; the shot still draws the relevel Home (docs/debt.md)
- [x] Off the beta, Home, History and Campaign are as today - LevelRaceWiringTests (null off the beta) and the page tests; the architect checked the gate

**Tier:** standard + designer (engine: hours per level and difficulty for every relevel, typical and best by levels;
pages: home.js, race.js). About 450k with the designer's two passes. Needs relevel-model's relevels on main first;
its shots need a database with short relevels (a fixture: case 34's four).

## The user's answers (12-01, third round)

- **Queue row 19 (band-best-this-way):** yes, merged into this branch: remove row 19 from docs/queue.md with this row at finish.
- **Racing a past relevel by clicking its row:** goes to relevel-history.
- **Trio first or class first:** open (see relevel-history's spec, third round). What the race is held against may change with the pick.

## Engineer's additions (12-01)

**Built on** `TrioRelevels.Of` (relevel-model, engine 29): `LevelRaces.Of` (Analysis/LevelRace.cs) is one pure function over
the relevels, the page data's `reinc.levelRace` (History: the relevel on now, else the latest; Home: the open one) and
`reinc.levelRaceBetween` (beta only: `routeAnswer == null` gives null, so off the beta nothing changes). Proof: `LevelRaceTests`.
- A level step L is "L to L+1". A relevel covers it when its curve spans it; its way there is the fold's step 1 (the way that earned
  most of the step's XP: `RelevelStretches`), D0 to D2 one group. Hours = the curve's, times this relevel's XP at L over its own.
- Levels the raced relevel has not played yet take the way of its last played level (the typical line to the cap is "if you go on this way").
- Cases that apply: nothing yet (no other relevel covered: no typical, no best, the Nothing-yet words); too little (under 3: the line stops
  at the last level with 3 and says so; a thin level inside never joins); play the log never saw (a relevel first seen at 30 counts from 30: its
  curve starts there); the rules change (the cap is the relevel's `Cap`; Kunark 50→55 is a relevel like any: no one has played 51–55, so
  Nothing-yet); a state the app never builds (a short relevel with one row: no table; a relevel with no step: no race, null);
  old versions (nothing stored or sent, no reread); window narrow (the table's last column wraps).
- Review fixes (12-01): Home's race (`reinc.levelRaceHome`) is sent only when the journey Home draws started at the same level as the open relevel
  (`LevelRaces.HomeRace`; a trio 1→25, swapped, back at 25 leaves Home as it was). A relevel still going totals typical to the level it is at
  (`LevelRace.End`, `TypicalHours`); its typical line runs on to the cap. Between relevels `LevelRaces.Between` gives the best too (one real relevel
  that played 1 to the cap the way the route goes), and "To beat" on the beta reads it; with none, the typical sentence. Campaign's cap-day count
  reads `Between(..., _ => null).Hours` on the beta (`CapDeadlines.Of`'s `typicalUnit`).

## Reviews

- architect: (12-01) Two rounds. First: 3 must fix, all fixed (Home drew the Journey's curve and hours against the relevel's span, now `LevelRaces.HomeRace` sent only when both start at the same level; History's total for a relevel still going compared hours so far with typical to the cap, now typical to the level it is at; a short relevel's chart topped at the cap) and 3 should fix, fixed (Home's best from `Between`, the cap-day count reads `Between` on the beta, Home's page tests). Second, on the fixes: no must fix; the beta cap-day wiring got its assertion (the fixture has no cap day, so it asserts null).
- designer: (12-01) Words, states and the (i) matched the spec. 2 must fix, fixed: the race lines went back in time and the table's totals didn't equal their rows (both from the shots' made-up curves, not the engine; tests now hold every curve non-decreasing and every total equal to its rows). 5 should fix, fixed: the empty best column dropped and "Typical from" counted, "ahead of your usual" on Home, Home's time axis fitted, the best names its class, end labels clear of the lines (scratchpad rbl3). The between card's shot still draws the relevel Home; engine tests cover it.
