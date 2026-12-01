# A non-buyer stays a non-buyer after a relevel, and the answer reads safely

**Why:** From 12-08 a player who hasn't bought Kunark and has farmed at 50 with a full bar reads as "not owned", rightly.
Today their next relevel back to 50 (or a swap to another loadout at 50 whose bar isn't full) earns XP lines at 50
again, the app reads that as proof they bought Kunark, and every log is read again at cap 55: Home shows leveling
toward 51 that never comes. An owner at 50 on launch morning, before the servers switch, can read as a non-buyer.
And answering "Do you own Kunark?" while the logs are being read can fail silently: the answer is saved but not used,
"Reading your logs again" stays, and Home stays faded. Fixed before 12-08, no player's answer has gone wrong yet.

**Players:** everyone at 50 from 12-08 who hasn't bought Kunark; worst for the regular who relevels (many runs a week).
The choice during a re-read: anyone who answers in Settings or on Home's question while history fills in.

## Done when
- [x] A non-buyer's relevel back to 50 after a silent run at 50 is still "not owned"; a ding to 51 later is proof from its day - `ARelevelBackTo50AfterASilentRunIsStillNotOwned`
- [x] The same from a real log (silent run, reincarnation lines, dings to 50, XP lines at 50) - `ANonBuyersRelevelBackTo50ReadsAsNotOwnedFromTheirLog`
- [x] A /who swap to another loadout at 50 whose bar isn't full is still "not owned" - `ANonBuyersSwapToAnotherLoadoutAt50ReadsAsNotOwnedFromTheirLog`
- [x] Kills at 50 with no XP line on 12-08 say nothing; from 12-09 they're a hint as before - `SilentKillsAt50OnLaunchDaySayNothing`
- [x] The answer read while a re-read commits never throws, and gives the store's answer once it ends - `TheAnswerReadDuringAReReadWaitsForTheTrackersWrites`
- [x] One helper, `TrackerService.OwnershipNow`, gives the answer for the window, the tracker and renders, with and without a service - `TheOwnershipHelperGivesTheSameAnswerWithAndWithoutAService`, `TheWindowTakesTheAnswerThroughTheTracker`; the App's call and its catch that clears AnswerReading are checked by review, not by a test

## Edge cases
- **Starting and stopping:** at start no service exists yet: the answer reads the store directly, as today (nothing else
  writes then). During a re-read (`ImportHistoryAsync` commits every 20,000 rows) and after it (the loop's commits), the
  read waits for the tracker's write. Closing during a re-read: the answer is worked out again at the next start.
- **A state the app never builds:** the relevel is tested as the log gives it: reincarnation lines through the
  tracker, the store, then `KillEvidence` (which reads no level rows today).
- **The rules change:** 12-08 is a day, and `OwnershipDay` keeps no clock time (rule 8), so the switch hour can't be
  read: launch day is skipped whole. A later expansion's day works the same.
- **A death at 50** with a full bar, if the game takes XP for it: the next XP lines refill the bar. Same as a relevel.
- **Same name, different thing:** two characters on the PC: each one's run is its own; a relevel on one never clears
  another's hint. A real buyer after any of these still shows it: a ding to 51 or a Kunark zone.
- **Re-sends:** a corrected answer changes `Ownership.Key`, so it re-reads once (as a choice does). Nothing is sent.
- **Old versions in the field:** nothing new is stored unless the architect picks a per-kill loadout (question 1).

## Open for the architect (## Decisions)
1. **What an XP line at 50 after a silent run means.** qa recommends (A): it is no proof. Proof is a level past 50 or
   a Kunark zone; a silent run is only a hint. Today's log already shows XP lines at 50 coming back with no ding,
   death or /who between (docs/log-formats.md, "XP lines around a kill"), so (B), resetting the run at each ding to
   50, reincarnation, death and loadout swap, misses cases and needs the loadout per kill (open-world kills have no
   visit, so no trio): a stored column and a re-read. A buyer's banked bar dings 51 soon after (cap-bar-kept). With
   (A), `TwelveSilentKillsAt50SayNotOwned...` and `XpLinesAgainAfterASilentRun...` in `KunarkEvidenceTests` assert the
   old rule and are corrected in a commit of their own (quality.md rule 5); with (B) they stay. The tests above pass under either.
2. **When silent runs start counting:** qa recommends the day after the expansion's day (12-09), since the facts have
   no clock time. The hint still says "not owned from 12-08".
3. **The read during a re-read:** `lock (_storeLock)` in `TrackerService.OwnershipNowAsync` (blocks the window for at
   most one commit), or the tracker's `Query` (waits for the whole read, which `RemakeForAnswerAsync` does anyway).
   Either way `ReapplyOwnership` uses it whenever `_service` is set, and the store directly only before one exists.
   The welcome window's service (setup) counts too.
4. **Start-up's two full scans** of `kills` (`SELECT DISTINCT character ... WHERE xp_unknown = 1 OR pct > 0`, and the
   `time >=` query; no index on `time`), on the window thread before any window: an index on `kills (time)` is a schema
   change. qa recommends measuring on a copy of a large database first, and moving it to docs/debt.md if under 100 ms.

## Not doing
- Ten grey kills at 50 reading as a full bar: the user checks it on 12-08 (kunark-owned-detect's review).
- The login line and the refused zone as evidence: unknown until 12-08.
- Start-up's scans unless the architect takes question 4. No test: a timing on a real database, not a unit test.

## Where
- `src/EqlPathfinder.Engine/Tracking/OwnershipEvidence.cs`: `OwnershipEvidence.Of` (:47-67: the `silent` proof at :62, the day at :58)
- `src/EqlPathfinder.Engine/Storage/PathfinderStore.cs`: `KillEvidence` (passes no level rows to `OwnershipFacts.From`)
- `src/EqlPathfinder.Engine/Live/TrackerService.Kunark.cs`: `OwnershipNowAsync` (a stub today: no lock)
- `src/EqlPathfinder.App/App.Kunark.cs`: `ReapplyOwnership`, `RemakeForAnswerAsync` (its catch leaves `AnswerReading` true), `AnswerAfterRead`
- `src/EqlPathfinder.App/web/js/notices.js`: `kunarkWaiting` clears from the page data's `rereading`, unchanged
- `tests/EqlPathfinder.Engine.Tests/KunarkEvidenceRelevelTests.cs`

## Decisions
The architect, 11-30, before code.
1. **An XP line at 50 is no proof (qa's A).** Proof is a level past 50 or a Kunark zone; a silent run stays a hint and
   `AfterSilence` stays for those proofs. In `OwnershipEvidence.Of` an XP line only resets `run`. B can't be made whole
   (log-formats.md: XP lines return at 50 with no ding, death or /who) and would store a loadout per kill and re-read.
   The order of kunark-owned-answer is unchanged (proof, choice, hint, assumed), so an owner between 12-08 and their
   first ding past 50 sees what they see today: assumed owned, or their answer, or, after a silent run from 12-09, "not
   owned" until the ding to 51, which a banked full bar gives at the first kill after the switch (cap-bar-kept), on the
   same day the XP line would have proved it. **Nothing shipped regresses:** silent runs count only from 12-08, so no
   copy today holds a hint or an XP-line proof; every answer now rests on a level, a zone, a choice or assumed, all
   unchanged, so `Ownership.Key` is the same and nothing re-reads (`reread: false`). A copy that read a non-buyer as
   owned after 12-08 gets a new key and reads once. `TwelveSilentKillsAt50SayNotOwned...` and `XpLinesAgainAfterASilentRun...`
   are corrected in a commit of their own, saying why (quality.md rule 5).
2. **Silent runs count from the day after the expansion's day,** `e.From.Date.AddDays(1)` (rule 13: no constant date):
   per-day facts keep no clock time. Proofs count from any day, 12-08 included, and the hint's day stays `e.From`.
3. **The read takes `lock (_storeLock)`** in `TrackerService.OwnershipNowAsync`, on the caller's thread, returning a
   completed task: the window waits at most one 20,000-row commit (with the index below, the read itself is ~20 ms),
   and choices apply in the order made. The tracker's `Query` would hold a choice for the whole read. Being right
   during a read comes from reading again at its end (`AnswerAfterRead`, `RemakeForAnswerAsync`), as today.
   `ReapplyOwnership` reads through `_service` whenever it's set, the store directly only before one exists (start-up,
   nothing else writes). The setup window's service: nothing reads the answer while it runs (start's read is before
   it, the main window isn't open); route every read through one helper so a later caller can't skip the lock.
   `RemakeForAnswerAsync`'s catch sets `AnswerReading = false` and refreshes, so the line goes; notices.js's
   `kunarkWaiting` clears from `rereading`, unchanged.
4. **Index `kills (time)`,** `CREATE INDEX IF NOT EXISTS kills_by_time`, and the XP-lines-seen query as a per-character
   `EXISTS`. On a copy of the real database (177,109 kills): today's two scans take ~150 ms each warm, ~470 ms cold,
   run at start on the window thread, after every read and choice, and now inside the lock. Indexed: 0.1 ms (since
   12-08), 17 ms (a month of kills at 50); `EXISTS` 21 ms; building the index once 154 ms.
- **What's stored:** one index, nothing else. Older builds ignore it; no re-read. **What's sent:** nothing.
- **Who else reads it:** kunark-owned-community will call `OwnershipEvidence.Of` on shared rows and gets this rule.
- **Taking it back:** the answer is worked out at each start from stored facts; the index is harmless left in place.

## Reviews
- architect: no must fix; the code matches decisions 1-4. Each engine Done-when test fails under the old rule (XP line as proof, silent runs from 12-08, the stub's unlocked read); the two corrected KunarkEvidenceTests keep their meaning (silent run = hint from 12-08; a later proof counts from its own day, AfterSilence) and add the XP-again-is-no-proof case. No deadlock: every `_storeLock` region is a store call alone, nothing under it waits on the window thread, and the window holds no lock when it calls. `kills_by_time` is `IF NOT EXISTS` in the schema run at every open; `Ownership.Key`, `ReadWith` and `CurrentVersion` are untouched, so `reread: false` holds. Should fix: (1) the release note has four bullets and "no longer"/"now": lead "If you haven't bought Kunark, a relevel back to 50 keeps Home at 50.", bullets: a level past 50 or a Kunark zone still shows you own it; on Kunark's first day, kills at 50 with no XP don't count against you; "Fixed: answering "Do you own Kunark?" while your logs were read again didn't take, and Home stayed faded." Drop the start-up bullet (about 0.3 s). (2) `TheWindowTakesTheAnswerThroughTheTracker` reads source text, and the catch clearing `AnswerReading` has no test; the formula is written three times (App.Kunark.cs:17, TrackerService.Kunark.cs:27, DevSnapshots.cs:229). Make one engine helper (`TrackerService.OwnershipNow(TrackerService?, PathfinderStore, saved)`) that the App and DevSnapshots call, test it with and without a service, and have the spec's box say the App's call and its catch are proven by review.
