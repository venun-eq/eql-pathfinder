# The route goes on past the ding, for a trio that levels on, until 12-08

**Tier:** standard, behind the routes beta (rule 24). **Budget:** 400k. **Holds 1.0:** yes, and it only helps before
12-08.

**Why:** the user, 11-29: "When someone dings 50, if they're still playing that trio, there's no reason NOT to keep
tracking the XP." XP past the ding is kept toward 51 (design.md rule 25). fill-cap-bar-before-kunark tells the player
how full 50's bar is and to fill it before 12-08, but the route still ends at the ding: it can't say how long the bar
takes, or where to fill it. For a trio Campaign doesn't reincarnate again, the route now goes on to a full bar.

**Players:** the regular at 50 on a trio that levels on, between now and 12-08; anyone releveling such a trio now.
On the beta only, like the rest of the route.

## What the player sees

Three places, all on the trio that **levels on** (fill-cap's `capFill.plan` "levelsOn", before the next cap's day).
Everything else reads as fill-cap left it: a trio Campaign reincarnates next or later, no plan, a full bar, and every
page from 12-08.

**One route, one answer** (engine-model-views): the route gets one more leg after the ding, "50's bar", from the bar
the trio has now to full. Its place follows the player's choice like every leg: Fastest fills the bar quickest,
Most motes is the motes farm (the bar fills on the way), Balanced trades the two as it does below the cap. Its hours
are the trio's XP at 50 at that place (your crawls at 50, players who share where you have none) for what's left of
the bar, at the trio's XP to level at 50, plus the moves. Every page below reads that leg; none works it out.

### 1. Home at 50, Farming: the bar as a route

Before (fill-cap): ![Before: Farming at 50, a trio that levels on](fill-cap-bar-before-kunark/home-farming-kept.png)

