# Routes you can shape: Settings, the tour, the beta notice, and From and To on Ask

**Why:** In the routes beta, only Ask can set how you like to level, and Ask's route always runs from the level you
are at to the cap. After (beta only): Settings → How you play asks How you level, the tour has a How you level step,
and a beta player past the tour gets a one-time notice on Home. Ask's Your route gets From and To steppers, so you can
look at a route that starts or ends at a level you pick (the user, 11-25), for a look only: the route Home follows
still runs from your level to the cap. Split from [routes-you-can-shape](routes-you-can-shape.md); the keys, the
notice id and the tour are its "## Decisions".
**Players:** all, in the beta. Worst for the new player (no level known yet, no finished relevel) and the player at
the cap (their route is the next relevel, 1 to the cap).

## What the player sees

*The designer, 11-25.*

### Settings, the tour and the beta notice: as signed off

Designed and signed off in [routes-design](routes-design.md), "The personal choice: where it lives, its default" and
"Beta". Its words and mock-ups are this branch's, not copied here:
- **Settings → How you play:** `How you level`, `Like you play | Most motes | Balanced | Fastest`, the trade under it,
  a row from Ask as a fifth button `Yours: D4 to 45` -
  [settings-how-you-play.png](routes-design/settings-how-you-play.png).
- **The tour's How you level step,** after Reincarnations, `Like I play (recommended)` preselected -
  [tour-how-you-level.png](routes-design/tour-how-you-level.png).
- **Home's one-time beta notice,** `New in the beta: your route`, the four choices and `Later` -
  [home-beta-notice.png](routes-design/home-beta-notice.png).

What each button writes, when the notice shows and what Later keeps: routes-you-can-shape "## Decisions" (`routeChoice`,
`how-you-level` in `NoticesSeen`, an untouched tour step and Later write nothing).

### Ask: From and To on Your route

