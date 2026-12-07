# A Reward Chest's XP counts in the level as soon as the chest is opened

**Why:** report #50 (0.17.0-beta.1), the user: "I'm actually at 52% into 49 at this point (not 26%). I don't think
we're correctly adding the 20% dungeon crawl XP from the rewards chest." Home said "49.26 / 50" and "≈ 42 min to 50"
while the game's bar was at 52%: the place inside the level counts kill XP only, and a chest's XP waits for the next
ding to size it before it counts anywhere. The app already estimates a chest's XP (a fifth of the crawl's kill XP, in
raw XP, docs/specs/reward-xp-findings.md); the level and the time to the next level just don't read it.
**Players:** everyone leveling who finishes crawls: the regular most, since a finished crawl ends most of their
evenings. The new player whose log can't place them in the level yet sees no change (below).
**Size:** standard, with the designer. Nothing stored, sent or read from the log changes: the estimate is view-time,
as it is today for History's rows and the cap bar.

## What the player sees

**The rule in one line:** from the moment a Reward Chest is opened, the level, the place on the strip and every
time to go count its XP as an estimate, and the level carries "≈" until a ding gives the chest its real size.

Only a number that shows a place *inside* a level gains the mark. Whole levels ("49 / 50", "now 49", "BRD 1→49",
"one run at 49") stay whole and unmarked: the estimate never crosses into the next level (below), so a whole level
never changes because of it. Times to go already start with "≈" on every page, so they keep their words and only
their value moves.

### Home, below the cap (beta: the Where to level card)

```text
Before (report #50, numbers from the report)              After (the chest's 26% made up to match the game's 52%)
Where to level · ...                     49.26 / 50       Where to level · ...                   ≈ 49.52 / 50
Hate D4  to 50 · ≈ 42 min          ≈ 42 min to 50 (i)     Hate D4  to 50 · ≈ 21 min        ≈ 21 min to 50 (i)
About 80 min a level · ...                                About 80 min a level · ...
[strip ........|<- here at 49.26 ............]            [strip ...............|<- here at 49.52 .....]
```

