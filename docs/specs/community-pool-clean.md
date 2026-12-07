# Community numbers a relevel can be compared with

**Why:** "Our main value is derived from the community sharing" (the user, 12-05). The pool can't yet draw a "players
who share" line: some shared relevels read 1 to 50 in half an hour, and the per-level times mix solo and grouped play.
Players see no change in this branch; it makes the numbers right so the History line (row relevel-compare-history)
can be drawn from them.
**Players:** everyone who reads community numbers. Worst for **not sharing**, who has nothing of their own beside them,
and for players who rotate classes through several trios, whose shared summaries are the wrong ones.

## The cause (reproduced 12-05, read-only D1)
- A shared relevel takes its end level and "finished" from its classes' levels, which they may reach on another trio,
  and its hours from its own trio's play. One sharer: three trios shared as 1 to 50 in 0.45, 0.56 and 1.73 h, while
  their crawls on those trios covered 1 to 10. Another: BST/DRU/RNG 1 to 50 in 1.52 h, its crawls 1 to 9.
  The engine does the same with log lines (`RelevelSummaryShareTests`): SHD/CLR/ROG plays 1 to 10 and is sent as
  1 to 50, finished. 19 stored summaries claim 20+ levels in under 5 h.
- The job never reads the summaries (it reads crawls and hunts), so nothing published is wrong today. But it has no
  per-level table across places, so there is nothing to set a relevel beside.

## Done when
- [x] A shared relevel ends at the level its own trio's play reached, and is finished only when that play reached the cap - `ARelevelWhoseClassesWentOnToFiftyOnAnotherTrioSharesOnlyTheLevelsItsOwnTrioPlayed` (fails: 50, not 10)
- [x] No shared relevel claims levels faster than its own crawls gave them - `NoSharedRelevelClaimsLevelsFasterThanItsOwnCrawlsGaveThem` (fails)
- [x] The trio that did climb keeps its whole climb - `TheTrioThatClimbedToFiftySharesItsWholeClimb` (a guard: passes today)
- [x] The job publishes minutes a level at rank 0 for each level, fast (D0-D2) and farmed (D3-D4), solo and grouped apart - `EachLevelHasMinutesForFastAndFarmedDifficultiesWithSoloAndGroupedApart`
- [x] Each player is one voice: the number is the middle player's, with the middle half beside it - `ThePoolsNumberIsTheMiddlePlayersNotTheMostCrawls`
- [x] Play from before the 11-10 patch sets no number - `PlayFromBeforeThePatchSetsNoLevelsNumber`
- [x] A level with too few players has no number (`min_players`, `min_crawls`) - `ALevelOnlyOnePlayerSharedHasNoNumber`
- [x] A reincarnated player's minutes are read at rank 0 - `AReincarnatedPlayersMinutesAreReadAtRankZero`
- [x] The file carries the table as an addition, and today's apps still read it - `ThePublishedFileCarriesTheLevelsAndAnInstalledAppStillReadsIt`

All in `tests/EqlPathfinder.Engine.Tests`; the six `CommunityLevelsTests` fail on `Assert.NotNull` against the stub.

## Each impossible summary, and what happens to it
- **Classes finished on another trio** (rotation, swaps): the fixed app re-sends it with its true span (same id, new
  content), overwriting the stored one on the sharer's next sync.
- **Later crawls with no trio** (the BST/DRU/RNG case): the summary ends where its trio's crawls end; the crawls
  without a trio still count in the per-level table, which needs no trio.
- **From an app that never updates:** stays stored as it is. The job doesn't read summaries, so it reaches no number.
- **Log turned on mid-relevel:** starts at the first level seen. True as far as it goes; no change.
- **Power-leveled by a group:** real. Its crawls are grouped, so they land in "group", never beside solo play.

## Edge cases
- **Nothing yet / too little:** an empty pool gives an empty table, never zeros. A cell under the rules is left out.
- **The rules change:** the 11-10 patch cut (`RouteAnalysis.FarmPatch`, all of 11-10 counts as before, as Ask does);
  bonus-XP crawls, pre-nerf DDD and impossible crawls are left out by `CommunityBuilder.Visit`, as today. Levels past
  49 (Kunark, from 12-08) are rows like any other: the table is a list, not 49-long arrays.
- **Old versions in the field:** `levels` is a new field; schema stays 2, nothing else changes meaning. Old apps keep
  sending their summaries, unread. `SharedRelevel` keeps its fields; `LevelTo` and `Finished` become true values.
