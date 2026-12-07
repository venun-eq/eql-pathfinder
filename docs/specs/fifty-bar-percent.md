# Level 50's bar counts the crawl you're in

**Why:** Report #57 (1.1.3-beta.1, 12-05): farming at 50 in a crawl, the game's bar read 91% and Home's header said
"Level 50's bar: ≈ 43% full … ≈ 25 min to fill", while the session chip on the same card said "≈ +51% of 50's bar".
The header and its strip only take in a crawl once you leave it, so they lag by the whole crawl you're in; on zoning
out Home caught up (it showed the bar full). After: the header, the strip and the time to fill move with every kill,
as the chip does.
**Players:** everyone farming at 50 before the next cap; worst in a long crawl, where the header says a full bar is
half full and the plan's minutes are off by the crawl's worth.

## The cause
The chip is `SessionStats.From` over the snapshot's chain, which adds the open visit (`TrackerService.Snapshots.cs:67`,
`if (cur != null) chain.Add(cur)`). The header is `CapFillNow` (`TrackerService.Queries.cs:381`) over `History(5000)`
(`:240`), which lists `_history` only (`:98`). A visit joins `_history` when it closes (`TrackerService.cs:447`,
`OnVisitClosed`); `OnVisitUpdated` (`:456`) replaces a visit only if it's already there. So a crawl entered while the
app runs is missing from the bar until it ends. A crawl already open when the app starts is read into History by the
import, which is why `HomeFarmingAt50BeforeKunarkCarriesTheCapFillWithTheBarIncludingTheOpenVisit` passes.
Not new in 1.1.3: 1.1.2 reads the bar from the same rows (`CapFillNow` came with fill-cap-bar-before-kunark, 11-29).
The real log at the report: the chest's spill past the 12-03 ding (≈ 29.3%, sized only once the bar filled) + 9.0%
open-world Fear + 51.4% of the crawl in progress = 91%, the game's number. Home had ≈ 34% + 9.0% = 43%: the crawl was
left out. Nothing stored is wrong: only what's computed for the page.

## Done when
- [x] Mid-crawl, Home's bar is the bar before it plus the crawl in progress, the chip's number - `HomesFiftyBarCountsTheCrawlInProgressAsTheSessionChipDoes`
- [x] The strip's "since the ding: N crawls" counts the crawl in progress - `TheStripSinceTheDingCountsTheCrawlInProgress`
- [x] The existing open-visit test still passes - `HomeFarmingAt50BeforeKunarkCarriesTheCapFillWithTheBarIncludingTheOpenVisit`
- [x] A crawl open when the app starts fills the bar once - `ACrawlOpenWhenTheAppStartsFillsTheBarOnce`

## Edge cases
- **A crawl open at start and also in History** (the import case): counted once, never twice (match by visit id).
- **The bar fills mid-crawl** (an XP line with no percent): the header reads "full" at that kill, not at zone-out.
- **A ding in the crawl in progress:** only the XP after the ding counts, as for a closed ding row.
- **A reincarnation or a trio change in the crawl:** the open visit's trio and `LostClasses` follow the same rules as a closed row's.
- **Rates at the cap** (`CapRatesFrom`) stay on finished crawls: an open crawl is too little for a rate.
- **Nothing yet:** no crawl at 50 since the ding and none open: no bar, as today.
- **A number the change shows (Readers):** below.

## Readers
- The bar at the cap: owner `CapFills.Bar`, fed by `TrackerService.CapFillNow`. Readers: Home's header (`capFillLine`,
  home.js) and its strip (`capStrip`, `CapFills.Since`), the leg's "≈ N min to fill" (`CapRoutes.Leg`), Ask's route
  legs (`CapLegsFor` via `_capLegInputs`), Campaign's card (campaign.js `capFill`). The session chip
  (`SessionStats.CapBar`) must agree with it mid-crawl.

## Not doing
- The chest spill's estimate (≈ 34% shown, 29.3% true): it is marked "≈" and settles when the bar fills, by design.
- How often the page data is rebuilt: the test shows the bar is wrong in the engine even when asked mid-crawl.

## Where
- `src/EqlPathfinder.Engine/Live/TrackerService.Queries.cs`: `CapFillNow` (add the open visit's row, `VisitStats.From(cur, isCurrent: true)`, to `barRows` when History lacks its id), or `History`'s rows for the bar.
- `src/EqlPathfinder.Engine/Live/TrackerService.CapRoute.cs`: `CapRowOf` (its minutes for an open visit).
- Tests: `tests/EqlPathfinder.Engine.Tests/KunarkCapTests.OpenCrawl.cs`.

## Reviews
- architect: the fix is right (the open row is built as History builds its rows, the fields `CapRowOf` reads are all set, order doesn't matter to `CapFills.Bar`/`Since`, rates stay on finished crawls, the relevel branch shows no bar so needs nothing), and both new tests fail without it. Must fix: nothing proves the import case is counted once, since `HomeFarmingAt50BeforeKunarkCarriesTheCapFillWithTheBarIncludingTheOpenVisit` asserts `bar >= sessionBar` and a double count passes it; its one crawl is the whole bar, so assert `bar == sessionBar` (within 1e-6) and see it fail with the id check removed. Done by the lead: that test now asserts the bar equals the chip, and `ACrawlOpenWhenTheAppStartsFillsTheBarOnce` starts the app a minute after the crawl's last kill and asserts the same. Both pass with the id check removed too: the start-up read never leaves the open crawl in History and in Current at once today, so the check is a guard, and the two tests hold the count end to end.
