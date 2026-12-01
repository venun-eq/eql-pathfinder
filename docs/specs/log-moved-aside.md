# When another app moves the game's log aside

Draft, 11-30: qa's reproduction. Three failing tests in `LogMovedAsideTests`; the build is not sized yet.

**Why:** The Community Edition's "Summarize and archive log" (off until the player turns it on) moves the log into
`Logs\companion-archive` past 100 MB, and the game starts a fresh log at the same path. Today Pathfinder carries on
in the fresh log, but loses the play it hadn't read yet, and its next full read (a release with `reread: true`, a
changed Kunark answer, a new install) sees only the fresh log: months of crawls, dings and loot drop out of History,
the Plan and Home. After: every line is read once, whichever file it ended up in.
**Players:** the regular who also runs the Community Edition with the option on; worst for one with months of history,
since a re-read wipes it down to the fresh log without a word.

```text
            today, after the move and a re-read     after
History     crawls since the fresh log began        every crawl, archived ones too
Roster      ranks from the fresh log only           ranks from the whole history
```

## What happens today (proven)
1. **Live, fresh log shorter than where Pathfinder had read to** (the usual case, mid-session or at the next start):
   it starts the fresh log from the top and carries on. Lost: whatever the game wrote to the old file after the last
   read: under a second while the app runs, a whole session if the game ran while the app was closed.
2. **Fresh log longer than that offset** (the app closed long enough for the fresh log to pass it): it reads the
   fresh log from the old offset, mid-line. Lost: the fresh log's start, and the old file's tail.
3. **A full read** takes only `Logs\eqlog_*`: `LogDiscovery.FindCharacters` doesn't look in subfolders. A re-read
   clears the stored history first (`ImportCoreAsync` → `_store.Reset`), so what was only in the archive is gone.
4. **What's stored** points at no file's identity: `Checkpoint.Offsets` is a byte offset per full path, with no size,
   first-line time or hash. Nothing goes wrong at startup; the offset just means nothing once the file is new. The
   archived paths' offsets are kept but read by nothing past `HasHistory`.
5. **Unknown, not guessed:** what the Community Edition names the archived file (a second archive can't keep the
   game's name), whether "summarize" also writes a summary file or trims or zips the log, and when it moves it (while
   the game runs, at its own start, at the game's exit). A name with `_` after the server
   (`eqlog_Venun_oggok_2026...txt`) would not match `FileRx` even in the top folder.

## Done when
- [x] Lines written to the log before it was moved aside are read from the archive, then the fresh log - `PlayWrittenBeforeTheLogWasMovedAsideIsStillRead` (fails: dings [21, 23], 22 missing)
- [x] A fresh log already longer than the old offset is read from its start - `AFreshLogLongerThanTheOldOffsetIsReadFromItsStart` (fails: [21, 23, 24])
- [x] A full read (new install, re-read, Kunark answer) takes the moved logs, oldest first, each line once - `AReadOfTheWholeHistoryTakesTheMovedLogsInOrderOnce` (fails: [22, 23])

- [x] Decision 10's four tests: the fight meter after a move, a `_` name and a non-text file, the live path missing at start, a copy of the whole folder - `TheFightMeterReadsAFightFromBeforeTheMoveOnce` and three more in `LogMovedAsideTests`

## Edge cases
- **Starting and stopping:** the move while the app is closed is cases 1 and 2 at the next start, through `TryResume`.
- **A second copy:** a `.bak` or dated split beside the archive overlaps it: files are read in first-line order and
  `SkipThrough` drops lines at or before the last one read, so nothing counts twice (the third test repeats a line).
- **Same name, different thing:** two archives in one folder, or a player's own backup in another subfolder: ordered
  by first line, as above. Another character's archive stays under its own key.
- **Nothing yet:** a new install right after a move made while the game was closed finds no `Logs\eqlog_*`, so
  `FindLogsDir` says there are no logs until the game writes one. Fix with the subfolder search; no test, not proven.
- **The rules change:** a release that raises `EngineState.CurrentVersion` re-reads; with the fix it keeps the archive.
- The fight meter tails the same file the same way (`FightMeterService.Step`, `_liveOffset`): same cause, same fix,
  and its full read uses the same `_logs.Files`.

## Not doing
- Reading a zipped archive or a summary file, until we know the Community Edition writes one.
- Moving or trimming logs ourselves.

## Proposed tier: risky
What a full read takes changes what's stored, and telling a replaced log apart well may need a new checkpoint field.
- Full reads finding the archive (case 3): `FindCharacters` searches `Logs` and its subfolders. Small in code.
- Live tail across the move (cases 1, 2): a log whose first line is later than `Checkpoint.LastTime`, or is shorter
  than the offset, is new: find the moved file (first line at or before `LastTime`, length at least the offset), read
  it on from the offset, then the fresh one from 0 with `SkipThrough = LastTime`. Storing the live file's first-line
  time in the checkpoint makes "new" exact: the architect's call.

## Decisions
The architect, 11-30, before code. Lines 1 and 2 are the user's answers (11-30; they don't have the Community Edition,
so its file names and whether it zips or summarizes stay unknown). Nothing new is sent, nothing costs money, and a
later release with a version raise undoes all of it, so nothing else here is the user's.

