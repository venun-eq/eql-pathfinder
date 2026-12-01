# Hit percentage in the fight meter

## Why

Player report #27 (idea, app 0.10.27), from a guildie: they want to see how often they hit. The meter shows hits,
crits, biggest hit and DPS per spell or ability, but not the swings that missed or the spells that were resisted,
though the log has them and the meter already reads them (only to time fights).

## What the player sees

Where: the fight meter, a fighter opened (click your row, or your pet's), the "Spell or ability" table. Fight, Crawl and
Session tabs alike. The meter is wider on every view; nothing else in the app changes.

| Today | After |
|---|---|
| ![today](hit-percentage/before-crawl.png) | ![after](hit-percentage/after-crawl.png) |

One fight, where most rows have too few swings yet:

![one fight](hit-percentage/after-fight.png)

*The two "after" pictures are real renders at 410 px (Venun's crawl and one fight). The log has no DoT of Venun's and no group member in the fight, so those are drawn from a made-up caster's log (the designer, 11-25): the zone, with a DoT at 94% and one at 2/2; one fight, every row a dim count; and the group member opened, with no Landed column. The meter drops a spell's rank, so "Bolt of Flame VI" reads "Bolt of Flame".*

| Made-up log: the zone | One fight | A group member opened |
|---|---|---|
| ![zone](hit-percentage/made-up-zone.png) | ![fight](hit-percentage/made-up-fight.png) | ![member](hit-percentage/made-up-member.png) |

**A new column, Landed**, between Hits and Crit: what share of the tries did damage. The share after each name
("Archery 79%") stays where it is.

- **Melee rows** (Melee, Archery, Kick, Bash, Backstab, Frenzy, Strike, Cleave, Smite, Reave): hits ÷ (hits + swings
  that didn't land). A swing that didn't land is any of the game's "…, but miss!", "…, but X dodges!", "parries!",
  "ripostes!", "blocks!" lines, counted on the row its verb names ("You try to kick…" goes to Kick, "hit", "slash",
  "crush", "pierce" to Melee, "shoot" to Archery). "…, but you are protected" is not counted (it isn't a miss).
- **Spell rows that hit once per cast** (nukes, AE nukes): hits ÷ (hits + resists), from "X resisted your <spell>!".
  An AE nuke counts each mob it hit or that resisted it. A partial resist did damage, so it landed.
- **DoTs** (any of the row's damage came from "X has taken N damage from your <spell>."): by cast, because a tick
  isn't a try. Landed = casts that landed ÷ casts.
  - **A cast** is "You begin casting <spell>." It counts as a try only once it has an outcome before the same
    spell's next "You begin casting <spell>.":
    - **resisted:** "X resisted your <spell>!" arrived in that window. A resist wins over any tick in it, because
      ticks from an earlier cast on another mob keep coming.
    - **landed:** no resist, and a tick ("has taken N damage from your <spell>") or a hit ("You hit X for N points
      of … damage by <spell>.") arrived.
  - **Not a try, either way:** "Your <spell> spell is interrupted.", "Your spell fizzles!", and a cast with no outcome
    at all (out of range, no line of sight, an immune mob: the log names none of these by spell). On Venun's log, for
    Odium X, Envenomed Bolt X, Plague X and Cessation of Life VI: about 4,900 casts with an outcome, 177 resisted, 71
    interrupted, 37 with no outcome.
  - "You regain your concentration and continue your casting." changes nothing: the cast goes on.
  - An AE DoT is one cast: a resist from any mob counts it resisted. Rare below 50; qa checks it doesn't read low on a
    real log.
  - A DoT with no "You begin casting" of its own (a bard's song, a weapon's proc) has an empty cell, as Damage shield.
- **Your pet's row** (in your opened view) and **a pet opened on its own**: the same rules for the pet's melee and
  nukes, from its own miss and resist lines. A pet's DoT row is empty: the log doesn't name what a pet begins casting.
- **Rows that can't miss** (Damage shield): the cell is empty.

**Too few yet.** Under **20 tries** on a row (hits plus ones that didn't land; casts for a DoT), the cell shows the
count, not a percentage: a dim **15/17**. Its tooltip: "15 of 17 swings landed. Too few swings yet: the percentage
shows from 20." ("casts" for a spell row.) From 20 it shows **87%** in the normal text colour.

**The tooltip from 20.** "342 of 393 swings landed." A spell row: "29 of 31 casts landed: 2 resisted."
*If qa finds the store change cheap,* a melee row's tooltip splits what didn't land: "342 of 393 swings landed: 41
missed, 7 dodged, 3 parried, 1 blocked" (a kind at 0 is left out). *Otherwise* it is one number: "342 of 393 swings
landed: 51 didn't."

**No colour.** Landed is plain text, never green or red: no verdict judges it (design.md rule 21).

**Only you and your pet.** Group members' misses reach the log only with the game's filter for them on, so their opened
view keeps today's columns, with no Landed column, and nothing reads as 100% for them.

**When the log hides your misses.** The game's chat filters can hide your own misses (and your pet's) from the log.
If this session has not one non-landed swing of yours, your melee rows' Landed cells stay empty rather than read 100%
(rule 2); the same for your pet's rows and for your spells' resists, each on its own. The column head's tooltip says:
"How often it did damage. Empty when this session's log has none of your misses: the game's chat filter may be
hiding them."

**Room in the window.** The meter grows from 328 to **410 pixels** wide, on every view (bars and the Fight list just get
longer). The table's columns: the name and its share take the rest, **160 px**, then Hits 40, Landed 42, Crit 34,
Max 40, DPS 36. Measured in the meter's font (Segoe UI 12): "12,345" is 35 px, the head "Landed" 36 (at 11), "15/17"
31, "100%" 29, so each column keeps 5 px or more before the next. Of the 150 commonest damage names in Venun's logs,
140 fit whole with " 45%" after them in 160 px; "Venun`s warder (pet) 45%" is 135 px. *Changed from the first
design* (344 px, share dropped): the user, 11-25, keeps the numbers players already read and makes room by widening.
A name still too long is cut with "…" and **its share stays**: "Garrison's Mighty Ma… 45%". The name and the share
are separate pieces, so the share is never what gets cut.

The meter-columns branch (players choose the columns, next in the queue) will drop columns from this table: give each
column its own width and the name column the rest, so the window can shrink with what's picked.

**Waiting:** the meter re-reads its fights once after the update (fights.db's version goes up), with today's
"Reading your past fights… 42%". Nothing new to design.

**Nothing yet / new player:** a fresh log has no fights, so the meter is as today, wider. A row's first tries show as
counts (1/1, 2/3) until 20.

**The window:** at 150% scaling the meter is 615 physical pixels wide, against 492 today.

**Reused:** the "ability" table's `Num` cells, the `Dim` brush for the count and the share, the column heads' style.
New: the Landed column, its tooltips, and the name cell as two pieces (name, then share). No page in the main window
changes.

## Done when

- [x] Your opened view has a Landed column between Hits and Crit, its head clear of Hits - seen in after-crawl.png
- [x] Each name still has its share after it ("Archery 79%") - seen in after-crawl.png
- [x] The meter is 410 px wide; "Venun`s warder (pet)" and "Bolt of Flame" (the meter drops the rank) show whole with their share - seen in after-crawl.png and made-up-zone.png
- [x] A long name is cut with "…" and its share still shows - seen in after-crawl.png (a row with a long name)
- [x] A row with 20 or more tries shows a whole percentage in plain text - seen in after-crawl.png
- [x] A DoT with 20 or more casts shows a percentage (Negation of Life 94%, 31 of 33 casts, from 42 ticks) - seen in made-up-zone.png
- [x] A row under 20 tries shows a dim count like 15/17, not a percentage; a DoT's count is casts (Plague 2/2) - seen in after-fight.png and made-up-fight.png
- [x] Damage shield's Landed cell is empty - seen in after-crawl.png
- [x] A charmed pet's row counts its misses while it's charmed, or its cell is empty: never 100% with misses in the log (the designer's review, 11-25: "A cauldron shark (pet)" read 100% from 191 hits while the log had its misses on the crawl's mobs) - seen in after-crawl.png, re-rendered
- [x] A group member's opened view has no Landed column - seen in made-up-member.png
- [x] Melee misses, dodges, parries, ripostes and blocks count on the row their verb names; "you are protected" doesn't; a resisted spell that did no damage adds no row - `YourMissesCountOnTheRowTheirVerbNames`
- [x] Under 20 tries a row reads "17/19", dim, with the "Too few" tooltip; from 20 "85%" - `UnderTwentyTriesARowShowsItsCountAndFromTwentyAPercentage`
- [x] A melee tooltip splits what didn't land: "20 of 26 swings landed: 3 missed, 1 dodged, 1 parried, 1 riposted." - `AMeleeTooltipSaysHowEachSwingThatDidntLandWasStopped`
- [x] 99.75% reads 99%, 0.5% reads 1%: 100% and 0% only when it's all or nothing - `ItReadsNinetyNineWhileAnythingMissedAndOneWhileAnythingLanded`
- [x] A nuke counts hits and resists; an AE nuke counts each mob, not the cast - `ANukeLandsUnlessResistedAndAnAeNukeCountsEachMob`
- [x] A DoT counts by cast; interrupts, fizzles and casts with no outcome are not tries; Hits stays the ticks - `ADotLandsByTheCastAndAnInterruptOrAFizzleIsNotATry`
- [x] A DoT cast any mob resists is resisted, whatever ticks of earlier casts arrive around it, and counts once - `ADotCastIsResistedWhenAnyMobResistsItWhateverTicksAroundIt`
- [x] Damage shield, a proc's DoT and a song have empty cells - `RowsThatCantMissAndDotsWithNoCastOfTheirOwnHaveEmptyCells`
- [x] Your pet opened, and its row in yours, count its misses and resists; its DoT is empty - `YourPetsRowAndYourPetOpenedCountItsMissesAndResists`
- [x] A group member opened has no Landed column (`ShowsLanded` false) - `AGroupMembersOpenedViewHasNoLandedColumn`
- [x] No miss of yours this session: melee cells empty; spells' resists and the pet's misses each on their own - `WhenTheSessionHasNoneOfYourMissesTheCellsStayEmpty`
- [x] The counts survive fights.db - `WhatLandedSurvivesTheStore`
- [x] The meter re-reads once: `FightMeterService.CurrentVersion` 6 to 7, note `reread: true` - `RereadGuardTests.WhatTheFightMeterReadsChangesOnlyWithItsVersion` (fails once AbilityStat gains a fact)

## Edge cases
- **The AE DoT rule (checked 11-25):** a resist from any mob makes the cast resisted. On Venun's two logs (8,600 DoT casts
  with an outcome) no AE DoT was cast; 31 casts had a resist and a tick on another mob, all single-target DoTs whose
  earlier cast was still ticking. Counting those landed would move Odium from 95.9% to 96.3%: the rule doesn't read low.
- **A tick from an earlier cast:** a cast with no outcome of its own reads landed when the earlier cast's ticks fall in
  its window. The log can't tell these apart, so it's accepted; a resist still wins. (Casts with no outcome and
  no stray tick were 37 of 4,900.)
- **Same-named mobs** fought together are one fight: their tries add up. A cast is one try however many fights its
  outcome touches.
- **Nothing yet / a fresh log:** no fights, the meter as today; first tries are counts (1/1, 2/3).
- **The chat filter turned on mid-session:** the session has a miss, so the earlier fights read high. Accepted: the
  log can't tell hidden misses from none.
- **Starting and stopping:** closing during the re-read leaves the version at 6, so the next start reads again. A cast
  whose outcome comes after a restart isn't a try.
- **Old versions:** an older app reading fights.db ignores the new JSON fields, and its version check doesn't re-read.
- **Nothing leaves the PC:** fights aren't shared; nothing sent changes.

## The tooltip split: in
The store holds each fight as JSON, and the counts are new facts read in the same re-read either way: five swing counts
in place of one cost a few bytes per row (zeros aren't written). So the split is in.
*For the designer:* the tooltips end with a full stop, as the spell row's does. The pet's row in your view mixes swings
and casts: proposed "19 of 22 tries landed: 1 missed, 1 dodged, 1 resisted." (not tested).

## Not doing
- Group members' Landed; the by-spell list (only the opened fighter's table); healing; any usual or verdict on it.
- The column picker (meter-columns, next in the queue).

## Decisions
The architect, 11-25. None costs money, changes what's sent or can't be undone, so none is the user's.

**What's stored**
1. **Nine counts on the row's `AbilityStat`, inside the fight's JSON. No new column or table.** Swings that didn't land,
   by what stopped them: `ms` missed, `dg` dodged, `pa` parried, `rp` riposted, `bl` blocked. Spells: `rs` resists (one
   per "resisted your/X's <spell>" line, so per mob), `cl` casts that landed, `cr` casts resisted, `tk` hits that were
   ticks. `FightStore` already leaves a zero out (`WhenWritingDefault`). These are facts only: Landed, the 20, and which
   rule a row uses are worked out in `MeterViews` (rule 1), so changing a rule later needs no re-read.
   - `tk` is how a row is known to be a DoT. Yours arrive as `DamageSource.DoT`; a pet's come through `OtherDotRx`, so
     `OtherDamage` gains a `Tick` flag. Every fighter's ticks are counted: one path, a few bytes.
   - Casts are counted for every spell with a "You begin casting", nuke or DoT: nothing says which it is when the cast
     begins. The view reads `cl`/`cr` on DoT rows and hits/`rs` on the others.
   - On `Abilities` only. `FighterStat.Total` gets none: the pet's row needs each row's own rule, so it sums the rows.
   - `AbilityStat.Add(AbilityStat)` is the one list of fields, and `Fight.Clone`'s `Copy` is built from it, so a count
     can't be left out of the copy the window reads.
2. **`FightMeterService.CurrentVersion` 7, the note `reread: true`, `RereadGuardTests`' `MeterVersion` and `MeterHash`.**
   An older app ignores the new fields and doesn't re-read (its check is `<`). Fights an older build writes after a
   downgrade by hand have no counts and aren't re-read: accepted.
3. **A row can now exist with no damage** (a resisted slow, a first swing that missed), and so can your `FighterStat`
   in a fight (as a heal already makes one). `BuildFighterDetail` leaves out rows with no damage. The other readers
   already do (`RowsBySpell`, `RowsByFighter`, `PetTotals` keep `> 0`; the usual reads `is > 0`).

**The lines**
4. **`Swing` grows; no second record.** `Swing(Time, Actor, Target, Ability, Stop)`: `Ability` is the row, from
   `LineParser.MeleeSkill(verb) ?? "Melee"` (the function that names a hit's row, rule 8) or the resisted spell through
   `StripRank`; `Stop` is Miss, Dodge, Parry, Riposte, Block or Resist. No default values. It stays one record per line
   and `OnSwing`'s timing doesn't change. `SwingsAndResistsParse` is corrected in its own commit, before the feature's
   code: the same lines, actors and targets, now with the row and what stopped it.
   - A pet's swing goes on its "Melee" row whatever the verb: `PetMeleeRx` gives its hits no skill.
5. **The interrupt and the fizzle are read in `CombatParser`, not `LineParser`** (this replaces the `LineParser` line
   under Where): a new `CastStopped(Time, Spell?)`. `LineParser` is the crawl tracker's too and returns nothing for these
   lines today, so the meter's parser gets them and `EngineState.CurrentVersion` stays out of it. Both are tested before
   the `b.Length < 20` guard: "Your spell fizzles!" is 19 characters.
   - **The fizzle's shape isn't observed.** Venun's logs have no fizzle of his own; the 105 from other players all name
     the spell ("Sosk's Light Healing spell fizzles!"). Read both: "Your <spell> spell fizzles!" stops that spell's
     cast, "Your spell fizzles!" the cast last begun. docs/log-formats.md gets both, marked not observed.

**The open cast**
6. **Held in the tracker, one per spell: when it began, its outcome so far, and the fight its landing was counted in.**
   Not in `FightContext`, so not saved, as open fights aren't. `CloseAll` clears them (zoning, a 30-minute gap,
   shutdown, the end of a re-read).
   - "You begin casting": replaces that spell's open cast (one with no outcome was never counted).
   - The first tick or hit of yours by that spell, no outcome yet: `cl` +1 in the fight it hit, at once, so the fight
     you're watching shows it. Later ticks add nothing.
   - A resist: `rs` +1 always. With a cast open and not yet resisted: the landing is taken back, `cr` +1, and the cast
     is resisted, so an AE's other resists add `rs` only and its ticks nothing.
   - `CastStopped`: the landing is taken back and the cast forgotten.
   - **A closed fight never changes.** It's saved, and the frames the window reads share its object. A landing is taken
     back only while `_open` still holds that same fight. When it doesn't (the stray tick's fight closed before the
     resist, which takes a cast longer than the 6 s a fight stays open after its last line), the landing stays and the
     resist counts: one cast as two tries. Dropping the resist would show 100% with a resist in it.
7. **Which fight a try that didn't land is counted in.** `Finish` drops a fight nobody damaged, and its counts would go
   with it: the scout in two of the tests resists and is never hit. So: the target's fight when it has damage; if not,
   the open fight with damage that was touched last (the same encounter, which is what the Fight tab shows); if none,
   the target's own, kept once the mob is damaged. One function, for swings, resists and resisted casts, yours and your
   pet's. `Engage` still runs as today. Lost only: a mob nobody ever damages while nothing else is being fought.
   `Finish` stays as it is: a kept fight with no damage would join the Fight list and your usual.
8. **Whose tries count:** yours (`Actor` "You") and your pet's, the pet being who `OnHeal` says it is (`Context.Pet` or
   `Context.Pets`). Other fighters' swings time the fight as today and store nothing.

**The view**
9. **A row's kind comes from its name,** in one function beside `LineParser.MeleeSkills`: "Melee" or one of those names
   is swings, "Damage shield" has no tries, anything else is a spell, by cast when `tk` > 0. Not stored: rows are keyed
   by name already.
10. **The "none of your misses" check reads `frame.Fights` and `frame.Open`** (the session: `FightMeterService` fills
    the frame from `_session`), once per `Build`, whatever the scope. Four answers: yours and your pet's, swings and
    resists (`rs` or `cr`). A DoT row reads the resists answer. The pet's row in your view sums its rows that have a
    cell. All of it in `MeterViews` (rule 4): the window draws `Landed`, `LandedFew`, `LandedTip`, `ShowsLanded`.

**The rest of the table**
- **What's sent:** nothing. The counts stay in fights.db; `site/privacy.html` and the NAS job don't change (no `job`).
- **Limits:** one open cast per spell name, cleared at `CloseAll`. One re-read, as at every version before.
- **Taking it back:** a later version ignores the fields, or goes to 8 and reads again. fights.db is made from the logs.

**Not proven yet.** Every test in `FightMeterLandedTests` puts its fights in `frame.Fights` and leaves `Open` empty, so
none fails if a count is missing from `Fight.Clone`: the fight the player is watching. One more test: a fight still open
(the tracker's `Open`, cloned into the frame) shows its Landed.

## Where
- `Combat/CombatParser.cs`: `Swing` carries the verb's row and what stopped it (miss, dodge, parry, riposte, block), or
  the resisted spell. `FightMeterTests.SwingsAndResistsParse` compares whole `Swing`s: correct it in its own commit.
- `Parsing/LineParser.cs`: "Your <spell> spell is interrupted.", "Your spell fizzles!" (the fight meter only).
- `Combat/FightTracker.cs`: `OnSwing` counts on the row; the open cast per spell (`SpellCast` to the next), credited to
  the fight of the mob it landed on or that resisted it.
- `Combat/Fight.cs`: `AbilityStat`'s new counts, in `Add(AbilityStat)` and `Fight.Clone`'s `Copy`.
- `Combat/MeterViews.cs`: `BuildFighterDetail` and `PetTotals`: `MeterRow.Landed`, `LandedFew`, `LandedTip`,
  `MeterView.ShowsLanded` (stubs now); the session check reads the frame's fights, not the scope's.
- `Combat/FightMeterService.cs`: `CurrentVersion` 7; `RereadGuardTests`' `MeterVersion` and `MeterHash`.
- `src/EqlPathfinder.App/MeterWindow.cs`: the column, 410 px, the name and share as two pieces.

## Reviews

- architect: (11-25) Two must fix: an unnamed "Your spell is interrupted." threw in CombatParser and would stop the re-read at every start; a charmed pet's misses weren't counted (it read 100%) and a pet's misses went to a different fighter than its hits. Two should fix: the Landed head tooltip moved to the engine, the pet row's "tries" wording got a test. All fixed in 233b0b1 (case-insensitive charm match, tries filed under the fighter its hits go to, new tests); the lead read the fix. Debt: a pet's hits go to the pet last identified (pre-existing).
- designer: (11-25) One must fix: the charmed pets read 100% in after-crawl.png; fixed in 233b0b1, re-rendered (shark 62%, mermaid 66%). Four render boxes proved from a made-up caster's log (made-up-*.png). Wording, rounding and full stops checked. Idea, not taken: an AE nuke's "casts" counts each mob.
