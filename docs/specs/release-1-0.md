# Pathfinder 1.0: routes for everyone, ready for Kunark

**Why:** routes have lived behind Join the beta since 11-25 (rule 24: a feature that changes what Home compares ships
whole, behind the beta until then). The user, 11-26: 1.0 ships when routes are off the beta and Kunark is covered,
around 12-08. This release turns routes on for every player, in one release with its own What's new
(docs/queue.md row 8; review 12-01 N12). It takes in [routes-one-gate](routes-one-gate.md), whose switch and 1.0
words were built ahead for it.

**Players:** everyone. Most players meet routes for the first time on 1.0: they have never seen Where to level, Plan →
Leveling, History → Relevels' trio rows or the race by levels. Beta players have seen it all and answered the beta notice.

**Tier:** standard for the app (this spec). The `bump: major` in the release note is the risky part (ship.ps1 knows
patch and minor only): that is its own decision, outside this spec.

## What it does

`RouteSwitch.ForEveryone` becomes `true` (src/EqlPathfinder.Engine/Pages/PageData.cs:113). That one line turns routes
on for every page, the tour and the overlay (routes-one-gate). Taking 1.0 back is the same line set to `false`: every
off-beta branch stays in the code through Kunark week (deleting them is a later row), and each change below keeps the
routes-off path as it is today.

## What the player sees

### Home: the beta notice goes, a one-time 1.0 card comes in

Before: [the beta notice](routes-one-gate/main-home-beta-notice.png), across the top of Home: `New in the beta: your
route` · `Home now compares each stretch of levels with your usual at the same difficulty. Until you pick, your route
is Fastest. How do you like to relevel?` · `Fastest` `Balanced` `Most motes` (`Like I play · +1.5 h`) `Later`.

After: ![the 1.0 card under Where to level](release-1-0/home-1-0-card.png)

(The mock-up is drawn from app.css in headless Edge with made-up numbers, not from a log: the real window needs a
demo log, and none was on this PC. The hero and side cards are sketches; only the 1.0 card is the design. A second
picture, the card under Farming, was dropped with its state: the card now waits for a route, below.)

Home's order at 1.0, top to bottom (tonight-card.md:86):
1. [x] `#homeNotice`: notices that change the numbers ("Do you own Kunark?", the rank question), unchanged.
2. [x] The hero: Where to level and How it's going (tonight-card), or Farming, Between relevels, and so on.
3. [x] **The 1.0 card**, new: under the hero, above the detail, in the left column.
4. [x] The detail, unchanged.

**The beta notice** (`how-you-level`, src/EqlPathfinder.App/web/js/notices.js:30-37) no longer shows when
`settings.routesForEveryone` is true: add that to its `when`. Its entry and both texts stay for the routes-off path.

**The 1.0 card** tells and asks nothing, so Home still opens on where to level.
- **Where:** a new `<section class="card notice" id="homeRelease" role="status" hidden>` in index.html between
  `#homeHero` (line 30) and `#homeMain` (line 32). Reuse `.notice`, `.ni`, `.nt`, `.nb`, `.btn`, `.btn.primary`
  (app.css:29-36) and the beta notice's route icon (notices.js:32), with `margin-bottom: 0` inside the stack.
  Nothing new in app.css.
- **Drawn by** a `renderHomeRelease()` in notices.js, called from `renderHome()` (home.js:104, beside
  `renderHomeNotice()`), and redrawn with the hero so its words follow the mode.
