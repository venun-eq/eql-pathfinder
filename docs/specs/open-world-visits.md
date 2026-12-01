# Every stay in the open world is a visit

**Draft, 11-30 (designer); spec and failing tests, 11-30 (qa).** Risky: `bump: minor`, gate Everyone, `reread: true`,
`job: false`. From [visit-kinds](visit-kinds.md), the user's answers 1 and 2. Was the queue row open-world-after-crawl.
Carries cause 1 of [visit-after-complete](visit-after-complete.md) and its skipped test. The user's split, 11-30: this
branch is the engine, the store and the pages, and what's sent is [open-world-share](open-world-share.md).

**Why:** History → Visits has no open-world row. On 11-29 a Plane of Hate crawl completed at 49, the game removed the
player to the open Plane of Hate, and the 26 kills and the ding to 50 there sit on no row: the relevel ends at 49.
Every hunt outside an instance is the same: its kills add to a relevel's hours but never show, and at 50 they're
dropped. After: each stay in the open world is a row like an instance's, the relevel ends at the ding to 50 wherever it
lands. The user, 11-30: "We need to capture open world xp, dungeon crawl xp and 'normal instance' xp with equal
importance" (design.md 31).
**Players:** levelers who hunt outside instances, worst at the last level of a relevel. New, log just turned on: a first
evening in the open world shows rows, where today Visits is empty. The regular: History gains rows on the re-read.

```text
TODAY (History → Visits, the real 11-29)
 Relevel 11 · ... · ends 49
 Start          Time    Zone       Levels  Gained  Lv/h  Kills  Done
 Nov 29, 20:43  42 min  Hate D0    47→49   1.97    2.8    152    ✓
                         (26 kills and the ding to 50: on no row)
AFTER (the open-world row's minutes and Lv/h made up)
 Relevel 11 · ... · 1→50
 Nov 29, 21:25  24 min  Hate (open world)  49→50   0.41   1.0     26
 Nov 29, 20:43  42 min  Hate D0            47→49   1.97   2.8    152    ✓
```

## What the player sees
```text
OVERLAY, 11-29 21:30   TODAY: ✓ Hate D0 done        (to the ding and after)
                       AFTER: Plane of Hate (open world)            5:02
                              Lv/h  0.9   no usual yet · 9 kills    (numbers made up)
```
The draft's "Hate D0" is "Plane of Hate D0" on screen (`zoneShort`): the pictures use the real words.
- **One name everywhere:** `Plane of Hate` + `<span class="dim">(open world)</span>` in Visits' Zone cell, Home and
  the overlay. Where a name is too long, the name is cut and "(open world)" stays. No ✓, chest or completion row.
- **Visits:** Done and Chest empty. Searching "open world" finds the rows. Below 50 the row is under Leveling, whose
  tip becomes "Crawls below 50 at difficulties you don't farm, and the open world: judged by levels per hour." At 50,
  Gained is "+23% bar" and Lv/h empty, as any row. The Verdict column's tip adds "The open world: against your own
  open-world visits to that zone." None before it: no chip, as a first crawl.
