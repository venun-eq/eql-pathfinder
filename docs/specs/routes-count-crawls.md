# Routes count crawls

**First session done** (12-03): the proof on the user's own play ("The proof": the count fell inside the range in
103 of 110 stretches, ranges 2 runs wide) and the whole design, with the user's answers to its seven questions.
Nothing is built in the app. This page holds the whole context, so a session can start from it alone. The session
cost about 412k in agent sizes against 300k planned (the user raised it to 500k): qa ran twice after a step limit.
**Then:** one draft and one session for each part under "Parts", on the user's word.
**Gate:** the user, 12-03: 12-08 is an everyone date. Parts 1 to 3 go to everyone once they are in and have had a day on
the beta (releases resumed for it); parts 4 to 6 follow 1.0. Before that answer the gate was "beta until every part is in". **Wanted:** the user may want it in before 1.0 goes to everyone on 12-08 (said 12-02 late). The first session says, after its proof, which parts can be ready and tested by then. Its answer: parts 1
to 3 could be on main by about 12-07, behind the beta switch, if nothing slips; on for everyone by 12-08 would need
the gate changed to "parts 1 to 3", releases resumed and a day on the beta. The user chose everyone (12-03).

**Why:** the user, 12-02: "In reality the route suggestions are either: go to these zones and do dungeon crawls
(usually best), or go to this open world zone for X time/levels. [...] we should have a concept of: a matrix of time
to complete and levels earned for each zone's dungeon crawl at each difficulty and level. We could theoretically get
it to the point where we give them exact numbers. So instead of Kedge D0 until level 47, we could probably say with
some measure of confidence 'Run 12 Kedge D0 dungeon crawls'."
And on learning: "It would be good to have 'self-learning'. If it recommends 11-13, it can track how many it actually
took. Maybe even just report back to us/server so we can iterate on the feature to hone the guess, unless we can
dynamically make it stronger on each client although that seems fragile maybe?"

## What went wrong with levels as the unit

A route is built level by level today: for each level the engine takes the place and difficulty with the best minutes
a level, and joins neighbouring levels at one place into a stop. Only a Reincarnation Token run or a pin knows how
long a whole crawl is. On 12-02 that seam showed three times:

- "Ruins of Old Guk D0 · 12 min" was the time to gain one level there. The player, 38 minutes into Guk D1 and not
  done, read it as the crawl's length.
