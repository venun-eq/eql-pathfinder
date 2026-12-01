# Kunark day one: a trio leveling 50 to 55 with no relevel gets its route on Home

**Built** (11-29), from the routes-audit draft (11-26). Standard, designer first (the design's picture exists).

**Why:** routes-design's "Day one, a trio with no relevel" (the user, 11-25: "Maybe I start playing as PAL/MNK/SHM,
never releveled as that, and level those 3 classes from 50 to 55") draws Home as a relevel from 50 to the cap:
`LEVELING NOW · 50 → 55`, the route's strip, "4 levels to go", splits with `no usual yet`. Today, on 12-09, the
engine has no relevel on for that trio. Ask's route runs 51 to 55, but Home has no relevel to put it on, Fastest
from here can't be saved (no key), and the try is never counted as played, so a new one can be drawn after it.

**Players:** every player on 12-08 whose trio sits at 50 without a reincarnation: most players, on the day 1.0 is for.
A player who hasn't bought Kunark has no route past 50: their cap is 50 and Home shows the bar (kunark-owned-answer,
kunark-owned-words). Read the player's cap, never the date's (kunark-owned, 11-29).

```text
Before (12-09, PAL/MNK/SHM at 51, never reincarnated): Home's leveling mode, no route line, no strip
After (routes-design/home-kunark-day-one.png):
  LEVELING NOW · 50 → 55                                     51 / 55
  [ Kunark place D0 |: 51–55: no numbers yet ]
  Your route: Like you play · places past 50 once there are numbers
```

## Cause
- `HomeState.Of` picks the relevel on from `Relevels.Of(roster, journeys, cap)`: the roster's reincarnations. A
  trio that never reincarnated has none, so `NowAnswer.On` is false and `TrackerService.FastestFromHere()` is null
  (no journey with `LoadoutLevel`). `Journeys.Build` groups visits by reincarnation (`StartOf`) and skips a group
  that starts at the cap of its day.
- kunark-cap made Home "leveling" at 50 after 12-08 (`At50AfterKunarkHomeIsLevelingTowards55AndAskHasNoRouteYet`),
  not a relevel.

## Proposal
- From an expansion's day, a trio at the old cap that levels past it is a relevel from the old cap to the new one
  (its start: the first visit past the day), for Home, the route and the try, but not a Campaign run
  (kunark-cap's question 1: that play is leveling, not a new run). The architect decides whether this is a
  `Journey` kind or a `HomeRelevel` without a reincarnation.
- Its key follows route-state-per-relevel's (from what started it, here the day).

## Decision (architect's, flagged for review)
A **`HomeRelevel` without a reincarnation**, made in `HomeState.Of` from the player's expansions: no `Journey` kind. Why:
`Relevels.Of` (Campaign's runs, Number) never sees it, so Campaign cannot count it as a run, and nothing stored or sent
changes (the key `TrioKey@<expansion day>` has the shape route-state-per-relevel keeps, in the same `FromHere` list).
A first leveling's try count stays as it is (out of this branch: no relevel, no key).
The day comes from the player's cap list (`TrackerOptions.Expansions`, owned ones), never today's date: a non-buyer's
cap is 50, so no level is below it past 50 and no relevel is made.

## Done when (proof in RoutesAuditTests)
- [x] On 12-09 a trio at 51 that never reincarnated has a relevel on, with a key, and its route runs 51 to 55 -
  `AKunarkDayOneTrioHasARelevelTheRouteCanKeep`
- [x] Home's mode is "relevel" for it, Campaign counts no run for it, and a non-buyer (cap 50) has none -
  `ADayOneRelevelIsNotACampaignRunAndANonBuyerHasNone`
- [x] Home draws it "50 → 55", 51 / 55 (a shot, home-kunark-day-one)

## Edge cases
- **Nothing yet:** nobody has numbers at 51–55: "to go" counts levels, no hours (routes-design, Kunark).
- **The cap bar kept:** 50's bar full before 12-08 means 51 starts done (design.md rule 25): the relevel starts at 51.
- **A relevel finished at 50 on 12-05 and played on after:** stays done at 50 (kunark-cap); the play past 50 is this case.
- **A trio that reincarnates at 55:** its next relevel is an ordinary one.
- **A new character's first leveling (1 to 50, no reincarnation either):** the same cause today. Home has no
  route (route-one-answer: "no relevel open"), and the try is drawn with an empty seed and never counted as played,
  so a sharer can be offered a second try after the first. Recommended: leave Home as it is for a first leveling
  (it isn't a relevel), and have the architect decide whether the try's count uses the same "relevel without a
  reincarnation" from the character's first /who. Found by the routes audit, 11-26.

## Where
- `src/EqlPathfinder.Engine/Analysis/HomeState.cs` (`Of`), `Analysis/Relevels.cs`, `Analysis/Journeys.cs` (`Build`)
- `src/EqlPathfinder.Engine/Live/TrackerService.Level.cs`, `Live/TrackerService.Route.cs`

**Tier:** standard, est. 400k, designer review after. **Waits for:** route-state-per-relevel's key, if built
first (else it takes today's). **Holds 1.0:** yes: 1.0 is "routes off beta + Kunark-ready".

## Reviews
- architect: two must fix, done: the try was never counted (no journey, so `TryStateFor` found nothing; it now takes the day-one `HomeRelevel`, test fails without it), and the "no Campaign run" test couldn't fail (now no "leveling" or "done" run). Should fix, done: Fastest from here proven end to end; "levels to go" sent by the engine (`HomeRelevel.ToGo`); `expansions` required on `HomeState.Of` and passed through `WithLoadoutLevel`.
- designer: two must fix, done: the shot left `newLevels` empty, so the chip read "+20% XP to level" (now "No extra XP to level past 50"); Up next said "not played yet" beside 51 / 55 (the lead dropped it for a past-cap relevel). Follow-ups to the Inbox: kunark-day-one-pace (before 12-08), kunark-noroute-words, day-one-relevels-card.
