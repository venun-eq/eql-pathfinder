# Findings: what a crawl's Reward Chest XP is worth

Research for at-cap-levels (qa, 11-25), asked by the user: "Surely I have enough data in my logs we can safely guess
what the reward XP is worth at every level, difficulty, etc." Nothing in `src/` or `tests/` changed here.

## Answer

**The chest gives 20% of the XP the crawl's kills gave, counted in raw XP.** That's the case at every difficulty, at
every XP penalty, and before reincarnation as after it. The measured share is 0.204 (middle half 0.197 to 0.210) over
191 crawls. "20% of the XP before the difficulty bonus" doesn't fit: that would read 0.143 at D4, and D4 measures
0.204. The earlier 0.158 came from adding up percents across levels (below) and from crawl starts that took in XP
from before the crawl.

**Why a share in levels looks wrong:** a kill's XP is in the log only as a percent of its own level's bar, and the bars
grow about 10 to 15% a level, so adding percents across levels and dividing gives a smaller, noisier number (0.183,
and 0.123 below level 10). The L3-13 Befallen crawl of 11-14 reads 0.076 in levels, 0.140 in raw XP on smooth bars and 0.196 on the fitted ones.

**Levels 30, 35, 40 and 45 work differently.** A crawl whose XP or reward touches one of them sits far from 20% on smooth
bars: crawls ending at 40 read about 0.12, and crawls from 40 to 41 read about 0.34. The fit fixes it only by making
those four levels' bars about twice their neighbours' (30: x1.96, then 31: x0.62; 35, 40 and 45 the same). These are
EverQuest's "hell levels". But the same mob's percent just before and just after a ding moves smoothly through
them (39 to 40: x1.17), so kills there don't give half the usual percent. Two readings fit both facts, and the log
can't tell them apart:
(a) at those levels the bar and the kills' XP are both about twice the usual, so a level takes the usual kills, and
the chest is 20% of the raw XP; (b) the chest's own XP math uses a table with hell levels while the bar doesn't.
Either way, the fitted table below predicts the reward to the same accuracy as anywhere else.

**What a "≈" estimate is off by,** for the chest of a crawl that's done (reward = 20% of the kill XP, each kill's
percent times its level's bar, divided by the bar of the level the reward lands in):

| Bars used | Crawls | Typical miss | 9 in 10 within |
|---|---|---|---|
| Fitted table (below), every crawl | 191 | 3.7% | 12.5% |
| Smooth bars (same-mob growth), clear of 30/35/40/45, from L10 | 122 | 4.8% | 10.8% |
| Smooth bars, a crawl touching 30/35/40/45 | 45 | 31.6% | 48.7% |
| Smooth bars, below L10 | 24 | 27.5% | 64.9% |
| No conversion: 20% of the percents summed | 191 | 14.3% | 58.8% |

