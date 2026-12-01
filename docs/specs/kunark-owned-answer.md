# The player's cap: one answer, from whether they own Kunark

**Built** (11-29): qa's spec and failing tests, the architect's decisions, the engineer's build, from the kunark-owned-audit draft. Risky: what's stored. First of [kunark-owned](kunark-owned.md).

**Why:** From 12-08 a player who hasn't bought Kunark is still capped at 50, but the app reads 55 from the date, so
their farming at 50 reads as leveling with no levels. This branch gives the app one answer to "what's this player's
cap on this day", and stores what it's made from. Players see no change yet: until the choice (kunark-owned-choice)
or the log says otherwise, the answer is "assume Kunark" (the user, 11-29), and that is today's date-only cap.

**Players:** none see it yet. It's what every non-buyer's numbers stand on from 12-08 (kunark-owned-words onward).

## Proposal
- **One answer for the PC** (the user, 11-29: one account per installation). The choice is one, in settings.json; proof
  from any character's log counts for every character, and each character's evidence is kept for the PC beside the choice.
- **`Ownership.Of(shipped, evidence, choice)`**, a pure function, gives each expansion past the first `Owned` (from a
  day), `NotOwned` or `Assumed`, in this order of strength: proof in any log, the choice, a hint in any log, assumed.
- **`Ownership.ListFor`** makes the player's list: owned from a day after the launch, that day; not owned,
  `DateTime.MaxValue`; assumed, the launch. `TrackerOptions.Expansions` becomes it, the same for every character, set
  by the app as `Route` is and never saved. Every `CapOn` reader follows; `CapOn`'s level-past-the-cap rule stays.
- **`Ownership.EvidenceIn(state, shipped)`** reads a character's proof: a level past a cap, kept through reincarnations.
- **The token's places** (`ReincToken.ListOn`, `Of`, `RouteShape.PlayedBy`) read the options' list, not `Expansions.All`.
- **`CapFill.Owning`** says whether the next cap is owned; with `NotOwned` the expansion is still named, with no `Day`.
- **Re-read on a change:** the cap is baked into stored visits (`Tracker.EmitKill`, `FlushPending`, `ReachedCap`). The
  checkpoint keeps the list it was read with (`ReadWith`); `NeedsRebuild` is true when it differs from the answer now.
