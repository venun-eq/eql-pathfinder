# How am I doing? Comparing a relevel

**Designed 12-05** (the designer, options for the user); **the user chose option C** the same day, amended below, and
the cases were checked 12-05. No code yet. Tier: **standard + designer** for each branch below. Gate: Home's line is a fix for everyone; History's comparisons and the reasons are new and go behind the beta
until both ship (rule 24).

**Why:** a player asked on Discord why the blue line on Home's "The race to 50" covers only part of the run. Their
gold "You" line reached 41 at 4.7 h; the blue "Your usual at the same difficulties" stopped at 20 at 2.2 h; the legend
said "1.8 h ahead of your usual at 41". The blue line (`BandCompare.UsualCurve`) is the hours your best place takes
per level at the exact difficulty played, and it stops at the first level with no numbers at that difficulty. Nothing
on the chart says so, and "usual" itself takes a paragraph to explain. The user wants the clearest answer to four
questions:

1. How am I doing compared with all my other relevels?
2. ... with my other relevels at a comparable difficulty?
3. ... with the community (players who share)?
4. Why am I faster or slower?

**Players:** the regular (many relevels: every comparison has data); new, log just turned on (no relevel of their
own: only players who share, or nothing); new to the app, old to the game (relevels start mid-way in the log);
not sharing (reads the community, adds nothing); sharing among few sharers (their own play is a big part of the
community line: leave them out of it, as Ask does); casual (wants one verdict, not three).

**Drafts:** the reasons are their own problem: [relevel-compare-why](relevel-compare-why.md). The data analyst's
[relevel-compare-data](relevel-compare-data.md) answered the numbers this page waited for.

## Before

