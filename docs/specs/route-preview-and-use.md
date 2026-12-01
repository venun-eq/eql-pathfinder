# Ask's route: a pick previews, Use saves it, Home follows it

**Why:** In the beta (0.10.38), picking Most motes, Balanced or Fastest on Ask greys the route and says "Working it
out…" next to Use this route, and nothing changes after several minutes (report #29). And after Use this route,
"Home did not follow it" (report #30). After: a pick's route shows within a second or two and Use saves it; Home's
relevel card follows the route used, by name.
**Players:** everyone in the beta. Worst for a player mid-relevel, who is told "Home and the overlay follow it" and sees
Home keep the route it had before the beta.

## The cause (reproduced on this PC's 0.10.38 install, 11-25)
- **#29:** every preview throws. `MainWindow.SendRoutePreview` reads the message's `key` after
  `await svc.Query(...)`, by which time `OnMessage`'s `using var doc` has disposed the document:
  `ObjectDisposedException: Cannot access a disposed object. Object name: 'JsonDocument'`, logged as "route preview" ten
  times between 16:36 and 16:38, the minutes of the report. The throw is caught and logged, so the page never hears
  back, and Use stays off for any pick that isn't the saved one. A pick the engine's check refuses also gets no answer.
- **#30, two slips:** (1) `PageData.Build` builds the beta's message with `ReincarnationData(campaign, history,
  planner)`, without `routes: true`, so on the beta `reinc.bandHome` is always null and Home draws its route from
  before the beta (`reinc.home`, Ask's motes-or-fast answer). (2) Even with it, `TrackerService.BandHomeFor` solves
  Balanced whatever was saved: compare-by-band left "the saved choice" to routes-you-can-shape, which left Home to
  compare-by-band. This PC's saved entry is `likeYouPlay` (settings.json `Routes`), so Use did save.

## What the player sees

No layout changes, so no mock-up: three lines of words change, and one state is new. Today's shots are
`main-ask-route-draft.png` (a pick waiting), `main-ask-route.png` (the saved route) and `main-home-band.png` (Home's
route line).

### Ask: the line beside Use this route
The line keeps its place and its look (`.ak`, 12.5px, right of the button). Only the words change, and the overlay
leaves them: in this branch it doesn't follow the route (the routes work brings it back, with its words).

| State | Use this route | The line, exactly |
|---|---|---|
| Nothing saved yet (`neverChose`), no pick | on (saves the route shown) | Home follows it. |
| A route saved, no pick | off | This is your route: Home follows it. |
| A pick, its preview on its way | off, the route below faded (`.stale`, as today) | Working it out… |
| A pick, its preview back | on | Home follows it once you use it. |
| A pick the window can't preview (refused, or an error) | as with no pick: on only when nothing is saved yet | below, in `.warn` |

Before: "Home and the overlay follow it" in three of these, and "Working it out…" for ever on a pick with no answer.

### Ask: a pick the window can't preview (new)
The answer comes back with the pick's key and no route. Ask stops waiting at once and **drops the pick**: the cards,
pins and token go back to the route in force, unfaded, so the card that's on is the route below it, and Use is as it
was before the click. The line beside Use says what happened, in `.warn` (rule 21: something the player asked for
that didn't happen), one sentence:

- The pick was another card or a row: **"Couldn't work out Most motes, so your route is still Balanced."** (the
  card's own name from `ROUTE_WORDS`; a row by its name in the table, "D4 to 40, then fastest")
- The pick was a pin or the token switch: **"Couldn't work out that change, so your route is still Balanced."**
- The route in force has no name the page knows (a row no longer in the table): "…, so your route stays as it was."

"Your route" names the route in force: the saved one, or with nothing saved the default (Balanced, or Like you play
after a finished relevel). The line stays until the next pick, a Use, or leaving Ask; a data message's redraw keeps
it. A late answer for an older pick changes nothing (its key). Why drop the pick rather than leave it on with Use off:
a card left on over a route that isn't its own reads as chosen (rule 9), and clicking it again asks afresh, which is
the way out when a pick was answered during the first read of the logs.

### Home: the route line names the route used
`routeLine` (Home's relevel card, beta): `Your route: <name> (<how>) · Change →`, unchanged in look. `<name>` comes
from `bandHome.choice`, now the saved word, in Ask's card words, never the raw word:

| Saved | Home reads |
|---|---|
| `mostMotes` | Your route: Most motes (D4 all the way) · Change → |
| `likeYouPlay` | Your route: Like you play (D4 to 41, then D2 to 50) · Change → |
| `balanced` | Your route: Balanced (D4 to 44, then D2 to 50) · Change → |
| `fastest`, or "Fastest from here" picked on Home | Your route: Fastest (D2 all the way) · Change → |
| `row`, or a word the page doesn't know | Your route: D4 to 40, then D2 to 50 · Change → (its levels are its name, as in Ask's table) |

The brackets are the route's own levels (`runs`, as today). The engine sends the choice in force: Like you play, saved
or the default, with no finished relevel arrives as `balanced` and reads Balanced, as on Ask. "Fastest from here" stays
stored as "Fastest" and reads Fastest. Take the names from `ROUTE_WORDS` (askroute.js), so Ask and Home can't drift;
`bandRoute`'s comment ("Balanced, or Fastest") becomes "the choice used, or Fastest".

## Done when
- [x] A pick is answered with its key and its route - `RoutePreviewAndUseTests.EveryPickIsAnsweredWithItsKeyAndItsRoute`
- [x] A pick the engine's check refuses is answered with its key and `route: null` - `RoutePreviewAndUseTests.ARefusedPickIsAnsweredWithItsKeyAndNoRoute`
- [x] The window reads every message it hands an async handler before it first waits, or hands it a `Clone()` - `AppPageTests.AWindowHandlerReadsItsMessageBeforeItWaits`
- [x] Picking a card asks the window for its preview with the page's key, and waits - `RoutePreviewPageTests.PickingAChoiceAsksTheWindowForItsPreviewWithItsKey` (a guard: passes today, seen failing with the key changed)
- [x] A pick answered with no route stops "Working it out…", drops back to the route in force and says so ("What the player sees"), and Use can't save the pick - `RoutePreviewPageTests.APickTheWindowCannotPreviewStopsWorkingItOut`
- [x] Once the pick's preview is back, Use posts the whole pick as the `route` setting - `RoutePreviewPageTests.AnAnsweredPreviewLetsUseSaveThePickAsTheRoute` (a guard: passes today, seen failing with Use cut)
- [x] On the beta, Home's relevel card comes with the route in force - `RoutePreviewAndUseTests.OnTheBetaHomeGetsItsRelevelCardBesideTheRoute`
- [x] Home's relevel card follows the choice used: its `choice` is the saved word and its route ahead is that choice's - `RoutePreviewAndUseTests.HomesRouteAheadIsTheChoiceThePlayerUsed`
- [x] Ask's line under Use never says "overlay": "Home follows it." / "This is your route: Home follows it." / "Home follows it once you use it." - seen in main-ask-route-new-player.png, main-ask-route.png, main-ask-route-draft.png
- [x] A pick that can't be previewed: the card in force is on again, the route below unfaded, and the line reads "Couldn't work out Most motes, so your route is still Balanced." in the warn colour - seen in main-ask-route-refused.png (a new shot after ask-route-draft: `routeSet({ choice: 'mostMotes' })`, then the window's answer with its key and `route: null`)
- [x] Home's route line names the saved choice in Ask's words, never the raw word - seen in main-home-band.png (and a row reading by its levels alone, in a page test)
- [x] The preview and Use work in the real window: pick Most motes, Use, Home names it - `EQLPATHFINDER_SELFTEST` output or an isolated copy, and no "route preview" line in its error.log

## Edge cases (docs/quality.md)
- **Nothing yet:** no saved route (`neverChose`): Home follows the choice in force (`RouteShape.InForce`): Balanced with
  no finished relevel, Like you play with one. No relevel on: no relevel card, Home as today.
- **Too little:** Like you play saved with no finished relevel reads as Balanced, on Ask and Home alike.
- **Like you play and pins (the reporter's case):** Home follows the choice in force, its pins and its row, by the same wiring as Ask (RouteShape.AskFor). The token's places stay in Ask: Home's route ahead doesn't fit them (the token search on every page data would double the slowest step), so Home's legs can differ from Ask's by a token stop (docs/debt.md).

- **A message that isn't the page data:** the answer keeps `kind: "routePreview"` and its `key`; a late answer for an
  older pick is still ignored by its key. A refusal never replaces `data`.
- **Starting and stopping:** a pick during the first read, or a throw in the query, still answers (`route: null`).
- **A second copy / old versions:** nothing new is stored or sent: `Routes` in settings.json is as routes-you-can-shape
  left it, and only the page data's `bandHome` changes on the beta. Off the beta nothing changes
  (`PageDataTests.EveryPageGetsTheDataMessageItGotBefore`).
- **Same name, different thing:** `bandHome.choice` becomes the saved word (`mostMotes`, `likeYouPlay`...) where it
  was the name "Balanced". Home names the route as Ask's card does, never the raw word, and "Fastest from here"
  (stored as "Fastest", home.js `bandRoute`) still reads as Fastest.
- **Home's "Fastest from here"** (localStorage, compare-by-band) still overrides the saved choice for this relevel.

## Not doing
- The overlay following the saved route (compare-by-band's overlay rows). Ask's line stops promising it (the lead,
  11-25: "Home follows it" for now); the routes work brings the overlay back, and its words.
- Use's own refusal (the `setting` half of docs/debt.md's SetRoute / routeUse line): Use only sends a pick the
  preview already accepted, by the same check.
- Choice words on the cards, token runs (other branches, 11-25).

## Where
- `src/EqlPathfinder.App/MainWindow.xaml.cs`: `SendRoutePreview` (read the message before the await; answer every time)
- `src/EqlPathfinder.Engine/Pages/RoutePreviewAnswer.cs` (stub): the whole answer from the message as posted
- `src/EqlPathfinder.Engine/Pages/PageData.cs`: `Build`'s beta branch, `ReincarnationData(..., routes: true)` and the saved prefs
- `src/EqlPathfinder.Engine/Live/TrackerService.Queries.cs`: `ReincarnationData`'s `route` parameter (stub, unused)
- `src/EqlPathfinder.Engine/Live/TrackerService.Band.cs`: `BandHomeFor`, the choice in force in place of "Balanced"
- `src/EqlPathfinder.App/web/js/askroute.js`: `routeState`/`askRoute` for `route: null`; `web/js/home.js` `bandRoute` names the word
- Tests: `RoutePreviewAndUseTests.cs`, `RoutePreviewPageTests.cs`, `AppPageTests.cs`. `RoutePreviewPageTests.AnAnsweredPreviewLetsUseSaveThePickAsTheRoute`
  asserts the old "Home and the overlay follow it once you use it.": it becomes "Home follows it once you use it."
- The engine code here is stubs, not a fix: `RoutePreviewAnswer.For` returns null and `ReincarnationData`'s `route`
  is unused. Their shape (the engine builds the answer from the message as posted) is the architect's to keep or change.
- Tier: no path here matches `Test-NeedsDecision` (nothing new is stored or sent), so the floor is Standard.

## Reviews
- architect: 3 must fix (PageData.Build dropped the saved choice, so #30 stayed broken in the real app; no proof Use can't save a refused pick; no page test of Home's route line), 3 should fix (one shared choice wiring, the token's places on Home, leaving Ask clears the refusal). All fixed in 35a1ee4: Build takes RoutePrefs and the test goes through PageData, RouteShape.ChoiceOf/AskFor, RoutePreviewHomeTests; the lead's call: Home follows the choice, pins and row, the token's places stay in Ask (debt line). The real window proven in 598929c (mock self-test: preview in about 1 s, Use saves Most motes, Home names it).
- designer: no must fix; the "Home follows it" lines right in all three states (probe render). Should fix: leaving Ask clears the refusal line, Home's line drops its brackets past 3 legs, the shots scroll to Use, the warn colour set once. All fixed in 35a1ee4 and 1ac82c6 (.ak overrode .warn).
