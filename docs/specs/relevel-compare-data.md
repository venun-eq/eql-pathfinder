# Relevel compare: what the data can honestly say

**Data analysis, 12-05** (the analyst; no code changed). Input for the race-to-50 redesign: Home's chart compares a
relevel with a "your usual" line that stops at the first level with no data at the exact difficulty. This page says
which comparisons the data supports, at which levels, and which "why" sentences hold up. The designer owns layout
and words.

**Sources.** This PC's database (a consistent copy, 12-05), read through the engine's own `TrioRelevels` pass (71
relevels, 2,272 visits). The sharing pool in production D1, read only: 2,819 crawls since the 11-10 patch from 29
players, decoded from their facts (dings give the seconds spent at each level), and 101 relevel summaries from 16
players. This PC's player is in the pool; every community figure below leaves it out. Hours are active hours (as the
race uses). "Rank-0" means re-figured to no XP penalty (hours ÷ (1 + 0.1 × rank)), so relevels at different ranks
compare. Scripts: the scratchpad's `analyst` folder (not kept).

## Findings

### 1. Coverage on this PC

- **71 relevels, but two different eras.** 55 are from before the 11-10 patch (07-31 to 11-01): partial class
  levelings at rank 0, from 9 to 43 levels each, most starting at 10 or later. 16 are since the patch: all from
  level 1, 15 reached 50, one stopped at 48 (another trio took over).
- **Before-patch relevels are 2 to 4 times slower at the same levels and difficulty**, and the engine's typical
  counts them today (`LevelRaces` takes every relevel). Rank-0 minutes per level, median:

  | Levels | D4 since the patch | D4 before | D0 since | D0 before |
  |---|---|---|---|---|
  | 10–20 | 4.9 (11 relevels) | 12.2 (12) | 3.3 (4) | 16.2 (1) |
  | 20–30 | 8.4 (11) | 17.8 (14) | 4.8 (5) | 10.6 (4) |
  | 30–40 | 11.7 (10) | 21.4 (13) | 7.7 (7) | 16.9 (2) |
  | 40–46 | 16.7 (5) | 42.2 (4) | 13.4 (8) | 25.3 (8) |

  Whatever changed (the patch, first-time leveling without reincarnation passives, a new player learning), mixing
  the eras pulls a typical line slow. Every comparison below uses relevels since the patch only.
- **Since the patch, at least 3 relevels per level** (of 16):

  | Comparison | Levels with ≥ 3 | Gaps |
  |---|---|---|
  | All relevels | 1–49 (49 of 49) | none |
  | Same group, farmed D3–D4 | 1–49 (49) | none |
  | Same group, fast D0–D2 | 3–49 (47) | 1–2 (level 1 is D4 or open world) |
  | Exact D4 | 1–49 (49) | none |
  | Exact D0 | 18–19, 22–49 (30) | 1–17, 20–21 |
  | Exact D1 | 3–18, 20–21, 29–30, 43, 46 (22) | 19, 22–28, 31–42, 44–45, 47–49 |
  | Exact D2 | 36–42, 44–45 (9) | everything else |
  | Exact D3 | none | everywhere (D3 was played by 2 relevels, a few levels each) |

  That is the reported bug in numbers: an exact-difficulty line for a D0, D1 or D2 relevel has holes in the low and
  middle levels, and a D1 or D2 line has holes almost everywhere. The difficulty mix moved over time (relevels 1 to 5
  since the patch were 70–93% D4; the last six are 4–17% D4), so the exact-difficulty pool grows slowly for whatever
  the player plays now.

### 2. Spread: is a middle-half band meaningful?

Rank-0 minutes per band, 16 relevels since the patch, each counted only where it played the whole band:

| Levels | All relevels: median, middle half (width) | Fast D0–D2 only | Farmed D4 only |
|---|---|---|---|
| 1–10 | 27, 24–29 (19%) | none played all at fast | 25, 24–26 (9%), n=6 |
| 10–20 | 42, 37–49 (30%) | 31, 30–34 (12%), n=4 | 48, 43–49 (14%), n=6 |
| 20–30 | 72, 59–87 (38%) | 48, 46–53 (14%), n=4 | 85, 75–98 (27%), n=9 |
| 30–40 | 100, 74–120 (46%) | 73, 58–77 (26%), n=6 | 123, 119–143 (20%), n=5 |
| 40–46 | 93, 78–99 (22%) | 71, 67–81 (21%), n=7 | n=1 |
| 46–50 | 79, 66–111 (57%) | 78, 71–83 (15%), n=9 | n=2 |
| 1–50 | 412, 348–480 (32%) | | |