![Home's race today](relevel-compare/before-home.png)

The app's own render of a made-up relevel, 25 to 38 so far. Today:
- the blue line covers only the levels already played (it walks the crawls), so it never runs ahead to the cap, and
  it ends at the first level with no usual at the exact difficulty, with no word on the chart;
- the verdict skips those gaps ("none yet at 20–29" is only in the line under the race), so the legend's "ahead at
  41" covers more levels than the line;
- "your usual" is your best place at each level, your visits and players who share blended, re-figured to your XP: a
  route nobody played, not a relevel;
- your other relevels (the pre-1.0 chart: best, middle half, typical) are on History → Relevels only, and players who
  share can't be seen apart from "usual".

## The choices

On one page, side by side, with sketches in the app's colours: [relevel-compare/options.html](relevel-compare/options.html)
(published as an artifact, link in the lead's report).

### Option A: fix the line

Home keeps one line. Where the exact difficulty has no numbers, it uses the nearest difficulty in the same group
(D0–D2 fast, D3–D4 farmed: D2 → D1 → D0, D4 ↔ D3), drawn dashed with a label on the chart (`D3: no D4 numbers at
20–29`), and it stops only where the whole group is empty, with an end label (`No usual past 20: nobody has played
20–41 at D3–D4`). The verdict covers the same levels as the line. Legend: `Your usual at D4` · `at D3 where D4 has
none`. Answers question 2 only. Small.

### Option B: choose what you race

Chips above Home's chart: `All my relevels` · `My relevels at D3–D4` · `Players who share`. The line, its middle half
and the verdict follow the chip. Answers 1 to 3, one at a time. The verdict changes with a click (ahead on one chip,
behind on another), so Home no longer has one verdict; rule 33 would need rewriting. Not recommended.

### Option C: Home judges, History explains (recommended)

**Home** keeps one line and one verdict, and the line becomes simple: **your usual is your relevels like this one**:
the middle of your relevels that played each level at the difficulty you played it (the race-by-levels typical, built
already), with the fallback of option A where the exact difficulty has under 3, and players who share filling in where
you have under 3 in the whole group, said so. It's still called "your usual" (rule 33: ahead or behind is always
against your usual), and the (i) explains it in one sentence. Under the legend, one line with the biggest reason and a
link: `Most of it at 10–20: 48 min against your usual 2.0 h, from more XP a kill at Sebilis D4. Behind at 30–38: kills
15% slower than your usual there. Why, level by level →` ([the reasons](relevel-compare-why.md)).

**History → Relevels**, on the same relevel (the link opens it): the race gets legend chips that switch each line on
and off: `Your relevels at D4 (your usual)` (blue), `All your relevels` (grey dotted, any difficulty), `Players who
share at D3–D4` (a new colour, not a verdict's: rule 21), `Your best this way` (as today). Chips on show a gold border
(chosen, rule 29). The table under it gains columns `All yours` and `Who share` and `What made the difference`. Only
your usual gets ahead or behind words and green or red; the other columns are plain hours (rules 21, 33).

**Ask:** a row's `Ask where to level at 30–38 →` opens Ask for those levels, where players who share's places are
already shown. **Overlay:** unchanged (each crawl against your usual there).

| Question | Home | History → Relevels | Ask | Overlay |
|---|---|---|---|---|
| How am I doing? | Verdict and line | The same verdict on the row | · | Each crawl (as today) |
| All my relevels | · | Line and column | · | · |
| Comparable difficulty | Your usual: line and verdict | Line and column, fallback marked | · | · |
| Players who share | · | Line and column, hours only | Their places by level | · |
| Why | The biggest reason and the link | A reason per row | From a row's link | Kill speed (as today) |

The path: Home's verdict → `Why, level by level` → History's row → `Ask where to level at 30–38` → the route Home follows.

## The user's choice (12-05)

Option C, amended by the analyst's data: no players-who-share line on Home (the pool's spread is 60–100% of its
middle); History's `Who share` column and chip wait for `community-pool-clean`'s per-level table (decision 5 below, which
brought them back); the "why" leads
with difficulty mix and kill speed; a D4 relevel is judged on speed like any relevel ("someone choosing D4 just also
wants motes at the cost of time"); two branches, Home first, then History. The user's catch: C's legend (`Your usual:
your relevels at D4`, `dashed blue: D3 at 20–29`) can't describe a relevel that changes difficulty. Every design here
was checked against the user's mixed-difficulty cases (design.md rule 40), and four parts of C's model changed.

## What the player sees

Mock-ups of every case, the window and History, on one page: [relevel-compare/cases.html](relevel-compare/cases.html)
(published by the lead). Each Home there is worked out from one set of made-up per-level times, so a verdict is the gap
between the lines beside it, and the words below are the page's.

### The model, and what changed from option C

- **Three kinds of difficulty: fast (D0, D1 and D2 as one), D3 and D4.** Grouped levels race grouped, solo race solo;
  the open world races the open world. *Changed:* C matched the exact difficulty and fell back to the group. D0–D2 are
  within noise of each other (D1 1.09, D2 1.06 times D0), and exact D1 had a line at 22 of 49 levels on the analyst's
  PC, D2 at 9: a D1 or D2 relevel's line flicked between exact and fallback every few levels (case 1, case 4). As one
  kind it has a line from level 3 to 49, and there is no fallback to draw or explain.
- **D3 races only D3.** It levels slower than fast and quicker than D4 (1.43 times D0 in the one band with data), and
  the analyst's PC has no D3 relevels. Borrowing D4 calls a D3 relevel ahead, borrowing fast calls it behind.
- **Your usual at a level** is the middle of your last 10 relevels since the 11-10 patch that played that level the
  same kind of way, counting only relevels that started before this one (the window, below). 3 are needed.
- **Under 3: a break, never a borrowed line.** The blue line stops at those levels with a label, and starts again
  after them at the same distance from you, so those levels count for neither ahead nor behind and the verdict says
  which levels it left out. *Changed:* today's line ends at the first such level and the verdict silently skips it.
- **The line runs on past you to the cap,** faint, at the route's difficulties ahead (else the one played now), so
  the player sees where the usual finishes. The verdict covers only levels played (rule 22).
- **The legend never names a difficulty.** The line labels each kind where it starts, and the sub-line names the
  relevel's own stretches (rule 18).

### Home: the race card

- Title as today. Sub-line, the relevel's stretches at their exact difficulties: `D4 1–25 · D0 25–41 so far · all at
  your +20% XP to level`.
- Legend: `You · dashed = projected` · `Your usual at the same difficulties` (today's words, kept) · `Your best played
  this way: PAL/MNK/SHM, from its 1` (as today, only when one exists) · the verdict, `8 min ahead of your usual at 41`,
  ending `· 12–25 not counted` when a break falls inside the played levels.
- On the chart: `D4`, `D0–D2` or `D3` in small blue type where each kind's stretch of the blue line starts. A break: a
  thin grey bracket beside your line over its levels, and `No usual at 12–25: none of your relevels played D3 there`
  (or `under 3 of your relevels played D0–D2 at 25–41`, or `under 3 of your relevels played them grouped`).
- **The reason line** (branch 2), under the chart, at most two kill-speed lines in the verdict's colours, then a grey
  fact for each D3 or D4 stretch, then the link:
  `Behind at 20–25: kills 13% slower than your usual there.` · `Ahead at 25–41: kills 14% faster than your usual
  there.` · `D4 at 1–25 took 2.4 h; your fast relevels (D0–D2) take 1.6 h there.` · `Why, level by level →`.
  A kill-speed range is a stretch at one exact difficulty cut at every tenth level, 10% or more off its usual; the two
  biggest show, and neighbours with the same sign join. The difficulty fact shows when the stretch took 10% more than
  your fast relevels there; for D3 it adds `, your D4 ones 1.6 h`. It says no ahead or behind and takes no colour: it
  is the time the motes cost, the player's choice (rules 21, 22, 33). Against a like-for-like usual the mix can't move
  the verdict; it is why this relevel takes longer than your others. Nothing worth a line: no reason line.
- Footnote: `Your usual: the middle of your last 10 relevels since the 11-10 patch that played each level at the same
  difficulty (D0, D1 and D2 count as one), at your +20% XP to level.` (i): `Where under 3 of your relevels played a
  level that way, the line breaks and those levels count for neither ahead nor behind. D3 races only D3: it levels
  slower than D0–D2 and faster than D4.`

### The cases

| Case | The blue line | Legend's verdict | Break | Reason line |
|---|---|---|---|---|
| **1. One difficulty all the way, D0, D1 or D2,** 1→38 | Your fast relevels at every level, labelled `D0–D2` | `1 min ahead of your usual at 38` | None | `Ahead at 1–20: kills 18% faster than your usual there.` `Behind at 30–38: kills 11% slower than your usual there.` |
| **1. D3 all the way,** 1→30, no D3 relevels | None | None | `No usual: none of your relevels played D3 at 1–30` | `D3 at 1–30 took 2.9 h; your fast relevels (D0–D2) take 2.0 h there, your D4 ones 3.1 h.` Footnote: `Your usual at D3 starts once 3 of your relevels since the 11-10 patch have played D3 at these levels.` |
| **1. D4 all the way,** 1→38 | Your D4 relevels, labelled `D4` | ahead or behind at 38 | None | Kill speed, then `D4 at 1–38 took …; your fast relevels (D0–D2) take … there.` |
| **2. D4 1–25, then D0,** at 41 | D4 to 25, fast from 25 (label at 25), faint fast to 50 | `8 min ahead of your usual at 41` | None | `Behind at 20–25: kills 13% slower …` `Ahead at 25–41: kills 14% faster …` `D4 at 1–25 took 2.4 h; your fast relevels (D0–D2) take 1.6 h there.` |
| **3. D4 1–12, D3 12–25, D0 25–40, D1 40–44** | D4 to 12, a break, fast from 25 (nothing changes at 40: D1 is fast), faint fast to 50 | `11 min ahead of your usual at 44 · 12–25 not counted` | `No usual at 12–25: none of your relevels played D3 there` | `Ahead at 25–40: kills 16% faster …` `Behind at 40–44: kills 11% slower …` `D3 at 12–25 took 1.4 h; your fast relevels (D0–D2) take 59 min there, your D4 ones 1.6 h.` |
| **4. D0 1–36, then a first-ever D2 stretch,** at 42 | Your fast relevels at every level: no fallback, no mark | `9 min behind your usual at 42` | None | `Behind at 36–42: kills 12% slower than your usual there.` History's row: `36–42 · D2 · raced against your fast relevels: 9, none at D2` |

Other states:
- **Case 2 for a D4 regular's first fast stretch** (under 3 fast relevels past 25): blue to 25, then the break `No
  usual past 25: under 3 of your relevels played D0–D2 at 25–41`; verdict `… at 25 · 25–41 not counted`.
- **Too little** (2 relevels since the patch): no blue line, no verdict; under the chart `Your usual starts once 3 of
  your relevels since the 11-10 patch have played these levels the same way (you have 2).` The best stays.
- **Every relevel from before the patch:** `No relevel since the 11-10 patch has played these levels yet.` The best stays.
- **New, log just turned on:** `Your usual starts once 3 of your relevels have played these levels the same way.`
  (today's "players who share fill in" goes: no community line).
- **Waiting:** fades (`staleIf`), never blanks. **Narrow:** the reason lines wrap; the break label wraps under its bracket.

### The window: which relevels make your usual

| Option | The regular (16 since the patch in 25 days) | Casual (a relevel every 2 weeks) | Back after a month away |
|---|---|---|---|
| (a) Since the 11-10 patch | All 16; months later, every slow week since the patch still in it | A usual from the 3rd | Unchanged |
| (b) The last 30 days | About 16 | 1–2: never a usual | No usual until 3 more |
| **(c) The last 10 since the patch, per level and kind, that started before this relevel** | The 10 latest: follows the player as they improve | All of theirs, as (a) | Unchanged |
| (d) Every relevel, recent ones weighted more | All | All | Unchanged, but it can't be said in one sentence |

**Recommended for Home: (c).** A count never runs dry for the casual player or one back from a break; it follows the
player (the 2.5 → 2.2 → 1.25 shrink keeps going after the patch, and a fixed cut would keep every slow week in the
usual); the patch stays a floor, the farm rate's cut and words; and "started before this relevel" means a verdict never
changes later, so History's verdict on an old relevel is the one Home gave. Ten is one constant: a middle of ten is
steady against one run's ±13% and moves within two or three weeks of regular play. **History shows everything** (below).

### History → Relevels (branch 2)

- **How you've improved**, above the list: one grey dot per relevel at the day it ended, its time against your usual
  now at its own levels and kinds (rank 0, solo against solo), a white line through each month's middle, the blue `1×
  = your usual now` line, a dashed `11-10 patch` mark, month labels with their middle (`Aug · 2.5×`). Under it: `In
  August your levels took 2.5 times as long as they take now; since the 11-10 patch, about your usual.` A relevel with
  no level that has a usual now (D3 only, so far) has no dot; the (i) says so. Fewer than 3 relevels with a dot: the
  view is left out.
- **The list keeps every relevel,** before the patch too, each with `Against your usual then` (the same answer Home
  gave it). A divider row: `Before the 11-10 patch: each relevel below raced the relevels before it`.
- **The race and table of a relevel**, as option C: chips `Your usual` (blue, on), `All your relevels` (grey dotted,
  off, hours only), `Players who share` (purple, off, hours only: never ahead or behind, rule 33; from
  `community-pool-clean`'s per-level table, a break where a level has too few players), `Your best this way`; the
  table `Levels · Played at · You · Your usual · All yours · Who share · What made the difference`, with `raced against your fast relevels: 9, none at D2` where a kind's line
  had none of the exact difficulty.
- **Considered, not recommended:** a date range (`Last 30 days · Since the 11-10 patch · All`): it may narrow the list
  only, never a usual, so it reads as a second baseline; the progress view says what a range would. **Hours to 50 by
  relevel over time:** every relevel before the patch was partial, and D4 relevels would sit above D0 ones, showing the
  mix and not progress; the ratio above is that idea made fair.

### One engine answer per number

| On screen | Engine answer | Branch |
|---|---|---|
| The blue line, its kind labels and breaks; History's race and its `Your usual` column | `LevelRaces`' typical, rebuilt by the rules above: per level the minutes, the kind and the count, or none under 3 | 1 |
| Home's verdict and `not counted` | `LevelRaces.HomeRace`: you minus the typical over the levels that have one, worded by `Rates.Way` | 1 |
| The faint line to the cap | The same typical at the route's difficulties ahead (`LevelRaces.Between`) | 1 |
| `Against your usual then` on History's list | The same typical for that relevel, from the relevels before it in its era | 1 |
| Kill-speed reasons | New: kill speed by range against the usual, D4 visits below the cap judged as leveling (the analyst's open question 2) | 2 |
| The difficulty fact | New: the stretch's hours beside the fast (and for D3 the D4) typical over the same levels | 2 |
| The progress dots and months | New: each relevel's rank-0 minutes ÷ the typical now at its levels and kinds; a month's middle | 2 |

### Reused and new

**Reused:** `drawGhost`, `.legend`, `.chip`, `infoTip`, `timeWords`, `wayClass`, `Rates.Way`, `LevelRaces`,
`RouteAnalysis.FarmPatch` (the patch's date and words). **New:** the typical's kinds, window and breaks; the line's
kind labels, break brackets and faint stretch; the reason line; the progress view and the list's divider.

## The branches

1. **`typical-like-for-like` (Home first).** The engine's typical by the model and the window above, used by Home and
   History's race alike; Home's sub-line, legend, kind labels, breaks, `not counted`, the faint line to the cap, the
   footnote and (i); `Against your usual then` on History's list. Gate as the top of this page says.
2. **`relevel-compare-history`.** Kill speed for D4 visits below the cap, the reason line on Home and the reason column
   on History ([why](relevel-compare-why.md), rewritten to these words), History's chips and columns, the progress
   view and the divider. Behind the beta until it ships (rule 24).

## The Routes switch

One chart, no setting. `RouteSwitch.Released = true` is a rollback for 1.0, not a second product: a setting or a chart
toggle would give players two Homes, two sets of words and twice the shots, for a choice most can't judge, and a
toggle between baselines lets the player pick the verdict they like. What the pre-1.0 chart did well (your other
relevels, the middle half, your best) comes back on History under option C. Keep the switch as the code rollback
until option C ships, then retire the routes-off path (a docs/debt.md row).

## Questions for the user

1. **The window for your usual:** (c) the last 10 of your relevels since the 11-10 patch at each level, counting only
   ones that started before. Recommended.
2. **D3 races only D3,** with no usual until 3 of your relevels have played D3 at a level, rather than borrowing D4's.
   Recommended (the analyst's reading too).
3. **History shows progress as "How you've improved"** (each relevel against your usual now) rather than a date
   range. Recommended.

## Done when

Branch 1 (typical-like-for-like):
- [ ] A relevel played D4 1–25 then D0 draws one blue line labelled `D4` then `D0–D2` at 25, the sub-line `D4 1–25 · D0 25–41 so far`, and the legend `Your usual at the same difficulties` with its verdict - seen in home-race-mixed.png
- [ ] The blue line runs on faint past you to the cap - seen in home-race-mixed.png
- [ ] A D3 stretch with no D3 relevels breaks the blue line with its bracket and label, the line starts again after it, and the verdict ends `· 12–25 not counted` - seen in home-race-break.png
- [ ] A first-ever D2 stretch has a solid blue line from the fast relevels, with no mark - seen in home-race-d2.png
- [ ] A relevel all at D3 with no D3 relevels shows no blue line and no verdict, and says when its usual starts - seen in home-race-d3.png
- [ ] The footnote and its (i) read as above - seen in home-race-mixed.png
- [ ] History's list shows `Against your usual then` and the patch divider - seen in relevels-list-patch.png
- [ ] The typical counts the last 10 relevels since the patch that started before this one, per level, kind and solo or grouped, and none under 3 - proven by LevelRaceTests

Branch 2 (relevel-compare-history):
- [ ] Home's reason line: kill speed in the verdict's colours, the D4 stretch's hours beside the fast relevels' in grey, and `Why, level by level →` - seen in home-race-mixed-beta.png
- [ ] History's `How you've improved` draws a dot per relevel, the months' middles, the `1×` line and the patch mark, with its sentence - seen in relevels-progress.png
- [ ] History's race has the `Your usual`, `All your relevels`, `Players who share` and `Your best this way` chips, each switching its line on and off, and the table's `All yours`, `Who share` and `What made the difference` columns; the sharers' line and column give hours only, with no ahead or behind - seen in relevels-race-compare.png

## The user's decisions (12-05)

1. **Window:** the last 10 relevels since the 11-10 patch, at each level and kind. The 10 is a named constant in the engine,
   easy to change.
2. **Kinds:** D0–D2 race together, D3 alone, D4 alone. The user asked about a ±1 neighbour (D0 with D1, D2 with D3, ...):
   the data supports it inside D0–D2 (D1 1.09× D0, D2 1.06× in the pool), which is the same as one kind, and refuses it
   across D2–D3 (farmed 1.3–1.9× slower). D3 against D4 is unmeasured: `typical-like-for-like` first measures D3 against
   D4 in the pool (relevel-compare-data.md's method), and a switch in the code says whether D3 borrows D4's usual
   (labelled) or stands alone, as drawn here.
3. **History:** "How you've improved", not a date range.
4. **Community:** pace isn't sensitive and sharing is opt-in; player minimums are for statistical quality, and the page
   that draws a community number decides how many players it needs. The per-level table landed in `community-pool-clean`.
5. **Branches:** `typical-like-for-like` (the window, kinds, solo/grouped, breaks, Home's line and words; standard plus
   the designer's review, 500k), then `relevel-compare-history` (reasons with kill speed for D4 below the cap, History's
   lines and columns, "How you've improved", and a "players who share" line from the per-level table; 450k).
