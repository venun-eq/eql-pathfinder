# Home's race against your relevels like this one

**Why:** Home's race says how you're doing with a blue "Your usual" line that is your best place at each level at the
exact difficulty, and it stops at the first level with none, with no word on the chart. A Discord player's line
stopped at 20 while they were at 41; report #55's stopped at 8 with two finished 1→50 relevels on the trio. After
this, the blue line is your relevels like this one: the last 10 since the 11-10 patch, solo apart from grouped, D0–D2
as one kind and D3, D4 each alone. Where under 3 played a level that way the line breaks and says why, the verdict
says which levels it left out, and one reason line says why you're ahead or behind. Older relevels stay on History.
History's race reads the same typical (report #56's Typical column was "·" at every level).

**Players:** the regular (every kind has data; the line follows their last 10); new, log just turned on (no line,
says when it starts); new to the app, old to the game (relevels start mid-way: a break until 3 played those levels);
not sharing and sharing among few (no players-who-share line on Home, rule 42); casual (one verdict, one line). Worst
today for a mixed relevel (D4 then fast) and for a D3 one.

**Design:** [relevel-compare.md](relevel-compare.md), "What the player sees" and "The user's decisions (12-05)", is
this branch's design; the cases are drawn in [relevel-compare/cases.html](relevel-compare/cases.html). Below is
what this branch builds of it, and what changed.

## D3 against D4, measured (12-06)

The pool in production D1, read only: crawls since the 11-10 patch from the 13 players who played D3 (57 solo D3
crawls, levels 10–49), each crawl's time per level from its kills' XP and active seconds, solo only. Ratio of
time per level, D3 ÷ D4, inside the same player, trio, rank and 10-level band, so trio and gear are held:
**0.84** (11 player-bands, 8 players; middle half 0.52–0.94). Same player and band only: 0.82 (14, 10 players).
D3 ÷ D0–D2 on the same holding: 1.33 (26 player-bands). By band, D3 ÷ D4: 0.97 at 10–20 (4), 0.84 at 20–30 (3), 0.67
at 40–50 (6).

**Switch:** `LevelRaces.D3BorrowsD4`, **default off: D3 stands alone.** D3 levels about 16% quicker than D4, more
than one run's noise (±13%, docs/pace.md) and twice the D0–D2 spread the user folded into one kind (6–9%), and the
middle half is wide. Borrowing D4 would call a D3 relevel ahead by its difficulty alone. On, a D3 level with under 3
D3 relevels takes the D4 typical and its stretch of line is labelled `D3: your D4 relevels` (no break there).
Measure again once 20 players have D3 crawls at each band.

## What the player sees

Before: [relevel-compare/before-home.png](relevel-compare/before-home.png). After, drawn with the app's own
`app.css` in headless Edge (WebView2's engine) from made-up numbers:

![D4 1–25, then D0, at 41](typical-like-for-like/home-race-mixed.png)
![D4, a D3 stretch with no D3 relevels, then D0 and D1, at 44](typical-like-for-like/home-race-break.png)
![Two relevels since the patch: no usual yet](typical-like-for-like/home-race-too-little.png)

The end labels at 50 sit as today's chart places them (`placeEnds`); the mock-up clips two at the top, the card won't.

- **Title** as today (`The race to 50`, `The race from 25 to 50`). **Sub-line** (new, `.dim`, 12px): the relevel's
  stretches at their exact difficulties, `D4 1–25 · D0 25–41 so far · all at your +20% XP to level`. The +20% moves
  here from the title. A grouped stretch adds `grouped`: `D0 25–30 grouped`.
- **Legend** (`.legend`): `You · dashed = projected` · `Your usual at the same difficulties` · `Your best played this
  way: PAL/MNK/SHM, from its 1` (only when one exists) · the verdict in its colour, `8 min ahead of your usual at 41`,
  ending `· 12–25 not counted` when a break falls inside the levels played. No difficulty in the legend.
- **On the chart:** `D4`, `D0–D2` or `D3` in small bold blue where each kind's stretch of the blue line starts. A
  break: no blue line over those levels, a thin grey bracket beside your line, and beside it `No usual at 12–25: none
  of your relevels played D3 there`, `… under 3 of your relevels played D0–D2 there` or `… under 3 of your relevels
  played them grouped`. After a break the line starts again at the same distance from you, so those levels count for
  neither ahead nor behind. The line runs on faint past you to the cap at the route's difficulties ahead (else the
  kind played now), with its end label `usual 5.55 h`; the verdict covers only levels played.
