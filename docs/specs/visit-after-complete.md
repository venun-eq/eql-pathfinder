# Play after a crawl completes counts

**Reproduction, 11-30 (qa).** Three causes found on the real log (visits v-20261129204336 and v-20261122185259), each
reproduced on main with a full re-read of a copy of the database. Failing tests are in; the fix is sized after this step.

**Scope (the user, 11-30): this branch fixes causes 2 and 3.** Cause 1, play after the game removes you from a
completed crawl, is the row open-world-after-crawl (option 2, a row of its own), after visit-kinds says what an
open-world row is. Its Done-when box, the fourth box's v-20261129204336 half and its test
(`PlayInTheSameZoneRightAfterTheGameRemovesYouFromACompletedCrawlStaysOnItsVisit`) go with it. This branch ships
before 1.0.

**Why:** on 11-29 a player finished a Plane of Hate crawl at 49, was sent out to the open Plane of Hate, and kept killing
there to the ding to 50. History shows the crawl ending at 49, the 26 kills after it and the ding on no row, and the
relevel ending at 49. On 11-22 the same crawl, with the ding to 50 inside it, also ends at 49. One kill by a charmed
pet is missing from both its kills and its XP.
**Players:** levelers, worst at the last level of a relevel (the ding to 50 is the one that ends it). Charmers (ENC, NEC,
DRU, BRD, SHM in a trio) for the third case.

## Done when
- [x] A /who inside a crawl that confirms the slot swap the game showed at login, with the crawl's own trio, keeps the
  crawl's later dings - `AWhoThatConfirmsTheLoginSwapInsideACrawlKeepsItsLaterDing` (fails today: ends at 47, not 50)
- [x] A charmed pet's kill of a mob with its own name is your kill, in the open world too -
  `ACharmedPetsKillOfAMobWithItsOwnNameIsYourKill` (fails today: no kill)
- [x] After the re-read, v-20261122185259 ends at 50 - the numbers-check skill on a copy of the database (engineer, 11-30: 47→50, 184 kills)

## The causes
1. **Removed to the open world.** The game writes "<name> has been removed from The Plane of Hate." 7 seconds after the
   completion and the player lands in the open world of that name. `Tracker.OnZone` closes a completed visit on any zone
   line (Tracker.cs:143), so the 25 kills after it are open-world kills (visit_id null) and the ding to 50 belongs to
   no visit. On 11-22 the game did not remove the player, who stayed inside 7 minutes: those kills count (Tracker.cs:691).
2. **Not the completion: a held login swap.** The 11-22 window read alone gives 47-50, as it should. With the full
   history the crawl's slot is a held login swap (login-swap): its stored visit has `TrioFrom: "slot"`, never confirmed.
   The /who at 19:50:42 confirms the held swap (`OnWho`, Tracker.cs:445-448 → `ConfirmSwap` :587 → `ApplySwap`
   :611-613), and `FreezeLevels` (:436) fixes LevelEnd at the level then, 49, as if the loadout had changed mid-crawl.
   The test, built the same way, freezes even earlier (at 47); which call freezes it there is the engineer's to find
   first: the freeze through the held swap is the common cause.
3. **Charm read as broken.** The charmed "Innoruuk`s Chosen" fights another "Innoruuk`s Chosen", which hits you. A
   pet never hits its master, so the parser takes those hits as the charm broken (LineParser.cs:185-188, :429-431); the
   kill line then isn't yours (`ParseSlainBy`, :399). Inside an instance such a kill still counts (a pet-shaped killer
   passes Tracker.cs:687); in the open world it needs party XP (:707, :713), so kill and XP are dropped.

## For the user
Is the open world you're removed into after a completed crawl part of that crawl's visit? Today it isn't.
1. **Part of the visit (recommended).** It's the same play as 11-22, where the game left the player inside: the row gets
   the kills, the ding and 50, and the time after completion, as stragglers inside do today. The crawl's Lv/h and
   T5/h then include that play, and so would a D1+ crawl's shared numbers.
2. **A row of its own.** The open-world stretch after a crawl is its own History row; the crawl's numbers stay
   crawl-only; the relevel takes its end level from that row. More to build: Visits has no open-world rows today.
