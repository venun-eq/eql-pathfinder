# The model: one answer per shown number, and who reads it

Engineering rule 14 (11-25): the engine holds one answer per question, and every page is a view of it. This page maps
each answer players see to where the engine works it out, every other place that works it out again or sums it, the
views that show it, and whether they can differ today. Then the shape every answer moves to, and the order they move in.

How each number is worked out (its formula, its sample, the test with a hand value) is [calculations.md](calculations.md),
not here. What's owed is [debt.md](debt.md) (cited as "debt: <first words>"); the older audits are
[calc-audit](specs/calc-audit.md) (one formula per quantity, rule 8), [one-rate](specs/one-rate.md) (rates, built) and
[current-loadout](specs/current-loadout.md) (the loadout on, rule 12, built). Checked against the code on 11-25; the
branch that moves an answer checks its row again first.

**Can differ:** **yes** = reported or seen on real data; **can** = two computations from different inputs, no report
yet; **no** = one computation that every view reads.

## The map

### The route ahead (legs, token stops, hours, T5-eq, moves, projection)

| Answer | Engine | Also worked out at | Views | Can differ |
|---|---|---|---|---|
| Route in force (beta) | `RouteAnswers.RouteFor(RouteInputs)` (RouteAnswer.cs), pure; `TrackerService.RouteInputsFor` (TrackerService.Route.cs) is the one builder (Ask's level, `TrioRankAt` XP by level, `DefaultFarmRate`, cells with this relevel's crawls, the farmed difficulties, token, travel) and `RouteAnswerFor` the one cache (`_routes`, by `RouteInputs.Key`) | none | Ask (`RoutePage.Of`) | Home and the overlay still re-solve: route-one-answer part 2 |
| The three cards | `RouteInForce`'s `three`: each choice shaped with no token search | the route below it is shaped again with the token | Ask's cards | **yes**: #31 (9.3 h · 432 before a pick, 9.5 h · 403 after) |
| "Fastest from here" | `RoutePrefs.FromHere` (one entry for each relevel, its `TrioKey@Reincarnated` key and the word; the word `fastest` or `mostMotes` and the level the run began at (null in 11-29's entries); saved by the `routeFromHere` setting, ended by `routeFromHereEnd`; an older `FastestFor` still reads for the relevel it names): `TrackerService.RouteInputsFor` reads the relevel on's entry as the choice in force, and the page data's `route` carries it as `fromHere { choice, level, words }` beside `savedChoice` and `savedName` | — | Ask, Home, the overlay | no: one answer |
| Off-beta route (Ask, Home's `home`) | `Ask.Chain` (Ask.cs) via `AskPage` (`fast`, `withMotes`, per side) | `NextRanking.Leveling` runs `Ask.Chain` again (level to level+6) for the overlay's Next; `JourneyRace.For` takes `home.Route` minutes and T5 for Home's Next line | Ask off the beta, Home's Next line (`journeyRaces.next`), the overlay's between-crawls Next | **yes** in the beta (#33: Home's Next line is Chain's, the rest is the shaped route); debt: "a place at a level" has two formulas; debt: by motes, the route's first place goes to the front |
| Leg rates (levels/h, T5-eq/h) | none: the leg carries hours, T5 and levels | `askroute.js` `routeAnswer` (`levelsPlayed / hours`, `t5 / hours`) | Ask's leg cells | **can**; debt: `askroute.js` `routeAnswer` still works out |
| Strip boxes, projection | `RouteAnswer.Strip`, `Curve`; `Ahead(activeHours)` moves the curve to the relevel's hours (`bandHome.toGo`) | `Journeys` `Projection` for the off-beta race | Home's strip and race chart, the Next line's boxes | no on the beta |
| Cards' differences | none | `askroute.js` (`most.hours - c.hours`, `most.t5 - c.t5`), token chips' `sum` of `extraHours` | Ask's cards, token card | **can** |
| Switch-table tags | `RouteInForce` `tags` by `highTo` | — | Ask | **yes**: debt: `RouteInForce` still tags the switch table's rows |

### The level and the time to go

| Answer | Engine | Also worked out at | Views | Can differ |
|---|---|---|---|---|
| Level now | `Journey.Level` (floor of `ReachedLevel`: visits, the loadout's level and the curve, the furthest known), set by `TrackerService.WithLoadoutLevel` (TrackerService.Level.cs) on the relevel the loadout plays; `TrackerService.LevelNow()` is Ask's and the route's start | none: `EngineState.Level` (the loadout's) still decides Home's mode and what is open | Home's hero, Splits, race (`race.now.level`), Up next, the overlay, Ask's level answer, Campaign's row, Roster | no (level-one-answer) |
| Level 50's bar (one-xp-model) | `Tracker` keeps each class's bar in `ClassXp`; `PlaceInLevel()` (the trio's lowest) fills `CapFill.Bar`, `Full`, `Estimated`, `Floor`. `ClassXp.Floor` is true when the ding was before the log ("at least"); `ClassXp.From` is where it began. Both live in the checkpoint's JSON | none: Home's card no longer sums History's rows | Home's cap card and strip, the overlay's level row (`levelPercent`) | no (`OwnedFactsAgreeTests` "level 50's bar") |
| Time to go, off the routes beta | `Journeys` (`EtaHours`, `EtaTo`, from finished relevels' hours per level from `LevelNow`) | — | Home's hero, race "+≈", Up next, Campaign rows (`Campaign.cs` `EtaHours`), Planner advice, overlay header, CLI | no: one answer |
| Time to go, beta | `RouteAnswer.Ahead` (`bandHome.toGo.hours`); `TrackerService.WithHomesTimeToGo` puts it on the open relevel's `EtaHours`/`EtaTo` | — | Home's hero and Up next, the relevel's own row, race "+≈", Campaign's row, the overlay header, the Next line (`JourneyRace.For`), the overlay's Next (`TrackerOptions.Route`) | no: one answer (#31-#33, level-one-answer) |

### XP to level (the penalty)

| Answer | Engine | Also worked out at | Views | Can differ |
|---|---|---|---|---|
| Rank at a level, XP to level | `Roster.TrioRank` (below the first cap, `since` for a relevel) and `TrioRankAt` (by level) → `Planner.XpMultiplier` (`EngineState.XpAt`) | `Journey.Rank` and `PlayFacts.RankAt`, the page data's `trioRank`, Ask's rank and Campaign's run rank all read it; `race.js` `xpOf` indexes `xpByRank` by a rank the engine gave | Home's XP chip, Ask's penalty line, race, Campaign's XP column, overlay header | **no** (penalty-one-answer) |

### Relevels and members (relevel-model)

| Answer | Engine | Also worked out at | Views | Can differ |
|---|---|---|---|---|
| A relevel: one trio's unbroken leveling, its climbers, hours, penalty and key | `TrioRelevels.Of` (Analysis/TrioRelevels.cs, one pure pass over `PlayFacts.Pairs`, the roster's times and `o.CapOn`); `TrackerService.TrioRelevels()` keeps it under `Journeys()`'s key | `Journeys.Build` (one relevel per reincarnation) and `Relevels.Of` still feed every page until History (branch 3), Home and Campaign (branch 4) read this | none yet | **can**: until those branches move |
| Each class's and race's level now, rank, `Sure`, last reincarnation, the trio it last earned on | `TrioRelevels.Members` (the same pass; `TrackerService.TrioMembers()`) | `Roster` ranks and `Incarnation.Level` | none yet | **no** |
| A reincarnation counted from two /who's (none written past 3/3) | `Tracker` (the burst) marks it `Incarnation.Unannounced`; `Roster.Effective` and `TrioRank` read the count | `SharePayload` leaves it out of `SharedReincarnation` and `Seq` | Home's XP chip, Campaign's reincarnations made | **no** |

### Pace, usual and verdict

| Answer | Engine | Also worked out at | Views | Can differ |
|---|---|---|---|---|
| A place at a level (yours and shared) | `RouteModel.OwnWeight` (n ÷ (n + min(pool, 3))), read by `RouteModel.Blend` and `Ask.Chain` | none | Home band verdict and route (beta), Ask's route off the beta | **no** ([one-relevel-number](specs/one-relevel-number.md)) |
| Relevel against your usual (beta) | `BandCompare.Judge` | — (its usual leaves this relevel out, by design: it stays its own answer) | Home's verdict, Splits | **no** |
| Kill-speed usual and word | `RunPace.For`, `KillSpeeds.Word` (PaceNumbers.cs) | the relevel line's ±15% against a run's ±18% | History, overlay, Home | **can**: queue verdict-bands |
| Farming usual and band | `FarmPace.For` / `ForStop` | — | History, overlay, Home | **no** ([one-usual](specs/one-usual.md)) |
| Which overlay rows show | `OverlayRows.Plan` (Live/OverlayRows.cs: both cards' rows, `Levels` the levels/h verdict, `Penalty`, `Eta`, `NextHeading`) | — | overlay | **no** ([overlay-rows](specs/overlay-rows.md)) |
| Levels/h falls a level | `Ask.Falls` (played minutes) | `ask.js` filters runs again (`c.minutes >= 5`, `mine.length >= 3`) | Ask | **can**; debt: `Analysis/Ask.cs` (`Falls`) |

### Rates, T5-eq, kill speed, XP per kill

| Answer | Engine | Also worked out at | Views | Can differ |
|---|---|---|---|---|
| Active time, rates, T5-eq | `ActiveTime.Minutes`, `Rates.Has/PerHour/PerMinute/PerSecond`, `Valuation.T5` | `CommunityBuilder.Recompute` (reward no ding sized counts 0); a 49→50 visit's Lv/h stops at the ding in `VisitStats` only, not in `LevelingSegment.From`, `Journeys`, `CommunityBuilder` | every page, overlay, community job | **can**: debt (at-cap-levels, both lines) |
| XP per kill ("Both") | `Rates.XpPerKill` | `Ask.Versus.PerKillGap` divides by every kill | Ask | **can**: queue ask-xp-per-kill |
| D0 return rule | `Tracker.AsInstance` (`<` 10 min) | `FightTracker.OnZone` (`<=`) | overlay, meter | **can**: queue d0-return-rule |

### Sums on pages (tiles, race, Campaign)

| Answer | Engine | Also worked out at | Views | Can differ |
|---|---|---|---|---|
| Crawls' tiles | none | `crawls.js` (`sum`, `tileRate`) over the filtered rows | History → Crawls | **can**: debt: `crawls.js`, `loot.js`, `race.js` (`relevelStops`); [tile-sums-in-engine](specs/tile-sums-in-engine.md) |
| Loot's tiles | none | `loot.js` (kills, rated hours, per-tier T5, chest, above T5) | Loot | **can**, same line |
| A relevel's stops | `Journey` legs | `race.js` `relevelStops` (`add`, scaling) | Relevels, Home | **can**, same line |
| Race's page "if"s, splits gold | `JourneyRace` | `home.js` `relevelHero` "even" (`< 1/60`), `race.js` `xpNote`, gold cell, `hoursAt` interpolation | Home, Relevels | **can**: debt (journey-race-in-engine) |
| Campaign's rank counts | `Campaign.Evaluate` | `campaign.js` (`have`/`want`, "N of M ranks"), `campNums`, `campcombos.js` `comboExample` | Campaign | **can**: queue campaign-engine-shape; debt (campaign-combos-example) |

### The loadout on

| Answer | Engine | Also worked out at | Views | Can differ |
|---|---|---|---|---|
| Trio, race, slot, how known | `EngineState.LoadoutOn`, `HomeState.Of` ([current-loadout](specs/current-loadout.md), built) | the open relevel's `Journey.Trio` is what Home's relevel cards read | Home, overlay, meter, title bar, Ask | **no** for the loadout; its level is the level row above |

## One test for every fact (owned-facts-agree)

`OwnedFactsAgreeTests` builds three made-up evenings (`Evening1`: a Reward Chest crawl, a token round, a swap and a fight; `Evening2`: Kunark's first night; `Evening3`: a reincarnation and crawls before the first /who) through the tracker, `BuildSnapshot` and `PageData.Build`, and for each **fact** reads every place that shows or uses it and compares the exact values. A spec that adds or changes an answer in the map above adds its fact there: one `new Fact(name, On.One|Two|Three, e => [e.At("d:<path in the page data>"), e.At("s:<path in the overlay's snapshot>"), ...])` in `Facts`, with a reader for each row of "Views". `d:snapshot.*` is the `s:` snapshot itself (`PageData.Build` embeds it), not a second reader: a fact needs two independent readers. To read the engine directly, add `new Reading("TrioRelevels.Trio", ...)` computed from `e.Relevels` (or another call on the tracker, made inside `Build`'s one query). A reader that shows nothing is skipped; at least two must show it. A fact that disagrees today goes in `Known`, keyed on the **reader** expected to differ (`(evening, fact, reader's Where)`) with the row that fixes it (or "found by owned-facts-agree, unowned"): every other reader of the fact must still agree, so a new disagreement among them fails; the test fails when the listed reader starts to agree, and removing the entry is that row's last step. Page scripts can be run over the same data (`PageStep.Send(e.Data)`, `HomesScriptDrawsKunarksFirstNightFromTheEnginesOwnData`).

## The shape

What route-one-answer proves first, and every later answer follows.

1. **One inputs record per answer.** `RouteInputs` holds everything a route reads: the trio key, the level from (one
   accessor, the loadout's level; level-one-answer makes it the level answer), the cap, XP to level by level, the cells'
   revision (your places' and the community file's), the farm rate, the choice and pins as saved, finished relevels'
   shapes, the token's places and runs still needed, minutes a move. It is built in one place in `TrackerService`.
   Its `Key` is made from its fields, never by hand, so a field added is a field keyed.
2. **One pure function.** `RouteAnswer RouteFor(RouteInputs)` in the engine, the only caller of `RouteModel.Shape`/`Solve`
   for a route someone sees. It returns everything a view draws: legs with their levels/h and T5-eq/h, runs, token fits
   and the token's cost line, hours, T5-eq, moves, the strip's boxes, projection points, no-hours levels, shared levels,
   words. A number a view needs and the answer lacks is added to the answer.
3. **Cached by its key, read by reference.** `TrackerService` keeps the answer by `inputs.Key` (with a revision of the
   cells, not the clock's hour: queue live-cache-keys). Ask's route, its cards (each choice is a `RouteFor` of the same
   inputs with that choice), Home's `bandHome` route, Home's Next line, Up next and the overlay read that object.
4. **Page data is built only from answers.** `PageData.Build` copies fields out of the answers; it computes nothing.
5. **Page scripts draw.** They choose which fields to show, format and lay out. No arithmetic on a page-data number
   other than formatting (rounding, units), no `reduce`, no re-solve, no kept copy; a choice that changes the route
   (Fastest from here) is an input, so every view follows it.
6. **One test per answer:** every surface that shows it reads the same value, from the same inputs.

What route-one-answer's spec must follow:
- `RouteInForce` and `BandHomeFor.Plan` become callers of `RouteFor`; Home's verdict (`BandCompare.Judge`) keeps its own
  model of your usual, by design, and stops supplying the route.
- One level from, one XP-by-level, one farm rate, one set of cells for both. Today they differ on all four (the route
  rows above); the spec says which each takes and why.
- Fastest from here becomes an input (queue: architect first, risky if it's stored).
- The cards and their token line, the leg rates, `sameInARow`, `bandProjection`, `bandRoute`'s pick and askroute.js's
  differences move into `RouteAnswer`.
- Off the beta, `Ask.Chain` stays for Ask and the overlay's Next until the beta comes off; the spec lists what's deleted
  then (queue note). The test is `RouteOneAnswerTests.UsedRouteReadsTheSameEverywhere`.
- Leave the level and time-to-go views (hero, race, Campaign, overlay ETA) to level-one-answer, but take the route's
  level from one accessor it can take over.

## The order

Worst reported drift first. Rows already in the queue keep their names.

| # | Row | Answer | Why here | Tier, budget |
|---|---|---|---|---|
| 1 | route-one-answer | The route ahead | #31-#33, P1; builds the shape | standard, 350-450k (in the queue) |
| 2 | level-one-answer | Level now, time to go | hero 32 against 30 (debt); overlay and Campaign's time to go is a second model | standard, 300k |
| 3 | penalty-one-answer | Rank at a level, XP to level | Ask's self-contradicting penalty line (debt); four rank formulas | small, 150k |
| 4 | place-one-answer | A place at a level | two blends; off the beta Ask and the overlay's Next still solve with `Ask.Chain` | standard, 300k |
| 5 | overlay-rows | Which overlay rows show | decided twice, differ on a missing `FarmPace` | small, 120k (in the queue) |
| 6 | verdict-bands | Kill-speed word | ±15% against ±18% | small, 150k (in the queue) |
| 7 | at-cap-same-math | Lv/h to the ding, reward estimate | the app and the community numbers count a 49→50 crawl differently; Community/ makes it risky | risky, 300k est. |
| 8 | page-logic-to-engine | Tile sums, relevel stops, race and Campaign page sums, `Falls`' runs | no report; page tests reach only part | standard, 400k (in the queue) |
| 9 | ask-xp-per-kill, d0-return-rule | XP per kill, the D0 return | rule 8 copies, in the queue | as queued |
| — | model-gate | the guard (below) | built: tools/modelcheck.mjs, 111 seeded sites | done |

## The gate (model-gate)

- **Page scripts and the overlay's C#: built (`tools/modelcheck.mjs`, a step of `tools/check.ps1`).** It reads every
  `web/js` script and `OverlayWindow.xaml.cs`, `MeterWindow.cs`, `MeterBar.cs` and `OverlayChrome.cs`, line by line, with
  strings and comments blanked, and calls a line a site when it has `.reduce(`, `.filter(..).length`, `Date.now()`, a
  `Math.min/max` over rows (a spread or `.map`) or a comparison of a number with a literal other than 0 and 1 (a
  threshold: `ks >= 0.85`, after a name, a field or a `)`, and with the number on the left too); in C#, a LINQ pass (`.Sum( .Where( .Max( .Count( ...`), `Rates.Early`/`MinKills`, `is > N` or the same comparison.
  **Layout is told apart by the line:** one whose code ends in a `// layout` comment (in a string it means nothing), or that sets a style, a size or a position (px, %,
  width, height, innerWidth, clientX, ctx., Rect, GridLength ...), is never a site. A scale or a loop bound that the
  words don't catch goes on the list as layout, or gets the marker.
  **The list** is `tools/modelcheck.allow`: one line per site, `file :: text from the line :: why`, no line numbers.
  A site not on it fails the check; a line whose site is gone fails it too, so the list only shrinks. Removing a line
  is the work: move the number to the engine, show it, delete the line. Whoever adds a site adds its engine answer
  first. A file it can't read fails closed, and `check.ps1` runs it on copies with a new sum, count, clock, threshold,
  max, overlay LINQ pass, a stale list line, an unreadable script, a template left open and a comment-looking line inside one, which must each fail. A template or string still open at the end of a script fails too.
  **Refresh** (after a change that moves many lines, such as a view taking its number from the engine): `node tools/modelcheck.mjs --write` rewrites the list from the code, keeping the reason of every line that still matches and writing `TODO` for a new site; a `TODO` fails the check until a reason replaces it. (`--print` shows the same without writing. It is not `--print > modelcheck.allow`: the shell empties the file before the tool can read it.)
- **Engine:** the compiler enforces it: `RouteModel`, `RouteShape`, `NextRanking`, `BandCompare` and `Ask.Chain` are `internal`, so the App, overlay and CLI can't call them (`SolversAreInternalTests` fails if one turns public). Views read `RouteAnswers.RouteFor`. There is no caller list. Routes-explore's fifth strategy lives inside the engine.
- Paths: `tools/check.ps1` and a new `tools/*.mjs` aren't on `Test-NeedsDecision`'s list, so standard; the architect
  reviews it with the pipeline's three questions (docs/engineering.md).
