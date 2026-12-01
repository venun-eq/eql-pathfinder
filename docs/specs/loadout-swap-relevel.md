# A relevel keeps its crawls when you swap away and back

**Reproduction, 11-30 (qa).** Feedback #38-#40 (0.10.48, History → Visits) reproduced on main's engine with made-up lines
(`LoadoutSwapRelevelTests`). The player's log, `loadout_events` rows and dbg.txt aren't on this PC, and the fix doesn't
wait for them. Known from the user (11-30): a login is never a swap (after a camp the game loads the loadout you were
on), so the swap away was made in game and the file watch never registered it. The fix covers that, whatever the reason.

**Why:** relevel 5 (CLR/MNK/ROG Erudite) read right from 1 to 43. The player swapped to a loadout at level 1 for three
crawls (1→4, 4→6, 6→6, all "?") and back. From then on every crawl, 43→44 to 48→49, sat under "Leveling outside a
relevel" with "?", and the relevel stopped at 43. After the ding to 50 two crawls on their reincarnated Iksar SHD/SHM/NEC
read "? Erudite" at 1. After the fix the crawls after the swap back count in relevel 5 again, by their own trio.
**Players:** the regular who levels two loadouts side by side, without /who. Worst in Kunark week, when swaps peak.

## What the reproduction found
- **The game folder was found.** "? Erudite" at level 1 needs a reincarnation read while a slot was on: with no slot
  files `OnReincarnated` calls `ForgetLoadout`, and the race would be blank.
- **Both swaps seen: fixed on main.** Swapping away to a slot never met and back gives the back crawl CLR/MNK/ROG
  Erudite 42→43, and the crawl away "?" with no race, whether the relevel was named by a full burst
  (burst-names-loadout, on main, unreleased) or by a /who. On 0.10.48 a relevel named only by TrioInference (no /who, no
  full burst) has slot "classes", so its crawls after any swap back are "?": burst-names-loadout fixes that when the
  burst has three class lines.
