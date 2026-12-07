# The cap bar's chest counts the reincarnation penalty

**Why:** `XpBars.Reward` priced a chest read at the cap (or its part past the cap's ding) with `Fifth`, which ignores the penalty. After kills at a reincarnated rank (penalty by level, docs/pace.md: three reincarnations made at 50 penalise bars 1-49, not 50's) the cap bar's chest showed short on every page (architect, 12-03).
**Players:** anyone reincarnated who farms the cap. Nothing stored or sent changes (`SharePayload` sends raw chest rows, no `CapBar`).

## Done when
- [x] A chest opened at the cap, kills {49: 50%} at rank 3 (rank 0 at 50): 0.2 x 50 x 1.3 / 1.12 = 13/1.12 = 11.607% of the cap bar (today 8.929) - `AChestOpenedAtTheCapIsAFifthOfTheKillsAtTheirOwnPenaltyInTheCapsBar`
- [x] A chest that dings the cap, read at 49 with 5% measured: (13 - 5 x 1.3)/1.12 = 5.804% (today 4.464) - `AChestThatDingsTheCapBanksWhatTheMeasuredPartLeftOfTheFifthInTheCapsBar`
- [x] No rank, no roster, or the plain bar: today's numbers - `ACharacterWithNoRankSeesTheNumbersItSawBefore`, and the old tests (`XpBarsFifthTests`, `AtCapLevelsTests`)
- [x] docs/calculations.md has the row; the release note says no re-read (the estimate is worked out at view time from stored kill percents)

## Readers
The one member is `XpBars.Reward` (`bar` argument; `XpBars.PenalisedBar` builds it from the roster, the trio and the visit's start).
- `VisitStats.From` (History rows, the overlay's last and current, the cap route's rows, Home's recent), `SessionStats.From` (Home's session chip): `VisitStatsFromReadsThePenaltyOfTheRosterForTheCapBar`, `ASessionAndAHistoryRowReadTheSameCapBar`
- `Tracker.CapChest` (the place in the old cap's level on Kunark's first night): `TheKeptBarOnKunarksFirstNightCountsTheChestAtItsPenalty`
- `VisitStats.RewardsRaw` (CrawlFacts) already used the penalised `FifthRaw`: unchanged, `CrawlMatrix*Tests` keep their values.
- No change: Journeys, RelevelPaces, RouteAnalysis, TrioRelevels, Band/ClassRows, PlayFacts and SharePayload read ActiveMinutes or levels, never the cap bar.

## Edge cases
- No roster or no trio on the visit: no penalty, as before. A history row uses the trio the page shows (the inferred one when the visit has none).
- Below the cap: untouched (a ding sizes those). `PlaceInLevel`'s open-level chest below the cap keeps `Fifth`.

## Reviews
- architect: review of 28869515, no must fix; two should fix (one trio per visit in Snapshots as History has it; a TrackerService-level test of the wiring), both fixed in 48860029; debt logged (the below-cap chest sizing is still penalty-blind).