- "Ruins of Old Paineel D4 · 13 min" as a token run (report #53): no finished clear there counted, so the time came
  from crawls at other places.
- An ordinary stop can end in the middle of a crawl. Players finish a crawl: an unfinished one gives no Reward Chest
  (its XP and loot) and no credit for the token.

## Found on the user's real route (12-02), for the rebuild to cover

The user chose to fix these in the rebuild, and against a patch on the level model.

- **A far clear decides a token run.** The run's difficulty and minutes come from the finished clear nearest the
  level, however far away (`ClearNear` in Ask.cs, `ClearFor` and `TokenDifficulties` in RouteModel.cs); neither the
  level nor the trio is compared. On the user's route Nagafen's Lair D4 at 48 is priced from one D4 clear at 32 by
  other classes (34 min). The user finds that time plausible, so a far clear stays in: as a guess, with ≈, that says
  where it comes from.
- **Token places are picked one at a time, cheapest first.** A run that reaches 50 leaves later runs no levels to
  replace, because XP at 50 no longer shortens the route. That put the Hole (+26 min) ahead of Plane of Hate, which
  costs +17 when placed alone. The rebuild weighs the set of runs together, and where each run's XP still counts.
- **The numbers on that route:** Plane of Fear + Nagafen's Lair D4 + the Hole, the set chosen, +21 min; Fear +
  Nagafen + Hate +45; Fear + Hate + the Hole +44.

## What the player sees

The designer, 12-02. Every count and time in the pictures is a real stretch from "The proof" below (its range and
minutes as rule C gave them, before the stretch was played), never one made up. Stretches were played by different
trios; a picture puts several into one route, and says so. No open-world hunt was in the proof, so the one open-world
stop in the pictures has a stand-in time, marked. The user's answers to the questions are on
[the choices page](routes-count-crawls/choices.html); this section is written with the designer's picks, and each
place that a pick changes names its question.

**The rule on every page: a dungeon stop is a count of finished crawls ("runs", the word the game's players use) at
one place and difficulty, ending at a level; an open-world stop is a time, ending at a level.** Time stays the route's
total and every way's measure (time first, design rule 8). The words "run" and "runs" mean a finished crawl
everywhere. A crawl left early or lost to a wipe is not a run (Q3).

### A stop, in one line

`Kedge Keep D0 · 2 runs · to 43 · ≈ 24 min` (the stretch by hand: 41.72 → 43, 2 to 2 runs, 23–29 min; it took 2
runs, 28 min).

- **The count** is the engine's range: "2 runs" when low and high are the same (39% of stretches), "4 to 5 runs"
  otherwise (Q1). No "≈" on a count from your own runs there at that difficulty (94% inside). "≈" on every count from
  a thinner source (below), so the number itself shows how sure it is.
- **"to 43"** is where the stop ends: you play runs there until the run that reaches 43 is finished (Q2). The count
  is how many that usually takes; the level is the instruction. A stop never ends inside a crawl.
- **The time** is always "≈", one guess (the middle of the range × your typical run there), written by `timeWords`.
  The proof: within 25% in 69 of 110 stretches. Its range (23–29 min) is in the (i), not on the line.
- **Where it comes from** is the stop's second line, a label and its counts (rules 28 and 39), saying what the count is made from: "counted from your 4 runs here at levels 40–44". A thinner source says it is a guess: "a guess from …".

### The four sources, and none

Each stop takes the first source that gives a count, and says which. Pictured in
[sources.png](routes-count-crawls/sources.png).

| Source (rule C, within 5 levels) | The stop's line | The second line |
|---|---|---|
| 1. Your runs there at that difficulty | `Befallen D4 · 4 to 5 runs · to 20 · ≈ 1.1 h` | `counted from your 9 runs here at levels 9–15` |
| 2. Your runs there at the nearest other difficulty | `Befallen D4 · ≈ 4 runs · to 20 · ≈ 1.1 h` | `a guess from your D1 runs here · the time may be off` |
| 2b. One run of yours there (any difficulty) | `Befallen D4 · ≈ 4 runs · to 20 · ≈ 1.1 h` | `a guess from your one run here at level 12` |
| 3. Players who share (part 6) | `Befallen D4 · ≈ 3 to 5 runs · to 20 · ≈ 1.1 h` | `counted from players who share: 11 runs at levels 8–16` |
| 4. Only the per-level numbers (today's) | `Befallen D4 · to 20 · ≈ 1.1 h` | `no runs counted here yet · players who share, 7 min a level` |
| None at all | no stop | see "No numbers at all" |

Row 1 is the real Befallen D4 stretch (10.27 → 20, 9 earlier runs at levels 9 to 15, range 4 to 5, 47–103 min; it took 3 runs, 58 min).
Rows 2 to 4 show how the same stop would read from each thinner source; their counts are the design's, not measured.
The user, 12-03, on the first wording, "your 9 runs here near 10": "this reads a little confusing. I assume that means
that's where the estimates are coming from?" So the line now says it (rule 39). The pictures still show the first wording.

- Source 2's time "may be off": its minutes were within 25% in 9 of 28 stretches (a difficulty changes a run's length
  more than its XP). Its count held 24 of 28.
- Source 4 shows no count, because nothing knows a run's length or XP there: a count made from minutes a level would
  be a guess shown as a fact (rule 2). It is today's stop, with "no runs counted here yet".
- A token run is a stop of one run, the same line: `Ruins of Old Guk D1 ◆ · 1 run · to 46 · ≈ 38 min`. Its far
  clear (Found on the user's route) reads `≈ 34 min · from one D4 run at 32 by other classes` (rule 38's words).

### No numbers at all

- **A first evening** (log turned on today, no runs, community numbers downloaded): every stop is source 3 or 4.
  Nothing of the player's backs any stop, so each carries rule 37's next-best line as today. With no community file
  either (offline on the first run): Ask's route reads "No route yet: finish one crawl and the route counts from it",
  in `.empty`; Home's Where to level reads the same in its sub line; the overlay shows no Next.
- **Kunark's first night, 51 to 55** (Q7): your runs at 46–50 don't count toward 51–55, because their bars, the
  penalty (0% at a new cap's levels, rule 10) and maybe the mobs are new. The route ends where counts end:
  `… · to 50` and under the total "no runs counted for 51–55 yet" (the words that today say "no hours yet", kept in
  the same place, `whereCard`'s `o.cap` line and Ask's `.ak` line). Your first finished run at 51+ starts that
  place's count; players who share fill in as part 6's file arrives. Kunark's card on Home keeps "No numbers at
  51–55 yet." until then (kunark-rehearsal's words).

### The open-world stop (new)

`Lake Rathetear · open world · ≈ 25 min · to 26` (a stand-in time: the proof had no open-world hunts), second line
`counted from your 3 hunts here at levels 22–27`. It appears only where hunting beats every crawl on the way's measure. Its unit is time
because the open world has no end to count. A hunt's time is "≈" too. On the strip it is a solid leg with no run
marks; on the overlay its line reads "Hunt to 26 · ≈ 25 min". Its sources are 1 (your hunts there within 5 levels),
3 and 4; there is no "other difficulty".

### Ask → Your route ([ask-route.png](routes-count-crawls/ask-route.png))

- **Header:** unchanged, "≈ 3.4 h 10–32 on Fastest", and its moves line.
- **Each stop row** (`.askleg`): the name and marks as today; under it, in `.ak`, "Levels 10–20 · counted from your 9 runs here at
  levels 9–15" (rule 37's reason, now in runs). The first number column, today "1.5 h / time", becomes the count: "4 to 5"
  over "runs", and the time moves to the second column, "≈ 1.1 h" over "time". Levels/h and Major-eq/h stay (rule 26):
  they are how places compare. An open-world row shows "—" over "runs".
- **The strip:** each dungeon leg gets faint ticks, one per run of the range's low count, so 4 to 5 runs reads as
  four segments with a dashed fifth. Today's token-run segments (`runSegment`) are this, already.
- **Token chips:** `Guk · 1 run · ≈ 38 min · +23 min to the route` (takes over token-chip-says-clear-time).
- **The (i) on a count:** "From your 9 finished runs at Befallen D4, started within 5 levels of 10: the least XP one gave and the
  most, at your bar today. 4 runs if each gives the most, 5 if each gives the least. ≈ 47–103 min. Here so far: 3 of
  4 stops took a count inside the range." (the last sentence from part 4).

### Ask → How you level (the way cards, See the world included)

Unchanged words and numbers: "Fastest / D1 to 25 / 8 min · 0 Major-eq" (Q4, pick A). Each way is still chosen by
time and Major-eq; a way's runs are on its stops. See the world's stops read in runs like any other.

### Home → Where to level ([home-where.png](routes-count-crawls/home-where.png))

- Title: `Kedge Keep D0 to 43 · 2 runs · ≈ 24 min`; sub line "1 done here · 1 more to 43 · then Plane of Fear D0
  to 49". The "more" count is the engine's count from your XP still to go, not the range less what's done.
- Mid-crawl, on How it's going: "Run 2 of 2 at Kedge Keep D0" (the overlay says "run 2 of 2" too). Past the range's high, plain: "Run 3 · planned 2 · still to 43"
  (no colour: rule 21; the player's play is never wrong, rule 22).
- The hours to the cap, the strip and How it's going: unchanged. "About 18 min a level" goes: a run is the unit now,
  and "≈ 24 min" already says the time.
- **Your time at each place** (side card): a row ahead reads `Kedge Keep D0 41–43 · 2 runs · ≈ 0.4`; a played row
  adds the count it took (Q5, pick A): `Kedge Keep D0 41–43 · 2 runs (planned 2) · 0.5 · 0.4 · +4 min`.
- **Up next:** "Next: Kedge Keep D0 to 43 (2 runs), then Plane of Fear D0 to 49 (≈ 2 runs)".

### The overlay ([overlay.png](routes-count-crawls/overlay.png))

- Between crawls, NEXT: `Kedge Keep D0 · 1 more run to 43` / `then Plane of Fear D0 · 2 runs to 49`.
- During a crawl, the bottom line: `42 [bar] run 2 of 2 · ≈ 2.9 h to 50 on route` (today "next 7 min · ≈3.7 h to
  50"). "next 7 min" (one level's time) goes: it was the number misread as a crawl's length.

### Plan → Leveling

The board keeps hours: a trio's row is "≈ 3.9 h to 50" from the same route answer, and "to 52" where counts stop
short (board-hours-to-the-cap's fix, untouched by this). Runs are per stop, so no run total appears there.

### After a stop is played: learning, step 1 (on this PC, part 4, after 1.0)

- Home's played row (above) and History → the relevel's stretch: "Kedge Keep D0 41–43 · 2 runs (planned 2) · 28
  min". Planned is the range the route showed when the stop began; took counts finished runs only (Q3), with "and 1
  left early" when there was one.
- A count outside the range reads the same, in grey: "3 runs (planned 4 to 5)". Nothing is red: the guess missed, not
  the player.
- The next count there moves by itself, because the matrix is the player's own latest runs. The (i)'s "Here so far:
  3 of 4 stops inside the range" is the only place the record shows.

### Learning, step 2 (players who share, after part 4)

Q6, pick C: nothing new is sent. Shared crawls already carry place, difficulty, levels, minutes and finished or not, so
the server's job replays each sharer's stretches the way the proof did, and the lead tunes the model in a release.
Players see a What's new line when a release changes the counts ("the run counts at Kedge Keep are narrower, from
runs players shared"), and nothing else. With Q6 A or B instead, Settings → Sharing's "See what's sent" gets a row
("Kedge Keep D0 · 41–43 · planned 2 · took 2"), and the privacy page a sentence.

### Motes, Balanced and Speed, in runs (Q4)

The ways choose as today: Fastest the least time (which can be more runs, of a shorter crawl), Most motes the most
Major-eq, Balanced the trade. Stops read in runs on every way; totals stay hours and Major-eq. Fastest at Kedge Keep D0
and Most motes at Kedge Keep D4 at the same levels differ by count and time on the stop line, and the way card says the
price in hours, as today.

### Every state

- **Nothing yet / too little:** above (no numbers at all; thin sources say "≈" and which).
- **Plenty:** a long route has 4 to 8 stops; each line fits at 1,150 px with the longest place name ("The Liberated
  Citadel of Runnyeye D0 · 4 to 5 runs · to 32 · ≈ 1.1 h"): the name is cut (`.ellip`), never the count (rule 26).
- **Waiting:** a stop's count fades with its card while a new answer comes, as now.
- **Wrong (offline):** sources 3 and 4 drop out; stops fall to "no runs counted here yet" or no stop, never "0 runs".
- **The window:** at 150% and 1,150 px, Ask's row keeps runs and time on one line each; the overlay line wraps after
  "·".

### Readers (one engine answer per number; the pages format it)

| Number | Owner (new in part 1 or 2) | Shown by |
|---|---|---|
| A stop's count (low, high, source) | `CrawlMatrix.Count` → `RouteShape.Shape`'s stop `Runs` | Ask legs (askroute.js), Home `whereCard`, Your time at each place, Up next, overlay Next, token chips |
| Runs still to go at the stop on now | `NowAnswers` first stop `RunsLeft` (from the XP still to go) | Home Where to level, overlay Next |
| A stop's time | the stop's `Hours` (count middle × your typical run) | Ask legs, Home, side card, overlay |
| Runs done here, and planned (part 4) | `StopRecord` (stored) | Home played rows, History, the (i) |
| Where the count comes from | the stop's `Source` words | Ask's `.ak`, Home's sub line, the (i) |
| The route's total and reach | `RouteAnswer.Hours`, `ReachesTo` (as today) | every total, way cards, Plan board |

No page adds runs, subtracts "done" from a range, or turns minutes into runs.

### Reused and new

Reused: `.askleg`, `.ak`, `.num`, `.dim`, `.muted`, `.tag.try`, `.empty`, `whereCard` and its `o.cap` line,
`runSegment` (the strip's run marks), `infoTip`, `timeWords`. New in app.css: the strip's run ticks
(`.leg .runtick`), nothing else.

### What the app sends and downloads

- **Sends:** nothing changes in parts 1 to 4 or 6. Part 5 decides it, and the choices page decides part 5: with
  Q6's pick C, part 5 sends nothing new and becomes a server job (the replay); with A or B, it adds one record per
  played stop (place, difficulty, level band, the range shown, the count taken), a risky change with a privacy line.
- **Downloads:** part 6 changes the community file: per place, difficulty and start level, a finished run's minutes
  and raw XP (least, middle, most) and how many runs and players, under today's rule (2 players, 5 crawls, no
  player over 20%). Still totals per place, never a player.
- **The privacy page then:** with Q6 C, no change for sending; its community paragraph ("totals per place, level and
  difficulty") stays true with part 6. **The tour:** no change. So privacy-says-numbers-download can go ahead on
  today's facts once the user picks Q6: nothing this feature does would undo its words.

### What each part changes for players

1. **The matrix:** nothing on screen. The engine's ranges match `tools/crawl-ranges.mjs` on the same copy.
2. **The route from runs:** on the beta, stops end on finished crawls, token places are picked together, and an
   open-world stop can appear. Numbers still read in today's words until 3, so 2 and 3 go to the beta together.
3. **The pages' words:** every stop reads in runs (Ask, Home, the side card, Up next, the overlay, token chips),
   with its source, the live count and the (i).
4. **Planned beside played:** "2 runs (planned 2)" on Home's played rows and History, and the (i)'s record.
5. **The counts for the server:** with Q6 C, nothing on screen; a What's new line when the model is retuned.
6. **Whole runs from players who share:** stops at places you never ran show "≈ 3 to 5 runs · players who share: 11
   runs at 8–16" instead of time only.

## The matrix

For each place, difficulty and starting level:

- **How long one finished crawl takes:** active minutes, from finished crawls only.
- **What it earns:** raw XP, the Reward Chest's included, turned into levels at the player's own bar today. The bar
  grows with each relevel, so "levels per crawl" is worked out again for every player and relevel.
- **Where it comes from, in this order, and the stop says which:** the player's finished crawls there at that
  difficulty; theirs at the nearest other difficulty; players who share; the per-level numbers as a last step.
- **How sure it is:** a range that is narrow with many crawls and wide with one.

A route is then a list of runs: so many at this place, then so many at the next, with the level each one reaches.
Open-world zones keep time as their unit.

## Learning from play

1. **On this PC (first).** Every count the route gave is kept beside what happened: runs, minutes and the level
   reached. The player sees it ("planned 6 to 8, took 7"). The matrix is the player's own latest crawls, so it follows
   them by itself. A miss widens that place's range; no hidden factor is tuned, which is the fragile kind.
2. **To the server (later, for players who share).** Place, difficulty, level band, the range given and the count it
   took. No names, no chat, no clock times. It shows where the guess is off for everyone, so the model is fixed in a
   release and every player gets it. This changes what's sent: a risky change, with the privacy page and the tour
   saying it, and the server deployed by hand on the user's word.

## The proof

The question: from the crawls played before a stretch at one place and difficulty, would a range of runs have held
the count it took, and is it narrow enough to be useful? On the user's stored visits and log, read only, with their go
by name (12-02). No names or clock times here.

### Method

`node tools/crawl-ranges.mjs <copy of pathfinder.db>` (its header lists the options; 12-02 run on the user's copy).
- **Crawls:** the stored visits, solo (party share at most half) and below 50: 364 finished, 126 unfinished; 363
  grouped visits left out. Each crawl's raw XP is its kill % at each level × that level's bar (the fitted table of
  at-cap-levels) × the XP penalty, plus the Reward Chest: its measured share (300 of 363 finished), else 20% of the
  kills'. Raw XP is the same whatever the penalty; the penalty is a bigger bar (docs/pace.md).
- **A stretch:** one trio's crawls in a row at one place and difficulty; any other visit with play ends it. 165
  reached a new level. It "took" the finished crawls up to the one that reached the last level it reached. Unfinished
  crawls are listed beside, not counted: only 3 stretches had one (2 as their last run).
- **Where it started:** the trio's last ding to that level, then every kill and chest since. Checked without the bar
  table: in 157 of 165 the runs' own % lines reach the level at the very run that reached it.
- **A range:** from the player's finished crawls (any trio) before the stretch's first, same place and difficulty,
  starting within N levels. A rule gives a low and a high raw XP a run; the high one reaches the level in the fewest
  runs. Minutes: that many runs
  × the rule's low and high crawl minutes; one guess: the range's middle × the median crawl.
- **Most stretches are short:** 86 took 1 run, 27 took 2, 27 took 3, 15 took 4, 10 took 5 or more.

### Results by place and difficulty

| Rule (min-max = earlier crawls' least and most XP) | Ranged | Inside, first run → fixed | Width 1 / 2 / 3 / 4+ | Minutes within 25% |
|---|---|---|---|---|
| A. min-max, crawls started within 2 levels of the stretch | 92 | 59 (64%) → 78 (85%) | 44 / 30 / 13 / 5 | 49 of 92 |
| B. min-max, each run reads its own level ±2 (the matrix) | 85 | 65 (76%) → 78 (92%) | 39 / 27 / 12 / 7 | 46 of 85 |
| C. min-max, within 5 levels | 110 | 85 (77%) → 103 (94%) | 43 / 39 / 15 / 13 | 69 of 110 |
| middle half; median ± sd (3+ crawls, ±2) | 76 | → 60 (79%); 64 (84%) | median 1; 2 | 42 of 76 |

Every miss, every rule, took fewer runs than the range said; none took more. Under C, stretches of 3 runs or more:
40 of 42 inside, median width 3; of 5 or more: 9 of 9. By place under C (stretches · ranged · inside · median width):
Kedge Keep D0 16 · 14 · 14 · 3; Kedge D4 14 · 12 · 11 · 3; Befallen D4 13 · 11 · 10 · 2; Unrest D4 11 · 10 · 10 · 2;
Plane of Fear D0 10 · 8 · 7 · 1; Kedge D2 10 · 9 · 9 · 2; Mistmoore D4 9 · 8 · 8 · 3; Befallen D1 8 · 5 · 5 · 1; New
Sebilis D4 8 · 7 · 7 · 2; Fear D1 6 · 5 · 4 · 1; Hate D0 6 · 4 · 3 · 1; Kedge D1 5 · 4 · 3 · 1.5; Mistmoore D0 5 · 4 ·
4 · 2. The other 20 places and difficulties have 1 to 4 stretches each; 9 ranged, 8 inside.
**Minutes:** the range's minutes multiply two ranges (runs and a crawl's length), so they run about 2 to 1, high to
low; the one guess was within 25% of the stretch's minutes in 69 of 110 (C), within 50% in 98, off by a median 19%.

### One stretch by hand

Kedge Keep D0, a trio at rank 2 (bars ×1.2), from 41.72 to 43 (stretch 71 in `--detail`). The log, read apart
from the app (completed lines, dings, XP lines between its first start and last end): 2 crawls completed, dings 42
and 43, kill XP 28.14% at 41, 84.69% at 42, 43.35% at 43, two reward lines: the same as the stored visits.
- To go: 0.28 × bar(41) 338.99 × 1.2 = 113.9, plus bar(42) 379.67 × 1.2 = 455.6: 569.5 raw.
- Earlier finished crawls there within 2 levels: 413.0, 462.5, 419.0 (kills + a 20% chest) and 451.7 (kills 369.4 +
  measured chest 82.4); 12, 15, 12 and 12 minutes.
- One run at the most, 462.5, is short of 569.5; two at the least, 826.0, pass it. Every rule: 2 to 2 runs,
  23 to 29 minutes. It took 2 finished crawls, 28 minutes. The script gives the same.

### The misses

The first run's one-sided miss was the script's: it took the XP penalty off twice (raw ÷ m, then ÷ m again), so
every earlier crawl looked 10 to 30% smaller at ranks 1 to 3. Fixed (`--before` keeps the slip, to compare); A went
from 64% to 85%. The three candidates, each against what tells it apart:
1. **The chest missing:** it was not missing (measured in 300 of 363, 20% of the kills' median where measured, from
   18% to 22%). Leaving it out drops C from 94% to 70%; always 20% instead of the measured share changes nothing.
2. **An unfinished last crawl:** only 2 stretches end on one; counting unfinished crawls moves no hit rate by more
   than 2.
3. **The stretch's ends:** the first run already used the real place in the level. Counting from the bottom of the
   level drops C to 77%, and the start check holds in 157 of 165.

What is left (C: 7 of 110, all one fewer, all short, median 2.3 levels) is crawls that beat every earlier one there:
the stretch's own crawls earned a median 1.08× the earlier best. Under A the misses were the long stretches (5.1
levels to go against 2.5 for the hits) climbing past the levels its crawls came from; B and C each remove that. No
plain correction is left to make; a range from 2 crawls is simply thin.

### Stretches with no range

Under C, 55 of 165 have none: 41 with no earlier finished crawl there within 5 levels, 14 with one.
- The player's own crawls at the nearest other difficulty (within 5): 28 get a range, 24 inside (86%), median width
  1; their minutes are off (9 of 28 within 25%), since a difficulty changes a crawl's length more than its XP.
- One earlier crawl, its count alone: 14, 11 inside (79%).
- Both in that order: 32 of 55 get a count, 27 inside; 23 stay with nothing of the player's (first visits to a
  place): the per-level numbers or a far clear, with "≈" and where it comes from.

### Verdict

**Right, and narrow enough: worth building.** With the slip fixed, the plainest rule (C: the least and most XP of the
player's finished crawls there within 5 levels) held 94% of 110 stretches, 1 run wide in 39% and 2 in 35%, and 9 of 9
stretches of 5 runs or more. A range from the earlier crawls' raw XP, chest in, at the player's bar today, is enough.
- **Build:** rule C for part 1, with B (each run read at its own level) as the check when a stop spans many levels;
  the nearest other difficulty, then one crawl, for a thin stop, saying so; the minutes as "≈" (within 25% in 63%).
- **Watch:** every miss was one run fewer than the range, never more. On this history no plain cause is left; part 4
  (planned beside played) is what tells whether it lasts. Most stretches were 1 to 3 runs, where any range is near.
- **The script stays** as part 1's check (`tools/crawl-ranges.mjs`, paths as arguments, prints no names or clock
  times): the engine's ranges should match it on the same copy. It needs the architect's review at finish.
  `routes-count-crawls/proof-first-run.txt` is the run with the slip; `proof-run.txt` is the fixed one.

### Grouped crawls, and one trio's own crawls

Two runs of the same rule (min-max within 5 levels), with the options `--grouped` and `--trio`:

- **Grouped crawls** (over half the kills in a party with other players): below 50 the log has 7 finished and 52
  unfinished, in 2 stretches, neither with an earlier grouped crawl to range from. So this log can't say whether a
  count holds for a player who groups. Kept with the solo crawls they change nothing: 103 of 110 inside either way,
  minutes within 25% in 66 of 110 against 69. **Open for part 1:** keep a grouped crawl out of a solo range (a grouped
  crawl's XP and minutes are a different game), and let players who share (parts 5 and 6) answer it.
- **One trio's own crawls only:** 12 of 165 stretches have an earlier crawl by the same trio there within 5 levels
  (trios last one relevel), and 8 of 12 fall inside, minutes within 25% in 7 of 12. Every trio's crawls together,
  within 5 levels, are what makes a range at all. The far clear's fault (a D4 clear at 32 by other classes pricing
  Nagafen's Lair at 48) is the level distance, which the window of 5 removes, and the stop's source line names it.
  **Open for part 1:** whether crawls by trios with the same roles (tank, healer) come closer on minutes than every
  trio's; this log is too thin to say.

## What exists today (from two traces on 12-02; check before relying on it)

- Each visit is stored with its active minutes, whether it was finished, and the share of each level it earned.
- The route's cells hold a whole run's length next to the minutes a level; only token and pin runs read it.
- Finished crawls from before the nerf are left out of the speed numbers and count as clears at their raw minutes
  (the user, 12-02).
Checked by qa on 12-02, in the engine:
- **The chest is in the minutes a level.** `Ask.Levels` divides a visit's minutes by `LevelingSegment.Levels`, which is
  `VisitStats.LevelsGained` = kill levels + the chest's (`RewardLevels`). The whole-crawl figure (`RunStats`, its
  `Levels`) is the same visit's levels × the penalty: levels in the player's own bars, not raw XP, so it doesn't carry
  across a level whose bar jumps (35, 40, 45 are about twice the one before). The proof used raw XP for that reason.
- **Open-world zones never enter a route.** `RouteModel.Cells` keeps only places named "… D<n>"; open-world hunts
  have places of their own ("Zone · open world") in Ask's place tables and bands, but no route stop. "Zone · about
  45 min · reaches 39" is a new kind of stop.
- **Sharing: what's sent already has whole crawls; what's downloaded doesn't.** Each `SharedCrawl` carries zone,
  difficulty, rank, levels, active seconds, finished or not, and its kill and reward rows. The community file
  (`CommunityPlace`) has per-level figures only: minutes a level, loot an hour, crawl and player counts. `RunStats` is
  the player's own and never in a shared file (`[JsonIgnore]`). So the "players who share" source needs part 6, a
  change to the community job and the file it builds, not to what's sent; what's sent changes only with part 5.

## Rules already decided that apply

- A token run is one finished crawl, whole; offered only at a difficulty the player has finished there, or the
  easiest; a time taken from other places says so (12-02).
- A range, never a verdict. Fewest runs and least time first; the How you level choice decides between equals.
- The XP penalty is a bigger bar. XP at the cap is banked in the cap's bar.
- The engine gives one answer for each number shown; the pages format it.
- Names, chat and clock times stay on this PC.

## Questions the designer brings to the user, with pictures

1. A range ("6 to 8 runs") or one number with "about"?
2. Does the stop still name the level it reaches, the runs alone, or both?
3. What a run is when the player leaves early, or the group wipes: does it count toward "it took 7"?
4. How Motes, Balanced and Speed read in runs (motes a run beside levels a run).
5. Where "planned 6 to 8, took 7" lives: on the stop, on How it's going, or in History.
6. Sending the counts: on with sharing, or its own choice?
7. (the designer's) Kunark's first nights at 51 to 55: a count only from runs at 51 and up, or a guess from your
   runs at 46 to 50?

All seven, with pictures and the designer's picks, are on [the choices page](routes-count-crawls/choices.html).

**Decided** (the user, 12-03, on the choices page: "I agree with all of your choices"): 1 a range everywhere; 2 both,
the count and the level it reaches; 3 only finished crawls count as runs, the others named beside; 4 stops in runs,
the totals in hours and Major-eq; 5 on Home's played row, then History; 6 send nothing new, the server replays the
crawls sharers already send; 7 only runs at 51 and up count at 51 to 55. Their one note, on the source line's words,
is rule 39 in docs/design.md and the lines above.

## Queued rows this changes

- **token-chip-says-clear-time:** taken over by part 3 (a token run is a stop of one run: "Guk · 1 run · ≈ 38 min ·
  +23 min to the route"). Build it alone only if 1.0 goes to everyone with today's route model.
- **other-ways-per-stop:** changed: each other way reads in runs ("Befallen D4 · 4 to 5 runs") and keeps its price in
  time; start it after part 2, or its prices come from the level model and are rebuilt.
- **players-like-you:** changed: its reason becomes source 3's line, "players like you: 11 runs at 8–16, rank 0–2";
  it needs part 6 as well as shared-runs-detail.
- **shared-runs-detail:** changed: merge it with part 6 into one change to the community job and file (one `job:
  true`, one deploy of the job), since both add per-place, per-start-level fields.
- **board-hours-to-the-cap:** untouched: the board keeps hours; its "to 52" fix still stands and is small.
- **share-my-route:** changed: the copied text reads each stop's runs, "Castle of Mistmoore D4 3 to 4 runs to 32,
  …", taken from part 3's words; start it after part 3.

## Done when (the design's pictures)

The pictures are drawn and the user agreed with them on the choices page (12-03); the app's own lines are part 3's.

- [x] A dungeon stop reads "Place Dn · count · to level · ≈ time" with its source line - seen in ask-route.png
- [x] Each source and "no runs counted here yet" read as the table says - seen in sources.png
- [x] An open-world stop reads in time, with no run marks - seen in ask-route.png
- [x] Home says runs done and still to go, and a played row says "(planned …)" - seen in home-where.png
- [x] The overlay's Next and bottom line read in runs, with no "next 7 min" - seen in overlay.png
- [x] Kunark's 51–55 read "no runs counted for 51–55 yet" - seen in sources.png

## Parts (each its own draft and session)

Sizes are the first guess, then two to three times it (route work, the user 12-02). Parts 1 to 3 are the shortest
path to routes that count crawls for players: about 2.2M to 3.3M, one after another.

| Part | Tier | Size | When |
|---|---|---|---|
| 1. The matrix in the engine, with its sources and ranges; checked against `tools/crawl-ranges.mjs` | standard | 300k → 0.6–0.9M | first |
| 2. The route built from runs for dungeons (stops end on finished crawls, token places picked as a set, a far clear as a guess that says so), time for open-world zones | standard | 300k → 0.6–0.9M | after 1 |
| 3. The pages' words (Ask, Home, the side card, Up next, the overlay, token chips, Plan) | standard, with the designer | 500k → 1.0–1.5M | after 2; 2 and 3 reach the beta together · no in-app switch: routes are on for every copy since release-1-0, so parts 2 and 3 show for everyone (the user's Gate, 12-03) |
| 6. Whole runs in the community file, merged with shared-runs-detail (the check found the downloaded file has per-level figures only) | risky | 600k → 1.2–1.8M | its job side can run beside 1 and 2 |
| 4. Planned beside played, kept on this PC (what's stored) | risky, with the designer | 600k → 1.2–1.8M | after 1.0 |
| 5. With answer 6, nothing new is sent: a server job replays the crawls sharers send against the model (the server) | risky | 400k → 0.8–1.2M | after 1.0 |

## Reviews

- qa: the proof, run twice (the first stopped at its step limit with a bug that took the XP penalty off twice; the
  second found and fixed it, worked one stretch by hand and answered the "To check" list).
- designer: the design and the choices page; stopped at its step limit after the pictures were drawn, and the lead
  turned them into the page. No app change to review.
- architect: (12-03) tools/crawl-ranges.mjs reviewed. Opens the copy read only, prints and writes no names or clock
  times, paths as arguments, reruns; raw XP in level-1 bars of the engine's fitted table (XpBars matches), the penalty
  a bigger bar taken off once (--before alone divides twice), at most 4x; chest measured else 20% of completed kills;
  a range reads only finished crawls started before the stretch; --grouped and --trio do what the header says. Rerun
  with --window 5 matches proof-run.txt line for line (103 of 110; the headline said 104, fixed). Two things for part
  1's match: the script's rank counts only the log's reincarnate-class lines, where the engine's `Roster.TrioRankAt`
  also counts a rank typed in Settings; and the start position counts estimated or sizing chests the XP leaves out.
- lead, on those two: both are open for part 1's draft, which compares the engine with this script on the same copy.
  The rank: compare only crawls where the log's rank and the engine's agree, or give the script the engine's rank. The
  start: tried counting only measured chest shares there, and the proof fell from 103 to 102 of 110 with one more miss
  by fewer, because the start then sits below where play put it. An estimated chest is real XP whose size is guessed
  (the run's XP likewise falls back to 20% rather than dropping it), so the start keeps it; part 1 decides with the
  engine's own start.
  After the review, Biome's format and three lint fixes (Number.isFinite, no assignment in an expression, no value
  returned from forEach) went in for finish; the output with --window 5 --detail is identical before and after.