Today the question line reads `Your route from 35 to 50`, plain numbers. After, the two numbers are steppers, the
same `.stepper` as Mote farm at my level and the old Level from A to B, with a `Try` row of `.askpre` chips under
them (the old question's `pres()`).

![Your route, at its default: 35 to 50](routes-shape-settings/main-ask-steppers.png)

![Your route with To moved to 40: a look at 35-40](routes-shape-settings/main-ask-steppers-moved.png)

*The second picture's numbers were cut by hand from the first's. In the build, everything below the question follows
the range: the cards' words (`quicker places 35–37`), the token chips' `(route, 47–49)` and the move count too. The
line beside Use is the words below, not the picture's.*

**The question line:** `Your route from [− 35 +] to [− 50 +]`, then the trio as today (`RNG/ENC/BST at +30% XP to
level`). The buttons' names for a screen reader: `From one level lower`, `From one level higher`, `To one level
lower`, `To one level higher`.

**Defaults:** From is the level you are at; To is the cap. They are the route in force's own `from` and `to`, so a
player at the cap, or one whose level isn't known yet, starts at 1 (the next relevel). The cap is the data's (50, 55
from Kunark), never a literal.

**Limits, and From never reaching To:** as the old question. From runs 1 to cap−1, To runs 2 to the cap. Stepping From
up onto To pushes To up one; stepping To down onto From pushes From down one. At a hard end the button is disabled
and dims (new: `.stepper button:disabled`, `color: var(--dim)`, no hover), so a click that can't do anything doesn't
look like it can.

**Try chips:** `Try` `35–50` `1–50`: the default range and the whole relevel, the one that's on marked as `.askpre.on`.
From Kunark (cap 55) a third, `50–55`, the new levels. Chips that are the same range show once; with only one left and
the range at its default, the row is hidden (at the cap, before Kunark: nothing but `1–50`, so no row). The default
chip is the way back: no separate reset.

**What a step does:** the number changes at once, and Ask asks the window for the route over the new range with the
draft as it stands (choice, pins, token switch). Until it answers, the cards and the answer stay as they were, faded,
as a pick does today (`.stale`). Then everything below the question is for that range:
- the cards' hours, T5-eq, their words and Most motes' difference;
- `Other switch levels`: rows whose switch level is inside the range, plus the saved row if there is one;
- pins: where each lands inside the range. A pin with no numbers in the range: `Kedge Keep: pinned. No numbers for it
  at 45–50.` (the route as without it; the pin stays);
- the token card: its count (`Next reinc token: 0 of 5`) and the eight chips' ✓ are from your log and never move;
  `(route, 47–49)` shows only for places on the shown route, and `Fit the rest into this relevel`'s price is for the
  shown range;
- the answer: `≈ 1.6 h` with `35–40 on Like you play`, the bar's ticks from 35 to 40, the legs, the moves and travel.
  Hours stop at the ding to To (design rule 25), as they stop at the cap today.

**Use this route, while a stepper is off its default:** Use saves what it saves today (the choice or row, the pins,
the token switch) and never the range. The route in force, Home and the overlay always run from your level to the
cap. The range stays where you put it after Use, and the line beside the button says both things in one line:

| State | Line beside Use |
|---|---|
| Range at its default | as today (`This is your route: Home follows it.`, `Home follows it once you use it.`, `Working it out…`) |
| Range moved, nothing new picked | `A look at 35–40: Home follows your route from 35 to 50.` |
| Range moved, a new pick previewed | `A look at 35–40: once you use it, Home follows Balanced from 35 to 50.` |
| Range moved, waiting | `Working it out…` |

A row's own Use button in Other switch levels is the same: it saves the row, never the range.

**When the range resets:** on leaving Ask (as the refusal line does, `routeLeft`), and on the app's start. Nothing is
stored: Ask always opens on your level to the cap, so Home's `Change →` lands on the route Home is following. While
the range is at its default it follows your level (a ding at 35 makes it 36–50); once moved, it stays where you put it,
and the default chip follows your level.

**Edge cases:**
- **From ≥ To:** never; the push above.
- **At the cap:** 1–50, From's − disabled, To's + disabled, no Try row (one chip). Stepping From up looks at a later
  part of the next relevel.
- **New player:** no level known: 1 to the cap, as at the cap. No finished relevel: the cards as today (Balanced in
  force). With no numbers anywhere in the range, the answer is today's `No route yet` with the range's levels
  (`…numbers at levels 45–50 yet.`), and the steppers and chips stay, so the player can move back.
- **A range with gaps:** today's words, for the range (`for 4 of 5 levels`, `No numbers at 51–55: the hours leave
  those levels out.`).
- **The window couldn't work out the range:** the range goes back to its default and the line says `Couldn't work out
  levels 35–40, so Ask is back on 35–50.` (`.warn`, as today's refusal).
- **Kunark:** a range inside 51–55 says the usual XP there, as the trio line does today for new levels.
- **Off the beta:** today's Level from A to B, unchanged.
- **The window at 150%:** the question line wraps as `.askq` does today; the Try row sits under it.

**Reused:** `.askq`, `.stepper`, `pres()` with `.askpre`/`.askpre.on`, `.stale`, `.ak`, `.warn`. **New:**
`.stepper button:disabled`, the From/To step handling for Your route, the four lines above.

## Done when
*qa, 11-25. The user's answers on the designer's questions: Use stays on while moved and saves choice and pins only;
the range resets on leaving Ask; the Try row is in. Page tests are in `RouteRangePageTests.cs`, engine tests in
`RouteRangeTests.cs`.*
- [x] Settings → How you play: How you level with the trade under it, a row from Ask as a fifth button - seen in settings-how-you-play.png
- [x] Settings' choice posts `routeChoice` with its word; a saved row reads `Yours: D4 to 45` - `SettingsHowYouLevelSavesTheWordItShows`, `SettingsShowsASavedRowAsAFifthButton`
- [x] The tour's How you level step, Like I play preselected - seen in welcome-how-you-level.png
- [x] The tour's card posts `routeChoice` under the tour's key; finishing marks `how-you-level` seen only when the step showed - `EQLPATHFINDER_SELFTEST=tourmark` (App.SelfTests.cs, run with `EQLPATHFINDER_DATA`): MarkTourFinished with the step shown and not, three PASS lines
- [x] Home's one-time beta notice with the four choices and Later - seen in home-beta-notice.png
- [x] The notice shows on the beta when you never chose, and not once you have - `TheBetaNoticeAsksHowYouLevelWhenYouNeverChose`, `NoBetaNoticeOnceYouHaveChosen`
- [x] A choice in the notice saves it and marks it seen; Later only marks it seen - `PickingInTheBetaNoticeSavesItAndMarksItSeen`, `LaterInTheBetaNoticeSavesNothing`
- [x] Ask's Your route: From and To steppers at your level and the cap, the Try row with the default chip on - seen in main-ask-steppers.png; `YourRouteOpensOnYourLevelToTheCapWithTheTryRow`
- [x] A step asks the window for the route over the new range, and waits - `MovingToAsksForThatRangeAndWaits`
- [x] The window's answer is the route over the range asked, and the route in force still runs from your level to the cap - `APreviewOfAMovedRangeRunsOverTheLevelsAsked`
- [x] A range the engine can't read (From ≥ To, outside 1 to the cap) is answered with its key and no route - `ARangeTheEngineCannotReadIsAnsweredWithNoRoute`
- [x] A moved range: the cards, the answer's hours, `35–40 on …`, the bar's ticks and the legs for that range - seen in main-ask-steppers-moved.png and main-ask-steppers-moved-use.png (the line beside Use)
- [x] A moved range: the line beside Use names the look and the route Home follows - `AMovedRangeSaysItIsALookAndWhatHomeFollows`, `APickOnAMovedRangeSaysWhatHomeWillFollow`
- [x] Use while moved saves the choice and pins, never the range - `UseOnAMovedRangeSavesThePickAndNeverTheRange`
- [x] Leaving Ask puts the range back to your level and the cap - `LeavingAskPutsTheRangeBack`
- [x] At its default the range follows a ding - `ARangeAtItsDefaultFollowsADing`, and a range put back on its default does too - `ARangePutBackOnItsDefaultFollowsADingToo`
- [x] A range the window refuses goes back to the default, with the warning line - `ARangeTheWindowRefusesGoesBackWithAWarning`
- [x] Stepping To down onto From pushes From down one - `SteppingToOntoFromPushesFromDown`
- [x] At the cap: 1 to the cap, From's − and To's + dimmed, no Try row - seen in main-ask-steppers-at-cap.png; `AtTheCapTheHardEndsDoNothingAndThereIsNoTryRow`
- [x] From Kunark the Try row has the new levels, `50–55` - `FromKunarkTheTryRowHasTheNewLevels`
- [x] Ask's Use and Settings save to the character being tracked, the tour's key only before there is one - `TheTrackedCharacterOwnsTheRouteSettingOverTheToursKey`, `TheWindowAsksTheEngineWhoseRouteASettingChanges`

## Edge cases
- **Nothing yet (new player):** no level known, From is 1, as at the cap; no finished relevel, Balanced in force and the
  notice still asks (no entry). A range with no numbers keeps the steppers and the Try row under `No route yet`.
- **A state the app never builds:** the at-cap and Kunark page runs hand-set `route.from`/`route.to`; the page reads
  only those two, and the engine's own at-cap `from = 1` is RouteInForce's, tested already.
- **Same name, different thing:** the preview's key carries the range, so a late answer for 35–50 is never shown on
  35–40 (the key mechanism, `routePrev.key`), and the engine's kept route (`_routeCache`) is keyed by the range too, so a
  moved preview never comes back as the page data's route.
- **The rules change (Kunark):** the cap is the route's `to` at its default, never 50 in the page; From's top is cap−1.
- **Old versions in the field:** `route` stays the entry alone; an older build reads an entry with no range, as today.
- **A second copy:** the notice's seen id is per copy (`NoticesSeen`), the choice per character (`AppSettings.Routes`).
- **Starting and stopping:** the range lives in the page only; a restart opens on the default.
- **A message that isn't the page data:** the preview's answer stays `{kind: "routePreview"}`; a data message while
  moved keeps the range and moves only the default chip.
- **Window size and scaling:** 150%, the question line wraps, the Try row under it (screenshot).

## Not doing
- Storing the range, or letting Home or the overlay follow one. Off the beta, the old Level from A to B is untouched.
- A test of the tour's card in the harness: welcome.html is its own window; the self-test and the screenshot prove it.

## Where
- `src/EqlPathfinder.App/web/js/askroute.js`: `routeQuestion` (steppers, the Try row), the range beside `routeDraft`,
  `routeSet`'s post, `routeLeft`, `routeRefuse`, the line beside Use in `askRoute`. `app.css`: `.stepper button:disabled`.
- `src/EqlPathfinder.Engine/Pages/RoutePreviewAnswer.cs` (reads `from`, `to`) and `TrackerService.Queries.cs`
  `RoutePreview`/`RouteInForce` (a range in, its cache key).
- `src/EqlPathfinder.App/web/js/settings.js` (`#settingsBody [data-route-choice]`), `notices.js` (`how-you-level`,
  buttons `data-notice` = the four words and `later`), `web/welcome.html` and `WelcomeWindow.xaml.cs` (the step).