- **The level** (whereCard's `<span class="big">` beside `/ 50`, home.js): gains "≈ " before the number while a chest
  no ding has sized is in it, in the same faint 16px style as the `/ 50` beside it, so the number itself keeps its
  size: `≈ 49.52 / 50`. The span gains a `title`: "Counts ≈ 26% of level 49 from the Reward Chest. The next ding gives
  its real size." (the percent is the engine's, whole). At the next ding the "≈" and the title go.
- **The minutes to the cap** (`≈ 42 min to 50`, the card's hours): same words, smaller value. The first leg's
  `· ≈ 42 min` moves with it, since both are the route's answer from the new place. "About N min a level" is a rate
  and stays.
- **The strip's "you are here" mark** (`.rhere`): moves to the new place; its title reads `≈ level 49.5`.
- **A token run at the end** ("one run at 49", token-run-at-the-end): the words stay. If the chest leaves less of the
  level to go, the route may need fewer runs there, and its `≈` time is the route's answer from the new place.
- Nothing else on the card changes: label, chip, legend, route line and the Ask link are release-1-0's and
  tonight-card's, and keep their words.

The leveling hero off the beta and the first-time card draw a whole level (`act.level`, `lvl`): they gain nothing.
Their "≈ … to go" moves with the place when the engine's hours read it.

### The overlay

```text
Before                                                    After
49 [gold bar 26% ............]  next 42 min · ≈ 3.7 h to 50 on route
                                                          49 [gold bar 52% .......]  next ≈ 21 min · ≈3.3 h to 50 on route
```

The bar fills to the place with the chest in it. The level stays whole ("49"). "next 42 min" gains "≈" while the
chest is unsized ("next ≈ 21 min"), and loses it at the ding. "≈ 3.7 h to 50" keeps its words. Before the log can
place the player in the level, the foot keeps "% after the next ding" and the bar stays empty: a chest can't be
placed on a bar with no start.

### Plan → Leveling's board, Ask, History

- **Plan's board:** the trio on now's hours are Home's hours (one answer), so they shrink with it. Its tiles are whole
  levels: nothing gains a mark.
- **Ask, Where to level:** the route starts from the same place as Home's, so its first leg's hours and its total
  move the same way; its whole-level start ("49 → 50") stays.
- **History, the open relevel:** its hours to go are Home's and move with it. The race chart's "now" point moves to
  the new place; the race card's "now 49" and the row's "→49" are whole and stay. A finished crawl's own row already
  shows its chest XP as an estimate, as today.
- **Up next** (the next relevel) shows no place inside a level: unchanged.

### A chest opened at level 50 (question 3)

**At 50 today:** nothing changes. The cap bar already counts a chest's XP as an estimate: Home's cap card reads
`Level 50's bar: ≈ 64% full` until a ding could size it, and none can at the cap. Ask's cap leg draws that bar and
adds nothing beside it (kunark-rehearsal's `AsksSourcesCardAddsNothingBesideTheCapBar`); this change keeps it so.
Home opens on Farming at the cap (design rule 16), whose level is whole.

**Kunark's first night** (cap 55, a trio at 50 with a kept bar): Home's card is "Leveling now · 50 → 55". Its level
reads the kept bar, chest included, with the same mark: `≈ 50.64 / 55`, and the strip's mark sits at 50.64. At the
first ding to 51, 50's bar is sized and the mark goes: `51.03 / 55`. A trio that stopped at the ding with no kept bar
reads `50 / 55`, as today. A player who doesn't own Kunark stays at 50 and sees the cap bar as today.

### When the estimate would pass the end of the level (question 4)

No ding means the chest was smaller than the estimate: the game dings the moment a bar fills. So the estimate is
held short of the next level: the level reads at most `≈ 49.95 / 50`, never `≈ 50.00` and never the next whole
level, and the times to go count from that held place, with their "≈". Kills that follow still count; while the place
is held, the chest's share gives way to them, so the number stays at `≈ 49.95` until the ding. Where kills alone are
already past .95, the chest adds nothing and the number is the kills' place, without "≈".

### At the ding, when the real size replaces the estimate

The number only goes forward. The ding moves the level to the next whole level and on (`50.04`), past any estimate
the level showed, so the change reads as the ding, not as a correction. The "≈" goes in the same refresh. A chest
whose own XP made the ding sizes the part in the old level; the part that spilled into the new level stays an
estimate, so the new level keeps "≈" (a chest at 48.95 that dings 49 reads `≈ 49.08 / 50`) until the ding after.
A chest that dings the cap is the cap bar's, as above. History's earlier numbers for that level (its hours, the race's splits) are worked out again from the
real size, as they are today; those are past levels, not the number the player is watching.

### States

- **Nothing yet / new, log just turned on:** no place in the level known: the level stays whole and unmarked, the
  overlay says "% after the next ding". A chest changes nothing until the first ding.
- **Too little:** a crawl whose kills gave no XP (a full AA pool logs no `(x%)`): no estimate, no mark.
- **Plenty:** the usual case above. Two chests in one level before a ding: both count, one "≈".
- **Waiting:** the level and minutes keep their last values, faded, as today.
- **Wrong:** nothing stored or sent changes, so no new failure.
- **The window:** "≈ " adds about 14 px beside the level at 16px; the card's head already wraps (`gap: 4px 12px`).

Reused: the faint unit style beside `.big`, the `title` on `.rhere`, `timeWords`. New: nothing but the "≈ " and the
level's title.

## Engine side: who reads the place inside the level

**The owner:** `Tracker.PlaceInLevel()` (Tracking/Tracker.cs, record `LevelPlace`): the kills since the last ding (`State.KillPercentInLevel`)
plus a fifth of the crawl's kill XP for every chest no ding has sized (`XpBars.Fifth`; for a chest that dinged, what is left of the fifth after
its own part, in the next level's bars), held at 95% of the level; kills alone past 95 take no chest and no mark. Null while the log cannot
place the player. `TrackerService.PlaceInLevel()` is the same for pages.

**1. Readers, each with a test (`ChestInTheLevelTests`):**
- Home's level, its race point and the strip's mark: `journeyRaces.now.now.level` is `Journey.ReachedLevel`, which takes the place (`Journey.Place`,
  set on the relevel the loadout plays) over the curve's own reading within the same level; the race also says `levelEstimated`, `chestPercent`.
  `EveryReaderTakesThePlaceItself`. (The curve reads `LevelStart` + the open visit's kills: it forgot kills of an earlier crawl in the level, which is
  why Home said 49.26.)
- Home's minutes, the first leg's hours, Ask's route total and first leg, "one run at N", Up next, Plan's board hours: all the route answer's, built
  from `RouteInputs.StartPercent` (the place's whole percent) where `RouteModel.Step` takes the rest of the first level. The route's `from` stays whole.
  `TheRoutesHoursStartFromThePlaceWithTheChest`. "One run at N" is a stop of the same plan, so it moves with it; its words are token-run-at-the-end's.
- The overlay's bar and minutes: `LiveSnapshot.LevelPercent` and `NextLevelMinutes` read the place; `LevelEstimated` puts "≈" in the foot
  (`TheOverlaysMinutesCountFromThePlaceWithTheChest`, `OverlayRowsTests`).
- Ask's whole-level start and the cap leg: `RouteLevel()` stays a whole level; the cap bar's own estimate is `VisitStats.CapBar` and is not touched.
- History's open relevel: its hours are Home's (the journey's `EtaHours` from the route) and its race "now" point is the same `RaceNow.Level`; the
  rows' "→49" and finished crawls' chest estimates (`VisitStats`, `RewardsOf`) read the visit's own facts and are not the place.
- The curve itself (`Journeys.Curve`, `VisitStats.LevelsGained`), `Visit.LevelsGained` (raw, stored, read by `TrioRelevels.cs:90`) and `SessionStats` are
  about levels a *visit* gained, not the place now: unchanged, and `Visit.LevelsGained` stays the raw stored fact.

**2. Anything stored or sent reads it?** No. The place is worked out at view time from state already kept (`OpenLevelRewards`, the visits' rewards);
no fact, row, message or log line changes and nothing is re-read; the community numbers still count an unsized reward as 0 (debt.md:73).

**Shown without "≈" (and why):** the whole level ("49 / 50", "now 49", "BRD 1→49", "one run at 49", the overlay's "49", Up next, Plan's tiles: whole levels
never move); the cap bar (it carries its own "≈ N% full"); the first-time and off-beta hero and the old hero's `act.level` (whole); the overlay's
percent has no digits, only the bar and the minutes, whose "≈" is the foot's; times to go keep their own "≈".
The card's level, its strip title and the overlay's minutes come from the one owner; `home.js` only formats `level`, `levelEstimated` and
`chestPercent` (the three sources `nw?.level ?? relevel.level ?? r.currentLevel` stay as the fallback for a relevel with no crawl, which has no place).

**Tests:** `LevelOneAnswerTests` compares the whole level; the new tests compare the place itself (two decimals). The ding test:
`JustBeforeEachDingThePlaceIsAtTheEndOfTheLevel` (made-up log, ten levels).

## Done when
- [x] Home's Where to level card shows `≈ 49.52 / 50` (made up) after a chest with no ding since, the "≈" in the faint
  style, the level's title naming the chest - seen in main-home-chest-log.png (from a made-up log: ≈ 49.50)
- [x] The card's `≈ … to 50` and the first leg's `≈ … min` are counted from the place with the chest in it - seen in
  main-home-chest.png
- [x] The strip's mark sits at the place with the chest in it - seen in main-home-chest-log.png (from a made-up log: ≈ 49.50)
- [x] An estimate that would pass the end of the level reads `≈ 49.95 / 50`, never 50 - seen in main-home-chest-held.png
- [x] After the next ding the level has no "≈" - seen in main-home-chest-dinged.png
- [x] The overlay's bar fills to the place with the chest in it, and its foot reads `next ≈ N min` - seen in
  overlay-chest.png
- [x] At the cap, Home's cap card reads `Level 50's bar: ≈ N% full` with the chest in it, unchanged - seen in
  main-home-cap-chest.png
- [x] Kunark's first night, a trio with a kept bar reads `≈ 50.N / 55` on Home - seen in main-home-kunark-chest.png

## Not doing
- Which code reads the place in the level, and what's stored or sent: the engineer's (the brief's triage notes have
  the leads).
- Any word on the Where to level card besides the level number and its title (release-1-0, tonight-card).
- An (i) beside the level: an idea for after release-1-0 lands, since the head of the card is that row's.

## Reviews

- designer: "What the player sees" written first (e220610a). Review of the made-up-log shots: one must fix (the held place's strip title rounded to "≈ level 50.0") and three should fix (the big number rounding to 50.00, "≈ 0%" in the chest title, the overlay's two spellings of "≈"). All four fixed by the lead (ae3f2807); two slips that are on main (Kunark's 52-53 gap in the card's time, the race chart's label) went to docs/debt.md.
- architect: first review, two must fix (the route's first level kept Share 1, inflating the first leg and "one run at N"; a chest opened at 50 never reached the place on Kunark's first night) and two should fix (Unknown chests counted, the try's "|before" draw re-solved each percent). All fixed with tests (d34d8f62..9a32e6fa). A first fix of the cap chest stored a new field and forced a re-read; the lead rejected it against the row's rule, and it is worked out at view time instead (e1c76d64). Second review: one must fix (the cap chest summed every trio's and incarnation's chests at 50 and missed a dinging chest's spill) and two should fix (all visits scanned on each place query while leveling; the now-answer re-solved on every kill). Fixed with three tests (4ed25db1 and after). Confirmed nothing stored or sent changes, and that owned-facts-agree's Evening1 fixture correction is right, so both of its #50 Known entries come out.