- **Left to the architect, before code (## Decisions):** where the choice, the PC's evidence and `ReadWith` are
  stored; the re-read; older apps. A new fact on `EngineState` moves `RereadGuardTests`' hash, which hashes the
  state's facts: keep `ReadWith` and the evidence off it (the `Checkpoint`, or out of the hash as `Version` is, with why).
- The type names (`Owning`, `ExpansionAnswer`, `OwnershipEvidence`) are stubs today: rename them with the tests if wanted.

## Done when
- [x] With no choice and no evidence, Kunark is assumed and the list is the shipped one: play at 50 on 12-10 is the same records as before - `WithNoChoiceAndNoEvidenceKunarkIsAssumedAndEveryCapReadIsTodays`, and `RereadGuardTests` unmoved
- [x] Proof beats the choice, the choice beats a hint, a hint beats assumed; proof alone is owned from the launch, proof against "not owned" from its day - `TheAnswerIsProofThenTheChoiceThenAHintThenAssumed`
- [x] Not owned: a visit at 50 on 12-10 is at the cap (its kills' XP in the bar), a relevel at 50 is done, Home reads farming and the cap now is 50 - `NotOwnedPlayAt50AfterTheLaunchIsFarmingAtTheCap`
- [x] Owned from 12-20: a visit at 50 on 12-15 is at the cap, one on 12-21 levels toward 51 - `OwnedFromTheTwentiethIsTheCapUntilThenAndLevelingAfter`
- [x] A level 51 line reads as cap 55 even when the answer says not owned - `ALevel51LineReadsAsCap55EvenWhenTheAnswerSaysNotOwned`
- [x] A changed answer makes `NeedsRebuild` true once, and false after the re-read - `AChangedAnswerReadsTheLogsAgainOnce`
- [x] A checkpoint written before this branch reads as assumed: no re-read unless the answer differs - `AnOlderCheckpointReadsAsAssumed`
- [x] Proof on one character (a ding to 51, then a reincarnation) makes Kunark owned for another that never passed 50, over a "not owned" choice - `ProofOnOneCharacterMakesKunarkOwnedForAnotherThatNeverPassed50`
- [x] Not owned, the next cap is still Kunark, with no day and `NotOwned`; assumed, it reads as today - `NotOwnedTheNextCapIsStillKunarkWithNoDay`
- [x] A non-buyer's token on 12-10 lists Classic's 8 places, and the route fits it to one - `RouteRunTests.ANonBuyersTokenOnTheTenthOfDecemberFitsToClassicsPlaces`

## Edge cases
- **Before 12-08:** the cap is 50 for everyone, whatever the answer; only `CapFill.Owning` differs.
- **Nothing yet** (first run, no history): the answer is assumed, and there is nothing to re-read.
- **Play the log never saw:** a buyer who never logged past 50 stays assumed (owned) until they choose; nothing guessed.
- **The proof's day:** with no choice, proof is owned from the launch, so a buyer's reads stay today's. Against a "not
  owned" choice it's owned from the day of the proof, so the play the choice described keeps its reading.
- **A choice the log contradicts:** proof wins for every character, and the choice stays saved (kunark-owned-choice shows
  it). A hint never beats the choice.
- **A reincarnation:** the level goes back to 1; the proof stays (the test reincarnates after the ding).
- **Starting and stopping:** a re-read is the same path as after an update (Home says history is filling in). `ReadWith`
  is written with the re-read's last commit, so an app closed during it reads again on the next start. An answer that
  changes during a read waits for its end, then re-reads once.
- **A second copy:** an isolated copy (`EQLPATHFINDER_DATA`) reads its own settings and evidence: the answer is per data folder.
- **The rules change:** a release that moves Kunark's shipped day raises the version as today; the moved day is in the
  key too, and it re-reads once, not twice.
- **Old versions in the field:** an older app ignores `ReadWith` and may drop it on save; a newer one then reads it as
  assumed and re-reads once if the answer isn't. Nothing in the community file changes in this branch.
- **Re-sends:** only play from 12-08 can read differently, so a re-read before then changes no shared unit; after it, a
  non-buyer's units at 50 change once. Share ids stay as `SharesOfPlayBeforeKunarkAreTheSameUnitsAfterIt` holds them.
- **Something leaving the PC:** nothing new is sent. The evidence is per character key and stays in the data folder.

## Not doing
- Any words, the Settings choice, Home's question (kunark-owned-words, kunark-owned-choice). Nothing sets "not owned"
  for a player yet, so the not-owned paths are reached by tests only until those ship.
- Hints from the log (a silent full bar at 50) and Kunark's zones (kunark-owned-detect): this branch reads proof by level.
- `CommunityBuilder.CapOn`, the sharer's cap (kunark-owned-community). Two accounts on one PC aren't told apart.

## Decisions
The architect, 11-29, before code, in the order of docs/engineering.md's table. The day proof counts from is the lead's
default (qa's recommendation), as the edge case above has it; the user can still overturn it.

- **Stored, the choice:** `AppSettings.OwnedExpansions`, one for the PC (not by character, as `Routes` is): expansion
  name → `{ Owned, From }`. `From` is a day and goes only with `Owned: true`; with none it is the launch. No entry is no
  choice. Words and a day, never the `Owning` number, and "assumed" is never written. An engine function turns it into
  the `choice` that `Ownership.Of` takes (rule 4).
- **Stored, the evidence: nothing new.** The proof is the ding rows the `levels` table already keeps for every character
  (`Tracker.OnLevel` writes one whatever the cap). One store query, dings past the first cap across characters, feeds
  `Ownership.EvidenceIn`, which takes level records and not the `EngineState`: the test's call changes and its meaning
  stays (`TrackerTests.Sink` gains `OnLevel`). A field on the state was the other way, and loses three times: an older
  app drops it on save, a ding to 51 made before the update is found only by a version raise, and it moves the hash or
  needs an exception in it. This way `RereadGuardTests` is untouched and proof from before the update counts.
  - Dings only (`kind = 'ding'`): a `death` row carries the state's level, not a line's. A /who at 51 with no ding in
    the log waits for the next ding (kunark-owned-detect may widen it).
  - One more test: two characters in one store, and the proof found for the one that never passed 50, through the call
    the App makes. Without it the done-when line is proven on the pure functions only.
- **Evidence never reads the list.** It comes from lines alone, so not from `Incarnation.SeenLevels`, which falls back
  to the cap of the day (assumed would prove itself). That is what ends a re-read: the same logs give the same evidence
  under any list.
- **`ReadWith`:** `Checkpoint.ReadWith`, a string beside `Offsets`. The checkpoint is outside the hash. It holds the
  list's key: each entry's day and cap in order (`0001-01-01=50,2026-12-08=55`; not owned reads `9999-12-31=55`), from
  one function (rule 8). Names and token places stay out: no stored record is made from them. Null is this build's
  shipped list.
- **The re-read:** `NeedsRebuild` is today's version test, or `ReadWith` differing from the key of the options' list.
  `ReadWith` is set only in `ImportCoreAsync` (the key taken as the read starts, saved with its last commit) and never
  by an ordinary save, which would hide a re-read that's owed. Any difference re-reads. It isn't narrowed to "play since
  the first day that differs": that saves one read for an answer given before any play past the launch, and needs a
  rule for a checkpoint with no `LastTime`.
- **No version raise:** assumed is today's list, so nothing read changes. The note says `reread: false`, `job: false`.
- **When the answer is taken:** once, by the App, after the store opens and before any `TrackerService` is made
  (`TryResume` and the tour share `_options`), through one engine call from the store and the choice to the list. Nothing
  swaps the list under a running service or a read. That is whole for this branch: with no choice, proof gives the
  shipped list, so the list can't differ yet.
- **Owed by kunark-owned-choice,** which first makes the list differ (carry these into its spec):
  - take the answer again when a choice is saved and when a read ends. A read closed part way leaves a character's ding
    rows half there, so the next start can miss its proof and must read once more after it;
  - remake the service as a character switch does, after any read in progress;
  - give `DevSnapshots.Run` the data folder's answer. It makes its own `new TrackerOptions()`, by default on the real
    database, and would re-read a "not owned" history as assumed.
- **Proof against an "owned from" choice:** owned from the earlier of the two days. A case for
  `TheAnswerIsProofThenTheChoiceThenAHintThenAssumed`.
- **Sent:** nothing new. The choice, the ding rows and `ReadWith` stay in the data folder; the share payload, the usage
  counts and `site/privacy.html` are as they were.
- **Older apps:** 0.10.50 and earlier ignore both and drop `OwnedExpansions` and `ReadWith` on save. After a downgrade
  and back there is no choice (assumed; kunark-owned-choice asks again) and no re-read, so play read as "not owned"
  keeps that reading until the player answers again or a version raise. Accepted: a downgrade is a reinstall by hand,
  and the reading left is the true one for that player. An older app still writes ding rows, so the proof survives it.
- **Limits and cost:** one re-read for each changed answer. A choice changes at the player's pace, and proof only ever
  appears. No shared unit changes in this branch, so nothing is re-sent.
- **Taking it back:** a settings key, a checkpoint field and a query, all additive. A revert leaves them unread and a
  re-read restores any reading, so nothing here is the user's to decide. The server and the updater are untouched.

## Where
- `src/EqlPathfinder.Engine/Tracking/Expansions.cs`: `Ownership`, `Owning`, `ExpansionAnswer`, `OwnershipEvidence` (stubs now)
- `Tracking/EngineState.cs`: `TrackerOptions.Expansions`; `Storage/PathfinderStore.cs`: `Checkpoint` (`ReadWith`, per the Decisions)
- `Live/TrackerService.cs`: `NeedsRebuild`; `Live/TrackerService.Route.cs:64` and `:91`: pass the options' list to the token
- `Analysis/RouteShape.cs`: `ReincToken.ListOn`, `ReincToken.Of` (stub parameter `expansions`), `PlayedBy`
- `Analysis/CapFill.cs`: `CapFill.Owning` (stub), `CapFills.NextCap` and `For` (`Day` null when not owned)
- `src/EqlPathfinder.App/AppSettings.cs` (the PC's choice), `App.xaml.cs` and `App.Settings.cs` (set the list as `Route` is)

## Reviews
- qa: spec and 10 failing tests. Asked on what day proof makes Kunark owned; the lead took qa's recommendation (no choice: from the launch; after "not yet": from the proof's day), for the user to overturn.
- architect (decide, Fable): the store (`AppSettings.OwnedExpansions`, proof from the `levels` table's dings, `Checkpoint.ReadWith`), no version raise; three notes carried to kunark-owned-choice.
- architect: one must fix, done by the lead: a chosen "owned from" day before the launch wasn't clamped (a 12-01 choice read 55 on 12-05); now `Of` and `ListFor` clamp it, with a case in `TheAnswerIsProofThenTheChoiceThenAHintThenAssumed`. Should fix, done: proof counts from its day (`.Date`), as `Key` writes it. Should fix, carried: `CapFill.Day` can be null, and core.js `capFillNames` and askroute.js:356 call `cf.day.slice` (in kunark-owned-words and kunark-owned-choice).
