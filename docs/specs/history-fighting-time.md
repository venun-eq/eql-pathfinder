# History shows fighting time, and DPS on both clocks

**Risky: it changes what's stored.** Every visit keeps the seconds its damage flowed (`Visit.Damage.FightSeconds`),
but the tally joined hits up to 10 s apart across kills, so History's Fighting read 15% over the meter's on a real
crawl (below). The user chose (12-06) to count it the meter's way, so History and the meter agree for every visit,
overlay on or off; old visits get it by a re-read. The columns and words came first, as a standard change.

**Why:** The player asked for total time, time fighting and time idle on each visit, and whether History's DPS is the
fight meter's. It isn't: History's DPS divides by Active (time inside, idle past 3 minutes taken out), which counts
pulls and waits, so it reads lower than the meter. And both say "Active" for different things: a 17-minute Kedge
visit showed Active 17.1, read as 17 minutes of fighting. After: each visit shows Active and Fighting side by side,
DPS on both clocks named for their clock, and the meter calls its clock "Fighting time", so "active" means one thing.
**Players:** everyone with History. Worst for the regular who reads the meter and History side by side.


**Taken in this branch too** (the user, 12-06, from the six suggestions): Between s, column groups (core plus Levels,
Major-eq and Fighting), Fight DPS against your usual, Taken/s, top abilities in the Fight DPS hover, and a tip on every
column. Not a Fighting share column.

```text
Before (History → Visits: 22 columns, one sideways scroll)
 Start Time Trio Zone Way Levels Gained Lv/h Verdict Major-eq Major-eq/h Above-Major Chest
 Kills K/min Kill-speed DPS Kill-s Active Idle Reset Deaths

After (26 columns: 12 always shown, the rest in three groups; L = Levels, M = Major-eq, F = Fighting)
 Columns [Levels] [Major-eq] [Fighting]
 Start Time Trio Zone Way L:Levels L:Gained L:Lv/h Verdict M:Major-eq M:Major-eq/h M:Above-Major M:Chest
 Kills K/min Kill-speed F:Fight-DPS F:Active-DPS F:Taken/s Kill-s F:Between-s Active F:Fighting F:Idle M:Reset Deaths

 Kill speed  ▮▮▮▮|▯ 112%    Fight DPS  ▮▮▮|▯▯ 412    (grey bar, tick at your usual)
 A visit whose logs are gone:  Fight DPS ≈412  Taken/s ≈61  Between s ≈7  Fighting ≈9.8
```
Mock-ups (real page, made-up toggles and bars): [the Columns row](history-fighting-time/columns.png),
[the right end](history-fighting-time/columns-right.png). The draft's chips became `.btn.sm` toggles on their own line
under the filters: the filters already fill the row at 1274 px, and gold `.on` says chosen (rule 29).

## What the player sees
- **Columns row** (new, in `.filters` after "Hide visits too short to judge"; it wraps to its own line): the word
  "Columns" (muted, as the filter labels) and three `.btn.sm` toggles, `.on` with `aria-pressed` when shown: `Levels`,
  `Major-eq`, `Fighting`. Each button's tip lists its columns ("Levels, Gained, Lv/h"; "Major-eq, Major-eq/h, Above
  Major, Chest, Reset"; "Fight DPS, Active DPS, Taken/s, Between s, Fighting, Idle"). Any mix, none included. Columns
  keep the order above: a group's columns hide where they stand.
