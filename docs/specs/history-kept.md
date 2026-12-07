# Pathfinder keeps what it has read

**Why:** A player who deletes, trims or zips an old log keeps every relevel, best and usual in Pathfinder, until the
next update that reads the logs again. That read clears what was stored and rebuilds it from the logs still in Logs,
so the play in the missing lines is gone for good: History's finished relevels, Ask's best places and Home's
usual. After the fix, whatever Pathfinder has read stays through every re-read.
**Players:** everyone who tidies their logs. Worst for the longest players: their logs are the biggest, the most
likely to be zipped or deleted, and hold the most relevels.

## Reproduced (12-01, qa)
Made-up log: two finished relevels (WAR/CLR/PAL and MNK/DRU/SHM, 35 to 50 at Kedge Keep D2 and Plane of Hate D4),
then RNG/ENC/BST at 36. Read once, then changed with Pathfinder closed, then the app's next start on a new version
(a new service on the same database, then `ImportHistoryAsync`, as `App.RebuildThenStartAsync` does). Before:
2 finished relevels, best for 40 at D2 Kedge Keep D2 (0.22 h a level), usual 35 to 44 at D2 1.99 h.

| What the player did | What's left after the re-read | Test |
|---|---|---|
| Deleted the log (the game starts a fresh one) | 0 finished relevels, no best, no usual | `RelevelsBestAndUsualAreKeptAfterTheLogIsDeleted` fails |
| Trimmed it to its latest lines (the third relevel on) | 0 finished relevels, no best, usual 0.5 h (the one crawl left) | `RelevelsBestAndUsualAreKeptAfterTheLogIsTrimmed` fails |
| Zipped it (a .zip in Logs, the game starts a fresh log) | 0 finished relevels, no best, no usual: a .zip isn't read | `RelevelsBestAndUsualAreKeptAfterTheLogIsZipped` fails |

