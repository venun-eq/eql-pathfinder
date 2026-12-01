# Campaign's planner and the race cost levels past 50 by each level's penalty

## The architect's answer (11-30): independent of penalty-by-level-shared

**Independent.** Everything this row costs is this player's own count at each level, and that is already on this PC:
`Incarnation.RankAt(level, baseCap)` / `Roster.TrioRankAt` read the highest level each class or race had reached before
each reincarnation (`SeenLevels`, kunark-cap decisions 11 to 13), and `Journey.XpAt(level)` gives a finished relevel's
multiplier at each bar. penalty-by-level-shared changes only how the NAS job reads *other players'* units past 50
(kunark-cap decision 15: taken as +0% today). The planner never reads community numbers for its cost (it counts
reincarnations), and the race compares the player's own journeys. The one community input the race touches is Ask's
route minutes on the between-relevels card, and those are already per level (decision 13) and stay rank-0 times
whichever way the job counts. Before mid-December nobody has reincarnated at 55, so +0% is exact for every shared unit
anyway. The row's "Waits for" can be cleared.

**Size: standard** (two causes, about five files: the generator's cost, the planned run, the race's scaling, the wiring
in `TrackerService.Queries`, and their tests). **No new words:** Campaign's "XP to level" column stays the penalty to
the old cap with the new levels in its title (the user, 11-24: "Campaign shows one XP number"), and the race's labels
keep `Race.Target`'s meaning, so no designer. What a player sees change is which run the planner suggests, and race
hours past 50.

## Why

On 12-08 a buyer's planned runs go to 55, and levels 50 to 54 are about two fifths of the XP from 1 to 55
(`XpBars.Bar`, with the stand-in growth past 50). The planner still costs every run as if each bar carried the trio's
count to 50 (`CampaignGenerator` `xp += Planner.XpMultiplier(top)`, `Campaign.EvaluatePlannedRun`), so a trio of
classes reincarnated three times at 50 looks as dear past 50 as below it, when those three count for nothing there.
"Cheapest path" (fewest runs, least penalty XP) then picks the wrong next run. The race (`JourneyRace.Make`, `Next`)
re-figures a whole relevel by one factor `XpOf(target) / XpOf(j.Rank)`, which is wrong past 50 as soon as a relevel
finishes at 55 with a different count there.

Before: after 12-08, Campaign suggests next the trio whose count to 50 is lowest, as today.
After: it suggests the trio whose penalty XP over the whole run to 55 is lowest, each bar at its own count.

## Done when

- [x] Before 12-08, and for a non-buyer after it (`CapNow` 50), every plan the generator makes and every race number is
  what main makes today - a test that runs the same roster through both caps' days and compares the plans run by run
- [x] After 12-08 a planned run's cost is the bar-weighted mean of `Planner.XpMultiplier(count at each bar)` over bars 1
  to `CapNow - 1`: a class with three reincarnations seen at 50 costs +30% on bars 1 to 49 and +0% on 50 to 54; one more
  planned run adds 10% to both - a test on the cost function with those numbers
- [x] With two candidate trios equal below 50, the planner after 12-08 picks the one with the lower count past 50 - a
  test where today's code picks the other (it fails on main)
- [x] A relevel finished at 55 with +30% to 50 and +0% past it, raced at a target of +40%/+10%, has its hours below 50
  scaled by 1.4/1.3 and past 50 by 1.1/1.0 - a test on `JourneyRace` that fails with the one-factor scale
- [x] The between-relevels card scales each route leg by the next run's ratio at that leg's levels - a test with a leg
  past 50
- [x] Campaign's "XP to level" value, `Race.Target` and `RaceRow.F` keep their meaning (the multiplier below the old cap)

## Edge cases (docs/quality.md)

- **Nothing yet:** no roster, every count 0: every cost 1.0, as today.
- **Play the log never saw:** counts typed in Settings, and gaps below a stated rank, count to the first cap only
  (kunark-cap decision 12, already in `Incarnation.RankAt`); the planner reads them through it and adds no rule.
- **The rules change:** at local midnight on 12-08 the costs change with `CapNow` (caches are keyed on it, decision 9).
  A plan the player saved keeps its runs; only suggestions and their order move. A non-buyer's runs end at 50
  (kunark-owned: `CapNow` stays 50) and cost as today.
- **Too little:** the race past 50 has no best until a relevel finishes there; the scaling then is per level, and
  nothing is drawn where no curve reached (as today).
- **A state the app never builds:** test journeys get their `RankAtLevel` the way `Journeys.Build` sets it, never a
  hand-set `Rank` alone.
- **Old versions, re-sends, leaving the PC:** none. Nothing stored, nothing sent, the page data only adds.

## Decisions

1. **One count, one formula.** The count at a bar comes from `Incarnation.RankAt` / `Roster.TrioRankAt` and the
   multiplier from `Planner.XpMultiplier`: no new rank formula (penalty-one-answer, Next row 9, is already owed four).
   The campaign keeps the members it counts today (classes and race); a planned reincarnation is made at `CapNow`, so
   it adds one at every bar below it.
2. **The run's cost is one function**, beside `XpMultiplier` in `Planner`: bars weighted by `XpBars.Bar(level)`, over
   bars 1 to `CapNow - 1`. The weights are an estimate past 50 (`XpBars.Stand`); they rank runs and are never shown.
3. **Zones, not levels, in the generator's loop.** Counts only change at the caps in `Expansions.All` (`SeenLevels`
   are caps), so the generator keeps one count per class and race per zone ([1, 50), [50, 55), ...) and the bar weight
   of each zone, worked out once per cap. The next expansion is one more zone, no new branch (rule 13). The loop stays
   as fast as today.
4. **No tie moves by float noise.** "Quality only breaks ties", so a run's cost is rounded (6 decimals) before it is
   summed: with one zone it equals `XpMultiplier(top)` exactly, and today's plans come out the same.
5. **The race keeps its shape.** `JourneyRace` takes the target as a multiplier at each bar (from the open journey's
   `XpAt`, the next run's counts, or 1.0 for `CapDeadline`) and re-figures each curve segment by the ratio at its
   level; `Race.Target` and `RaceRow.F` stay the values below the old cap so the page words don't change. If a page
   turns out to draw a number from them that would be false past 50, stop and ask (the designer would then come in).
6. **Not doing:** the old planner's `TrioIdea` (low priority), the "XP to level" column's number (the user's choice),
   community numbers past 50 (penalty-by-level-shared).

## Reviews
- architect: no must fix; the planner, race and card tests fail at one factor. Should fix 1: Campaign's Swap/Fix list ranked by cost to 50, so after 12-08 it could disagree with the generator: fixed, Priced orders by the zone cost (test failed on the old code). Should fix 2: decision 4 (ties kept) was unproven: a cap-55 offset-free test now compares plans run by run. CapDeadlines.Of at one factor went to docs/debt.md (null after 12-08 until the next expansion is listed).
- designer: not needed, no web/ file changed and no page reads the race's F or Target for hours (the architect confirmed from the diff).