- **The reason line** (new, under the chart, one line that wraps): at most two kill-speed stretches in the verdict's
  colours, then a grey fact for each D3 or D4 stretch: `Behind at 20–25: kills 13% slower than your usual there. ·
  Ahead at 25–41: kills 14% faster than your usual there. · D4 at 1–25 took 2.4 h; your fast relevels (D0–D2) take
  1.6 h there.` For D3 it adds `, your D4 ones 1.6 h`. Rules as relevel-compare.md ("The reason line"). No reason
  worth a line: no line. `Why, level by level →` comes with relevel-compare-history, not here.
- **Footnote:** `Your usual: the middle of your last 10 relevels since the 11-10 patch that played each level the same
  way, solo or grouped, at the same difficulty (D0, D1 and D2 count as one), at your +20% XP to level.` then today's
  best sentence. (i): `Where under 3 of your relevels played a level that way, the line breaks and those levels count
  for neither ahead nor behind. D3 races only D3: it levels slower than D0–D2 and faster than D4.`
- **Too little** (under 3 at every level played): no blue line, no verdict, no reason line; under the chart `Your
  usual starts once 3 of your relevels since the 11-10 patch have played these levels the same way (you have 2).`
  Every relevel from before the patch: `No relevel since the 11-10 patch has played these levels yet.` New, log just
  turned on: `Your usual starts once 3 of your relevels have played these levels the same way.` The best stays.
- **All D3 with no D3 relevels:** the break over all of it, no verdict, the grey D3 fact, and the footnote's start
  sentence for D3. **Waiting:** fades (`staleIf`), never blanks. **Narrow:** the reason line and break label wrap.
