# Stops read in runs (part 3 of routes-count-crawls: the pages' words)

**Why:** Parts 1 and 2 give every dungeon stop a count of finished crawls (`CrawlCount`), but the pages still say
"12 min" and "About 18 min a level", the number players misread as a crawl's length (12-02: 38 minutes into Guk D1
and not done). This part is the one players see: a stop reads in runs on every page the design names, says what its
count is made from, and keeps time as the route's total. The pages have no switch: every copy reads in runs once a stop has its `sourceLine`, and a null `sourceLine` keeps today's words. The day on the beta is the release channel's 24-hour soak.
**Tier:** standard, with the designer. **Size:** 500k first guess, 1.0M to 1.5M by the route-work rule.
**Design:** decided and agreed by the user (12-03): [routes-count-crawls.md](routes-count-crawls.md), "What the
player sees", with its pictures in [routes-count-crawls/](routes-count-crawls/). This page is that design cut to
part 3, with every state's words; where the parent's text and pictures differ, the choice is written under the page
it touches and listed at the end.

## What the player sees

**No switch:** routes are on for every copy, so every page below reads in runs once a stop has its `sourceLine`; a stop whose `sourceLine` is null keeps today's words. The 24-hour beta soak is the only trial.

**The rule on every page:** a dungeon stop is a count of finished crawls ("runs") at one place and difficulty, ending
at a level; an open-world stop is a time, ending at a level. Time stays the route's total and every way's measure.
"Run" and "runs" mean a finished crawl everywhere; a crawl left early is not a run.

### The pieces every page uses

