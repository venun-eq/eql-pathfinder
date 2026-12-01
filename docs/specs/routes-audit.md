# Routes audit: every use case, checked against the engine

**Audit** (qa, 11-26), not a build. The pages' side is the designer's (routes-audit-design.md).

**Why:** the user, 11-26: "go through the entire routes feature to ensure it's cohesive and passes all use cases
you can think of. Consider swapping loadouts, changing loadouts, new characters, etc." Routes come off the beta in
release-1-0 (about 12-08), so whatever breaks a route a player follows has to be found before then.

**Players:** everyone on the beta now, and everyone at 1.0.

## Done when
Each case is a test in `RoutesAuditTests`, built from log lines as the game writes them. A passing test guards what
the audit found fine. A skipped test is a draft's failing test, and its Skip names the draft.
- [x] A new character, one /who at 1, nothing played: a route from 1 to 50, no stops, no try, nothing throws - `ANewCharacterWithNothingPlayedHasARouteFromOne`
- [x] A log with no /who yet: a route from 1, and the page data builds - `ALogWithNoLevelYetHasARouteFromOne`
- [x] Swapping to another loadout and back with nothing played between: the same route (the same key), from A's level - `SwappingAwayAndBackWithNoPlayKeepsTheRoute`
- [x] The try played, then the choice switched (Most motes, Balanced, Fastest, Like you play, See the world): it stays played, so no second try - `SwitchingTheChoiceAfterTheTryKeepsItPlayed`
- [x] The app restarted inside a crawl: the route starts at the level now, and the open crawl isn't the try yet - `ARestartMidCrawlStartsAtTheLevelNowAndCountsNoTryYet`
- [x] Reincarnating: the route starts at the new relevel, Fastest from here was the old relevel's only, pins carry on - `ReincarnatingRestartsTheRouteKeepsPinsAndEndsFastestFromHere`
- [x] A relevel open across Kunark's day: on 12-09 the route runs to 55, and Fastest from here saved before still holds - `ARelevelOpenAcrossKunarksDayRunsTo55AndKeepsFastestFromHere`
- [ ] Swapping loadouts mid-relevel: another loadout's crawl isn't this relevel's try - route-state-per-relevel, `AnotherLoadoutsCrawlIsNotThisRelevelsTry`
- [ ] Swapping loadouts mid-relevel: each relevel keeps its own Fastest from here - route-state-per-relevel, `FastestFromHereStaysWithEachRelevel`
- [ ] Reincarnating: the try shown before the first crawl is still the try after it - route-state-per-relevel, `TheTrysSeedIsTheSameBeforeAndAfterTheFirstCrawl`
- [ ] Kunark day one, a trio at 50 that never reincarnated levels on: it has a relevel, a key and a route from 51 to 55 - route-kunark-day-one, `AKunarkDayOneTrioHasARelevelTheRouteCanKeep`
- [ ] A pin you leveled past says it's behind you, not "Placed once there are numbers." - pin-behind-you, `APinYouLeveledPastSaysItIsBehindYou`
- [ ] From 12-08 the token's places are Kunark's, not none - kunark-token-places (its test needs the game's list, 12-08)

## Checked by reading (no new test: the code or an existing test holds it)
- **Another character:** route choices and pins are saved per character (`AppSettings.RoutesFor(Logs.Key)`, set when
  the tracker starts), the token's lines are the character's own, and the try's seed is its relevel's key. Pass.
- **Beta off and on:** `SetBeta` sets `TrackerOptions.Routes` only, and the saved choice, pins and Fastest from here
  stay in settings.json. Back on, the same route. Pass.
- **Sharer and non-sharer:** one set of cells for Ask, Home and the overlay. A sharer's own play is taken out of the
  community numbers (`CommunityForYou`), so nothing counts twice (route-one-answer). Pass.
- **At 50 before Kunark, the cap bar kept:** no relevel open, and Ask answers from 1 (route-one-answer). The bar
  banked at 50 is fill-cap-bar-before-kunark's (Now, row 3). Pass for routes.
- **XP penalty past 50:** ask-bands-past-cap, penalty-by-level-shared and planner-rank-past-cap (Now) hold it.
- **A new character's first leveling, 1 to 50:** Home has no route (by design), and the try is never counted as
  played. Folded into route-kunark-day-one's edge cases: one cause, a trio leveling with no reincarnation.
- **The try when the app restarts:** the try's state is worked out from facts each time (`TryStateFor`), and every
  test here starts a fresh tracker on the whole log, as a restart does. Pass.
- **A loadout the app hasn't met (a class changed, no /who yet):** not checked. The test log has no loadout files.
  docs/debt.md has the line.
- **XP needed while another trio reincarnates a class this relevel shares:** the route reads today's rank, Journeys
  the rank at the relevel's start. Which the game charges isn't known. docs/debt.md has the line.

## The order to fix
1. **route-kunark-day-one** (P1, standard, holds 1.0): most players hit it on the day 1.0 is for.
2. **route-state-per-relevel** (P2, risky, holds 1.0): every beta player who reincarnates sees the try move, and
   anyone who swaps loadouts gets the wrong try or loses Fastest from here. Its relevel key comes first if the two run
   together: route-kunark-day-one's key follows it.
3. **kunark-token-places** (P1 on 12-08, small, doesn't hold 1.0 but ships that day): waits for the game's list.
4. **pin-behind-you** (P3, small, designer): words. After 1.0.

## Not doing
- The pages' words and pictures: the designer's audit (routes-audit-design.md and its drafts).

## Where
- `tests/EqlPathfinder.Engine.Tests/RoutesAuditTests.cs`, the drafts above, docs/queue.md (Inbox), docs/debt.md

## Reviews