- **Re-sends and limits:** only relevel units re-send (a few dozen per sharer, one time), far under the daily limit.
- **Same name, different thing:** two trios sharing classes are two relevels; neither takes the other's levels.
- **A second copy:** each player is one voice, so a player's duplicate crawls can't outweigh the others.
- **Something leaving the PC:** nothing new is sent; `site/privacy.html` needs no change.

## Readers
- Minutes a level for the pool: owner `CommunityBuilder.Levels` → `CommunityFile.Levels` (v1.json). No reader in the
  app yet: `CommunityData` reads it in the History branch, with its own test there.
- A relevel's span and finish as sent: owner the journey (`Journeys.Build`); readers `ShareBuilder.Build`
  (`SharedRelevel`), then `ShareUnits.From` (`level_end`, `derived.finished`). History, Home and the race keep
  `Journey.LevelNow`/`Done` as the rotation spec defines them (all members at the cap).

## Not doing
- The History line and anything players see (row relevel-compare-history).
- Open-world hunts in the per-level table (3% of hours since the patch): a question below.
- Deleting or quarantining stored summaries: the architect's call, then the user's go.
- Worker changes: it stores units as sent and doesn't judge a summary. No Worker test for that reason.

## Where
- `src/EqlPathfinder.Engine/Sharing/SharePayload.cs`: `ShareBuilder.Build`, the `relevels` select (`j.LevelNow`, `j.Done`)
- `src/EqlPathfinder.Engine/Analysis/Journeys.cs`: `Build`, `now`/`doneAt` from `ClassLevel`/`ClassCap` (lines 219-228)
- `src/EqlPathfinder.Engine/Community/CommunityBuilder.cs`: `Levels` (stub), `CommunityLevel`, `CommunityFile.Levels`, `Build`
- `docs/community-job.md`: the new table; release note `job: true`, `reread: false`

## Decisions
The architect, 12-05. Given: what's stored and published is hard to take back, old apps keep sending until they
update, and no installed app may lose its community numbers. **None does:** nothing new is sent, the Worker and the
database stay as they are, and every app out today reads the new file as it reads today's.

