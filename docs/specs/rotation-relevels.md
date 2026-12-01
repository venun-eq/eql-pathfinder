# A reincarnation played as a rotation: every run on the chart

**Why:** A guildmate reincarnates, plays the new race with three classes at 50 from 1 to 10 in New Sebilis 4 for
motes, then swaps the three reincarnated classes in one at a time and plays each from 1 to 10 again: four runs a
reincarnation (in-game tells, 11-29). History's Visits lists every crawl with its time and levels, but the first run
reads "Leveling outside a relevel", the next reincarnation's runs sit under the last one's header ("the data doesnt
know its a new reincarnation"), and the Relevels chart has no line for them.
**Players:** anyone who reincarnates a race and its classes apart, or farms low levels between swaps. Worst for a
mote farmer, whose relevels stop at 10 and never close.

```text
History > Visits, today                          after (made-up times)
Relevel 6 . SHD/CLR/ROG . now                     Relevel 6 . Iksar . SHD/SHM/WIZ        <- the 11-20 reincarnation
  11-21 12:06 New Sebilis 4  1-10  <- 11-21's     Leveling outside a relevel  <- gone     11-20 12:06 New Sebilis 4  1-10  (race on WAR/CLR/ROG)
  11-20 15:06 New Sebilis 4  1-10                   11-20 13:06 ... 15:06  1-10 three times
  11-20 14:06 New Sebilis 4  1-10                 Relevel 7 . Ogre . WAR/CLR/ROG         <- its own header
  11-20 13:06 New Sebilis 4  1-10                   11-21 12:06 New Sebilis 4  1-10
Leveling outside a relevel
  11-20 12:06 New Sebilis 4  1-10
History > Relevels chart: three lines from 1 to 10 for 11-20, none for its first run, and 11-21's run draws under 11-20.
```
How the four runs of one reincarnation are split under its header (one relevel, four segments, or four relevels) is
the open question below: the picture shows only that every run is under the right reincarnation.

## The game, and what the log shows
- A kill's XP goes to the lowest-level member or members of the trio (race and three classes) that can earn it, and
  the shown level is the lowest of them. A trio is only a pairing: each race and class keeps its own level and XP.
- The burst: `Race Reincarnation: Iksar` and three `Class Reincarnation:` lines in one second. Run 1 is Iksar (1) on
  WAR/CLR/ROG (50): only the race levels. Run 2 swaps SHD (1) in: only SHD levels; the race stays at 10.
- A swap writes nothing to the eqlog (docs/log-formats.md, dbg.txt rows): the next line is a /who at `[1 SHD/CLR/ROG]`
  or a ding to 2 after 10. The user's own log has no such swap: every reincarnation in it is a full burst.

## Done when
- [x] The race levels alone on three classes at the cap, and the reincarnated classes stay at 1 - `TheNewRaceLevelsAloneOnThreeClassesAtTheCap` (passes; seen to fail with levels allowed to fall)
- [x] A level-1 class swapped in levels while the other reincarnated classes stay at 1 and the race keeps 10 - `ALevelOneClassSwappedInLevelsWhileTheOtherReincarnatedClassesStayAtOne` (passes; same)
- [x] After the rotation each reincarnated member shows its own level - `EachReincarnatedMemberShowsItsOwnLevelAfterTheRotation` (passes; same)
- [x] The rotation is one reincarnation in the campaign, ranks counted once - `TheRotationIsOneReincarnationInTheCampaign` (passes)
- [x] Every run's hours and levels count for the reincarnation, the race's run included - `EveryRunsHoursAndLevelsCountForTheReincarnation`
- [x] In Visits every crawl after the burst sits under a relevel of that reincarnation - `EachRunsCrawlSitsUnderThisReincarnationInVisits`
- [x] A new reincarnation's crawl is not taken by the last one's open relevel - `ANewReincarnationsCrawlsAreNotTakenByTheLastOnesOpenRelevel`
- [x] The rotation is one relevel number with four journeys, so History counts it once - `TheRotationIsOneRelevelNumberWithFourJourneys`
- [x] Visits has one stretch (one header) for the four crawls - `VisitsHasOneStretchForTheRotationsFourCrawls`
- [x] A class left at 1 beside two capped classes of a newer reincarnation sits under its own - `AClassLeftAtOneBesideTwoCappedClassesOfANewerReincarnationSitsUnderItsOwn`
- [x] A finished relevel's crawl after a later reincarnation stays outside it - `AFinishedRelevelsCrawlAfterALaterReincarnationStaysOutsideIt`
- [x] The rotation shares four relevel units, three with the ids the build gave before - `TheRotationSharesFourRelevelUnitsThreeWithTheIdsTodaysBuildGives`
- [x] A regular player's journeys and shared relevels are byte-for-byte what they were - the guard test (D8 step 2)


All in `tests/EqlPathfinder.Engine.Tests/RotationRelevelTests.cs`, from log lines through `PathfinderEngine`.

## Edge cases
- **A swap with no level drop** (a class at 10 or above for one at 50, the race at 10): no ding to 2, only a /who.
  The run carries on from 10 under the same reincarnation, not a new run from 1.
- **A swap back to a level-50 class:** the loadout's level is the lowest member's, so it reads as the race's level
  and goes on under the same reincarnation; nothing reads it as a loadout at the cap while the race is below it.
- **Two classes swapped at once:** both at 1 level together (both lowest): one run, both classes' levels move.
- **The race-only reincarnation** (one `Race Reincarnation:` line): its levels count, but `Campaign.Events` needs
  three classes within 5 minutes, so it isn't a campaign reincarnation. Whether it should be is a question.
  **Answered (the user, 11-29): it can't happen in the game.** Reincarnating needs three classes and the race at the
  cap, and all four go to 1 together, so every reincarnation is a burst of four. Branch 1's engineer takes
  `ARaceReincarnatedAloneLevelsOnThreeClassesAtTheCap` out of the test file, or rewrites it as the race's own leveling
  after a full burst (already covered by `TheNewRaceLevelsAloneOnThreeClassesAtTheCap`), and drops its Done-when line
  ([character-relevels-design](character-relevels-design.md), section "The game facts").
- **No /who after a swap:** the ding to 2 after 10 forgets the trio (`Tracker.ForgetLoadout`), and the crawl has no
  trio until a /who; `Journeys.Attribute` fills it back only when levels carry on. It stays unattributed, as today.
- **A 4th reincarnation of a class or race** logs no line (rank cap 3): its run looks like a swap. Not solved here.
- **Play the log never saw:** classes at 50 with no reincarnation in the log have no start (`StartOf` is null).
- **Old versions in the field / re-sends:** see Where. A changed relevel id re-sends a player's relevels.

## The user's answers (11-29)
- Yes: the race's leveling on capped classes is a relevel unit with the same fields.
- Ship now with the interim look (one relevel number, a row per leveling) before the A+C pages.
- Accepted limit: two below-cap members from different reincarnations in one loadout go under the later one, until relevel-levelings.
- The race-only reincarnation test is out: a reincarnation always takes all four members to 1 (design rule 30).

## Not doing
- Deciding how the runs of one reincarnation are split, or whether a swap is a campaign relevel (questions).
- The XP penalty per member (questions). The no-/who swap.

## Decisions

The architect, 11-29, after the user's answers (a reincarnation is always the burst of four; a Campaign run is that
burst and every later leveling of its members).