- `src/EqlPathfinder.App/App.Settings.cs` `ApplySetting`: whose key through `RoutePrefs.Owner` (RouteShape.cs).

## For the architect
- The steppers' message, as the tests assume: `routePreview` gains `from` and `to` only while the range is off its
  default, and the key is then the entry's JSON with `"from":F,"to":T` after `fitToken` (`JSON.stringify({...entry,
  from, to})`). At the default the message and key are today's. The engine's check: `1 ≤ from < to ≤ cap`, else no route.

## Decisions
Architect, 11-25. routes-you-can-shape's "## Decisions" stand (keys, notice id, `routeChoice`, the tour); these settle the range.
- **The message, as qa's tests assume.** `routePreview` gets top-level `from` and `to` only while the range is off its
  default, beside `route` and never inside it, so the entry Use posts can't carry a range. The key is
  `JSON.stringify({...entry, from, to})`, echoed as the engine gets it. At the default the message and key are today's.
  While moved, what's shown is the preview for the draft's key plus the range, even when the draft equals the saved entry.
- **The engine's check, in `TrackerService.RoutePreview(asked, int? from = null, int? to = null)`:** neither one means
  the default. Both, with `1 ≤ from < to ≤ CapNow`, is a range. One alone, a value that isn't a whole number
  (`RoutePreviewAnswer` reads it) or anything outside those bounds gets `route: null` with its key. From below the
  player's level is allowed (the `1–50` chip). A pick the entry check refuses is still null, as today.
- **`RouteInForce(prefs, (int From, int To)? range = null)`:** the page data calls it without a range, so Home, the
  overlay and the page data's `route` keep running from your level to the cap. With a range, `from`/`to` come from it,
  and `to` replaces `cap` everywhere below them: `AskFor`, `RouteWords`, `Rows` and the rows' tags, `RowName`,
  `SwitchWords`, `RunLegWords`, `NoNumbers` and the result's `to`, so hours stop at the ding to To. `RoutePrefs.Check`'s
  switch-level limit stays the game's cap.
- **The kept route is keyed by the range:** the resolved `from` and `to` go on `_routeCache`'s key. So a default-range
  preview shares the page data's entry, and a moved one can't come back as the page data's route. The fuse stays at 6.
  Every sixth new range costs one more shaping of the page's route, as a pick does today, and the comment says so.
- **Many steps, one shaping (rule 7):** clicking + fifteen times queues fifteen shapings of a second or two each on
  the tracker thread. `SendRoutePreview` numbers each message. Inside the query, one that's no longer the latest returns
  at once and posts nothing. The page waits only on its latest key, so nothing it reads changes, and qa's tests hold.
- **Stored, sent, who else reads it, taking it back:** nothing stored (the range lives in the page). Nothing new
  leaves the PC, and privacy.html is unchanged. Older builds never see the range. A revert leaves nothing behind.

## Reviews
- architect: 2 must fix: a range set back onto its default stopped following a ding and sat on "Working it out…" (`routeSetRange` now stores null at the default; `ARangePutBackOnItsDefaultFollowsADingToo` failed first); the tour's line was unproven (the `tourmark` self-test, three PASS lines). Engine, window, Use and privacy checked sound.
- designer: 1 must fix: the stepper's disabled buttons used an undefined `--dim` (now `opacity: .35`, seen in main-ask-steppers-at-cap.png); 1 should fix: Settings' How you level line starts `At +N% XP:` again (the engine sends `rank` and `xpExtra`); the moved shot now shows the line beside Use (main-ask-steppers-moved-use.png); shot names follow DevSnapshots. Settings' rule-19 line under the farm question went to docs/debt.md. Its question on Home's notice: per-level comparison shipped in v0.10.38, so the notice's words stand.
