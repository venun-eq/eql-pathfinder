# One rank and one XP to level, read by every page

**Why:** The trio's rank is worked out four ways (`Roster.TrioRankAt`, `Journey.Rank`/`Journeys.RankAt`, the page data's `curRank`, home.js `trioRank`), and Campaign counts a run's penalty as the top of classes and race while Home counts classes only (penalty-check, docs/pace.md: the trio's highest class sets the bar). Ask can print "+0% ... for 2 reincarnations" (its count and its percent come from two inputs); Campaign's XP to level can read +10% above Home's for the same trio. After: one rank, one "+N% XP to level" per trio and level (engineering rule 14, docs/model.md).
**Players:** everyone with a reincarnated class.

## What the player sees
Before: Ask "+0% for 2 reincarnations"; Campaign's next run "+30% XP to level" where Home says "+20%".
After: Ask's count and percent are one answer ("+20% for 2 reincarnations", or no line at 0). Campaign reads the trio's class rank like Home (a race at a higher rank adds nothing). No layout changes.

## Done when
- [x] `Roster.TrioRank(classes, since)` is the trio's count below the first cap (`since`: as it stood then); Journeys' relevel rank, `PlayFacts.RankAt`, the page data's `trioRank` and Ask's rank read it - `TrioRankIsTheOneCount`, `HomesPageDataCarriesTheTrioRank`
- [x] Ask's rank and "+N%" come from the same rank (never "+0% for 2") - `AsksCountAndPercentAreOneAnswer`
- [x] Home's chip reads the page data's `trioRank`; home.js has no `reduce` over classes for it - `modelcheck` allow-list shrinks
- [x] Campaign's run rank and XP are the trio's top class, race left out, in `Evaluate`, `EvaluatePlannedRun` and the planner's cost - `CampaignXpIsTheTriosClassRank`

## Edge cases
- No trio, an unknown class: rank 0, "+0%", no chip and no "for N reincarnations".
- Past the first cap: `TrioRankAt(level)` stays the per-level answer (reincarnations made after reaching the level); `TrioRank` is the count below the first cap only.
- A relevel's rank is as of its start (`since`, 30 s of slack as before); a reincarnation after it doesn't change it.
- Race rank above every class: Campaign's XP is the class rank's.
- Home's tooltip said "trio and race sets it": reworded to the trio.

## Not doing
`race.js` `xpOf` indexing `xpByRank` (formatting a rank the engine gave); Home's `top` class name beside the chip; measuring the penalty past rank 3 (rank-check).

## Where
`Tracking/EngineState.cs`, `Analysis/Journeys.cs`, `Analysis/PlayFacts.cs`, `Pages/AskPage.cs`, `Live/TrackerService.Queries.cs`, `Analysis/Campaign.cs`, `CampaignGenerator.cs`, `web/js/home.js`, `docs/model.md`, `docs/debt.md`.

## Reviews
- architect: first review, two must fixes and one should fix. Campaign's next run past the cap still counted the race, nothing proved the planner's cost, and `RunCost`'s `race` parameter was dead. All three were fixed. The user decided 11-30 that the race never counts at any level, so the past-cap next run follows the classes, and design rule 10 says so. Second review: neither the past-cap next run nor `MeasurePlanCost` had a test that failed with the race put back. Both tests were added (8a6d9c45), each shown red with the race and green without. Planner.cs's summary was reworded, and `RankZones.RaceOff` stays for `Key` with a comment saying why.
- designer: Home's chip and Ask's line agree (`main-home.png`, `main-ask-level.png`). Must fix: three Campaign, Roster and Help texts still said the race counts. They were reworded, along with the Kunark lines in `race.js`, `ask.js` and `core.js` after the user's 11-30 decision. Should fix: two release-note bullets were rewritten in player words. Out of scope: the chip names "Bard ×3" alone on a tie, which went to the Inbox as home-chip-tie.
