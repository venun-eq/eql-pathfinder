# A token run is the whole crawl, however many levels it earns

**Why:** Report #53 on 1.0.1-beta.1: at level 37, Ask offered Ruins of Old Paineel D4 as the Reincarnation Token's run,
"One run at 44 · 70% of a level", 13 minutes. Nobody finishes that crawl in 13 minutes. The run's minutes and XP came
from one level's slice of a finished crawl; the player's only Paineel clear took 68 active minutes and went from 43 to
46. After the fix the token run is that whole crawl: about 68 minutes, and often more than a level of XP, so the run's
line has to read well past one level, and up to the cap.
**Players:** the regular on the beta with a token round open; the player who levels fast in crawls (one clear is two or
three levels for them). Builds on [token-runs.md](token-runs.md) and [token-run-full-clear.md](token-run-full-clear.md):
their words stay except where this page says otherwise. Row 75 (the token chip's wording) stays its own row: the chip
is not changed here.

**Order:** merged after `route-total-says-how-far` lands (it changes `RouteShape.RouteWords`, the totals, home.js,
askroute.js, race.js, campaign.js and DevSnapshots.cs). This branch keeps to the token run's own words and the
placer; the strip change below is the one line in askroute.js, made after that branch is on main.

## What the player sees

Ask → Your route, the run's row (`.askleg`, unchanged classes). The time on the right is the whole clear, plainly:
`68 min`, the same minutes the player's own crawl took, never a level's slice. The line under the name says where the
run is played and how far its XP takes you, in levels as the game counts them (the level you'll be after it).

### Before and after (made-up route, Paineel D4 the token run at 44, numbers made up)

```text
Today
  Ruins of Old Paineel D4 ◆                                        13 min   <- a level's slice of the clear
  One run at 44 · 70% of a level · your visits                              <- a level's XP
  Kedge Keep D1                                                    1.6 h
  Levels 44–48 · your visits

After, a run that earns more than a level
  Ruins of Old Paineel D4 ◆                                        68 min   <- the whole clear
  One run at 44 · reaches 46 · your visits                                  <- the level you'll be after it
  Kedge Keep D1                                                    1.1 h
  Levels 46–48 · your visits                                                <- starts where the run leaves you

After, a run that earns less than a level (unchanged words)
  Castle of Mistmoore D2 ◆                                         31 min
  One run at 44 · 70% of a level · your visits
  Kedge Keep D1                                                    1.5 h
  Levels 44–48 · your visits
```

**The words, by how much the run earns** (the run is played at the tick of its level, so it starts with an empty bar):

| The run's XP | The line |
|---|---|
| Under one level | `One run at 44 · 70% of a level`: to the nearest 10%, at least 10% and **at most 90%**, so a run that doesn't ding never reads as a whole level (today 0.95–0.99 reads "1 level") |
| One level or more | `One run at 44 · reaches 46`: 46 is the level you are in after the run, counted through each level's own bar at the route's XP penalty (rule 10: a bigger bar, the same XP). "Reaches 45" for 1.0–1.99 levels. No "2.1 levels": players count dings, not fractions of bars |
| Crosses the cap, the trio levels on (Campaign's plan) | `One run at 48 · reaches 50 · the rest is banked in 50's bar` (rule 25) |
| Crosses the cap, the trio reincarnates next, or no plan | `One run at 48 · reaches 50`. Nothing about the rest: never "wasted", never levels past the cap |
| Played after the ding (unchanged) | `One run at 50, after the ding · its XP fills 50's bar`, or `One run at 50, after the ding` |

Kunark's cap reads the same with 55 (the cap comes from the data, rule 16).

**The leg after a run.** A run that reaches a later level plays those levels itself: the next leg starts at the level
the run reaches (`Levels 46–48`), its time is what's left of 46 to 48, and its levels/h is over the levels it really
plays. A level the run covers whole is no leg's: never a `0 min` leg (rule 27), never `Levels 44–46` beside a run that
reaches 46. Under one level, as today: the next leg keeps its whole levels and its time is less by what the run gave.

**The strip** (`.askbar`). Under one level, as today: a 24 px `◆` segment on the tick of its level. A run that reaches
a later level takes those levels on the strip: its segment runs from the tick it starts at to the tick of the level it
reaches (44 to 46), at least 24 px, the same colour, `◆` label and 2 px gaps; its `title` is `Ruins of Old Paineel D4 ◆,
one run at 44, reaches 46`. There is still no tick for where in 46's bar the run ends. So the strip never shows 44–46
as empty or as another place's levels.

**Elsewhere:** Home's Where to level and the overlay's Next name the place as today (`… then Ruins of Old Paineel D4
◆`): they carry no run line. The route's total and the token card's `+N min` grow with the whole clear; their words are
other branches' (route-total-says-how-far, row 75).

### States
- **Nothing yet / too little:** A place with no finished clear of yours is offered at its easiest difficulty; its time
  and reach are a guess from your finished crawls at other places within 2 levels, and its line says so. With none of
  those, it is not placed and its chip says it has no numbers. Never a run line from a level's slice.
- **Plenty:** two token runs on one route each say their own `reaches`; a second run that starts inside the first's
  levels is placed at the level the first one reaches.
- **Waiting / wrong:** none new.
- **The window:** `One run at 48 · reaches 50 · the rest is banked in 50's bar · your visits` is the longest line; it
  wraps under the name at 1,150 px and 150% scaling, never over the time.

## Decisions
- User: the line reads `One run at 44 · reaches 46`, not "≈ 2.1 levels"; the strip spans the run's levels (askroute.js).
- Lead: "reaches" is worked out from the clear's XP at THIS relevel's penalty (a bigger bar than when the crawl was played), never from the levels the old crawl gained. Page part (after 8f or now, lead's call): a test that the route's words and total read right with a run spanning 44-46, and that Home, Ask, snapshot and strip agree.

- User, 12-02: (1) a clear Ask's speeds leave out for the nerf is priced at its raw active minutes (68, not 45): no pace drift on it (`AskData.Levels`, `clears`). (2) A token run is offered only at a difficulty the player has FINISHED at that place, else the easiest (D0): `RouteModel.TokenDifficulties`, applied where `RouteShape.Solve`'s token loop picks a place's cell (`Place(match…)`), which took any difficulty before (it chose Paineel D4 with eight unfinished D4 visits). The order of fallbacks for the time is unchanged. (3) A time from the player's crawls at other places says so: the run's source reads "a guess from your crawls at other places near level N" (the reach is borrowed too; the stop is `ratesRough`, so its time and rates print with "≈") (`RouteCell.ClearBorrowed`, `RouteModel.ClearOf`); a clear here from before the nerf reads as "your visits". The designer reviews the wording.

## Cause (step 1)
Found on a copy of the user's database, 12-02. The player's one finished Paineel clear below 50 is in the stored visits (D0, kept, completed, 68 active minutes, 43 to 46), but it was played before the DDD nerf, so `PlayFacts.Segments` leaves it out of Ask's data ("ddd"), as it does every pre-nerf visit where DDD did most of the damage. `PlaceLevels.Runs` is built from the visits Ask keeps, so the place had no clear of its own, and `RouteModel.ClearFor` fell to its third step, the median of your finished crawls anywhere within 2 levels: short crawls elsewhere, 13 minutes, shown as "your visits". The earlier trace read only the kept visits, which is why it saw no clear. Fixed: finished crawls left out for DDD still give `Runs` (their length only, never a speed): `AskData.From(clears:)`, fed from the left-out list by `TrackerService.AskData`. The clear is not scaled by the pace drift (decision 1 of 12-02): 68 reads 68. Also fixed (earlier commits): `RouteShape.Solve` credited a run's XP to at most the level it is played at (`Cover` carries it on), the words could not say the levels it reaches, and the strip drew a run as one level's slice. A place whose only play is a left-out clear gets its `PlaceLevels` from the clear alone (a test has no other kept visit there). A second run inside the first's levels starts, and is shown, at the level the first reaches (`Cover` returns the start, `PlanOf` sets `Level`).

## Done when
- [x] The run's time on Ask's leg is the whole clear (Paineel's 68 min in the report's state, not 13) - seen in main-ask-route-token-over.png
- [x] A run that earns more than a level reads `One run at 44 · reaches 46`, and the next leg reads `Levels 46–48` - seen in main-ask-route-token-over.png
- [x] On the strip, that run's `◆` spans the ticks of 44 to 46, and no part of 44–46 is blank or another leg's - seen in main-ask-route-token-over.png
- [x] A run under a level still reads `70% of a level`; 0.95 of a level reads `90% of a level` - seen in main-ask-route-token-under.png
- [x] A run that crosses 50 for a trio that levels on reads `reaches 50 · the rest is banked in 50's bar`, and with no plan `reaches 50` - seen in main-ask-route-token-cap.png
- [x] No leg reads `0 min` and no leg's levels overlap a run's - seen in main-ask-route-token-over.png

For the engineer (what the player can't see, and why it matters to them): the route solver credits a run's XP to at
most the one level it is played at (`RouteShape.Solve`, "a run's XP saves at most the level it is played at"). With a
whole clear, that would price a three-level run as if it saved one, and start the next leg two levels early. The run's
XP has to carry into the levels after it, through each level's bar at that level's penalty, and `reaches` is that same
answer (rule: one engine answer per shown number; the page never works it out).

## Readers
- A run's reach (`RouteCrawl.Reaches`, `Past`): one engine member, `RouteShape.Cover`; read by `RunLegWords` (Ask's run line), the run's stop (`RouteStop.To`, `Whole`), the strip, Home and the overlay through the same stops, the snapshot's route data.

## Reviews

- architect: 5 must fix (the finished-difficulty and penalty-carry tests could not fail; a second token run inside the first's levels kept the earlier level; no test that the stop spans the run's levels; a left-out clear priced its place only beside a kept visit) and 3 should fix (TokenDifficulties once per place, the strip's words from the stop, no share words on a whole run). All fixed in b626b204..46b3de98; each test seen red with its fix reverted, except `WithNoFinishedCrawl…`, which passes either way (the route picks no D4 run there without the picker either). The lead read the Cover/PlanOf change; no second review, since it only sets the run's own start level.
- designer: 2 must fix (a borrowed time and reach read "a guess from your crawls at other places near level N"; the strip's tick labels overlapped as "4950") and 3 should fix (≈ on a borrowed run's time, the states line, a 767 px shot). All fixed in 4686864b; the strip reads "…45 47 50" (over) and "…45 48 50" (cap). The wording falls within the user's "say so" (12-02).