- **Starts on what you play:** below the cap (the newest visit ended below its day's cap, or there are none) Levels
  and Fighting; at the cap Major-eq and Fighting. Fighting starts on for everyone: Active DPS was the DPS column
  players read (rule 26). A click is remembered for that side of the cap (`store`, as `visitWay`), so when the cap
  rises a character back below it starts on Levels.
- Hiding the column you sort by sorts by Start, newest first. Relevel lines and the empty row span the columns shown.
- **New columns.** Between s after Kill s: (Active − Fighting) × 60 ÷ kills, whole seconds, the engine's
  (`VisitStats`). Taken/s after Active DPS: `Damage.Taken` ÷ fighting seconds, whole, plain (no usual, no colour),
  the rate rule's "—" when too short. Fight DPS gets Kill speed's bar and tick (`.ksbar`, the tick at two thirds), on
  the one usual (rule 43: this place and difficulty, within 2 levels, any trio, from `usualRuns()` earlier visits),
  always `var(--gray)`: no verdict judges Fight DPS (rule 21). The number follows the bar, as Kill speed's percent.
- **Header tips** (the `tip` on each column; Gained, Lv/h, Verdict, Major-eq/h, K/min, Kill speed, Active and Active
  DPS keep theirs):
  - Start: "When you zoned in."  Trio: "The classes you were on, and your race. Hover a trio for how Pathfinder
    knows it."  Zone: "Where, with an instance's difficulty (D0 to D4). The open world has none."
  - Levels: "Your level zoning in → zoning out."  Kills: "Kills while you were inside."  Deaths: "Times you died here."
  - Major-eq: "Motes and fragments looted here, counted in Major motes (a Major is 1, a Greater 2, an Infinite 32),
    the Reward Chest's included."  Above Major: "The part of Major-eq from Greater motes and up."  Chest: "The part
    of Major-eq from the Reward Chest."  Reset: "Minutes from leaving the instance before to entering this one."
  - Kill s: "Seconds a kill took, the middle of your kills here. Between s is the rest of the time a kill."
  - Between s: "Seconds between kills: Active time outside fights, a kill (pulls, buffs, meds, the walk). Beside
    Kill s it says whether a slow run was slow hitting or slow pulling. Blank when Fighting is."
  - Fighting: "Time you or your pet were in a fight, counted as the fight meter counts: from a fight's first swing to
    its end, fights at once counted once, the walk to the next pull left out. Blank when you dealt no damage
    (healing in a group, say). The meter can read a little different: it counts your group's hits too, and ends a
    fight after your "A fight ends" setting, where History always uses 8 s."
  - Fight DPS: "Damage a second of Fighting, yours and your pet's: the fight meter's DPS on its Fighting time clock.
    The bar's tick is your usual here. Hover a visit for what did the damage. The rate: <rateRule()>"
  - Taken/s: "Damage that hit you, a second of Fighting: how hard the place hit back. Your pet's isn't counted.
    Blank when Fighting is."  Idle: "Gaps past 3 minutes with no kill (away, a long med). Left out of Active and
    every rate."
- **Fight DPS hover** (one line each): "412 a second over 9.8 min of Fighting" / "Your usual here 380 (108%), from
  your 6 earlier visits to Kedge D2 at levels 36–40" or "No usual here yet: it starts at 3 earlier visits to Kedge
  D2 within 2 levels" / "Melee 41% · Pet 27% · Ice Comet 12% · Flame Lick 8% · other 12%" (`TopAbilities`, the top
  four by damage, shares of the visit's damage, whole percent; "other" only when more remain).
- **Fighting cell hover:** "9.8 of 17.1 active min fighting (57%)". **Time hover:** `Active 17.1, of it fighting
  9.8`, `Active 17.1` alone when Fighting is blank.
- **A visit whose logs are gone** (`DamageTally.FightRule` absent, Decision 6): Fighting, Fight DPS, Taken/s and
  Between s lead with the dim "≈" Gained uses (`approx`), and the Time hover reads "of it fighting ≈9.8". No bar: the
  visit is neither judged nor counted in anyone's usual. Each of the four cells' hovers starts with: "The logs for
  this visit are gone, so its fighting time was counted the older way, joining hits up to 10 s apart even across
  fights. It reads higher than the fight meter would: Fight DPS and Taken/s lower, Between s shorter."
- **Footer note**, after "…beyond 3 minutes).": "Fighting counts the time you or your pet were in a fight, as the
  fight meter does; Fight DPS, Taken/s and Between s divide by it." and, when a shown visit has the old count, "≈:
  counted the older way, because the logs for that visit are gone."
- **The meter's words:** Settings → Overlays → "DPS counts" reads `Fighting time | Kill time`, its hint "Fighting time:
  only the seconds you were fighting. Kill time: …" (rest unchanged); the footer reads "Fighting 9:48 · 412 DPS"
  where it read "Active"; its tooltips say "fighting time" where they said "active time". The saved value stays `active`.
- **States.** No damage (a grouped healer): Fighting, both DPS, Taken/s and Between s blank, never 0. Too few kills
  for a rate: both DPS and Taken/s take the rate rule's "—"; Fighting and Between s still show. No usual yet (a new
  player, a new place): Fight DPS shows its number without a bar. Still inside: all update with the row. Fighting
  is capped at Active, so Between s is never below 0. Sorting works on every column; the saved sort `dps` is Active DPS.