After: ![After: the bar's route](route-past-ding/home-farming-bar-route.png)

- **The bar line** (fill-cap's, under the trio) gains the hours, after the percent:
  "Level 50's bar: **≈ 64% full** · **≈ 1.3 h** to fill on your route (i). Your campaign doesn't reincarnate this
  trio again, so fill it before 12-08 and it starts Kunark at 51."
  The (i) is `bandToGo`'s, with the bar's words: "At your +30% XP to level, level 50's bar. From your 6 crawls at
  Kedge Keep D0 at 50, plus ≈ 2 min a move." (players who share: "From 9 crawls by players who share: you haven't
  played Kedge Keep D0 at 50.")
- **A strip of the bar**, full width, under the header and before the divider: the relevel strip's parts at the same
  sizes (`.rstrip`, `.rseg`, `.rseg.next`, `.rhere`, `.rticks`), measured in the bar, 0 to full, not in levels.
  Solid: where the bar was filled since the ding, by place and difficulty, in their place colours (D0 to D3 striped,
  as `stopSeg` draws them). Dashed: the route's leg, "Kedge D0 · ≈ 1.3 h". The white mark at the bar now. Ticks:
  "50's bar: ding" at the left, "50%", "full" at the right. Never 51 on it: the bar is not a level yet (rule 25).
- **Under the strip**, as under the relevel strip: "Next: Kedge Keep D0 until the bar is full · since the ding:
  4 crawls · 2.1 h" (`.sub num`), "dashed = your route ahead" (`.dim`, right), and the route line "Your route:
  Fastest · Change →" (`routeLine`'s words; Change opens Ask's route).
- The session part, the chip "≈ +23% of 50's bar", "Where to farm at 50" (by motes) and "When you're done" stay
  as they are. The strip and "Where to farm" answer two questions, each labelled: one fills the bar, one farms motes.
  Both may name the same place.
- **No verdict on the bar** (rule 21): the strip's colours are places', and nothing on it is green or red.

Under the picture: the mock is drawn by hand on the real classes (the trio and session are fill-cap's mock's). In
the build the parked relevel stays where it is, so the strip sits under it, full width; that's fine, and it keeps the
header as fill-cap left it.

### 2. Home while releveling: the line under the hours gets the bar's hours

Before (fill-cap): ![Before: then fill 50's bar](fill-cap-bar-before-kunark/home-relevel-fill.png)

After, the right column only (no other change on the card):

```text
                                                            43 / 50
                              6.4 h so far · ≈ 3.4 h to go on your route (i)
                     then fill 50's bar before 12-08: ≈ 1.3 h at Kedge Keep D0
```

- "then fill 50's bar before 12-08" becomes "then fill 50's bar before 12-08: ≈ 1.3 h at Kedge Keep D0" (`.dim`
  12px, as now). Hover: fill-cap's, plus "≈ 1.3 h at Kedge Keep D0 fills it on your route (Fastest)."
- **"≈ 3.4 h to go on your route" stays to the ding.** The race, the verdict and the splits all compare to the ding
  (rule 18), and Campaign's hours are to the ding: the bar's hours sit beside them, never inside them. The strip and
  the race chart stay 1 to 50.
- Here the hours are for the whole bar: a relevel starts at 1, so its bar starts empty at the ding.

### 3. Ask, Your route (beta): the same line, and the bar's strip at 50

- **Below 50:** under the route's strip, for the trio on now when it levels on, the same words as Home's line,
  capitalised: "Then fill 50's bar before 12-08: ≈ 1.3 h at Kedge Keep D0." (`.dim` 12px). It follows the draft's
  choice, so it changes with the card picked, as the legs do. Each card's hours stay to the ding.
- **At 50, bar not full:** Ask's route is the bar's leg alone, drawn as Home's strip (section 1) with its route line.
- Ask for another trio (a range moved, or a trio not on now): as today.

### Every state

| The trio on now | Home, Farming at 50 | Home, releveling | Ask |
|---|---|---|---|
| Levels on, bar part full | Line with hours, strip | "then fill 50's bar before 12-08: ≈ 1.3 h at …" | Same line; at 50 the strip |
| Levels on, bar full | fill-cap's "Level 50's bar is **full**, so this trio starts Kunark at 51. More XP at 50 adds nothing to it." No strip, no route | (can't be: full needs the ding) | As today |
| Levels on, ding not in the log | "**at least 12% full** (your log began after this trio reached 50) · **at most ≈ 2.9 h** to fill on your route." Strip from 12% | n/a | Same words |
| Levels on, nothing seen at 50 | "Your campaign doesn't reincarnate this trio again, so fill level 50's bar before 12-08 and it starts Kunark at 51: **at most ≈ 3.6 h** on your route." Strip from 0, no mark | n/a | Same words |
| Levels on, no numbers at 50 for any place | Line without hours; the strip's dashed part is `.gapseg` "no numbers at 50 yet". Never "0 h" | "then fill 50's bar before 12-08" (as fill-cap) | Same |
| Reincarnates next, later, no plan | As fill-cap: no hours, no strip | As fill-cap | As today |
| First read, no /who, no route (beta off) | As today | As today | As today |

- **The window:** the strip is full width and its leg label drops below 4% width as the relevel strip's does; at
  150% the bar line wraps at 640 px as now. The releveling line is `.nw` and may wrap before "≈".
- **Words:** "50's bar", "ding", "fill", "Kunark": fill-cap's. Never "banked" or "levels" for the bar (rule 25),
  never "wasted".
- **Nothing sent:** the bar's leg is worked out on this PC from what's already shared; nothing new leaves it.

## Where it meets route-kunark-day-one (12-08)

This branch is the days **before** the next cap's day; route-kunark-day-one is from it. At 00:00 on 12-08 (the
expansion list's day, the PC's clock as fill-cap reads it) the engine stops sending the bar's leg with the rest of
`capFill`: the strip, the hours and the line go, and Home reads as kunark-cap and day-one draw it. What the bar
earned is the hand-over: a full bar means the trio is 51 in the game, and day-one's route starts at 51 (its edge case
"The cap bar kept"); a part-full bar means 50 and that part, so day-one's strip starts at 50 plus that part.

Left to route-kunark-day-one: a relevel from 50 to 55 with no reincarnation, its key and its try; levels 51 to 55's
numbers and "no numbers yet"; Home's leveling card past 50. This branch adds no relevel, no key and no Campaign run.

## For the engineer (what players can't see)

- The bar's leg is the route's level-50 step from the bar now to full: cells at the cap from each visit's bar per
  hour (`CapBar`, as History's "+N% bar"), at the trio's XP to level at 50.
- Set `RouteAsk.BanksPastCap` from the same `levelsOn`, so a token run after the ding is priced as the bar it fills
  (debt.md, token-runs review). Its leg words "One run at 50, after the ding · its XP is banked toward 51" say
  "banked": change them to "· its XP fills 50's bar" (rule 25's words).
- From the next cap's day, and with no next cap in the expansion list, no leg (fill-cap's
  `NothingIsAnsweredFromTheNextCapsDayOrWithoutOne`).

## Done when
- [x] The engine gives a trio still played (levels on, later, no plan) a route leg past the ding, from its bar now to full, at the place its choice picks, with hours; none for a trio reincarnated next, none with a full bar, none from the next cap's day - `CapRouteTests`
- [x] The bar's leg is "at most" when the ding wasn't read, and has no hours where nobody has numbers at 50 - `CapRouteTests`
- [x] A token run after the ding is priced as the bar it fills (`BanksPastCap` on for a trio that levels on) - `CapRouteTests`
- [x] Home, Farming at 50, levels on: "Level 50's bar: ≈ 64% full · ≈ 1.3 h to fill on your route" and the bar's strip with "ding", "50%", "full", the dashed leg and "Your route: …" - seen in main-home-farming-bar-route.png
- [x] Home, Farming at 50, a full bar: fill-cap's line, no strip - seen in main-home-farming-bar-full.png
- [x] Home, Farming at 50, the ding not read: "at least 12% full … at most ≈ 2.9 h to fill" - seen in main-home-farming-bar-floor.png
- [x] Home, releveling, levels on: "then fill 50's bar before 12-08: ≈ 1.3 h at Kedge Keep D0", and "to go on your route" unchanged - seen in main-home-relevel-then.png
- [x] Ask, Your route, levels on: "Then fill 50's bar before 12-08: ≈ 1.3 h at …" under the strip - seen in main-ask-route-bar.png
- [x] Reincarnates next: Home reads as fill-cap left it, no hours and no strip - seen in main-home-farming-bar-lost.png
- [x] The release note says the route now goes on to a full 50's bar for a trio Campaign doesn't reincarnate again, until Kunark

## Decided (the user, 11-29)
- **Every trio still being played gets the bar's strip and hours at 50**, not only one that levels on: "levels on", "reincarnates later" and "no plan" all show them (the "unless" words of fill-cap stay on the last two). Only "reincarnates next" keeps today's route to the ding, with no hours. The releveling line "then fill 50's bar before 12-08: ≈ 1.3 h at …" stays for levels on only.
- **Built in two parts.** Part 1: the engine and the page data (`capFill.leg` on Home, `capLegs` in the route data for Ask, `RouteInputs.BanksPastCap`). Part 2: Home's and Ask's pages.

## Edge cases (engine)
- **Nothing yet / too little:** a visit under `Samples.MinActiveMinutes` or with no bar gives no rate; a place with no such visit has no cell. No rate for any place: the leg has no hours (`noNumbers`), never 0 h.
- **Play the log never saw:** the ding not read: the bar is a floor, hours are "at most" from it. Nothing seen at 50: hours for the whole bar, "at most", no mark.
- **XP penalty:** each visit's bar is brought to rank 0 by that visit's trio's count then (`since`), and the leg is at the trio's count now.
- **Players who share:** the community file holds no XP at 50 (its cells are levels 1 to 49), so a place's rate is your visits only today; the page has no "players who share" at 50 until the file carries it (a sent change: its own risky branch).
- **From the next cap's day, or no next cap:** `CapFills.For` is null, so no leg. A full bar: no leg.
- **Rules change:** only visits whose cap is the one now count (`Gain` "bar"; "carried" ones are a past cap's).
- **Moves:** a leg is one place, so it has no move between places (0); the field is there for a later leg that has two.
- **Pins and Like you play** have no level 50 to act on: the leg follows the choice's word (Like you play reads as Balanced).

## Reviews

- designer: review 11-29: the renders match the design. Must fix: the floor state said "since the ding" beside "your log began after this trio reached 50". Should fix: hours last for "later" and "no plan", the (i) as one paragraph with moves only when there are any, no blank stretch on the strip, "12-08" kept whole; and the fixture's parts made to match the session. The renders match the design: the bar line with hours, the strip, the ticks and its two lines (route, floor, full, nonumbers, lost, relevel-then, ask-route-bar), and later and no plan in a mock (scratchpad `rv1/home-later.png`). Ask's line sits under the legs, not the strip. That's kept, because it reads as the step after the last leg. **Must fix:** floor: "since the ding: 2 crawls · 48 min" contradicts "your log began after this trio reached 50" (rule 2). With `floor`, say "since your log began: …". **Should fix:** (1) later and no plan: "≈ 1.3 h to fill on your route (i), kept for 51 unless …" reads as if the route is kept. Put the hours last: "Level 50's bar: ≈ 64% full, kept for 51 unless this trio reincarnates before 12-08 (run 14 in your campaign) · ≈ 1.3 h to fill on your route (i)." (2) The (i) "To fill the bar": its first sentence is a fragment, and its Help paragraph says the same thing again. It says "plus ≈ 2 min a move" on a leg with no move. Make it one paragraph, "The hours to fill the 36% left of level 50's bar at Kedge Keep D0, from your 6 crawls there at 50, at this trio's XP to level.", and give moves only when `moves > 0` (rules 28 and 1). (3) nonumbers: the strip is blank from ding to the mark under "64% full". Draw the filled part as one grey `.rseg` "filled since the ding" when `since` is null (rule 4: a state never blanks). (4) The bar line wraps "12-" / "08" at 1000 px (nonumbers). Keep the date whole with `.nw` or U+2011. **Idea:** the snapshot's `since` parts should agree with the session it sits beside (Kedge D3, +23%), so the picture reads as real data would. Ask at 50 is not rendered: no fixture. all in the commit after 29f8ae6 (home.js, DevSnapshots.cs): Must (floor says "since your log began"), Should 1 to 4 (hours last for later and no plan, one-paragraph (i) with moves only when `moves > 0`, a grey "filled since the ding" part when `since` is null, "12-08" in `.nw`), and the idea (snapshot's parts are Kedge D0 41% and Kedge D3 23%, as the session beside them).
- architect: review 11-29: must fix: cap rates counted visits without Rates.Has and divided by hand (test fails without the fix, checked by the lead). Should fix: no capLegs for a moved Ask range, CapRoutes.BanksPastCap was dead code (now NoteCampaign's one answer), place and difficulty sent as fields instead of parsed from text. The `// layout` marks are real layout, and nothing touches History. (1) Fixed (29f8ae6): `CapRatesFrom` keeps visits on `Rates.Has(v.Completed, v.Kills)` and `CapRoutes.Rates` divides through `Rates.PerHour`; test `AnUnfinishedVisitWithTooFewKillsGivesNoRateAtTheCap`. (2) Fixed (29f8ae6): no `capLegs` for a moved range; test `AskForAMovedRangeGetsNoLegs`. (3) Fixed (29f8ae6): `NoteCampaign` sets `_levelsOnNow` through `CapRoutes.BanksPastCap(CapFills.For(...))`. (4) Fixed (29f8ae6): `CapLeg`, `CapPart`, `CapRate` and `CapVisit` carry `Zone` and `Difficulty`; the page no longer parses "Kedge Keep D0" (the second commit).