- **History → Relevels:** the race's `Typical` column and line read the same typical; each row says `Against your
  usual then` (the answer Home gave it), with the divider `Before the 11-10 patch: each relevel below raced the
  relevels before it`. Every relevel stays listed.

Kept from today's card (rule 36): title, All relevels →, the legend's three entries and verdict, the end labels,
the best line, the footnote's best sentence and (i). Changed by decision: the usual's words and source, the XP moving
to the sub-line, `No usual at these levels yet` becoming the sentence under the chart.

**Reused:** `.card`, `.legend`, `.between`, `.link`, `.dim`, `wayClass`, `timeWords`, `infoTip`, `staleIf`,
`drawGhost`. **New:** the sub-line, kind labels, break bracket and label, the faint stretch, `.reason` line.

## Readers

- **The typical** (per level: minutes, kind, solo or grouped, count, or none under 3): `LevelRaces` typical. Read by
  Home's line (`reinc.levelRaceHome`), the faint line (`LevelRaces.Between`, `reinc.levelRaceBetween`, also the
  between card), History's race line and `Typical` column (`reinc.levelRace`), `Against your usual then`.
  `BandCompare.UsualCurve` leaves the race card; the overlay keeps its per-crawl verdicts.
- **The verdict and `not counted`:** `LevelRaces.HomeRace`, worded by `Rates.Way`. Read by Home's legend, History's
  row (`TrioVerdictOf` today, and `LevelRace.UsualWay`/`UsualAheadMinutes`): both take this one.
- **Kill-speed stretches and the difficulty fact:** new engine answers (kill speed for D4 visits below the cap judged
  as leveling, the analyst's open question 2), read by Home's reason line only.

## Gate and release

Everyone, no beta: it makes a number players read right (queue, "Where it ships"). Release **minor**: it changes
what Home's usual means and adds a line players will notice.

## Edge cases

- Nothing yet / too little / play the log never saw: the states above; never a zero, never a borrowed line.
- The rules change: the 11-10 patch is a floor (`RouteAnalysis.FarmPatch`), and "started before this relevel" keeps an
  old verdict fixed. A number the change shows: the Readers above, each with a test that it reads the owner.
- A state the app never builds: tests make relevels from log lines through `PathfinderEngine`, mixed kinds included.
- Window: narrow and 150%, the reason line and break label wrap and touch nothing (rule 12).

## Done when

- [x] A relevel played D4 1–25 then D0 draws one blue line labelled `D4` then `D0–D2` at 25, the sub-line, the legend with its verdict, and the faint line to the cap - seen in home-race-mixed-built.png
- [x] The reason line shows kill speed in the verdict's colours, then the D4 stretch's hours beside the fast relevels' in grey - seen in home-race-mixed-built.png
- [x] A D3 stretch with no D3 relevels breaks the line with its bracket and label, the line starts again at the same distance, and the verdict ends `· 12–25 not counted` - seen in home-race-break-built.png
- [x] A first-ever D2 stretch has a solid blue line from the fast relevels, with no mark - seen in home-race-d2-built.png
- [x] A relevel all at D3 with no D3 relevels shows no blue line and no verdict, and says when its usual starts - seen in home-race-d3-built.png
- [x] Two relevels since the patch: no line, no verdict, the start sentence with `(you have 2)` - seen in home-race-too-little-built.png
- [x] The footnote and its (i) read as above - seen in home-race-mixed-built.png (the (i) text read in core.js `raceByLevels`)
- [x] History's race and `Typical` column read the same typical, and its list shows `Against your usual then` and the patch divider - seen in relevels-race-break.png and relevels-list-patch.png
- [x] The typical counts the last 10 relevels since the patch that started before this one, per level, kind and solo or grouped, none under 3, and D3 borrows D4 only with the switch on - proven by LevelUsualTests (part 1)

## Not doing

- Players who share on Home (rule 42), History's chips, columns and progress view, `Why, level by level →`:
  relevel-compare-history.

## Where

- `src/EqlPathfinder.Engine/Analysis/LevelRace.cs` (`LevelRaces`: typical, `HomeRace`, `Between`, the switch);
  `Live/TrackerService.Queries.cs` (`RacedRelevel`, `TrioVerdictOf`).
- `src/EqlPathfinder.App/web/js/home.js` (`bandRaceCard`, `drawRace`, `homeLevelRace`), `race.js` (`drawGhost`,
  `levelRaceCard`/`levelRaceTable`), core.js `INFO`.

## Part 1 hand-off (engine, done; pages are part 2)

Built in `LevelRaces` (`Analysis/LevelRace.cs`, `LevelReasons.cs`, records in `LevelUsual.cs`), proven by `LevelUsualTests`. Constants: `LevelRaces.Window` (10), `D3BorrowsD4` (const false; `Of(..., d3BorrowsD4:)` takes it so a test can turn it on), `ReasonFrom` (0.10). The patch floor is `RouteAnalysis.FarmPatch`.
New on `LevelRace` (all `init`, default empty), for part 2 to read:
- `Usual`: per level from `From` to `To` (past `End` too): `Kind` ("D0–D2", "D3", "D4", "open world", "instance"), `Grouped`, `Count`, `Minutes` (null under 3), `Borrowed` ("D4" with the switch on: the label `D3: your D4 relevels`).
- `Breaks`: played levels with no usual, merged, with `Why` (the words after `No usual at 12–25: `). `Verdict`: `Way`, `AheadMinutes`, `AtLevel`, `NotCounted` spans (null when no played level has a usual). `UsualMissing`: Kind "new" / "prepatch" / "few" (`Have` = relevels since the patch: `(you have 2)`) / "kind" (3+ relevels, none the same way: the all-D3 case); null when something has a usual.
- `Typical`/`Lo`/`Hi` still run from 0 at `From`, and across a played break they move by the relevel's own step (the same distance from you); the page must not draw them over `Breaks`. They end at `TypicalTo` (the last level with a real usual, trailing breaks left off); `TypicalHours` is therefore not the usual's total when a break lies inside: read `Verdict`.
- `Reasons.KillSpeed` (at most two `KillStretch`: From, To, exact `Difficulty`, signed whole `Percent`, positive faster) and `Reasons.Difficulty` (`DifficultyFact`: `Hours` of the D3 or D4 stretch, `FastHours`, `D4Hours` for D3). Kill speed is kills over active minutes from the relevel's legs (new `JourneyLeg.Grouped`, set from `PlayFacts.IsGrouped` in `TrioRelevels`, and a leg only joins a neighbour of the same grouping; per-level spread as `RelevelStretches`), so D4 below the cap needs no visit verdict.
- `LevelRaces.Between` reads the same window and patch (solo only where the route names a difficulty).
Still to do in part 2: `TrackerService.Queries.cs` sets `UsualWay`/`UsualAheadMinutes` from `TrioVerdictOf` (RouteModel's judging): point both it and History's rows at `LevelRace.Verdict` (one number); pages, renders, release note (`bump: minor`), code-map line for the pages.

## Reviews

- designer: two passes and a last fix. First 4 must fix, 2 should fix (too-little brackets, label overlaps, usual end label, footnote wording), all fixed in Part B. Second pass 1 must fix (start label touching the best line) and 1 should fix (render the late break), both fixed by the last engineer, renders in docs/specs/typical-like-for-like/.
- architect: two passes. First 6 must fix, 2 should fix (three tests that proved nothing, the page working out the line's pieces, totals and breaks): all fixed in Part A (76186b90), the engine now sends them. Second pass: none must fix, 1 should fix (KindMarks after a break untested), fixed with a test seen red. Mutation checks on 25 rules in all.

**Designer, 12-06 (renders of the current build, the page tests' made-up states, in headless Edge):**
- Must fix, home-race-too-little-built.png: brackets `No usual at 1–25…` and `No usual at 25–30…` are drawn, and the second's words run into `30 at 3.5 h`. The spec draws none here: the sentence under the chart says it. `chartBreaks` (race.js) returns every break although its comment says it filters: drop them when `usualMissing.kind` is `few`, `new` or `prepatch`. The test's `No usual at d` needs `\d`: it passes now with the brackets drawn.
- Must fix, home-race-break-built.png: the `D0–D2` kind label sits on the bracket's top and on your line (rule 12). Put a kind label at the blue line's own start, above-left of it (`text-anchor="end"`, y − 6) when the line restarts after a break, and start the bracket a few px below your line so its top doesn't touch it (also in relevels-race-break.png).
- Must fix, home-race-d3-built.png: the bracket's top touches `30 at 3.5 h`, and the label wraps into a five-line column at the right edge. When the room right of the bracket is under about 30 characters, put the label left of the bracket, right-aligned, in the empty space above your line. The grey D3 fact the spec names for this state is missing (D3 at 1–30 took 3.5 h; your D4 relevels take … there): `Reasons.Difficulty` gives nothing when there are no fast relevels, so say the D4 hours alone.
- Must fix, home-race-d2-built.png: `usual 4.9 h` sits on the dotted best line. Put the usual's end label through `placeEnds` with the best and you labels, as the spec says.
- Should fix, every Home shot: the footnote says `at your +0% XP to level`. When `lr.refigured` is false, leave the clause out, as the sub-line does.
- Should fix, relevels-race-break.png: the footnote `at the difficulty this one played it` contradicts D0–D2 counting as one kind: use Home's words, `at the same difficulty (D0, D1 and D2 count as one)`.
- Idea: the break label wraps `there` onto a second line with room to spare (the 6.2 px a character guess is wide).
- Still open (spec's known debt): the opened History row's chart (race.js `drawRelevels`, `usual: t.usual`) still draws one usual line cut at the first break, and it isn't rendered here. The spec's History bullet names the race card's line and the `Typical` column, which do draw in pieces. It doesn't name the opened row, so it goes to docs/debt.md or relevel-compare-history.
- Checked and fine: the sub-line, the legend with no difficulty, the verdict and `· 12–25 not counted` (both on Home's legend and in How it's going), the restart at the same distance (0.22 h at 12 and at 25), the faint line and `usual` end label at 50 in mixed and break, the reason line's colours and words, the footnote and (i), the too-little and D3 sentences, and History's `Against your usual then` and the patch divider.

**Designer, 12-06, second pass (the seven renders of Part B):** all six earlier findings fixed (no brackets in too-little; break and D3 brackets and labels clear, one line; `D0–D2` above-left of the restart; `usual` and `best` end labels apart; no `+0%` clause; History's footnote in the kinds' words; the D3 fact with D4 hours alone). Must fix, home-race-d2-built.png, bottom-left: the start label `D0–D2` touches the dotted best line at its `2` (rule 12; `D4` in mixed is short enough to clear): lift a start label until its bottom is 4 px above every line at its right end. Should fix: the tight-room branch (break label left of the bracket) is unrendered: add one page-test state with a late break near the right edge (D3 at 30–44, you at 44 near 7.5 h) and render it. The `you`-line artifact needs no render: relevels-race-break.png draws the same bracket beside the raced line, about 10 px off it, and a rising line keeps the label's levels below it.

**Architect, 12-06 (first pass at 7507adc4, 6 must fix and 2 should fix; second pass at b6dd9e4b over 05ef7cd0..HEAD):** all eight fixed. The page now reads `ChartBreaks`, `UsualPieces`, `KindMarks` and `UsualTotal` and works none of them out; the bandHome test feeds different numbers and asserts they aren't drawn; the renders are in the branch. Nine mutations in a scratch copy: started-before, Between's solo rule, the faint stop, `ChartBreaks`' filter, `UsualTotal`'s not-counted rule, the borrowed mark, the pieces' break gap and the D3-alone fact all go red. One stays green. Should fix: `KindMarks` (LevelRace.cs) marks a kind again after a break (`prev = null`), but `TheChartIsDrawnInPieces...` changes kind across its break, so deleting that rule passes. Add D4 1–12, D3 12–25, D4 25–41 and expect `D4` marks at 1 and 25.

- engineer (last fixes): all three done. (1) A kind label that has no break before it is lifted until its bottom is 4 px above every line at its right end (race.js, home-race-d2-built.png re-rendered: clear). (2) LevelUsualTests has D4 1–12, D3 12–25, D4 25–41 expecting `D4` marks at 1 and 25; red with `prev = null` removed, green restored. (3) A late-break page state (D3 at 30–44, you at 44, 7.3 h) takes the tight-room branch; its break label sat on the `44 at 7.3 h` dot label, so the dot label now keeps clear of the break label's box, tries a spot 14 px left and 3 px up, and checks a 4 px margin round each try (home-race-break-late-built.png). New test `ALateBreakStillSaysWhyOnTheChart`.

### Part B (12-06, layout, wording, renders) done
Bracket 16 px off your line and 6 px in from its ends; a kind label after a break sits above-left of the restart; a break label with under 30 characters of room right goes left of the bracket, right-aligned; the usual's end label goes through the top end labels (placed from the right). Footnotes: no XP clause unless refigured; History's reads the kinds. D2 test state: usual and best differ, raced pace differs. Renders are from the page tests' states (the page's `you` line is the report's relevel at 36, so a bracket's place against it is a test artifact).

## Part 2 status (engineer cut off at the context limit; carry on from here)

Done (committed, not yet checked): engine `LevelRace.UsualWay`/`UsualAheadMinutes` now computed from `Verdict`; `StretchWords`, `UsualWindow`, `UsualMin`, `PatchWords`; `UsualVerdict.Hours/UsualHours`; pre-patch relevels raced inside their own era (floor = DateTime.MinValue); `TrioVerdictOf` (ClassRows.cs) now reads `LevelRaces.Of(...).Verdict` (no community blend); `HistoryRow.ThenWay/ThenMinutes/BeforePatch`, `HistoryPage.PatchWords`; race.js (`drawGhost` pieces/kinds/breaks/usualEnd/bandSegs, `usualPieces`, `usualKinds`, `usualVerdictWords`, `usualMissingWords`, History card, "Against your usual then" line and patch divider); home.js (`levelRaceHomeCard`, `reasonLine`, `bandVerdict` reads `lr.verdict`, `drawRace`); core.js `raceByLevels` text.
Four tests fail and need correcting in their own commit, saying why (they pinned the old judging): `OneRelevelNumberTests.HistoryAndHomeSayTheSameAheadOrBehind` (compare levelRace/levelRaceHome verdict with History's line, not bandHome), `HomeRouteAnswerPageTests.TheVerdictAndTheSplitsReadTheEnginesWayInTheOneFormat` (hero verdict now the race's), `HomeLevelRacePageTests.ARelevelThatStartedAt25...` (hand-set bandHome verdict no longer read), `LevelRacePageTests.TheCardsSentence...` (the -24 override is gone; the card says the engine's own number).
Left: those test corrections; new Readers tests (Home legend/sub-line/reason line/too-little sentence, History row `Against your usual then` and divider, UsualWay == Verdict, pre-patch era); mutation check of part 1's rules; release note `docs/releases/next/typical-like-for-like.md` (minor); code-map lines; renders (needs a demo state with mixed/break/D3); tick the boxes; `dotnet format`, `tools\check.ps1`. Known debt: the opened History row's chart still draws one usual line (cut at the first break).

### Part A (review fixes, engine and tests) done

The engine now sends what the page only draws; `race.js`/`home.js` read these `LevelRace` members and no longer work them out (`usualPieces`, `usualKinds`, `chartBreaks`, `levelRaceTypical` are gone):
- `ChartBreaks`: the breaks to bracket (none for UsualMissing few/new/prepatch, all for "kind" and when something has a usual). Part B: bracket layout, label overlaps, `placeEnds`.
- `UsualPieces` (`From`, `To`, `Faint`: the line's levels, faint from `End` on, stopping at the first level ahead with no usual) and `KindMarks` (`Level`, `Hours`, `Text`, "D3: your D4 relevels" borrowed): Part B places the labels.
- `UsualTotal`: History's Typical total and its sub-line (null when a played level was left out).
- `Reasons.Difficulty[].FastHours` is null for a D3 stretch with no fast relevels: `D4Hours` alone (the page says `your D4 relevels take N h there`; Part B words it, the footnote and the `+0% XP` clause).
Tests: LevelUsualTests (started-before, Between solo, pieces, marks, faint stop, chart breaks, total, D4 alone), TypicalLikePageTests (`\d`, chart text, D3 fact), HomeRouteAnswerPageTests (bandHome's numbers differ and are not drawn).
