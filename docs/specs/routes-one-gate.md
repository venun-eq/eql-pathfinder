# Routes turn on in one place, and their words stop saying "beta"

**Built** (routes-audit 11-26, designer). `RouteSwitch` (Engine/Pages/PageData.cs) is the one switch: `settings.routes` =
`RouteSwitch.ForEveryone || (Beta && OnBetaBuild)`; `settings.routesForEveryone` tells the pages to drop "beta" from
routes' words. release-1-0 flips `RouteSwitch.ForEveryone` to true: nothing else changes (the overlay reads the same switch).

**Why:** routes are behind several gates that disagree, so a player can see half of the feature:
- The engine builds the route, Home's band view and the beta notice's flag only with **Join the beta on and a beta
  build** (`PageData`: `settings.Beta && settings.OnBetaBuild`).
- Help's "How your route is picked" card and the tour's How you level step read **Join the beta alone**
  (`help.js`, `welcome.html`). With the beta on and a regular build installed (between beta builds), Help explains a
  route Home doesn't follow, and the tour asks a question no page uses.
- Home reads `bandHome && settings.beta`.

And the words name the beta:
- the one-time notice: `New in the beta: your route` · `Home now compares each stretch of levels with your usual at
  the same difficulty. How do you like to relevel?` It also shows at the cap, over Farming, where nothing compares
  stretches;
- Help's card carries a `beta` tag.

**Players:** everyone at 1.0; beta players on a regular build now.

## Before

![The notice (drawn over today's Home in the render)](routes-one-gate/main-home-beta-notice.png)

## What the player sees

- **One switch:** the page data's `routes` (true or false) from the engine; Home, Ask, Settings, Help, the tour and
  the notice read only it. Until 1.0 it is today's beta rule; at 1.0 it is on for everyone.
- **The notice, from 1.0:** `New: your route` · `Pathfinder now plans each relevel as a route and compares each stretch
  of levels with your usual there. How do you like to relevel?` · buttons as today. True at the cap too.
- **The tour** asks How you level of every new player from 1.0 (it is the notice for players past the tour).
- **Help's card** loses its `beta` tag.
- **What's new for 1.0** says it once (release-1-0's note).

## Done when
- [x] With the beta on and a regular build, Help's routes card is hidden like the rest of routes - test `HelpHidesTheCardWhenTheBetaIsOnButRoutesAreNot`; seen in routes-one-gate/main-help-regular-build.png (scrolled to the farm rate card: Your relevels follows it)
- [x] With the beta on and a regular build, the tour's flow has no How you level step - welcome.html reads `settings.routes` (no page harness, see docs/debt.md); seen in routes-one-gate/welcome-tour-regular-build.png (seven steps, Overlay between Reincarnations and Together)
- [x] At 1.0 the notice reads `New: your route` and its words are true at the cap - test `TheNoticeSaysNewYourRouteWhenRoutesAreForEveryone`; seen in routes-one-gate/main-home-notice-1-0.png (relevel) and the designer's cap render (Farming)
- [x] Help's routes card has no `beta` tag at 1.0 - test `HelpsRoutesCardCarriesTheBetaTagUntilRoutesAreForEveryone`; seen in routes-one-gate/main-help-routes-1-0.png
- [x] One rule everywhere: `RouteSwitchTests` (the rule and the page settings); the overlay and the tour init read `RouteSwitch.On` too

**Severity:** should fix. **Holds 1.0:** yes; it is how 1.0 turns routes on. Merge into release-1-0's spec.

## Edge cases
- Beta on, regular build: no route in the page data, Home's band view, Help's card and the tour's How you level step are all off.
- The tour sends `routes` with its init (from `RouteSwitch.On`, read even before the updater starts); the overlay's route (`TrackerOptions.Routes`) follows the same switch, set at start-up and when Join the beta changes.
- At 1.0 the notice's words are the same at the cap (they name no stretch that Farming lacks).

## Reviews
- designer: no must fix (11-30). Should fix: main-help-regular-build.png is scrolled to the top of Help, where the routes card never sits, so it can't show the card gone; scroll that shot to the farm rate card (`#help-routes`'s previous card), as the designer's render did (card hidden, Your relevels follows). Checked: the 1.0 notice on a relevel and at the cap on Farming (true on both, fits one line at 100%), Help's card with and without its tag, today's words unchanged, the tour step's words (no "beta"; the tour marks Home's notice seen when it showed the step, so a new player isn't asked twice), the release note. Not this change: with routes off, Help's Your relevels card sits alone in its row with an empty cell beside it.
- architect: two must fix (overlay gate, tour unproven), two should fix (first-run OnBetaBuild, Done-when shots); all fixed in 9a00fb97.
