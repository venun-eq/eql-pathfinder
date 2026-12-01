# The app tells from the log whether a character has Kunark

**Built** (11-30). Standard. Fourth of [kunark-owned](kunark-owned.md).

**Why:** Asking isn't enough: a player who never answers, or answers wrong, should still get the right cap. The log
shows it (the user, 11-29): a ding to 51 or a Kunark zone proves Kunark; a non-buyer's kills at 50 print no XP lines
once the bar is full. What else the log shows (a login message, a refused zone) is unknown until 12-08, so the
reader is a list of signals, one more entry each.

**Players:** none see this branch's words; every character at 50 from 12-08 gets the right cap without being asked.

## What was built
- `Tracking/OwnershipEvidence.cs`: `OwnershipFacts.From(kills, dings)` makes per-day facts (top level, zones, kills in order
  as level + "had an XP line"; no clock time); `OwnershipEvidence.Of(facts, expansion, fromCap)` gives proof, a hint or null.
- Proof: a level past the old cap; a zone in `Expansion.Zones` (null for Kunark until known); an XP line at the old cap again after
  a silent run (that day). Hint: a run of 10 kills at the old cap with no XP line, on or after the expansion's day, on a
  character whose XP lines were seen at some level (not owned from the expansion's day). A kill with no XP line is
  `Percent == 0 && !XpUnknown`; party kills with no XP aren't stored as kills, so they never count.
- `PathfinderStore.KillEvidence(shipped)` reads each character's kills at the old cap (and in the expansion's zones) and
  gives every character's evidence; `Ownership.ListNow` takes it as an optional last argument; `App.xaml.cs` passes it.

## Done when
- [x] A level 51 line on 12-09 proves Kunark from that day - `KunarkEvidenceTests`
- [x] Twelve kills at 50 on 12-10 with no XP line say not owned from 12-08; XP lines at 50 on 12-20 say owned from 12-20 - `KunarkEvidenceTests`
- [x] Three no-XP kills at 50 among XP kills say nothing - `KunarkEvidenceTests`
- [x] Kills at 50 with no XP line before 12-08 say nothing (a full bar before Kunark is everyone's) - `KunarkEvidenceTests`

## Edge cases
- A log that starts after the player bought it: the first level past 50 is the proof; before it, "assumed".
- XP lines turned off in the game: no kill has an XP line below 50 either; the hint needs XP lines seen at some
  level on that character, or it says nothing.
- A party kill that gave the player no XP (`NeedsParty`): not counted toward the run.
- Proof alone (no choice) is owned from the launch day, as `Ownership.Of` already reads it: a buyer's play keeps its reading.
- Proof after a silent run (on that character, or a hint on any other) is owned from the proof's own day, 12-20 in the test (the user, 11-30):
  the play before it was a full bar at 50. `OwnershipEvidence.AfterSilence` carries it - `KunarkEvidenceTests`.

## Not doing
- The login line and the refused zone: unknown until 12-08, added then.

## Decisions
Written by the architect after the build, with the code in front of it (the user, 11-30).
- **What's stored:** nothing new. `KillEvidence` reads the kills' existing columns; no re-read (`reread: false`): a changed list re-reads
  through `Ownership.Key` and `NeedsRebuild` as the choice does.
- **What's sent:** nothing. `OwnershipEvidence.Of` is pure and per day: no name, no clock time, kills in order only. kunark-owned-community
  can call it on a sharer's rows by building `OwnershipDay`s, kills kept in time order.
- **Who else reads it:** every `Ownership.ListNow` caller passes the kill evidence (`App.ReapplyOwnership`, the one call at start, after a
  read and after a choice; `DevSnapshots`). Leaving one out drops the kill answer after a read and re-reads every start.
  `Expansion.Zones` is a last optional field, outside `Key`.
- **Limits:** `SilentRun` = 10 kills in a row, its reason beside it. A false hint corrects itself: the next XP line at 50 is proof.
- **Taking it back:** the answer is worked out from stored facts at each start; removing the reader brings the old answer back after one re-read.

## Reviews
- Tests were written with the code, in one commit (f733f2af), with no failing-first commit: the user's choice (11-30).
- architect: wrote the Decisions after the build (a new read-only store query, no schema change, nothing new sent). One must fix, done in 511f2ee2: main's Kunark choice takes the answer again after every read and choice (`App.ReapplyOwnership`, `DevSnapshots`) without the kills, which would have dropped a silent run after the first read and re-read every start; every call now passes `KillEvidence`. The user's rule (a proof after a silent run is owned from its day) is in `Ownership.Of` with a test that fails without it. Two should fixes left: bound `KillEvidence`'s query to the expansion's day, and confirm on 12-08 that ten grey kills at 50 can't read as a full bar.
- lead: bounded `KillEvidence` to `time >= expansion.From` (the 82 Kunark tests pass); the grey-kills check goes to the user for 12-08.