Below level 10 the fitted bars swing (0.8 to 2.0 a level) on few crawls and are least sure: an estimate there can be
off by a quarter. Five crawls are still more than 25% off with the fitted table (one an L1-3 crawl after a
reincarnation, whose start the log doesn't place well).

## The models compared

Each model's prediction of the chest's raw XP against the measured one, leave-one-out where a constant is fitted
(smooth bars, all 191 crawls):

| Model | Crawls | Typical miss | 9 in 10 within | Bias |
|---|---|---|---|---|
| 20% of the crawl's XP (the belief) | 191 | 7.2% | 43.6% | -2.1% |
| One share of the crawl's XP, fitted | 191 | 7.3% | 45.0% | +0.0% |
| A share per difficulty, fitted | 190 | 7.6% | 46.7% | +0.3% |
| 20% of base XP: 0.2/(1+0.1D) of the crawl's XP | 191 | 27.5% | 47.1% | -26.0% |
| s/(1+0.1D), s fitted | 191 | 13.4% | 43.9% | -0.3% |
| s/(1+0.1 x class rank), s fitted | 191 | 9.7% | 43.1% | +0.1% |
| s x kills x the XP of its last 10 kills | 191 | 22.7% | 75.5% | -0.2% |
| A fixed amount per level and difficulty (same D, +-2 levels) | 176 | 15.5% | 52.3% | -0.1% |
| The same, times (1+0.1 rank) | 176 | 14.7% | 53.1% | -0.9% |

The share of the crawl's XP wins. A share per difficulty adds nothing, dividing by the difficulty or the penalty
makes it worse, and a fixed amount per level misses twice as far. The "9 in 10" column is the hell levels: with the
fitted table the same 20% rule is 3.7% and 12.5%.

**By difficulty** (fitted bars): D0 0.202 (25 crawls), D1 0.204 (16), D2 0.208 (21), D3 0.193 (1, smooth bars),
D4 0.204 (128). **By class rank**: 0 (+0%) 0.206 (7), 1 (+10%) 0.205 (75), 2 (+20%) 0.204 (94), 3 (+30%) 0.206 (15).
Counting the race's rank too changes nothing. **By level band** (D4, smooth bars): 1-10 0.175, 11-19 0.201,
20-25 0.199, 26-33 0.207, 34-39 0.209, 40-45 0.206.

## The data

- **Every completed crawl below 50 in the logs:** 230, from 10-31 (the first one below the cap with a sized reward)
  to 11-25. The reward line exists since 09-09, and those crawls were all at 50. 191 were kept. 33 were left out
  because the app estimated their reward (`~`/`?`: two rewards in one bar, or a bar whose start it didn't see), and
  6 because of a death in the crawl. No crawl stayed inside one level with its reward, so there was no clean in-level
  subset: the raw conversion is what makes the multi-level crawls usable.
- **Before and after reincarnation:** 7 crawls at rank 0 (10-31 to 11-10), 75 at rank 1, 94 at rank 2, 15 at rank 3.
  The share is the same at each, as expected if the penalty only makes the bar bigger.
- **Sources:** the app's crawl table (`dotnet run --project src/EqlPathfinder.Cli -- crawls`: place, difficulty,
  minutes, kills, kill XP + reward in levels, the reward sized at the next ding), joined by completion time to the log
  for the class ranks (reincarnation lines), each kill's percent and its level, and where the bar stood at completion
  (a reward that dings is split between the two bars). Difficulty is the zone line's number.
- **No XP table in the docs or the game files** (no file in the install folder is named for experience or levels, and the game-data skill knows of none:
  not searched inside the files). The bars are relative, from two sources. *Smooth:* the same mob's average percent in the 20
  minutes before and after each ding, the median over relevels (independent of the rewards). *Fitted:* each level's
  bar set to make the reward share as even as possible, starting from the smooth one. Over 29 to 46 both grow about
  x8, so they agree on the trend and differ at the hell levels.
- **Scripts:** [reward-xp-findings/](reward-xp-findings/) (`rx.mjs` builds the rows from the crawl table and a
  grep of the log, `fit.mjs` the models, `fit2.mjs` the fitted bars, `gen.mjs` the tables). Node, run on copies in
  a scratch folder.

## Fitted bar growth, bar(L) / bar(L-1)

The row is the tens and the column the units: 4+ and 5 is level 45.

| L | 0 | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 |
|---|---|---|---|---|---|---|---|---|---|---|
| 0+ |  |  | 0.81 | 1.46 | 1.76 | 2.03 | 0.79 | 1.39 | 1.34 | 1.25 |
| 10+ | 1.24 | 1.33 | 1.35 | 0.76 | 1.52 | 1.15 | 1.07 | 1.19 | 1.13 | 1.09 |
| 20+ | 1.14 | 1.14 | 1.08 | 1.15 | 1.16 | 1.13 | 1.02 | 1.04 | 1.14 | 1.05 |
| 30+ | 1.96 | 0.62 | 1.08 | 1.12 | 1.07 | 2.12 | 0.63 | 1.10 | 1.08 | 1.07 |
| 40+ | 2.26 | 0.58 | 1.12 | 1.32 | 1.08 | 2.02 | 0.72 | 1.06 | 1.01 | 1.10 |

## Level 50's bar, counted in kills (level-50-bar, 11-25)

Asked by the user: "Can't you find what level 50 takes from my previous logs? … measure from ding to where I was no
longer earning XP." The log gives a kill's XP only as a percent of its own bar, so a bar is measured in kills: every
kill at 50 is matched to the same mob in the same place (the zone line, difficulty included) and solo or party at 49,
in the same relevel, and given that mob's mean percent at 49. bar(50)/bar(49) = what 50's kills would have given at 49
over what they gave at 50. That holds if a mob gives the same raw XP to a trio at 49 and at 50 (the log can't check it).

**Answer: level 50's bar is about 1.12 to 1.17 times level 49's, like its neighbours (46 to 49: 1.11 to 1.13).** The
best-measured numbers: 1.166 over the one clean fill, 1.121 over that trio's whole stay at 50, 1.110 pooled over
every trio before reincarnation. 1.16 (at-cap-levels) is inside the spread; 1.12 has the most kills behind it.

**Few fills to measure.** 19 dings to 50 in the logs (Aug 17 to Nov 24). Since reincarnation came (11-10), every
relevel reincarnated within minutes of its ding (1 to 15 kills at 50), so its bar was never filled. Before that, the
loadouts that dinged 50 mostly played on elsewhere, or were swapped out. The main's many refills at 50 (PAL/MNK/SHM,
about 98% each on 08-02, 08-12, 08-24, 10-26) have no level 49 in the logs: they count only in the pooled check.

| Ding to 50 | Trio | Kills at 49 | Kills at 50 (to bar full) | Matched | Sum % at 50 | Bar full at | 50/49 |
|---|---|---|---|---|---|---|---|
| 08-17 12:41 | PAL/MNK/BRD | 64 | 27 | 6 | 103% | not seen | 1.196 |
| 08-19 03:19 | CLR/BRD/SHM | 63 | 73 (whole stay 362) | 52 (243) | 101% | 08-19 03:58 | 1.166 (1.121) |
| 08-23 13:35 | CLR/DRU/BRD | 64 | 29 | 15 | 40% | not seen | 1.074 |
| 09-11 16:55 | PAL/BRD/BST | 69 | 15 | 8 | 15% | 09-11 17:46 | 1.185 |
| 11-02 01:11 | BRD/MAG/BER | 71 | 16 (whole stay 89) | 9 | 18% | 11-02 12:01 | 1.088 |

Five relevels with 6+ matched kills: median 1.166, range 1.074 to 1.196 (1.121 for 08-19 over its whole stay). The
one clean fill is 08-19: CLR/BRD/SHM filled 50 in 39 minutes, 73 kills in The Plane of Fear 4 summing 101%, then 412
kills with no percent; its level 49 took 63 kills in the same place (73/63 = 1.16, the overflow included). The other
dings had too few kills at 50 in a place played at 49 (10-06 RNG/BRD/ROG: none with 2+ kills at 49). **Pooled
check** (every trio at rank 0, before 11-10, same mob and place, 3+ kills at each level): 1.110, per-mob middle half
1.072 to 1.167, 19 mobs and 337 kills at 50.

**30, 35, 40 and 45 are not hell levels in kills.** The same count for every level, median over relevels with 10+
matched kills (relevels in brackets), and the pooled rank-0 check:

| Ding | 28→29 | 29→30 | 30→31 | 33→34 | 34→35 | 35→36 | 38→39 | 39→40 | 40→41 | 43→44 | 44→45 | 45→46 | 46→47 | 48→49 | 49→50 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Relevels | 1.07 (10) | 1.10 (17) | 1.06 (11) | 1.10 (11) | 1.13 (10) | 1.10 (12) | 1.14 (11) | 1.17 (11) | 1.13 (7) | 1.16 (12) | 1.18 (16) | 1.12 (2) | 1.12 (14) | 1.12 (13) | 1.10 (2) |
| Pooled | 1.07 | 1.09 | 1.05 | 1.11 | 1.12 | 1.10 | 1.13 | 1.17 | 1.16 | 1.13 | 1.17 | 1.00 | 1.14 | 1.11 | 1.11 |

Every level from 11 to 49 grows 1.06 to 1.22 (the script prints them all); the fitted table's x2 then x0.6 at 30, 35,
40 and 45 doesn't appear. So **a hell level takes the usual number of kills**, and the chest's x2 is reading (a) or
(b) above, not a bigger bar in kills. What would tell (a) from (b): a crawl whose kills and chest all stay inside
level 40 reads 20% under (a) and about 10% under (b). None is in the logs yet.

**Script:** [reward-xp-findings/bars.mjs](reward-xp-findings/bars.mjs), on a grep of the three logs (old `.bak`,
the 10-14 split, the current one, in that order) for dings, kill XP and slain lines, deaths, reincarnations, /who,
zone entries, instance creation and crawl lines: `node bars.mjs f50.txt [min kills per mob at L, 2] [whole stay, 1]`.

## Every crawl kept

Rank is the trio's highest class rank. "h" marks a crawl whose XP or reward touches level 30, 35, 40 or 45.

| Crawl | Trio | Rank | Place | D | Levels | Min | Kills | Kill XP (lv) | Reward (lv) | Share lv | Share raw |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 10-31 00:12 | RNG/MAG/BER | 0 | Befallen | 4 | 15-18 | 13.1 | 71 | 2.24 | 0.38 | 0.170 | 0.205 |
| 10-31 00:29 | RNG/MAG/BER | 0 | Befallen | 4 | 18-20 | 9.6 | 70 | 1.69 | 0.31 | 0.183 | 0.208 |
| 11-01 14:26 | RNG/MAG/BER | 0 | Kedge Keep | 0 | 38-40 | 18.2 | 77 | 1.49 | 0.16 | 0.107 | 0.126 |
| 11-01 14:47 | RNG/MAG/BER | 0 | Kedge Keep | 4 | 40-41 | 31.5 | 83 | 1.49 | 0.40 | 0.268 | 0.307 |
| 11-01 15:22 | RNG/MAG/BER | 0 | Kedge Keep | 4 | 42-43 | 24.1 | 81 | 1.16 | 0.20 | 0.172 | 0.188 |
| 11-02 00:06 | BRD/MAG/BER | 0 | Plane of Fear | 0 | 46-47 | 14.4 | 91 | 1.23 | 0.23 | 0.187 | 0.208 |
| 11-02 00:23 | BRD/MAG/BER | 0 | Plane of Fear | 1 | 47-48 | 14.2 | 90 | 1.13 | 0.20 | 0.177 | 0.199 |
| 11-10 17:25 | SHD/SHM/WIZ | 1 | Befallen | 4 | 2-11 | 50.4 | 127 | 8.88 | 0.59 | 0.066 | 0.121 |
| 11-10 18:20 | SHD/SHM/WIZ | 1 | Befallen | 4 | 11-14 | 17 | 75 | 2.34 | 0.38 | 0.162 | 0.206 |
| 11-10 18:39 | SHD/SHM/WIZ | 1 | Befallen | 4 | 14-16 | 13.1 | 77 | 1.58 | 0.24 | 0.152 | 0.185 |
| 11-10 18:53 | SHD/SHM/WIZ | 1 | Befallen | 4 | 16-17 | 11.5 | 82 | 1.22 | 0.23 | 0.189 | 0.202 |
| 11-10 19:10 | SHD/SHM/WIZ | 1 | Befallen | 4 | 17-19 | 13.2 | 71 | 1.11 | 0.21 | 0.189 | 0.217 |
| 11-10 19:26 | SHD/SHM/WIZ | 1 | Befallen | 4 | 19-20 | 12.1 | 70 | 1.02 | 0.21 | 0.206 | 0.222 |
| 11-10 23:33 | SHD/SHM/WIZ | 1 | Nagafen's Lair | 1 | 31-33 | 29.7 | 54 | 1.80 | 0.33 | 0.183 | 0.203 |
| 11-11 02:44 | SHD/SHM/WIZ | 1 | Kedge Keep | 4 | 36-38 | 28.3 | 63 | 1.77 | 0.33 | 0.186 | 0.206 |
| 11-11 03:20 | SHD/SHM/WIZ | 1 | Kedge Keep | 4 | 38-39 | 26.5 | 65 | 1.15 | 0.21 | 0.183 | 0.190 |
| 11-11 04:28 | SHD/SHM/WIZ | 1 | Kedge Keep | 1 | 41-42 | 14.1 | 58 | 0.81 | 0.15 | 0.185 | 0.202 |
| 11-11 05:43 | SHD/SHM/WIZ | 1 | Kedge Keep | 3 | 44-45 | 16.6 | 66 | 0.70 | 0.13 | 0.186 | 0.193 |
| 11-11 06:03 | SHD/SHM/WIZ | 1 | Kedge Keep | 2 | 45-46 | 13.2 | 60 | 0.67 | 0.18 | 0.269 | 0.293 |
| 11-11 12:40 | ? | 1 | Befallen | 2 | 5-10 | 17.1 | 87 | 5.14 | 0.52 | 0.101 | 0.137 |
| 11-11 12:58 | PAL/MNK/ENC | 1 | Befallen | 2 | 11-14 | 10.8 | 75 | 2.85 | 0.46 | 0.161 | 0.203 |
| 11-11 13:10 | PAL/MNK/ENC | 1 | Befallen | 4 | 14-17 | 14.1 | 68 | 2.27 | 0.37 | 0.163 | 0.196 |
| 11-11 13:35 | PAL/MNK/ENC | 1 | Befallen | 4 | 17-19 | 13.8 | 70 | 1.77 | 0.33 | 0.186 | 0.217 |
| 11-11 13:58 | PAL/MNK/ENC | 1 | Estate of Unrest | 2 | 19-21 | 12.9 | 67 | 1.82 | 0.31 | 0.170 | 0.207 |
| 11-11 14:14 | PAL/MNK/ENC | 1 | Estate of Unrest | 4 | 21-23 | 16.6 | 59 | 1.47 | 0.39 | 0.265 | 0.276 |
| 11-11 14:49 | PAL/MNK/ENC | 1 | Estate of Unrest | 4 | 25-26 | 13.5 | 69 | 1.07 | 0.22 | 0.206 | 0.222 |
| 11-11 15:08 | PAL/MNK/ENC | 1 | Castle of Mistmoore | 4 | 26-29 | 34.4 | 113 | 3.10 | 0.51 | 0.165 | 0.190 |
| 11-11 15:46 | PAL/MNK/ENC | 1 | Castle of Mistmoore | 4 | 30-31 | 20 | 78 | 1.74 | 0.47 | 0.270 | 0.304 |
| 11-11 16:29 | PAL/MNK/ENC | 1 | Castle of Mistmoore | 4 | 32-33 | 22 | 93 | 1.57 | 0.34 | 0.217 | 0.237 |
| 11-11 16:58 | PAL/MNK/ENC | 1 | Lair of the Splitpaw | 4 | 34-35 | 33.3 | 83 | 1.76 | 0.42 | 0.239 | 0.276 |
| 11-11 17:51 | PAL/MNK/ENC | 1 | Lair of the Splitpaw | 4 | 36-37 | 26.3 | 83 | 1.29 | 0.33 | 0.256 | 0.263 |
| 11-11 19:20 | PAL/MNK/ENC | 1 | Kedge Keep | 2 | 40-41 | 19.4 | 61 | 1.18 | 0.41 | 0.347 | 0.372 |
| 11-11 20:02 | PAL/MNK/ENC | 1 | Kedge Keep | 4 | 41-42 | 25.2 | 62 | 1.14 | 0.22 | 0.193 | 0.208 |
| 11-11 20:45 | PAL/MNK/ENC | 1 | Kedge Keep | 4 | 43-44 | 26.1 | 69 | 0.98 | 0.19 | 0.194 | 0.218 |
| 11-12 01:51 | RNG/DRU/BRD | 1 | Befallen | 1 | 2-10 | 22.3 | 117 | 8.42 | 0.57 | 0.068 | 0.126 |
| 11-12 02:14 | RNG/DRU/BRD | 1 | Befallen | 4 | 11-14 | 12.9 | 75 | 2.93 | 0.45 | 0.154 | 0.200 |
| 11-12 02:28 | RNG/DRU/BRD | 1 | Befallen | 4 | 14-16 | 11.6 | 69 | 1.99 | 0.39 | 0.196 | 0.227 |
| 11-12 02:40 | RNG/DRU/BRD | 1 | Befallen | 4 | 17-18 | 12.8 | 70 | 1.88 | 0.30 | 0.160 | 0.193 |
| 11-12 02:57 | RNG/DRU/BRD | 1 | Befallen | 4 | 19-20 | 12.7 | 71 | 1.59 | 0.27 | 0.170 | 0.195 |
| 11-12 03:11 | RNG/DRU/BRD | 1 | Estate of Unrest | 4 | 21-22 | 11.9 | 65 | 1.40 | 0.27 | 0.193 | 0.208 |
| 11-12 03:24 | RNG/DRU/BRD | 1 | Estate of Unrest | 4 | 22-24 | 14.7 | 66 | 1.29 | 0.21 | 0.163 | 0.181 |
| 11-12 10:37 | RNG/DRU/BRD | 1 | Estate of Unrest | 4 | 24-25 | 14.3 | 63 | 1.34 | 0.25 | 0.187 | 0.194 |
| 11-12 11:01 | RNG/DRU/BRD | 1 | Castle of Mistmoore | 4 | 25-28 | 40.7 | 98 | 2.88 | 0.52 | 0.181 | 0.214 |
| 11-12 11:44 | RNG/DRU/BRD | 1 | Castle of Mistmoore | 4 | 29-31 | 29.4 | 96 | 2.27 | 0.56 | 0.247 | 0.279 |
| 11-12 13:06 | RNG/DRU/BRD | 1 | Kedge Keep | 4 | 34-36 | 32.9 | 61 | 2.25 | 0.51 | 0.227 | 0.274 |
| 11-12 13:50 | RNG/DRU/BRD | 1 | Kedge Keep | 4 | 36-38 | 35.8 | 53 | 1.59 | 0.32 | 0.201 | 0.213 |
| 11-12 14:27 | RNG/DRU/BRD | 1 | Kedge Keep | 4 | 38-40 | 25 | 55 | 1.25 | 0.15 | 0.120 | 0.137 |
| 11-12 15:56 | RNG/DRU/BRD | 1 | Kedge Keep | 4 | 40-41 | 34.8 | 63 | 1.25 | 0.38 | 0.304 | 0.337 |
| 11-12 16:35 | RNG/DRU/BRD | 1 | Kedge Keep | 2 | 41-42 | 15.6 | 56 | 0.79 | 0.14 | 0.177 | 0.181 |
| 11-12 16:56 | RNG/DRU/BRD | 1 | Kedge Keep | 4 | 42-43 | 26.1 | 63 | 0.84 | 0.16 | 0.190 | 0.198 |
| 11-12 17:25 | RNG/DRU/BRD | 1 | Kedge Keep | 4 | 43-44 | 16.2 | 68 | 0.70 | 0.14 | 0.200 | 0.215 |
| 11-12 23:31 | WAR/CLR/ROG | 1 | Befallen | 2 | 4-11 | 27 | 122 | 7.69 | 0.64 | 0.083 | 0.139 |
| 11-13 00:00 | WAR/CLR/ROG | 1 | Befallen | 4 | 12-15 | 17.3 | 68 | 2.57 | 0.40 | 0.156 | 0.198 |
| 11-13 00:19 | WAR/CLR/ROG | 1 | Befallen | 4 | 15-17 | 17.3 | 67 | 2.39 | 0.37 | 0.155 | 0.195 |
| 11-13 00:46 | WAR/CLR/ROG | 1 | Befallen | 4 | 18-20 | 16.7 | 69 | 1.86 | 0.32 | 0.172 | 0.199 |
| 11-13 01:05 | WAR/CLR/ROG | 1 | Estate of Unrest | 4 | 20-22 | 17.5 | 64 | 1.91 | 0.36 | 0.188 | 0.215 |
| 11-13 01:39 | WAR/CLR/ROG | 1 | Estate of Unrest | 4 | 22-24 | 15.7 | 62 | 1.36 | 0.24 | 0.176 | 0.195 |
| 11-13 01:55 | WAR/CLR/ROG | 1 | Estate of Unrest | 4 | 24-25 | 14.1 | 65 | 1.39 | 0.26 | 0.187 | 0.205 |
| 11-13 10:26 | WAR/CLR/ROG | 1 | Castle of Mistmoore | 4 | 26-28 | 35.4 | 84 | 2.22 | 0.39 | 0.176 | 0.206 |
| 11-13 11:03 | WAR/CLR/ROG | 1 | Castle of Mistmoore | 4 | 28-30 | 29 | 78 | 1.91 | 0.25 | 0.131 | 0.141 |
| 11-13 16:18 | WAR/CLR/ROG | 1 | Kedge Keep | 4 | 39-40 | 41 | 68 | 1.73 | 0.25 | 0.145 | 0.159 |
| 11-13 17:23 | WAR/CLR/ROG | 1 | Kedge Keep | 4 | 41-42 | 34.3 | 63 | 1.23 | 0.23 | 0.187 | 0.204 |
| 11-13 18:42 | WAR/CLR/ROG | 1 | Kedge Keep | 4 | 42-43 | 32.9 | 55 | 0.95 | 0.17 | 0.179 | 0.191 |
| 11-13 19:18 | WAR/CLR/ROG | 1 | Kedge Keep | 4 | 43-44 | 26.6 | 56 | 0.87 | 0.17 | 0.195 | 0.207 |
| 11-13 19:51 | WAR/CLR/ROG | 1 | Kedge Keep | 4 | 44-45 | 23.8 | 60 | 0.74 | 0.11 | 0.149 | 0.157 |
| 11-13 20:19 | WAR/CLR/ROG | 1 | Kedge Keep | 4 | 45-46 | 28.8 | 55 | 0.66 | 0.24 | 0.364 | 0.390 |
| 11-13 21:16 | WAR/CLR/ROG | 1 | Plane of Hate | 4 | 46-49 | 140 | 155 | 2.67 | 0.50 | 0.187 | 0.227 |
| 11-14 00:54 | NEC/MAG/BST | 1 | Befallen | 1 | 3-12 | 31.1 | 134 | 9.22 | 0.70 | 0.076 | 0.140 |
| 11-14 01:29 | NEC/MAG/BST | 1 | Befallen | 4 | 13-15 | 20.6 | 77 | 2.97 | 0.45 | 0.152 | 0.214 |
| 11-14 01:55 | NEC/MAG/BST | 1 | Befallen | 4 | 16-18 | 16.8 | 67 | 2.20 | 0.38 | 0.173 | 0.204 |
| 11-14 02:22 | NEC/MAG/BST | 1 | Befallen | 4 | 19-20 | 13.7 | 72 | 1.49 | 0.26 | 0.174 | 0.191 |
| 11-14 02:37 | NEC/MAG/BST | 1 | Estate of Unrest | 4 | 20-22 | 15.8 | 75 | 1.79 | 0.35 | 0.196 | 0.216 |
| 11-14 10:36 | NEC/MAG/BST | 1 | Estate of Unrest | 4 | 23-24 | 17.5 | 71 | 1.45 | 0.26 | 0.179 | 0.191 |
| 11-14 11:05 | NEC/MAG/BST | 1 | Estate of Unrest | 4 | 24-25 | 12.4 | 67 | 1.21 | 0.24 | 0.198 | 0.219 |
| 11-14 11:25 | NEC/MAG/BST | 1 | Castle of Mistmoore | 4 | 26-28 | 35.1 | 100 | 2.85 | 0.52 | 0.182 | 0.220 |
| 11-15 10:33 | NEC/MAG/BST | 1 | Castle of Mistmoore | 4 | 29-31 | 29.4 | 94 | 2.08 | 0.50 | 0.240 | 0.270 |
| 11-15 11:12 | NEC/MAG/BST | 1 | Castle of Mistmoore | 4 | 32-33 | 18.1 | 78 | 1.41 | 0.26 | 0.184 | 0.197 |
| 11-15 11:39 | NEC/MAG/BST | 1 | Castle of Mistmoore | 4 | 33-35 | 21.5 | 87 | 1.35 | 0.17 | 0.126 | 0.143 |
| 11-15 14:00 | NEC/MAG/BST | 1 | Kedge Keep | 4 | 37-39 | 36.3 | 63 | 1.60 | 0.31 | 0.194 | 0.210 |
| 11-15 14:43 | NEC/MAG/BST | 1 | Kedge Keep | 4 | 39-41 | 30.9 | 57 | 1.42 | 0.38 | 0.268 | 0.302 |
| 11-15 21:34 | NEC/MAG/BST | 1 | Kedge Keep | 4 | 41-42 | 24.4 | 60 | 1.08 | 0.23 | 0.213 | 0.224 |
| 11-15 23:47 | NEC/MAG/BST | 1 | Plane of Hate | 4 | 46-48 | 151.3 | 156 | 2.84 | 0.53 | 0.187 | 0.230 |
| 11-16 17:40 | SHD/ROG/BER | 2 | Befallen | 1 | 2-11 | 21.6 | 134 | 9.64 | 0.63 | 0.065 | 0.130 |
| 11-16 18:03 | SHD/ROG/BER | 2 | Befallen | 1 | 12-14 | 9.6 | 75 | 2.19 | 0.37 | 0.169 | 0.205 |
| 11-16 18:16 | SHD/ROG/BER | 2 | Befallen | 2 | 15-16 | 9.3 | 75 | 1.97 | 0.29 | 0.147 | 0.190 |
| 11-16 18:26 | SHD/ROG/BER | 2 | Befallen | 1 | 17-18 | 7.7 | 70 | 1.47 | 0.27 | 0.184 | 0.213 |
| 11-16 18:37 | SHD/ROG/BER | 2 | Estate of Unrest | 1 | 19-20 | 10.2 | 70 | 1.74 | 0.31 | 0.178 | 0.209 |
| 11-16 18:48 | SHD/ROG/BER | 2 | Estate of Unrest | 1 | 21-22 | 8.9 | 76 | 1.40 | 0.22 | 0.157 | 0.198 |
| 11-16 18:58 | SHD/ROG/BER | 2 | Estate of Unrest | 0 | 22-23 | 7.9 | 65 | 1.04 | 0.20 | 0.192 | 0.227 |
| 11-16 19:09 | SHD/ROG/BER | 2 | Castle of Mistmoore | 0 | 24-26 | 17.2 | 112 | 2.57 | 0.44 | 0.171 | 0.194 |
| 11-16 19:27 | SHD/ROG/BER | 2 | Castle of Mistmoore | 0 | 27-28 | 14 | 107 | 1.90 | 0.32 | 0.168 | 0.188 |
| 11-16 19:42 | SHD/ROG/BER | 2 | Castle of Mistmoore | 0 | 29-30 | 12.5 | 110 | 1.51 | 0.22 | 0.146 | 0.153 |
| 11-16 19:57 | SHD/ROG/BER | 2 | Kedge Keep | 0 | 31-33 | 19.3 | 60 | 2.25 | 0.43 | 0.191 | 0.223 |
| 11-16 20:18 | SHD/ROG/BER | 2 | Kedge Keep | 0 | 33-35 | 27.3 | 59 | 1.95 | 0.25 | 0.128 | 0.137 |
| 11-16 20:48 | SHD/ROG/BER | 2 | Kedge Keep | 0 | 35-37 | 15.4 | 57 | 1.51 | 0.29 | 0.192 | 0.210 |
| 11-16 21:05 | SHD/ROG/BER | 2 | Kedge Keep | 0 | 37-38 | 14 | 56 | 1.24 | 0.24 | 0.194 | 0.221 |
| 11-16 21:31 | SHD/ROG/BER | 2 | Ruins of Old Guk | 1 | 39-40 | 25.5 | 118 | 1.13 | 0.14 | 0.124 | 0.138 |
| 11-16 23:00 | SHD/ROG/BER | 2 | Kedge Keep | 0 | 43-44 | 12.1 | 54 | 0.58 | 0.13 | 0.224 | 0.231 |
| 11-17 00:22 | SHD/ROG/BER | 2 | Kedge Keep | 0 | 46-47 | 11.9 | 58 | 0.41 | 0.08 | 0.195 | 0.206 |
| 11-17 22:59 | WAR/CLR/RNG | 2 | New Sebilis Expedition | 4 | 1-5 | 8.2 | 62 | 4.04 | 0.27 | 0.067 | 0.139 |
| 11-17 23:08 | WAR/CLR/RNG | 2 | New Sebilis Expedition | 4 | 5-7 | 8.2 | 71 | 2.22 | 0.29 | 0.131 | 0.196 |
| 11-17 23:23 | WAR/CLR/RNG | 2 | New Sebilis Expedition | 4 | 7-9 | 7.7 | 65 | 1.47 | 0.23 | 0.156 | 0.181 |
| 11-17 23:37 | WAR/CLR/RNG | 2 | Befallen | 4 | 9-13 | 17.6 | 91 | 4.39 | 0.54 | 0.123 | 0.181 |
| 11-17 23:56 | WAR/CLR/RNG | 2 | Befallen | 4 | 14-16 | 17.9 | 70 | 2.32 | 0.38 | 0.164 | 0.202 |
| 11-18 00:16 | WAR/CLR/RNG | 2 | Estate of Unrest | 4 | 17-19 | 14.2 | 74 | 2.41 | 0.43 | 0.178 | 0.211 |
| 11-18 00:32 | WAR/CLR/RNG | 2 | Estate of Unrest | 4 | 20-21 | 12.6 | 68 | 1.85 | 0.34 | 0.184 | 0.224 |
| 11-18 00:47 | WAR/CLR/RNG | 2 | Estate of Unrest | 4 | 22-23 | 12.5 | 65 | 1.53 | 0.26 | 0.170 | 0.189 |
| 11-18 01:02 | WAR/CLR/RNG | 2 | Estate of Unrest | 4 | 24-25 | 9.7 | 62 | 1.12 | 0.24 | 0.214 | 0.226 |
| 11-18 01:17 | WAR/CLR/RNG | 2 | Castle of Mistmoore | 4 | 25-28 | 26.3 | 91 | 2.76 | 0.48 | 0.174 | 0.207 |
| 11-18 01:47 | WAR/CLR/RNG | 2 | Castle of Mistmoore | 4 | 28-30 | 22.7 | 79 | 1.85 | 0.24 | 0.130 | 0.141 |
| 11-18 13:34 | WAR/CLR/RNG | 2 | Nagafen's Lair | 4 | 32-34 | 39.6 | 60 | 2.11 | 0.17 | 0.081 | 0.096 |
| 11-18 15:10 | WAR/CLR/RNG | 2 | Kedge Keep | 4 | 38-39 | 29.7 | 58 | 1.59 | 0.25 | 0.157 | 0.175 |
| 11-18 15:43 | WAR/CLR/RNG | 2 | Kedge Keep | 4 | 40-41 | 31.8 | 52 | 1.26 | 0.39 | 0.310 | 0.339 |
| 11-18 16:46 | WAR/CLR/RNG | 2 | Kedge Keep | 0 | 41-42 | 15.5 | 59 | 0.81 | 0.15 | 0.185 | 0.191 |
| 11-18 17:03 | WAR/CLR/RNG | 2 | Kedge Keep | 0 | 42-43 | 13.1 | 61 | 0.75 | 0.16 | 0.213 | 0.226 |
| 11-18 22:08 | WAR/CLR/RNG | 2 | Kedge Keep | 1 | 43-44 | 21.9 | 56 | 0.78 | 0.15 | 0.192 | 0.204 |
| 11-18 23:15 | WAR/CLR/RNG | 2 | Plane of Fear | 0 | 46-47 | 23.5 | 78 | 1.02 | 0.20 | 0.196 | 0.221 |
| 11-18 23:41 | WAR/CLR/RNG | 2 | Plane of Fear | 0 | 47-48 | 19.4 | 79 | 0.90 | 0.18 | 0.200 | 0.223 |
| 11-19 01:29 | ? | 2 | New Sebilis Expedition | 4 | 1-5 | 15.6 | 70 | 4.24 | 0.22 | 0.052 | 0.111 |
| 11-19 10:58 | DRU/BRD/NEC | 2 | New Sebilis Expedition | 4 | 7-8 | 7.3 | 52 | 1.40 | 0.22 | 0.157 | 0.190 |
| 11-19 18:00 | DRU/BRD/NEC | 2 | Befallen | 4 | 10-14 | 28.7 | 106 | 4.50 | 0.58 | 0.129 | 0.196 |
| 11-19 21:01 | DRU/BRD/NEC | 2 | Befallen | 4 | 15-17 | 16.3 | 78 | 2.08 | 0.38 | 0.183 | 0.205 |
| 11-19 21:25 | DRU/BRD/NEC | 2 | Befallen | 4 | 18-19 | 13.5 | 68 | 1.71 | 0.31 | 0.181 | 0.200 |
| 11-19 23:11 | DRU/BRD/NEC | 2 | Estate of Unrest | 4 | 24-25 | 19.1 | 66 | 1.33 | 0.25 | 0.188 | 0.197 |
| 11-20 00:59 | DRU/BRD/NEC | 2 | Castle of Mistmoore | 4 | 29-31 | 33.6 | 104 | 2.18 | 0.56 | 0.257 | 0.293 |
| 11-20 01:35 | DRU/BRD/NEC | 2 | Castle of Mistmoore | 0 | 32-33 | 11.5 | 104 | 1.17 | 0.22 | 0.188 | 0.202 |
| 11-20 01:50 | DRU/BRD/NEC | 2 | Kedge Keep | 0 | 33-35 | 25.7 | 66 | 1.94 | 0.27 | 0.139 | 0.153 |
| 11-20 16:06 | DRU/BRD/NEC | 2 | Kedge Keep | 0 | 35-37 | 22.1 | 57 | 1.61 | 0.33 | 0.205 | 0.226 |
| 11-20 16:36 | DRU/BRD/NEC | 2 | Kedge Keep | 0 | 37-39 | 20.9 | 55 | 1.31 | 0.24 | 0.183 | 0.210 |
| 11-20 16:59 | DRU/BRD/NEC | 2 | Kedge Keep | 0 | 39-40 | 17.9 | 60 | 1.09 | 0.14 | 0.128 | 0.141 |
| 11-20 17:27 | DRU/BRD/NEC | 2 | Kedge Keep | 0 | 40-41 | 15.9 | 55 | 0.89 | 0.28 | 0.315 | 0.333 |
| 11-20 17:47 | DRU/BRD/NEC | 2 | Kedge Keep | 0 | 41-42 | 13.8 | 60 | 0.83 | 0.15 | 0.181 | 0.189 |
| 11-20 18:04 | DRU/BRD/NEC | 2 | Kedge Keep | 0 | 42-43 | 14.9 | 56 | 0.73 | 0.14 | 0.192 | 0.205 |
| 11-21 09:56 | DRU/BRD/NEC | 2 | Ruins of Old Guk | 2 | 44-45 | 20 | 126 | 0.53 | 0.10 | 0.189 | 0.196 |
| 11-21 10:19 | DRU/BRD/NEC | 2 | Kedge Keep | 4 | 45-46 | 21.9 | 65 | 0.70 | 0.21 | 0.300 | 0.325 |
| 11-22 18:24 | DRU/BRD/NEC | 2 | Plane of Fear | 1 | 46-47 | 22.9 | 84 | 1.05 | 0.21 | 0.200 | 0.214 |
| 11-22 20:14 | MNK/SHM/MAG | 2 | New Sebilis Expedition | 4 | 1-5 | 10 | 66 | 4.44 | 0.31 | 0.070 | 0.134 |
| 11-22 20:27 | MNK/SHM/MAG | 2 | New Sebilis Expedition | 4 | 5-7 | 7.2 | 68 | 1.90 | 0.25 | 0.132 | 0.181 |
| 11-22 20:35 | MNK/SHM/MAG | 2 | New Sebilis Expedition | 4 | 7-9 | 6.3 | 57 | 1.38 | 0.22 | 0.159 | 0.174 |
| 11-22 20:45 | MNK/SHM/MAG | 2 | Befallen | 4 | 9-14 | 26.3 | 110 | 5.14 | 0.66 | 0.128 | 0.195 |
| 11-22 21:52 | MNK/SHM/MAG | 2 | Befallen | 4 | 15-17 | 15.6 | 75 | 2.34 | 0.40 | 0.171 | 0.204 |
| 11-22 22:10 | MNK/SHM/MAG | 2 | Befallen | 4 | 18-19 | 9.7 | 76 | 1.47 | 0.28 | 0.190 | 0.205 |
| 11-22 22:22 | MNK/SHM/MAG | 2 | Estate of Unrest | 4 | 19-21 | 14.3 | 66 | 1.90 | 0.33 | 0.174 | 0.208 |
| 11-22 22:38 | MNK/SHM/MAG | 2 | Estate of Unrest | 4 | 22-23 | 10.4 | 65 | 1.50 | 0.26 | 0.173 | 0.192 |
| 11-22 23:06 | MNK/SHM/MAG | 2 | Estate of Unrest | 4 | 25-26 | 12.7 | 67 | 1.12 | 0.21 | 0.187 | 0.196 |
| 11-22 23:24 | MNK/SHM/MAG | 2 | Castle of Mistmoore | 4 | 26-29 | 22.8 | 104 | 2.83 | 0.39 | 0.138 | 0.157 |
| 11-22 23:51 | MNK/SHM/MAG | 2 | Castle of Mistmoore | 4 | 30-32 | 20.1 | 109 | 2.10 | 0.49 | 0.233 | 0.280 |
| 11-23 00:12 | MNK/SHM/MAG | 2 | Castle of Mistmoore | 4 | 32-34 | 16.6 | 105 | 1.63 | 0.31 | 0.190 | 0.209 |
| 11-23 00:38 | MNK/SHM/MAG | 2 | Castle of Mistmoore | 4 | 34-35 | 16 | 96 | 1.26 | 0.33 | 0.262 | 0.291 |
| 11-23 00:58 | MNK/SHM/MAG | 2 | Kedge Keep | 2 | 36-38 | 15.3 | 62 | 1.88 | 0.35 | 0.186 | 0.210 |
| 11-23 01:15 | MNK/SHM/MAG | 2 | Kedge Keep | 2 | 38-39 | 14.3 | 61 | 1.53 | 0.15 | 0.098 | 0.115 |
| 11-23 01:33 | MNK/SHM/MAG | 2 | Kedge Keep | 2 | 40-41 | 10.9 | 55 | 1.09 | 0.36 | 0.330 | 0.364 |
| 11-23 01:49 | MNK/SHM/MAG | 2 | Kedge Keep | 2 | 41-42 | 12.4 | 58 | 1.04 | 0.21 | 0.202 | 0.212 |
| 11-23 11:54 | MNK/SHM/MAG | 2 | Kedge Keep | 2 | 42-43 | 13.4 | 58 | 0.87 | 0.17 | 0.195 | 0.201 |
| 11-23 12:28 | MNK/SHM/MAG | 2 | Kedge Keep | 2 | 43-44 | 10.7 | 56 | 0.72 | 0.13 | 0.181 | 0.184 |
| 11-23 13:39 | MNK/SHM/MAG | 2 | Plane of Fear | 2 | 46-47 | 25.9 | 79 | 1.22 | 0.24 | 0.197 | 0.220 |
| 11-23 16:04 | PAL/WIZ/BER | 2 | New Sebilis Expedition | 4 | 1-5 | 12.7 | 68 | 4.53 | 0.33 | 0.073 | 0.136 |
| 11-23 16:18 | PAL/WIZ/BER | 2 | New Sebilis Expedition | 4 | 5-7 | 8.8 | 67 | 1.91 | 0.26 | 0.136 | 0.175 |
| 11-23 16:28 | PAL/WIZ/BER | 2 | New Sebilis Expedition | 4 | 8-9 | 7.4 | 45 | 1.24 | 0.21 | 0.169 | 0.176 |
| 11-23 16:40 | PAL/WIZ/BER | 2 | Befallen | 4 | 9-14 | 28.1 | 96 | 4.95 | 0.65 | 0.131 | 0.193 |
| 11-23 17:45 | PAL/WIZ/BER | 2 | Estate of Unrest | 4 | 18-20 | 18.9 | 64 | 2.56 | 0.44 | 0.172 | 0.205 |
| 11-23 18:30 | PAL/WIZ/BER | 2 | Estate of Unrest | 4 | 23-24 | 18.4 | 62 | 1.38 | 0.28 | 0.203 | 0.217 |
| 11-23 19:26 | PAL/WIZ/BER | 2 | Estate of Unrest | 4 | 24-25 | 13 | 65 | 1.16 | 0.22 | 0.190 | 0.204 |
| 11-23 19:44 | PAL/WIZ/BER | 2 | Castle of Mistmoore | 4 | 26-28 | 28.1 | 98 | 2.84 | 0.50 | 0.176 | 0.208 |
| 11-23 20:14 | PAL/WIZ/BER | 2 | Castle of Mistmoore | 4 | 29-31 | 27.9 | 93 | 2.09 | 0.53 | 0.254 | 0.282 |
| 11-23 20:54 | PAL/WIZ/BER | 2 | Castle of Mistmoore | 4 | 32-33 | 20.8 | 96 | 1.56 | 0.29 | 0.186 | 0.207 |
| 11-23 21:19 | PAL/WIZ/BER | 2 | Castle of Mistmoore | 4 | 33-35 | 23.1 | 95 | 1.27 | 0.14 | 0.110 | 0.123 |
| 11-23 21:48 | PAL/WIZ/BER | 2 | Ruins of Old Guk | 2 | 35-37 | 28.1 | 135 | 2.27 | 0.53 | 0.233 | 0.268 |
| 11-23 22:21 | PAL/WIZ/BER | 2 | Nagafen's Lair | 2 | 38-39 | 19.5 | 60 | 1.04 | 0.21 | 0.202 | 0.226 |
| 11-23 22:46 | PAL/WIZ/BER | 2 | Kedge Keep | 2 | 39-40 | 22.4 | 58 | 1.37 | 0.21 | 0.153 | 0.164 |
| 11-23 23:14 | PAL/WIZ/BER | 2 | Kedge Keep | 0 | 40-41 | 13.8 | 59 | 0.82 | 0.16 | 0.195 | 0.195 |
| 11-23 23:43 | PAL/WIZ/BER | 2 | Nagafen's Lair | 2 | 41-42 | 12.9 | 62 | 0.66 | 0.14 | 0.212 | 0.213 |
| 11-24 00:20 | PAL/WIZ/BER | 2 | Kedge Keep | 2 | 42-43 | 16.6 | 55 | 0.84 | 0.15 | 0.179 | 0.187 |
| 11-24 00:40 | PAL/WIZ/BER | 2 | Kedge Keep | 1 | 43-44 | 13.4 | 56 | 0.70 | 0.14 | 0.200 | 0.210 |
| 11-24 01:29 | PAL/WIZ/BER | 2 | Plane of Fear | 1 | 46-47 | 21.2 | 85 | 1.12 | 0.22 | 0.196 | 0.220 |
| 11-24 17:46 | PAL/WIZ/BER | 2 | Plane of Hate | 1 | 47-49 | 77.5 | 155 | 1.86 | 0.35 | 0.188 | 0.215 |
| 11-24 19:43 | ? | 3 | New Sebilis Expedition | 4 | 1-3 | 6.9 | 47 | 3.03 | 0.16 | 0.053 | 0.113 |
| 11-24 19:53 | RNG/ENC/BST | 3 | New Sebilis Expedition | 4 | 4-6 | 8.6 | 68 | 2.38 | 0.28 | 0.118 | 0.157 |
| 11-24 20:04 | RNG/ENC/BST | 3 | New Sebilis Expedition | 4 | 6-8 | 7.6 | 66 | 1.67 | 0.28 | 0.168 | 0.183 |
| 11-24 20:13 | RNG/ENC/BST | 3 | New Sebilis Expedition | 4 | 8-10 | 6.4 | 49 | 1.09 | 0.18 | 0.165 | 0.182 |
| 11-24 20:20 | RNG/ENC/BST | 3 | New Sebilis Expedition | 4 | 10-11 | 6.1 | 56 | 0.81 | 0.14 | 0.173 | 0.184 |
| 11-24 20:29 | RNG/ENC/BST | 3 | Befallen | 4 | 11-14 | 22 | 87 | 3.56 | 0.53 | 0.149 | 0.204 |
| 11-24 21:00 | RNG/ENC/BST | 3 | Befallen | 4 | 15-17 | 13.2 | 77 | 2.01 | 0.34 | 0.169 | 0.200 |
| 11-24 21:19 | RNG/ENC/BST | 3 | Befallen | 4 | 17-19 | 13.2 | 68 | 1.55 | 0.29 | 0.187 | 0.216 |
| 11-24 21:45 | RNG/ENC/BST | 3 | Befallen | 4 | 19-20 | 11.8 | 71 | 1.41 | 0.26 | 0.184 | 0.211 |
| 11-24 22:17 | RNG/ENC/BST | 3 | Estate of Unrest | 4 | 23-24 | 15.3 | 66 | 1.29 | 0.24 | 0.186 | 0.207 |
| 11-24 22:36 | RNG/ENC/BST | 3 | Estate of Unrest | 4 | 24-25 | 13.6 | 64 | 1.06 | 0.19 | 0.179 | 0.187 |
| 11-24 22:54 | RNG/ENC/BST | 3 | Estate of Unrest | 4 | 25-26 | 13.4 | 66 | 1.00 | 0.21 | 0.210 | 0.230 |
| 11-25 00:26 | RNG/ENC/BST | 3 | Castle of Mistmoore | 4 | 28-30 | 30.8 | 102 | 2.05 | 0.46 | 0.224 | 0.253 |
| 11-25 01:06 | RNG/ENC/BST | 3 | Castle of Mistmoore | 4 | 31-33 | 24.6 | 107 | 1.78 | 0.33 | 0.185 | 0.214 |
| 11-25 01:38 | RNG/ENC/BST | 3 | Castle of Mistmoore | 4 | 33-34 | 29.9 | 104 | 1.31 | 0.25 | 0.191 | 0.211 |