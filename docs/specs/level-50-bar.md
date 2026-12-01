# Level 50's bar, measured from the kills that filled it

**Why:** at-cap-levels sized level 50's bar at 1.16 times level 49's from only 3 dings. The user: "I maxed out 50
plenty of times. You can measure from ding to where I was no longer earning XP." Counted in kills (the same mob, place
and difficulty at 49 and at 50), level 50 takes 1.12 times level 49's XP: pooled 1.110 over 19 mobs and 337 kills,
1.121 over the one clean fill's whole stay at 50, five relevels' median 1.166 (1.074 to 1.196). The fill-only measures
(the clean fill alone 1.166, the relevels' median 1.166) read about 4% higher; 1.12 is chosen anyway because it has the
most kills behind it and matches 46 to 49's growth (1.11 to 1.13), at a cost of at most about 4% on an estimate that
stays "≈". The full table and
script: [reward-xp-findings.md](reward-xp-findings.md), "Level 50's bar, counted in kills".

**What the player sees:** a crawl's completion XP that spills into level 50's bar, and the bar at the cap, read about
4% closer, still "≈" until a ding.

## Done when
- [x] Level 50's bar is 1.12 times level 49's, with its source beside it - `Level50sBarIsTheOneItsKillsMeasured`

## Cases that have bitten
- A number with no source (docs/quality.md): the constant says where it came from and how many kills back it.

## Not doing
- The x2 at 30/35/40/45 stays in the chest's table: counted in kills those levels are not bigger (1.09 to 1.18), so
  the x2 comes from how the chest's XP is figured, and the table still predicts the reward best.

## Reviews
- architect: (sonnet) no must fix; two should fixes, both fixed: the constant's comment called the whole stay's 1.121 the clean fill (its fill alone is 1.166), and the spec now says the fill-only measures read about 4% higher and why 1.12 was chosen.
