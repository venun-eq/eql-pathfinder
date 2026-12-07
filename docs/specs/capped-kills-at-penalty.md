# A capped kill fills the same share of the bar at every rank

**Draft** (12-06, the lead, from a check of the user's log against a Reddit thread and Daybreak's Kunark FAQ). Nothing is
built yet. Its row is in the queue's Inbox.

## Why

The game limits how much of a level one kill can give: about 9% of the level, up to level 15. That limit is the same
share of the bar at every reincarnation rank. The app scales every kill by the XP penalty, including the capped ones,
so wherever it moves a kill, a run or a level's hours from one rank to another, the low levels come out wrong.

**What the player sees today** (the numbers are made up; the pages are real):
- After a reincarnation to +30% XP to level, hours to go at levels 1 to 15 assume every level takes 1.3 times the
  kills. Most of the XP at levels 1 to 5 comes from capped kills, which don't slow down at all, so those levels really
  take about 1.1 times the kills.
- A run at level 8 at +10% is judged against earlier runs at +30%. Their capped kills (9.09%) are scaled to 10.7% at
  +10%, more than any kill at 8 can give. The new run's own capped kills read 9.09%, so it can read
  "low XP per kill" when it gave exactly what the game allows.
- A relevel's levels 1 to 15, compared with one at another rank, look further apart than they were.

**After:** a capped kill counts as a capped kill at every rank, and only the kills under the cap are scaled. Hours at
levels 1 to 15 grow by the share of the XP that isn't capped. XP per kill at those levels is judged with the cap in
mind. Nothing new is drawn. Fewer levels read slower than they will play.

## What the user's log shows (checked 12-06)

About 41,000 kills from levels 1 to 49 with their % of the bar, at class ranks 0 to 3, bonus XP events left out,
from `pathfinder.db` (`kills.pct`).

**Under the cap, the penalty is exact.** The same mob, level, zone and difficulty, solo:

| Ranks | Kills fill | Expected | Cells |
|---|---|---|---|
| 0 → 1 | 0.9090 | 1/1.1 = 0.9091 | 65 |
| 0 → 2 | 0.8334 | 1/1.2 = 0.8333 | 69 |
| 0 → 3 | 0.7696 | 1/1.3 = 0.7692 | 51 |
| 1 → 2, 2 → 3 | 0.9167, 0.9231 | as expected | 650 together |

Two mixed trios (ranks 2/2/1 and 3/2/2) filled at their highest class's rate.

**The cap**, the most one kill filled, identical at ranks 0 to 3 and at D0, D1, D2 and D4 (about 650 capped kills at
ranks 1 to 3):

| Level | 1 | 2 | 3 | 4 | 5 | 6–7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 | 15 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Cap, % of the bar | 8.900 | 8.986 | 8.995 | 8.997 | 8.998 | 8.999 | 9.090 | 9.180 | 9.270 | 9.360 | 9.450 | 9.540 | 9.540 seen | 9.630 |

From level 8 the cap climbs 0.09 a level. Level 14's 9.540 is off that line (9.630 expected). That's unexplained, and
it may just be that too few kills there hit the cap. Past 15 no kill reached the cap. Only three kills past 15 filled 9%
or more, all of them named mobs at level 36, one at 13.61%. So the cap ends, or changes, somewhere past 15.

**How much of the XP comes from capped kills** (bar progress, every relevel since the first reincarnation):

| Levels | 1–5 | 6–10 | 11–15 | 16–20 | 21+ |
|---|---|---|---|---|---|
| From capped kills | 68% | 41% | 13% | 0% | 0% |

So at +30% XP to level, the kills a level takes grow by roughly 1.1 times at 1 to 5, 1.18 at 6 to 10, 1.26 at 11 to 15,
and the full 1.3 from 16. These are rough figures from these shares, for sizing.

**Other things the same check found**, kept for whoever builds this:
- Each difficulty step adds 10% of the mob's XP: D0 → D4 is 1.400, over 109 cells in 7 zones. The cap doesn't move with
  difficulty.
- The reward chest at the end of a crawl gives about a fifth of the crawl's kill XP (0.204 over 191 crawls, ranks 0
  to 3). That's the reward-chest rule the app already uses.

