# Plan: Reincarnations and Leveling, and the path between them

**Branch 4 of 4** of [relevel-model](relevel-model.md) ("Decided, second round"): Plan's two parts, Home's words and
small cards, and the links that make one path. Branch 1 (relevel-model, on main) gives the trio records and each
class's state. Branch 2 (relevel-race-by-levels) owns typical and the race. Branch 3 (relevel-history) owns History's
rows and the class-climb engine (`ClassClimbs`) whose picture this branch also draws. Leave those to them.
**Gate:** Beta, until all four branches ship (design rule 24). **Release:** minor.

**Why:** the user, 12-01: "The core of this is that CLASSES relevel. Trios are simply mechanisms to do that." and
"Remember, reincarnations are an event." "There is value in tracking reincarnations. There is value in planning and
tracking trio leveling progress ... There is missing a clear separation between those two, and an integration point
between them." And the path (design rule 32): plan the reincarnation, then the trios that carry the classes back up,
then Ask's route for that trio, each handing to the next, in the game's words only. Today Plan's Campaign says "Run 13
of 48", Home says "Leveling now · relevel 14" and "Up next · relevel 14 of 48": a third word ("run") and a relevel
number that means nothing once trios swap. Planning reincarnations and leveling are also mixed on one page with no
place where they meet.

## What the player sees

The user's picks, 12-01: class first, branch and merge, lanes split, the path (relevel-history's spec, "The user's
picks"). "It all looks good." Pictures are sketches with made-up numbers on the app's app.css (relevel-history's
`design-sketch.html`); the engineer builds from the words.

![The path end to end: Plan's Leveling, Home, Ask, History](relevel-words/path-flow.png)

![Plan: Reincarnations and Leveling, where they meet](relevel-words/path-plan.png)

*Changed from the picture:* Plan's two parts are two tabs, `Reincarnations` and `Leveling` (a `.seg`, as History's),
not two cards side by side. Reincarnations keeps its whole list, its goals and combos, which need the page's width. The
picture's side-by-side shows the hand-off between them, which the links below make.

### Plan: two parts