**D1. Two layers, and each keeps its key.** A `Journey` stays what it is today: one loadout's climb after a
reincarnation, keyed by the trio played and that reincarnation (`TrioKey`, `Reincarnated`). A relevel (`Relevel`,
Campaign's run) is the reincarnation, and holds every journey with its `Reincarnated`. The rotation is one relevel
with four journeys. Why not one journey per burst: a journey's level, done, curve, hours to go, route and "relevel
on" all read the loadout's shown level, which is the lowest member in the loadout (rule 30). They stay right per
loadout, and merged they would read 10 while you play a class at 3. Branch 2's levelings are these journeys, split
further where the members earning change.

**D2. Which reincarnation a crawl belongs to: one function** (`Journeys.StartOf`, grown; branch 2 replaces only it).
- A member of the loadout that was at the cap when the crawl began is help and isn't asked (the roster says it
  reached the cap after its last reincarnation and before the crawl: `Incarnation.ReachedCap`, which holds the
  member's current life only, as a reincarnation clears it).
- Of the classes left, any with no reincarnation in the log makes it first-time leveling, outside a relevel, as today.
  Otherwise the relevel is their latest reincarnation.
- With no class left (the race on three classes at the cap), it is the race's reincarnation.
- Where the roster can't say who was at the cap, the latest reincarnation of the loadout's classes and race stands.
- `Reincarnated` is one value for a burst, the same in every journey of it: the latest of its three classes' times,
  which is what today's journeys hold, so no existing relevel moves. The race's own journey takes that value from its
  burst (`Campaign.Events`), not the race line's own second.
- **Known limit, branch 2's:** two members of different reincarnations, both below the cap, in one loadout go to
  the later reincarnation. Branch 2 reads each member's level and shows the leveling in both.

**D3. A journey's roster reads take its own members:** the loadout's classes whose last reincarnation is this one,
or the race alone when none is. `reached`, level now and done read those, not all three classes (today three classes
at 50 from an earlier burst end the race's journey before it starts). Rank stays the trio's highest class rank
(branch 5). An ordinary relevel's members are its three classes, so nothing a regular sees moves: a test holds that
(below).

**D4. Visits and the count.**
- `Stretches.RelevelOf` asks the journey's own crawls (the visits `Build` put in it), not a time window: the window
  was a second copy of "which relevel" and is the one that drifted (rule 8). A crawl in no journey (no trio, the
  no-/who swap) falls back to the newest open journey started before it, not the oldest.
- A header groups by reincarnation, so one reincarnation's journeys share a header, named by the relevel (its
  number, race and the three classes reincarnated). `Stretch.Relevel` stays a journey's index (the first row's). The
  engine gives the header's words (rule 4).