- **The cause: one swap row not taken, and the relevel never recovers.** The swap away, made in game, has no row (the
  file watch never registered it), so the ding 42 → 2 is read as
  a stale memory: `OnLevel` wipes slot 3's classes, race and level and sets it "new". The row back to slot 3 then meets
  slot 3 already on, and `ApplySwap` returns early. Every crawl after is "?" (the report's 43→44 to 48→49), and the
  1→4 crawl starts at 1 ("?"), as in #39.
- **"? Erudite" is the same cause.** The race survives only when the engine still has the Erudite slot on as the
  reincarnation lines arrive: the swap to the Iksar loadout had no row either. Nothing in the log can tell that from a
  reincarnation of slot 3 itself, so it is fixed only by taking the row.
- **The ding to 50 on no row** is visit-after-complete's (#3): play after a crawl completes. Not this branch.

## Done when
- [x] A swap away whose row is missing, then the row back to the relevel's slot: the crawls after it are the relevel's
  trio and race from its own level (42→43 CLR/MNK/ROG Erudite) - `ASwapTheFilesMissedStillLetsTheSwapBackNameTheRelevel`
- [x] Both rows seen: the crawl back is the relevel's, the crawl away "?" with no race, named by a burst or a /who -
  `ARelevelSwappedAwayAndBackWithoutAWhoKeepsItsCrawls` (passes on main; seen failing with `ApplySwap`'s
  `State.Classes = null`)
- [x] The crawls after the swap back sit under relevel 5 in History, not "Leveling outside a relevel" - a `Journeys.Build`
  assertion added to the test above (this step couldn't make a journey from the test's lines: the engineer's)

## Edge cases
- **Same name, different thing:** a ding that jumps can be a missed swap or a class changed inside the slot
  (a silent reincarnation can't be one below 50: it needs the whole loadout at 50). Both must still leave the relevel's memory to come back on the next row to its slot.
- **A file format from one watch:** the login hold (login-swap) and the watch's "newest file" rule decide which rows
  count; a fix that changes either needs a real session's files with a camp, a login and a zone after it.
- **Starting and stopping:** a swap read late (app started after the swap) still names the slot swapped to, as today.
- **Old versions in the field / re-sends:** stored visits change trio (and journey) on the re-read, so their units
  re-send; the set of visits, their ids and every `Seq` stay (no visit is split), as visit-loadout-swap decided.
- **Nothing yet:** a slot never met stays "?" with no race (rule 2), as the passing test shows.

## Not doing
- Guessing which loadout a crawl was without a row or a /who (the level alone can't tell).
- The ding to 50 after a completed crawl: visit-after-complete.

## Where
- `src/EqlPathfinder.Engine/Tracking/Tracker.cs`: `OnLevel` (the jump that wipes the slot's memory), `OnSwap`/`ApplySwap`
  (the early return for the slot already on), `ConfirmSwap`
- `src/EqlPathfinder.Engine/Tracking/EngineState.cs`: `SlotMemory`, `CurrentVersion` (+1: what's stored changes, a re-read)
- `src/EqlPathfinder.Engine/Live/LoadoutWatch.cs`, `IO/LoadoutFiles.cs`: untouched (D5). Why the watch missed the swap
  is not this branch's question
- `tests/EqlPathfinder.Engine.Tests/LoadoutSwapRelevelTests.cs`; read: `LoginSwapTests`, `CurrentLoadoutTests`

## Decisions
The architect, 11-30, before code. The fix is in the engine alone and holds without knowing why the watch missed the
swap. D12 lists the tests that aren't written yet. One choice is the user's to overrule (D7).

1. **A jump doubts the slot's memory; it no longer wipes it.** In `OnLevel`'s jump branch, for a slot that is "known",
   the slot's memory (`Classes`, `Race`, `Level`, `Known`, `ClassesChanged`, `WhoAt`) is copied aside, with the ding's
   time, before the live fields are cleared. Everything else in the branch stays as it is: the slot reads "new",
   `ForgetLoadout`, the open visit loses its slot trio and restarts at `l.Level - 1` (or is frozen). So play after the
   jump is "?" with no race, as today, and every reader of `State.Loadout` sees what it sees today (rule 12). The
   reason: a level can't tell a swap the files missed from a memory gone stale (classes set again inside the slot,
   unseen; a reincarnation can't cause a jump below 50, as it needs the whole loadout at 50), so the engine keeps both readings until something decides between them.
2. **Stored: three fields on `SlotMemory`,** the copy, when it was set aside, and D4's flag (say `Aside`, `AsideAt`,
   `Unproven`). They live in the checkpoint through `EngineState.Slots`: no column, no table, nothing on `Visit`, and
   never a field of `Tracker` (a stop mid-doubt resumes). While the slot is doubted, dings and reincarnation lines go
   to its live fields as today (`SyncSlotLevel`, `OnReincarnated`), never to the copy.
3. **A swap row brings it back.** `ApplySwap` to a slot with a copy aside, by a row timed after `AsideAt`, puts the copy
   back into the live fields, dropping what the slot took while doubted (the away loadout's levels and race). It then
   goes down the path every swap takes: the open visit is cleared or frozen, `State.Classes`, `Race` and `Level` are
   the memory's, the slot is "known", a stint is added. This holds when the engine has that slot on (the early return
   `State.Loadout?.Slot == sw.Slot` stays for every other case) and when it comes from another slot (3 doubted → 6 →
   3). When the slot left is the slot swapped to, the `WhoAt >= sw.Time` undo is skipped. A row timed at or before
   `AsideAt` (read late) says what was already known and brings nothing back. The `late` naming (a /who or burst read
   before its swap) wins over the copy and drops it.
4. **Brought back is unproven until a ding fits it.** The first ding after decides: `Level + 1` or `Level` clears
   `Unproven`. A jump while `Unproven` means the memory was stale: it is cleared as today and no copy is kept. So a
   stale memory can be credited to the crawls between one row and one ding, once, and never again at each swap (the
   user, 11-19: a wrong relevel credited is worse than one /who). The cost, accepted: a player who swaps back, plays
   with no ding, and swaps away unseen again loses the memory at the next ding, as on main today.
5. **A login's row never brings it back** (the user, 11-30: a login is never a swap). A row in the login window for the
   slot already on returns early as today, and a held row confirmed later is applied without D3: `OnSwap` and
   `ConfirmSwap` tell `ApplySwap` so with a parameter. Without this a slot that reincarnated silently would get its
   old trio back at every launch. The window, the hold and `LoadoutWatch` stay exactly as they are, so the edge case
   "A file format from one watch" asks for nothing here. Known gap: a real swap made in the first 30 s after a login
   reads as the login's, as today.
6. **A /who or a full burst that names the slot ends the doubt:** `NoteWho` and `NoteBurstClass` drop the copy and
   `Unproven`. It is stronger than a level, and it is what happens today. Not recovered: a /who or burst typed on the
   loadout swapped to unseen names the wrong slot, as today (docs/debt.md).
7. **Not by level alone: a row or a /who is still needed.** A ding that fits the copy (42 → 43 after the away levels)
   with no row back brings nothing back, as "Not doing" says: the player this is for levels two loadouts side by
   side, and two at the same level are then likely. If both of a player's swaps go unregistered, this branch doesn't
   help them. The user's to overrule.
8. **Re-read: `CurrentVersion` 23 → 24,** its comment naming #38-#40, `reread: true`, and `RereadGuardTests`' held
   version and hash in the same commit. 24 even though 23 (burst-names-loadout) hasn't shipped: main ships within the
   hour, and a player who gets both at once re-reads once either way.
9. **What the re-read re-derives.** The engine starts from an empty state and reads every log again, with the stored
   `loadout_events` rows replayed among the lines by their times (Reset leaves them). Nothing is migrated, and a
   checkpoint from 23 is never read by the new rule (`NeedsRebuild`). What changes is stored on visits entered after
   a swap back whose swap away had no row: `Trio`, `Race`, `TrioFrom` ("slot"), `LevelStart` and `LevelEnd`. The set
   of visits, their ids, starts and every `Seq` stay: nothing is split or closed early (visit-loadout-swap). Journeys,
   History's stretches and the relevel numbers are worked out from those when shown (rule 1), so nothing of them is
   stored or migrated. A history with no such jump reads exactly as before.
10. **Sent: no new field, no new meaning; `site/privacy.html` unchanged; `job: false`.** The slot, the copy and the
    doubt stay on the PC. Re-sent are the units whose content hash moves and no others: those crawls (trio, race,
    source, levels) and the relevels that now hold them, under the daily limit, which skips identical re-sends
    (rule 7). `SyncAsync` withdraws a relevel unit the app no longer builds. Older apps and the community job read
    these units as they read any; a crawl that was sent with no trio now carries the one the log gives.
11. **Server, infrastructure, updater: untouched.** A copy mid-update or versions behind does one re-read to 24.
    **Taking it back:** a later version that drops the rule raises `CurrentVersion` again; those crawls go back to "?"
    and their units re-send. It costs players one more re-read and loses nothing.
12. **Tests the engineer adds, each through the tracker's own lines** (`Run`, `s.Closed`), never hand-made visits:
    - *Under the relevel in History.* In `ASwapTheFilesMissedStillLetsTheSwapBackNameTheRelevel`, add a second crawl
      after the swap back (`Crawl("15", 44)`), then `Journeys.Build(s.Closed, e.State, new TrackerOptions())`: exactly
      one journey has `TrioKey` CLR/MNK/ROG and race Erudite, its `Reincarnated` is 11:05:00, its `CrawlIds` hold the
      crawl before the swap and both crawls after it, and the away crawl's id is in no journey's `CrawlIds`. `CrawlIds`
      is what History files a row by (`Stretches.Locator`), so this is "under relevel 5, not Leveling outside a
      relevel"; one journey holding both sides of the swap is the proof, and it must fail on main. Add the same
      assertion to the both-rows test. `ACrawlAfterAFullBurstCountsInTheNewTriosRelevel` builds a journey from lines
      of this shape: if `Build` gives none here, find out why before changing the lines, since the reason may be part
      of the bug.
    - D3: the row back after a seen swap to another slot (3 doubted → 6 → 3) names the relevel; a row timed before the
      jump, applied after it, brings nothing back.
    - D4: a ding that doesn't fit after the row back leaves the slot "new" and the crawl "?", and a second row back
      brings nothing.
    - D5: a jump, then a login line and its row for the same slot: the crawl after is "?" (`TrioFrom` "unmet"), never
      the old trio.
    - D6: a /who while doubted names the slot, and a later row back keeps the /who's trio.
13. **Pages kept true in this branch:** docs/log-formats.md has "A login is never a swap" (added with these decisions);
    the engineer adds there what a jump does now (D1, D3 to D5), where "A swap seen at login is a guess" describes the
    hold. The release note is `reread: true`, `job: false`, no `bump`.

## Reviews
- architect: first review, one must fix: two of D12's guards end on a ding that fits nothing (`ARowTimedBeforeTheJumpBringsNothingBack`, the second row in `ABroughtBackMemoryADingDoesNotFitIsStaleAndNotBroughtBackAgain`), so they pass with D3's timing check or D4's "never again" removed; end each on a ding that fits the memory (43). Should fix: the same for `ALoginsRowNeverBringsAMemoryBack`; docs/log-formats.md says "Below 50" where the code doubts a jump at any level. D1-D13, D9's stored fields, D10's re-sends and D5's login path read sound.
- lead: fixed all three: each guard now ends on a ding that fits the memory (Crawl("14"/"15", 43)), 8/8 pass; docs/log-formats.md says a jump is doubted at any level (at 50 also a missed reincarnation). The user approved D1-D13, D7 "no" and D4's two costs (11-30), and gave the five swap rules now in docs/log-formats.md.