- **The tab** stays `Plan`. At its top, `.seg` `Reincarnations | Leveling` (the choice is kept in the page, as History's).
  Leveling opens first while any class from the plan's reincarnations is below the cap; otherwise Reincarnations.
- **Reincarnations** (today's Campaign: which race and classes, in what order, and the AAs each earns). Heading
  `Reincarnations`, sub-line `Which race and classes, in what order, and the AAs each earns.`
  - The big number: `13 of 48 reincarnations made` (`.fc-big`, the `of …` in today's small faint span). It counts
    the reincarnations made (rule 5): while 13's classes level, it's today's "Run 13"; at the cap between
    reincarnations it is one lower than today's "Run 14". None made: `48 reincarnations to make`. All made, classes
    below the cap: `48 of 48 reincarnations made`. All made and every class back at 50: `Done`.
  - A reincarnation with classes below the cap: its line under the name, `HUM 38 · BRD 38 · SHM 38 · ROG 1`
    (every member, `.dim`, the cap's members too, so the row reads whole), state `leveling` (rule 17), and
    **`Leveling back to 50 →`** (gold link), which opens Leveling at that reincarnation's climb.
  - **Next:** `Next: reincarnation 14 · HUM · PAL/DRU/ROG, at +30% XP to level` (today "Next to reincarnate: run 14 ·
    …"). With nothing leveling: `Next: HUM · PAL/DRU/ROG, at …` as today; in the list, `14 · Human · PAL, CLR, WAR ·
    next, when 13 is at 50`.
  - The band's "Leveling: 13 · …" and "Also leveling" lines leave this part: Leveling draws them. "About 5 more fit
    before Kunark" and the leveling hours go there too.
  - **Done lines:** `All 48 are made. The plan is done when their classes are back at 50.` / `All 48 are made, and
    every class is back at 50.` (50 is the cap from the data.)
  - **The totals:** `35 reincarnations to go · +62% XP to level on average · the last needs +120%`; `2 reincarnations
    more than the cheapest path`; `No goals left to earn: none of these reincarnations is needed`.
  - **Your reincarnations** (the card today called "Your runs"): column head `#` (title "Its place in your plan");
    `Reincarnations 14–16 earn PAL 3/3 · …` / `Reincarnation 14 earns …`; group heads `Back at 50 · reincarnations
    1–11` (today "Played · runs 1–11") and `Leveling · 2 reincarnations with classes below 50`.
  - **Every other player-facing "run"** in campaign.js, campcombos.js, campfirst.js and Help follows one table (the
    engineer greps `run`):

    | Today | After |
    |---|---|
    | run 14, Run 14, runs 14–16 | reincarnation 14, Reincarnation 14, reincarnations 14–16 |
    | +1 run · 1 run fewer · 17 runs, not 16 | +1 reincarnation · 1 reincarnation fewer · 17, not 16 |
    | played (a run) · to play · runs played | made · to make · reincarnations made |
    | "Remove the 3 runs still to play · The 2 played stay" | "Remove the 3 reincarnations still to make · The 2 made stay" |
    | "Played: it stays in your campaign" | "Made: it stays in your plan" |
    | classes done 2 runs sooner | classes done 2 reincarnations sooner |
    | About 5 more runs fit before Kunark (to run 18) | (moves to Leveling) About 5 more reincarnations' leveling fits before Kunark (to reincarnation 18) |
    | "The count adds the hours you have left on run 13" | (moves to Leveling) "The count adds the hours left to bring reincarnation 13's classes to 50" |
    | Together in run 12 already | Reincarnated together in 12 already |

    "Relevel" stays where it means leveling ("your typical relevel"). Internal names (`runs`, `campRunNo`) stay.
- **Leveling** (class roles and the trios to level with, today in Campaign; and how the classes climb back). Heading
  `Leveling`, sub-line `How your classes get back to 50: the trios to level with, and how far each class has come.`
  - **A climb picture for each reincarnation with classes below the cap**, newest first. Heading `Back to 50 after
    reincarnation 13 · Human, BRD, SHM, ROG` (`Reincarnation 13 →` beside it, `.dim` link, back to its row). Under it:
    `Played, then planned (dashed). The same picture History keeps.`
    - The picture is History's row (relevel-history): lanes, blocks, the same labels, drawn by the same function.
      Played is solid. The rest to 50 is dashed (`1.5px dashed var(--chipline)`, no fill): the trio on now's
      `+≈7.4 h` at its end (Home's same answer), and a planned trio for a class not yet leveled as a dashed lane of its
      own, `ROG on PAL/CLR/ROG · planned`, with no hours (rule 2: never played, so no number).
    - A reincarnation made but not leveled yet: every class on one dashed lane each, `not leveled since it
      reincarnated`.
  - **`Trios to level with, from your class roles`** (today's trio-building, as it is), one `.tline` per trio:
    `SHD/SHM/BRD · HUM, BRD, SHM 38→50 · now` with `+≈7.4 h` and **`Its route →`**; `PAL/CLR/ROG · ROG 1→50 · next`
    with `Its route →` and no hours. A trio already at the cap for every class it holds: `· at 50`, no link.
  - Under the list: `Log in a trio and Home follows it. Change a trio: Swap…` (today's Swap…).
  - **Class roles** stay as today, under the trios (they make the list).
  - `About 5 more reincarnations' leveling fits before Kunark (to reincarnation 18)` at the foot, from today's band.

### The path (rule 32): where each link goes

| Link | Where | Lands on |
|---|---|---|
| `Leveling back to 50 →` | Plan, Reincarnations, a row with classes below 50 | Plan, Leveling, that reincarnation's climb scrolled into view |
| `Reincarnation 13 →` | Plan, Leveling, a climb's heading | Plan, Reincarnations, that row |
| `Its route →` | Plan, Leveling, a trio's line | Ask, Your route, that trio from its level to 50 (for a trio not on now: [ask-route-any-trio](ask-route-any-trio.md)) |
| `In History →` | Home, the leveling card | History, Relevels, Newest, that row opened (relevel-history) |
| `In your plan →` | History, a row opened (relevel-history) | Plan, Leveling, the climb of the reincarnation its classes came from |
| `Your route · Change →` | Home | Ask, Your route, the trio on now (as today) |

Playing a trio needs no link: log it in, and Home follows it (rule 16). Only the game's nouns on screen
(reincarnation, race, class, level, trio, zone, difficulty) and Ask's route.

### Home while leveling: who climbs, on which trio

On path-flow.png, top right.
- **The label** names the trio: `Leveling now · on SHD/SHM/BRD`. The big line is the classes climbing: `HUM, BRD, SHM`
  (History's row name), and `38 / 50` stays on the right.
  - A carry (WAR and DRU at 50, BRD climbing): `Leveling now · on WAR/DRU/BRD`, big `HUM, BRD`.
  - Kunark day one: `Leveling now · on WAR/DRU/BRD`, big `HUM, WAR, DRU, BRD`, `51 / 55`.
- **The small picture**: the row's lanes and blocks, as on Plan, played solid, `+≈7.4 h` dashed to the cap.
- **The classes' line**: `BRD 1→38 · 13.8 h · SHM 1→38 · 9.0 h` and **`In History →`**.
- **The race** is the trio on now's, from where it started (pick `race`): `24 min ahead of your usual · this trio from
  10, +≈7.4 h to 50` (branch 2's race and words).
- **Your route** line as today: `Your route: Mistmoore D4 → Kedge D4 → Hate D4 · Change →`.
- **Helping** (only where the engine says so): one muted line under the classes' line, `BRD 25 helps: it levels again
  once SHM reaches 25.` Two: `BRD 25 and CLR 22 help: they level again as SHM reaches them.`
- **Just reincarnated, no XP yet:** label `Reincarnated · 14 of 48 in your plan`, big the classes, `1 / 50`, right side
  `no XP yet`. The first kill turns it into `Leveling now · on …`.
- **Today's relevel number** ("Leveling now · relevel 14") leaves Home.

### Home's Parked list: classes

![Home today and after](relevel-words/home.png)

*The picture's leveling card predates the path: its label is now `Leveling now · on WAR/DRU/BRD` over the classes, as
above. Its Parked list is as built.*
- Label `Parked`, one row per class below the cap that isn't on the loadout on now: `MNK  31 / 50  last leveled on
  CLR/ENC/MNK, 3 days ago` (`.parked` grid, as today). All of them, wrapping (16 at most); "+ N more in History" goes.
- **No hours to go** (the user, 12-01: yes): the trio it was on won't resume (rule 2).
- The loadout on now unknown (the swapped and loadout cards, today "Open relevels"): label `Below 50` (rule 16).
- Never leveled since it reincarnated: `MNK  1 / 50  not leveled since it reincarnated`.

### Home at the cap: Up next counts reincarnations

![Home between relevels, today and after](relevel-words/upnext.png)

- `Up next · reincarnation 14 of 48 in your plan`: Reincarnations' number (made + 1), with ranks set or not.
- The cap-bar lines: `(reincarnation 14 in your plan)` and `Your plan reincarnates this trio next (reincarnation 14),
  so its XP at 50 is lost when it does.`

### The penalty "+≈" and "Is it at 3/3?"

As designed before, unchanged by the picks (relevel-model decisions 7 and 8 give `Sure` and the answer as a count).
- **"≈" only when the answer could change the number shown**: the penalty follows the trio's most-reincarnated class,
  so an unknown SHM beside a WAR ×4 shows plain. Wherever the penalty is drawn (Home's chip, Up next, Reincarnations'
  Next line and XP column, Ask): `+≈20%`. The chip: `+≈20% XP to level · Warrior ×2`; Up next's line: `XP to level,
  rank 2, or 4 if SHM is 3/3`. Its (i) / title: `SHM's rank isn't known: your log started after SHM was first played.
  Home asks.`
- **The question**, on Home only, under the penalty it settles: an inset box, `Is SHM at 3/3? Your log says SHM is at
  2/3, and it started after SHM was first played.` with `[Yes, 3/3]` `[No, 2/3]` (`.btn sm`). One class at a time. A
  class the log has no rank for (0), beside classes it saw reincarnate: `Your log saw no reincarnation of SHM, …` and
  `[No, 0/3]`. The counts each button posts come from the engine (`RankAsk.Yes`, `.No`), not the page.
- **The answer** is a `counts` post (Roster's): the "≈" goes at once (rule 9) and the question never comes back for
  that class.
- **New to the app, old to the game** (no reincarnation in the log): no per-class questions; today's counts nudge.

### Every state

- **Nothing yet:** Reincarnations `48 reincarnations to make`; Leveling has no climb picture, only the trios and class
  roles, with `Your classes' climbs show here after a reincarnation.`; Home's Up next `reincarnation 1 of 48`; no
  Parked; no question.
- **Too little:** a climber with no ding yet: one lane at 1, the dashed rest; Home's hours to go as today.
- **Plenty:** Leveling lists every reincarnation with classes below 50, newest first; Parked lists every class below
  the cap, wrapping.
- **Waiting:** a re-read keeps Plan and Home's picture, faded (rule 9). An answer to the question fades the chip until
  the page data comes back.
- **Wrong:** the question's post failing leaves the question up.
- **The window:** at 150%, `Up next · reincarnation 14 of 48 in your plan` wraps and must not push the penalty off the
  card (`.between` with `min-width: 0`). Plan's climb picture is the page's width; the `.seg` stays on one line.

### What a player who read today's words sees

No notice: the release note says it. "Run 13 of 48" reads `13 of 48 reincarnations made`. Campaign's leveling lines
move to the Leveling tab. "Leveling now · relevel 14" reads `Leveling now · on WAR/DRU/BRD` over the classes. "Up next
· relevel 14 of 48" reads `Up next · reincarnation 14 of 48`. A parked relevel reads as its classes below 50.

## Done when

- [x] Plan has `Reincarnations | Leveling`; Reincarnations reads `13 of 48 reincarnations made`, Next `reincarnation 14`, no player-facing "run" - seen in main-campaign.png
- [x] A leveling reincarnation's row shows its members' levels and `Leveling back to 50 →` - seen in main-campaign.png
- [x] Leveling shows `Back to 50 after reincarnation 13 · …` with its members' levels and `Reincarnation 13 →`, `Trios to level with` with `Its route →` on the trio on now, and `Class roles →` - seen in main-plan-leveling.png
- [x] `Its route →` on the trio on now lands on Ask's Your route for that trio - seen in main-ask-route-from-plan.png (the link's own click on Plan's Leveling, Ask's Your route from 32 to 50)
- [x] Home while leveling: `Leveling now · on <trio>` over the classes climbing, no relevel number - seen in main-home.png
- [x] A helper's line `BRD 25 helps: it levels again once SHM reaches 25.` - seen in main-home-helping.png
- [x] Parked lists classes (`MNK 31 / 50 last leveled on CLR/ENC/MNK, 3 days ago`), no hours to go - seen in main-home.png
- [x] Up next reads `Up next · reincarnation 14 of 48 in your plan` - seen in main-home-between.png
- [x] `+≈` on the chip and Up next, with `Is SHM at 3/3?` and its two buttons - seen in main-home-rank-question.png (the chip, the question) and main-home-between.png (Up next's `+≈30%`, `rank 2, or 4 if SHM is 3/3`)
- [x] After `Yes, 3/3`: plain `+30%`, no question, Roster's SHM at 3/3 - seen in main-home-rank-answered.png (plain `+30% · Shaman ×3`, no question) and main-home-rank-answered-roster.png (Roster's SHM at rank 3)
- [x] Reincarnations' Next line and XP column read `+≈` while the class is unknown - seen in main-campaign-rank-question.png (the Next line's `+≈30%`) and main-campaign-rank-question-list.png (the XP column, `+≈` on the row with SHM, plain on the rest)

## The build, in two parts

- **Part 1, now: words, Plan's two parts, Home's words (about 60k engine + 120k page).** It needs only
  relevel-model (on main).
  - Engine: on the page data, the count made, each plan reincarnation's members' levels (`TrioRelevels.Members`), the
    trio on now's climbers and helpers (its `TrioRelevel`), the classes below the cap with their last trio and day,
    and `TrioRankSure`. The answer is a `counts` post.
  - Page:
    - the run → reincarnation words;
    - the `.seg` and the moves between parts;
    - `Leveling back to 50 →` and `Reincarnation 13 →`;
    - the trios' lines with `Its route →` for the trio on now (Ask today);
    - Home's label, big line and helping;
    - Parked by class, Up next, the question;
    - six shots.
- **Part 2, after relevel-history's engine part (`ClassClimbs`): the picture (about 40k engine + 60k page).**
  - Engine: the planned dashed lanes (the plan's trios onto each climb) and the `+≈` from Home's answer.
  - Page: the climb picture on Plan's Leveling and Home (relevel-history's draw function, shared), Home's classes'
    line, `In History →`, and the Leveling shot.
- **Done when, Part 2** (its own later branch):
  - Part 2: Leveling shows the climb picture (played solid, planned dashed, `+≈` on the trio on now only) - seen in main-plan-leveling.png
  - Part 2: `Its route →` on a trio not on now lands on Ask's route for that trio (after ask-route-any-trio) - seen in main-ask-route-from-plan.png
  - Part 2: Home while leveling: the small picture, `BRD 1→38 · 13.8 h · SHM 1→38 · 9.0 h` and `In History →` - seen in main-home.png
- **`Its route →` for a trio not on now** waits for [ask-route-any-trio](ask-route-any-trio.md). Until then it shows
  only on the trio on now's line.
- **The designer's two passes:** about 200k (the rule for players' words). **Total: about 480k.**

## The user's answers (12-01)

- **Campaign becomes Reincarnations, and the page keeps both** (third round, clarified): "There is value in tracking
  reincarnations. There is value in planning and tracking trio leveling progress. I think the work we did to define
  class roles, and build out trios in the campaign to level with (that was their intent) is really good. There is
  missing a clear separation between those two, and an integration point between them." The two parts and their links
  above answer that.
- **Home's Parked list shows classes with no hours to go:** yes.
- **Trio first or class first:** class first; stitch = branch and merge; part = lanes split; race = the trio on now;
  path = yes (relevel-history's spec, fourth and fifth rounds). "It all looks good."
- **The end-to-end path** is design rule 32.

*Replaced (12-01):* this spec's first design, "Campaign counts reincarnations, Home names the trio" (Campaign's band
with Leveling lines, Home's `Leveling now · BRD from 1` over the trio). Its words for reincarnations, Up next and the
penalty carry into the design above. Its leveling lines moved to the Leveling tab, and Home's label now names the trio
over the classes.

## Part 1, as built (engineer, 12-01)

- **Gate:** every new word, the two tabs and Home's new lines show only while `data.settings.beta` is on (design rule 24). Beta off,
  the pages are as today, so no old test changes. The release note says beta.
- **Engine:** `RelevelWords` (`Analysis/RelevelWords.cs`) sends `reinc.relevelWords`: `plan` (made, of, state), `now` (the trio on
  now's climbers' name and helping line), `below` (classes below the cap, not on the loadout), `ask` and `approx` (the one unsure rank
  the penalty follows), `trios` (trios with a relevel open and a climber below the cap). Each leveling run in `campaign.runs` carries
  `members` (race and classes with their levels). Tests: `RelevelWordsTests`; page tests `RelevelWordsPageTests`.
- **Cases (docs/quality.md):** nothing yet (none made: `48 reincarnations to make`, no Parked, no question); too little (a member the
  log never placed has no level, so it is left out of a row's line); play the log never saw (the "≈" and the question, only where the
  answer could change the number; no reincarnation in the log means the counts nudge, not a question); a state the app never builds
  (a leveling plan row with no members: its line is left out); waiting (a re-read keeps the page); wrong (the post failing leaves the
  question up); window (Up next's label wraps, `min-width: 0`).
- **Reviews, 12-01 (fixed):** Plan's trio lines carry no `+≈N h` in Part 1: Home's answer is the one source for the hours, and Part 2
  brings them from it with the climb picture. A farming card whose classes aren't known says `Below 50` over the classes, not `Parked`, and drops
  the cap-bar line that names "this trio". `or 4 if SHM is 3/3` is the engine's alternative (the rank after counts the reincarnation made, so 3/3 puts it at 4) and is sent only when it differs from the rank after. Plan's words: the tab is `Plan`, Home
  says `Your plan →`, `Next reincarnation: …`, `From your plan.`; a leveling row's members and `Leveling back to 50 →` sit under its name;
  the list's stats line leaves a zero out and says `made`. The next reincarnation Home names is one after Plan's count made (a test holds it).
- **Left to Part 2 and other branches:** the climb picture, `+≈7.4 h` on trio lines beyond the trio on now, planned dashed lanes,
  `In History →`, Home's classes' line and small picture, `Its route →` for a trio not on now (ask-route-any-trio). Leveling's trio list
  has only trios the log has leveled on; Class roles stays its own tab under Plan, and Leveling links to it.

## Reviews
- designer: (12-01) Round 1: 3 must fix (Home's shots didn't render; a farming card with unknown classes named a trio; Plan and Home disagreed on the count) and 3 should fix (Up next's "or 3", "Campaign" in player words, Plan's layout and stats line), all fixed by cb7f5729. Round 2, on the words5 and words7 shots: the words, the two tabs, Leveling's lines, Home's label, helping, Parked, Up next and the question read as designed; no must fix. Should fix: the shots' made-up states disagree with themselves (the helper and the question name SHM, which isn't on the trio on now; BRD climbs and helps at once; ROG is on the trio on now and in Parked; the chip keeps its class's ×3 while its % changes), and three boxes wait for a shot (the route landing, Roster after Yes, the XP column).
- architect: (12-01) Round 1: 1 must fix (Plan's trio-on-now hours read a second source from Home's; Part 1 now carries none, Home's answer is the one source), 3 should fix, fixed (the rank-0 unsure class is asked; the Yes/No counts come from the engine, `RankAsk.Yes/No`; the test roster is built as the engine builds it). Round 2: the plan count agrees (Made + 1 = the cap bar's run), the null race no longer crashes Home (page test), one must fix fixed ("or 3 if X is 3/3" was off by one: the engine now sends the alternative rank, "or 4", and the page guard and its modelcheck.allow line are gone), one should fix fixed (one engine `trioKnown` for Parked and the cap-bar line).
