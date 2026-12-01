# Off your route, both ways: the notice offers what you're playing, and "from here" says it's for this relevel

qa's spec and failing tests 11-29, from the designer's draft (routes-audit 11-26). Risky: it changes what settings.json
holds for "from here" (`RoutePrefs.FromHere`, route-state-per-relevel D3). Beta: routes (compare-by-band's off-route
notice, route-one-answer's "Fastest from here").

**Why:** two things a player can't tell from the screen today.

1. **The notice offers the wrong way when you went harder.** Off route fires when play crosses between fast (D0–D2)
   and hard (D3–D4) either way (`SwitchDetector.Find`), but its only offer is `Fastest from here`. A Like you play
   route that plays D2 from 35, with the player back at D4 since 41, reads "You've leveled at D4 since 41 … Your route
   says D2 all the way." and offers Fastest, which is what the route already does. Design rule 19: "When play leaves
   the route for real, Home offers to follow it."
2. **"Fastest from here" looks like a changed setting.** It's saved for this relevel only (`RoutePrefs.FastestFor`),
   but no page says so: the engine answers with the choice Fastest, so Home's route line reads `Your route: Fastest
   (D2 all the way)`, Settings → How you level lights **Fastest**, and Ask picks the Fastest card. Swap to another
   loadout and Settings shows the saved choice again; swap back and it's Fastest. After the next reincarnation the
   route quietly goes back. Rule 9 (a choice shows that it's chosen) and the routes design: "re-routes this relevel
   only (the route line then reads `Your route: fastest from 38, this relevel only`); the setting doesn't change."

**Players:** the regular who changes their mind mid-relevel; anyone on Like you play who played two ways.

## Before

![The notice after an hour back at D4 offers Fastest](off-route-both-ways/offroute-before.png)

![After Fastest from here: the route line reads like a saved choice](off-route-both-ways/fastest-before.png)

![Settings lights Fastest as if the setting changed](off-route-both-ways/settings-before.png)

*Drawn from the user's own Home (beta page data, a copy of the database) with the notice's and the route's fields set
as the engine sends them for these cases.*

## What the player sees

**The notice names the way you went.** Same `.notice`, same two buttons; the primary one follows the play:
- faster than the route (hard → fast): `Fastest from here` (as today);
- harder than the route (fast → hard): `Most motes from here`;
- the sentence ends with the route's own words, not "all the way": `Your route says D2 to 50.` /
  `Your route says D4 to 40.`

![The notice after an hour back at D4](off-route-both-ways/offroute-after.png)

**"From here" says it's for this relevel, everywhere it shows:**
- Home's route line: `Your route: Fastest from 41, this relevel only (D2 to 50) · Back to Like you play · Change →`
  (the level is where the off-route run began; `Back to …` names the saved choice and ends the override at once).
- Settings → How you level: the saved choice stays lit; under the row, `This relevel: Fastest from 41, picked on Home.
  Your next relevel follows Like you play. Back to Like you play` (a `.link`).
- Ask: the cards keep the saved choice picked; above them one dim line, `This relevel follows Fastest from 41 (picked
  on Home).` Use this route saves as today and ends the override (it already does: `RouteShape.ToSave`).
- A parked relevel's override stays with it: swapping loadouts shows each relevel's own line.

![Home after Fastest from here](off-route-both-ways/fastest-after.png)

![Settings keeps your choice and names this relevel's](off-route-both-ways/settings-after.png)

**Reused:** `.notice`, `.btn.primary`, `.link`, the route line, `.setrow`. **New:** the page data's route carries the
saved choice and the override (`fromHere: { choice, level }`) beside the choice in force, so no page works it out.

**Severity:** must fix (the player can't tell what happened). **Holds 1.0:** yes; it is the off-route feature as
signed off.

## Cause
- The notice offers only Fastest (`home.js` `renderOffRoute`), and writes "all the way" when `RouteSwitchLevel` is null.
- **Found by qa: the notice hardly ever fires.** `BandHomeFor` judges crawls against `answer.Route.Plan.Steps`, the
  route ahead, which starts at the level now. A crawl below that has no route difficulty, so only crawls begun at the
  level you're on count. After four D4 crawls from 41 to 45 there is no notice; a probe that gave the levels behind a
  difficulty made it fire at 41.
- `RouteInputsFor` puts only `fastest` in force, and `RoutePage` sends the choice in force, never the saved one.

## Done when
- [x] Back at D4 on a D2 route for an hour and 2 crawls, the notice is up and offers Most motes - `BackAtD4OnAD2RouteTheNoticeOffersMostMotesFromHere` (today: no notice), `TheNoticeOffersMostMotesWhenPlayWentHarderThanTheRoute` (today: `fastest`); seen in off-route-harder.png (docs/specs/off-route-both-ways/off-route-harder.png)
- [x] Faster than the route still offers Fastest - `TheNoticeOffersFastestWhenPlayWentFasterThanTheRoute` (a guard: seen failing with the offer fixed to Most motes)
- [x] The notice ends with the route's own words, never "all the way" - `TheNoticeEndsWithTheRoutesOwnWordsNeverAllTheWay` (today: `D2 all the way`)
- [x] Once the route from here plays the way you do, or ends, the notice goes; back later, its words are the route's from the level reached - `TheNoticeGoesOnceTheRouteFromHerePlaysTheWayYouDo` (D1; today: the notice stays, `D4 to 40`)
- [x] Only Fastest and Most motes hold from here: another word saves nothing and reads as the saved choice - `OnlyFastestAndMostMotesHoldFromHere` (D3, D4; today: Balanced is saved as Fastest)
- [x] The click saves its choice and the level the run began at, for this relevel, and it reads back - `MostMotesFromHereIsSavedWithItsLevelAndReadsBack` (today: `fastest`, no level)
- [x] The page data's route has the saved choice and `fromHere: { choice, level }` beside the choice in force - `TheRouteDataCarriesTheSavedChoiceAndThisRelevelsFromHere` (today: no `savedChoice`)
- [x] What 11-29 saved (no level) and the older `FastestFor` still hold - `AFromHereSavedBeforeItHadALevelStillHolds` (today: no `fromHere`)
- [x] Back to ends this relevel's "from here" at once, and a parked one keeps its own - `BackToTheSavedChoiceEndsOnlyThisRelevelsFromHere` (today: nothing ends)
- [x] Use this route ends every relevel's - `UseThisRouteEndsEveryRelevelsFromHere` (a guard: seen failing with `ToSave` keeping the list)
- [x] The next relevel follows the saved choice - `TheNextRelevelFollowsTheSavedChoiceNotMostMotesFromHere` (today: Most motes is never in force)
- [x] Back on a parked relevel, its own "from here" holds - `EachOpenRelevelKeepsItsOwnFromHere` (today: B reads `balanced`)
- [x] A level outside 1 to the cap is refused - `AFromHereLevelOutsideTheCapIsRefused` (today: 0 and 51 pass)
- [x] After a "from here", Home's route line says `this relevel only` with a way back - seen in home-from-here.png (docs/specs/off-route-both-ways/home-from-here.png)
- [x] Settings keeps the saved choice lit and names this relevel's override under it - seen in settings-from-here.png
- [x] Ask's cards keep the saved choice and say what this relevel follows - seen in ask-from-here.png

In `BandCompareTests` and `RoutesAuditTests`. Stubs (today's behaviour): `OffRoute.Offer`, `OffRoute.RouteWords`,
`RouteFromHere.Level`, `TrackerService.FromHereToSave(saved, choice)` and `FromHereEndToSave(saved)`.

## Edge cases
- **Old versions, reading in:** an entry with no `Level` (11-29) or one `FastestFor` reads as Fastest from here, level
  null. The pages then read `Fastest from here, this relevel only`, without "from N" (the designer's words to confirm).
- **Old versions, reading out:** `Level` is a property added. The 11-29 app ignores it and reads a `mostMotes` entry as
  the saved choice (D3), so a downgrade loses only Most motes from here. `AnOlderAppStillReadsTheSavedRoutes` stays.
- **Nothing yet:** no relevel on, no notice and nothing saved. A relevel with no crawl has no notice (no `BandHome`).
- **Too little:** the detector's hour and 2 crawls are unchanged. Judging the levels behind makes it fire as designed.
  Today it almost never does, so players on the beta will see it more often.
- **Starting and stopping:** the level is saved, not worked out again, so a restart reads the same.
- **Same name, different thing:** a second click on one relevel replaces its entry, with the new choice and level.
  After Most motes from here, going back to D2 offers Fastest from the new run's level.
- **The route's words:** where it changes class, `D4 to 40`. Fastest mixing D0 to D2, `D0–D2 to 50`. On a relevel open
  across 12-08, the end is the route's own (55).
- **Something leaving the PC:** keys hold clock times. The page gets `{ choice, level }` and never a key. Nothing is
  sent, and `site/privacy.html` is unchanged.
- **Too much:** `Check` holds a level to 1 to the cap, or none. There are at most 16 entries, as now.

## Not doing
- Balanced or See the world from here: not offered. The detector's thresholds and its change-point.

## Where
- `Analysis/BandCompare.cs`: `OffRoute` (`Offer`, `RouteWords`), `SwitchDetector.Find`
- `Live/TrackerService.Band.cs`: `BandHomeFor` (the route's difficulty at levels behind the level now)
- `Analysis/RouteShape.cs`: `RouteFromHere`, `RoutePrefs.FromHereChoice`, `FastestFrom`, `Check`
- `Live/TrackerService.Route.cs`: `FromHereToSave`, `FromHereEndToSave`, `RouteInputsFor` (`here`). `RouteAnswer.cs`,
  `RouteInputs.cs` (`FastestFromHere`). `Pages/RoutePage.cs` (`savedChoice`, `fromHere`)
- `App/App.Settings.cs` (`SetFastestFromHere`, a setting for Back to). `web/js/home.js` (`renderOffRoute`, the route
  line), settings and ask scripts

## For the architect
1. **The route behind the level now:** which route the detector reads there. qa recommends the answer for the choice
   in force from the journey's first level, through `AnswerOf`'s cache. Home shows nothing new from it.
2. **The click's level:** qa recommends the engine's own notice (`OffRoute.SinceLevel`), else the level now if the
   notice has gone. The other way is the page sending the level it showed, checked.
3. **The settings message:** `routeFastestFromHere` grows a value naming the choice, and Back to gets a key of its own.
   `routeChoice` would go through `ToSave` and end every relevel's.
4. **The page data's names:** `savedChoice` and `fromHere`, with `choice` keeping its meaning. Whether
   `fastestFromHere` stays. Which words are put in force: qa recommends `fastest` and `mostMotes`, and any other word
   reads as the saved choice (D3).
5. **The stub writes `"Level": null`** on every entry. Keep it, or leave it out when it's null.

## Decisions
The architect, 11-29. What changes is one property on the entries of `FromHere` in one character's settings.json: no
table, no re-read (`reread: false`), `job: false`, nothing new sent, no server or infrastructure. Nothing here costs
money or can't be undone, so none of it waits for the user.

**D1. Behind the level now, the notice reads the choice in force, solved from the relevel's first crawl. It is up
only while the route from here still plays the other way.**
- At the answer's `From` and above, the detector reads the answer in force, as today (rule 14: the route ahead has one
  answer). Below it, the same builder with a range (`RouteInputsFor(saved, (lowest level a crawl of this relevel began
  at, the answer's To))`) through `AnswerOf`, so it is solved once for each `CellsRevision` and kept. With no crawl
  below `From` there is no second answer.
- It is what the choice says about those levels today, which is the question the notice asks (does the play fit the
  choice?). What Home showed at the time is stored nowhere, and storing it would be storing a worked-out number
  (rule 1). After a "from here" the choice in force is that one, behind as well, so the notice goes with the click.
- Each crawl of the last run is still judged at the level it began (an hour and 2 crawls off the route, unchanged).
  Judging the run against the route from here alone was the simpler way, and it is wrong: a route that leaves D4 and
  comes back would raise the notice at the level it turns, before any play was off it.
- **New, caused by judging the levels behind:** drop to D0 at 32 on a route that is D4 to 40 and the notice would stay
  up at 44 saying "Your route says D4 to 40", offering what the route already does. So `SwitchDetector.Find` shows
  nothing when the route at the level reached (the newest crawl's `LevelTo`) plays the run's class or has no
  difficulty there (the cap), and `RouteDifficulty`, `RouteSwitchLevel` and `RouteWords` are read from the level
  reached, not from `SinceLevel`. `RouteWords`: the lowest and highest difficulty from there to where the class
  changes, else to the route's last level plus one (`D2 to 50`, `D0–D2 to 50`). `SinceLevel`, `Crawls` and `Minutes`
  keep their meaning.
- `Offer` is set in `Find`, where the farmed set is: `mostMotes` when the difficulty played is a farmed one, else
  `fastest`.
- Tests: `TheNoticeGoesOnceTheRouteFromHerePlaysTheWayYouDo` is new. `ChangePointFindsWhereTheNewRunBegan` and qa's two
  uses of that fixture move from `Relevel8(40)` to `Relevel8(39)` (4 crawls, 80 minutes): at 40 that route plays D0
  itself. The change point at 32 and the route's switch at 40 are asserted as before.

**D2. The click's level is the engine's own notice, else the level now.** `FromHereToSave(saved, choice)` works the
notice out as the page data does (`BandHomeFor` for the answer of `saved`) and saves its `SinceLevel`; with no notice
up (it went between the draw and the click, or the click came from elsewhere) it saves `RouteLevel()`. The page sends
no level: a page can't then save one the engine never showed (rule 4), and "from 41" is always a level the notice
said. `MostMotesFromHereIsSavedWithItsLevelAndReadsBack` holds the first (41 at level 45),
`EachOpenRelevelKeepsItsOwnFromHere` now the second (36; read, not run).

**D3. Two `setting` keys: `routeFromHere` (the word) and `routeFromHereEnd`.** `routeFromHere` replaces
`routeFastestFromHere`, with the value `"fastest"` or `"mostMotes"`; a key that names Fastest and carries Most motes
would be wrong from its first day, and the page ships with the window, so no old page posts the old key.
`routeFromHereEnd` (Back to, value `true`) calls `FromHereEndToSave`. Both run as `SetFastestFromHere` does: the entry
read on the window's thread, the engine's answer saved, `_options.Route` set, the page refreshed.
- `FromHereToSave` saves only `fastest` or `mostMotes` (one list, `RoutePrefs`); any other word is null and nothing is
  saved. It accepts either word whatever the notice offers: both are the player's to pick for this relevel.
- The pure writer takes the word and the level (`RoutePrefs.FastestFrom(old, key, cap)` stays, as that writer with
  Fastest and no level: older tests build 11-29's entries with it). `FastestFromHereToSave(saved)` is
  `FromHereToSave(saved, Fastest)`.
- `FromHereEndToSave` keeps what `FastestFromHereToSave` keeps (each open relevel's entry, an older `FastestFor` that
  is a parked relevel's moved into the list, finished ones dropped, `FastestFor` null) less the relevel on's. Null with
  no relevel on. The two share that one step.
- `HomeRouteAnswerPageTests.FastestFromHerePostsTheSettingAndNothingElse` asserts the new key and the value
  `fastest`. docs/code-map.md and docs/model.md name the key.

**D4. The page data: `choice` and `name` stay the choice in force; beside them `savedChoice`, `savedName` and
`fromHere: { choice, level, words }` or null. `fastestFromHere` goes.**
- In force from here: `fastest` and `mostMotes` only. An entry with any other word is kept as written, reads as the
  saved choice and gives `fromHere: null` (route-state-per-relevel D3). One function on `RoutePrefs` returns the entry
  in force for a key and its old form (it replaces `FromHereChoice`; an older `FastestFor` reads as Fastest with no
  level), and one `TrackerService` function calls it for both `RouteInputsFor` (the word) and the page data, so the two
  can't disagree.
- `savedChoice` and `savedName` are what `choice` and `name` would be with no "from here": the saved word as
  `RouteInputsFor` reads it today (that expression becomes one function), through `RouteStrategies.Resolve`. With no
  "from here", `choice == savedChoice`. A saved row is `row` with its own words as the name.
- `words` is the engine's (rule 4): the choice's name and `from <level>`, or `from here` with no level. Home, Settings
  and Ask draw `fromHere.words` and `savedName` and pick no word of their own.
- These are made from the saved entry and passed to `RoutePage.Of`, as `neverChose` is. They don't shape the solve, so
  they stay out of `RouteInputs` and its key: Ask's cards keep their cached answers when the saved choice changes.
  `RouteInputs.Choice` stays the word in force. `FastestFromHere` on the inputs and the answer keeps its meaning (true
  for Fastest from here only), since older tests read it; it gets no twin for Most motes (docs/debt.md).
- No page reads `fastestFromHere` today (searched), and `fromHere` says it: one name for one fact.
- A preview (`RoutePreview`) is of an unsaved choice and has no "from here": Ask's dim line reads the page data's
  route, not the preview's.
- Tests: `TheRouteDataCarriesTheSavedChoiceAndThisRelevelsFromHere` also asserts `words`, `savedName` and that
  `fastestFromHere` is gone. `OnlyFastestAndMostMotesHoldFromHere` is new.

**D5. A null `Level` is an entry from before levels were saved. It is written as null and never filled in.**
- `"Level": null` stays in the file, as `SwitchLevel` and `FastestFor` are written: no attribute, and an older app
  ignores the property either way.
- Read as "Fastest from here, this relevel only", with no "from N": the level it was picked at isn't known, and the
  level now would be a guess shown as a fact. Only 11-29's entries and `FastestFor` have none; every click from this
  version saves one (D2). `AFromHereSavedBeforeItHadALevelStillHolds` asserts the words.
- `Check`: a level is 1 to the cap, or null; outside it the save is refused, as a bad key is. The shape is D3's of
  route-state-per-relevel with one property added, so old files read and the 11-29 app reads new ones.
- Who else reads it: as route-state-per-relevel D5. An older app follows the saved choice for a `mostMotes` entry and
  drops `Level` at its next save; back on this version that entry reads with no level. Nothing is sent, a key or a
  level never reaches a page beyond `fromHere`'s level, and `site/privacy.html` is unchanged.
- Taking it back: a later version that stops reading `Level` and `mostMotes` entries leaves every file readable.

**D6. Two things at once, and cost.** The click and Back to follow route-state-per-relevel D6 (the tracker thread gets
the entry, never the dictionary). The notice costs one more solve for each cells revision while a relevel has crawls
below the level now; `RouteAnswersKept` (24) has room for it beside the page data's five.

## Reviews
- architect: (11-29) engine, saved-field compatibility and D1–D5 sound. Must fix: Home's route line repeated the in-force name; a saved row under a from-here read "Yours: Fastest" and lost its switch level in Ask. Should fix: page tests for Back to and Most motes, Back to's handler in core.js, Ask's status under a from-here. All fixed in 7e48a8ac, with four tests.
- designer: (11-29) words and states match the design; D1 (the notice goes once the route from here agrees) and D5 (an old entry reads "Fastest from here") read right. Must fix: the nested name "(Fastest (D2 all the way))" and Ask's "Home follows it" under a from-here; redraw off-route-harder and home-from-here from data a real route can produce; reword the release note. All fixed in 7e48a8ac and the shots redrawn.