1. **Which files are a character's logs (the user).** Any `eqlog_<Name>_<server>` followed by the end of the name or
   a character that isn't a letter or digit (`.txt`, `.txt.bak`, `_2026-11-30.txt`, ` (1).txt`), in `Logs` and every
   folder under it: `FileRx` loses its `\.`, and `FindCharacters` and `FindLogsDir` share one recursive search. It
   skips folders that are links (reparse points, so no loop) and folders it can't open, and takes hidden files as today.
2. **Plain text only (the user).** A file is a log when `LogReader.FirstTime` finds a log time in its first 16 KB, as
   today: a zip, or anything else without one, is left out by its content whatever its name. Nothing is unzipped. A
   summary that quotes log lines would pass; line 4's order makes its lines repeats.
3. **A replaced log is told by its first line's time, stored.** A log only grows, so its first line never changes,
   and a fresh log's is later. New: `Checkpoint.LiveStart` and `FightCheckpoint.LiveStart`, a nullable time in the
   checkpoint's JSON (no column; off `EngineState`, so `RereadGuardTests`' hash stays). The file at the live path is
   the one read when it is at least as long as the offset and its first line's time is `LiveStart`. Size alone misses
   cause 2. The offset and `LiveStart` are saved in one commit and always name one file. It is a clock time: it stays
   in the checkpoint on this PC, as `LastTime` does.
   An existing checkpoint has none: line 7's re-read writes it. A null one with an offset above 0 (an older app wrote
   it) keeps today's rule plus "a first line later than `LastTime` is a new log", and no tail is looked for.
4. **A full read: order and repeats.** Files by first line's time, then the longer first, then the path, so the order
   is the same on every run and a shorter copy from the same moment is all repeats. Each file skips lines at or
   before the last line read (`SkipThrough`, the meter's `_skipThrough`), as today. A file with the same first-line
   time and length as one already taken is a copy and stays out of `Files` (the live path is the one kept): a backup
   of the whole folder then costs nothing to read.
5. **Following the live log across a move: one function in `IO`, called by both readers** (rule 8). From the live
   path, the stored offset, `LiveStart` and the last line's time it answers what to read next, as a list of (file,
   from, skip repeats) and the new `LiveStart`; each service runs the list through its own `ProcessLine`.
   - The same log: on from the offset, as today.
   - Missing, shorter than the offset or another first line, with an offset above 0: search again (line 1) for this
     character's file, not the live path, whose first line's time is `LiveStart` and which is at least as long as the
     offset; the longest wins. Read it from the offset to its end with no skipping (the offset is exact) and put its
     path and end in `Offsets`. Then the file at the live path from 0, skipping lines at or before the last one read,
     and `LiveStart` becomes its first line's time. No file there: offset 0 and a null `LiveStart` are stored (the
     entry stays: `HasHistory` counts entries), so the search runs once a move and the next log starts from its top.
   - The `Logs` folder itself missing: nothing changes, as today.
   - Both reads are in one step, so rows and checkpoint land in one commit; a stop in between repeats the step.
   - Any live read from 0 skips lines at or before the last one read. That is the full read's rule, so a re-read
     gives the history the live read gave, and it ends today's double count when a log is cut down to its tail.