- Over **all** relevels the middle half is 20–57% of the median: wide, and wide **because of difficulty**, not
  because of the player. Within one group it narrows to 9–27%, about the size of one run's noise (±13% levels an
  hour, docs/pace.md).
- So a band is meaningful **within a group**. A band over all relevels mostly shows "some of your relevels were D4",
  and a relevel that is fast only because it played D0 would read as a great run.
- Whole relevels, 1→50 rank-0 hours: 4.0 to 10.5. The five mostly-D4 relevels took 8.5–10.5 h, the six
  mostly-D0/D1 4.0–6.3 h, the half-and-half ones 5.9–7.5 h.

### 3. Difficulty: are D0–D2 alike, and D3–D4?

Rank-0 levels an hour pooled over the 16 relevels since the patch, as time per level against D0 at the same levels:

| Levels | D1 vs D0 | D2 vs D0 | D4 vs D0 | D3 vs D0 |
|---|---|---|---|---|
| 1–10 | 0.84 | 1.05 | 1.07 | — |
| 10–20 | 1.17 | 0.99 | 1.57 | — |
| 20–30 | 1.16 | 1.20 (1 relevel) | 1.91 | — |
| 30–40 | 1.06 | 1.29 | 1.74 | — |
| 40–46 | 1.06 | 1.08 | 1.69 | 1.43 (2 relevels) |
| 46–50 | 0.99 | 1.28 | 1.95 | — |

The pool, within the same player and band (so trio and skill are held), median across players: **D1/D0 1.09**
(20 player-bands), **D2/D0 1.06** (16), **D4/D0 1.28** (33; 1.17–1.89 by band). Between players, the D4/D0 gap is
smaller than this player's own: other players' D0 is slower, not their D4 faster.