## Done when
- [x] Fighting, Fight DPS and Active DPS show beside Active - seen in main-crawls-right.png
- [x] A visit with no damage shows Fighting and both DPS blank - seen in main-crawls-right.png (made-up row)
- [x] Fight DPS for a real crawl is within 5% of the meter's on the Fighting time clock - Plane of Fear D0, 12-05 10:43 (CLI on the real logs):
      History 509 over about 968 s of Fighting, the meter's whole-crawl view 509 DPS over 16:08 (968 s): 0% apart (was 440 against 509)
- [x] The meter's footer says "Fighting" and Settings' segment "Fighting time" - seen in meter-place-kill-clock.png
      and main-settings-meter-clock.png
- [x] The Time hover and the Fighting hover read as above - a page test on `clockTip` and the Fighting cell's title
- [x] The Columns row with Levels and Fighting on, Major-eq off, below the cap - seen in main-crawls.png
- [x] At the cap it starts on Major-eq and Fighting - seen in main-crawls-cap.png
- [x] Between s after Kill s, Taken/s after Active DPS, Fight DPS's grey bar and tick on a visit with a usual and no
      bar on one without - seen in main-crawls-right.png
- [x] A visit with the old count shows "≈" on its four cells - seen in main-crawls-right.png (made-up row)
- [x] Every column header has a tip, words as above; a click is remembered per side of the cap; hiding the sorted
      column sorts by Start; a relevel line spans the columns shown - page tests
- [x] The Fight DPS hover has the usual line or its "No usual here yet" line, and the top abilities - a page test
- [x] The release note names the Columns row, Between s, Taken/s and the usual on Fight DPS

**The stored count** (`HistoryFightingCountTests`: each feeds one crawl's lines to the tracker and the meter, and
asserts the meter's seconds first, so the reference is in the test):
- [x] A kill ends the stretch: the walk to the next mob isn't fighting - `AKillEndsTheStretchSoTheWalkToTheNextMobIsNotFighting` (26 s now, 20)
- [x] The next of a name hit 9 s after one dies is a new fight - `AnotherOfTheSameNameHitAfterSixSecondsIsANewFight` (22 now, 14)
- [x] A mob's hit on you before your first hit starts the fight - `AMobsHitOnYouBeforeYourFirstIsPartOfTheFight` (10 now, 12)
- [x] Two of one name fought together with the pet stay one fight, the 2 s after the first death counted -
      `TheSameNameHitWithinSixSecondsOfItsDeathIsTheSameFight` (passes today: guards against ending every stretch at a kill, 14)
- [x] Damage after the last kill counts as its own stretch - `DamageAfterTheLastKillCountsAsItsOwnStretch` (passes today: a guard)
- [x] On a crawl's lines History's fighting seconds are within 2% of the meter's Fighting time -
      `HistorysFightingSecondsAreTheMetersFightingTimeOnACrawlsLines` (83 now, meter 57)
- [x] Old visits get the new count by one re-read: `EngineState.CurrentVersion` raised, the note `reread: true` -
      `RereadGuardTests` (fails with the version to raise once the count changes)

## Edge cases
- Grouped healer: kills with no damage of theirs, so blank cells, not "0 DPS".
- The meter's crawl joins a re-entry within 10 minutes into one stay; History has two visits. The 5% check uses a
  crawl played in one go.
- **Same name:** the log has no mob ids. Two of a name fought together are one fight; a hit on a name within 6 s of
  its death is more of them (the gap counts); past 6 s it's the next pull (the gap doesn't). As `FightTracker.SameNameSeconds`.
- **Pet:** its hits are yours, in the same stretches. A charm's hits count only while `LineParser` says it's your pet.
- **Adds:** fights that overlap count their time once, as `MeterViews.CombatSeconds` does.
- **Swings that miss and resists** open and extend the meter's fights; the tracker reads no swings today (`CombatParser`
  is the meter's). A fight opened by a miss starts a second or two later in History unless the tracker reads them:
  the architect's call, inside the 2%.
