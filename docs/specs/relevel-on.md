# The relevel you're on: one rule

## Why
The engine had three rules for "the relevel you're on": HomeState's (with its loadout override: a loadout no /who has named, or whose classes changed, plays none), a copy of it that skipped the override, and "Fastest from here"'s newest open relevel of any trio. So the overlay still showed a relevel and its route hours on a new loadout, and with a newer parked relevel "Fastest from here" saved the parked one's key, which then held on whichever relevel you played and survived a loadout swap (route-one-answer promised "this relevel only"). After: one pick, HomeState's, made once where the journeys are built.

## Done when
- [x] With two open relevels of a trio (the parked one newer), the key Fastest from here saves is the one you're on - `RelevelOnTests.FastestFromHereIsTheRelevelYouAreOn`
- [x] On a new loadout ("newloadout") or one whose classes changed ("classes"), no journey gets the loadout's level, so the overlay, its hours and Home agree no relevel is on - `RelevelOnTests.ANotKnownLoadoutPlaysNoRelevel`
- [x] Known loadouts still pick as before (race exact newest, else the only open one) - `LevelOneAnswerTests.TheLoadoutsLevelGoesToTheRelevelItsRaceIsOn`
- [x] `LevelNow`/`RouteLevel`, the overlay and the band home read the same pick (they read `Journey.LoadoutLevel`)

## Edge cases
- At the cap, level unknown, or a trio with no open relevel: nothing is on, Fastest from here is null.
- An open relevel with no journey yet (no crawl): HomeState picks it but there is no journey to carry a level: nothing changes (as before).
- Swapping loadouts: the saved key names the relevel it was saved on; on another relevel it reads as not Fastest.

## Where
`TrackerService.Level.cs` (the selector), `TrackerService.Route.cs` (`FastestFromHere`), tests, `docs/debt.md`.

## Reviews
- architect: (sonnet) the FastestFromHere test didn't call FastestFromHere (must fix) and the new-loadout mode lacked a tracker test (should fix); both fixed with tests over FastestFromHere, the first seen failing on the old rule. Three other open-journey pickers logged to debt.
- designer: not needed, the same pages, now picking the relevel you're on.