- **Fast D0–D2 as one group holds up.** D1 and D2 take 0–30% longer than D0 at the same levels, about 6–9% in the
  middle, the same size as the noise of the comparison itself (one visit against its place's usual: ±24–30% here).
  No adjustment is needed to show it; say "fast difficulties (D0–D2)" so a player knows D1 counted with D0.
- **D4 against fast is no fair comparison** without an adjustment: 1.6–1.9 times the time per level from level 10 up
  on this PC, 1.3 times in the pool. Only from 1 to 10 are they alike.
- **D3 can't be judged.** Two relevels played a few D3 levels; the pool has 2–3 players at D3 at four levels. Folding
  D3 with D4 is a guess: D3 read 1.43 times D0 at 40–46 (between D0–D2 and D4).
- **A learned ratio** (the player's own D4/D0 at the level, else the pool's) would be steady enough from about 10
  levels of each side, but it varies 1.6 to 1.95 by band on one PC and 1.17 to 1.89 in the pool. Prefer showing the
  group's own relevels over adjusting the other group's.
- **Why D4 is slower: kill speed, not XP per kill.** Rank-0 XP per kill is the same at D0 and D4 within ±25% and with
  no direction (30–40: D0 2.85%, D4 2.36%; 46–50: D0 1.22%, D4 1.78%); kills a minute are 1.5–2.8 times higher at
  D0 (46–50: 3.7 against 1.3).

### 4. Community

- **The pool has no per-level relevels, but it can make them.** A shared relevel is a summary (from, to, hours,
  rank, deaths). Shared crawls hold their dings to the second, the trio, the rank, the place and the difficulty, so
  time at each level, by place and difficulty, can be rebuilt per (player, trio, rank): 112 such leveling groups
  from 24 other players since the patch. The community file holds per place and level only, not per relevel.
- **Coverage is enough.** At least 3 other players at every level 1–49 for all relevels, for fast D0–D2, for D3–D4,
  and for exact D0 and D4. Exact D1: 35 of 49 levels; D2: 24; D3: 4. No player holds more than 20% of the relevels at
  any level (median 15%).
- **But the spread between players is huge.** Rank-0 minutes at level 40 at fast difficulties, one median per
  player: 2, 10, 13, 14, 18, 18, 19, 26, 26, 29, 29, 39, 65, 128. The middle half of the pool is 60–100% of its
  median from level 30 up. That's trios, gear, group play and AFK, and the pool can't tell them apart.
- **This player is far from the middle:** at fast difficulties, 1.5 to 2.5 times quicker per level than the pool's
  median from level 15 up (level 40: 12 against 19 minutes; 45: 17 against 34). A community line would say "ahead"
  everywhere for this player and say little about why.
- **The pool's numbers disagree with each other.** 1→50 relevel summaries from 11 other players: median 8.3 rank-0
  hours (middle half 6.2–11.8), against this player's 7.0. The per-level crawl times say a much bigger gap. Some
  summaries are impossible (0.3 h and 1.9 h for 1→50), and the crawl rebuild leaves out open-world levels, mixes
  solo and group, and counts a quiet player in an instance as active. Settle this before a community line ships.
- **"They usually run X at D here" is possible, and different from this player at some levels.** Share of other
  players' crawl hours per band (players):

  | Levels | Pool's top places | This player's top |
  |---|---|---|
  | 1–10 | New Sebilis D4 70% (15), Befallen D4 9% (7) | New Sebilis D4 54%, Befallen D4 18% |
  | 10–20 | Befallen D4 55% (17), Befallen D0 9% (5) | Befallen D4 69%, Befallen D1 15% |
  | 20–30 | Befallen D4 18% (11), Mistmoore D4 18% (9), Unrest D4 17% (8) | Unrest D4 37%, Mistmoore D4 27% |
  | 30–40 | Kedge D0 13% (10), Kedge D4 13% (8), Old Guk D0 12% (4) | Mistmoore D4 23%, Kedge D0 23% |
  | 40–46 | Kedge D4 14% (6), Nagafen D2 11% (5), Old Paineel D0 10% (5) | Kedge D4 42%, Kedge D0 28% |
  | 46–50 | Hate D4 30% (8), Hate D1 19% (7), Fear D0 19% (12) | Hate D4 41%, Hate D0 21% |

  Only 1–20 has one clear favourite (over half the hours). From 20 up the pool spreads over three or more places at
  10–20% each, so "the community usually runs" is true only as "the most played", and it's a popularity count, not
  the fastest. Whether it's faster for this player is Ask's question (per-place levels an hour), not the race's.

### 5. Time outside the race

The race counts active hours inside visits. Between visits (gaps under an hour: resets, travel, breaks), this
player's relevels since the patch spent **a median 2.7 h more each** (1.2 to 3.9 h), against 4 to 10.5 active hours.
Idle time inside visits is small (median 0.2 h). That time is not in any race line, and "travel" can't be told from a
break in the log.

## Drivers: what separates a fast relevel from a slow one

The 16 relevels since the patch, 1→50 at rank 0 (4.0 to 10.5 h). Each visit's levels an hour is set against three
yardsticks from the other relevels' visits within 3 levels: any place, the same difficulty, and the same place and
difficulty. The parts multiply to the hours exactly, so their shares of the variance of log hours add to 1.

| Rank | Driver | Share of the variance | Robust enough to show? |
|---|---|---|---|
| 1 | **Difficulty mix** (D4 against D0–D2) | **0.56** (correlation of hours with the D3–D4 share of hours: 0.86) | Yes: it's the play's own fact, and the per-level gap is large (1.6–1.9 times) |
| 2 | **You against the place's usual** | **0.35**, of which kill speed 0.22, XP per kill 0.06 | Kill speed yes, per run against 3+ visits (docs/pace.md); a whole relevel's kill speed ran 0.82 to 1.26 |
| 3 | **Place within the difficulty** | **0.12**, nearly all one relevel (the first since the patch: 1.23 times its difficulty's usual) | Only as "slower place", the check that already exists |
| — | Completion XP (Reward Chest share) | 0.03; it adds 11–19% to every relevel | No: the same for all |
| — | Deaths | correlation with hours 0.10 (0–5 deaths a relevel) | No: too few to matter |
| — | XP penalty | re-figured away (rank 1 to 3: +10% to +30% hours) | Already said as "+20% XP to level" |
| — | Time between visits | not in the race's hours (median 2.7 h a relevel) | Not as a driver of the race |
| — | Learning over time | relevel order correlates −0.81 with hours, but it travels with the switch from D4 to D0 | Can't be told apart from difficulty here |

Directly, kills a minute carry the whole difference (share 1.07), rank-0 XP per kill none (−0.10), completion XP
0.03: the fast relevels kill more mobs a minute, because they play easier difficulties and, second, because the
trio kills faster at the same place.

## What the chart can say

| Question | The comparison | Min sample | Coverage on this PC | Verdict |
|---|---|---|---|---|
| How am I doing against all my relevels? | Middle of every relevel since the patch at each level, rank-0, re-figured to this one's XP | 3 relevels at the level | 1–49 (16 relevels) | **Show with caveat**: name the difficulty mix ("your relevels, D4 and D0 mixed"). Leave the before-patch relevels out |
| …at a comparable difficulty? | Exact difficulty where 3 relevels played it, else the same group (D0–D2 or D3–D4), labeled | 3 relevels at the level | Exact: D4 1–49, D0 30 levels, D1 22, D2 9. Group: fast 3–49, farmed 1–49 | **Show.** Same-group fill covers 47–49 levels and its band is tight (9–27%). Fill from the group, no ratio, and say so ("fast difficulties, D0–D2"). Exact first is fine: same-group is within the noise of exact |
| …against the community? | Per-level times rebuilt from shared crawls, others' relevels, rank-0 | 3 players at the level | 1–49 for fast, farmed, D0 and D4 | **Don't yet.** The middle half is 60–100% wide, the rebuild undercounts open world and mixes solo and group, and the summaries disagree with it. Context, not a line, at most |
| Why? Difficulty | Hours per level at D4 against D0–D2 at the same levels | 3 relevels each side at those levels | 10–49 both sides | **Show**: "D4 levels take about 1.7 times as long as D0 at 30–40 for you" |
| Why? Kill speed | This relevel's kills a minute against your usual at the same places | 3 earlier visits a place (docs/pace.md) | D4 visits count as farming and carry no kill speed today | **Show with caveat**: needs kill speed for farmed visits below the cap (or this relevel's visits judged as leveling) |
| Why? XP per kill / place | XP per kill against the place's usual; Slower place | as today | as today | **Show only as Slower place / Fading**: 0.06 of the variance |
| Why? Community places | Most played places by other players at these levels | 3 players at the place in the band | every band | **Show with caveat**: "most played", never "faster"; the race can't say it would be faster for you |
| Why? Deaths, completion XP | — | — | — | **Don't**: they don't explain this player's spread |

Insight sentences, with what backs them and where they mislead:

| Sentence | Backed by | Minimum | Misleads when |
|---|---|---|---|
| "At D4 your levels from 30 to 40 take about 1.7× your D0 ones" | Own visits at both groups, same levels | 3 relevels each side over the band | One side is all from early relevels (learning rides along) |
| "Ahead because you kill faster: 1.2× your usual at these places" | Kill speed against earlier visits | 3 visits a place | Most of the stretch was D4 (no kill speed today) |
| "Behind: this relevel was 80% D4, your quicker ones were mostly D0" | Difficulty mix of hours | 3 relevels in the other group | The player farms motes on purpose (D4 is a choice, not a mistake): say it as a fact, not advice |
| "Other players most often run Kedge Keep D0 at 30–40" | Pool, share of crawl hours | 3 players at the place in the band | Read as "faster": it's what's popular |
| "Players who share take about 19 min a level at 40" | Pool rebuild | 3 players | Always, today: the spread is 2 to 128 min and the rebuild is unchecked |

## Open questions

1. **Leave the before-patch relevels out of the typical?** They are 2–4 times slower at the same levels and
   difficulty. The data says yes (from the 11-10 patch, as the farm rate does). It changes today's `LevelRaces`.
2. **Kill speed for D4 relevels.** D4 visits below the cap are farming and have no kill speed, so "why" can't say
   kill speed for most of a D4 relevel. Judge relevel visits as leveling for the race's "why"?
3. **Community rebuild.** Before a community line: the per-level times should come from the NAS job (with its solo
   and group split and active time), and the relevel summaries of 0.3 h and 1.9 h for 1→50 need a look.
4. **D3** has no data; until it does, D3 alone ("no D3 relevels yet") is more honest than folding it with D4.
5. **Learning against difficulty.** This player moved from D4 to D0 while getting faster. A few more D4 relevels
   would tell how much of the gap is the difficulty.

## Before and after the 11-10 patch: like for like

**Added 12-05**, at the user's request, before dropping relevels from before the patch out of the typical. The same
copy of this PC's database. Each relevel's visits below the cap (3 minutes or more, raids left out), 168 before the
patch (147 h) and 423 since (134 h). Rank-0 time per level as above. "Solo" is a visit with under 20% of its kills
giving party experience; "grouped" is 50% or more (the engine's `PlayFacts.IsGrouped`).

### The confounders, one by one

| Confounder | Before the patch | Since | Effect on the gap |
|---|---|---|---|
| **Grouped play** | 47% of hours grouped; 45% of kills below the cap gave party XP | 4% of hours; 3.5% of kills | Real: grouped visits were the slowest (fast 10–30: 18–23 min a level grouped, 12–14 solo). Explains part of the gap, not most |
| **Difficulty mix** | 66% farmed D3–D4, 27% fast, 7% open world | 52% farmed, 45% fast, 3% open world | Taken out by comparing within a group |
| **Climbers** | 64% of hours on loadouts where one class climbed beside two at the cap | 0%: all three climb from 1 | One climber was slower at 10–30 (15 and 21 min a level against 10 and 12 with more climbers), alike at 30–50 |
| **XP penalty** | No reincarnations yet: every relevel at rank 0 (the pool's first reincarnation is 11-10) | Rank 1 to 3, re-figured to rank 0 | None left: re-figured |
| **Bard trios (DDD before its nerf)** | 25% of hours had a bard | 17% | Before the nerf a bard levels faster, so it narrows the gap; leaving bards out doesn't close it |
| **Places** | The same places at the same levels (Befallen, Mistmoore, Old Guk, Kedge Keep, Plane of Hate) | | 12 cells with both eras at the same place, difficulty and 5 levels, below |
| **Partial relevels** | All partial (9 to 43 levels each) | All from level 1 | Counted by level, so a partial relevel counts only the levels it played |
| **How hours are measured** | Read by today's parser, the same active-time rule. Idle inside visits 11.7% of active time | 5.0% | Idle is outside active hours in both eras, so it doesn't change the hours. Kills with XP of unknown size: 0% in both |
| **Learning and gear** | First leveling of each class, no reincarnation passives | Every class has been to 50, with its gear | The likely real cause; can't be measured apart |

**The typical takes grouped play today.** `LevelRaces` groups relevels by difficulty only (D0–D2 or each other way).
It never splits solo from grouped, though relevel-race-by-levels says "grouped levels race grouped levels and solo
race solo". Before the patch, nearly half the hours it reads are grouped.

### What's left after the controls

Time per level, rank 0, solo visits only, ratio before ÷ since (hours before / since):

| Levels | Fast D0–D2 | Farmed D3–D4 |
|---|---|---|
| 10–20 | 3.17 (2.9 / 4.0 h) | 2.66 (6.7 / 7.4 h) |
| 20–30 | 2.78 (4.5 / 6.4 h) | 2.15 (12.7 / 15.4 h) |
| 30–40 | 2.40 (7.6 / 12.9 h) | 2.08 (4.9 / 16.1 h) |
| 40–46 | 1.98 (12.9 / 16.9 h) | 1.85 (4.3 / 9.9 h) |
| 46–50 | **0.80** (4.4 / 17.3 h) | **0.79** (7.0 / 9.5 h) |

- **Matched cells** (same place and difficulty, same 5 levels, solo, no bard trio): 12 cells, before took **1.86
  times** as long (median 2.02), from 3.00 (Befallen D4, 10–14) to 0.52 (Plane of Hate D1, 45–49).
- **Both halves of the equation moved.** Solo, no bard: kills a minute rose 1.2–2.3 times, and rank-0 XP per kill
  1.2–2.2 times from 10 to 46. XP per kill depends on the place and level, not the player, so part of the gap may be
  the patch itself (or the one-climber loadouts) and not only skill.
- **It shrank month by month.** Solo pre-patch visits against since-patch time at the same band and group: August
  2.54 times (43.6 h, 18 relevels, 67% one climber), September 2.20 (6.4 h), October **1.25** (6.7 h, 5 relevels, 8%
  one climber).
- **46–50 runs the other way:** before the patch was 20% quicker there, at both groups. Too few hours to say why
  (DDD bards at the cap band, the Plane of Hate changing, or helpers at the cap). It is one band of six.

So after taking out grouped play, difficulty, the XP penalty, bards and place, the gap is still **about 2 times from
10 to 46**. Mixing the eras still misleads: a typical from 16 relevels since the patch and 10–13 before it at a
level sits 30–60% slower than any since-patch relevel's middle.

### Recommendation

**Leave relevels from before the patch out of the typical and the band outright, with no adjustment.**
- The gap stays near 2 times after every control, so keeping them misleads.
- No single ratio fits. It ran from 2.54 in August to 1.25 in October, and reversed at 46–50, so a learned adjustment
  would be wrong in a different way at each level.
- The only near-alike part is October's 3-climber play: 5 relevels, 6.7 hours, too little to keep a rule for.
- The cut is the farm rate's (`RouteAnalysis.FarmPatch`, docs/pace.md), so the pages already have the words: "since
  the 11-10 patch".
- History can still list and race those relevels as they happened. They just never set the typical or the band for
  a relevel played since the patch.

**Separately, whatever the era: split solo from grouped in the race's typical**, as its spec says. Since the patch it
changes little on this PC (4% grouped), but a player who groups would get a mixed line.

For a player whose log starts after the patch nothing changes. For one with only pre-patch relevels, the race has no
typical until 3 relevels since the patch cover a level: say "No relevel since the 11-10 patch has played these levels
yet" and keep showing the best as played.
