# Each class keeps its own XP; a trio's bar is its lowest

**Why:** On 12-04 the game showed 99% at 50 on SHD/WIZ/ENC and Home said "barely in". XP is earned per character at
every level, and the game's one bar shows the lowest of the trio's three. The engine keeps one number for the whole
character below the cap and counts the cap's bar per trio from that trio's own ding, so a swap or a trio that never
dinged together reads wrong everywhere it's shown. After: every class carries its own place, and a trio shows its lowest.
**Players:** everyone who swaps classes or loadouts; worst for reincarnation levelers mixing trios, and at the cap.

The 12-04 case, corrected by the user: SHM was swapped for ENC the night before and no /who followed, so the app
credited SHD/SHM/WIZ with the 17:04-17:15 visits. Its log clues: a "classes" loadout row at 02:33, 8 minutes before
the swap to slot 2 (so slot 2's old memory was carried), and the visits cast ENC's Tashani and Shiftless Deeds 3 times each.

## What the player sees
The designer's, 12-04, from decision 5's `TrioNow`. Home's "XP bar" is the place in the level: the big
"30.40 / 50" and the strip's white mark below the cap, "Level 50's bar: 77% full" with its strip at the cap, and the
overlay's level row. Each shows the trio's lowest class, as the game's own XP bar does.

**Today:** one number for the whole character. On 12-04 Home said SHD/SHM/WIZ "barely in" while the game showed 99%.
**After:** the number is the lowest of the trio on, marked "≈" while it's an estimate, and a trio Pathfinder can't
name shows no number and asks for a /who, with the XP it is holding.

![Home's hero in the four new states](per-character-xp/states.png)

*A static sketch in the app's own CSS (headless Edge): each card reuses today's hero; only the words and the ≈ are new.*

**`sure`: as today, no new words.** The number is the trio's lowest class. A Reward Chest's own "≈" stays as it is
(its title still says the next ding gives the chest's size). Nothing says "exact": a line that only says all is well
is noise.

**`bestEffort`: the same number with "≈", and what makes it exact.**
- Below the cap, Where to level (the beta) and the public hero: "≈" before the big number, in the chest's style
  (16 px, `--faint`), and under it a `dim` 12 px line with an (i):
  - `Settles`: **"exact after a /who"**
  - not `Settles`, `From` = `who`: **"exact at your next ding"**
  - not `Settles`, `From` = `carried` or `slot`: **"exact after a /who and your next ding"**
  - The strip's white mark: its title gains the "≈" ("≈ level 30.4"), as the chest's does.
- At the cap, `capFillLine`: the head reads "Level 50's bar: **≈ 77% full**" (the `estimated` ≈ it already has) and
  the same words follow in brackets, where `floorNote` sits: "(exact after a /who (i))" / "(exact when the bar is
  full (i))" / "(exact after a /who, and when the bar is full (i))". A full bar: "Level 50's bar is **full** (exact
  after a /who (i))", since the game's sign of a full bar is certain and only the trio isn't. When `floor` is true,
  its "at least … (your log began after this trio reached 50)" is shown and these words are not: one bracket, never two.
- The farming chip "+12% of 50's bar" takes its "≈" when the trio is best effort as well as for a chest.
- The (i), new `INFO.trioPlace`, one sentence of why, by `From`:
  - `carried`: "You've been in a starting city since your last /who, where classes can be swapped, so Pathfinder
    counts this for the trio it last saw."
  - `slot`: "You swapped to loadout 2: Pathfinder counts its classes from that loadout's last /who."
  - `who`: "Part of it was earned before Pathfinder could name your trio, or before your log began."
  - then, always: "Each class keeps its own XP, and the bar is the lowest of the three, as the game's is."
- The words need one fact from the engine beyond decision 5: `Settles` is true only when a /who now makes the whole
  place sure. When an older part still rests on a carried trio or a seed, `Settles` is false and the line names the
  ding (or, at the cap, the full bar). Rule 2: the line never promises a /who fixes what it can't.

**`unknown`: no number, the /who card, and what is held.**
- Below the cap, Home opens today's /who cards (`swappedHero`, `loadoutHero`), now on `TrioNow.State` = `unknown`
  rather than on `State.Loadout`. A class change keeps "Classes changed · Type /who in game" through every swap that
  follows until a /who, and its line names the loadout the class was changed on: "You changed a class on loadout 2.
  One /who names the new trio, and Pathfinder remembers it from then on." The level on the right stays when the log
  has it ("30 / 50", "classes not known yet"); no fraction.
- At the cap, the farming hero: "Classes not known yet" (a class change) or "Loadout not known yet" as today, with
  today's line for a class change or a new loadout; for a level that jumped or a log that started with no /who, the
  line is "Type /who in game and Home follows your trio." `capFillLine` draws no bar and no plan sentence (they would
  name "this trio"), and `capStrip` draws nothing.
- New, under that line, when `Held` is 0.5 or more (`muted`, 12.5 px): **"7% of level 50's bar earned so far counts
  once a /who names your trio, if you type it before you next enter a starting city."** The level is `HeldLevel`;
  under 1% reads "under 1%"; nothing held, no line (a zero would read as a fact). The second half is the only cost,
  and the user's rule: XP from a stay that ends with no /who goes to no class.
- The overlay's level row: the level when known, an empty bar, and "% after a /who" where today it says "% after the
  next ding" (that stays for a sure trio whose /who gave a level and no place). A best-effort trio's "next N min"
  takes the "≈" its chest already does (`LevelEstimated`).

**Elsewhere the spec's Readers reach:** History's relevels, the forecast and Ask's start take the place through
`TrackerService.Level`, and Plan's leveling board shows a class's whole level (`ClassPlace`): their words don't
change, only their numbers, so a class out of the trio on shows its own level. No new screen.

**Who plays:** the regular who swaps is the 12-04 case (unknown, then sure and full). New, log just turned on: the log's
start is `unknown`, so the first screen asks for a /who, as `nolevel` does today, and holds that first stay's XP. New
to the app, old to the game: a class with no ding in the log has no place, never 0. At 150% the right column's line
is 18 characters, under the big number's width. Waiting (a re-read): the page keeps what was there, faded, as today.

## Done when
- [x] A swap to a lower class drops the trio's place to that class's - `SwappingInALowerClassDropsTheTriosBarToThatClass` (30.40 now, 30.20 wanted)
- [x] Swapping back restores the old trio's place; no class loses XP while out - `SwappingBackRestoresTheOldTriosBarAndNoClassEverLosesXp` (30.50 now)
- [x] A trio that never dinged together starts at its lowest member's own XP - `ATrioThatNeverDingedTogetherStartsAtItsLowestMembersOwnXp` (30.70 now)
- [x] XP between two /who's reaches the classes both name - `XpBetweenTwoWhosReachesTheClassesBothNamed` (no per-class place now)
- [x] At the cap a trio's bar is its lowest class's, each from its own ding (12-04) - `AtTheCapATriosBarIsItsLowestClassFromThatClassesOwnDing` (10, a floor, now)
- [x] The AA cap line leaves the kill's XP in the level - `AnAaCapLineLeavesTheKillsXpInTheLevel` (a guard: passes now)
- [x] An upgrade carries stored state over as the architect decides - `HistoryKeptTests.AnOlderCheckpointWithNoLogLeftSeedsTheTrioOnNeverSure`
- [x] docs/pace.md ("The bar at the cap", leveling) and docs/engineering.md state the rule - read in review
- [x] Below the cap, a best-effort trio's number has "≈" and "exact after a /who" with its (i) - seen in main-home-best-effort.png
- [x] At the cap, "Level 50's bar: ≈ 77% full (exact after a /who (i))" - seen in main-home-cap-best-effort.png
- [x] At the cap, unknown: "Classes not known yet", no bar or strip, and the held line with level 50 - seen in main-home-cap-unknown.png
- [x] Below the cap, unknown: the "Classes changed" card with the held line - seen in main-home-unknown.png
- [x] A sure trio's number has no "≈" and no new line - seen in main-home.png
- [x] The overlay with an unknown trio reads "% after a /who" - seen in overlay-unknown.png
- [x] The (i) reads its `From` sentence - seen in main-home-best-effort-info.png
- [x] Each of these shots is a made-up state added to DevSnapshots.cs, so a review renders them without a log that has them

## Edge cases
- **Trio not known** (a swap with no /who, the 12-04 case): the XP since the last sure sighting can't be pinned to the
  classes outside both trios. Options, the architect's: (a) credit the last known trio (today: SHM got ENC's kills);
  (b) hold it unassigned until a /who names the trio, then credit that trio; (c) credit the trio the spells say
  (`TrioInference`, already read per visit), else (b). Recommended: (c), it would have caught 12-04 with nothing
  new on screen. A held amount Home shows ("run /who") would be new words: a question for the user, not this branch.
