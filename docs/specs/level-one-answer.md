# The level and the time to go read the same everywhere (beta for the hours)

**Why:** The open relevel's level is worked out five ways: Home's hero reads `Journey.LevelNow` (visit ends and class levels), Splits, the race and Up next read the curve's `ReachedLevel` floored, the overlay `s.Level ?? LevelNow`, Ask the loadout's level, Roster `LevelNow` again. The designer saw the hero at 32 and Splits, the race and Up next at 30 (debt: `Pages/AskPage.cs`). Its hours to go are two answers too: with the routes on Home says the route's hours (4.3 h) while the overlay's header, Campaign's row and Relevels say the finished relevels' model (4.9 h). After: one level, one hours to go, read by all (engineering rule 14; docs/model.md).
**Players:** everyone with an open relevel; the hours part is for the routes beta only (off it Home's hours are already the model's).

## What the player sees

Before: Home's hero 32 / 50, Splits "now 30", Up next "30 → 50", the overlay 31; "≈ 4.3 h to go" on Home, "≈ 4.9 h to 50" in the overlay and on Campaign's leveling row.
After: every one of them says the same level, and the same "≈ 4.3 h to go". Nothing is drawn new; no layout changes.

## Done when
- [x] The open relevel has one whole level (`Journey.Level`: the furthest it is known to have reached, the visits, the loadout and the curve): Home hero, Up next, parked rows, the race and Splits, the strip marker, Ask's route start and Home's Ask answer, the overlay read it - `LevelOneAnswerTests.EveryViewReadsTheOpenRelevelsOneLevel` (Campaign's leveling row: `CampaignsLevelingRowReadsTheRelevelsLevelAndHours`, the row builder given a relevel directly: the shared log has no race reincarnation line for a plan row)
- [x] With the routes on, the open relevel's hours to go are the route answer's on Home, its own row and the overlay; Campaign's row reads the same journeys - `LevelOneAnswerTests.HomesTimeToGoIsTheOverlaysAndCampaigns` (fails first: 4.88 h model against 4.25 h route)
- [x] Off the routes beta nothing moves: the overlay's hours are the model's - `LevelOneAnswerTests.OffTheBetaTheModelsHoursStay` (a guard)
- [x] Home, Race and Roster draw `level`, not `levelNow` or a floored `reachedLevel` - the page tests stay green

## Edge cases
- A ding outside an instance that only the loadout saw (level 37 against crawls at 36): the level is 37 everywhere. A curve ahead of the loadout (33.4 against 32): 33, as the race has always drawn.
- A parked relevel (not the loadout's): its level is its own curve's, no loadout level mixed in.
- Done relevels, no crawl yet, no relevel open: unchanged. A route with no stops left (done): the model's hours stay, nothing is replaced by 0.
- Several open relevels of one trio: the loadout's race decides which one takes the loadout's level and the route's hours (HomeState's rule, one for all: exact race newest, else the only open one when the race is unknown) - `TheLoadoutsLevelGoesToTheRelevelItsRaceIsOn`
- The hours to go are the whole route from the loadout's level, so a relevel with crawls played reads the same hours before and after its next ding only by the route's own rules (route-one-answer).

## Not doing
The XP penalty and rank (penalty-one-answer), place weighting (place-one-answer), the overlay's rows (overlay-rows), the gate (model-gate). Off the beta Home keeps the model's hours.

## Where
`Analysis/Journeys.cs` (`Level`, `LoadoutLevel`), `Analysis/Relevels.cs`, `Live/TrackerService.Queries.cs` (`Journeys()`, page data), `Live/TrackerService.Snapshots.cs` (overlay), `Live/TrackerService.Route.cs` (`RouteLevel`), `web/js/home.js`, `race.js`, `docs/model.md`, `docs/debt.md`.

## Reviews

- designer: (11-25) no must fix; should fix, the release note promised new hours to everyone and named no place for "the relevel's own row": rewritten by the lead in the designer's words. Three finds outside this change (race total rounding, an empty route stop box, relevel 11 against 10 in a shot) went to docs/debt.md.
- architect: (11-25) must fix, three rules picked the relevel you're on (the overlay could show a parked relevel's level): fixed by a fresh engineer, one rule (HomeState's) and a two-relevel test. Should fix, Campaign's row untested and the overlay solving the route on every publish: both fixed.
- architect: (11-25, second review of the fix) no must fix; the overlay showing no relevel at the cap or with no level is right (it agrees with Home). One low should fix, the rule copied onto journeys rather than read from HomeState's pick, went to docs/debt.md.