- **Group members' hits** run the meter's clock (and 12 s before you engage); History counts you and your pet only.
- **Damage after "completed":** counted, and Fighting stays capped at Active in `VisitStats` (as now).
- **Starting and stopping:** a restart mid-fight gives the same seconds: what the count keeps between lines (open
  stretches, the last death by name) is saved with the checkpoint, as `EngineState.Charm` is.
- **Visits from before the update** keep the old count until the re-read ends; History refills as it reads.
- **Re-sends:** `SharedDamage.FightSeconds` is sent, so each crawl with damage gets a new unit hash and every sharer
  re-sends those once, paced at 3,000 units a day (docs/community-job.md). The community job doesn't read it
  (`CommunityBuilder` divides by active time): `job: false`.
- **Old versions in the field:** old apps keep sending the old count under the same name; each unit carries its
  engine version, which tells them apart. A field given a new meaning is the architect's (Decisions).

## Readers
- Fighting minutes: owner `VisitStats` (new member from `Damage.FightSeconds`, capped at active); readers crawls.js
  (column, `clockTip`). Fight DPS: owner `VisitStats.FightDps` (null when no rate, as `Dps`); reader crawls.js.
- Fighting seconds: owner `DamageTally.FightSeconds` (`Tracker.OnDamage`); readers `VisitStats.From`, the CLI's
  visit list (`Program.cs`, fight DPS), `ShareBuilder` (`SharedDamage.FightSeconds`). The meter's own clock
  (`MeterViews.CombatSeconds`, "active") is the reference they must agree with.

## Not doing
- Renaming "active" on Home, Ask, Loot or Relevels: it stays the app's word for time less idle; the meter takes "Fighting".
- A Fighting share column (the user, 12-06: no); a colour or verdict on Fight DPS or Taken/s; the pet's damage taken
  (not stored: counting it is another re-read).
- Group members' hits in History's count, and any change to the meter's clock or its version.

## Where
- `src/EqlPathfinder.Engine/Tracking/Tracker.cs` `OnDamage` (and `Apply`'s `DamageTaken`, the kill), `Records.cs`
  `DamageTally` for state the count keeps; `EngineState.CurrentVersion` and `RereadGuardTests`' hash; the rule may
  be `Fight.Touch`'s, shared (the architect's)
