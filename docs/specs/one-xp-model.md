# Every XP bar is a view of one model

**Why:** At 50, Home's "Level 50's bar" and the overlay's level row each work the bar out their own way, and they
disagree. Report #57 (1.1.3-beta.1): Home said 43% while the game showed 91%; fifty-bar-percent patched that one case.
Two more remain. On a log that began after the ding to 50, Home says 16% and the overlay nothing. After a swap at 50,
the overlay says 20% (the lowest class's bar, as the game shows) and Home's card shows no bar. After this change,
every bar the app shows, below 50 and at 50, comes from one model of each character's XP (the user, 12-05: "ClassXp
(or some canonical model) is the sole provider of the XP bar").
**Players:** everyone at 50 before Kunark (12-08). Worst for a player who swaps trios at 50, or whose log began at 50.

## Done when
- [x] A log that began after the ding to 50: Home and the overlay show one bar, what the log saw, as a floor - `HomeAndTheOverlayShowOneBarAt50WhenTheLogBeganAfterTheDing` (fails today: Home 16%, the overlay nothing)
- [x] After a swap at 50, Home and the overlay show the trio's lowest class's bar (20%) - `HomeAndTheOverlayShowTheLowestClassBarAfterASwapAt50` (fails today: Home's card has no bar, the overlay 20%)
- [x] Mid-crawl after a chest that landed past the ding (report #57's shape), one number - `HomeAndTheOverlayShowOneBarAt50MidCrawlAfterAChestPastTheDing` (passes today; seen failing with the open crawl left out of Home)
- [x] An app restarted mid-crawl at 50 counts the crawl's kills once, on both - `AnAppRestartedMidCrawlAt50ShowsTheSameBarOnHomeAndTheOverlay` (passes today; seen failing as above)
- [x] 50's bar banked before Kunark is where 50 stands on Kunark's day - `TheBarKeptAt50IsTheStartOf50OnKunarksDay` (passes today; seen failing with a /who that resets each class's place)
- [x] Every reader below takes the bar from the owner, none sums History's rows: the bar at 50 joins `OwnedFactsAgreeTests` (the engineer adds it once the architect names the owner)
- [x] A change to what's stored comes with a re-read: `RereadGuardTests` (version and hash), the note's `reread: true`

All five tests are in `tests/EqlPathfinder.Engine.Tests/OneXpModelTests.cs`, real log lines through a `TrackerService`.

## Readers
- **A character's place in its level, at the cap or below** (percent of the bar, chest counted, sure or not): proposed
  owner `ClassXp` per class (`EngineState.ClassXp`), shown for a trio as its lowest class (`Tracker.TrioPlace`,
  `Tracker.PlaceInLevel`). Readers: the overlay's level row (`LiveSnapshot.LevelPercent`, OverlayWindow.xaml.cs:403)
  and its minutes to the next level (TrackerService.Snapshots.cs:65); Home's header and strip at 50 (`CapFillNow`,
  today `CapFills.Bar`/`Since` over History; home.js `capFillLine`, `capStrip`); the leg's minutes to fill
  (`CapRoutes.Leg`) and Ask's `capLegs` (`_capLegInputs`); Campaign's card (campaign.js `capFill`); the relevel's
  journey place (TrackerService.Level.cs:36, Journeys.cs:81); Ask's "where you are" (Queries.cs:351) and the route's
  start percent (TrackerService.Route.cs:124); one class's place (`Tracker.ClassPlace`).
- **A crawl's gain** stays a fact of that crawl, never a source for the bar: `VisitStats.CapBar` and the chest's share
  (`XpBars.Reward`, VisitStats.cs:104) on History and the overlay's recent rows (OverlayWindow.xaml.cs:253, 337); the
  session chip (`SessionStats.CapBar`, VisitStats.cs:286); the strip's places (`CapFills.Since`), whose sum is the
  bar unless the bar is full or a floor.

## Edge cases
- **Nothing yet:** no ding and no /who at 50: neither reader shows a bar.
- **Play the log never saw:** the ding before `/log on`: the bar is what the log saw, a floor that never goes down,
  on every reader (today only Home has it, as `CapFill.Floor`; `ClassXp` has no place).
- **A reincarnation:** the class drops to 1 and its bar is gone; the other two keep theirs. Today `CapBank.LostAt` and
  `LostClasses` say it for History's rows and the `reinc` step for `ClassXp`; one rule after.
- **The cap rises (Kunark, 12-08):** each line takes the cap of its day. A bar banked at 50 is 50's place from the
  rise; a full one dings 51 at the first kill. `ClassXp` clamps at 100 only while 50 is the cap.
- **The chest:** a fifth of its crawl's kill XP, "≈" until a ding or a full bar sizes it; at the cap it fills the bar
  to full at most. A chest past the ding spills into the new bar (report #57: ≈34% shown, 29.3% true).
- **A ding mid-crawl:** only the XP after it is in the new level's bar; the crawl's gain row keeps both parts.
- **Starting and stopping:** a restart mid-crawl (a test above); a query during the first read gets the model as read so far.
- **A re-read from the logs** rebuilds the model from the lines and gives the bar it had; a checkpoint from before this
  change (and version 29's `SeedClassXp`) still loads.
- **A trio not named:** while `TrioNow` is unknown, no bar at 50 (as today); best effort is marked so. Which trio played
  each stretch is one-trio-timeline's: a case where the slot's trio and History's filled-back trio differ **waits on
  that row** and has no test here.
- **Old versions in the field / what's sent:** community pace and sharing read crawl gains, not the bar: unchanged.

## Questions for the architect's Decisions
1. Which model owns the bar: `ClassXp` as it is, or a new one beside it? Does it gain a floor (the log began after the ding)?
2. What's stored: the cap state in `ClassXp` and the checkpoint, and what a checkpoint from before loads as.
3. How a re-read rebuilds it, and whether `CapBank`'s lost-bar rule and `CapFills.Bar` go, or stay as a check.
4. The session chip: a sum of crawl gains (today) or the model's bar now less at the
   session's start? Recommended: a gain, capped at what the bar holds.

## Decisions
The architect's, 12-05. Decision 4 is the user's and stays as today until they answer.

1. **The owner is `ClassXp`, as it is; no new model.** It is already one place per class, changed by one rule
   (`Tracker.ApplyStep`), stored, rebuilt by a re-read, reset by a reincarnation and carried over a cap rise (the
   clamp at 100 reads the cap of the line's day). A second model beside it would be the second owner this row
   removes. A trio's bar is `Tracker.TrioPlace`, the trio on's `Tracker.PlaceInLevel()`, one class's `ClassPlace`.
   Home's card takes `CapFill.Bar`, `Full`, `Estimated` and `Floor` from `PlaceInLevel()` (`LevelPlace` gains what
   it lacks at the cap); `CapFills.WithBar` stays the one place for the words.
2. **A floor, at the cap only: `ClassXp.Floor`.** A class of the named trio that has no place at the cap takes the
   XP and chests credited to it there from 0, marked a floor and never sure, the XP its segment read before the
   /who included. A ding, a full bar or a reincarnation ends it; a floor carried over a cap rise stays one until
   its ding. The trio's bar is a floor when the class that sets it is. Below the cap no floor begins: the ding is
   near and sets the place, and "at least" would give minutes to the next level a wrong start. The overlay's row
   carries the flag (`LiveSnapshot`) and marks it with Home's own words ("at least"), sent by the engine.
3. **What's stored: two fields in the checkpoint's JSON, no column or table.** `ClassXp.Floor`, and `ClassXp.From`:
   when its bar began (its ding; null for a floor, which began before the log). A "ding" `XpStep` keeps its time so
   a /who that replays it can set `From`. A checkpoint from before loads with `Floor` false and `From` null
   (System.Text.Json defaults; `SeedClassXp` is untouched). `EngineState.CurrentVersion` 31, the note's
   `reread: true`, `RereadGuardTests`' hash. Where the logs no longer hold it all (`LogCoverage`) the store stays as
   read: the bar is what `ClassXp` has (what the overlay shows today), a class with no place at the cap starts its
   floor from the XP read from then on, and the strip has no places until its next ding. No seed from History's
   rows: that would keep the second formula alive for one load.
4. **The session chip (the user's):** recommended, a sum of the session's crawl gains as today
   (`SessionStats.CapBar`), capped in the engine at the model's bar for the trio on. Not the bar now less the bar at
   the session's start: that needs the start's place stored, and a swap, a ding or a reincarnation mid-session
   changes whose bar it is.
5. **A re-read is the same lines through the same `ApplyStep`; no second path and no check copy.** `CapFills.Bar`,
   `Lowest`, `Of`, `CapDing` and the journeys' dings go, with `CapBarRow.LostAt`/`LostClasses` and the open crawl's
   row for the bar (the model has its kills). A second formula kept "as a check" is what report #57 was; the check
   is `OneXpModelTests` and the bar's line in `OwnedFactsAgreeTests` over every reader. `CapBank.LostAt` and
   `LostClasses` stay as History's row label only ("lost": hindsight over the roster's reincarnations, the same fact
   the `reinc` step reads); no bar reads them.
6. **The strip's places stay crawl facts, in the model's window.** `CapFills.Since` lists History's rows (and the
   open crawl) whose trio holds the class that sets the bar, from that class's `From` (a floor: every row at the
   cap; no `From` and no floor: none). The engine fits them to the bar: scaled down when they sum past it, the rest
   sent as one unnamed part when short, so the page adds and subtracts nothing.
7. **one-trio-timeline: the bar doesn't wait on it.** The model credits XP by segment and /who, as it does below 50
   today, and after this change no bar reads the trio History filled back per row. What waits: the strip's places
   and the chip where History's trio and the segment's differ (decision 6's rows, decision 4's sum). Nothing moves
   into that row; when it lands, `Since`'s rows and the session read its timeline.
8. **What's sent, everyone else, taking it back.** Nothing new leaves the PC; the community job and older apps read
   crawl gains, unchanged; no server change. Cost: one re-read per copy at the update, as version 30 was. Undone by
   `ship.ps1 -Promote <older>`: the older build ignores the two fields, sees a version above its own (no rebuild) and
   Home sums History's rows again.

**Build:** one branch, in this order: the model (decisions 2, 3: the overlay's half of the first test), then the
readers (1, 5, 6: both failing tests, `OwnedFactsAgreeTests`, docs/model.md and docs/code-map.md), then the chip if
the user takes decision 4's cap. About 300k for the engineer (250k to 350k); the readers are the larger half.

## Not doing
- Home at 50 without a mode (an Inbox row): it waits on this.
- Which trio played what (one-trio-timeline), and the chest's estimate itself.

## Where
- `src/EqlPathfinder.Engine/Tracking/ClassXp.cs`, `Tracker.Xp.cs` (`ApplyStep`, `WhoRule`, `TrioPlace`), `Tracker.cs` (`PlaceInLevel`)
- `src/EqlPathfinder.Engine/Live/TrackerService.Queries.cs` (`CapFillNow`), `TrackerService.CapRoute.cs` (`CapRowOf`)
- `src/EqlPathfinder.Engine/Analysis/CapFill.cs` (`CapFills.Bar`, `Of`, `Since`), `Tracking/CapBank.cs`
- Tests: `tests/EqlPathfinder.Engine.Tests/OneXpModelTests.cs`

## Reviews
- architect: 1 must (reinc-at-cap test lost) and 2 should (overlay floor words, unused parameter), all fixed; Since dropping "lost" rows accepted as debt (7df69e60).
- designer: 1 must (unnamed strip part drawn as a place) fixed; tooltip and release-note wording fixed in a4e49964.

## Hand-breaks (each fails when its guard is broken by hand, then restored)
- `NoteClassReincarnated` does nothing: `AReincarnatedClassStartsOverWhileTheOthersKeepTheirBarsAtTheCap` fails.
- `p = 0; e.Floor = true;` without the flag: `...WhenTheLogBeganAfterTheDing` fails.
- Home's card gets no bar at the cap (`place.Whole <= CapNow`): the four Home tests fail (log began after ding, mid-crawl, swap, restart).
- `ClassXp.Copy` drops `Percent`: `TheBarKeptAt50IsTheStartOf50OnKunarksDay` and the swap test fail.
- `WhoRule` resets a class already at the level (`<=`): the Kunark-day and swap tests fail.
- Home's bar one point off the overlay's: `OwnedFactsAgreeTests` ("level 50's bar") fails.
- Dropping the chest spill past a ding fails no test: the mid-crawl test guards that Home and the overlay agree (one model), not the spill's value; the value is `CapFillTests`' and `PerCharacterXpTests`' to keep.