## The game's own word

Daybreak's "Rulers of Kunark FAQ" (official EverQuest Legends Discord, #rulers-of-kunark-faq, 11-13, later clarified):
- "The XP modifier for reincarnation is 10% extra experience required to level per reincarnation done."
- "Any time you reincarnate the XP modifier is increased, until it hits its cap of 300% extra experience required."
- "If your loadout includes both classes that have reincarnated and those who haven't it levels at the slowest rate
  among classes in the loadout."
- "This modifier applies to any class for any level previously held prior to a reincarnation."
- A developer's answer forwarded in #dev-comments (11-11): "Reincarnation XP modifier only applies to the levels you
  have earned and reincarnated away before."

So the penalty is a bigger bar, as the app already says (+30% XP to level). The capped kill still reads 8.999% at
every rank, so the per-kill cap grows with the bar. That gives the same reading on every kill as "the kill is divided
by 1.3 and the cap stays", so the app's numbers don't depend on which one it is.

## What already matches, and stays

- **The words:** "+30% XP to level", never "less XP per kill" (design rule 10). The FAQ agrees.
- **+10% per reincarnation, up to +300%:** `Planner.XpMultiplier` is `1 + Math.Min(3.0, 0.1 * rank)` (`Planner.cs:27`).
- **The slowest class sets the trio, and the race doesn't count:** docs/pace.md (`Journeys.Build`, 11-17). The FAQ
  names classes only.
- **Only levels held before a reincarnation:** docs/pace.md, "The XP penalty is by level" (`Incarnation.RankAt`).
- **Counting reincarnations past 3:** the log's ability lines stop at rank 3. That's rank-check's job (queue row 18),
  not this draft's.

## The cause in the code

- No per-kill cap exists anywhere in `src/EqlPathfinder.Engine` (a search on 12-06).
- The penalty is one multiplier per level: `Planner.XpMultiplier`, `Xp.Of` (`Xp.cs:15`), `LevelingSegment.XpAt` and
  `Journey.XpAt`. About 20 files call them. Among them are `RunPace` (XP per kill verdicts), `Journeys` and
  `RelevelPaces` (hours to go, relevel comparisons), `Ask`, `CrawlMatrix` and `CrawlFacts`, `JourneyRace` and
  `LevelRace`, `Campaign`, and the tracker's band, board and cap-route queries.
- Every kill's % is stored raw (`kills.pct`), so a kill's capped or uncapped status is known at view time. Per
  docs/pace.md ("facts raw, adjust at view time"), this change needs nothing new stored.

## Proposal

1. The engine gets the cap by level (the table above) and calls a kill capped when its % is within 0.001 of its
   level's cap.
2. Wherever a kill, a run or a level's hours move from one rank to another, only the uncapped part is scaled. The
   capped part stays as it was. For a level's hours, the multiplier becomes the capped share plus the uncapped share
   times the penalty.
3. Past the levels the table covers, nothing changes: the penalty applies in full.
4. rank-check (row 18) measures the penalty from uncapped kills only. Otherwise its ratios at low levels read near 1.0.

**Open for the architect:**
- **Moving to a higher rank:** a kill capped at the lower rank may fall under the cap at the higher one (the mob's full
  worth isn't in the log). Either keep it capped, which errs a little fast, or use the share-of-capped figures by level
  from the player's own kills at that rank.
- **The community numbers:** sharers send crawl summaries, not kills. Does the job or the view scale shared play at low
  levels by rank? If a capped share would have to be sent, that's a risky row of its own. This draft keeps to the
  player's own numbers and to view-time adjustments.
- **Other players:** is the cap table the same for every player? It's a share of the level, so likely, but it was
  measured on one PC. The 8.900 at level 1 may show the formula.

## Tier, budget, waits for

- **Tier:** standard. The engineer writes the spec's tests and the code, and the architect reviews.
- **Budget:** about 300k est. The architect sizes it, since about 20 files apply the penalty.
- **Words:** no new ones, so no designer, unless the architect finds a page whose words must change.
- **Waits for:** nothing. rank-check (row 18) should come after it, or take point 4 with it.