- `src/EqlPathfinder.Engine/Tracking/VisitStats.cs` (`From`, the row's `fightMinutes`, `fightDps`), `TrackerService.History`
- `src/EqlPathfinder.App/web/js/crawls.js`: `COLS`, `clockTip`, the footer note
- `src/EqlPathfinder.Engine/Combat/MeterViews.cs` `FormatDamageFooter`; `src/EqlPathfinder.App/MeterWindow.cs` tooltips;
  `src/EqlPathfinder.App/web/js/settings.js` the "DPS counts" segment; docs/fight-meter.md and docs/calculations.md words
- `src/EqlPathfinder.App/DevSnapshots.cs`: `main-crawls-right` with one made-up no-damage row
- `VisitStats`: Between s, Taken/s, the Fight DPS usual (the one usual of rule 43, as Kill speed reads) and the old-count fact; crawls.js: a group on each of `COLS`, the Columns row, the Fight DPS bar and hover; `DevSnapshots.cs`: a made-up old-count row

## Decisions
The architect's, 12-06, for the stored count only. The user's two answers stand: every sharer re-sends each crawl
with damage once, and the grouped difference stays (History counts you and your pet).

1. **One rule in three shared functions; the tracker keeps its own fights.** A stretch (`Fight.Touch`: 10 s), when a
   fight is over (`FightTracker.CloseIdle`'s test: 6 s after a death, else the linger) and overlapping time counted
   once (the span union in `MeterViews.CombatSeconds`) each become a static on plain values, moved and not rewritten,
   and the meter calls the same ones (rule 8). The meter's own result must not move: `RereadGuardTests`' `MeterHash`
   and `FightMeterService.CurrentVersion` stay as they are. The tracker does not run a `FightTracker`: its open fights
   are private and never saved mid-fight (the meter saves its place only with none open, `FightMeterService`:230),
   and it would bring a second copy of the zone state (docs/debt.md, the D0 return rule). A small clock in `Combat`
   (open fights by name: start, last action, stretches, last death, damaged or not) takes a touch, a death and each
   line's time, and `Tracker` maps lines to it. `HistoryFightingCountTests` hold that mapping against the meter.
2. **What counts: your lines, your pet's and the mob's; never a group member's.** Your hit or your pet's opens or
   continues the target's fight and marks it damaged. A mob's hit on you opens or continues its fight. A death touches
   an open fight of that name. A fight counts from its first line once you or your pet damaged it, so the seconds
   cover the hits `Damage.Total` counts: a mob that only hit you adds nothing, and no damage is 0 seconds (blank).
   The meter's floor of 1 s stays the meter's. A zone line ends every open fight, as the meter's does.
3. **Misses and resists are read.** Without them each fight a miss opens starts a second or two late: by estimate 2
   to 3% under the meter on every solo crawl, and closing that later is a second re-read and a second re-send by
   every sharer. So `CombatParser.Parse` runs on the lines `LineParser` returns nothing for, while inside a visit,
   and the clock takes: your swing or your pet's (the target's fight), a swing or spell at you (the mob's fight), and
   a swing or hit on anyone by a name with an open fight (it keeps going, as when the mob is on your pet; it opens
   none). A group member's swing or hit is dropped. These lines feed the clock only: they never reach `EventLine`
   (the scrubber would put group members' lines in a report) or `Events`, and nothing new is stored from them
   (`Damage.Taken` keeps its meaning). Fuse: the engineer times a full re-read of a real log before and after and puts
   both in the review line; more than a quarter slower, stop and ask.
4. **The linger is 8 s always** (`FightTracker.DefaultLingerSeconds`), never the meter's setting: the same log must
   give the same stored and shared seconds on every PC and at every re-read. A player who changed "fight ends after"
   sees the meter differ a little; the tooltip may say so beside the grouped difference. The 10 s is
   `Fight.ActiveGapSeconds`: `TrackerOptions.FightGapSeconds` and `DamageTally.LastAt` go.
5. **What a checkpoint saves.** The clock is one nullable member of the open visit's `DamageTally`, so it is in the
   checkpoint with `State.Current` and `State.Left` as `Charm` is, and null once the visit closes: a closed visit
   stores the seconds alone. `FightSeconds` is written as a plain number at every line, damaged open fights
   included, so the live row and a restart read the same value, and a History query reads that number and never
   walks the open fights the tracker's loop is changing. A visit is stored as its JSON, so no migration.
6. **Each tally says which rule counted it** (`DamageTally.FightRule`: absent is the old joining, 1 the meter's; set
   when the tally's first line is counted). On a PC whose logs have a gap a re-read keeps the store as it was
   (`TrackerService.ImportCoreAsync`, `LogCoverage`), so every visit from before the update keeps the old count
   for good, about 15% over, beside new visits counted the new way. `VisitStats` passes the fact on. What the page
   shows for an old-rule visit is the user's (the report asks).
7. **Sent under a new name, not the old name with a new meaning.** A tally counted the meter's way with damage is
   sent as `fightingSeconds`; an old-rule tally is sent as `fightSeconds` exactly as now, so its hash holds and it is
   not re-sent; a crawl with no damage sends `fightSeconds: 0` as now (0 by either rule). The unit's `engine` can't
   tell them apart: it is the version of the app that sent the unit, and a PC with a gap sends old counts from the
   new version. Schema stays 5 (a bump re-sends hunts and reincarnations too). The Worker stores facts unread and the
   community job reads neither field: no server change, no migration, `job: false`. `site/privacy.html` already
   says "time in fights" and stays. docs/community-job.md gets the two names.
8. **Re-read.** `EngineState.CurrentVersion` 32, the note `reread: true`. `RereadGuardTests`: `TrackerHash` moves
   with it, `MeterHash` does not.
9. **Limits.** Each PC re-sends after its own re-read ends: its crawls with damage once, 3,000 units and 16 MB a
   day, and 200,000 units a day over all PCs (`server/src/sharing.ts`:23-31); past a limit the rest goes the next
   day, new play included, and nothing is lost. Beta PCs go a day ahead.
10. **Taking it back** is the same road: the old rule in the tracker, the version raised, one more re-read and
    re-send. Nothing the logs hold is lost, and a PC with a gap never had its old visits changed. A cost, not a
    one-way door, and the user took it.

Tests this adds to QA's list: a restart mid-fight (half the lines, the state saved and loaded, the rest) gives the
same seconds; a fight your miss opens, and one a mob's miss on you opens, count from the miss and equal the meter's;
a group member's hits change nothing; an old tally is sent as `fightSeconds` with its hash unchanged and a new one
as `fightingSeconds`; a line only the clock reads raises neither `Events` nor `EventLine`.

Left: the re-read speed target (7.6 s; 9.5 s now), with the user.

## Reviews
- designer: 12-06 (commit 54bf891e), passes, two should-fix. Seen: main-crawls.png (Levels and Fighting on below
  the cap), main-crawls-cap.png (Major-eq and Fighting), main-crawls-right.png (the "≈" on Fight DPS, Taken/s,
  Between s and Fighting; the no-damage row blank; "—" for a one-kill visit with Fighting and Between s shown; the grey
  bar and tick only on the row with a usual), meter-place-kill-clock.png ("Fighting 16:08 · 509 DPS"),
  main-settings-meter-clock.png ("Fighting time | Kill time"), the footer note, every header tip against the words
  above, and the hovers in crawls.js (no shot shows a hover). Every column from before is still there; DPS became
  Active DPS by this spec. Should fix: (1) the Fight DPS hover on an open-world visit says "No usual here yet: it
  starts at 3 earlier visits…", but `WithFightUsual` never gives the open world a usual, so that promise never comes
  true (rule 2): leave the usual line out when `v.openWorld`. (2) Active DPS's tip, "so it is lower by the share of
  Active you spent fighting", has it backwards (fighting 57% of Active gives 57% of Fight DPS): "Damage a second of
  Active: the pulls and waits between fights count too, so it reads lower than Fight DPS." Idea: the footer's
  "Fight DPS, Taken/s and Between s divide by it" could read "Fight DPS and Taken/s divide by it; Between s is the
  rest of Active, a kill", since Between s doesn't divide by Fighting.
- architect: two must fix. (1) `DamageTally.ClockToCount` (Records.cs:383) takes any tally with `Taken`, `Hits` or
  seconds as an older one, but `Tracker.Apply` adds `Taken` for a "You have taken N damage from X." with no "by"
  (`From` ""), and `OnDamage` adds `Hits` for a pet's hit on a one-word name, without starting the clock: when such a
  line comes first the visit is never counted (Fighting and Fight DPS blank, `fightSeconds: 0` sent with damage).
  Start the meter's rule when a visit is made, keep "absent" only for stored tallies, and test it with that line
  first. (2) crawls.js works out four shown numbers: `abilitiesLine` (shares, and "other" as damage less the top
  four), `fightDpsTip` ("(108%)" = fightDps / fightUsual), the Fighting hover's "(57%)" and `belowCap()` (the newest
  visit, its gain picks the side): the engine sends the shares and the other share, the ratio to the usual (as
  `KillSpeed`), the fighting share and the cap side. Should fix: `Tracker.OnDamage` drops a pet's hit on a one-word
  name even when that fight is open, where the meter counts a name it has seen as a mob (`FightTracker.IsMob`);
  ShareBuilder's choice of `fightSeconds` or `fightingSeconds` is tested only on hand-built records. Sound: the
  clock against the meter (the shared `Touch`, `IsOver`, `UnionSeconds`), the restart, misses, the group's lines,
  the re-read guard, the usual, the sent names. Re-read: a cheap win is to skip `FightClock.Total()` on a line that
  moved no stretch end (most lines in a fight share a second with the last).
- fixes, 12-06 (2dcc8510, 9ba8325d): both must fix done (the meter's rule starts with the visit, with a test whose
  first line is a sourceless "You have taken"; the ability shares, the ratio to the usual, the fighting share and the
  cap side come from the engine, their layout allowances gone), the pet's hit on a seen one-word name counts, a
  ShareBuilder test sends old and new tallies under their names, the clock adds up only when a fight moved, and the
  designer's three wording fixes are in. Lead checked: check.ps1 green; Plane of Fear D0 (12-05 10:43) fDPS 509 =
  meter 509; full re-read by the CLI 9.8-10.0 s against main's 5.1-6.1 s, which the user decides.
