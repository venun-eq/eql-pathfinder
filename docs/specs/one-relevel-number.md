# One hours to go and one ahead or behind for your relevel

**Why:** The review of 12-01 (N1, C3) read relevel 24 â†’ 50 as 6.2 h on Home, 6.3 h on Ask, "â‰ˆ 7.4 h from Home's route" on Plan and
6.6 h on the overlay, and "3 min behind your usual" on Home beside "15 min behind your best at 24" on History. After: Home, Ask, Plan,
History and the overlay show one hours to go and one ahead or behind, and a test fails when two differ. Yours and the shared numbers
for a place at a level are weighed one way (place-one-answer, folded in).
**Players:** everyone releveling; worst for the regular, who checks Home against Ask before a night.

## Picture
```text
Before (12-01 review)                          After
Home 6.2 h Â· Ask 6.3 h Â· Plan â‰ˆ 7.4 h Â· overlay 6.6 h     one number, 6.2 h, on all five
Home "3 min behind your usual"                 the same words on History's line for the relevel
History "15 min behind your best at 24"        the race chart keeps its own labelled "best" line (question below)
```

## Parts (one engineer each; each commits and leaves the guard green)
1. **Engine (this branch's first part).** The spec, the tests, and one weighing of a place at a level: `Ask.Chain` takes
   `RouteModel`'s weight (`RouteCell.OwnWeight`), and `Ask.MineShare` / `PoolVisits` go. Guard tests for hours to go and ahead/behind.
2. **Reproduce the drift on real play.** The fixture agrees on every view (the guard passes), so the 6.2 / 6.3 / 7.4 / 6.6
   come from something the fixture lacks. Candidates: the overlay and Home read the saved route from two places (`options.Route`
   against the window's `saved`: "from here", pins, token fit); Ask's `from` against the journey's level; caches keyed by the
   hour (`_boardCache`, `_routes`); a relevel played at a level the board adds hours to. Needs the user's go-ahead to read the real
   log (docs/queue.md); the demo copy in `app-screenshots` can't show it. Each cause found gets a test in `OneRelevelNumberTests` first.
3. **Views read it.** Ask (`askroute.js` `routeAnswer`, the cards), the overlay's Next (`NextRanking.Leveling` still runs `Ask.Chain`
   level to level + 6: read `RouteAnswer`), Plan's board (`where.Hours`), History's Active column and its relevel line, Home's hero and
   verdict. One extraction: `BandHomeFor` and `TrioVerdictOf` both build the usual model and call `BandCompare.Judge`: make it one function.
4. **Words.** Whatever the question below settles; `tools/modelcheck.allow` lines for sums that leave the pages.

## Done when
- [x] A place both you and the players who share have played is weighed one way on Ask's chain and in the route model - `APlaceAtALevelIsWeighedOneWay`
- [x] Home, Ask, Plan, History and the overlay show the same hours to go (each choice, and after a ding) - `EveryViewShowsTheSameHoursToGo`
- [x] History's line for the relevel on says Home's ahead or behind - `HistoryAndHomeSayTheSameAheadOrBehind`
- [x] The drift of the review is looked for on real play (part 2, 12-01, the user's go-ahead): relevel 38 â†’ 50 read 3.9 h on Home's hero and verdict, Up next, Plan's board and the overlay, so no live cause was found; `EveryViewShowsTheSameHoursToGo` and `HistoryAndHomeSayTheSameAheadOrBehind` stand as the guard. A page's first data before the community file arrives (3.15 h) is in docs/debt.md
- [x] Every view on the beta reads the one answer; no page or window re-solves it (part 3). The off-beta `Ask.Chain` paths (AskPage.cs, NextRanking.cs) go with the beta in release-1-0
- [x] "Ahead or behind" has one reference in every sentence - `HistorysRaceSentenceComparesWithTheUsual`

## Edge cases
- **Nothing yet / too little:** a relevel with no crawl has no hours-to-go from the route; every view says nothing, not 0.
- **Play the log never saw / no usual:** no ahead or behind; every view says "no usual at these levels yet", never a different word.
- **The rules change / off the beta:** off the beta Home's hero is the finished relevels' model, and Ask is `Ask.Chain`. The beta comes off with
  release-1-0, so the guard runs on the beta's route and part 3 deletes the off-beta paths that remain then.
- **A second copy of a number:** the board's cache is keyed by Home's hours, so it can't be a different number.
- **Old versions:** nothing stored or sent changes.

## Decided (the user, 12-01)
Ahead or behind is **your usual** in every sentence and verdict (design rule 33); History's race card says "behind your usual at 24". The race chart keeps its dashed
best line, labelled as your best. Part 2 on the real log: views agree on the settled answer (Home, Plan, Ask, overlay, Up next 3.9 h); only the first page data of a
start, built before the community file arrived, differed (3.15 h).

## Not doing
- Changing the route's solve or the formulas of `RouteModel`; only which weight `Ask.Chain` reads.
- Deleting `Ask.Chain` (the beta's coming off does).

## Where
- `src/EqlPathfinder.Engine/Analysis/Ask.cs` (`Chain`, `MineShare`), `RouteModel.cs` (`Blend`, `OwnWeight`)
- Parts 2-4: `TrackerService.Band.cs`, `TrackerService.ClassRows.cs`, `NowAnswer.cs`, `NextRanking.cs`, `askroute.js`, `home.js`, `race.js`

## Reviews
- architect: (12-01) 3 must fix, 3 should fix; all fixed (the card reads the engine's verdict, a real sentence test, the gap line has its own legend entry; Blend's summary, ask-backtest, rule number).
- designer: (12-01) 2 must fix, 3 should fix; all fixed as above (release note wording, "your best" label kept); the off-beta wording is in docs/debt.md, with release-1-0.