3. **No row; the relevel reads the ding.** The kills stay open-world hunting (already counted in a relevel's hours), and
   the relevel ends at the ding wherever it happens. The crawl's row still ends at 49.
The spec and the first test are written for option 1, scoped to the same zone name entered right after completion
(the removal line, or within a minute), until the next zone line.

**The user, 11-30 (the overnight report): option 2, a row of its own, and the fix follows 1.0.** "Are we being too
'hand-wavy' with the definition of a visit? What is a visit? How should we break up a users gaming session? How do we
define and break-up a relevel? We need to capture open world xp, dungeon crawl xp and 'normal instance' xp with equal
importance." On main: docs/design.md 31 (a zone is played three ways, and each counts the same) and the queue's Inbox
row visit-kinds, which says what an open-world row is before this fix is built. **Still written for option 1:** the
Done-when boxes above and the first test. Whoever builds the fix turns them round for a row of its own first.

## Edge cases
- **Same name, different thing:** D0 enters under the open world's name, so after removal the names match; a D1+ crawl's
  open world has another name (`The Plane of Fear 1 (Awakened)` → `The Plane of Fear`): option 1 takes the base zone.
- Leaving the crawl by your own zone line, a gate or a death: not a removal, the visit closes as today.
- A new instance made in the open world before going back in: a new visit, as today.
- **Starting and stopping:** a restart between removal and the next zone line resumes from the saved state.
- **Re-sends and limits:** all three change stored visits and kills: a `CurrentVersion` raise and `reread: true`.
  Changed D1+ visits may be shared again (the architect's call, as in visit-boundaries).
- **Old versions in the field:** nothing sent changes shape.

## Not doing
- Cause 1, play in the open world after the game removes you from a completed crawl, is the row open-world-after-crawl; its test is skipped here.
- The numbers-check scripts' charm gaps (docs/debt.md, numbers-check-tools).

## Where
- `src/EqlPathfinder.Engine/Tracking/Tracker.cs`: `OnZone` (:112-147), `OnWho`/`ConfirmSwap`/`ApplySwap`/`FreezeLevels`,
  `OnSlain`; `EngineState.CurrentVersion`
- `src/EqlPathfinder.Engine/Parsing/LineParser.cs`: the charm's end on a hit on you, `ParseSlainBy`; perhaps the
  "has been removed from" line (docs/log-formats.md gets it)
- Tests: `VisitAfterCompleteTests`, `RereadGuardTests`

## Decisions
The architect, 11-30, before code, for causes 2 and 3 (the Scope paragraph). Both fixes are in the engine, add no stored
field and send nothing new. Nothing here is the user's to decide: every choice is undone by a later version raise.

1. **Cause 1's test stays in the file, skipped.** `PlayInTheSameZoneRightAfterTheGameRemovesYouFromACompletedCrawlStaysOnItsVisit`
   gets `[Fact(Skip = "open-world-after-crawl: the lines are the real 11-29 log; the asserts are option 1's and are turned round for a row of its own there")]`,
   as `RoutesAuditTests` :591 does for a draft. It keeps compiling, so the real lines (the removal line, the loading
   line, the second zone line) reach that row intact, and the queue row already names this spec's first test. Its
   Done-when box moves out of the list (to "Not doing", as a sentence naming the row, with no checkbox: `finish`
   refuses an unticked box) and the fourth box keeps only "v-20261122185259 ends at 50". Those two edits are the lead's
   or the engineer's.
2. **The second test's 47 is the fixture's, and it's fixed first.** Its lines jump from 12:09:55 to 12:41:01, 31 minutes
   with no line: `Tracker.OnLine` (:45) calls `EndForSilence` past `SilentLogMinutes` (30) and closes the visit at 47,
   with or without a held swap. As written it stays red after the fix. Add one kill (its XP line and its slain line) at
   12:25:00 and run it before touching the code: it must then fail at 49, at the /who (`OnWho` → `ConfirmSwap` →
   `ApplySwap` :648-650 → `FreezeLevels`). Any other level, or green: stop and say so. The test keeps its name, its
   lines and its assert, so the change after qa's commit keeps its meaning; the commit message says why.
3. **Cause 2 is fixed in `Tracker.OnWho`, and a confirmed swap still freezes.** With a swap held, a /who that names the
   trio of the slot on (`State.Classes`) drops the hold when the held slot has no memory, as it already does when the
   held slot's memory names another trio (login-swap's sixth box, `AWhoOfTheSlotOnDoesNotConfirmTheHeldSwap`). A held
   slot with no memory is confirmed by a /who of any other trio, as today; a held slot whose memory names the /who's
   trio is confirmed, as today. Why here and not in `ApplySwap` or `FreezeLevels`: on 11-22 three dings fitted the slot
   on and the /who named its trio, so the play was the slot on's and no swap happened. Dropping the hold leaves the
   level, the place in the level (the crawl's chest is still sizing at that /who) and the slot's memory as they are,
   and `ApplyWho`'s own rule (:462-464) then freezes only for another level or trio. A swap that is really confirmed
   in the middle of a crawl still freezes it: that rule is right and stays.
4. **Two guards beside it.** If no test holds them yet, add: a held slot never met is still confirmed by a /who of a trio
   the slot on doesn't have; and login-swap's page (docs, wherever "or that slot has none" is said) gets the new clause.
   A LoginSwap test that turns red under decision 3 is a question for the lead, not a test to edit.
5. **Cause 3 is fixed in `LineParser`, where the charm's state is, not in `Tracker.OnSlain`'s party rule.** A hit on
   YOU by the pet's name ends the charm at two places (:187, and :424 in `ParseHitsYou`): both ask one helper. The
   charm stays when the pet is on a target of its own name (`IsPetTarget(_c.Pet, t)` asked before `Parse` notes the
   hit, which is how the code runs today: `ParseLine` first, `Engaged` after): the hit can't say which of the two
   swung. Every other end stays: the spell wearing off of it (:173-176, the line the game writes on a real break),
   120 quiet seconds, one of its name dying, your death, a new session. With no same-named target announced or fought,
   a hit on YOU ends the charm as today, and a test holds that if none does. The slain line is then yours by the rule
   that's there (`ParseSlainBy` :399). `CharmState` gains no field, so a saved checkpoint reads as before.
6. **Both versions rise, one re-read.** `EngineState.CurrentVersion` 24 → 25 (the next free number if main has moved:
   visit-kinds and overlay-crawl-card are at 24 today) with its comment, and `FightMeterService.CurrentVersion` 8 → 9:
   the meter reads through the same `LineParser` (FightMeterService.cs:81), and a charm that outlives those hits keeps
   pet damage the meter dropped. `RereadGuardTests`' held versions and hashes move in the same commit. The release
   note says `reread: true`, `job: false`, `bump: patch`.
7. **What's stored and sent.** No column, no table, no checkpoint field. Stored visits change on the re-read: the end
   level of a crawl a /who froze, perhaps the slot and trio of visits after such a /who, and kills and their XP where
   a charmed pet fought its own name. Nothing new leaves the PC and no field changes meaning, so `site/privacy.html`
   stays as it is.
8. **Changed D1+ visits are shared again, by what's there.** A unit is its facts (rule 1): a changed end level or kill
   list changes its hash and it goes out once; an unchanged unit costs nothing against the daily limit (rule 7). No
   schema raise (that would re-send every history) and no new code. The community job reads the corrected rows with
   the build it has; older apps see no change in shape.
9. **Taking it back.** A later version raise reads the logs again and re-sends the facts it changes. No server, no
   migration, nothing in how updates arrive.
10. **The engineer: one pass, 220k.** Order: decision 2 (the fixture, and see 49), decision 1 (the skip), then the two
    fixes, the versions and the note. Done-when's last box is the numbers-check skill on a copy of the database
    (rule 5): v-20261122185259 ends at 50, and the charmed pet's kill of 11-29 (after 21:25, in the open world, so on
    no visit until open-world-after-crawl) is a kill with its XP. The architect's review is about 90k, so the branch stays near the 400k set for it.

## Reviews
- architect: 11-30, no must fix. Both Done-when tests fail on main for the right reason (the /who's `ConfirmSwap` of a slot with no memory; the first hit on YOU ending the charm) and pass by the fix; the fixture change after qa's commit kept its name and assert, as decision 2 said; `OnWho` keeps every other branch of login-swap (a held slot's matching trio confirms, a third trio does nothing, no slot on confirms), and the new LoginSwap test and `CharmTests`' hit-on-YOU rows hold the guards; both versions rise with `RereadGuardTests`, note `reread: true`, nothing new stored or sent. Should fix: `LineParser.EndCharmOnHitOnYou` also holds when the pet's name is a target only because that mob hit you or you hit it before the charm (`Parse` → `Engaged` on `DamageTaken`), so a re-charmed mob's real break (a bard song, no wear-off line) is no longer ended by its hits, and each hit refreshes the target; count only a target noted since the charm began.
  Its should fix is fixed (fresh engineer, read by the lead): `CharmState.Began` records when a charm starts; `EndCharmOnHitOnYou` keeps the charm only for a target noted since then. Test: `CharmTests.AMobOfItsNameThatHitYouBeforeTheCharmStillEndsItWhenItHitsYouAgain`.
