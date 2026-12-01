# Routes you can shape: your choice, pinned dungeons, the reinc token and travel

**Why:** Today Ask's route is "Level from A to B, Fastest | Count motes too", and nothing remembers how you like to level.
After (beta only): Ask's first question is **Your route**: Most motes, Balanced or Fastest with their hours and T5-eq in
your numbers, dungeons you pin, the reinc token's places (5 of 8), travel between places, and **Use this route**, which
Home and the overlay then follow. Settings and the tour ask how you like to level. Reports #20 and #22, roadmap
reinc-token. Design signed off 11-25: [routes-design](routes-design.md) ("How you choose", "The personal choice", "Ask:
building your route", "Beta"); its words and mock-ups are this branch's "What the player sees", not copied here. The
numbers come from [route-model](route-model.md) (`RouteModel`).
**Players:** all, in the beta. Worst for the new player (no finished relevel, no numbers for a pin, no moves in the log)
and the player old to the game (a token round started before `/log on`).

## Split (the user's answers, 11-25)
This branch is the engine and the Ask page. Settings, the tour step and the beta notice go to **routes-shape-settings**
(queue Inbox 12), which builds on the architect's decisions below (keys, notice id, tour). Their Done-when lines stay
here, marked "next branch". Farm rate stays 50 T5-eq/h. Travel is a fixed 5 min a move, worded as a guess until the logs
have 5 moves; nothing new is sent. "How you level" is saved per character. Home's route line and token chip stay with
compare-by-band; home.js is untouched here. The release note comes with the Ask page (part 2).

## Done when
- [x] The choice in force: what was saved; nothing saved is Like you play; Like you play, or nothing, with no finished relevel is Balanced; a row needs its level - `TheChoiceInForceIsTheSavedOneAndLikeYouPlayNeedsAFinishedRelevel`
- [x] A choice word this version doesn't know (See the world, from routes-explore) reads back as Like you play, its pins and switch kept, and nothing throws - `AChoiceFromALaterAppReadsBackAsLikeYouPlayAndKeepsItsPins`
- [x] Like you play keeps each level at the difficulty your last three finished relevels played it at most (a tie: the newest), with no route when none is finished - `LikeYouPlayKeepsEachStretchAsYourLastThreeRelevelsPlayedItMost`, `WithNoFinishedRelevelLikeYouPlayHasNoRoute`
- [x] A pin lands on its cheapest level and says what it adds, 0 when the route already goes there; a pin with no difficulty takes the cheapest one for the choice; a pin with no numbers waits and changes nothing - `APinIsPlacedAtItsCheapestLevelsAndSaysWhatItAdds`, `APinWithoutADifficultyTakesTheCheapestOneForTheChoice`, `APinWithNoNumbersWaitsAndLeavesTheRouteAsItWas`
- [x] Each move between places costs its minutes in the route's hours, and the route takes a detour only when it saves more than its moves cost (#22) - `EachMoveBetweenPlacesCostsItsMinutesAndAShortHopIsNotWorthTwo`
- [x] Travel is your median minutes from a crawl's end to the next zone-in at another place, once your logs have 5 such moves (a break of an hour or more is not one); under 5, the default, marked not yours - `TravelIsYourMinutesAMoveOnceYourLogsHaveFiveMoves`
- [x] The token's 8 places are configuration with a date and 5 earn one - `TheEightPlacesAreConfigurationAndFiveOfThemEarnAToken`
- [x] The token's count is the game's own lines: a listed crawl before the quest, a repeat, a non-listed place count for nothing; the lines count in the crawl's second whether they come before or after its own - `TheTokenCountsTheGamesOwnLinesNotTheList`
- [x] The token given ends the round, and the next round starts from 0 - `TheFifthPlaceEndsTheRoundAndTheNextStartsFromNothing`
- [x] "Fit the rest into this relevel" places the cheapest missing places the token still needs and says its price; off, none - `TheTokenSwitchFitsTheCheapestMissingPlacesAndSaysItsPrice`
- [x] Old logs re-read for the token's lines: the version raised and the hash set, the note `reread: true` - `RereadGuardTests`
- [x] Ask (beta): Your route with the three choices, their hours and T5-eq, Other switch levels with Use on each row, pins with where they landed and their cost, the token card, travel, Use this route; a pick previews and only Use saves - seen in ask-route.png
- [x] Balanced's line names its price and the farm rate behind it, both sent by the engine: `Balanced keeps D4 while each extra hour there earns 100+ T5-eq: twice the 50 T5-eq/h a trio farming motes usually earns.` The rate stays 50 (the user, 11-25) - `RouteWordsTests`, seen in ask-route.png
- [x] Each leg says whose numbers its time rests on (`your visits`, `players who share`), each token chip and row the engine's words, and the token card names the missing places with no numbers when fewer have them than the token needs, saying its count is from your log - `RouteWordsTests`, seen in ask-route-new-player.png
- [x] Use this route saves per character and the page data carries the route in force (choice, legs, pins, token) in the beta only - `PageDataTests` lists the new field, seen in ask-route.png after Use
- [x] Moved to routes-shape-settings: Settings → How you play: How you level with the trade under it, a row from Ask as a fifth button - seen in settings-how-you-play.png
- [x] Moved to routes-shape-settings: The tour's How you level step, Like I play preselected, saved as the tour's other answers are - seen in welcome-how-you-level.png
- [x] Moved to routes-shape-settings: Home's one-time beta notice with the four choices and Later (Later keeps Like you play) - seen in home-beta-notice.png
- [x] Moved to routes-shape-settings: Ask's From and To steppers, so a route can start or end at a level the player picks (the user, 11-25)
- [x] Off the beta: Ask, Settings, the tour and Home as on main - `PageDataTests.EveryPageGetsTheDataMessageItGotBefore`, main's and the branch's `--snapshot` shots alike

## Edge cases (docs/quality.md)
- **Nothing yet:** no finished relevel: Balanced. No cells for a pin: `Sky: pinned. Placed once there are numbers.`, the
  route as without it. No moves: the default travel. No token line yet: 0 of 5, all eight missing.
- **Too little:** under 5 moves, the default, never one move's minutes. One or two finished relevels: Like you play uses
  those. Fewer missing places with numbers than the token needs: fit those, and the card says which have no numbers.
- **Play the log never saw:** a round started before `/log on` reads fewer places than the Quest Log: the count is
  never more than the game's lines, and the card says it's from the log. Never inferred from the list.
- **A state the app never builds:** token and travel tests read crawls through `PathfinderEngine`, not hand-made visits.
- **Same name, different thing:** a pin is a place's base name (`Kedge Keep`), so `Kedge Keep D0` and `D4` are one pin
  with a difficulty or none. Hole is `The Ruins of Old Paineel`. A `- Solo` instance of a listed place: the game's line
  decides the count; for routing it counts only if a log shows it counted (the engineer checks; otherwise not).
- **The rules change:** Kunark on 12-08 swaps the 8 (a dated row, as the cap is). Until Kunark's list is in the
  configuration, from 12-08 the count still reads the game's lines, and the switch routes to none. The cap is never 50
  in code (route-model). Like you play's relevels before the 11-10 patch count like any other.
- **Old versions in the field:** an older app ignores the new settings; a newer word reads as Like you play here.
  Leaving the beta keeps choice and pins. Nothing new is sent, so the job and the community file don't change.
- **Starting and stopping:** Use this route during the first read saves; the route in force fills in when it ends.
- **A message that isn't the page data:** Ask's preview is its `ask` answer; Use saves through `setting`, then a data message.
- **WebView2, window size:** the pin box is a combobox like `#upItem`, never a `<datalist>`; Ask's cards fit 1,150 px at 150%.
- **Something leaving the PC:** pins, the choice and the token stay on this PC; sharing and usage are unchanged.

- **A relevel ends at the ding to the max level** (design rule 25): a shaped route covers levels From to To-1, so its hours stop at the ding to the cap (`To`) and the cap bar is never a level - `ARoutesHoursStopAtTheDingToTheCap`.

## Gaps noted
- **From and to steppers** (the user chose to add them, 11-25): Ask's route runs from the level you are at to the cap, with no way to change either end. They go in routes-shape-settings (queue row 4).

## Not doing
- Home's verdict, "to go", splits, the race, the off-route notice, the overlay's rows: compare-by-band.
- Seeing the world and exploring thin places: routes-explore (the saved choice leaves it room). Help: routes-help.
- "Most motes until your upgrades are covered", "Fastest before a campaign date" (later, optional).
- Sending travel or pins to the community file.

## For the architect: what's stored (Decisions needed before code)
1. **The saved choice:** where (settings.json per character, as `NewCampaigns`, or pathfinder.db), its shape (a word,
   so See the world fits; a row's switch level), and whether the tour's preselected Like I play is saved or left unset.
2. **Pins:** by base place name with an optional difficulty; a limit; what happens to a pin whose place is renamed.
3. **The tour question and the beta notice:** the setting key, and how "Later" and an untouched tour step are kept.
4. **The token's facts:** the game's lines kept as facts (on the visit, in `visits.json`, or a table of their own), the
   reread version, and that the 8 are dated configuration.
The stubs in `RouteShape.cs` (`RoutePrefs`, `RoutePin`, `RouteAsk`, `ShapedRoute`, `Travel`, `ReincToken`) are
placeholders so the tests compile: the decisions may rename them, and the tests follow in a commit of their own.

## Decisions
Architect, 11-25. They hold for either farm rate (the entry keeps words and levels, never a rate or hours), whether or
not travel is ever sent, and whether Settings, the tour and the notice ship here or in a second branch: the keys, the
notice id and the shapes below are fixed here, and a second branch adds pages only.
- **The saved choice: settings.json, `AppSettings.Routes`,** one `RoutePrefs` per character (Name_server), found ignoring
  case as `BankFor` does. Not pathfinder.db: a re-read rebuilds it and a preference isn't in the logs (as
  `EnteredCounts`). Shape as the stub: `Choice` a word (`likeYouPlay`, `mostMotes`, `balanced`, `fastest`, `row` with
  `SwitchLevel`), `Pins`, `FitToken`. See the world is one more word and fields of its own. A word this version doesn't
  know stays in the file as written and reads as Like you play in `RouteShape.InForce` alone; only the player's pick
  replaces it.
- **No entry means the player never chose.** Every pick writes its word, Like you play too. An untouched tour step and
  Later write nothing, so a later change of the default reaches only those who never chose.
- **Writing it:** two `setting` keys through one engine check (a known word, a level inside the cap, the pins' rules):
  `routeChoice` (Settings, the tour, the notice: the word changes, pins and switch stay) and `route` (Ask's Use: the
  whole entry). The app replaces the entry and never edits its list, because the tracker thread reads it inside a
  query. On a first run `_service` is null: the tour passes its own character key, as `SaveCounts` gets it. An older
  build that saves settings.json drops `Routes`; updates never go down a version (`IsDowngrade`), so only a
  hand-installed old build does.
- **Pins:** the game's base zone name as `Visit.BaseZone` has it (`The Ruins of Old Paineel`) and a difficulty 0 to 4
  or none. One pin a place: a second replaces the first. Pins, the token's list and `RouteModel`'s places (`Ruins of
  Old Paineel D4`) meet through one function, `LevelingSegment.ZoneName` on both sides, ignoring case. At most 8, in the
  engine check: each is a stop the solver must place on top of up to 5 token places in about 50 levels. It counts
  every pin, since which ones are free changes with the numbers. Ask's box goes disabled on the engine's flag, with no
  new words. A renamed place's pin matches no cell: it stays saved and reads as the no-numbers pin until ✕. No alias
  list until the game renames a place.
- **The tour and the notice:** the notice's id is `how-you-level`, in `NoticesSeen` (per copy). It shows when routes
  show, the id isn't seen and this character has no entry: one flag from the engine on the page data's route field.
  Any button marks it seen, a choice also posts `routeChoice`, Later posts nothing more. A tour card posts
  `routeChoice` when clicked, as the Usage step does. `MarkTourFinished` adds the id only when that tour showed the
  step: a new player's tour on a release build doesn't, and their first beta Home asks. `TourVersion` stays 1.
- **The token's lines: `EngineState.TokenLines`,** one entry for each log second that holds any of the three lines
  (exact task and item names): its time, assigned, how many updated, given. Kept wherever the player is. It lives in
  the checkpoint, so no table or column, and about 6 entries a token. Not on the visit: the lines name no place, so
  pairing one with a crawl is a reading, and a line outside a crawl (a bought token, if the game writes the same line)
  would be thrown away. The roadmap's open questions can then be answered without a second re-read.
  `ReincToken.Of(visits, lines, day)` pairs when shown: a place counts when its crawl ended in a second with an updated
  line, assigned starts a round at 0, given beside an updated ends one, anything else is kept and counts for nothing.
  The tests' `Read` hands back the state's lines too.
- **Re-read:** `EngineState.CurrentVersion` 20, or the next free one if another branch takes 20 first (the guard fails
  after the merge). `RereadGuardTests`' fixture gets a crawl with the three lines so the hash holds them. The note says
  `reread: true`: every player re-reads once, in the beta or not.
- **The 8 are `Expansion.TokenPlaces`** (rule 13): Classic's eight, Kunark's empty until known. The list is read only
  when a route is drawn, never by the tracker, so filling Kunark's is an entry and a test with no version raise.
  `ReincToken.Needed` stays a constant: no expansion moves it.
- **Travel:** nothing stored. `Travel.Of(visits)` works from the visits' ends and starts when shown.
- **Sent:** nothing new, and no new usage count (a `Feature` for Use this route would be one). privacy.html unchanged.
- **Taking it back:** a revert leaves `Routes` unread and a checkpoint at 20, which 19 reads as current (`NeedsRebuild`
  is `<`). The next raise after a revert takes 21.
- **compare-by-band:** this branch owns the route in force (`RouteShape.InForce`, the page data's route field) and
  leaves home.js alone: the notice is notices.js, in the `#homeNotice` that exists. compare-by-band reads that field,
  never the settings (rule 12), and whichever merges second replaces the other's stand-in.

## Where
- Engine: `Analysis/RouteShape.cs` (new: the choice in force, Like you play, `Shape` over (level, place, difficulty) with
  pins, token places and travel, by dynamic programming on `RouteModel`'s cells), `Analysis/RouteModel.cs`;
  `Parsing/LineParser.cs`, `Tracking/Tracker.cs`, `Tracking/Records.cs` (the token's lines), `EngineState.CurrentVersion`;
  `Pages/AskPage.cs`, `Analysis/Ask.cs` (`AskQuery`), `Pages/PageData.cs`, `Live/TrackerService.Queries.cs`.
- App: `AppSettings.cs`, `App.Settings.cs` (`ApplySetting`, `SettingsForPage`), `WelcomeWindow.xaml.cs`, `web/welcome.html`.
- Pages: `web/js/ask.js`, `settings.js`, `notices.js`, `app.css`; `DevSnapshots.Run` for the shots.
- Tests: `tests/EqlPathfinder.Engine.Tests/RouteShapeTests.cs`, `PageDataTests.cs`, `RereadGuardTests.cs`.
- Docs: `docs/code-map.md`, `docs/calculations.md`, `docs/log-formats.md` (the token lines read), `docs/roadmap.md`.

## Reviews
- Architect: 11-25, two must fix (the farm-rate source words and threshold come from the engine; the token card names places with no numbers and says its count is from the log), three should fix, three debt lines (3e1fce9); all fixed in 29f6dba, c84f12f and bff5da6 (the shape takes 1.5-1.8 s with the token's places on made-up numbers of a long history: kept until what it reads changes, and only the choice in force searches them).
- Designer: 11-25, Ask's Your route on fresh renders: 1 must fix (where each leg's time comes from), 7 should fix (waiting label, token card wrap, bar colours, way back to Like you play, Balanced line, Balanced row, demo moves and new-player shot); off the beta, Ask byte-identical to main; all fixed in 29f6dba and c84f12f.