- **Unknown zone** (qa's row, `/log on` mid-hunt): Zone cell `<span class="dim">Unknown zone</span>`, title "Before
  your log's first zone line: /log on came mid-hunt, so the log can't say where. It counts toward your relevel and is
  compared with nothing." No verdict; not one of Ask's places. The Time tip says "From your log's first line 20:43"
  where others say "Zoned in".
- **Home, leveling:** "XP per kill · the place" names it: `Normal Plane of Hate (open world) at 49`; with none before
  it, today's "No usual yet". No amber "… levels faster" chip on open world (places compare at a difficulty).
  "2 crawls + 24 min open world" keeps its words. **At 50:** "Farming at 50 · Plane of Hate (open world)"; the
  session's T5-eq an hour stays "in crawls" until sittings.
- **Overlay, live:** the leveling or farming rows a no-difficulty instance gets, against your open-world visits to
  that zone ("#2 of your 4 Plane of Hate (open world) visits like this one"). **Finished:** head "Left Plane of Hate
  (open world)", not "✓ … done". The recent list says "21:25 Plane of Hate (open world)"; empty: "Finished visits
  appear here." The SESSION line keeps counting crawls until sittings.
- **No kill yet** (the bind zone, walking through): nothing new. The last visit's card stays, as today; a zero-kill
  stay is never the current visit. **Nothing yet:** head "Waiting for your first kill", note "Measuring starts at
  your first kill." (was "…when you zone into a crawl.").
- **Re-read:** today's "Reading your logs" card; nothing new.

## The rules, as the player meets them
- **A visit starts at a zone line and ends at the next one**, at camping out, or after 30 minutes with nothing in the
  log, in the open world as in an instance. Time is zoning in to zoning out; active time takes out gaps of over 3
  minutes with no kill. Today the open world counts first kill to last plus a minute: one rule replaces both.
- **A stay with no kill, no XP and no loot gets no row** (walking through, the bind zone). Under 8 kills is "too short
  to judge" (`Rates.MinKills`), and "Hide visits too short to judge" hides it, as it does an instance's.
- **The Zone cell says "(open world)"** after the zone's short name, until visit-ways gives it a Way column.
- **Judged like for like:** against your own open-world visits to that zone (Ask's place "Zone · open world"), T5-eq/h
  beside it where design.md 19 says, never against an instance of the same name. None before it: no verdict.
- **At 50** an open-world row shows the share of 50's bar it filled, as any row (design.md 25).
- **A relevel takes every visit its members earned XP on, of any way, and ends at the ding to the cap on whichever row
  it lands.** Its hours are its visits' active hours, each counted once.
- **Leaving and coming back (accepted by the user, 11-30).** Back into the same zone name (difficulty included) is the
  same visit while all hold: no removal line for the place since, no crawl done, no new instance of it made or joined,
  no camp, no change of loadout (a level that isn't the next one, or a swap: the user, 11-30), back within 30 minutes. A change
  the log shows only after the return, with no kill or loot since, undoes it. Otherwise a new visit. Minutes outside are the visit's pause, kills outside a row of
  their own. Another difficulty with no instance made is a new visit, as today; so is a return after a camp or a night.
  From the user's log (Jul 31-Nov 30): 83 returns, 83 right (today's 10-minute rule: 78). The removal line is always a
  Quit, never the completion (502 crawls, none removed on completion); an instance's number is on its creation line only.

## Done when
- [x] 11-29: the crawl keeps 47→49 and ✓, the open world after the Quit is a row 49→50 with its kills - `PlayInTheOpenWorldAfterTheGameRemovesYouFromACompletedCrawlIsARowOfItsOwn` (fails: 1 visit, not 2)
- [x] Each open-world stay with a kill is a row, zone line to zone line; one with none is no row - `AnEveningThatStartsInTheOpenWorldShowsItsRow`, `KillsInTheOpenWorldBetweenLeavingAndComingBackAreRowsOfTheirOwn`
- [x] Its time is zone in to zone out less idle - `AnOpenWorldVisitsTimeIsZoneInToZoneOutLessIdle`
- [x] 30 silent minutes or a camp end it - `ThirtyMinutesWithNothingInTheLogEndsAnOpenWorldVisit`, `CampingOutEndsAnOpenWorldVisitAtTheCamp`
- [x] Back into the same instance within 30 minutes is one visit with its pause - `ComingBackIntoTheSameInstanceWithinThirtyMinutesIsTheSameVisit`; `ComingBackIntoACrawlBeforeItsChestIsTheSameVisit` (a guard)
- [x] A removal, a camp, a crawl done, a new instance or 30 minutes out make the return a new visit - `ComingBackIsANewVisitAfter` (removal and camp fail today; the other three guard today's)
- [x] Another difficulty of the place is a new visit - `GoingIntoAnotherDifficultyOfTheSamePlaceIsANewVisit` (a guard, seen failing with the zone match loosened)
- [x] An open-world visit is Ask's open-world place, never the instance's - `AnOpenWorldVisitIsItsOwnPlaceNeverTheInstanceOfTheSameName`
- [x] A relevel ends at the ding to 50 on an open-world row - `ARelevelEndsAtTheDingToFiftyOnAnOpenWorldRow`
- [x] What's sent about the open world is what was sent before: every unit's kind, id and number, and each hunt's JSON, as text held in the test - `WhatIsSentAboutTheOpenWorldIsWhatWasSentBefore` (a guard: the build's first commit, green on today's engine, its expected text never edited after)
- [x] An open-world visit never goes as an `instance`, and play at 50 in the open world isn't sent - `AnOpenWorldVisitIsNeverSentAsAnInstance` (fails once the tracker makes open-world visits)
- [x] The re-read: `RereadGuardTests` raised; on a copy of the database v-20261129204336 ends at 49 with 152 kills and the open world after it is 49→50 with 26 kills; the hunts it would send have the ids and kill rows main's build gives, and the count of units whose hash moved is written under Reviews - the numbers-check skill
- [x] Visits: "Plane of Hate (open world)" with no ✓, a row at 50 with "+N% bar", an Unknown zone row - seen in `main-crawls.png`
- [x] Overlay: an open-world visit live, and finished as "Left … (open world)" - seen in `overlay-open-world.png`, `overlay-open-world-left.png` (new shots)
- [x] Home: the place tile naming "Plane of Hate (open world)" - seen in `main-home-open-world.png` (a new shot)
- [x] The overlay with no visit yet says "Waiting for your first kill" - seen in `overlay-waiting.png` (a new shot if none)

## Edge cases
- **Nothing yet:** a first evening all in the open world shows rows, judged against nothing (no verdict, no usual).
- **Too little:** under 8 kills, no rate and "too short to judge", as an instance.
- **Play the log never saw:** kills before the session's first zone line (`/log on` mid-hunt) start a visit at the first
  line, in "Unknown zone", as Ask's hunts name it today.
- **Same name, different thing:** "The Plane of Hate" open world and Hate D0 are two places. A raid (" - Solo") and the
  outdoor difficulty zones nobody made (`Lake Rathetear 1 (Awakened)`, 82 entries) stay instance visits, as today.
- **Counted twice:** a kill on an open-world visit is never also in a hunting stretch: a relevel's hours, Ask, the
  community numbers and sharing each count it once.
- **Starting and stopping:** an open-world visit open at closing is the current visit and closes like an instance's;
  Home's current card and the overlay show it ("What the player sees"). The re-read on update re-cuts every past hunt.
- **The rules change:** a bonus-XP event marks an open-world visit `Bonus` as it does a crawl, and Ask leaves it out.
  The hunt sent is marked as today.
- **At the cap:** kills at 50 in the open world are a row with its bar share; today's stretches drop them, and leave
  out a stretch on a cap loadout (the swap-zones stopgap). They aren't sent (decision 7).
- **Old versions in the field, re-sends and limits, something leaving the PC:** decisions 6-9. Nothing new leaves the
  PC in this branch: a hunt goes as today's unit, with today's id and meaning.

## Not doing
- The Way column (visit-ways), sittings, a relevel's parts: the other visit-kinds drafts.
- Telling a Leave from a Leave & Quit beyond the removal line, or reading an instance's number after its creation.

## Where
- `Tracking/Tracker.cs`: `OnZone` (the return rule, an open-world visit at every zone line), `OnSlain`, `StartVisit`,
  `EndForSilence`; `Parsing/LineParser.cs`: the welcome (a camp) and the removal line become events (the welcome is
  dropped today); `Parsing/InstanceWatch.cs` (`NewInstanceSinceEntry`); `EngineState.cs` (`ResumeMinutes` 10 → 30);
  `Records.cs` (`Visit.OpenWorld`, a stub); `ActiveTime.OpenWorldMinutes`; `Storage/PathfinderStore.cs`.
- `Analysis/Ask.cs` (`LevelingSegment.From`: an open-world visit takes `OpenPlace` and type "open world");
  `FieldHunts.cs`, `RelevelStretches.cs`, `Journeys.cs`, `Live/TrackerService.Queries.cs` (hunts from visits).
- `Sharing/SharePayload.cs` (`ShareBuilder.Build`: the crawl list, hunts from open-world visits' kills),
  `Analysis/PlayFacts.cs` (`TrioNear`), `ShareTests`, per decisions 6-7. `Community/` and `site/privacy.html` stay.
- `web/js/crawls.js` (the Zone cell); `RereadGuardTests`; docs/log-formats.md ("Zoning out and back in"), docs/pace.md.

## Decisions
The architect, 11-30, rewritten for the user's split. **What's sent about the open world stays exactly as it is;** the
new facts (the user's yes, 11-30) ship in [open-world-share](open-world-share.md). Nothing to deploy, nothing new
leaves the PC, and `site/privacy.html` and the community job stay as they are.

**What's stored**
1. **`Visit.OpenWorld` is a fact with a setter, in the visit's JSON. No column:** an `ALTER TABLE` breaks `Commit`'s
   positional `INSERT` in any build from before it (the trap `kills.xp_unknown` left). A row from before reads false,
   which is true until the re-read. One SQL reader tells the two apart, `AllLoot`'s join (`InInstance`): it reads the
   field with `json_extract`, and a test holds that open-world loot reads as outside an instance, as today.
2. **Open-world kills and loot carry their visit's id.** `kills WHERE visit_id IS NULL` empties, so
   `PathfinderStore.OpenWorldKills` and `_fieldKills` go: hunts, a relevel's open-world hours and Ask read open-world
   visits, each kill once ("Counted twice"). `FieldHunts.From` keeps one caller, sharing (decision 6).
3. **Two visits can be open: the one you're in, and the instance you left and may come back to.** Today the paused
   instance stays `State.Current` while you're outside. `EngineState` keeps the instance left in one field of its own
   (one visit, never a list: only the last instance left can be returned to), saved in the checkpoint beside
   `Current`, and it closes at its `ExitedAt` once the return rule rules it out. `Current` stays "the visit you're
   in" for every reader. An open-world visit starts at its zone line and exists from its first kill, XP or loot.
4. **`EngineState.CurrentVersion` 26, `reread: true`,** with `RereadGuardTests`' version and hash in the same commit.
   The re-read rebuilds every checkpoint, so decision 3's field needs no conversion. When the guard's fixture has no
   removal line or welcome, a line in docs/debt.md says so (the scrubbed log stays as it is).
5. **Unknown zone: the engine makes the visit whatever the user answers.** `OpenWorld` true, `Zone` and `BaseZone`
   empty, from the session's first line. It counts in its relevel, is no place in Ask and gets no verdict. Its kills
   keep the zone the log gave them (none), so what's sent is today's hunt with no zone, which the job leaves out.
   "No" from the user is one filter in `TrackerService.History`, less a part of `main-crawls.png`. Build it as yes.

**What's sent, until open-world-share**
6. **A hunt is sent as it was: made from the open-world kills alone, by the rule that cut it before.** `ShareBuilder`
   gives `FieldHunts.From` the kills of every open-world visit, the one still open included (today: the kills with no
   visit, which are the same kills: `OnExperience` gives a kill a visit only when `Inside`). So the service hands the
   builder the open-world visits' ids from `AllVisits()`, not from its closed list, and a hunt in progress goes up as
   it grows, as today. Each `SharedStretch` is built by today's lines: id `stretch|<first kill>`, `t` from the first
   kill, kills below their day's cap, a hunt on a cap loadout left out, the zone its kills carry. `FieldHunts.From`'s
   own `VisitId == null` filter moves to this caller, and `TrioNear` reads closed instance visits only, as it did when
   every visit was one, so the trio and rank sent stay. Both carry the reason and "until open-world-share" beside them.
   **Not one stretch per visit with today's fields:** a visit holds gaps a hunt never did, the job times a stretch
   first kill to last, and every open-world place in the community numbers would read slower for it.
7. **`ShareBuilder`'s crawl list, and so its order, takes `!v.OpenWorld`,** in the commit that first makes an
   open-world visit: no commit sends one as an `instance`, and `seq` counts what it counted. Play at 50 in the open
   world isn't sent, as today (`FieldHunts` drops kills at the cap); in the shared numbers it's a spec of its own
   (the user, 11-30).
8. **The ids stay, and the one full re-send is open-world-share's.** No `stretch|` id moves or is withdrawn here. A
   sharer re-sends three things. (a) The instance visits the return rule re-cut: a merged pair is one upsert and one
   withdrawal, a split is one more unit. (b) Every unit numbered after the first of those, same id and facts, `seq`
   alone: `seq` is a rank over the whole history and a merged crawl is one unit fewer, so this can't be avoided
   (the user's log: 5 of 83 returns re-cut). (c) Relevel units whose hours or end moved, which the job doesn't read.
   A sharer with no re-cut visit re-sends (c) only. Today's limits carry it (3,000 units and 16 MB a day an install).
   Updates arrive on a click, so a sharer who restarts after both branches have shipped re-sends once.
9. **The job and older apps: nothing changes.** Same units, same meaning; `CommunityBuilder` and its tests aren't
   touched. **Accepted until open-world-share:** the app times your open-world visit zone in to zone out less idle,
   the job times a shared hunt first kill to last plus a minute, so at an open-world place yours reads a little slower
   than the shared for the same play (the walk in and out). `ActiveTime.OpenWorldMinutes` keeps two callers,
   `FieldHunts` and `CommunityBuilder.Recompute`, with that reason beside it, and docs/debt.md has the line.
10. **Taking it back** is a release that raises `CurrentVersion` again: the logs are re-read by the old rules, the
    ledger withdraws and re-sends, and an older reader ignores the JSON field. Nothing here is beyond undoing.

**Proof of "what's sent"** (`ShareTests`). `WhatIsSentAboutTheOpenWorldIsWhatWasSentBefore` is the build's first
commit, green on today's engine before `Tracker.cs` changes. One log through `TrackerService.ShareRead`, the call the
app makes: kills before the first zone line, a stay with over 4 minutes between two kills (two hunts), out of a zone
and back inside 4 minutes (one hunt), a hunt between leaving an instance and coming back inside 10 minutes, kills at
50, a completed crawl, and a hunt still going at the end. It holds every unit's kind, id and `seq`, and each hunt's
JSON as text written in the test; a hash is that JSON and the schema, so it holds the hashes too. After that commit
only its set-up may change, never the expected text: the review reads `git log` on the file.
`AnOpenWorldVisitIsNeverSentAsAnInstance` fails as soon as the tracker makes open-world visits without decision 7.

**The build, two parts, in order** (part B, what's sent, is open-world-share)
- **A. The engine and its store** (decisions 1-9): the guard test first, then the files in "Where" down to
  `Sharing/SharePayload.cs`, `RereadGuardTests`, docs/log-formats.md and docs/pace.md. Done: `OpenWorldVisitsTests`,
  `VisitAfterCompleteTests` and the two share tests green, and the numbers-check on a copy of the database.
- **C. What's seen,** after A: the engine's words for Home and the overlay, `web/js/crawls.js`, the shots, the
  self-test, the release note (`bump: minor`, `reread: true`, `job: false`), then the designer's review.

## Reviews
- **Part A, engineer, 11-30 (numbers-check on a copy of the database, 2,139 visits against main's 1,472):** v-20261129204336 ends at 49 with 152 kills and `o-20261129212526` is Plane of Hate 49->50 with 26 kills. `recompute.mjs` matched every field but `levelsPerHour`: 17 mismatches, every one a visit that dings the cap, which the engine divides by the minutes to the ding (at-cap-levels, docs/pace.md) and the script by all of them. Not the engine and not the definition (zone in to zone out less idle holds): the script now stops at the ding and matches 2,140 of 2,140.
- **Shared units against the build before the branch (1f1787f2), engineer, 11-30,** a copy of the database, one salt, 1,577 units in both: 1,520 hashes moved. 1,430 of them by `seq` alone (a rank over the whole history; 52 reincarnations, 168 of the 172 hunts' hashes and most crawls), 90 by their facts: 55 crawls, 4 instances, 13 relevels (hours, as decision 8 (c) says) and 18 hunts. Crawls: 9 only in the old build and 13 only in the new (the return rule's re-cuts, decision 8 (a)). **No `stretch` id moved or was withdrawn: 172 hunts in both, same ids, same kill rows.** First comparison moved 116 crawl units and 20 hunts by trio and race: open-world visits took part in the instances' trio attribution; fixed in `PlayFacts` (test `AnOpenWorldVisitBetweenCrawlsDoesNotChangeTheirTrio`). **Open:** 18 hunts (10-01 and 10-02) still carry another trio. Cause found: the Nagafen's Lair crawl `v-20261001122022` (no trio of its own, 54 kills) now has LevelStart 32 and LevelEnd 33 where the old build and its own KillPercentByLevel (33, 34) say 33 and 34, after a new open-world visit `o-20261001113836` in Nagafen's Lair (30 to 33) ending at its zone line: the level the crawl starts at is read one low there, so its trio fills back differently. Not found why.
- **Designer, part C, 11-30: changes asked.** The five shots, plus a real-window render of Visits searched "open world" (662 real rows). **Must fix:** (1) every real open-world row has `kind` null, so all 662 sit under "Not judged" and none under Leveling, and none has a verdict (Plane of Fear 48→49, 80 kills); the shot only looked right because it set `kind: 'leveling'` by hand. (2) "Kill s" reads 91453, 211112 and 560 on 2-kill open-world rows: the open world's seconds per kill count from a kill before the visit. (3) Relevel 12 CLR/SHD/WIZ (parked at 37 on Home) holds Plane of Fear and Feerrott (open world) rows at 46→49 with trio "?": check whose levels they are, and attach an open-world row only to the relevel whose members earned its XP (rule 30). (4) The new shots are crawl rows with fields copied in, and they show what an open-world row can never show: "2.45" on 49→50, "≈", "+0% bar", "with the crawl's completion XP" and "+12% of 15's bar, kept for 16" at level 15. Build them from real open-world visits (the 11-29 Hate 49→50 ding, the 07-31 Unknown zone row), with `RewardLevels` 0, and re-read the overlay's "earlier visits … Players here" note on a real one. **Should fix:** the overlay's "LAST CRAWLS" becomes "LAST VISITS"; "West Co... (open world)" is cut to 7 letters, so narrow the bar until common names fit whole (rule 26); the Visits note under the table says "time inside the instance until the crawl completed" (add "or in the zone"); searching "unknown" finds no Unknown zone row; the release note's 30-minute return leaves out the camp, removal, crawl done and new instance (say "an instance … unless you camped, finished it or made a new one"). Home's "Normal Plane of Hate (open world) at 15" reads well.
- **Comparison re-run after bda0ef77, engineer (part C), 11-30:** pending. The 18 hunts' trios (10-01, 10-02) are not re-compared in this step; the numbers-check against main's build (1f1787f2) is still to run before finish.
- **Comparison re-run after bda0ef77, architect, 11-30** (main's 1f1787f2 and this branch's engine on two copies of the database, one fixed salt, units before 11-30): 1,554 units on main, 1,558 here; 9 crawls only on main, 13 only here (the return rule's re-cuts, decision 8 (a)). 1,488 hashes moved, 1,439 by `seq` alone; by their facts 26 crawls, 3 instances, 2 relevels and 18 hunts. **No `stretch` id moved: 170 in both, every kill row the same.** But 44 units still carry another trio, race or rank: the same 18 hunts of 10-01 and 10-02 and 26 crawls and instances (Nagafen's Lair `aa7019…` 33->34 MNK/SHM/NEC Froglok is SHD/SHM/WIZ Iksar here; Clan Crushbone `bf8aaf…` 13->17 is 26->26 with another trio; Plane of Hate and Fear - Solo, Ogre -> Dark Elf and PAL/MNK/SHM -> CLR/BRD/SHM). Cause, read in the log: the crawl left at 12:37 is still `State.Left` when another loadout dings to 33 at 13:04, and `Tracker.Open` reaches it with no time limit, so `ForgetLoadout` (and the slot-memory line before it) empties its trio and `TrioInference` fills it from the next loadout; bda0ef77 kept its levels only. The re-read box stays open: decision 6 isn't met until a re-run shows 0 units with another trio, race or rank but the re-cut crawls.
- **Comparison re-run after 353f6e52, architect, 11-30** (main's 1f1787f2 and 6f4c06f6's engine, two fresh copies of the database, one salt, units before 11-30): 1,554 units on main, 1,559 here; 8 crawls only on main, 13 only here. 1,489 hashes moved, 1,439 by `seq` alone; by their facts 25 crawls, 2 instances, 2 relevels and 21 hunts. No `stretch` id moved (170 in both, every kill row the same), **but 43 units still carry another trio, race or rank: not met, the re-read box stays open.** My cause of b7cc3579 was wrong: the 10-01 Nagafen's Lair crawl `v-20261001122022` is stored identically by both builds (trio null: the real log has no /who from 11:38 to 13:17, where bd4dc826's test adds one at 11:39, so the test passes and the real case doesn't change). What moved is its neighbour among the instances `TrioInference` fills from: `v-20261002014032` (Nagafen's Lair - Solo 4, 1 kill) is 50, PAL/MNK/SHM, confirmed on main and 40, RNG/BRD/ROG (the 10-01 open-world /who's trio), unconfirmed here, so the 10-01 crawls and their 18 hunts fill back from it. New: the return rule joins East Freeport `v-20260810024843` (level 42, no trio) to `v-20260810031353` (50, PAL/MNK/SHM) 25 minutes later, another loadout, so three 08-10 hunts move PAL/MNK/ENC -> PAL/MNK/SHM; and Clan Crushbone `v-20260930184846` ends at 26 here, 17 on main.
- **Comparison re-run after the three fixes, engineer, 11-30** (main's 1f1787f2 and this branch, two copies of the database, one salt, units before 11-30): 1,554 units on main, 1,561 here; 5 crawls only on main, 12 only here (the return rule's re-cuts). 1,486 hashes moved, 1,481 by `seq` alone; by their facts 3 crawls and 2 relevels, no hunt. **0 units with another trio, race or rank; 0 of 170 `stretch` ids differ.** Causes: (1) `v-20261002014032`: a Quit crawl was closed at its zone line, so the /who at 01:48 (4 minutes on) no longer reached it and it kept the 10-01 open world's 40 RNG/BRD/ROG; now it stays Left, not returnable, for the 10 minutes' readers (test `AWhoFourMinutesAfterQuittingACrawlNamesTheCrawlsLoadout`, the real lines, no invented /who). (2) The return rule's loadout clause: `EndTheReturn` (test `ALevelThatJumpsAfterComingBackMakesTheReturnANewVisit`, real 08-10 lines). (3) Clan Crushbone: left at 19:57 at 17, `FreezeLevels` ran at the 27 ding after a /who set 26; now frozen when the first later /who or swap finds it past its 10 minutes (test `ACrawlLeftAndNeverReturnedToEndsAtTheLevelItWasLeftAt`).
- **Architect, review of eff61d65..631bad0c, 11-30: changes asked; the re-read box stays open.** The three tests would fail without their fixes and the counts above read honest, but the engine must change again, so the comparison runs once more after it. `tools\check.ps1` stops at "nothing private": the six real /who lines (538, 553, 575, 579, 597, 610 of `OpenWorldVisitsTests.cs`) carry the guild and another player's name and guild. `RereadGuardTests.WhatTheTrackerReadsChangesOnlyWithItsVersion` fails (the tracker's hash moved; main has taken 26 for log-moved-aside, so this branch is 27 after merging main). The loadout clause is held only after a return: a level jump or swap read while out (`State.Left`) doesn't stop `OnZone` joining the return. `ApplyWho` freezes a Left crawl past 10 minutes on any /who, the same loadout's too, so a return within 30 minutes then loses its dings.
- **Designer, final look, 11-30 (shots3 and shots2, the diff since 3a69ea35, no render): changes asked.** Fixed and read right: "LAST VISITS", the Visits note's "or in the zone", the Unknown zone row and its search, Home's `Normal Plane of Hate (open world)` with no amber chip (the engine nulls the place for the open world, live and finished), the Left card's "+1% of 50's bar after it, kept for 51" and Visits' "0.31 +1% bar · 1.2 to ding". **Must fix:** `overlay-open-world-left.png`, the SESSION lines read "1 CRAWL · CASTLE OF MISTMOORE · 8.0 levels/h in crawls · 7.3 with resets" where 8.0 is the open-world visit's own rate (LAST VISITS 20:45): the session counts an open-world visit as a crawl and drops "(open world)", against "keeps counting crawls" above. Leave open-world visits out of `SessionStats.CurrentSession`'s crawls, and with no crawl in the session hide the two SESSION lines. **Should fix:** (1) the same shot's open-world row in LAST VISITS has no bar left (label 215 of the row): keep the bar column at least 40 px on every row and cut the name to what's left (`Castle of Mis… (open world)`), rule 26. (2) "next 7 min · ≈4.7 h to 50" at 50 is the shot's, not the code's: the preview's `NextLevelMinutes = 7` and the base snapshot's Journey (WAR/DRU/BRD at 27, Home's 4.7 h) stay when `OpenWorldLeft` sets Level 50; live at 50 is farming (no next-level minutes) and the relevel ended at the ding. Clear both in the shot, and build its session and recent rows from the Hate loadout, not Relevel 13's. In `main-crawls.png` the Unknown zone row's 3.4 Lv/h is the copied crawl's (0.20 in 12 min is about 1.0): set its rate. (3) The release note's return line leaves out the loadout clause: add "or swapped characters".
- **Fixes after 5e47b7d7 and 9b26ff70, engineer, 11-30:** (1) the six real /who lines in `OpenWorldVisitsTests` carry stand-in names and guilds (the gate's "nothing private"). (2) Main merged: the tracker is version 27 (main took 26), `RereadGuardTests`' `TrackerHash` set to the engine as it is now. (3) The loadout clause holds while out: `EndTheReturn` also marks the crawl left (`State.Left`) as not returnable, so a level jump or swap read while out makes the stay since a visit of its own (tests `AWhoWhileOutThatShowsAnotherLevelEndsTheRightToReturn`, `ALevelThatJumpsWhileOutEndsTheRightToReturn`; a swap goes through the same call, with no test of its own: swaps come from the loadout files, which the log fixtures don't have). (4) `ApplyWho` freezes a crawl left over 10 minutes only when the /who shows another level or trio than the loadout on; the same loadout's /who leaves the return open (`ASameLoadoutWhoPastTenMinutesLeavesTheReturnOpen`). (5) The architect's two should-fixes are not in the text of 5e47b7d7 (it holds the must-fixes only); I took the one that sits in the same family, the debt of 976d2e68: a ding outside a crawl left over 10 minutes ago froze its end, and a return within 30 minutes kept that end. The return now unfreezes it (`ADingOutsideACrawlLeftOverTenMinutesAgoDoesntLoseTheDingsAfterAReturn`); the other, if any, is still to name. (6) Designer: `SessionStats.CurrentSession` skips open-world visits (`AnOpenWorldVisitIsNoPartOfTheSessionsCrawls`), and the overlay hides its two SESSION lines when the session has no crawl. LAST VISITS rows with "(open world)" give the bar column 48 px (40 and its margin) and cut the name before the tag. The preview at 50 clears `NextLevelMinutes` and `Journey`, has no session, takes the Hate visit and earlier rows at 46 to 49, and the Unknown zone row has 1.0 levels/h. The release note's return line says "swapped characters". Shots re-rendered: `overlay-open-world-left.png`, `main-crawls.png` (shots3). The comparison against main is not run: the architect runs it next.
- architect: review of 976d2e68..43450713 (11-30), one must fix, the re-read box ticked. **Comparison** (main's a4f9e980 and this branch's engine, two fresh copies of one database, one fixed salt, units before 11-30): 1,554 units on main, 1,562 here; 5 crawls only on main, 13 only here (the return rule's re-cuts). 1,486 hashes moved, 1,481 by `seq` alone; by their facts 3 crawls and 2 relevels. **0 units with another trio, race or rank; 0 of 170 `stretch` ids differ:** decision 6 is met. v-20261129204336 is 47->49 with 152 kills, `o-20261129212526` Plane of Hate (open world) 49->50 with 26. Both should-fixes of 5e47b7d7 are covered: the loadout clause read while out (`EndTheReturn` marks `State.Left`) and the same-loadout /who past 10 minutes (`ApplyWho`); 72a34c45 also pays the `OnLevel` freeze debt, whose line is gone. The merge's debt.md, queue.md and tracker 27 / `TrackerHash` read right. **Must fix:** the release note promises "swapped characters" and no test proves a swap read while out: tests can queue one (`LoginSwapTests.RunBoth`, `e.Queue(row, new LoadoutSwapped(t, slot))`). Add `ASwapWhileOutEndsTheRightToReturn` to `OpenWorldVisitsTests` (`EastFreeportLeft` with a swap to another slot at 02:55, not within 2 minutes of a login: two East Freeport visits, the first ending at 42). Test only; the comparison holds. **Should fix:** `Visit.Removed` (Records.cs) is now also set by `EndTheReturn` for another loadout read while out, but its summary says the game removed you: say "can't be returned to: removed by the game (a Quit), or another loadout read while out", or rename it while unshipped. Debt, not this branch: a /who of another trio at the same level while out doesn't end the return (no case in the user's history).
- **Engineer, after the architect (11-30):** `ASwapWhileOutEndsTheRightToReturn` added (fails with the `EndTheReturn` call on the swap path commented out, passes with it); `Visit.Removed`'s summary reworded.
- designer: final look at c650a2d4 (11-30), changes asked. **Must fix:** the render (shots4, `--snapshot` on a copy of the database) wrote `overlay-open-world.png` and then spun one core at 100% for over three minutes on `overlay-open-world-left`, with no `main-*.png` or `welcome-*.png`; I ended it. Cause: `CutBeforeTag` in OverlayWindow.xaml.cs never gets shorter once it has added "…": `name[..^1]` removes the "…" it added, `TrimEnd` finds nothing more, and it adds "…" back, so any open-world name too wide for 149 px loops forever. Live this freezes the overlay, and with it the app, on the first open-world visit with a long name in LAST VISITS. Fix: cut from the bare name and add "…" once (`string bare = label; while (bare.Length > 1 && Width(bare.TrimEnd() + "…" + tag) > maxPx) bare = bare[..^1];`, then `bare.TrimEnd() + "…" + tag` only when it was cut), and a test that a long name returns, cut, with " (open world)" whole. Then re-render. Not seen, because of that: `overlay-open-world-left.png` (no SESSION lines, no "next 7 min" or journey at 50, the 40 px bar with `Castle of Mis… (open world)`) and `main-crawls.png` (the Unknown zone row; its shot data now sets `levelsPerHour: 1.0`, which reads right). Read right: the release note's return line says "swapped characters".
- architect: review of e3315720..f17a9f6d (11-30), nothing to fix; read only, no build or render (the designer's re-render is the proof of the overlay). `ASwapWhileOutEndsTheRightToReturn` queues a `LoadoutSwapped` to slot 4 at 02:55:17 into `EastFreeportLeft` with no login near it and holds two East Freeport visits, the first ending at 42: the must-fix of 43450713 is met. `Visit.Removed`'s summary now says both causes. `LabelFit.CutBeforeTag` always ends: each pass shortens the bare name by at least one character and stops at one, and "…" is added once, after the loop. Its tests pin the exact cut (`Castle of Mis… (open world)`, the cut on a space, a name that fits whole) and `ATagWiderThanTheRoomStillEnds` is the case the old loop hung on. The overlay passes the bare name: `Zone(..., v.OpenWorld)` with no `maxName`, so no "…" yet, and `place[..^Tag.Length]` strips the tag before `MakeRow`. Left as is: an empty name would throw at `name[..1]` in `LabelFit`, unreachable here (the label starts with "HH:mm ").
- designer: re-check at f17a9f6d (11-30), nothing to fix. Rendered with `--snapshot` on a copy of the database (shots5): the render now passes `overlay-open-world-left` and writes every `main-*.png`, so the loop is gone. `overlay-open-world-left.png`: no SESSION lines; at 50 no "next … min" and no journey; the open-world row in LAST VISITS reads `Plane of… (open world)`, cut on a space with the tag whole, beside a bar of about 80 px. `main-crawls.png`: the Unknown zone row reads 47→47, 0.20, 1.0 Lv/h. **Should fix, the shot's data only (not the code):** in `overlay-open-world-left.png` the four earlier LAST VISITS rows are still Relevel 13's (Kedge Keep D0 and Castle of Mistmoore at 6.9 to 11.8, with only their levels set to 46 to 49), and the Hate row borrows the Kedge row's 22:45; the note "No usual here yet: 6 of 3 earlier visits within 2 levels of 49" takes the base pace's 6 runs with the verdict forced to "none". Build those rows from the Hate loadout's real visits (Plane of Hate 23:55) and give the pace a count under 3, so the shot shows a state the app can reach.
