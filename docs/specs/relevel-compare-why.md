# Why a relevel is ahead or behind (draft)

**Draft 12-05** (the designer), part of [relevel-compare](relevel-compare.md), option C. Waits for the user's pick
and for the analyst's [relevel-compare-data](relevel-compare-data.md): which drivers really explain fast and slow
relevels. Tier: standard + designer. Gate: beta (rule 24).

**Why:** the user wants to know why a relevel is faster or slower, not only by how much: "you're X% behind the
community here; they usually run <place> at <difficulty> at these levels" (the idea, not those words).

## How a reason is worked out (one engine answer per reason)

Hours for a level range split into parts the log already has, each against your usual at those levels and
difficulty:

- **The place:** XP a kill. `levels/h = kills/h × XP a kill ÷ XP to level`, and XP to level is already re-figured,
  so a range's gap splits into kill speed and XP a kill. A low XP a kill is the place (or its difficulty); the reason
  names the place your usual plays there.
- **Kill speed:** kills a minute against your usual there (built: the overlay's and History's kill speed).
- **Time not killing:** deaths (count and minutes to get back), the minutes between crawls, travel between places.
  *Needs the analyst's data:* whether the log separates these well enough, and whether they explain enough of the gap
  to be worth a line.
- **Players who share:** where they level at those levels and difficulty group, and their hours. *Needs the
  analyst's data:* whether the shared pool holds places by level for enough players.

A range gets one reason, the largest part of its gap, and only when that part is worth saying (*needs the analyst's
data:* the threshold; a sketch uses 10% of the range's usual hours). Everything else stays in the numbers.

## What the player sees

- **Home** (one line under the legend, at most two ranges): `Most of it at 10–20: 48 min against your usual 2.0 h,
  from more XP a kill at Sebilis D4.` · `Behind at 30–38: kills 15% slower than your usual there.` · `Why, level by
  level →` (opens History → Relevels on this relevel). The verdict's colours only (rule 21): green for the range
  ahead, red for the range behind.
- **History → Relevels**, the table's last column `What made the difference`, one reason per row:
  - `More XP a kill: Sebilis D4, where your usual is Guk D4`
  - `Kills 15% slower than your usual there`
  - `3 deaths, 14 min` / `22 min between crawls` / `4 moves, 18 min`
  - `Players who share mostly play Sebilis D2 here, 0.8 h` (hours only, never "behind them": rule 33)
  - A row within its usual: `About your usual`, dim. A row with no usual: its reason is left out (rule 37: a level
    with no numbers gets no reason).
- Under the table: `Ask where to level at 30–38 →` for the row furthest behind.
- **Nothing yet / too little:** no reason line on Home; History's column dim `·`.

## Not in this draft

Gear and buffs (not in the log), group make-up beyond solo or grouped (rule: grouped races grouped).
