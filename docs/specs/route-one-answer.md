# A route reads the same everywhere (beta)

**Why:** After Use, Ask's Balanced read Kedge D2 35–36, Guk D2 36–37, Kedge D2 37–44, … Fear D1 one run, Hate D4
46–50, 5.9 h · 217 T5-eq, while Home said Kedge D2 35–44, Kedge D3 44–46, Fear D1 46–48, Hate D4 48–50, 4.9 h to go ·
352 T5-eq (#31-#33, RNG/ENC/BST 35 to 50). The cards read 9.3 h · 432 before a pick and 9.5 h · 403 after. The player
reads two routes. After: one route, the one Ask shows (its token stops, legs, hours, T5-eq), on Ask, its cards, Home's
legs, splits, strip, chart and Up next, the Next line and the overlay. A card is its route without the token's stops,
with the token's cost on a line of its own ("+27 min for the token"), so it reads the same before and after a pick.
**Players:** the regular, worst with a token round on and finished relevels (more inputs to differ). New with no
numbers: both pages say the same "no hours yet". Not sharing / among few sharers: one set of cells, so the same.

## What the player sees

![The Most motes card today and after](route-one-answer/card.png)

**Ask's cards** (Like you play, Most motes, Balanced, Fastest) read the same whichever one is picked or used. Each is its
route without the token's stops: hours, T5-eq and its words (`.rwhat`). The token's cost is a line of its own under the big
number, on every card, picked or not: `.ak`, grey (a price is a fact, rule 21). Nothing else on the card is new.
- Costs time: **"+14 min · −29 T5-eq for the token"**; T5-eq part left out when it rounds to 0: **"+27 min for the token"**.
  An hour or more as `fmtMin` writes it: "+1 h 05 for the token". Under a minute counts as no time.
- Quicker (a token stop beats the leg it replaces): **"5 min quicker · −29 T5-eq with the token"**, never "+-5 min".
- Only T5-eq moves: **"−29 T5-eq for the token"**, or "+12 T5-eq for the token" when the stop pays more.
- Costs nothing (round done, Fit the rest off, no token places known, none with numbers, or every stop it needs already on
  the card's route): no line. A thing that costs nothing says nothing.
- Like you play shows its numbers only once picked, as today, then with the same line.
- A card moves when its inputs move: new data, a pin, From/To. A pick or Use never moves it.
- "3.6 h and 215 T5-eq less than Most motes" on the picked card compares the cards' numbers, so it holds still too.

**Below the cards,** the route is the pick with the token: "≈ 9.5 h" is the card's 9.3 h plus its 14 min, its T5-eq the
card's plus its line. The switch's total, "Fit the rest into this relevel · +14 min", is the picked card's token time, the
same words ("· 5 min quicker", "· no extra time" as today), not the chips added up. Each chip keeps its own price.

**Home, its chart, Up next, the Next line and the overlay:** no new layout or words. Their numbers are now Ask's route:
the same stops (◆ token runs among them), hours and T5-eq.

The picture's numbers are the note's (9.3 h · 432 → 9.5 h · 403); the 14 min and −29 are what that gap implies, for
illustration. The words moving D2–D3 → D1–D3 on a pick was the same fault: they stay with the token-free route.

## Done when
- [x] Every card's hours, T5-eq and words are the same with another card picked and with it picked - seen in main-ask-route-draft.png and main-ask-route.png
- [x] A token line under each card's number, grey, "+N min · −N T5-eq for the token" - seen in main-ask-route.png
- [x] The route's ≈ hours and the switch's "+N min" match the picked card's number plus its token line - seen in main-ask-route.png
- [x] A token fit that saves time reads "N min quicker … with the token" - seen in main-ask-route-token-quicker.png (a new shot)
- [x] With Fit the rest off, no card has a token line - seen in main-ask-route-token-off.png (a new shot)
- [x] With a choice used, Home's route ahead is Ask's: the same stops in order (token runs with them), each with its T5-eq, and the same hours - `RouteOneAnswerTests.UsedRouteReadsTheSameEverywhere` (fails: Ask has a Permafrost D1 token run at 41, Home has none)
- [x] Ask's three cards are the same whichever choice is picked or used - `RouteOneAnswerTests.ACardReadsTheSameWhicheverChoiceIsPicked` (fails: Most motes reads 5.30 h · 80.1 in force, 5.13 h · 94.1 with Balanced used)
- [x] A card's hours and its token line add up to the hours its pick gives - `RouteOneAnswerTests.ACardAndItsTokenLineAddUpToThePick` (fails: Balanced's card already holds the token, 4.25 + 0.34 against 4.25)
- [x] After Use the route is solved again from the saved choices: the page data's route is that choice's preview - `RouteOneAnswerTests.TheRouteAfterUseIsItsPreview` (a guard: passes today, seen failing with the preview's token search turned off)
- [x] Home's T5-eq, strip boxes, chart's last point and Up next are the answer's fields, drawn with no sum - `RouteOneAnswerTests.HomesToGoFieldsAreTheAnswersNotSums` and `HomeRouteAnswerPageTests` (the chart's last point is the same field, `toGo.projection`, which the first test holds)
- [x] "Fastest from here" is saved as a route choice: Ask, Home and the overlay all follow it, and nothing is kept in localStorage - `RouteOneAnswerTests.FastestFromHereIsEveryonesRoute` and a Home page test of its click, written once the saved field is decided
- [x] The Next line's minutes and T5-eq are the route answer's for that run - `RouteOneAnswerTests.TheNextLineIsTheRoutesAnswer`, part 2
- [x] A route's encoding rebuilds the same answer from the same data - `RouteOneAnswerTests.AnEncodedRouteRebuildsTheSameAnswer`, written once the architect fixes what it holds (below)

## Edge cases
- **Nothing yet:** no cells for some levels: every view says the answer's one "no hours yet for X–Y", none plans from zeros. No crawl yet in the relevel: Home's card waits for it, as today; Ask has its route.
- **Too little:** a thin cell is blended once (`RouteModel.Blend`), and the shared levels are the answer's list, the same on both pages.
- **Play the log never saw:** counts not set: XP to level is the engine's one rank at a level (`Roster.TrioRankAt`), the same on both pages, a guess until counts are set.
- **A state the app never builds:** the tests build the relevel from log lines through `TrackerService`, never a hand-made journey or `BandHome`.
- **Starting and stopping:** a page data asked during the first read or a re-read solves once per inputs' key; a moved From/To on Ask is a look and never becomes Home's route.
- **The rules change:** a patch or new community file is a new cells revision in the key, so every view moves together; the clock's hour in today's key is queue live-cache-keys.
- **Old versions in the field:** settings.json's `Routes` entry gains fields, never a new meaning for one; an older app ignores them, a newer app reads an old entry as today. The beta's "Fastest" in localStorage is dropped, not moved (one relevel, beta).
- **Same name:** stops compare by base name (`RouteShape.SamePlace`): "The Ruins of Old Guk" and "Guk" are one place.
- **Something leaving the PC:** nothing is sent now. An encoding that's shared later holds choices, pins by place and a version: no name, chat or clock time.
- **Token round:** done, off (Fit the token off) or costing nothing: the card has no token line. A fit that makes the route quicker says so, not "+-5 min" (the designer's words).
- **At the cap, or no relevel open:** Home has no route ahead; Ask still answers from the same inputs.

## Not doing
- Deleting `Ask.Chain` on Home, Journeys' ETA, `BandHomeFor.Plan` and the page sums: when beta comes off (queue note).
- Home's verdict (`BandCompare.Judge`) keeps its own usual, which leaves this relevel out by design; it stops supplying the route.
- The level and time-to-go views (hero, race, Campaign, overlay ETA): level-one-answer. Sharing a route: only its encoding is settled now.
- The gate on new route-solve callers: model-gate.

## Open for the architect's decisions
1. **The inputs, one each** (docs/model.md "The shape"): level from, XP by level, farm rate, cells. Today Ask takes `s.Level`, `TrioRankAt`, `DefaultFarmRate`, all places with this relevel's crawls; Home takes `floor(ReachedLevel)`, `Journey.XpAt`, the live rate, other cells since the patch, no token, no travel. qa recommends Ask's four (Use saved what Ask showed), the level through one accessor level-one-answer takes over.
2. **The saved field for "Fastest from here"**: `Choice = fastest` like Ask's card, or its own field with the level and relevel it was picked on (today it lasts this relevel only). qa recommends its own field, scoped to the relevel.
3. **The encoding**: qa's read is the choices as saved (choice, switch level, pins, fit the token, Fastest from here) plus a format version, never the solved route, so it fits "no stored route" and rebuilds against the data on hand. Settle: its fields, its version rule, whether it's the settings.json entry itself, and what "the same answer" means when the cells moved (same key → same answer).
4. **The engine's interfaces (SOLID)**: the inputs record and its derived `Key`; one pure `RouteFor(inputs)` as the only solve a player sees; who builds the inputs (one place in `TrackerService`) and who caches; how the cards are made (the same inputs with the choice changed and no token); choices as strategies so routes-explore's fourth adds one without editing the solver; narrow read-only views for Ask, Home, the Next line and the overlay rather than one wide object.
5. **What the answer carries** for part 2: T5-eq total, the token's cost per card, strip boxes, projection points, leg rates, the cards' differences.

## Decisions
Architect, 11-25, by engineering rules 14 and 15. Fixed by the user the same day: Fastest from here holds for this
relevel only; cards include the pins; no stored route. Beta only throughout.

**The table (docs/engineering.md)**
- **What's stored:** one new field in settings.json, `Routes[character].fastestFor` (D3). No table, no column, no
  re-read (nothing read from a log changes, `EngineState.CurrentVersion` stays): release note `reread: false`,
  `job: false`. No solved route is stored: the cache is memory only.
- **What's sent:** nothing new. A route's code (D4) is made and read on this PC; this branch neither shows, copies nor
  sends it, and `RoutePage.Of` leaves it out of the page data. `site/privacy.html` stays. Showing or sending a code is
  a later branch's "what's sent", and the user's.
- **Who else reads it:** an older app ignores `fastestFor` and drops it at its next save, so that relevel goes back to
  the saved choice. The NAS job and the server read none of this.
- **Limits and cost:** D8. **Taking it back:** revert the release and the field is ignored; nothing to migrate.

**D1. The inputs, one value each: Ask's.** Use saved what Ask showed, and Ask answers with no relevel open.
| Input | The one value | Home's own until now |
|---|---|---|
| Level from | `TrackerService.RouteLevel()`: `s.Level` below the cap, else 1. The one accessor level-one-answer takes over | `floor(ReachedLevel)` |
| XP by level | `Roster.TrioRankAt` → `Planner.XpMultiplier`, carried as values for From..To−1 | `Journey.XpAt` |
| Farm rate | `TrackerOptions.DefaultFarmRate` (the user, 11-25: "the rate stays 50") | the live rate |
| Cells | `RouteModel.Cells(AskData().Places, the shared instances/either places)`, this relevel's crawls included | other trios', since the patch |
| Farmed difficulties | `TrackerOptions.FarmDifficulties` (a fifth difference: Ask ignored the setting). No change at the default D3+D4 | the setting |
| Travel, token | `Travel.Of(closed visits)`, `ReincToken.Of(...)` | 6 min a move, no token |
Home's verdict keeps its own model (`BandCompare.Judge`: other trios, since the patch, `Journey.XpAt`), by rule 10.
Where `s.Level` and the curve's level differ, the chart's dashed line starts at the route's level: level-one-answer.

**D2. The engine's shape (rule 15).** All in `Analysis/`, plain values, no service, store or clock.
- `RouteInputs` (`RouteInputs.cs`): `From`, `To`, `XpByLevel`, `FarmRate`, `Farmed`, `Cells` with `CellsRevision`, the
  choices in force (D3), the newest three finished relevels' shapes and their count, the token's round, the travel
  rate. No trio: what a trio changes is the XP values and the shapes. `Key` is a hash of the record's canonical JSON,
  made once. `Cells` alone is left out of the hash and stood for by `CellsRevision` (the segments' key, the community
  file's identity, the hour: as today, queue live-cache-keys). `RouteInputsTests.EveryFieldMovesTheKey` changes each
  property by reflection and fails on one that neither moves the key nor is `Cells`, so a field added is a field keyed.
- `RouteAnswers.RouteFor(RouteInputs)` (`RouteAnswer.cs`): pure, and the only caller of `RouteModel.Shape`/`Solve` for
  a route a player sees. It shapes twice: without the token's stops (the card) and with them (the route).
- `RouteStrategies` (`RouteStrategies.cs`): one entry a choice: `Word`, `Name`, `Card` (has a card), `Ready(inputs)`
  (Like you play needs a finished relevel, a row its level; not ready reads as Balanced), `Ask(inputs)` → `RouteAsk`.
  `RouteFor`, `RoutePrefs.KnownChoice`, the cards and the names read the list: none switches on a word. A fourth choice
  is one entry and its test. `RouteModel`'s own `RouteChoice` (the value of an hour) stays as it is: a choice that needs
  a new rule adds a knob to `RouteAsk`, and `RouteFor` stays untouched.
- `TrackerService` (a new `TrackerService.Route.cs`): `RouteInputsFor(saved, range)` is the one builder;
  `RouteAnswerFor(RoutePrefs? saved, (int From, int To)? range = null)` returns the answer from `_routes` by
  `inputs.Key`, on the tracker thread. `RouteInForce` and `RoutePreview` keep their signatures and become
  `Pages/RoutePage.Of(answer, the cards' answers)`: it copies fields and works nothing out.
- Readers take the part they draw, never the service: Home `RouteAhead` (D5), the Next line three numbers, the overlay
  the first two stops, the off-route detector a difficulty by level. No interface with one implementation is added.

**D3. Fastest from here: `RoutePrefs.FastestFor`, the relevel's key.** `string?`, JSON `fastestFor`.
- The key is the engine's, from one function: `Journeys.RelevelKey(j)` = `TrioKey` + `@` + `Start` as
  `yyyyMMddTHHmmss` (what the beta's localStorage key was made of). It holds a clock time, so it stays in settings.json
  and is never in a code, the page data or anything sent.
- In force, resolved in `RouteInputsFor` only: when `FastestFor` is the open relevel's key the choice is Fastest, with
  the saved pins and Fit the token kept (the player's musts). Any other key, or no relevel open, reads the saved
  choice: a new relevel ends it with no clean-up. No level is saved: nothing would read it.
- Set by a new `setting` `routeFastestFromHere`: `App.ApplySetting` asks `TrackerService.FastestFromHere()` (the open
  relevel's key, null with none or at the cap) and saves `old with { FastestFor = key }` through `RoutePrefs.Check`
  (1 to 80 characters). The page sends no key. Use (`route`) and `routeChoice` save `FastestFor = null`: a new choice
  ends it, and a page can't set one. An entry made by the click alone counts as having chosen (`neverChose` false).
- The notice's "seen at this level" (`offRoute:` in localStorage) is the page's own state and stays; `routeChoice:` keys
  are dropped unread. The answer carries `FastestFromHere` (true when it applied) for Home's name.

**D4. The encoding: `RouteCode`, the choices in force and a version.** `Analysis/RouteCode.cs`.
- `string Encode(RoutePrefs inForce)`, `RoutePrefs? Decode(string code, int cap)`. Canonical JSON, fixed order:
  `{"v":1,"choice":"balanced","switchLevel":null,"pins":[{"place":"Kedge Keep","difficulty":3}],"fitToken":true}`.
  Pins by the game's base zone name. Never a leg, an hour, a level from, a relevel key, a name or a time.
- Fastest from here encodes as `"choice":"fastest"`: the code is what rebuilds this route, and which relevel it was
  picked on is this PC's business. `RouteAnswer.Code` is the code of the choices that made it.
- It is not the settings.json entry: the entry is this PC's (it has `fastestFor`, no version, and gains fields); the
  code is the four fields and `v`. Both read through `RoutePrefs.Check`, the one check.
- `v` rises only when a field changes meaning or a new field must be read to rebuild the route; an added field whose
  default rebuilds old codes the same keeps it. `Decode` returns null for a higher `v`, a word it doesn't know (unlike
  settings, a shared route is never read as another one), anything `Check` refuses, or text over 2,000 characters.
- "The same answer": the code and the same data on hand give the same `RouteInputs.Key`, so the same answer object.
  Other data (a later day, another PC) gives that data's route for these choices, by design (rule 1).

**D5. What the answer carries.** `RouteAnswer`: `Key`, `Code`, `Choice`, `Name`, `FastestFromHere`, `From`, `To`, and
- `Stops`: legs and token runs in the order played, each with place, name, difficulty, from, to, hours, T5-eq,
  `LevelsPerHour`, `T5PerHour` (null with no hours), run, token, pinned, source, its words. The page divides nothing.
- `Hours`, `T5`, `Moves`, `TravelHours`, `MinutesPerMove`: the route with the token.
- `Card`: hours, T5-eq, moves, `highTo` of the same inputs without the token's stops. The three cards are `RouteFor`
  of the same inputs with each `Card` strategy; `RouteCards.Of(the three)` adds what compares them: `words`
  (`WordsWhereItDiffers`) and `less`, the line "3.6 h and 215 T5-eq less than Most motes" (null when it isn't less).
- `Token`: `Hours` and `T5` = the route's minus the card's, signed, the one definition behind the card's line, the
  page's `token.extraHours` and the switch's total; null when the round is done, the fit is off, no place has numbers
  or both round to nothing. `Line` and `SwitchWords` are the designer's words, made by `RouteWords.TokenLine` and held
  by `RouteWordsTests` with the spec's five examples. Each chip keeps its own price (`Fits`), which needn't add up.
- `Strip` (a box for each place in a row: place, from, to, hours, token), `Curve` (hours from now and level, from
  `(0, From)`), `DifficultyRuns`, `NoHoursFrom`/`To`, `SharedLevels`, `Pins`.
- Page data, Ask: today's fields, and `choices[].token` (`line`, `hours`, `t5`), `choices[].less`,
  `legs[].levelsPerHour`/`t5PerHour`, `token.switchWords`, `strip`, `fastestFromHere`.
- Page data, Home: `bandHome.toGo` = `answer.Ahead(the relevel's active hours)`: `hours`, `t5`, `stops`, `strip`,
  `projection` (the curve moved to the relevel's hours, in the engine), `runs`, `noHoursFrom`/`To`, `sharedLevels`,
  `moves`, `minutesPerMove`, `name`. `legs` and `fastestToGo` go. `UsedRouteReadsTheSameEverywhere`'s `HomesStops`
  then reads `toGo.stops` with each stop's own `run`: the same comparison, now in the order played (as written,
  legs then runs can't equal Ask's order with a run at 41).

**D6. The tests still to write,** first in their part, failing:
- Part 1, `AnEncodedRouteRebuildsTheSameAnswer`: Balanced with a Kedge Keep D3 pin on the report's relevel:
  `RouteAnswerFor(Decode(a.Code, cap))` is the same object as `a`; with `FastestFor` in force the code decodes to
  Fastest with no `FastestFor` and doesn't contain the relevel's key; `Decode` is null for `"v":2`, an unknown word,
  nine pins and 2,001 characters.
- Part 1, `FastestFromHereHoldsForThisRelevelOnly` (new): with `FastestFor = FastestFromHere()` the answer is the
  Fastest pick's, stop for stop, pins and token kept; with another relevel's key it is Balanced's; what `route` and
  `routeChoice` save has no `FastestFor`.
- Part 2, `FastestFromHereIsEveryonesRoute`: page data with it saved: `route.choice` is fastest, `bandHome.toGo.stops`
  are `route.legs`, and the snapshot's first Next option is the first stop's place. A Home page test: the click posts
  `setting` `routeFastestFromHere` and writes no `routeChoice:` key.
- Part 2, `TheNextLineIsTheRoutesAnswer`: `reinc.journeyRaces.next.routeMinutes` = `route.hours` × 60 × `next.scale`,
  `routeT5` = `route.t5` × `next.scale`, and `legMinutes` are `route.strip`'s boxes one for one.
- Part 2, `HomePageTests` on the answer: with `toGo.hours`, `t5`, `strip` and `projection` set to values no sum of
  its stops gives, Home draws those values: "to go", the T5-eq, the strip's boxes, Up next, the chart's last point.

**D7. Two parts, about 150k each.**
- Part 1, the engine's answer for Ask: D2, D3 (the field, `Check`, `FastestFromHere()`, the setting in
  `App.Settings.cs`), D4, the cards and token line (`askroute.js` draws `token.line`, `less`, `switchWords`, the leg
  rates: its three sums go), the two new shots. Green at its end: `ACardReadsTheSameWhicheverChoiceIsPicked`,
  `ACardAndItsTokenLineAddUpToThePick`, `TheRouteAfterUseIsItsPreview` and D6's two. Still red: part 2's.
- Part 2, every other view: `BandHomeFor` takes the answer (`ToGo`; the detector reads its difficulty by level, which
  pays debt's "finds off-route play against Balanced"); its `Plan()` has no caller left and goes with it (this
  replaces Not doing's `BandHomeFor.Plan`); on the beta `JourneyRace.For` gets the answer's minutes, T5-eq and strip
  minutes and `NextRanking.Leveling` its first two stops (the options' own rates stay: place-one-answer); the App
  mirrors the saved entry and the beta switch into `TrackerOptions` (`Route`, `Routes`, never saved, set in the
  statement that saves them, as `Goal` is) and `MainWindow.Refresh` passes that same reference; `home.js` draws
  `toGo`'s fields and Up next `route.strip`; the click; the release note, docs/code-map.md, docs/model.md's rows.
- Off the beta nothing moves: `Ask.Chain` on Home, `Journeys`' ETA and the off-beta page sums stay (Not doing).

**D8. Limits and cost.** `_routes` holds 24 answers and clears when full: a page data reads up to 4 (the cards and a
Like you play or row in force), a look as many, and an old key never hits again. A new key now costs three token
searches where it cost one (each card's line needs its own fit), on the tracker thread, when the page data is built;
the overlay asks for the answer in force alone. Part 1's engineer times a cold `RouteInForce` on the report's relevel
and on 1 to 50 with four token places missing, writes both here, and stops to ask above 3 s: moving the fits off the
tracker thread is a decision, not a quiet cut.
**D8 timing (part 1, 11-25, the test data's relevel, Debug build, cold):** a cold `RouteInForce` on the report's relevel 0.23 s including JIT (warm: 0 ms, the cache); on 1 to 50 with the report's 4 token places still to fit 0.02 s (its cells cover levels 35 to 50 only, so this is a floor, not a real player's 1 to 50). Both far under 3 s: the fits stay on the tracker thread. A real database was not timed.

## Where
- `src/EqlPathfinder.Engine/Live/TrackerService.Queries.cs`: `RouteInForce`, `RoutePreview`, `_routeCache`'s hand-built key
- `src/EqlPathfinder.Engine/Live/TrackerService.Band.cs`: `BandHomeFor` (`Plan()`, its model and level)
- `src/EqlPathfinder.Engine/Analysis/RouteShape.cs` (`RoutePrefs`, `Shape`, `AskFor`, `ReincToken`), `RouteModel.cs`, `BandCompare.cs` (`Ahead`, `RouteAhead`)
- `src/EqlPathfinder.Engine/Analysis/JourneyRace.cs` (`NextRace`), `NextRanking.cs`, `Journeys` `EtaHours` (overlay)
- `src/EqlPathfinder.Engine/Pages/PageData.cs`, `Pages/RoutePreviewAnswer.cs`; `src/EqlPathfinder.App/AppSettings.cs` `Routes`, `App.Settings.cs`
- `src/EqlPathfinder.App/web/js/home.js` (`bandRoute`, `sameInARow`, `bandProjection`, the `data-offroute` click), `askroute.js` (the cards' differences, token chips' sum)

## Reviews

- designer: one must fix: Home sent the route to Guk for one level beside "Kedge is clearly faster", unexplained. It is a token place, so Home's strip, splits and Next line now mark it with ◆. Should fix: the draft shot hid the cards and named the wrong route; the off-route shot's banner contradicted its route; the release note didn't say what the farm setting changes and used "-". All fixed (8c4b442, 7a952b5, 651f69c).
- architect: rule 15 and D1-D8 met. One must fix: the overlay's Next cache key left out the route in force, so it kept the old route after Use, a pick or Fastest from here, and 221eb2f had dropped the overlay assertion that would show it. The key now holds the route, the assertion is back with a before-and-after snapshot, and NextRanking matches the route's places with or without "The" and shows a route stop with one visit (2f10caa, read by the lead). Should fix: the Fastest-used test checked only the name, now the stops; a pin's full name changed the key after a round trip, now encoded as checked (`APinUnderAFullNameRoundTrips`). Both fixed in 2f10caa.