- **Shown when** `settings.routesForEveryone` is true, `noticesSeen` holds neither `routes-for-everyone` nor
  `how-you-level`, **and Home's hero is Where to level with a place in it** (home.js:615-650, not its `No route yet
  at these levels` state). Beta players who answered the notice and players whose tour showed How you level (it marks
  `how-you-level` seen, WelcomeWindow.xaml.cs:499) never see it: it would tell them nothing (the user, 12-02).
- **The card waits for a route** (the lead, 12-02). On Kunark's first night the keenest players are at 50 heading to
  51–55, where Home has no Where to level card and says "No numbers at 51–55 yet." "New in 1.0: your route" beside
  that contradicts it. So at the cap, between relevels, past 50, on an unplayed copy that isn't a new install, and on a
  relevel with no route yet, nothing is drawn and nothing is marked seen. The card shows once, the first time Home
  draws a route: `whereToLevel` sets a flag when it draws a place, and `renderHomeRelease()` reads it (the card never
  works out the route itself). The id has no digits
  because the host takes only `a-z` and `-` (MainWindow.xaml.cs:220).
- **Title:** `New in 1.0: your route`
- **Text:** `Where to level, above, is your route: each place, its difficulty and its hours, from your play and
  players who share. How it's going compares each stretch of levels with your usual there.` + the route sentence. On
  a relevel with no crawl yet, where Where to level has no How it's going (tonight-card), the second sentence goes.