**The count** (from the stop's `count`; the page formats it and decides nothing):

| `count` | Reads | Ask's count column |
|---|---|---|
| Here, low = high | `2 runs` (`1 run`) | `2` over `runs` (`1` over `run`) |
| Here, low < high | `4 to 5 runs` | `4 to 5` over `runs` |
| `guess` true (OtherDifficulty, OneRun, Shared, FarClear) | `≈ 4 runs`, `≈ 3 to 5 runs` | `≈ 4` over `runs` |
| PerLevel (low, high null) | no count: `Befallen D4 · to 20 · ≈ 1.1 h` | `—` over `runs` |
| a hunt (`hunt`, count null) | no count, the place says open world | `—` over `runs` |
| none from the matrix | no stop | - |

Never "0 runs", never a count made from minutes a level.

**The time:** always `≈`, the stop's `hours` through `timeWords` ("≈ 24 min", "≈ 1.1 h"). The range (23–29 min) is
in the (i), never on the line.

**The source line** (the stop's second line; one engine member, below, the pages only print it):

| Source | The line |
|---|---|
| Here | `counted from your 9 runs here at levels 9–15` (one start level: `at level 12`) |
| OtherDifficulty | `a guess from your 6 D1 runs here at levels 9–14 · the time may be off` |
| OneRun | `a guess from your one run here at level 12` (another difficulty: `your one D1 run here at level 12`) |
| Shared (empty until part 6) | `a guess from players who share: 11 runs at levels 8–16` |
| FarClear | `a guess from one D4 run here at level 32` and, when `byOthers`, `, by other classes` |
| PerLevel | `no runs counted here yet · ` and the stop's reason as today (rule 37: "players who share, 7 min a level") |
| a hunt | the stop's `why`, as today's legs |

`· the time may be off` follows any line whose `count.timeMayBeOff` is true.
*Changed from the parent's table, and why:* OtherDifficulty gains its counts and levels ("your 6 D1 runs … at levels
9–14"), because rule 28 makes a source line a label with its counts and rule 39 gives levels as a span; the parent's
"your D1 runs here" had neither. Shared reads "a guess from", because its count carries "≈" and rule 39 says a thin
source says so; the parent's "counted from players who share" was written before part 2 made Shared a guess. FarClear
follows rule 39's shape ("a guess from one D4 run here at level 32, by other classes") for the parent's "from one D4
run at 32 by other classes".

**Runs at the stop on now** (Home, Up next, the overlay): `runsLeft`, the engine's count from where the player stands
to the stop's `to`, read as any count: `1 run`, `2 to 3 runs`, `≈ 1 run`. It is always true from where the player
stands, so it needs no "more".

**Runs done at the stop: not in part 3.** The parent's Readers table gives "runs done here, and planned" one owner,
part 4's stored stop record (`StopRecord`), because only a record kept when the stop began knows where it began. The
first stop always starts where the player stands, so before part 4 a "done here" could only be a streak from stored
visits: twelve Kedge runs in a row over a month at 30–41 would read "12 done here · 2 more to 43" (rule 2, a guess
shown as a fact; rule 5 counts what was done toward this goal, not everything at the place). So "1 run done here",
"1 more run" and "Run 2 of 2" from the pictures arrive with part 4, beside "(planned 2)", and `runsDone` is not needed
by this part.

### Ask → Your route ([ask-route.png](routes-count-crawls/ask-route.png))

- **Header:** unchanged: "≈ 3.7 h 10–32 on Fastest" and its moves line.
- **Each stop row** (`.askleg`): the name and marks as today (◆, `try`, the know tag). Under it in `.ak`: `Levels
  10–20 · counted from your 9 runs here at levels 9–15`, then the price, note and Next best line as today. The
  columns, left to right: the count (`4 to 5` over `runs`), the time (`≈ 1.1 h` over `time`), `8.8` over `levels/h`,
  `41` over `Major-eq/h`. Levels/h and Major-eq/h keep today's "≈" rule (`ratesRough`).
- **A token run's row:** `Ruins of Old Guk D1 ◆`, under it `Level 45 · 1 run, to 46 · counted from your 3 runs here
  at levels 41–46`; columns `1` over `run`, `≈ 38 min` over `time`. A far clear: `≈ 34 min` and `a guess from one D4
  run here at level 32, by other classes`.
- **An open-world row:** the name as today (`Lake Rathetear · open world`); under it `Levels 24–26 · hunt to 26 ·`
  and its `why`; columns `—` over `runs`, `≈ 25 min` over `time`. No run marks on its strip leg. *Changed from the
  picture:* no new "open world" tag, since the name already says it.
- **A PerLevel row:** `Levels 10–20 · no runs counted here yet · players who share, 7 min a level`; `—` over `runs`.
- **The strip:** each dungeon box gets faint ticks, one per run of `runsLow`, and the runs from `runsLow` to
  `runsHigh` dashed ("4 to 5 runs": four segments and a dashed fifth). No ticks on a box with `runsLow` null (a hunt,
  PerLevel, or a joined box with any stop that has no runs). Today's token-run segments (`runSegment`) stay.
- **Token chips:** `Guk · 1 run · ≈ 38 min · +23 min to the route` (takes over token-chip-says-clear-time). A done
  chip stays `✓ Guk`. A chip at a far clear adds nothing: its row says where its time comes from. A chip with no
  numbers stays `Guk (no numbers)`.
- **The (i) on a far clear** does not say "started within 5 levels": "From your one finished run at Kedge Keep D4 at level 32, the nearest you have there: the least XP one gave and the most, at your bar today. ≈ 3–7 min." A count with only per-level numbers has no (i).
- **The (i) on a count:** "From your 9 finished runs at Befallen D4, started within 5 levels of 10: the least XP one
  gave and the most, at your bar today. 4 runs if each gives the most, 5 if each gives the least. ≈ 47–103 min." (part
  4 adds "Here so far: …"). A guess's (i) names its source the same way: "From your 6 finished runs at Befallen D1 …
  A different difficulty changes a run's length more than its XP, so the time may be off."
- **No route (no stop and no finished crawl of yours, `route.noCrawls`):** in `.empty`, under the card's "No route yet"
  heading, `Finish one crawl and the route counts from it.` (ruled in review: the heading already says "No route yet"; Home says it the same way under its title).
  It holds with community numbers too: one finished crawl of yours makes a route. With a finished crawl of yours but no numbers at these levels, today's words stay ("Neither your logs nor the
  players who share have numbers at levels 10–32 yet. …").

### Ask → How you level (the way cards, See the world included)

Unchanged: "Fastest / D1 to 25 / 8 min · 0 Major-eq". The ways still choose by time and Major-eq; a way's runs are on
its stops. See the world's stops read in runs like any other row above.

### Home → Where to level ([home-where.png](routes-count-crawls/home-where.png))

- **Title:** `Kedge Keep D0 · 1 run · to 43 · ≈ 12 min` (`runsLeft`'s count and minutes, from where the player
  stands; at the stop's start it is the whole stop, `2 runs · to 43 · ≈ 24 min`). A token stop: `Ruins of Old Guk D1 ◆ · 1 run · to 46 · ≈ 38 min`. A hunt: `Lake
  Rathetear · open world · to 26 · ≈ 25 min`. PerLevel: `Befallen D4 · to 20 · ≈ 1.1 h`.
  *Changed from the parent:* one order for the stop on every page ("Place · count · to level · ≈ time", the brief's
  line); the parent's text had "to 43" first and the picture "to 43 · 1 more run". The count is what's left from
  where the player stands, as the picture's is; its "more" waits for part 4 (above).
- **Sub line 1:** the source line, capitalised as today: `Counted from your 4 runs here at levels 40–44`. It replaces
  "About 18 min a level", which goes (decided: a run is the unit). Next best stays under it as today.
- **Sub line 2:** `Then Plane of Fear D0 · ≈ 2 runs · to 49, and 2 more places`. The second stop's count reads as on
  Ask. *Ruled in review (12-03):* a capital "Then", since it starts its own line as "Counted from …" does; and the
  second stop's short reason is left out when it reads in runs, since its "≈" says it's a guess and Ask's row gives
  its source line. "1 run done here (planned 2)" from the picture is part 4.
- **The right side:** "≈ 3.9 h to 50" and the strip: unchanged; the strip's boxes get the run ticks as on Ask.
- **How it's going, during a crawl:** unchanged in part 3. "Run 2 of 2 at Kedge Keep D0" is part 4's (runs done at
  the stop).
- **Your time at each place** (side card): a row ahead reads `Kedge Keep D0 41–43 · 2 runs` with `≈ 0.4` faded in
  You (h); a joined box `4 to 5 runs` from `runsLow`/`runsHigh`; a hunt or PerLevel box no count. The now row:
  unchanged (its "· run 2" is part 4's). Played rows: unchanged (their "2 runs (planned 2)" is part 4).

Runs left at the first stop is one engine answer (`RouteAnswer.RunsLeftNow`: count, minutes, `guess`): the matrix from where the player stands, a token run's own one run, the stop's own count where the matrix has none from there; null on a hunt and per-level numbers, where Home and the overlay print the stop's own time and no count. Pages print it with no fallback to the stop's count.

### Home → Up next, and the leveling card's Next line

`Next: Kedge Keep D0 to 43 (1 run), then Plane of Fear D0 to 49 (≈ 2 runs).` The first stop's count is
`runsLeft`. A token stop `(1 run)`; a hunt `Lake Rathetear · open world to 26 (≈ 25 min)`; PerLevel `(≈ 1.1 h)`.
The step's "in ≈ 3.9 h on your route" stays.

### The overlay ([overlay.png](routes-count-crawls/overlay.png))

- **Between crawls, NEXT ON YOUR ROUTE:** `Kedge Keep D0 · 1 run to 43` (`runsLeft`),
  then `then Plane of Fear D0 · ≈ 2 runs to 49`. A try keeps its tag: `a try · 2 runs to 24`. A hunt: `Lake
  Rathetear · open world · hunt to 26 · ≈ 25 min`. PerLevel: `Befallen D4 · to 20 · ≈ 1.1 h`. *Kept from today, not
  the picture:* one "then" line, so the overlay keeps its height. The level row under it needs no change: `Ahead` is filled only when the snapshot has a route, and `OnRoute` is true then, so it already reads `≈ 3.9 h to 50 on
  route`. A hunt keeps "next N min" (the visit's OpenWorld flag).
- **During a crawl, the level row:** `42 [bar] ≈ 2.9 h to 50 on route`; "next 7 min" goes on the route (decided: the
  number misread as a crawl's length). Compact: `+20% XP to level`. "run 2 of 2" before it is part 4's. On a hunt, or off
  the route: today's words. "% after the next ding" stays where it shows today.

### Plan → Leveling

Unchanged: a trio's row keeps hours ("≈ 3.9 h to 50", "to 52" where counts stop short) from the same route answer.
No run total appears there. Its hours equal Home's "≈ … to 50" for the trio on now.

### Every state

- **Nothing yet:** a first evening with community numbers: every stop is PerLevel ("no runs counted here yet · players
  who share, 7 min a level") or a guess; no "0 runs". With no stop and no finished crawl of yours: Ask's `.empty` and Home's sub
  line read `Finish one crawl and the route counts from it.` under their "No route yet" headings (Home's title stays "No route yet at these
  levels"); the overlay shows no Next.
- **Too little:** one run of yours: `≈ 4 runs` and `a guess from your one run here at level 12`.
- **Plenty:** 4 to 8 stops; at 1,150 px the longest name (`The Liberated Citadel of Runnyeye D0 · 4 to 5 runs · to
  32 · ≈ 1.1 h`) cuts the name (`.ellip`) on Home, never the count or the time (rule 26); Ask's row wraps a long name onto a second
  line, which keeps both whole (seen in review).
- **Waiting:** a stop's count and source line fade with their card while a new answer comes (`staleIf`), never blank.
- **Wrong (offline):** players who share drop out; stops fall to your own runs, to PerLevel, or to no stop.
- **Kunark 51–55:** open (see the end). The parent's words, for when part 2 settles it: the route ends where counts
  end, `… · to 50`, and under the total `no runs counted for 51–55 yet` in the place that says "no hours yet" today
  (`whereCard`'s `o.cap` line, Ask's `.ak` line). Home's Kunark card keeps "No numbers at 51–55 yet."
- **The window, 150% and 1,150 px:** Ask's count and time each stay on one line (`white-space: nowrap`); Home's title
  wraps only after a "·"; the overlay's lines wrap after "·".

### Kept and dropped (rule 36)

- **Ask's row:** kept: name, marks, levels, reason (now the source line), price, note, Next best, time, levels/h,
  Major-eq/h. Moved: the time to the second column. New: the count column.
- **Home's Where to level:** kept: place, "to 43", time, hours to the cap, strip, Next best, "then …" line, legend,
  Ask link, How it's going. Dropped by decision: "About N min a level", and the "then" stop's short reason when it reads
  in runs. New: count, source line.
- **The overlay:** kept: NEXT heading, try tag, "then" line, the penalty, "≈ h to 50 on route". Dropped by decision:
  "next 7 min" and "N min a level" on the route.
- **Side card, Up next, token chips:** everything kept; counts added.

### Readers (one engine answer per number; the pages format it)

| Number | Owner | Shown by |
|---|---|---|
| A stop's count (low, high, source) and "≈" | the stop's `count` and `guess` (part 2, from `CrawlMatrix.For`) | Ask legs (askroute.js), Home `whereCard`, side card, Up next, overlay Next, token chips |
| A joined strip box's count | `StripBox.runsLow` / `runsHigh` (part 2's `Strip`, the one sum) | Ask's and Home's strip ticks, side card rows |
| A stop's time | the stop's `hours` (`count.minutes / 60`, else the level time) | Ask legs, Home, side card, Up next, overlay, token chips |
| Runs left at the stop on now, and their time | `NowStop.runsLeft` (part 2) | Home title, Up next, overlay Next |
| Runs done at the stop on now, "run 2 of 2" | part 4's `StopRecord` (not in part 3; see "Runs done at the stop") | part 4: Home, side card, overlay |
| The source line's words | **new in part 3:** `StopWords.Source`, reading `CrawlCount` plus one input beyond it, the stop's `byOthers` flag (far clear: "by other classes"), and `why` for PerLevel; `StopWords.Hunt` reads the stop's `hunts` { count, fromLevel, toLevel } or, when null, its `why` | Ask's `.ak`, Home sub line 1 |
| The (i) on a count | the same member's long form, reading only `CrawlCount` | Ask's count (i) |
| The overlay's Next and level-row words | `OverlayRows.Waiting` / `LevelRow` (engine, edited here) over `NowStop` | the overlay |
| A token run's one run and price | the leg's `count` (low = high = 1, or FarClear) and the chip's `extraHours` | token chips |
| The empty route's reason | an engine flag (no finished crawl of yours and no community file; part 3 names it) | Ask `.empty`, Home sub line |
| The route's total and reach | `RouteAnswer.Hours`, `ReachesTo` (as today) | every total, way cards, Plan board |

No page adds runs, subtracts "done" from a range, adds 1 to a count, or turns minutes into runs. Part 3 touches no
`RouteShape`, `RouteAnswer` or `RouteToGo`.

### Reused and new

Reused: `.askleg`, `.ak`, `.num`, `.dim`, `.muted`, `.ellip`, `.tag.try`, `.tchip`, `.empty`, `.sub`, `whereCard`
and its `o.cap` line, `runSegment`, `askSegs`, `infoTip`, `timeWords`, `staleIf`. New in app.css: the strip's run
ticks (`.leg .runtick`, with a dashed variant for the high count's extra runs), nothing else.

## Done when

Every shot is from DevSnapshots' made-up states or the demo logs (Kestrel), never real logs.

- [x] Ask: a dungeon row reads the count over "runs", "≈ time" over "time", levels/h and Major-eq/h, and "Levels a–b · counted from your N runs here at levels x–y" - seen in main-ask-route-runs.png
- [x] Ask: a range row "4 to 5", a guess row "≈ 4", a PerLevel row "—" with "no runs counted here yet · …", a hunt row "—" with no strip ticks - seen in main-ask-route-sources.png
- [x] Ask: OtherDifficulty, OneRun and FarClear rows each say "a guess from …" with counts and levels, and "· the time may be off" where it applies - seen in main-ask-route-sources.png
- [x] Ask: a token run's row reads "1" over "run", and its chip "Guk · 1 run · ≈ 38 min · +23 min to the route" - seen in main-ask-route-token.png
- [x] Ask: the strip's dungeon boxes have one tick per run of the low count and a dashed extra for the high - seen in main-ask-route-runs.png (out7; the extra is drawn dotted, seen on Home's Plane of Fear box in crop-strip-runs.png)
- [x] Ask: the count's (i) is open with "From your N finished runs at …" - seen in main-ask-route-info.png
- [x] Ask: no numbers at all reads "Finish one crawl and the route counts from it." in `.empty` under "No route yet" - seen in main-ask-route-empty.png
- [x] Ask: How you level's way cards read as today - seen in main-ask-route-runs.png
- [x] Home: Where to level's title "Place Dn · 1 run · to 43 · ≈ 12 min", the source line under it, "then Place Dn · ≈ 2 runs · to 49", no "min a level" and no "done here" - seen in main-home-where-runs.png
- [x] Home: Your time at each place's ahead rows carry their counts and "≈" hours - seen in main-home-where-runs.png
- [x] Home: Up next reads "Next: Place to 43 (1 run), then Place to 49 (≈ 2 runs)." - seen in main-home-upnext-runs.png
- [x] Home: no numbers at all reads "Finish one crawl and the route counts from it." under "No route yet at these levels" - seen in main-home-where-empty.png
- [x] Overlay: NEXT reads "Place · 1 run to 43" and "then Place · ≈ 2 runs to 49" - seen in overlay-waiting-runs.png
- [x] Overlay: between crawls, with NEXT in runs, the level row reads "≈ h to 50 on route", with no "next N min" - seen in overlay-waiting-runs.png
- [x] Overlay: during a crawl the level row reads "≈ h to 50 on route", with no "next N min" - seen in overlay-leveling-runs.png
- [x] Overlay: a hunt stop reads "hunt to 26 · ≈ 25 min" - seen in overlay-waiting-hunt.png
- [x] Plan → Leveling: the trio on now's row reads the same hours as Home's "to 50", no run total - seen in main-plan-leveling.png
- [x] A stop with a null `sourceLine`: Ask, Home and the overlay read as today (the state: a first stop with no count and no source line, `minutesPerLevel` on it) - seen in overlay-waiting-route.png and a Home shot of `StopFixtures.HomeToday`'s state (main-home-where-today.png), "About N min a level" and no counts or ticks (main-home.png reads in runs from the demo log, and overlay-waiting.png has no stop)
- [x] At 150% and 1,150 px, the longest place name is cut and its count and time are whole, on Ask and Home - seen in main-ask-route-narrow.png, main-home-where-narrow.png
- [x] While a new answer comes, the stop's count and source line are faded, not blank - seen in main-ask-route-waiting.png

## Open, for the lead and the user

1. **Kunark 51-55: closed (coordinator, 12-03).** Part 2 settled it: on Kunark's first day a new zone with no numbers
   gives no stop, no count and no hunt, as today (part 2's test `KunarkDayOneStopsKeptWithoutNumbers`). This part
   writes no new words for that state; the parent's "no runs counted for 51-55 yet" lines under "Every state" are dropped.
2. **Runs done at the stop ("1 done here", "1 more run", "Run 2 of 2") wait for part 4,** settled by the parent's
   Readers table (owner: part 4's `StopRecord`); see "Runs done at the stop". `NowStop.runsDone` isn't needed here.
   If the user wants them by 12-08, the least-wrong bound without a record is the streak (this trio's finished runs
   in a row at the place and difficulty) counting only runs started at or above the stop's first `from`, which
   still resets oddly after a ding: a question for the user, not this part.
3. **The hunt's second line.** The parent's "counted from your 3 hunts here at levels 22–27" has no source:
   part 2 sends no count on a hunt and reads its `why`. This spec prints the `why`; the parent's words wait for a hunt
   count, if one is ever built.
4. **Token chips' count.** Part 2 names `count` on legs, not on `token.chips`. The chip's "1 run · ≈ 38 min" needs
   the token leg's `count` and `hours` on the chip (or a key to its leg); otherwise the page would match chips to
   legs. *Recommend:* the chip carries them.
5. **The empty route's reason** ("finish one crawl and the route counts from it") is true only with no finished
   crawl of yours and no community file. Today's empty words stay otherwise; the engine names the flag.
6. **FarClear's place:** written as "here" (the same place as the stop). If part 2's far clear can come from another
   place, its words are rule 38's "a guess from your crawls at other places near level 44".

## After part 2 merges
Names fixed by part 2 (coordinator, 12-03): token chips carry `count` and `hours` equal to their leg's; a hunt stop carries `hunts` { count, fromLevel, toLevel } (null elsewhere), its line "counted from your N hunts here at levels A-B", else its `why`; the far clear is always this place, its words "a guess from one D4 run here at level 32", "by other classes" from `byOthers`.
- [x] `CrawlSource.FarClear`: add the enum value (part 2's), then its one case in `StopWords.Source` (`FarClearReadsAGuessFromOneRunByOtherClasses` is skipped until then).
- [x] Delivery of the words: the pages only print them, so each leg, strip box and `NowStop` needs a field carrying `StopWords` output; part 2's records don't name one (asked in the hand-back).

- After part 2 merges, this branch sets `sourceLine`/`countInfo` by calling `StopWords`, touching only the lines that set those two fields in part 2's files; the lead is told those lines first.

**Decision (12-03, part 3 engine pass): the words are worked out on the record.** `RouteStop.SourceLine`/`CountInfo`, `StripBox.SourceLine` and `NowStop.SourceLine` are get-only properties calling `StopWords` over the record's own fields (`Count`, `ByOthers`, `Hunt`, `Hunts`, `Why`). Why: one owner, so Ask, Home, the token chip and the overlay read the same words, and no page projection (`RoutePage`, `TrackerService.Route`) changes. Turned down: setting the two fields in each projection (four places to keep equal). Where a record lacks a field the words need, they fall back to its why: `StripBox` has no `Hunts` and `NowStop`'s why is the short one. `StopWords.Runs`/`Time` are the one engine form of a count and a time for the overlay; the pages keep their own `runsOf`/`timeWords` formatting.

## Progress (engineer hand-back, 12-03)
Done: stand-in fixtures (`StopFixtures.cs`), Ask rows/count column/chips/(i)/strip ticks, Home title/source line/then line/side card/Up next, each follows `sourceLine` (null keeps today's words). Tests: `StopsReadInRunsPageTests`. Left: overlay (`OverlayRows` over `NowStop`, needs part 2), the empty-route words (needs an engine flag name), screenshots, the (i) click test, release note flags, code-map line.

## For the architect (condition 4: the words member reads only the engine's answer)
`StopWords.Source` takes the `CrawlCount` plus the stop's `byOthers` flag as a plain bool (and `why` for PerLevel). Why: the
words still come only from the engine's answer and nothing is worked out a second time. Turned down: carrying `byOthers`
inside `CrawlCount`, which would change part 1's shape (`crawl-matrix.md` "Decisions"). Rule on it in one line.

### Progress, 12-03 later (part 2's names, and the small job)
Part 2 names: `runsLeft` is a whole `CrawlCount` (low, high, minutes) on `NowStop` and on StripBox's first box only; `route.noCrawls` (bool) is on the route answer. The fixture already had `runsLeft` in that shape.
Done: (a) Ask's `.empty` and Home's sub line read "No route yet: finish one crawl and the route counts from it." when `route.noCrawls` (the overlay's no-Next waits for `NowStop`); (b) the strip's run ticks are counted by a new `(ticks)` reading in the page harness, `PageRun.Ticks(id)`; (c) the count's (i) opens: the old test's click scrolled `#main`, and a scroll closes an (i) (core.js) as for a player, so the test scrolls to the row first. The page was right.

### Progress, 12-03 (part 3 pages pass)
Done: page tests run on the real route's places (Home tests now read Kedge Keep then Ruins of Old Guk; `StopFixtures.HomeToday` nulls `sourceLine` for "today's words"); overlay level row gets `hunt` from `s.Current?.OpenWorld`; shots added in DevSnapshots (`RunsDemo.cs`: ask-route-runs/token/info/sources/empty/waiting/narrow, home-where-runs/upnext-runs/empty/narrow, overlay waiting-runs/waiting-hunt/leveling-runs). Home shots need `EQLPATHFINDER_PREVIEW_BAND=<band.json>` (a test's made-up bandHome) because a hand-made log has no relevel. Shots all opened and ticked (12-03, second pass); code-map line added.

## Reviews

- architect: two rounds (12-03): round 1 must fix A1 (runs left worked out three ways), A2 (a joined box lost its count and ticks), A3 (a false (i) on a per-level stop), should fix A4, A5, all fixed; round 2 closed them (`RouteAnswer.RunsLeftNow` and `CrawlCount.Guess` the one owners) and found the overlay level-row change a no-op (`OnRoute` is already true whenever `Ahead` is set): removed, the spec says why; its should fixes (a Home fixture whose runs left differ from its count, a narrower part 2 regex, a hunt-first and a fall-back-to-count test) done in 5b563dbe. `StopWords.Long` on a Shared count went to docs/debt.md.
- designer: two rounds (12-03): round 1 found 2 must fix (Home mixed two states; the overlay between crawls read 'next 7 min', a demo snapshot without `OnRoute`) and should fixes D3–D6, fixed but D5 (on main, to docs/debt.md); round 2 confirmed them closed and found 3 should fix (the extra tick unlike the others, the overlay and side-card fixtures disagreeing with Home), fixed in 9ae2e5e4 and seen in out7. Two ideas and Home's 'No route yet' line went to docs/debt.md.
