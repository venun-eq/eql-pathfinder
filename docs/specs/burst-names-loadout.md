# A burst of reincarnations names the loadout

**Why:** After a reincarnation, a player who doesn't type /who sees their climb as "? Half Dark Elf … outside a
relevel" on Visits, and Relevels doesn't have it at all (feedback #36, 0.10.48: a PAL/BRD climb). The game makes you
reincarnate inside the loadout (current-loadout.md, "A reincarnation keeps the slot"), so when the log shows three
classes reincarnated together, the loadout you're in is exactly those three. After this, those crawls count under the
new trio from the first one, with no /who. One or two class lines still ask for a /who, as today.
**Players:** the regular who reincarnates and goes straight to leveling; worst for one who never types /who, whose
whole relevel is missing. Players with no loadout files read (the game folder not found) see no change.

```text
Visits, today                                    after
? Half Dark Elf  Kedge Keep 4  outside a relevel PAL/BRD/ENC Half Dark Elf  Kedge Keep 4  relevel 7
Relevels: (no row for the climb)                 PAL/BRD/ENC Half Dark Elf  1 → 2   (trio and numbers made up)
```

## Done when
Engine tests in `CurrentLoadoutTests`, the "a burst names the slot" section; the swaps go in as events between lines.
- [x] A race and three classes in one burst on a slot name its trio, race and level 1, with the slot known; the race line anywhere in the burst, and one of the three may be a class the slot had - `AFullBurstOfFourOnASlotNamesItsTrioWithoutAWho` (today: trio null, slot "classes")
- [x] A class change seen in dbg.txt before the burst doesn't stop it - `AFullBurstNamesTheSlotAfterAClassChangeWasSeen` (today: trio null)
- [x] Three class lines with no race line name it too, the race staying the slot's - `ThreeClassLinesWithoutARaceLineNameTheSlotToo` (today: trio null; see "For the user")
- [x] One or two class lines still ask for a /who - `FewerThanThreeClassLinesInABurstStillAskForAWho`, `AClassChangeBeforeAReincarnationStillAsksForAWho` (pass today; seen failing with the class-change line removed by hand)
- [x] Class lines minutes apart are not one burst - `ClassLinesMinutesApartAreNotOneBurst` (passes today; seen failing as above)
- [x] Without slot files a reincarnation forgets the trio, as today - `ABurstWithNoSlotFilesForgetsTheTrioAsBefore` (passes today; seen failing with `ForgetLoadout` removed by hand)
- [x] The slot keeps the burst's trio through a swap away and back - `ASlotNamedByABurstIsRememberedAfterSwappingAway` (today: trio null)
- [x] A crawl after the burst is stored with the trio (`TrioFrom` "slot") and is the new trio's relevel, from level 1 - `ACrawlAfterAFullBurstCountsInTheNewTriosRelevel` (today: trio null, "unmet", no journey)
- [x] Crawls before and after the next /who are one relevel, whatever order the /who lists the classes in - `CrawlsBeforeAndAfterTheNextWhoAreOneRelevel` (today: 1 crawl, from level 2)
- [x] The crawl is shared with its trio (source "carried", as a slot's is) and its relevel is shared - `AFullBurstsCrawlIsSharedWithItsTrioAndItsRelevel` (today: trio null, "none")
- [x] The version is raised for the re-read - `RereadGuardTests.WhatTheTrackerReadsChangesOnlyWithItsVersion`, which now hashes a burst on a slot (`BurstOnASlot`) and asks for 23 once the burst names the slot (seen failing with the class-change line removed by hand); the note says `reread: true`

## Edge cases
- **Play the log never saw:** a class past rank 3 logs no line, so a burst can show two classes or none: no trio, a /who
  as today. A burst repeating the slot's own three classes keeps them, as today.
- **Same name, different thing:** the same class twice in a burst is one class. The burst is the window `Journeys`
  uses (5 s), so the tracker and Relevels agree on what one reincarnation is.
- **A second copy / starting and stopping:** a re-read replays the stored swaps between the log's lines, so it gives
  the same trio as the live read. Nothing new is stored in `loadout_events`.
- **A crawl open at the burst** (AAs can be bought anywhere): it keeps what it opened with and its levels freeze, as
  today; the next zone-in opens with the new trio.
- **A /who after the burst naming other classes:** the /who wins, as for any slot.
- **The game isn't in the world yet:** a burst while a login swap is held (`PendingSwap`) is the architect's to settle:
  confirm the held swap first, since you reincarnate inside the slot on, or name the slot the engine is on. Untested.
- **Re-sends and limits / old versions:** see "What's stored and sent". No field is added or given a new meaning.
- **Something leaving the PC:** nothing new: the slot number, file names and times stay here.

## What's stored and sent, before and after
- **Stored:** a crawl after a burst on a slot, until the next /who or swap: today `Trio` null and `TrioFrom` "unmet";
  after, the three classes in the log's order and "slot". The slot's memory and its stint carry the trio. Swaps,
  class changes and level rows are unchanged. `CurrentVersion` 22 to 23, so every log is read again.
- **Sent:** those crawls today go with trio null, source "none", no relevel; after, with the trio, source "carried",
  its rank, and a relevel unit for the climb. A unit is re-sent only when its content changed, so the re-send is those
  crawls and relevels: players with slot files (since current-loadout, 11-19) who reincarnated and crawled before a /who.
- **Shared with visit-after-complete:** both raise `CurrentVersion` and `TrackerHash` (a conflict on those lines: the
  second to finish takes the next number and the hash the test prints). Shipped in one release, players re-read and
  re-send once.

## Not doing
- Naming the trio from a burst without slot files. It would rewrite history from before the loadout watch for every
  player and re-send it, and nothing says which loadout those lines were in.
- Changing what one or two class lines do.

## Where
- `src/EqlPathfinder.Engine/Tracking/Tracker.cs`: `OnReincarnated` (the slotted branch), `MarkClassesChanged`, `NoteWho`
  (its stint update is the model for the burst's)
- `src/EqlPathfinder.Engine/Analysis/Journeys.cs`: `Burst` (5 s), if the tracker shares it
- `src/EqlPathfinder.Engine/Tracking/EngineState.cs`: `CurrentVersion`; `tests/.../RereadGuardTests.cs`: version and hash
- For the architect: whether a burst's trio is `TrioFrom` "slot" (the tests say so) or a new value, and the burst window.

## Decisions
The architect, 11-30, before code. D7 and D9 each ask for a test that isn't written yet.

1. **Stored: `TrioFrom` stays "slot", no new value.** `TrioFrom` says where the visit's trio came from (the slot's
   memory); how the slot was named is the slot's fact. A new value would have to be taught to `Visit.TrioKnown`,
   `Tracker.OnLevel`'s stale-memory line, `TrioInference` (twice), `SharePayload.SourceShared` and the page, and one
   missed is a trio wiped at the next swap. No column, no table. `OnZoneEntered` already writes "slot" for a slot that
   is "known", so the visit code is untouched.
2. **The tooltip must stay true:** crawls.js gives "slot" the words "Your last /who on loadout N", which a burst-named
   slot makes false. They are reworded in this branch to cover both ways a slot gets its trio (the designer's words;
   the engine sends nothing new).
3. **The burst names the slot through the fields a /who does:** `SlotMemory` (`Classes`, `Race`, `Level` 1, `Known`,
   `ClassesChanged` off, `WhoAt` = the burst's time), `State.LastWho`/`LastWhoTime`, the slot "known", the stint as
   `NoteWho` updates it. `ApplySwap`'s two rules for a naming read before its swap then hold for a burst with no
   second copy: a swap applied later but timed at or before the burst (an app started after the swap and the
   reincarnation; the 2 s settle) takes the trio to the slot swapped to and clears the slot left. Without it the slot
   left would remember a trio it never had, and at the cap no ding corrects it: farming crawls credited to a relevel
   they aren't in. No visit is marked `TrioConfirmed`: that stays "a /who in this visit". The fields keep their names
   (they are in the checkpoint); their comments say a burst sets them too.
4. **Only on a slot, met or not.** The inference is the same on a slot no /who has named (its race is then the race
   line's, or not known). With no slot files nothing is named and `LastWho` is not set, as "Not doing" says.
5. **The window is one constant, 5 s, in `Tracking`** (`Roster.Burst`, beside `Incarnation`): `Journeys` reads it in
   place of its own `Burst` and of the literal 5 in `Build`, and the tracker reads it, so "one reincarnation" has one
   definition (rule 8) and `Tracking` doesn't come to depend on `Analysis`. `Relevels.PairWindow` (300 s) is another
   quantity and stays.
6. **A burst is exactly three different classes whose lines are within the window of the latest one,** which is
   `Journeys.Build`'s members rule. Four or more name nothing. The class lines being read are kept in line order in
   `EngineState` (the roster's times tie inside a second, so it can't give the order the tests ask for), pruned by
   the window: in the checkpoint, so a stop mid-burst resumes, and never in a field of `Tracker`.
7. **A burst while a login swap is held names nothing: as today, the next /who names it.** The hold means the engine
   doesn't know which slot is on, and a trio written to the wrong slot's memory is the wrong relevel credited later
   (the user, 11-19: worse than one /who). The held swap stays held. Needs a test:
   `ABurstWhileALoginSwapIsHeldStillAsksForAWho`.
8. **Sent: no new field and no new meaning; privacy.html unchanged.** The trio is a fact the log gives. Its source
   goes as "carried", which already means "from the last /who or reincarnation" (`TrioCall`). The slot and how it was
   named stay on the PC. Older apps and the community job read these units as they do today: `job: false`.
9. **Needs a test for D3:** a burst read before a swap timed before it names the slot swapped to, and the slot left
   keeps no trio from it (`ABurstReadBeforeItsSwapNamesTheSlotSwappedTo`), and one for D4's slot not met.
10. **Re-read and cost:** `CurrentVersion` 23, `reread: true`. Only units whose content changed are sent again (the
    crawls after a burst and their relevels, since 11-19), under the daily row limit as any history is. The server,
    the infrastructure and the updater are untouched.
11. **Taking it back:** a later version that drops the rule raises `CurrentVersion` again; the crawls go back without
    a trio and `SyncAsync` withdraws the relevels the app no longer builds. It costs players one more re-read, so the
    go-ahead for this one is the user's (held before finish).
12. **Pages kept true in this branch:** docs/log-formats.md ("A reincarnation keeps the slot") and
    current-loadout.md's edge case say what a burst does once the user has settled three or four.

## For the user
- **Three class lines with no race line: name the loadout too, or only with the race line?** The tests assume three.
  The architect: for the trio the inference is exactly as sound with three as with four. The race line says nothing
  about classes, and every class line in a reincarnation is a class of the loadout you are in. Four-only would also
  miss the commonest case: a race's 4th and later reincarnation logs no line (docs/log-formats.md), so a player who
  keeps one race while cycling classes has no race line from the 4th run on. What three can't know is the race: it
  stays the slot's last known one, which is wrong only for a player who moved from one race past rank 3 to another
  and typed no /who, and their crawls and shared relevel carry the old race until the /who. Recommended: three.
  Either answer gives the same `TrackerHash` (the fixture's burst has four lines). Four-only is about five lines
  and two tests (the architect's review): the race line may come last, so the naming also has to fire from the race
  line in `Tracker.OnReincarnated`, and `ThreeClassLinesWithoutARaceLineNameTheSlotToo` turns round.
  **The user, 11-30 (the overnight report): three class lines are enough.** docs/specs/current-loadout.md (the edge
  case "A class reincarnation naming a class not in the slot's known trio") now says so.
- **Go first, or wait for visit-after-complete and re-read once?** Recommended: go first. Its fix has no date (the
  reproduction is tonight, and a risky fix follows 1.0), while #36 hides a whole relevel today. A re-read is a few
  minutes for each player, and only changed units are sent again. If its fix is ready the day you say go, finish both
  in the same hour and they ship as one re-read; the second to finish takes 24 and the hash the test prints.
- **The go-ahead itself:** this re-reads every player's logs once and re-sends the crawls and relevels it changes.
  **The user, 11-30 (the overnight report): finish it now, by itself.**

## Reviews
- qa: spec and eight failing tests (4b86ab87), with guards that pass today and were each broken by hand first; RereadGuardTests replays a burst on a slot.
- Decisions, by the architect: Decisions written (d5fb7bbc): `TrioFrom` stays "slot", one 5 s window in `Roster.Burst`, a burst names the slot through the fields a /who uses, a held login swap names nothing; three tests added before code.
- architect: the code is sound and every Done-when test fails without the naming. One must fix waits for the user's answer: current-loadout.md says "a full burst of four only" and the code, log-formats.md and the note say three (see "For the user"). Should fixes done by the lead: the `lw.Race` line that nothing read is gone, and the note says it needs the game folder found. A fourth class line already names nothing (it clears the trio); its leftover `LastWho` is a line in docs/debt.md (e9dbd732).
- designer: no must fix. Three should fixes, done by the lead: the "slot" tooltip takes the designer's words ("Pathfinder saw you swap to it, and knows its trio from your last /who or reincarnation there"), and the note's three bullets say it in the player's words, with no "class lines".
- the user, 11-30 (the overnight report's answers): three class lines are enough, and it finishes now, by itself. The architect's must fix, done by the lead: current-loadout.md says three. The release note is three bullets under a short title (the release-notes skill).