- **The route sentence:** `Your route is Fastest until you pick another way.` when `data.route.neverChose`;
  `Your route: Balanced.` (the route's own name, `data.route.name`) when the player chose.
- **Buttons:** `Pick another way` (the user, 12-02) opens Settings and scrolls How you play → How you level into view
  (`[aria-label="How you level"]`, the row in settings.js:9), the home of this choice (rule 19). `OK`
  (`.btn.primary`) closes the card. Both post `notice` with `{ id: "routes-for-everyone", action: "ok" }` and add the
  id to `noticesSeen`, so the card never shows again on this copy. The hero's own `Your route: Fastest · Change →`
  (home.js:40) still goes to Ask, where each way shows its hours side by side.

Where the choice lives once the notice goes: the tour asks every new player (How you level, preselected Fastest);
Settings → How you play → How you level holds it; Ask's route cards and Home's `Change →` change it. A player who
never picks has Fastest (time-first-default: the default asks nothing, rule 8).

### The routes beta's words go; the early versions' beta stays

Searched `src/EqlPathfinder.App/web` (js, index.html, welcome.html) and `site/`. Two routes-beta words reach a player,
both already switched by `routesForEveryone` (routes-one-gate):
- the notice title `New in the beta: your route` (notices.js:34), which no longer shows (above);
- Help's `beta` chip on How your route is picked (index.html:410, hidden by help.js:100).

No `(Beta)` or `Beta only` text is left in the pages. Every other "beta" is the early versions' and stays: Settings →
Updates' Join the beta (settings.js:103), Home's sharing card (home.js:755), the tour's choice (welcome.html:690),
About, `-beta.1`, the release notes, and site/privacy.html:28 and :30 ("stable or beta", "the beta").

**site/:** no routes-beta words; the front page stays as it is. What's new on the website is built from this
release's note.

### Two parts of routes still read Join the beta, not the switch (must fix)

The pages decide these from `settings.beta`, so with routes on and Join the beta off, a player gets the route but the
old words beside it:
- `levelsToo` (core.js:203): below the cap, a farmed or grouped visit is judged by levels/h beside Major-eq/h (rule
  19). 44 places read it (Home's tiles, History's chips, the places card).
- `relWords` (core.js:213): Plan's words, "a reincarnation, not a run" (relevel-words.md), and Home's relevel lines.

Both read `data.settings.routes` instead. Nothing else changes for a beta player.

### Off-beta words a player can still reach with routes on

Each of these is drawn when routes are on but a route answer or a race by levels is missing (no route at these
levels, between relevels, at the cap), and says "mostly D4" (rule 18: no relevel carries one word) or ahead or behind
"your best" (rule 33). With routes on, each changes as below; with routes off, each stays as it is today. One helper
(`routesOn()` in core.js, `!!data?.settings?.routes`) reads the switch.

| Where | Today, routes off | With routes on |
|---|---|---|
| Route line with no route, home.js:41-46 | `Counting motes: this relevel is mostly D4, a difficulty you farm. Ask it another way →` | No line |
| Relevel hero without a band, home.js:143-147 | `3 min behind your best at D4` · `Your best at D4, WAR/CLR/RNG, reached 38 after 4.1 h … Typical at D4: 4.6 h.` | Neither sentence. Hours so far and the tiles stay |
| The race card without a band, home.js:282-297 | Legend `Your best at D4: WAR/CLR/RNG 9.2 h`, or `No mostly D4 relevel of yours…` | `Your best: WAR/CLR/RNG 9.2 h` (the dashed line keeps its label, rule 33), no "No … relevel" line |
| Splits against your best, home.js:300-317 | `Splits against your best at D4` | Not drawn: it is a verdict against your best |
| Between relevels, To beat, home.js:335-339 | `Nothing to beat at D4 yet: none of your 4 relevels was mostly D4.` or `To beat: 9.2 h · 310 Major-eq (WAR/CLR/RNG, mostly D4)` | Only the race-by-levels lines (`To beat: … the way your route goes`, `Typical 1→50 the way your route goes`); when neither is there, nothing |
| Between relevels, route line, home.js:373 | `≈ 8.9 h · 342 Major-eq · mostly D4 (i)` | `≈ 8.9 h · 342 Major-eq` |
| Your relevels card, home.js:388-413 | Head `Mostly D4, like Ask's route: best 9.2 h · typical 10.4 h`, faded bars, `mostly D4` under each bar, `Faded: mostly at another difficulty…` | Head `Best 1→50 the way your route goes: ≈ 9.2 h (WAR/CLR/RNG)` from `levelRaceBetween.best` when the page data has it, else no head; no fading, no "mostly" under bars, no "Faded" sentence |
| Farming's Done card, home.js:510 | `Relevels: best at D4 9.2 h, 7 done` | `Relevels: 7 done` |
| History's race not by levels, race.js:259-264 | `3 min behind your best at 38` | No gap sentence; the dashed best line keeps its label |

History's "mostly" column and its (i), `typicalOfKind` and Ask's old chain stay as they are: with routes on they are
not drawn (a later row deletes them).

### Every other page

Ask, Plan, History, Help, Settings, the tour and the overlay draw what the beta draws today, for everyone: the
switch already turns each on (routes-one-gate). No new words.

### What rides the routes switch at 1.0

One switch, `PageData.Routes` = `RouteSwitch.On(Beta)` (src/EqlPathfinder.Engine/Pages/PageData.cs:71, 113-115), sent to
the pages as `settings.routes`. With `ForEveryone` true, all of this is on for every player:

| What the player sees | Read from |
|---|---|
| The route answer every page reads (`data.route`, `reinc.now`, `reinc.bandHome`) | MainWindow.xaml.cs:605-607; TrackerService.Queries.cs:345-346 |
| Home: Where to level, How it's going, the off-route offer | home.js:792 (`bandOn`), 586, 615-650 |
| Home: Your time at each place, the race by levels | home.js:792, 801 |
| Home: Between relevels' route and To beat | home.js:331, 334 |
| Up next before a first crawl (the route answer's strip) | home.js:579, 586 (`reinc.now`) |
| Plan → Leveling's board, its previews and picks | TrackerService.Queries.cs:344; MainWindow.xaml.cs:193-194 |
| Plan's words and Home's relevel lines (beta-page-slips' trio names, "reincarnation", the race kept apart) | core.js:213 `relWords`, after this spec's fix; campaign.js:144, 157, 331 |
| Levels/h beside Major-eq/h below the cap | core.js:203 `levelsToo`, after this spec's fix |
| History → Relevels' trio rows and the race by levels | TrackerService.Queries.cs:299, 309; crawls.js:187; race.js:285 |
| Ask: Your route, its cards, the route preview | ask.js:23 (`data.route`); MainWindow.xaml.cs:230 |
| Help: How your route is picked, the race by levels, the farm rule | help.js:96-100 |
| Settings → How you play → How you level | settings.js:9 (`data.route`) |
| The tour's How you level step and its numbers | welcome.html:461; WelcomeWindow.xaml.cs:165, 173, 383 |
| The overlay's route, "on route", its places before the first kill | App.xaml.cs:217; App.Settings.cs:320 |

What `settings.beta` (Join the beta) still gates after 1.0, the early versions only:

| What | Where |
|---|---|
| The update feed: beta builds as well as regular ones | Updates.cs:20 (`BetaChannel`); App.Settings.cs:211 (`SetBeta`); App.xaml.cs:59 (`OnBetaBuild`) |
| Settings → Updates' Join the beta and its words | settings.js:103 |
| Home's sharing card offering Join the beta | home.js:755, 772 |
| The tour's Join the beta choice | welcome.html:690-698, 971 |
| Usage counts' "stable or beta" | Usage.cs:132, 139; site/privacy.html:28, 30 |

So the beta's words stay true at 1.0: "Try new features a few days before everyone else. Beta builds arrive as well as
regular ones" (settings.js:103) and "New features a few days before everyone else" (welcome.html:691) describe the
update feed, which is all Join the beta changes from then on. Help says nothing about the beta beyond the routes
card's chip, which goes.

### States

| Player, state | What they see |
|---|---|
| The regular, not in the beta, relevel on, a route | Where to level, then the 1.0 card (the picture), once |
| The regular, a relevel with no crawl yet | Where to level from the route answer, then the card without its How it's going sentence |
| A relevel with "No route yet at these levels" | No card yet: it waits |
| At 50 not releveling (Farming, Between relevels, Swapped, a loadout) | No card yet: it waits for the next relevel's first route |
| Kunark's first night: at 50 heading to 51–55, or past 50 | Home as kunark-rehearsal leaves it, "No numbers at 51–55 yet.", and no card |
| Unplayed copy that isn't a new install | Home as today (out of scope), and no card until a route is drawn |
| Beta player who answered the notice | Today's beta Home with no notice and no card (the user, 12-02) |
| Beta player who never answered the notice | No beta notice; the card once a route is drawn, `Your route is Fastest until you pick another way.` |
| Beta player who pressed Later | Later marked `how-you-level` seen: no notice and no card (they met routes in the notice) |
| A player who chose Balanced | `Your route: Balanced.` |
| New install on 1.0 | The tour asks How you level and marks it seen; no card |
| Not sharing | The same card: "players who share" is where the numbers come from, true for them too |
| Kunark's question showing | It stays at the top (`#homeNotice`); the card sits under the hero |
| Waiting (logs read again) | The card stays as drawn; it has no numbers to fade |
| Narrow window, 150% | The buttons drop under the text (`.notice` wraps, `.nb`), as in the picture |

Out of scope: an unplayed copy and a player past 50 see Home as today, with kunark-rehearsal's "No numbers at 51–55
yet."; kunark-rehearsal's one line on Home and one on Ask are left alone; a kept history gets no re-read.

## Done when

- [x] `RouteSwitch.ForEveryone` is true, and a test sets it false and gets today's beta-off pages back - test `RouteSwitchTests`
- [x] Below the cap, a player not in the beta who never chose sees Where to level, then the 1.0 card with "Where to level, above, is your route" and "Your route is Fastest until you pick another way." - seen in main-home-1-0-card.png
- [x] At the cap, past 50 and with "No route yet at these levels" there is no card and nothing is marked seen; it shows the first time Where to level draws a place - test in HomePageTests; seen in main-home-farming.png and main-home-kunark-day-one.png (no card)
- [x] No page reads `settings.beta` for routes: only the update feed, Settings → Updates, Home's sharing card, the tour's choice and usage counts do - a test greps web/js and welcome.html
- [x] A player who chose Balanced reads "Your route: Balanced." - test in HomePageTests
- [x] No beta notice with routes on; no card when `how-you-level` or `routes-for-everyone` is seen - test in HomePageTests
- [x] OK and Pick another way each post `notice` `routes-for-everyone` `ok`; Pick another way shows Settings at How you level - test; seen in main-settings-how-you-level.png
- [x] With Join the beta off, a farmed visit below the cap carries its levels/h chip and Plan uses the reincarnation words - tests for `levelsToo`/`relWords` reading `routes`; seen in main-plan-leveling.png (a beta-off copy)
- [x] With routes on, none of the table's "today" words show: no "mostly", no "your best at", no "behind your best", no "Splits against your best" on Home or History - test over Home's modes and History's race; seen in main-home-between.png and main-home-farming.png
- [x] Help's routes card has no `beta` chip - seen in main-help-routes.png
- [x] What's new for 1.0 reads as docs/releases/next/release-1-0.md - seen in the update dialog's render
- [x] Report #48 (folded in, the user 12-02): Where to level's 1–50 strip draws the relevel's played part before the route's dashed legs, as the old hero did (`relevelStops(act, lv)`, home.js:178; whereCard draws only `askSegs(o.legs, {dashed:true})`, home.js:634). At 48 the bar is filled to 48, then the dashed legs - page test in HomePageTests; seen in main-home.png at a mid-relevel level
- [x] Check only, no fix here: at 48.26 the same card reads "to 49 · ≈ 23 min" and "About 23 min a level". A test says whether "to 49" is the time left in the level (0.74 of a level) or a whole level's time. The finding goes to the lead, who sizes any fix. Likely cause, report #50 (row chest-xp-in-the-level, another session): Home's level counts kill XP only and a Reward Chest's XP waits for the next ding (Tracker.cs:333, :409-434; TrackerService.Snapshots.cs:61-62). Leave the level's place alone here; report only if the test shows something else

## Reviews

- designer: (12-02, review of the built change) no must fix. Checked main-home-1-0-card, -between, -farming,
  main-plan-leveling, main-settings-how-you-level, main-help-routes and the release note against this spec and rules 16,
  18, 19, 27, 29, 33 and 35 as the regular, the casual and a beta player. The card sits under Where to level with this
  spec's words and buttons; Between and Farming draw no card and none of the "mostly D4", "your best at" or "behind
  your best" words; Help has no beta chip. The hero's "Your route: Balanced" beside the card's "Fastest until you pick"
  is the test fixture (Where to level's route answer is built for Balanced, then `data.route` is set to Fastest): in
  the app both come from the same choice. Should fix: that fixture, and the release note's "hours to 50" (below the
  Kunark cap of 55 within the week). Corrected the Later row in States: Later marks `how-you-level` seen, so no card.

- architect: (12-02) one must fix taken in this branch (race.js's legend drew "// a verdict against your best…" as text on History → Relevels whenever the old race card shows); History's routes-on race has no test yet (must fix, engineer). The switch, the settings.beta reads, the card's states and the test corrections are sound; past 50 with a route the card would show (should fix).

- lead: (12-02) every finding acted on. Must: the race.js text (architect) and a History test for "behind your best" (engineer). Should: the 1.0 card past 50 (whereCard skips homeWhere when pastOld, with a failing test first), the settings.beta scan skips only the sharing card's line, the Fastest fixture, and What's new says "hours left". To debt: a token run's "41–41" span. To chest-xp-in-the-level: MidLevelToGoTests' whole-level hours (the route's first leg). To another row (the lead): the Kunark-night page tests.

## Left before finish (the lead, 12-02 night): all done

The branch reached the user's 570k with these review findings open; a fresh engineer does them once the user approves the rest (about 50k):
1. Must (architect): a History test for the Done line "no 'behind your best' on History": the routes-on and routes-off fixtures go to `relevels` with no `levelRace`, and the gap sentence is absent with routes on and present with routes off.
2. Should (architect): past 50 with a band that has a place, `relevelHero` → `whereCard` sets `homeWhere`, so the 1.0 card would show past 50. Pass `pastOld`, skip `homeWhere` when it's true, and test at home.js:146 past the cap.
3. Should (architect): `AppPageTests.OnlyTheUpdateFeed…` skips the whole of home.js; skip only the sharing card's `settings.beta` line (~780).
4. Should (designer): HomeReleaseCardPageTests.cs:37 builds the Fastest case's route data as Balanced; build it as Fastest.
Done already: race.js's comment that showed as text (architect, acdfb8eb); What's new's "hours left" (82221d8f).
