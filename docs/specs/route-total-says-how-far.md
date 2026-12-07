# A route's time says how far it reaches

## Why

When the route has numbers for only some of the levels ahead, its time covers only those, but Home, Ask and See the world
show it as the whole way to the cap. Seen with one character at 24, one finished Ruins of Old Guk D1 clear and no community
numbers:

- Before: Home "≈ 8 min to 50 on your route"; Ask "D1 all the way · 8 min · 0 Major-eq" on every way; See the world "8 min · 0 Major-eq".
- After: each names the level the minutes reach, "≈ 8 min to 25 on your route", and Ask's ways and See the world say the same
  (the words are the designer's). kunark-card-level-between did this for Home's Kunark card only.

## Players

Anyone whose levels ahead have no numbers, theirs or the community's: a new player with no community numbers in the app,
and everyone at Kunark's launch, where 51 to 55 have none until players share them.

## What the player sees

One rule on every page: **a time names the level it reaches, and the levels it leaves out are named once, as "no hours
yet for A–B".** These are the words Home's Kunark card already uses ("≈ 40 min to 52 · no hours yet for 52–55", and
the next release note's "the card says 'to 52'"), so the 1–50 pages and the Kunark card read alike. Where the hours
reach the end (the cap on Home, the asked "to" on Ask), every line reads as it does today: nothing is added.

No layout changes, so no mock-up: each place keeps its card and adds at most one short line in a style it already has.

**Kunark's first week first.** A trio at 50 on day one, nobody with numbers at 50–55: the route has no stretch, so there
are no hours, and the Kunark card keeps "5 levels to go (i)" (unchanged). A few days in, players who share have 50 → 51
and 51 → 52: the card reads "≈ 40 min to 52 · no hours yet for 52–55 (i)" (unchanged, kunark-card-level-between), and
now the relevel rows, How it's going and Plan read "to 52" with it instead of "to go" or "to 55" (below). A trio at 51
whose next level has no numbers, though a later one has: no time at all, "4 levels to go" (edge cases).

**Home, Leveling card** (the hero's right column, under "24 / 50"), the player's case:
- Before: "**≈ 8 min to 50** on your route".
- After: "**≈ 8 min to 25** on your route", and under it, dim 12px, "no hours yet for 25–50". The second line is the one
  Where to level already draws under its hours (`whereCard`'s `o.cap` line in home.js): reuse its markup.

**Home, Where to level (beta, a relevel not played yet):** "**≈ 8 min to 50** (i)" becomes "**≈ 8 min to 25** (i)", with
"no hours yet for 25–50" under it: pass the level as `cap` to `whereCard`, which draws that line already.

**Home, relevel rows, How it's going and Plan's run rows** (they read the journey's `etaTo`, from the Now answer):
- Before: "24 → 50 in about 0.1 active hours"; "≈ 8 min to go"; "≈ 0.1 h to go".
- After: "24 → 25 in about 0.1 active hours"; "≈ 8 min to 25"; "≈ 0.1 h to 25".
- `etaWords` (race.js) says "to {etaTo}" whenever `etaTo` is below the cap, not only past 50; the row's "→" end takes
  `etaTo` as well. With `etaTo` at the cap, "to go" stays.

**Ask, How you level** (each way's card: Fastest, Balanced, Most motes, Like you play, See the world):
- Before: "Fastest / D1 all the way / **8 min · 0 Major-eq**".
- After: "Fastest / D1 to 25 / **8 min · 0 Major-eq**", and under the big line, in the card's `.ak` style,
  "to 25 · no hours yet for 25–50".
- The big line keeps its numbers and size (rule 26): a card is 220px at its narrowest, and "12.4 h to 49 · 1,240
  Major-eq" at 18px would wrap. The small line under it covers both numbers, the Major-eq too, which a "to 25" inside
  the big line would not.
- Each card reads its own `reachesTo` (a way that keeps D4 can stop earlier than Fastest). It's compared with the
  route's own end, the "to" in "Your route from 24 to 50", not the cap: a player who asked for 24 to 40 and has numbers
  all the way sees no extra line.
- The way's words: "all the way" only when the hours reach the route's end. Short of it, "all the way" becomes "to
  {reachesTo}": "D1 to 25", "D4 to 25", "D0–D2 to 25". Words that already name levels ("D4 to 30, then D1") stay, and
  the line under the numbers says where they stop. (`RouteShape.RouteWords` reads only levels with numbers, so it
  takes the reach, not the asked end, as its last level.)
- A card whose way has no levels with numbers at all keeps today's look; this change doesn't touch it.

**States**
- *Nothing yet* (no numbers for any level ahead): no time line anywhere, as today. Never "≈ under 1 min to 24".
- *Too little* (numbers for some levels): the words above. This is the state this change is for: a new player with
  one crawl, a player offline with no community numbers, and everyone in Kunark's first week.
- *Plenty* (numbers all the way): every line exactly as today.
- *Waiting:* Ask's cards fade while a new answer comes, as now; the small line fades with its card.
- *Wrong* (offline, no community numbers): same as Too little. "No hours yet" stays true whatever the cause, so it
  never says nobody has played those levels.
- *The window:* "no hours yet for 25–50" stays on one line (`white-space: nowrap`, as the Kunark card's). The card line
  wraps after "·" at the narrowest card width.

Reused: `.ak`, `.dim`, `.gold`, `.num`, `whereCard`'s "no hours yet" line, `infoTip("bandToGo")` (its words already say
"Levels nobody has numbers for are left out and named"). New: nothing in app.css.

## Done when

- [x] The route's hours reach the level after the last one with numbers (25 here): `RouteTotalSaysHowFarTests.TheRoutesHoursReachTheLevelAfterTheLastOneWithNumbers` (a guard: passes today).
- [x] Home's hours to go name that level, never the cap: `RouteTotalSaysHowFarTests.HomesHoursToGoNameTheLevelTheyReachNotTheCap` (fails today: 50).
- [x] Ask's ways each carry the level their hours reach, from their own answer: `RouteTotalSaysHowFarTests.AsksWaysEachCarryTheLevelTheirHoursReach` (fails today: null).
- [x] See the world carries its own level too (`world.reachesTo`), and the way's words say "D1 to 25", not "D1 all the way", when the hours stop short (a test each).
- [x] With no time to a level above the one the player is at (the first level ahead has no numbers), the Now answer has no hours (a test).
- [x] Home's Leveling card reads "≈ 8 min to 25 on your route" with "no hours yet for 25–50" under it - seen in main-home-route-short.png.
- [x] Where to level (beta, a relevel not played yet) reads "≈ 8 min to 25" with "no hours yet for 25–50" under it - seen in main-home-where-route-short.png.
- [x] The relevel row reads "24 → 25 in about …" and How it's going "≈ 8 min to 25" - seen in main-home-route-short.png.
- [x] Each of Ask's way cards and See the world's reads "D1 to 25", its time and Major-eq unchanged in size, and "to 25 · no hours yet for 25–50" under them - seen in main-ask-route-short.png.
- [x] Plan's run row for that relevel reads "≈ 0.1 h to 25" - seen in main-plan-route-short.png.
- [x] With numbers all the way, Home and Ask read as they do today, with no extra line - seen in the existing main-home.png and main-ask-route-*.png.
- [x] Kunark, numbers to 52: the card's "≈ … to 52 · no hours yet for 52–55" and the relevel row's "to 52" agree - seen in main-home-kunark-route-short.png.

The `*-route-short` shots are new scripted shots in DevSnapshots.cs: the player's case (a trio at 24, one Ruins of Old
Guk D1 clear, no community numbers) and, for Kunark, a trio at 50 with numbers at 50–52 only.

- [x] Guard: a route whose numbers reach the cap reads exactly as today on every page this change touches ("D1 all the way", "to 50", the same hours): `NumbersAllTheWayReadAsTheyDidWithTheEndAsTheLevel` and the unchanged main-home and main-ask-route renders.
- [x] etaWords, Plan's run rows and `RouteShape.RouteWords` say "to 25" below the cap (`EtaWordsNameTheLevelWheneverItIsBelowTheCap`, `SeeTheWorldAndTheWaysWordsSayWhereTheHoursStop`); minutes past a gap never count (`MinutesFromPastAGapNeverCountToTheLevelTheHoursReach`).

## Edge cases

- A route with numbers all the way: the level is the cap, and every line reads as it does today.
- A gap in the middle (numbers at 24 and 30 only): the hours stop at the first gap (`RouteAnswer.ReachesTo`), as Kunark's card already does.
- The ways can reach different levels (a way that keeps D4 may have fewer levels with numbers): each carries its own.
- The journey's `EtaTo` comes from the Now answer: the overlay and the relevel rows read the same level.
- "D1 all the way" for one level of 26: it reads "D1 to 25" (What the player sees, Ask).
- The first level ahead has no numbers, a later one has (at 51, numbers only at 52 → 53): the hours reach no level
  above the player's, so there is no time line, never "≈ under 1 min to 51". Home keeps "4 levels to go" past 50
  and shows nothing below it, as with no numbers at all.
- A gap in the middle: the minutes shown are only those to `ReachesTo`. Minutes from levels past the gap (30 → 31
  above) are never added into "to 25".

## Not doing

- Filling the levels with no numbers by a guess: they stay "no hours yet".

## Where

- `src/EqlPathfinder.Engine/Analysis/NowAnswer.cs` (`HoursTo` is `i.Cap`), `src/EqlPathfinder.Engine/Pages/RoutePage.cs` (choices and world have no `reachesTo`).
- `src/EqlPathfinder.App/web/js/home.js` (the "to go on your route" line, `levelingHero`'s beta `whereCard` call, the relevel row's "→" end), `askroute.js` (`routeCards`: the ways' lines), `race.js` (`etaWords`, read by Home and campaign.js's run rows).
- `src/EqlPathfinder.Engine/Analysis/RouteShape.cs` (`RouteWords`: "to {reachesTo}" in place of "all the way" when the hours stop short).
- Left as it is: the public card's "≈ … to 50 by Ask's route, for 1 of 26 levels" already says how much it covers, and the Other switch levels table (it shows from two rows, which a route this short doesn't have).

Readers: `RouteAnswer.ReachesTo` owns the level; NowAnswer.HoursTo, the page data's `now.reachesTo`, Journey.EtaTo,
RouteToGo.ReachesTo, RoutePage's choices and world, Home's line, Ask's ways and See the world read it.

## Reviews

- designer: first review 1 must fix (Up next row 1 read "24 → 50") and 3 should fixes (Plan's line, relevel hero's no-hours line, the Ask shot's half-patched state); second review 1 must fix (moves line past the reach) and 1 should fix (minutes under an hour). All fixed; the r11 renders show them, and the guards read as today.
- architect: first review 3 must fixes (two owners of ReachesTo, Like's full hours, "under 1 min" on a first-level gap) and 3 should fixes (Now's reach, Major-eq and comparisons past the gap, travel past the gap), all fixed with tests; second review 1 must fix (a level a token run crosses counted as a gap), fixed. Third review (12-02), no must fix. A level a run crosses is no longer a gap, so the hours count whole runs up to the reach (RunShareBelow removed), and the test fails on the old code. The moves line and its minutes use MovesReaching/TravelHoursReaching, the same rule HoursReaching uses, in RoutePage and RouteAnswer.

### Findings to act on (first reviews, 12-02, at 9784b923)

The user's decision (12-02): fix all ten, then review again. Row 76 (token-run-whole-crawl) lands first; merge it before the last review.

Architect, must fix:
1. Two owners of one fact: `RouteAnswer.ReachesTo` (RouteAnswer.cs:96) and `ShapedRoute.ReachesTo(int)` (RouteShape.cs:159). Make `RouteAnswer.ReachesTo => Route.ReachesTo(To)`.
2. Like you play shows full hours: `RouteCards.Of` builds `RouteLike(like.Card.Hours, …)`, RoutePage sends `hours = l.Hours`. Use `like.Card.HoursReaching(like.To)`; add Like to the `MinutesFromPastAGapNeverCount…` test.
3. First level ahead has no numbers but a later one has: `HoursReaching` returns only `TravelHours`, so the cards read "under 1 min" and askroute's `c.reachesTo > v.from` hides the line. RoutePage sends `hours: null` when `ReachesTo <= From`; routeCards draws "no hours yet for {from}–{to}".

Designer, must fix:
4. Home (beta) Up next row 1 reads "24 → 50 in ≈ 4.4 active hours" beside "≈ 8 min to 25" (r8 main-home-where-route-short.png). home.js:685 takes the end only from `j.etaTo`; the `band` branch should take `bandRoute(b).reachesTo`/`route.reachesTo`, and the `isNow && !j && r.now.hours` branch `r.now.reachesTo`. The Where shot also sets the plan band's `toGo` (hours, reachesTo 25).

Architect, should fix:
5. NowPage (TrackerService.Route.cs:29): `reachesTo = now.Route?.ReachesTo` becomes `now.HoursTo`, so Now with no hours draws nothing (today it draws "no hours yet for 24–50" under an empty slot). Test it.
6. Ask's Major-eq and comparisons count past the gap: `t5 = Card.T5`, `world.t5`, `Less()`, `VsWords`, Like's "+N over Fastest" use the full card. Add `ShapedRoute.T5Reaching` and have all of these read the reached values.
7. `HoursReaching` keeps all of `TravelHours`: count only moves that start below the reach. Test with two places. After merging row 76, a run spanning levels (44 to 46) counts only as far as the reach (today `r.Level < reach` counts it whole).

Designer, should fix:
8. Plan's line (r10 main-plan-route-short.png) reads "≈ 0.1 h to 25 · then fill 50's bar before 12-08": when etaTo is below the cap, put "· no hours yet for 25–50" before the "then …" part (core.js:520–525).
9. Relevel hero (r4 main-home-route-short.png) "6 min so far · ≈ 8 min to 25 (i)": add the dim "no hours yet for 25–50" line under it.
10. The Ask short shot (DevSnapshots.cs:788) half-patches its state: patch `r.hours`, `r.gaps`, each card's `less` and `token`, and `like` with `reachesTo`, so the bottom total, comparisons, token line and Like card show the real state ("for 1 of 26 levels" against the cards' wording).

### Findings acted on (12-02)

1-3, 5-6 and the moves half of 7 are in the engine, each with a test in `RouteTotalSaysHowFarTests`; 3 also in askroute.js ("no hours yet for A–B", no time), 4 in the Where shot (it now sets the band's `toGo`, home.js already read it), 8 in campaign.js's `thenBand`, 9 in home.js's relevel hero, 10 in DevSnapshots.cs. Left to row 76's merge: 7's run that spans levels (`HoursReaching` keeps `r.Level < reach`, marked in the code).

Second reviews (12-02): architect must fix (crossed level counted as a gap; RunShareBelow removed), designer must fix (moves line past the reach) and should fix (minutes under an hour), all fixed.