- `Relevels.Of`: an event takes its nearest journey as today, and with it every journey with the same `Reincarnated`.
  They share the event's `Number` and `EventAt`, so History counts reincarnations as Campaign does. Whatever counts or
  matches relevels by row counts each number once: Home's next number (`all.Count + 1`) and Campaign's match of a plan
  run by `EventAt`.
- **Until branch 3** History → Relevels draws a relevel leveled apart as one row and one line per journey, each with
  the relevel's number. That is honest and complete; A+C's one row with lanes replaces it.

**D5. What's sent: the id doesn't move, and the schema stays 5.**
- `SharedRelevel` stays one unit per journey with the id it has (`relevel|TrioKey|Reincarnated`), and means what it
  meant: one loadout's climb. Existing units keep their id and their content. New: a unit for a journey the old rule
  dropped (the race's own leveling), with the same fields.
- A crawl that D2 moves to another reincarnation changes two small units. The id the app stops building is withdrawn
  by the app's own ledger (`ShareUnits.Withdrawn`, on a settled read), as after any re-read. No old id sits beside a
  new one for the same play.
- **The spec's Where is wrong on one point:** the Visits grouping is never sent. `SharedStretch` is an open-world
  hunt (`FieldHunts`), and no crawl or hunt unit reads a journey, so none re-sends.
- **Schema 5 stays.** No fact is added and no field changes meaning; a bump would re-send every unit of every player.
- **The community job** reads `crawl`, `instance` and `stretch` only (`CommunityJob`'s query), never `relevel`: `job:
  false`. **The Worker** upserts by id and deletes on withdraw: no migration, no deploy. An app that doesn't update
  keeps sending what its version builds, and nothing reads the two together.
- **Limits:** a handful of units of a few hundred bytes for a player who levels apart, none for anyone else.
- **Taking it back:** a later build regroups, re-sends and withdraws the same way. Nothing is stored; no re-read
  (`reread: false`).

**D6. "Fastest from here" and row 6: this branch leaves the saved key alone.** The study proposed taking in row 6's
rule because the relevel's key was going to change here. With D1 it doesn't: a journey's `Start` and `TrioKey` are
what they were, so `Journeys.RelevelKey` and settings.json's `fastestFor` are untouched, nothing saved lapses, and
this branch stores nothing. Row 6 keeps all of its change (the key from `Reincarnated`, the list, the try's own
crawls) and changes the key once. Neither branch waits for the other: they edit different functions. What this
branch gives row 6 is D2's one `Reincarnated` per burst. Row 6's key is `TrioKey@Reincarnated` of the journey (the
loadout's trio), and an unplayed relevel must give the same time its journey will (`Relevels.Of` uses the race
line's time today): that line is row 6's.

**D7. Privacy page: no new line.** "Each relevel: the trio, race and rank, the levels it went from and to, whether
it's finished, its hours played and its hours in the open world, and deaths" is still exactly what a relevel unit
holds.

**D8. The build, in order** (each step green before the next):
1. Tests first: take out `ARaceReincarnatedAloneLevelsOnThreeClassesAtTheCap` and its Done-when line. Add, failing:
   the rotation is one relevel number with four journeys (`Relevels.Of`); Visits has one stretch for the four
   crawls; a class left at 1, played beside two capped classes of a newer reincarnation, sits under its own; a
   finished relevel's crawl after a later reincarnation stays outside it; the rotation's shared relevel units are
   four, three with the ids today's build gives.
2. A guard before any change: over the tests' fixture log (the one `RereadGuardTests` reads), a hash of every
   journey's `TrioKey`, `Reincarnated`, `Start`, level, done and hours, and of every shared relevel id and hash,
   recorded from today's code in its own commit and unchanged after step 5. This is the proof that a regular sees and
   sends nothing new. If the fixture holds play that D2 rightly moves, the commit that moves the hash names each
   journey that moved and why.
3. `Journeys.cs`: D2 and D3.
4. `PaceNumbers.cs` `Stretches`: D4's membership and grouping.
5. `Relevels.cs`, then the two counters in D4 (`HomeState`, `Campaign`).
6. The header's words from the engine to crawls.js; `TouchRoster`'s comment ("gain XP together") says rule 30.
7. Release note (`reread: false`, `job: false`, a patch bump), docs/pace.md's line on a relevel's members, and
   docs/code-map.md for any renamed name.

**D9. Budget: 350k for the engineer** (row 6, a like-sized risky engine change, is estimated at 300k; this adds the
Visits header). Stop and ask at 450k. Not in it: Level as the lowest of all four members, lanes, the member view,
like-for-like pace, the saved key.

## Where
- `Analysis/Journeys.cs` `Build`, `StartOf`: a relevel starts at its classes' latest reincarnation and ignores the
  race, and `reached` drops every visit once the three classes reached the cap, so the race's run has no journey.
- `Analysis/PaceNumbers.cs` `Stretches.RelevelOf`: the oldest unfinished journey started before a crawl takes it, so
  an open relevel (one that stops at 10) takes every later crawl. Visits' header and the stops read it.
- `Analysis/Relevels.cs` `Of`: one event pairs one journey; the rest become relevels with no event.
- **Shared, not stored:** journeys and stretches are worked out on load, nothing new is read from logs (no reread).
  `SharePayload` sends both: `SharedRelevel` (id from `TrioKey|Reincarnated`, so a new row for the race's run) and
  the stretches. Fields keep their meaning; the new rows and ids re-send. So this change is risky.

## Reviews
(engineer, 11-29: all Done-when boxes pass; Header words for a rotation are `Relevel n · Race · classes`, the number counting each reincarnation once; Stretch headers read the first journey's numbers (T5/h, done, rank), a debt for the A+C pages.)
- architect: one must fix: `Stretches.Title` writes the header's dot as mojibake ("Relevel 6 Â· SHD/CLR/ROG" on every relevel header in Visits, for every player) and no test reads the words; write U+00B7 and assert the header words for an ordinary relevel and the rotation. Should fix: the rotation's header takes now, rank and T5/h from its first journey (the race's run), so the engine should give the header's done and rank for the reincarnation; the fallback for a row in no journey (newest open, D4) lost its only test when PageAnswersTests moved to CrawlIds; the swap back to a level-50 class (read sound: `StartOf` skips the capped class) has no test. Both corrected tests are honest; the guard's hash is unchanged since 2db88c0.
- designer: 11-29 (rendered the tests' rotation log plus a second Ogre reincarnation in an isolated copy): **must fix:** Visits' headers read "Relevel 1 Â· Iksar Â· SHD/SHM/WIZ" and "Relevel 2 Â· WAR/CLR/ROG" (main-crawls.png, each header's first words), so every relevel header changes for every player, the ordinary one included: the architect's must fix, seen. With the dot fixed, an ordinary header is word for word what it was (one journey per reincarnation, so its number is the old index + 1); the regular's render didn't finish in budget, so that is read from the code, not seen. **Should fix:** (1) the rotation's classes are sorted (`Order(StringComparer.Ordinal)`), so an Ogre WAR/CLR/ROG rotation would head "CLR/ROG/WAR" above rows that read WAR/CLR/ROG (rule 14): take the game's order, the trio of the journey that holds all three reincarnated classes (the last swap), else the order they first appear in its trios. (2) The release note says the race's run is "on the Relevels chart"; the race chart and Every relevel draw only finished relevels and the one on now (race.js `relevelRows`), so a rotation that stops at 10 shows only in "Your relevels, like-for-like", as four rows "relevel 1 · leveling now" (main-relevels-bottom.png): say Relevels counts it under one number and leave the chart out. **The header's "now" on the race's run is acceptable for the interim:** all four journeys of the rotation are open at 10, so the reincarnation is unfinished, and every open relevel not on already reads "now" in Visits and like-for-like (not this change: rule 16/17 want "now" only for the relevel on and "leveling" for the rest, for docs/debt.md). The rest of the wording fits design.md: the number counts reincarnations as Campaign does and matches like-for-like's "relevel 1"/"relevel 2", and the race in full is right where there is room (rule 14).
- fixes, 11-29: every must and should fix above done in 6b32542 and its follow-up, each with a test (header words, class order, Done and Rank on Stretch, the fallback, swap back to 50); T5/h on the rotation header and "now" versus "leveling" went to docs/debt.md.