6. **What can't be recovered.** Lines written to the old file after the last read are only in that file. Line 5 reads
   them when it is found; when it was zipped, deleted, renamed out of the pattern or moved out of `Logs`, they are
   gone, and the fresh log is read from its top with no notice (a notice is new for players: the designer's, another
   row). Holding the log open between reads would follow a rename while the app runs, not while it's closed, and
   keeps a handle on the game's file: not taken.
7. **Re-read: yes, both readers.** `EngineState.CurrentVersion` and `FightMeterService.CurrentVersion` each go up by
   one, `RereadGuardTests`' versions with them and its hashes unmoved (the proof that a player with no moved logs
   gets the same history), and the note says `reread: true`. A history an earlier re-read already cut down to the
   fresh log comes back only this way. Left out: re-reading whenever an unread file turns up. At a start after a move
   it would run before line 5 and read everything where the tail is enough.
8. **The fight meter shares the fix:** line 5's function, the same `Files`, its own `LiveStart`. Its saved offset
   still moves only while no fight is open and `LiveStart` moves with it, so the saved pair may name the moved file
   while memory is on the fresh one; a restart follows the move again, and a fight's key keeps it from doubling.
9. **Sent, others, cost, undo.** Nothing new leaves the PC: the megabytes read (usage) and the setup report's file
   count now include moved logs, the kind `site/privacy.html` already names, so that page stays. Shared units are the
   same facts: `job: false`. An older app skips `LiveStart` (unknown JSON members are ignored) and writes it back
   null: line 3's fallback. Cost: 16 KB read from each file at start, in setup and once a move; a full read grows by
   the moved logs' size, and its percent already counts bytes. Undo: the old search and a version raise.
10. **Tests the engineer adds** to qa's three: the meter after a move (a fight from before it, read once); a name
    with `_` after the server, and a file with a log's name that isn't text, through `FindCharacters`; the live path
    missing at start with the moved log in a subfolder (that session is read, and the next log there starts from its
    top); a copy of the whole folder in a subfolder leaves the history as it is without the copy.

## Where
- `src/EqlPathfinder.Engine/IO/LogDiscovery.cs`: `FindCharacters`, `FindLogsDir`, `FileRx`
- `src/EqlPathfinder.Engine/Live/TrackerService.cs`: `Step` (the live offset), `ImportCoreAsync`
- `src/EqlPathfinder.Engine/Combat/FightMeterService.cs`: `Step`
- `src/EqlPathfinder.Engine/Storage/PathfinderStore.cs`: `Checkpoint`
- `tests/EqlPathfinder.Engine.Tests/LogMovedAsideTests.cs`

## Reviews
- architect: 11-30, b0ef1abb: sound against the ten Decisions. qa's three tests unchanged since 8a42b8d7; the meter test fails without `LogFollow` (the rat is lost: 2 fights, not 3). Fixed in review: a file in a subfolder that can't be opened (`UnauthorizedAccessException`) threw out of `FindCharacters` and, after a move, out of every step; it is now left out like one with no log time. Accepted: the first line is compared at the first step only, later steps go by size (a 100 MB log can't be outgrown in 250 ms). Should fix: after the moved tail is read, a throw before the live read re-reads the tail next step with no skip; set the live offset to 0 and `LiveStart` to null right after the tail read in both `Step`s. Done by the lead in both `Step`s.
