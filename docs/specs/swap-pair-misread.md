# Swap rows stamped one swap early

**Why:** A player who finished CLR/SHD/WIZ (37 to 50 after a login) is told it's a parked relevel. The app stored the
dings 38 to 50 and every visit between them with no trio, and its roster still has CLR at 37 with no cap. After this
fix, a re-read gives those visits and dings their trio back, and the roster has CLR, SHD and WIZ at 50 from the last ding.
**Players:** anyone who swaps loadouts with the app open: the cause is in every session. It's worst after a login, where a
second row at the login's time takes the whole stretch to the next swap.

**The cause** (checked on the reporter's files, 12-01): EverQuest writes `dbg.txt` in chunks. With the game running,
`dbg.txt` ended at 02:45:34 while the slot 5 files had been written at 03:02:53 and 03:03:01. `LoadoutWatch.Poll` waits
2 s for the slot files to settle, then `SwapTime` stamps the row with the last swap `dbg.txt` shows at or before the
file's write. With `dbg.txt` behind, that's the swap before, or the login's arrival when there's none. Each row names
the right slot with the previous swap's time:

| Row | Stored | What happened (the /who lines and the files) |
|---|---|---|
| 23, 24 | 3 at 12:08:08, 2 at 12:08:08 | 3 at the login; 2 at 17:56:17 (/who SHD/SHM/WIZ 17:56:39) |
| 25 | 1 at 17:56:17 | 1 at 17:59:38 (/who PAL/MNK/SHM 17:59:39, slot 1's hot-button file written 17:59:38) |
| 26 | 2 at 17:59:38 | 2 at 17:59:56 (/who SHD/SHM/WIZ 18:08:56) |
| 27, 29, 30 | 6 at 17:59:56, 6 at 18:44:30, 5 at 18:44:30 | 6 at 18:44:30 (/who WAR/DRU/BRD 18:45:01; 29 is an app restart's row); 5 at 02:38:18 |
| 18, 19, 20, 21 | 4 at 19:00:13, 3 at 19:00:13, 2 at 21:45:36, 3 at 21:49:09 | 3 at 21:45:36, 2 at 21:49:09 (/who 21:52:46), 3 at 22:03:09 (/who 22:03:10) |

So of a pair, the first row is the slot on and the second is the next swap. Replayed by time, row 24 put slot 2, never
named, on from 12:08:08: every ding until 17:42:15 had no trio, so the roster never moved CLR/SHD/WIZ. A stale row's real
time is the next swap row's time whenever the row after is stale too (or an app restart's row repeating the slot):
that held for every row above.

## Done when
- [x] A row the watch writes while `dbg.txt` is behind its slot file is stamped near the file's write, never with the swap
  before it - `SwapPairTests.ASwapRowIsNeverStampedWithTheSwapBeforeItWhenDbgIsBehind` (fails today: 16:30:00 for a file written 16:35:01)
- [x] Re-read with the stored [3,2] pair at a login, the 13 dings after it carry CLR/SHD/WIZ -
  `TheDingsAfterALoginAreTheTrioPlayedWhenASecondRowSharesTheLoginTime` (fails today: all 13 null)
- [x] The roster has CLR, SHD and WIZ at 50 with ReachedCap at the ding to 50 - `TheRosterSeesTheTrioPlayedReachTheCapAtItsDing`
  (fails today: CLR 37, ReachedCap null, as the reporter's page data showed)
- [x] Through the chain of stale rows to the [6,5] pair, each /who names the slot actually on; the last row of the pair,
  with no row after it, waits - `EachWhoAfterTheChainNamesTheSlotActuallyOn` (fails today: slots 1, 2 and 6 named wrong, slot 5 named)
- [x] The [4,3] pair at an app restart: the dings 45 to 50 are RNG/ENC/BST's and it caps -
  `TheDingsAfterARestartAreTheSlotOnsWhenTheNextSwapSharesItsTime`; the /who lines after it name slots 2 and 3 -
  `AWhoAfterARestartChainNamesTheSlotActuallyOn` (both fail today)
- [x] On a copy of the reporter's database, re-read in an isolated copy: the 11-30 visits from 12:27 to 17:36 and the
  dings 38 to 50 have CLR/SHD/WIZ, and Home shows no parked CLR/SHD/WIZ - a query on the copy and `main-home.png`
- [x] Every loadout test still passes (`CurrentLoadoutTests`, `LoginSwapTests`, `LoadoutSwapRelevelTests`,
  `VisitAfterCompleteTests`, `TrioTimelineTests`) - `.\tools\check.ps1`
- [x] The note says `reread: true`, and `RereadGuardTests`' version is raised in the same commit

## Edge cases
- **A file format from one watch:** `dbg.txt` lags the slot files by minutes (17 min on 12-01). Add it to docs/quality.md's
  row and to docs/log-formats.md, "Which loadout is on".
- **Starting and stopping:** an app restart's first row repeats the slot on with its true time (rows 18, 22, 29): it
  isn't stale, and it gives the stale row before it its time.
- **The game isn't in the world yet:** a login's row (23) is the slot on; the held-swap rules (login-swap) are unchanged.
- **Same name, different thing:** two swap rows to different slots at the same second are never two real swaps (one arrival
  each), so the second is always a later swap.
- **Nothing after:** a stale row with no swap row after it (30) waits for the next row; a restart's row then times it.
- **Old versions in the field:** an older app keeps writing stale rows until it updates; the replay reads them all the same.
- **Re-sends and limits:** the re-read changes stored visits' trio. The architect checks that sharing doesn't re-send them all.

## Not doing
- Rewriting stored `loadout_events` rows: they stay as written, and the reading changes (as login-swap did).
- Waiting for `dbg.txt` to flush before showing the slot: live, the slot on is known when its file settles.
- The 18:45:11 reincarnation that `dbg.txt` reads as a class change (row 28): its time is right, and the burst already names the slot.

## For feature/relevel-model
`loadout_events` and the trio columns mean what they did. But a stored swap row may be stamped one swap early: a swap row
at or before the previous swap row's time, to another slot, happened at the next swap row's time. Read the rows
through the engine's replay, not by `time` alone. After the re-read, the stored visits and dings have their trio.

## Where
- `src/EqlPathfinder.Engine/Live/LoadoutWatch.cs`: `SwapTime` (and `Poll`, which calls it)
- `src/EqlPathfinder.Engine/IO/ClientDebugLog.cs`: `ClientSession` has to say how far `dbg.txt` reaches
- `src/EqlPathfinder.Engine/PathfinderEngine.cs`: `Queue`, `ApplyQueued` (re-time a stale row before it's applied)
- `docs/log-formats.md`, `docs/quality.md`; `docs/releases/next/swap-pair-misread.md`

## Decisions
The architect, 12-01, before code. 2, 4 and 5 add behaviour the six tests don't hold yet: each needs its failing test first.

1. **Stored rows stay as written, and the engine's replay re-times them** (`PathfinderEngine.Queue`/`ApplyQueued`, where
   the tests reach). A row is what the watch saw and its real time is worked out (rule 1): a wrong rule is mended by
   another re-read, where a rewrite of the only copy can't be taken back. A one-time rewrite would also miss the rows an
   older build, or a rolled-back one (`ship.ps1 -Promote`), writes after it ran.
2. **What's stored: one new column on `loadout_events`, how the row's time was known.** `timed TEXT`: NULL on every row
   an older build wrote ("the last swap `dbg.txt` showed", which may be one swap early), `'dbg'` or `'file'` from this
   build (3). The chain rule can't tell an old stale row from a right one by its time, so without a mark it runs on into
   the rows this build stamps correctly and reads each of them one swap late. Only NULL rows are ever re-timed; a marked
   row is taken at its time and ends a chain. Added by `ALTER TABLE` as `kills.xp_unknown` was (code-map recipe 7), and
   nullable, so a rolled-back build's four-column INSERT still works. The UNIQUE key and INSERT OR IGNORE stay (a repeat
   keeps its first mark). `LoadoutSwapped` carries it as a member whose default is the old rule, so the tests' rows and a
   saved checkpoint's `PendingSwap` read as before. The column itself needs no re-read.
3. **A new row is stamped at once and never held for `dbg.txt`.** Everything reads the loadout on live (rule 12), and a
   row held 17 minutes puts each ding in between on the slot left until a re-read. `dbg.txt`'s swap is this swap when it
   lies within a few seconds of the slot file's write, either side (the arrival line can follow the file): its time,
   `'dbg'`. When `dbg.txt` reaches past the write with no swap near it, the file was saved again (zoning, a camp) or it's
   a login: the last swap before the write, or the entry, as today, `'dbg'`. When `dbg.txt` ends before the write: the
   slot's own first write of this swap, `'file'`, not the hot-button file about 6 s later. Never the swap before. Players
   /who within a second of a swap (rows 25 and 21), so the second is pinned on the reporter's files: a /who typed on the
   new slot is never before its row.
4. **The next swap row times a stale row only inside one game run.** `dbg.txt` is rewritten at each start, so a row from
   a later run carries that run's entry time, not the earlier swap's. A chain that crossed a login would read a player
   with one swap a session a whole session late, every session: worse than today. When a login line is read while a stale
   row from before it waits, the row is applied at the last line before that login ("a login is never a swap": the last
   slot swapped to was on at the logout), and the new run starts clean. A row stamped inside this login's own window
   (login-swap: 2 min before to 30 s after) is this run's and keeps waiting. **The limit:** the last swap of a run under
   the old watch has its real time in no file. Its stretch reads as the slot before, where today it reads as the slot
   swapped to from one swap early; every stretch before it is right, where today each is wrong. The release note
   promises what this gives and no more.
5. **Two things at once.** (a) `TrackerService.Step` queues every row after the cursor again at each sighting, so a
   waiting row arrives twice: `Queue` takes a row id once, or the copy reads as "a restart's row repeating the slot" and
   times the row with its own stale time. (b) `State.LoadoutRow` is the highest row applied: a class-change row applied
   while an earlier swap row waits moves it past that row, and a restart then drops it. The cursor stays below the lowest
   row still waiting. (c) The watch polls once before a re-read queues its rows, on the tracker's thread (`LoadoutWatch`
   isn't safe from two), so this build's row for the slot on now can time the newest stale row in the replay, not after.
6. **What's sent, and the limit.** Nothing new leaves the PC: the mark and the slot stay here, `site/privacy.html`
   doesn't change, and the note needs no `job: true`. The re-read doesn't re-send every visit: a unit goes up only when
   its hash moved (`Sharing.cs`, `sent[u.Id] != u.Hash`), the hash is the unit's facts and the schema (`ShareUnits.Make`),
   and the engine's version is in the upload's header alone. What goes up: the crawls and stretches whose trio, trio
   source or rank changed, and the relevels whose trio changed (a new id, the old one withdrawn). The table began with
   current-loadout (11-19), so that's days of play, under the server's 3000 units and 16 MB a day; past it, the rest
   goes tomorrow.
7. **Who else reads it (feature/relevel-model).** `time`, `kind`, `slot` and the trio columns mean what they did. New:
   the `timed` column, and one defaulted member on `LoadoutSwapped`. A row with `timed` set has its real time as stored;
   a NULL row is read through the engine's replay, as the section above says.
8. **Taking it back.** No row is rewritten and the column only adds, so a reverted build reads the same database and
   the next re-read undoes the reading. The revert note goes beside the ALTER, as `xp_unknown`'s does. The server, the
   updater and the infrastructure aren't touched.

## Reviews
- architect: 12-01, one must fix, fixed in 9ece1ead (lead line below). On the copy, BER/PAL/ROG is real (log 12-01 02:45:31, Race Reincarnation: High Elf,
  Paladin/Rogue/Berserker 3) and CLR/SHD/WIZ cap at 11-30 17:42:15 in the roster. Home lists BER/PAL/ROG because it's in
  "classes" (row 33, the reincarnation's own arrival at 02:45:34, and no /who since): not the re-timing (debt line).
  **Must fix:** `PathfinderEngine.CutBefore` takes 11-30 19:03:44's "Welcome" for a new game run, but dbg.txt has one run
  from 11-30 12:07:26 (a re-login), so row 30 is applied at 19:03:4x where its real time is 02:38:18 (row 31, this build's
  'dbg' row for slot 5; LO6.ini written 02:25:53 and 02:34:55). Fix: a marked next row repeating the stale row's slot gives
  its time unless it lies in a later login's window (-2 min to +30 s); a test with a re-login between; the table's "5 at 19:03:30" reads 02:38:18.
- lead: 12-01, must fix read and closed. 9ece1ead: a marked next row for the stale row's slot gives its time, and `CutBefore` cuts only when the next row is inside a later login's window; new test `AReLoginInsideOneRunDoesNotCutAStaleRowTheNextMarkedRowTimes`, check green. No second review: the fix narrows one rule as the review specified.