- **Classes at different levels in one trio:** the XP line's percent is the lowest-level class's bar; only the
  class(es) at that level gain it (characters-level-not-trios). Others stay where they are.
- **Nothing yet / play the log never saw:** a class with no ding in the log has no place (null), not 0. A trio with
  one such class has no place, as today with `LevelPositionKnown` false.
- **A ding:** moves only the classes that dinged (the trio's lowest) to the next level at 0.
- **A reincarnation:** that class goes to level 1 at 0; its cap bar is lost (`CapBank.LostAt`), the others keep theirs.
- **At the cap:** each class's bar is kept toward the next cap (cap-bar-kept), at most 100. A chest at the cap
  counts to every class in the trio that opened it.
- **AA cap line:** from 12-03 it came before every XP line, through a whole relevel from 1 to 50 that dinged every
  level: it means the AA share is lost, not the level's XP. Nothing to parse for levels.
- **Old versions / re-sends:** shared numbers (`T5`, rates) don't change; only the place in the level and the cap bar.
- **Starting and stopping:** per-class places live in `EngineState` and survive a restart like the one number did.

## Readers
- **A class's place in its level:** owner `Tracker.ClassPlace` (new; a stub now). The trio's place is
  `Tracker.PlaceInLevel`, the lowest of its three. Readers of `PlaceInLevel`: `TrackerService.Level` (relevels'
  `Journey.Place`, the forecast, the leveling list), `TrackerService.Route` (`startPercent`), `TrackerService.Snapshots`,
  `NowPage` in `TrackerService.Queries`, `OnReward`'s `BarStart` and `OnLevel`'s reward remainder in `Tracker`.
- **The cap's bar:** owner `CapFills.Bar` (and `Since`, `Kept`), the lowest class's from its own ding. Readers:
  Home's `CapFillNow` (`HomeNow.CapFill`), the leveling board (`LevelingBoardFor`), `CapRoutes.Leg`/`Relevel`,
  `Tracker.CapChest`, Campaign's runs (`CapFills.For`, no bar). Each keeps reading the owner; a reader that keys by
  trio itself (`CapChest`'s `TrioKey` filter) moves to the owner.

## Not doing
- Showing the AA cap state or a held amount: an Inbox idea for docs/queue.md, not this branch.
- Changing what's shared or the community numbers.

## Where
- `src/EqlPathfinder.Engine/Tracking/EngineState.cs`: `KillPercentInLevel` becomes per class; `CurrentVersion`
- `src/EqlPathfinder.Engine/Tracking/Tracker.cs`: `OnExperience`, `OnLevel`, `OnWho`, `ForgetLevelPosition`, `PlaceInLevel`, `ClassPlace`, `CapChest`
- `src/EqlPathfinder.Engine/Analysis/CapFill.cs`: `CapFills.Bar`, `Since`, `Kept`
- `src/EqlPathfinder.Engine/Analysis/TrioInference.cs`: if the architect picks (c)
- `tests/EqlPathfinder.Engine.Tests/PerCharacterXpTests.cs`

## For the architect (its "Decisions" go below this)
(1) the shape of per-class state in `EngineState`; (2) the upgrade: bump `CurrentVersion` and
reread the logs, so every class's place is rebuilt from history (exact, one long read: the log is ~8M lines), or seed
the trio on now from the one stored number and leave the others unknown until their next ding (fast, blind for
classes out of the trio); qa recommends the reread; (3) "Trio not known" above.

## Decisions
The architect's, 12-04, on the user's three answers of that day:
- The AA pool and the level bar are independent: the AA cap line never touches level XP.
- The 99% was the XP bar.
- A class's XP is best effort. A ding, or a full bar at the cap, sets it for certain and replaces the sum. A trio
  changes only in a starting city or the newbie zone outside it, so a /who names the trio back to the last such
  zone. This replaces qa's options (a), (b) and (c): the spells are not used.

**0. The 12-04 log fits "the bar is the lowest of three".** Since ENC's ding to 50 the log holds 68 XP lines with a
percent, 91.75% of a bar in all (14.23% before the Plane of Fear crawl, 77.52% inside it), then 20 XP lines with no
`(x%)`: the game's sign of a full bar at the cap (docs/log-formats.md), the user's "max XP reached". The chest that
dinged ENC spilled about a tenth of a bar on top, so the bar filled about half an hour into that crawl, some 20
minutes before this spec was written. qa's 14% is the sum before that crawl. SHD and WIZ dinged on 11-30 and had at
least 12.6% more, so ENC was the lowest and the last to fill. So a line's `(x%)` is a share of the level's bar at the
cap as below it, the chest counts, and the cap's bar ends in lines with no percent where a level ends in a ding.

**1. Swap zones and segments.** `SwapZones` (new, one list in `Tracking/`, names as the zone line writes them, a
test holds the list; the list is under "Questions" below). A segment is the play between two entries into a swap
zone. A new one starts at "You have entered" a swap zone, at a loadout row wherever it is stamped (23 of the 53 rows
on the user's PC are stamped in dungeons), at a level that jumps, and at the log's first line. Every zoning writes
its line, so the boundaries are in the log; play with logging off shows only as a level that jumps.
`EngineState.Segment`: `{ Id, From, Trio, Known, Base, Steps }`. `Base` is every class's place when it began;
`Steps` is what was read since, in order and merged: XP (a percent), a ding (a level), a full bar. `Known`:
- `who`: a /who or a three-class reincarnation inside the segment.
- `carried`: the trio of the segment before; nothing said it changed in the swap zone.
- `slot`: a swap row to a slot whose last /who named a trio.
- `unknown`: no trio. A class-change row leaves it so for that stay and after, whatever slot is swapped to next,
  until a /who (12-04: the class change came 8 minutes before the swap, and the slot's old trio was believed). Also
  a slot no /who has named, a level that jumps, the log's start.
A /who or burst in a segment that isn't yet `who` sets `Trio` and `who` and credits again: every class goes back to
`Base`, the `Steps` are applied for that trio, then the /who's own rule (decision 2) runs, and `Steps` empties.
In a segment already `who`, nothing moves: another trio counts from that /who on (the list missed a zone, as in
qa's tests). An entry into a swap zone closes the segment: places become the next `Base`, `who` and `slot` become
`carried`, `unknown` stays. A log that starts mid-segment is `unknown`
until its first /who, which names it back to the first line.

**2. Per-class state: `EngineState.ClassXp`,** by class abbreviation, `{ int Level; double? Percent; bool Sure }`.
`Percent` is in percent of its level's bar since its own ding; null means the level is known and the place isn't; no
entry means the log never saw the class. One place each in `Tracker`:
- *XP step:* each class of the trio at the trio's level (`State.Level`, the lowest) with a `Percent` gains it; a
  class above gains nothing. In a segment not `who`, `Sure` goes false. With no trio the step waits in `Steps`.
- *Ding step to L:* the trio's classes below L, or with no entry, become `{L, 0}`, `Sure` when the segment is `who`.
- *Full step* (an XP line with no percent at the cap of its day): every class of the trio becomes `{cap, 100}`,
  `Sure` when the segment is `who`. A ding and a full bar replace the sum; they are sure once a /who names the trio.
- *A /who (trio T, level L):* L is the lowest class's level. A class of T with no entry or a lower level becomes
  `{L, null}`; one above L keeps its entry, unless none of the three is then at L (stale: all become `{L, null}`).
- *A reincarnation line:* that class becomes `{1, 0}`, sure.
- `Tracker.TrioPlace(classes)` is the one formula: the lowest level among them, the lowest `Percent` at it, null
  when a class there has none, sure when each class at it is. `PlaceInLevel` is `TrioPlace` of the trio on (null
  while `unknown`) with the open chests as today; `ClassPlace` reads the entry. `LevelPlace` gains `Sure` and `Full`.
  A chest no ding sized counts only for the trio that opened it, and closes at a new segment as
  `ForgetLevelPosition` does today. `KillPercentInLevel` and `LevelPositionKnown` stay only to read old checkpoints.

**3. The upgrade: read the logs again, and seed where that can't replace the store.** `CurrentVersion` 30, the
release note `reread: true`, `RereadGuardTests` moved with it (rule 6). Where the logs no longer hold everything
(`LogCoverage`) the store is kept, so a kept state with no `ClassXp` is seeded once, in one method: each class of
the trio on gets `{Level, KillPercentInLevel}` with `LevelPositionKnown`, else `{Level, null}`, never sure; every
other class waits for its next ding or /who.

**4. The cap's bar is per class (`CapFills`).** `Bar(rows, trioKey, dings)` keeps its shape. For each class of the
trio: the rows whose trio holds it and that it hasn't lost, from its own latest ding (the newest "ding" row or done
journey among trios that hold it), summed, at most 100; a kept row marked full makes it 100. The trio's bar is the
lowest; `Floor` is true when the class that sets it has no ding and no full bar in the log; `Since` is that class's
rows, so the strip adds up to the bar. `dings` becomes the done journeys' (trio, end). Lost is per class: `CapBank`
gets the per-class answer beside `LostAt` and stays the one owner. `Tracker.CapChest` takes the same per-class rule
in place of its `TrioKey` filter. Two facts are stored for it: `Visit.Segment` (the segment a visit began in) and
`Visit.CapFullAt` (its first XP line with no percent at the cap), and the state keeps each segment's trio once a
/who names it (`SegmentTrios`). For the pages a visit with no /who of its own takes its segment's trio
(`TrioInference.Attribute`, beside `FillUnmet`); what is sent keeps its answer until the user says (question 2).

**5. One state for the designer: `TrioNow`, built once in `TrackerService` from the open segment (rule 12).**

| `State` | What it means | Bar and place |
|---|---|---|
| `sure` | A /who or reincarnation named the trio in this segment, and each class that sets the bar has its ding or full bar, and all its XP since, in segments so named | A fact |
| `bestEffort` | There is a trio, but part of the count rests on one carried or remembered, on a seed, or on a ding the log didn't see | Shown as about; `Settles` says a /who now makes this segment's part sure |
| `unknown` | No trio in this segment | None. `Held`: the percent of a bar read in this segment that no class has yet, at `HeldLevel`; a /who gives it |

With it: `Trio`, `From` (`who`, `carried`, `slot`), and `Full` on a bar. XP held in a segment that ends with no
/who goes to no class and is not shown. Home's `CapFillNow` reads `TrioNow` and stops testing `State.Loadout` itself.

**6. Readers.** Home: `TrioNow`, `CapFills.Bar`, `PlaceInLevel`. Relevels and the forecast: `PlaceInLevel` through
`TrackerService.Level`, as now. Campaign: `CapFills.For`, no bar, unchanged. The leveling list: `ClassPlace` for a
class and `TrioPlace` for a trio, so a class out of the trio on has its place. None works a lowest out itself.

**7. The table.** Stored: two fields on a visit (code-map recipe 7) and the state's members; the re-read fills
them. Sent: nothing new and no field changes; a re-read may correct a reward's `BarStart`, and that unit re-sends
as any correction does. Others: older apps and the NAS job read nothing of this (`job: false`). Limits: one
re-read per copy; `Steps` is merged, so a segment holds a few entries per level. Taking it back: a later version
reads the logs again; nothing sent needs undoing.

**8. This replaces two lines above:** "A held amount Home shows … not this branch" and "Not doing: … a held amount".
The designer designs the screen from decision 5's table. docs/pace.md gets the user's three rules and decision 0's
reading of the cap's bar; docs/engineering.md the segment rule.

**12-04 by these rules.** The class change and the swap were both in New Sebilis Expedition, so the trio is
`unknown` from there (Home says so, where it said SHD/SHM/WIZ). The two short visits before Paineel (7% of a bar)
end at a swap zone with no /who: no class gets them. The /who in Paineel names SHD/WIZ/ENC, the Fear crawl's own
/who names its segment, and the first line with no percent sets all three full and sure. The 99% is that full bar;
the segment rule doesn't explain it and doesn't need to.

**Questions for the user**
1. The swap zones. The log can't confirm the list: loadout rows are stamped in Kedge Keep, Befallen and the Plane
   of Hate as often as in New Sebilis Expedition (the game seems to rewrite its file at login). Best list, names
   as the log writes them, seen in the log: New Sebilis Expedition; North Qeynos, Surefall Glade, East, West and
   North Freeport, Oggok, Paineel, Neriak - Foreign Quarter, Neriak - Commons, Northern Felwithe; and outside them
   Qeynos Hills, Everfrost Peaks, East Commonlands, The Northern Desert of Ro, Misty Thicket, Toxxulia Forest,
   Nektulos Forest, Innothule Swamp, The Feerrott, Butcherblock Mountains, The Greater Faydark, The Steamfont
   Mountains. Not yet seen, names to check against the game's files: South Qeynos, Halas, Rivervale, Erudin,
   Neriak - Third Gate, Grobb, North and South Kaladim, Southern Felwithe, Ak'Anon, East and West Cabilis, Field of
   Bone. A zone too many only shortens how far a /who reaches back; a zone missing lets it reach too far.
   *Answered in part (the user, 12-04):* New Sebilis Expedition is a swap zone ("That's Iksar starting city"), so it
   stays on the list. Nektropos Castle is not one, and stays off it. Trios are swapped only in a starting city or the
   newbie zone right outside one. The rest of the list is the engineer's to check against the game's files.
2. Should the trio that is sent with a visit follow the segment rule too? Recommended: yes, in its own branch, since
   it corrects what the pool is told; this branch changes the pages only. *Answered (the user, 12-04):* out of scope
   here; it gets its own branch later.
3. Was the 99% seen late in the Plane of Fear crawl or after it? The log says the bar was full from then.

**Tests these need, failing first.** qa's six stand as written (their /who's change the trio inside one segment,
the "list missed a zone" case). Added to `PerCharacterXpTests` with these decisions:
`AWhoNamesTheTrioBackToTheLastSwapZone`, `AWhoDoesNotReachBackPastASwapZone`,
`AnXpLineWithNoPercentAtTheCapSetsEveryClassOfTheTrioFull`. Still to write, with the members they need:
- The swap-zone list is held by a test, and each start of a segment (a swap zone, a loadout row, a level that
  jumps, the first line) is one case.
- A class change in a swap zone leaves the trio unknown through the swap that follows, until a /who.
- XP in an unknown segment is held and the /who gives it; a segment that ends unnamed gives it to no class.
- A place is sure after a ding in a segment a /who named, and best effort when the trio was carried.
- At the cap: a row marked full fills its trio's classes; a class that reincarnated loses its bar and its two
  trio mates keep theirs; a visit with no /who takes its segment's trio for the pages and stays as sent.
- An older checkpoint seeds the trio on now, never sure, and leaves every other class unknown.
- `TrioNow` for each row of decision 5's table, and Home on 12-04's lines: unknown, then sure and full.

## Status (engineer, part 1, 12-04; cut off at context limit)
Built and committed: `ClassXp.cs` (ClassXp, XpStep, XpSegment, `SwapZones` incl. Nektropos Undercrofts and Lake Nerius, not Nektropos Castle), `Tracker.Xp.cs` (segments, steps, replay at a /who, `TrioPlace`, `ClassPlace`, `TrioState()` = decision 5's TrioNow with Settles and Held), the hooks in `Tracker.cs`, `EngineState` (ClassXp, Segment, SegmentTrios, ClassesUnnamed, `SeedClassXp`, CurrentVersion 30), `Visit.Segment`/`CapFullAt`, per-class `CapFills.Bar/Since` (`CapDing` converts from a bare DateTime), `CapBank.LostClasses`.
Decisions 3 and 4 held against the code: Visit fields need no column; the kept-store path is `ImportCoreAsync`'s `!covered` branch (call `SeedClassXp` there when the stored version is below 30).
Left: `Tracker.CapChest` per class; `TrioInference.Attribute` taking `SegmentTrios`; call `SeedClassXp` in `ImportCoreAsync`; the upgrade test; `RereadGuardTests` (TrackerVersion 30 and the new hash); the release note (`reread: true`); `KillsAtCapTests` line 181 reads the old `KillPercentInLevel` (now unwritten: read `Segment.Steps` or `TrioState().Held`); the SwapZones test; the other tests decision 'Tests these need'; docs/pace.md and docs/engineering.md; the 12-04 check; code-map lines; `dotnet format`; `toolscheck.ps1`.

## Status (engineer, part 1b, 12-04)
Done: `SeedClassXp` called in `ImportCoreAsync`'s kept-store branch below version 30 (test in HistoryKeptTests); `CapChest` per class (`CapChestOfLowest`); `TrioInference.Attribute` takes `SegmentTrios` (pages only); `RereadGuardTests` at 30; the 16 red tests fixed (old tests dinged with no /who, so they now start with one); tests for the swap-zone list, segment starts, class change then swap, sure/best effort, the cap bar per class, the segment trio for a visit; pace.md, engineering.md, code-map, release note.
Real log (the user's, through the engine with the stored loadout rows): all 16 classes at level 50. 12-04 18:01: SHD and WIZ 100% (sure only from the full line), ENC about 84% (best effort), full and sure from 18:02.
Left: a test that XP in an unknown segment is held and a /who gives it (a class-change row needs a loadout the test's engine has; write it with a swap row the engine takes as a login); `TrioNow` rows through TrackerService (part 2); DevSnapshots and shots (part 2).

## Reviews
- architect: 12-04, at 98817c5f: one must fix. A Reward Chest's sizing at a ding (`Tracker.OnLevel`'s `at`, the spill) and `BarStart` (`OnReward`) read `KillsPlaceNow()`, null while no trio is named, so a chest in an unknown segment (the log's start, a class change, a level jump) is now sent `Unknown` where main sized it; the /who lines added to `TrackerTests.CrawlRewardIsSizedAtTheNextDing` and the AtCap/KillsAtCap/ChestInTheLevel helpers hide it. Size from the segment's XP since its own ding when no trio is named, and take those /who lines back out. Fixed here: `TrioNow.Held` summed XP from before a ding in the same unknown stay (tests `AnUnknownTrioHoldsOnlyTheXpSinceItsLastDing`, `UnderHalfAPercentHeldIsNothingToShow`).
  - fixed (engineer, 12-04): with no trio named, the chest's share, spill and `BarStart` size from the segment's XP since its own ding (`Tracker.LowestOrSegment`); the /who lines added before the first ding are out of the five tests and helpers they hid it in; `TrackerTests.ChestWithNoWhoInTheLogIsSharedSizedNotUnknown` guards the shared row. `WhoRule` makes a just-reincarnated class `{L, 0, not sure}`, `TrioStateCore` and `ActiveTrio` no longer create a segment, and `LostClasses` follows `LostAt`.
  - architect, 12-04, second look at 24b76faa: one must fix. `Tracker.LowestOrSegment` sums only the current segment, and `EnterSwapZone` starts a fresh unknown one with no steps, so for a player who never types /who, passing through a swap zone (a newbie zone, a starting city, New Sebilis Expedition) between a ding and the next chest's ding drops the XP before it: `BarStart` reads low and the shared `Share` (100 minus it) is sent too large, where main summed since the ding. Carry the XP and chests since the ding across a swap-zone entry into the next unknown segment (for sizing only, not for the /who replay), with a test: ding, kills, swap-zone entry, kills, chest, ding. Should: the spill a ding leaves (the "ding" step's Percent) is the known trio's `Chest` but `LowestOrSegment` skips it; start its `Chest` from it. The /who lines are back out of all five places (they match main); `WhoRule`, the read-only `TrioStateCore` and `LostClasses` are sound.
    - fixed (engineer, 12-04): a swap-zone entry carries the XP and chests since the ding into the next unknown segment (`XpSegment.Carried`, sizing only: the /who replay still reads only `Steps`), so `ASwapZoneBetweenAKillAndTheChestKeepsTheXpSinceTheDingForSizing` gives the same Share and `BarStart` as the log without the entry; `LowestOrSegment` starts a chest's total from the ding's leftover (`AChestsLeftoverPastADingCountsInTheNextLevelsChestWhileNoTrioIsNamed`).
- designer: 12-04: one must fix, three should fix. Must: while the trio is unknown, Home's Roster still marks the loadout's old trio as on (main-home-unknown.png: SHD, WIZ, ENC gold beside "classes not known yet"; rule 16). Should: the (i)'s title "About right"; the release note leaves out "when the bar is full" and "before you next enter a starting city"; the shot home-farming-classes-changed sends no trioNow, so it draws "Loadout not known yet" with a ≈ bar. Every shot line in Done when is seen.
  - fixed (engineer, 12-04): Home's Roster marks no class on while the trio is unknown (page test `HomesRosterMarksNoClassAsOnWhileTheTrioIsUnknown`); the (i) reads "Why ≈"; the release note has both phrases; the classes-changed shot draws an unknown trio with its held line, and the best-effort shot keeps one trio.

## Status (engineer, part 2 start, 12-04)
Done: the 36 red tests are green (commit ab36973d, suite 2394 passed). Causes: (1) `FillUnmet` gave every visit of a segment the last trio a /who named, so a whole fixture's relevels became one trio: now only a visit begun on an unnamed loadout (`TrioFrom` "unmet") takes the segment's first /who trio, kept in the order the /who gave; (2) a class that just reincarnated and is then shown at level L by a /who starts L at 0 (sure), not unknown (`WhoRule`); (3) the reread guard's hash (version 30 is unreleased, so no bump); the segment-trio test gives its visit `TrioFrom = "unmet"`.
Real log, 12-04 (engine through the user's log and stored loadout rows): the chest at the cap is the crawl's 20% of its kills at completion: the Fear crawl completed at 18:10:42, chest 15.0% of the cap's bar (kills 75.0%), after the bar was already full (first XP line with no percent 18:01:48). ENC read 75.4% at 17:57 and 83.8% at 18:01, SHD/WIZ 100. The 16% gap to the game's 99% is NOT a chest of this crawl (it came 9 minutes after the bar was full); the 17:31 Fear crawl has no completion line in the log (left and re-entered 17:57). A chest of a completed crawl at the cap is added to `CapFills.Bar` through the visit (as before) but NOT to `ClassXp` (an attempt to add it as a "chest" step broke 3 ChestInTheLevel/ChestAtCapPenalty tests that count the old-cap chest in `CapChest`; reverted). Open for the next engineer/user: where ENC's missing ~16% before 18:01 came from (an earlier crawl's chest? XP the log has no percent for?). Final state: all six classes (SHD/WIZ/ENC, MNK/PAL/SHM) at 100, sure.
Left (all of part 2): `TrioNow` rows through TrackerService (`TrioState()` exists in Tracker.Xp.cs; nothing exposes it); Home's XP bar, "Level 50's bar" and the overlay level row in the three states (home.js `capFillLine`, `swappedHero`/`loadoutHero`, `farmingHero`, `INFO.trioPlace`; OverlayRows.LevelRow); the held-XP line; the test that XP in an unknown segment is held and a /who gives it (passes already as `XpInAnUnknownSegmentIsHeld...`); Readers tests; DevSnapshots states and the shots. 7222d681 touched no page (engine, docs, release note only).

## Status (engineer, part 3, 12-04): the chest is a step in each class's XP
**Model.** `Tracker.OnReward` adds a step at the line that completes the crawl: a fifth of the raw XP of the crawl's kills before it (`XpBars.Fifth` below the cap; `XpBars.Reward`'s cap price, kills at their own penalty, at the cap) to `ClassXp.Chest` of every class of the trio at the level. `ClassXp.Percent` stays the kills'; `ClassXp.Shown(atCap)` is the place with the chests in it (held at 95 below the cap, at most 100 at the cap) and is what `TrioPlace`, `ClassPlace` and `PlaceInLevel` read. Kills after the chest add only themselves. A ding sets Percent to 0 and Chest to what the chest that made it leaves past the end: kills plus every chest since the last ding, past 100, in the new level's bar (the cap's bar, at the cap's price, at 50). A full bar clears Chest. `CapChest` and its view-time sum are gone: `PlaceInLevel` has one source. `CapFills.Bar` still sums the visits' rows for the cap card (part 4 decides whether Home reads `ClassXp`); a test holds that a chest at the cap is 60 in both, once each.
**Fix found on the way:** with two open chests, a ding gave only the last one its spill; the first one's remainder was lost. Now the whole overage spills.
**Tests changed (commit says why):** ChestInTheLevel `AChestOpenedAtTheOldCap...` expects 50.60 at the cap itself (the chest is in the class's XP; it said 50.50, the one-number model) and no longer hands `PlaceInLevel` visits; `AChestFromBeforeTheTriosLastDing...` names its /who at 49 (a /who at 50 after a ding to 49 says nothing started over); ChestAtCapPenalty's first-night test feeds the engine its lines. New: `ChestInClassXpTests` (6).
**The 12-04 ENC case, accounted:** ENC read 83.8% at 18:01:29 on lines alone. Plus 8.2% = the chest of the crawl that dinged ENC to 50 at 02:21:51 (kills 82.1 + two open chests 12.3 and 12.7, overage 7.1 of 49's bar, priced in 50's: 8.2 at ENC's penalty). Plus about 7% held in the stretch before Paineel (a swap zone, no /who): no class, by the user's rule. 83.8 + 8.2 + 7 = 99, what the game showed. The 17:31 Fear crawl has no completion line (left and re-entered 17:57): no chest.

## Status (engineer, part 4, 12-04; cut off at context limit)
Built, built clean, NOT yet run through the test suite or `tools\check.ps1`: `TrackerService.TrioNow` (Level.cs), `TrioNow.ClassChanged`, `HomeState.WithTrio` (unknown below the cap = "classes" after a class change, else "newloadout"/"swapped"; `HomeOn` applies it, so Home and Ask's start agree), `reinc.trioNow` in the page data, `LiveSnapshot.TrioNow` (+ `LevelEstimated` for best effort), `OverlayRows.LevelRow(..., trioUnknown)` ("% after a /who"), `CapFillNow` tests `TrioNow.State == "unknown"` not the loadout. home.js: `trioNow/trioBest/trioUnknown/trioExact/trioInfo/heldLine`, `capFillLine` (≈, bracket, one bracket never two), `whereCard` (≈, "exact after ..." and (i)), `farmingHero`, `swappedHero`, `loadoutHero`, the farming chip; `INFO.trioPlace` in core.js. DevSnapshots: shots `home-best-effort`, `home-best-effort-info`, `home-cap-best-effort`, `home-cap-unknown`, `home-unknown` (made-up `reinc.trioNow`), overlay `unknown` and `best-effort`.
Left: look at the shots (render ran once into the scratchpad `out4`; check `main-js-errors.txt`); run the whole suite (HomePageTests' "swapped" test, OwnedFactsAgreeTests, anything that fed no /who and expected a relevel mode may now see "swapped"); the Readers tests (add a fact in `OwnedFactsAgreeTests.Facts` for `reinc.trioNow.state` vs `s:trioNow.state` vs `Tracker.TrioState()`; page tests for the three states through `PageRuns`, `HomeWithTrio` unit tests, `LevelRow` test); tick the page "Done when" boxes; release note re-read; `Settles` already means "a /who alone makes the whole place sure" (`Settled`); code-map lines for `TrackerService.TrioNow`, `HomeState.WithTrio`, home.js helpers; `dotnet format`; `tools\check.ps1`.

## Status (engineer, part 6, 12-04): the shots
Seven pcx shots render in `shots-pcx2` (scratchpad): home-best-effort and its (i) open now draw a real below-cap state (a relevel on now at 30.4, the route answer, `reinc.now`; was the 50-cap farming card), home-unknown, home-cap-best-effort, home-cap-unknown, overlay-unknown, overlay-best-effort. `main-js-errors.txt` has one error: "scrollIntoView of null after shot campaign-combo-clash", i.e. `campaign-combos-cost` (`#campBand` absent): the demo database is all-complete (Plan reads "3 of 3 done", "Build the plan"), so the cost plan draws no band. A Plan snapshot set-up on a changed demo, not this feature's page. DevSnapshots now says which shot an error followed.