**When it's lost:** not at the action, and not at a start that reads only what's new:
`AStartWithoutAReReadKeepsEverythingAfterTheLogIsDeleted` passes. It's lost at the first start that reads the whole
history again: the first start after a release whose note says `reread: true` (the reader's version raised,
`NeedsRebuild`), a changed Kunark answer (`App.Kunark`'s `RemakeForAnswerAsync`), or a read that didn't finish the
time before (`!HasHistory`). `PathfinderStore.Reset` deletes the character's visits, kills, loot and levels; only
`loadout_events` is kept. The control `AReReadWithTheLogInPlaceKeepsEverything` passes: the assertion is sound.

## Done when
- [x] After a deleted log and a re-read, the finished relevels, the best and the usual are as before - `RelevelsBestAndUsualAreKeptAfterTheLogIsDeleted`
- [x] After a trimmed log and a re-read, the same - `RelevelsBestAndUsualAreKeptAfterTheLogIsTrimmed`
- [x] After a zipped log and a re-read, the same - `RelevelsBestAndUsualAreKeptAfterTheLogIsZipped`
- [x] A re-read with the log in place, and a start without one, keep everything (controls) - `AReReadWithTheLogInPlaceKeepsEverything`, `AStartWithoutAReReadKeepsEverythingAfterTheLogIsDeleted`

## Edge cases
- A re-read exists to apply a new reader to old lines. Lines no longer in any log can't be read again: what was
  stored from them has to stay as it was read, and the lines still there are read with the new rules, each once.
- Trimmed: the lines kept are in both the store and the log. They must count once, not twice (log-moved-aside's
  rule: each line the player played is stored once).
- A read that stops part way (`DropHalfRead`) must not leave less than was there before it began.
- The fight meter: `FightMeterService` resets its own `FightStore` before its re-read the same way. Not tested
  here; likely the same loss for past fights.
- A copy of a log in a subfolder, or a log moved aside as plain text: already read and kept (log-moved-aside).

## Not doing
- Reading inside .zip files. Whether that's part of the fix is the architect's call; the tests ask only that what was
  read stays.

## Where
- `src/EqlPathfinder.Engine/Live/TrackerService.cs`: `ImportCoreAsync` (`_store.Reset`, then only `_logs.Files`)
- `src/EqlPathfinder.Engine/Storage/PathfinderStore.cs`: `Reset`
- `src/EqlPathfinder.Engine/Combat/FightMeterService.cs`: its `_store.Reset` before a re-read
- `tests/EqlPathfinder.Engine.Tests/HistoryKeptTests.cs`

## Decisions
Architect, 12-01. For 1.0 only: the smallest change after which no re-read can delete a row whose lines are gone.
The lasting model (Pathfinder's own copy of the lines it reads) is a later row and is not started here.

1. **Keep, don't stitch.** `TrackerService.ImportCoreAsync` calls `PathfinderStore.Reset` only when the logs still
   hold every stored row. Otherwise it deletes nothing and re-reads nothing: the store stays as it was read. Why not
   "keep the uncovered rows and re-read the rest": that puts a seam inside a visit or a relevel, where the fresh
   engine knows neither trio nor level, and a wrong stitch double-counts the very history this protects, four days
   before 1.0. Deleting nothing is the one version that is provably lossless. The check is in the engine, before
   the Reset, so every caller has it (the app's start, the Kunark answer, setup, the Cli, the snapshots).
2. **"Still hold" is by time, one pure function.** `LogCoverage` (new, `Engine/IO`): each file there now gives a
   span, its first line's time to its last (`LogReader.FirstTime`, a new `LogReader.LastTime` from the file's tail);
   spans are merged; the gaps are before the first, between, and after the last. The history is covered when no gap
   holds a row: a new `PathfinderStore.AnyRowsBetween(character, after, before)` over `kills.time`, `loot.time` and
   `visits.start`, which are all a log line's time (`levels` only if every kind's time is confirmed a line's). Not
   the checkpoint's `Offsets`: a start between the tidy-up and the update has already overwritten the live offset.
   By time, a log moved aside is still covered, and a deleted middle file is a gap. A file read from `Files` that
   is gone by now gives no span; no file at all is one gap.
3. **Not covered, with a stored checkpoint (the usual case):** load memory from the store as the constructor does
   (one shared method: visits, high-tier drops, party kills, the engine from the stored state), then stamp and save:
   `State.Version = EngineState.CurrentVersion`, `ReadWith = Ownership.Key(_options.Expansions)`, entered counts
   applied, `_importFailed = false`, progress 100, no `UsageMetrics.Import`. `NeedsRebuild` must be false afterwards:
   `App.Kunark`'s `AnswerAfterRead` and `RemakeForAnswerAsync` loop while it is true, and sharing is held while it
   is true. Tracking then follows the log as after any start: `LogFollow.Next` already reads a rewritten or fresh
   live log from its top with `SkipThrough = State.LastTime`, so a trimmed log's surviving lines count once.
4. **Not covered, no stored checkpoint** (a read that stopped part way and then a tidy-up, or an unreadable
   checkpoint): no Reset either. A fresh engine reads the files with `SkipThrough` starting at the latest stored
   row's time, so only lines after what is stored are added. Covered with no checkpoint is today's path, unchanged.
5. **The seam is ruled out.** Under 1 a trimmed log is never re-read, so stored rows and re-read rows don't meet
   inside a relevel. Under 4 the join is at the end of what's stored, as when a log starts mid-play. This narrows the
   first edge case above for 1.0: lines still in a log that no longer covers the history keep their old reading.
6. **What's stored:** no table or column. One nullable field in the checkpoint's JSON, `Checkpoint.KeptFrom` (int?):
   the reader version of rows kept without a re-read, the lowest so far; null when everything stored was read by
   `State.Version`. It is what lets a later build find these histories and read them again once it can. No re-read:
   `EngineState.CurrentVersion` stays, the note says `reread: false`, `RereadGuardTests` is untouched.
7. **What's sent, and who else reads it:** nothing new. A kept history's rows came from an older reader, so its
   share says so in the field it already has: `SharePayload.Engine` is `KeptFrom ?? CurrentVersion` (one argument
   to the builder), or the job would take old readings as the current reader's. No server change, `job: false`,
   `site/privacy.html` unchanged.
8. **The Kunark answer.** A kept history stays as read with the earlier answer. Before Kunark's first day both
   lists give the same caps, so only play between that day and the changed answer differs, and it was played under
   the cap it was read with. Lines read after the answer use the new list (the service is remade with it).
9. **Limits and cost:** the check runs once per re-read: two small reads per file and at most three indexed
   `EXISTS` per gap. A wrong "not covered" would silently stop re-reads for everyone, so it has its own test (below).
10. **Taking it back:** nothing is deleted or migrated. A reverted build ignores `KeptFrom` and resets as before.
    To read kept histories again later, a build treats `KeptFrom != null` as due.
11. **The fight meter is out of this branch.** `FightMeterService.Import` resets fights.db the same way, but only a
    raised `FightMeterService.CurrentVersion` triggers it: not the Kunark answer, and no release before 12-08 raises
    it. `LogCoverage` is written so the meter can call it; the line is in docs/debt.md, to be paid before that
    version is next raised.
12. **Not in 1.0, said plainly:** (a) a full re-read of a covered history still resets first, so a read that stops
    part way and a log tidied before the next start loses what wasn't read yet; making the re-read all-or-nothing
    changes the store's transactions and belongs with the lasting model. (b) Kept histories don't get later reader
    fixes on their old lines until then. (c) Reading inside .zip files: no.
13. **The release note** (the `release-notes` skill words it; `reread: false`, `job: false`, bump as a fix) says
    two things: from this version, deleting, trimming or zipping a log no longer costs any history at an update;
    and what an earlier update already removed is not brought back by this one. It may add the one true way back:
    with the old log's .txt back in Logs or a subfolder, the next update that re-reads logs reads it again.

**Tests the decisions need** (engine tests in `HistoryKeptTests`, each failing before its code, in the order of
proof; the first three exist):
- Kunark answer first: `AChangedKunarkAnswerKeepsEverythingAfterTheLogIsDeleted`: the next service has another
  `Expansions` list, `NeedsRebuild` is true before the read and false after it, and everything is kept.
- The stopped read: `AReadStoppedPartWayThenTheLogDeletedKeepsWhatIsStored`: a read of the log in place is cancelled
  from its progress, the log is deleted, and the next start's read removes no finished relevel that was stored.
- A `reread: true` release: `AnOlderReadersHistoryIsKeptAfterTheLogIsDeleted`: the stored checkpoint has a lower
  `State.Version` (as `UpgradeTests` makes one); kept, `NeedsRebuild` false, `KeptFrom` is that version, and the
  share's `Engine` is that version.
- `AReReadWithEveryLogInPlaceReadsThemAgain`: the false positive. An older checkpoint and untouched logs: the rows are
  replaced by the read (a stored visit changed by hand comes back as the log has it) and `KeptFrom` stays null.
- `RelevelsBestAndUsualAreKeptAfterAMiddleLogIsDeleted`: an older log in a subfolder, the middle one deleted, the
  live one in place. And the trimmed test once more with the cut inside a crawl (`third + 10`).
- `LogCoverage` and `LogReader.LastTime` have their own small tests (overlapping spans, an empty file, no files).

Also in the branch: the lines for `LogCoverage`, `KeptFrom` and `AnyRowsBetween` in docs/code-map.md, and one
sentence on rule 6 in docs/engineering.md: a re-read replaces what's stored only when the logs still hold all of it.

14. **The user's answers (12-01):** the budget rises to 330k for the 1.0 part. Accepted as a debt line: a full re-read that
    stops partway, followed by a log tidied before the next start, still loses what wasn't re-read. Accepted until
    own-copy-of-lines: a kept history gets no re-read at all, so later reader fixes (e.g. Kunark week's `reread: true`
    fixes) don't correct its earlier play, even lines still in its current log; fixes reach only play after them.
15. **Built (engineer):** a stored history with no checkpoint (decision 4) is marked with no `KeptFrom` (its reader is
    unknown), so its share says the current engine.

## Reviews
- architect: 12-02, one must fix. Decision 4's read (no checkpoint, not covered) double-counts: `PathfinderEngine` skips
  lines through `SkipThrough` without moving `State.LastTime`, so a first file wholly stored leaves `lastEnd = null` and
  the next file is read from its top over rows already stored. Keep the join: `lastEnd = _engine.State.LastTime ?? lastEnd`
  in `ImportCoreAsync`'s loop, with a test (two files read, the read stopped in the second, a third deleted). Sound: the
  coverage check (Iso times match the stored ones, exclusive bounds, missing or empty files are gaps), the kept path
  (`NeedsRebuild` false, `KeptFrom` kept at its lowest), the share's `Engine`, and the false-positive test, which fails
  if `Holds` wrongly says "not covered" (`KeptFrom` would be 5).
- lead: 12-02, the must fix is done as written (`TrackerService.cs:257`), with
  `ARereadWithNoCheckpointAfterAMiddleLogIsDeletedCountsNothingTwice`: three logs read, the checkpoint emptied as a
  stopped read leaves it, the middle log deleted. It failed before the fix and passes after. A one-line fix of the
  named kind, so no second review.
