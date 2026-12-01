# Pages and the overlay read engine answers, not raw rows

**Why:** An architecture review found pages and the overlay deciding what the player sees by summing and filtering raw rows: Relevels' visits (race.js, its own start-to-end-plus-5-minutes rule beside the journey legs), Visits' and Loot's tiles (crawls.js, loot.js with `Date.now()` as the window and a copy of "above T5"), Upgrades' T5 of the bank (`n * 2 ** (r - 5)` twice), the overlay's drop banner and "above T5 this crawl" (its own list, T5 and filter). After: one engine answer for each, the page draws it (engineering rules 8 and 14).
**Players:** everyone; nothing is drawn new, and no number moves except where an edge case below says so.

## What the player sees
Before and after look the same: Visits' six tiles, Loot's tiles and tier table, Upgrades' bank and plan lines, Relevels' crawls per relevel, the overlay's drop banner and its "above T5" line. Visits' and Loot's tiles are filled a moment after a filter changes (the window answers), the old tiles staying until then.

## Done when
- [x] `Stretches.VisitsOf(rows, journeys, journey)` is the crawl visits of one relevel (start to end + 5 min when done); each journey sends `visitIds`; race.js and home.js read them - `PageAnswersTests.VisitsOfARelevelAreItsCrawlsWithinFiveMinutesOfItsEnd`
- [x] `CrawlTiles.Of(shown rows)` gives Visits' six tiles (visits, active hours, levels, rate over rated visits, T5-eq, above T5); the page posts the ids it shows and draws the answer - `PageAnswersTests.CrawlTilesAreTheSixSumsOverTheVisitsShown`, `RatePageTests.TheT5TileIsADashWhenNoVisitShownHasARate`
- [x] `LootTiles.Of(rows, visits, fragmentValue, filter, now)` gives Loot's per-tier table, tiles and places; the window is the filter's `Time` ("30d") against the engine's clock; the page's own `Date.now()` and tier math are gone - `PageAnswersTests.LootTilesCount...`, `LootTilesPageTests`
- [x] `MoteTiers.T5Of(bank)` is the one T5 of a bank; Upgrades' bank and plan lines read it - `PageAnswersTests.TheBanksT5IsTheOneValuation`
- [x] `DropBanner.Of(drops, fragmentValue)` words the overlay's banner (best first, summed, fragments at their value); `DropBanner.InCrawl` picks the drops of the crawl on; `LiveSnapshot.CrawlHighTier` - `PageAnswersTests.DropBanner*`, `TheCrawlsDropsAreThoseSinceItStarted`
- [x] No page gets `drops` or `ledger`; the check is green

## Edge cases
- A search or box that leaves no visit: tiles are zeros and the rate "—", as now. A stale answer (a newer filter was posted) is dropped by its number.
- Loot before its answer arrives: tiles and drops wait ("loading every pickup…"); the ledger-and-notable-drops stand-in goes with `drops` and `ledger`.
- A relevel that overlaps the next one's first five minutes: the visit belongs to the first (Stretches' rule); the page took it for both. Not seen to differ in the shared logs.
- A visit without a difficulty (not a crawl) is not in a relevel's visits, as before.
- Drops: a fragment counts at the fragment value, a mote at its tier; "above T5" is Greater and up.

## Not doing
Ask's falls (ask.js `minutes >= 5`, newest 8, ±1 level: docs/debt.md), home.js "even" rules and duration formatters, the relevel selector, solvers internal, the overlay's Next and route. History stays on the pages that list visits (Visits, Home, Relevels): only their sums moved.

## Where
`Analysis/PageAnswers.cs` (new), `Analysis/PaceNumbers.cs`, `Analysis/Journeys.cs`, `Model/MoteTier.cs`, `Tracking/Records.cs`, `Live/LiveSnapshot.cs`, `Live/TrackerService.Queries.cs`, `Pages/PageData.cs`, `Pages/UpgradePage.cs`, `App/MainWindow.xaml.cs`, `OverlayWindow.xaml.cs`, `DevSnapshots.cs`, `web/js/{race,crawls,loot,upgrade,core,home}.js`.

## Reviews
- architect: Loot drew unknown as zero while waiting (must fix); crawlTiles posted on every push, VisitsOf J²·R, no overlap test (should fix); all fixed.
- designer: before/after shots byte-identical; Loot's and Visits' waiting states read as facts or blank and Visits' tiles stayed bright after a filter change (must fix); release note wording and the snapshot filters (should fix); all fixed.