**What's sent (the relevel summary)**
1. **The journey owns the span its own play reached; `ShareBuilder` only selects it.** `Journeys.Build` gives each
   `Journey` two more members beside `now`/`doneAt`, from the same `list` and `hunts`: `PlayedTo` (the highest level
   its own visits and hunts ended at, never below `LevelFrom`) and `PlayedDone` (one of its own visits ended at the
   cap of that visit's day). Both `JsonIgnore`, as `Levelings` is. `ShareBuilder.Build` sends `j.PlayedTo` and
   `j.PlayedDone`. A second formula inside `ShareBuilder` would be rule 8's two answers. `LevelNow` and `Done` keep
   the rotation spec's meaning, so History, Home and the race don't move.
2. **Same fields, same ids, true values. `ShareBuilder.Schema` stays 5, `EngineState.CurrentVersion` stays.**
   `level_end` and `finished` always meant where the relevel got to: this corrects a value, it doesn't change a
   meaning, and `site/privacy.html`'s line stays true. A relevel unit's hash is its whole content (`ShareUnits.Make`,
   no `facts` argument), so each corrected summary goes up once by itself, and nothing else does. A schema bump
   would re-send every crawl of every sharer for nothing. Nothing read from the logs changes: `reread: false`.
3. **A relevel summary is a worked-out number, and no published number is ever built from one** (rule 1). That is
   the answer to old apps: they send wrong summaries until they update, some never will, and no clean-up of the
   table changes that. The job reads `crawl`, `instance` and `stretch` and stays that way: `docs/community-job.md`
   gets this as a rule in this branch. Old apps' crawls are facts, so they count in `levels` like anyone's. A later
   feature that wants summaries adds a field then, and reads only summaries that carry it: nothing is lost by waiting.

**What's stored (the 19 summaries)**
4. **Leave them. No live write.** Nothing reads them. Each sharer's fixed app overwrites its own on the next sync.
   A quarantine wouldn't hold anyway: the Worker's upsert sets `quarantined = 0` whenever an old app sends changed
   content (an open relevel's hours change every session), and old apps make new ones. The guard that holds is on
   the reading side (3).

**What's published (`levels` in v1.json)**
5. **An added list in the same file, schema still 2**, as `placesPast49` was (ask-bands-past-cap, decision 1).
   `CommunityBuilder.Json` ignores a field it doesn't know, and an app given a file it can't read keeps its last
   saved copy. Missing, null and empty all mean "no levels": the History branch's reader holds to that, so the job
   can stop writing it and nothing breaks. At most (cap - 1) × 4 rows, about 25 KB, and no extra database reads.
6. **A row is `level`, `difficulties`, `play`, `players`, `crawls`, `minutes`, `low`, `high`.** The stub's `Group`
   becomes `Difficulties` (the test's `At` helper and one `Assert.Contains` follow, meaning kept): the file already
   has `group` for grouped play, and `{"group":"farmed","play":"group"}` would be misread for good. `Low` and `High`
   are `double?`, so the job can hold the band back later without a new shape. Rows sorted by level, difficulties, play.
7. **A name never changes what it covers.** `"fast"` is every difficulty outside `VisitKinds.DefaultFarmed`,
   `"farmed"` is those in it (D3-D4): the fixed default, never a player's own farm setting. `"solo"` and `"group"`
   are the job's existing split (`LevelingSegment.Filter`, `PlayFacts.GroupedFrom`). A different split (D3 alone,
   the open world) is new rows under a new name; a reader takes rows by exact name and skips the rest. No "all
   difficulties" or "all play" row: those are the mixes the 12-05 analysis found misleading, and adding one later is free.
8. **One reading of the facts.** `Build` works each sharer's segments out once (`Visit`, `SharerList`: bonus XP,
   pre-nerf DDD, impossible crawls and each sharer's own caps as today) and both the tables and `levels` read those;
   the public `Levels(crawls, stretches, rules)` goes the same way. A player's number at a level is their active
   minutes at that level over the levels gained there, at rank 0, from the same per-level pieces the place cells
   use (`PlayerAsk`/`AskData`): no second reading of kill rows and no second rank-0 formula. Only that level's own
   play: no window over neighbouring levels (the reader may smooth when it draws). Since the patch is Ask's own
   cut (`AskData.PlacesSincePatch`, `v.Start >= patch`): all of 11-10 counts as before.
9. **The number is the median of the players' numbers; `low` and `high` are their 25th and 75th percentiles**
   (linear between neighbours), one function beside `RouteAnalysis.Median`, rounded to 0.1. `min_players` and
   `min_crawls` gate a row. `max_share` has nothing to do here: it caps a player's weight in a mean, and in a
   median every player already counts once. The job always writes the band with `players` beside it; how many
   players a drawn band needs is the History branch's engine rule (rule 2), not the job's.
10. **Open-world hunts and instances without a difficulty set no row yet.** They have no difficulty to group by,
    hunts are 3% of hours since the patch, and they come later as rows under their own name (7) with no meaning
    changed. Stretches still go in, for the sharer's caps.

**The server, updates, taking it back**
11. **No Worker, migration or infrastructure change.** Release note: `job: true`, `reread: false`, a patch bump.
    Undo: `ship.ps1 -Promote <version>` puts the earlier app and job back, the file loses `levels`, and apps carry on
    (5). A corrected summary can't be put back to its wrong value, and nothing wants it to be.

## Built (engineer, 12-05)
- All Done-when proofs pass. `low`/`high` are held back below `min_band_players` (`CommunityRules.MinBandPlayers`, config key
  `min_band_players`), default 2, the row's own minimum. The user, 12-05: "We're not sharing sensitive data. And sharing is
  OPT-IN": player minimums are for statistical quality, and the page that draws a band decides how many players it needs.
  Test `ARowHasItsMiddleHalfFromItsMinimumPlayersByDefaultAndTheConfigCanRaiseIt`.
- `ThePoolsNumberIsTheMiddlePlayersNotTheMostCrawls` was corrected (own commit): it asks for `MinBandPlayers = 3`.

## Reviews
- architect: no must fix. Each Done-when test fails on a hand-made break (LevelNow sent: 50 not 10; no patch cut: a row at 30; crawl-weighted: about 18 not 40; no rank 0: r3 >= r0; fast/farmed or solo/group mixed: out of range); deb5703a kept the tests' meaning (decision 6, and the band rule). The level rows reuse the place-cell formula (`AskData.From`, as `PlayerAsk.Run`), no second rank-0 formula. Fixed: `PlayedDone` was a second copy of `doneAt`'s visit test, now read from it before the class fallback. Should fix: `PlayedTo` counts hunts but `PlayedDone` doesn't, so a climb finished in the open world reads "to 50, not finished"; count a hunt ending at its day's cap too, with a test.
- engineer (12-05): the should fix was done: `PlayedDone` also counts a hunt ending at its day's cap. Test `ATrioWhoseLastLevelsToTheCapAreAnOpenWorldHuntIsSentAsPlayedToTheCapAndDone` (RelevelPacesTests).
- lead: the user answered the open question (12-05: "We're not sharing sensitive data. And sharing is OPT-IN"): `min_band_players` defaults to 2, the row's own minimum; the test became `ARowHasItsMiddleHalfFromItsMinimumPlayersByDefaultAndTheConfigCanRaiseIt` (24 community tests pass).
