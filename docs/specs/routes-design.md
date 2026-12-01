# Routes: level the way you choose, compared band by band

**Design signed off 11-25; build split into drafts** (below). Built behind beta: after the Reddit launch, players' Home and
overlay stay as they are until the whole feature ships together.

Replaces queue rows leveling-follows-play (and its option A), route-options, routes-you-can-shape and
farm-rate-default. Answers reports #12, #20, #22, #23 and #26.

## Why

Every relevel is leveling. "Motes" only means leveling at a harder difficulty, so the motes are worth the extra time.
Today the app gives a whole relevel one word (mostly D4, mostly D0, mixed) and compares only relevels with the same
word. A player who plays D4 to 35 and then fast gets "mostly D4" for most of the relevel, then "mixed" near the end,
and the race has nothing to compare against (#23, #26). The user, 11-25: "It doesn't know what to compare itself to
most of the time."

The user wants:
1. Comparisons that are relevant.
2. To name the dungeons they want, with the app saying when and at what difficulty to run them.
3. To shape and personalize their own routes.

## Decisions (the user, 11-25)

- **Option A (race from the switch) is replaced** by comparing each level band against your usual at that band and
  difficulty, whatever the rest of the relevel was.
- **Motes, Balanced or Speed is each player's choice,** with a default. The player can change it, and it may be asked
  during onboarding (the tour). Whether those three words are the right abstraction is for the design to test.
- **A relevel always runs from 1 to the max level.** That is 50 now and 55 at Kunark (12-08), and it changes with
  later expansions, so the route's top end is never hard-coded.
- **A relevel ends at the ding to the max level** (the user, 11-25). Reincarnating needs only the ding, so a route's
  hours stop there and XP past it counts for nothing. The bar at the cap is different for a trio that will level on
  when the cap rises: that XP is kept, and a full bar at 50 before 12-08 means 51 starts done (docs/pace.md, "The bar
  at the cap"; design.md rule 25).
- **The XP penalty is per level.** A level's penalty is +10% for each time the class has already played that level. A
  ranger that has played level 45 three times has +30% at 45 on its next run (rank 3 is the cap; see the campaign
  docs). At Kunark nobody has played 51–55, so nobody has a penalty there yet. A character that reincarnated once
  before Kunark, then reached 55 and reincarnated again, has +20% at 1–50 and +10% at 51–55.
- **Behind beta until the whole feature ships.**
- **Usuals are across all your trios,** at the XP penalty of the trio you're on. A trio's own usual never takes over
  (Usuals across your trios, below).
- **Kunark day one:** "to go" gives no hours for levels nobody has numbers for (Kunark, below).
- **The mock-ups match the spec:** re-rendered 11-25 to its words and numbers, so nothing downstream builds from an
  outdated picture.
- **Help's structure is its own project,** not part of routes. routes-help is one self-contained topic that moves
  cleanly into whatever Help becomes.

## The numbers (11-25, research)

From the community file (11-25, 11 sharers) and the user's own play, since the 11-10 patch, with fragments at 3.56
T5-eq and no XP penalty.

| Strategy | Hours a relevel | T5-eq a relevel | T5-eq/h over the relevel |
|---|---|---|---|
| All D4 | 11.5 | 583 | 51 (own play 56) |
| D4 to 45, then fastest | 9.9 | 436 | 44 |
| D4 to 40, then fastest | 8.9 | 342 | 38 |
| D4 to 35, then fastest | 8.4 | 307 | 36 |
| All fastest | 7.5 | 175 | 23 |

- D4 at 1–10 (New Sebilis) is the best mote rate in the game, 80–116 T5-eq/h.
- D0–D2 earns 2–10 T5-eq/h at every level.
- At every band, D4's extra motes per extra hour (65–160) beat the whole relevel's average (about 51). So for motes
  alone the best switch level is "never". "D4 to 35" is a trade: about 26% shorter relevels for about 47% fewer motes
  each. D4 to 45 keeps 87% of the rate and saves 1.6 h.
- The XP penalty stretches every band at both difficulties, so it doesn't move the switch level. It only makes the
  hours saved larger.
- Thin data: below 24, fast play is the user's own visits only. Community D0–2 cells have 2–5 players each.

**The test for a level:** D4 is worth it at a level while its extra T5-eq per extra hour beats what that player values
an hour at. Motes / Balanced / Speed sets that value.

## Ideas the design covers (from the 11-25 conversation)

1. **Your route is the comparison.** A route is a difficulty for each level band, plus dungeons you pin. Home and
   the overlay compare each band against your usual at that band and difficulty. Where your visits are thin, the
   community's fill in, said so.
2. **The setting is the trade, not a cut-off number.** Ask shows your own version of the table above, and you pick
   Motes, Balanced or Speed (or a row). The switch level comes from it.
3. **Pin dungeons.** "Mistmoore D4" or "Kedge": the route places them at their cheapest level and difficulty, counts
   travel when the route moves you (#22), and keeps the 5-of-8 token crawls as configuration (#20).
4. **Motes until you have enough.** Optional: the upgrade planner knows what gear and spells still need; the route
   stays D4 until that is earned.
5. **Speed near a deadline.** Optional: before a campaign date, the route leans to speed.
6. **Off your route.** When play changes for real (a change-point, not one stray crawl), Home offers to follow it.
   Comparisons keep working because they're per band.

## Work after sign-off (estimates)

| Order | Draft | Tier, budget |
|---|---|---|
| 1 | route-model: per-band estimates (yours blended with the community's) and the route optimizer | standard, 400k |
| 2 | compare-by-band: Home and the overlay judge each band; switch detection; the words go | standard, 450k |
| 3 | routes-you-can-shape: pins, token crawls, Use this route, Most motes/Balanced/Fastest saved, the tour question | risky, 800k |
| 4 | routes-help: Help explains routes for the curious. Built before beta ends; no design pass needed | small, 120k |
| 5 | routes-shape-settings: Settings → How you play, the tour step and the one-time beta notice for the choice routes-you-can-shape saves | risky, about 250k, designer |
| 6 | routes-explore: places you have little data on get tried now and then, and a fourth choice, See the world. Needs a design pass first | standard, 450k est., designer |

Order: route-model first. compare-by-band and routes-you-can-shape both wait for it and can run side by side. routes-help
comes last. routes-shape-settings follows routes-you-can-shape, which fixes its keys. routes-explore follows both, because See the world is a fourth value of the choice that branch saves, and comes before routes-help so Help explains it. Each starts in a fresh session from this spec and the queue row.

### How the numbers are worked out (for route-model and compare-by-band)

These are the 11-25 research's method and the lead's recommendations. They are not code yet, and the engineer's spec
settles the details. Facts stay stored raw. All of this happens at view time, in the engine (docs/pace.md).

- **The research.** Rerun it before building, because the numbers above will have moved:
  - for each level stretch × difficulty: levels/h and T5-eq/h, from your own visits in pathfinder.db (visits under 3
    active minutes and raids left out) and from the community file's per-level cells;
  - the "fast" side is the quickest D0–D2 place; the D4 side is the best D4 place;
  - hours are at no XP penalty, then scaled per level by that level's penalty;
  - fragments are valued as the app values them (3.56 T5-eq at the time);
  - follow the game-data, production-data and community-pool skills. The scratchpad scripts were not kept, and the
    method here is enough to redo them.
- **The switch test** is a ratio problem: over a whole relevel, the best T5-eq per hour of relevel time. Per level, D4
  is worth it while (T5-eq at D4 − T5-eq fast) ÷ (hours at D4 − hours fast) beats the value of an hour. Solve it
  exactly with Dinkelbach's method:
  1. guess the relevel's rate λ;
  2. pick D4 or fast per level by that test;
  3. recompute λ, and repeat until it settles (a few steps).
  
  Most motes / Balanced / Fastest set the value of an hour (above, "The math"). A route with pinned dungeons, the
  reinc token's 5 of 8 places and travel between places is a shortest path over (level, place, difficulty), solved by
  dynamic programming with those as constraints. The 1–50 or 1–55 levels are small enough to solve on every refresh.
- **"Your usual" where your visits are thin:** blend instead of switching sources at 3 visits.
  - Shrink your mean toward the shared usual by how many visits each has (empirical Bayes). With few visits it leans
    on players who share; with many, it's yours.
  - At the XP penalty of the trio you're on, across all your trios (decided 11-25).
  - The 3-visit rule on screen can stay as the wording's threshold ("Yours counts from your 3rd visit").
- **Off your route** (compare-by-band): detect a real switch with a change-point test on the difficulty of recent
  crawls (CUSUM or Bayesian online change-point), not a fixed 2-hour window. One stray crawl doesn't trigger it, and a
  real switch shows within a crawl or two. The switch level is where the new run of crawls began.
- **Exploring places with little data (routes-explore, the user 11-25).** A route built only from the places with numbers
  keeps suggesting those same places, so nobody learns whether another place is better. Instead, each place and
  difficulty at a level is uncertain, with a range, and the route uses Thompson sampling: draw a plausible rate for
  each from its range and route by the draws. Well-known places win on their numbers. A place nobody has tried much
  sometimes wins a draw, so it gets suggested, played and measured. How often depends on the choice: on Fastest only
  where the cost is small. The route says when a stop is there to learn: `Unrest D2 · new to you: about +6 min, and
  next time we'll know`.
- **See the world (routes-explore, the user 11-25):** a fourth personal choice beside Most motes, Balanced and
  Fastest, for players who want neither motes nor speed but places they haven't been much. The route favours places
  with few of your visits, at a sensible difficulty for the level, and still says what it costs in hours. It needs a
  design pass before it's built: where the choice sits, and how a "new to you" stop reads.
- **Not used:** a local LLM. It doesn't do numeric decisions well and is a large download; these methods give exact,
  checkable answers that the numbers-check skill can verify. C# needs nothing new (MathNet.Numerics only if the
  engineer wants it).

**routes-help**, one self-contained topic (Help's structure is a project of its own), in layers:
1. One plain line: `Your route is the difficulty you level at, level by level. Home compares each stretch with your
   usual there.`
2. **How it picks**, in words, with one worked example in the player's own numbers: `D4 at 40–45 earns 95 more T5-eq
   for each extra hour it takes. Balanced keeps D4 while that beats twice your farm rate (2 × 50 = 100), so your route
   switches to fastest at 40.` Then a line each for Most motes, Fastest and Like you play.
3. Behind an expander, `The math`: the test as a formula (D4 at a level while extra T5-eq ÷ extra hours ≥ k × your
   farm rate; k is 0 for Most motes, 2 for Balanced, and Fastest never keeps D4), and the data behind it (your visits,
   players who share from 3 players, travel from your logs), linking the public docs.

**Turning beta off** (routes for everyone) waits for all six drafts, routes-explore and routes-shape-settings included (the user, 11-25).

## What the player sees

**Signed off by the user, 11-25,** with every pick on [choices.html](routes-design/choices.html): shape **A**, three
choices; words **Most motes / Balanced / Fastest**; default **Like you play**; yardstick **your usual band by band,
plus your best when a relevel was played the same way**; off route, **a notice**. Their notes the same day changed
four things below: the token crawl's words, plain words everywhere, levels/h always on the overlay, and Kunark day
one. The mock-ups were re-rendered after those notes and match these words.

*The designer's section: the whole feature as it looks when all four drafts have shipped.*

Numbers are made up, consistent with the table above. One player throughout, the regular: RNG/ENC/BST Iksar,
relevel 10, +30% XP to level, at 35, on **Balanced**. Their own table at their XP (community where thin):

| Choice | Route | Hours 1–50 | T5-eq |
|---|---|---|---|
| Most motes | D4 1–50 | 10.4 | 583 |
| (a row) | D4 to 45, then fastest | 9.0 | 452 |
| **Balanced** | D4 to 40, then fastest | 8.1 | 355 |
| (a row) | D4 to 35, then fastest | 7.6 | 318 |
| Fastest | fastest 1–50 | 6.8 | 180 |

### Words: the plain-words test

The user, 11-25: "The text descriptions … can be written more concisely, and in plain English for gamers." Every
string below was cut to that, and **the build's wording passes the same test**:
- Says it in the fewest words a gamer reads at a glance; one sentence where there were two.
- Names levels and places ("21–28", "Hate D0"), never "band", "baseline", "median" or "re-figured".
  "Band by band" in the mock-ups is not a player's phrase (the user, 11-25: "Is 'band by band' intuitive?"). On
  screen: the verdict is `12 min ahead of your usual` and its (i) says `Each stretch of levels is compared with your
  usual there, at the difficulty you played it`; the splits card is `Your time at each place`, its rows
  `Befallen D4 · 10–21`; the race is `The race to 50`. "Band" stays a word for the code and docs.
- Uses the game's words (motes, T5-eq, D4, reinc token) and the app's own (usual, players who share, route).
- Drops any line that only says all is well (design.md, "A line that only says all is well is noise").

### How you choose (A: three choices)

The test for a level (D4 while its extra T5-eq per extra hour beats what you value an hour at) has one input: what
an hour is worth. **A** was picked: three choices named by what they do, each with its trade in your own hours and
T5-eq, and any row of the table as your own (`D4 to 45, then fastest`). Balanced's rule: D4 while it earns at least
twice your farm rate for the extra time (2 × 50 T5-eq/h here, so the switch lands at 40). Not picked: **B**, "What's
an hour worth to you?" (game math, rule 7), and **C**, "D4 until level __" (ignores your rates and the cap, shows no
cost; A's rows give the same with the cost).

**Words:** "Fastest", as Ask and Home already say. "Most motes" says which way the trade goes. **Later, optional
(ideas 4 and 5):** "Most motes until your upgrades are covered" and "Fastest before a campaign date", as switches
under the choice in Ask, shown only when an upgrade plan or a date exists. Not in the four drafts.

### The personal choice: where it lives, its default

- **Default: Like you play.** Each stretch of levels keeps the difficulty your last three finished relevels played
  it at most, at the cheapest places for it. A D4 leveler's route is D4, a D0 leveler's is fastest, and nobody is
  "off route" on day one. With no finished relevel: Balanced.
- **Settings → How you play**, a new first row above "Which difficulties do you farm for motes?": `How you level`,
  seggroup `Like you play | Most motes | Balanced | Fastest`, and under it `At +30% XP: Most motes 10.4 h, 583 T5-eq ·
  Balanced 8.1 h, 355 · Fastest 6.8 h, 180. Pin dungeons in Ask.` A row taken from Ask's table shows as a fifth,
  selected button, `Yours: D4 to 45`. Reuses `.setrow` and `seg()`.
- **The tour** gets a step after Reincarnations, "How you level", built like the Usage step's radio cards. Heading
  `How do you like to relevel?`; line `Harder difficulties drop more motes but take longer. Pick your trade; Settings
  can change it.` Cards: `Like I play (recommended)` · `Follows your relevels; Balanced until you've finished one`
  (preselected); `Most motes` · `D4 all the way · ≈ 11.5 h, 583 T5-eq`; `Balanced` · `D4 while it pays, then fastest ·
  ≈ 8.9 h, 342`; `Fastest` · `≈ 7.5 h, 175`. Foot: `From players who share, with no XP penalty.`
- **Players who took the tour already** get Home's one-time notice instead (Beta, below).

Mock-ups: [settings-how-you-play.png](routes-design/settings-how-you-play.png),
[tour-how-you-level.png](routes-design/tour-how-you-level.png).

### Home, releveling

**Before** ([home-before.png](routes-design/home-before.png)): `15 min behind your best at D4` against the relevels
that were "mostly D4"; `≈ 5.9 h to go` from every finished relevel's pace; `Counting motes: this relevel is mostly D4,
a difficulty you farm. Ask it another way →`; splits against one best relevel; the race at D4. Switch to D0 at 23 and
all of it stays D4 until D0 is half the hours, then jumps to a "mixed" race with nothing in it (#23, #26).

**After** ([home-after.png](routes-design/home-after.png)):

```text
LEVELING NOW · RELEVEL 10                                                       35 / 50
RNG / ENC / BST Iksar                       4.4 h so far · ≈ 3.7 h to go on your route (i)
[+30% XP to level · Ranger ×3] (i)  [◆ Reinc token: 3 of 5]
12 min ahead of your usual                                (green: the verdict's own number)
4.4 h to 35. Your usual at these levels and difficulties: 4.6 h. Your best played this way: 4.2 h (WAR/CLR/RNG).
[New Sebilis | Befallen | Unrest | Mistmoore |: Splitpaw : Guk D0 ◆ : Kedge D0 ◆ (pinned) : Hate D0 ]
Next: Lair of the Splitpaw D4 until 40, then Ruins of Old Guk D0 · 18 crawls · 352 T5-eq (i) · 0 deaths
        dashed = your route ahead · ◆ counts toward your next reinc token (5 of 8 places) · gold edge = pinned
Your route: Balanced (D4 to 40, then fastest) · Kedge Keep pinned · 2 more for your token · Change →
```

- **The verdict** sums the levels played: your time at each stretch against your usual there at the difficulty you
  played it, at your XP. It is always there: where your visits are thin, players who share fill in. **Your best**
  stays when a finished relevel was played the same way at every stretch so far; otherwise the sentence leaves it
  out. No "mostly D4", "mixed" or "at D4" anywhere.
- **"To go"** is your usual at each stretch of the route ahead, at its difficulty and your XP, plus travel. Its (i):
  `Your usual for each stretch ahead, at +30% XP, plus ≈ 4 min a move. Hate D0 (47–50) is from players who share:
  you've been once.`
- **The route line** replaces the kind line ("Counting motes: …"). `Change →` opens Ask's route.
- **The token crawl** (the user, 11-25: "it took me a bit to understand, this crawl is one of the 5 required (of the
  8 allowed) to get the next dungeon crawl reinc token … this was initially confusing"). The words say what it
  counts toward, everywhere: the legend `◆ counts toward your next reinc token (5 of 8 places)`, the chip `◆ Reinc
  token: 3 of 5`, the route line `2 more for your token`, the overlay's `◆ token 4 of 5`. "Reinc" is the players'
  word; Help spells it out once.
- **The strip** as today (played solid, ahead dashed), plus `◆` and a gold edge on pinned crawls.
- **Splits** (was "Splits against your best at D4"): a row per stretch played, named by place, difficulty and levels
  (`Unrest D4 21–28 · 1.1 · 1.2 · −4 min`), the `now 35` row, then the route ahead faded with the usual only
  (`≈ 1.2`), and `3 moves ≈ 0.2`. A usual from players who share carries a `shared` tag, footnoted `shared: 5 players
  who share (you've been to Hate D0 once).`
- **The race:** `The race, at +30% XP to level`. Legend `You · dashed = your route`, `Your usual at the same
  difficulties` (blue), `Your best played this way: WAR/CLR/RNG` (grey dotted, only when one exists), `12 min ahead
  at 35`. Foot: `Your usual: the middle of your visits at those levels and difficulty.` (The old draft's objection to
  a stitched line, rule 2, was to a stitched *best* drawn as a relevel someone played.)
- **Up next:** `35 → 50 in ≈ 3.7 active hours on your route.`
- **Unchanged:** the pace tiles, place by place, parked relevels, roster.

**The old draft's four cases:** (1) a D0 leveler trying D4 and (2) a D4 leveler trying D0: the first crawl is judged
against the usual at those levels and that difficulty (theirs, or players who share, said so) and the race never
empties. (3) D4 to 23, then D0 and (4) D0 to 30, then D4: each stretch is judged at its own difficulty, so nothing
jumps; "Off your route" decides whether the route ahead follows. Option A's "race from the switch" is gone: one race
from level 1.

### Usuals across your trios

**A usual is across all your trios** (the user, 11-25: a trio's own usual never takes over), at the levels and difficulty, re-figured for the XP penalty of the trio on now
(as the race already does with other relevels). Not per trio: the cheapest path rotates trios, so one trio plays a
stretch once or twice in a campaign, and per-trio usuals would say `no usual yet` on most relevels. A slower trio
then reads slower, which is what the player wants to know.

**A new trio's first relevel** is judged against your usual from your other trios at the same levels and difficulty,
at the new trio's penalty: `6 min behind your usual` from the first crawl. The (i) says `From all your trios at
+20% XP.` `Your best played this way` can be any trio, named (WAR/CLR/RNG above).

### Off your route

Play changes for real at a change-point: an hour and at least two crawls at a difficulty the route doesn't have at
these levels (one stray crawl never counts, rule 3). Then a `.notice` above the hero
([home-off-route.png](routes-design/home-off-route.png)):

```text
You've leveled at D0 since 35 (1 h 10 min, 4 crawls). Your route says D4 to 40.
                                                              [Fastest from here]  [Keep my route]
```

- `Fastest from here` re-routes this relevel only (the route line then reads `Your route: fastest from 38, this
  relevel only`); the setting doesn't change. `Keep my route` closes it until the next change-point.
- Before the hour, nothing new shows: the stretch is already judged at the difficulty played. Gold, not a warning
  colour (rule 22).

### The overlay

**Levels/h, always** (the user, 11-25: "Because the goal is ALWAYS releveling … Levels/h should always be prominently
tracked no matter the goal … Even if I'm doing D4 content, I want to know how my levels/h compare to other D4 runs").
Below the cap, every crawl's first row is levels/h, judged against your usual at those levels and that difficulty.
At a difficulty you farm (D3, D4 by default), T5-eq/h sits beside it with its own verdict. At the cap, T5-eq/h alone,
as today. This replaces design.md rule 19's "farmed difficulties … are judged by T5-eq/h; the rest by levels/h".

```text
35 ▬ next 7m · ≈ 3.7 h to 50 on route
Castle of Mistmoore D4 · 31–35
Levels/h  4.2   6% faster than the usual here      [bar, green]
T5-eq/h   58    8% more than the usual here        [bar, green]
Usual: 5 players who share. Yours counts from your 3rd visit; this is your 2nd.
```

- **Level row:** `≈ 3.7 h to 50 on route` (today `≈ 5.9 h to 50`, from past relevels).
- **Each verdict colours its own bar** (rule 21): levels/h green and T5-eq/h red can sit together. At D0–D2 only the
  levels/h row shows.
- **With no usual of yours yet,** players who share are the yardstick, said so in the foot (above), where today the
  bars are empty and dashed ("no usual yet").
- **Between crawls, NEXT** follows the route, not the last crawl: `NEXT ON YOUR ROUTE` · `Lair of the Splitpaw D4 ·
  to 40 · 13 min a level` · `then Ruins of Old Guk D0 ◆ · 40–44 · token 4 of 5`. After "Fastest from here", NEXT
  follows that.
- Mock-ups: [overlay-after.png](routes-design/overlay-after.png) (D4, and between crawls),
  [overlay-d0.png](routes-design/overlay-d0.png) (D0, levels/h only).

### Ask: building your route

The first question becomes **Your route** (was "Level from A to B"; the steppers and Try chips stay, 1 to the cap by
default). "Fastest | Count motes too" goes. Top to bottom ([ask-route.png](routes-design/ask-route.png)):

1. **How you level:** three radio cards: `Most motes · D4 all the way · 10.4 h · 583 T5-eq`; `Balanced · D4 to 40,
   then fastest · 8.1 h · 355 T5-eq · 2.3 h and 228 T5-eq less than Most motes`; `Fastest · 6.8 h · 180 T5-eq`.
   `Other switch levels ▾` opens the table above with a `T5-eq lost per hour saved` column and `Use` on each row.
   Line: `Balanced keeps D4 while each extra hour there earns 100+ T5-eq (twice your farm rate).` A pick here
   previews; only Use this route saves.
2. **Dungeons you want:** a combobox `Pin a dungeon…` (places and difficulties from your logs and players who share);
   pins as chips with where the route put them and what it costs: `Kedge Keep · D0 at 44–47 · +6 min ✕`, `Castle of
   Mistmoore D4 · 28–35 · already on your route ✕`. A pin with a difficulty keeps it; without one it gets the
   cheapest difficulty for your choice. With no numbers anywhere: `Sky: pinned. Placed once there are numbers.`
3. **Reinc token** (from the log, roadmap reinc-token): heading `Next reinc token: 3 of 5`, line `Finish a crawl in
   any 5 of these 8 places to earn one. ◆ marks them on your route.` The eight as chips, `✓` on done ones: `✓
   Nagafen's Lair · ✓ Permafrost · ✓ Hole · Guk (route, 40–44) · Kedge (pinned) · Fear · Sky · Hate`. Switch `Fit the
   rest into this relevel`, on while a token is unfinished, with its price `+14 min`. The eight are configuration with
   a date (Kunark's list from 12-08).
4. **The answer:** `≈ 8.1 h` big, the route bar with each leg's difficulty, `◆` and pins, the legs (`.askleg` with a
   difficulty in the name), and travel: `3 moves · ≈ 12 min (4 min a move, from your logs)`; with under 5 moves in
   the logs, `(≈ 5 min a move, from players who share)`.
5. **`Use this route`** (`.btn.primary`), then `Home and the overlay follow it.` Saved per character: the choice or
   row, the pins, the token switch; they carry into the next relevel until changed.

### History → Relevels

A finished relevel describes itself by its levels, never with a word: a `How it went` column, and the same text in
the race legend. `D4 1–50`, `D4 1–41 · D1 41–50`, `D4 1–32 · D0–D2 32–50`. Stretches under 3 levels fold into their
neighbours, D0, D1 and D2 side by side join as `D0–D2`, at most three stretches. Otherwise as today.
Mock-up: [relevels-after.png](routes-design/relevels-after.png).

### Thin data and new players

- **Not sharing, few sharers:** a usual is yours from 3 visits at those levels and that difficulty; under that,
  players who share (without your own visits, as today), tagged `shared`. With neither, there's no usual: the verdict
  covers the levels that have one (`8 min ahead of your usual at 1–28 · none yet at 29–35`) and the splits row says
  `no usual yet`.
- **New player, first relevel** ([home-new-player.png](routes-design/home-new-player.png)): `6 min ahead of the
  usual`, then `Your first relevel: the usual is 11 players who share, until you've been somewhere 3 times.` "To
  go": `≈ 6.4 h to go on your route (players who share)`. Route: Balanced. No best; the blue line is the shared
  usual.
- **Offline, no community file:** levels with your own usual work, the rest say `no usual yet`, and "to go" says
  `for 31 of 50 levels`, as Ask does today.

### Kunark

- **The cap is configuration:** strip, ticks, route and every "to go" run to the cap (55 from 12-08).
- **The XP penalty is per level:** the chip shows your level's and says where it changes: `+30% XP to level · Ranger
  ×3 · no penalty at 51–55` below 51; `No XP penalty at 51–55: new levels` above 50. A character that reincarnated
  again after reaching 55: `+30% to 50 · +10% at 51–55`. Splits and "to go" use each stretch's own penalty.
- **A relevel to 55 before anyone has numbers there:** a gap seg `51–55: no numbers yet`; "to go" reads `≈ 1.1 h to 50
  · no hours yet for 51–55`; Ask keeps its "No route past 50 yet" words. Players who share fill in first.
  Mock-up: [home-kunark.png](routes-design/home-kunark.png).

**Day one, a trio with no relevel** (the user, 11-25: "Maybe I start playing as PAL/MNK/SHM, never releveled as that,
and level those 3 classes from 50 to 55"). Home's journey starts where the trio was when the cap moved, 50 plus
whatever of level 50's bar it had already filled (rule 25), and runs
to the cap. Nobody has 51–55 numbers, so: plain levels/h, grey, no verdict; "to go" counts levels, not hours (rule 2).

```text
LEVELING NOW · 50 → 55                                                          51 / 55
PAL / MNK / SHM Iksar                                   1.2 h since 50 · 4 levels to go (i)
[No XP penalty at 51–55: new levels]
1.6 levels/h at 51                                           (grey: no verdict)
No usual at 51–55 yet: nobody has played them. Players who share fill in first.
[ Kunark place D0 |: 51–55: no numbers yet ]
Your route: Like you play · places past 50 once there are numbers
```

- "To go"'s (i): `No hours yet: nobody has finished 51–55. They start when 3 players who share have, or you've been
  somewhere 3 times.`
- Splits: a row per place played, `no usual yet`. The race: your line alone, `No usual at 51–55 yet.`
- The overlay: `Levels/h 1.6 · no usual yet` (grey bar); NEXT: `No route past 50 yet`.
- Mock-up: [home-kunark-day-one.png](routes-design/home-kunark-day-one.png).

**When the numbers arrive** (3 players who share at a place, its levels and difficulty), those stretches get a usual,
tagged `shared`, and the rest stay as above:

```text
4 min behind the usual at 51–53 · none yet at 54–55                (red: the verdict's own number)
52 at 1.4 h since 50 · ≈ 0.9 h to 54 · no hours yet for 54–55 (i)
[ Kunark place D0 | Kunark place D0 |: Kunark place D4 :| 54–55: no numbers yet ]
```

- The overlay: `Levels/h 1.6 · 5% slower than the usual here`, foot `Usual: 7 players who share.`
- Mock-up: [home-kunark-shared.png](routes-design/home-kunark-shared.png).
- **Your own** usual takes over from your 3rd visit at those levels and that difficulty, from any trio (above): your
  next trio's 50 → 55 is judged against this one's play, at its own penalty.

### Beta

- All of the above shows only with Settings → `Join the beta` on and a beta build. Everyone else keeps today's Home,
  overlay, Ask and History, unchanged, until the whole feature ships in one regular release, after all six drafts.
- A beta player's first Home with routes gets a one-time notice
  ([home-beta-notice.png](routes-design/home-beta-notice.png)): `New in the beta: your route` · `Home now compares
  each stretch of levels with your usual at the same difficulty. How do you like to relevel?` · buttons `Like I play`
  (primary), `Most motes`, `Balanced`, `Fastest`, `Later` (keeps Like you play). It is the tour step for players past
  the tour.
- Leaving the beta brings today's Home back; the choice and pins stay saved for when it ships.

### Reused and new

Reused: `.card`, `.hero`, `.delta`, `.chip`/`.chip.xp`, `.rstrip`/`.rseg`/`.rseg.next`/`.rseg.gapseg`, `.rticks`,
`.splitmini`, `.legend`, `.notice`, `.setrow` with `seg()`, `.askq`, `.stepper`, `.askpre`, `.askbar`, `.askleg`,
`.btn.primary`, `.link`, `infoTip`, the tour's radio cards. New: one radio card for the three choices (Ask, the tour,
the notice), `.rseg.pin` (gold edge), the `◆` token mark, a `shared` tag, the token card, the overlay's second
verdict row.

### Done when

- [ ] Home's verdict reads "your usual", with no difficulty word - seen in home-after.png
- [ ] "to go … on your route", its (i) naming the shared stretches - seen in home-after.png
- [ ] The route line: choice, switch level, pins, "2 more for your token" - seen in home-after.png
- [ ] The legend reads "◆ counts toward your next reinc token (5 of 8 places)"; pinned crawls have a gold edge - seen in home-after.png
- [ ] Splits by levels, the route ahead faded, shared usuals tagged `shared` - seen in home-after.png
- [ ] The race's blue line is "your usual at the same difficulties"; a best only when one matches - seen in home-after.png
- [ ] The off-route notice after an hour at another difficulty, gold, two buttons - seen in home-off-route.png
- [ ] A new player's verdict against players who share, said so - seen in home-new-player.png
- [ ] Kunark: route to 55, "no penalty at 51–55", a gap for 51–55 - seen in home-kunark.png
- [ ] Kunark day one, a trio with no relevel: 50 → 55, grey levels/h, "4 levels to go" with no hours - seen in home-kunark-day-one.png
- [ ] Kunark, numbers arriving: a shared verdict at 51–53, "no hours yet for 54–55" - seen in home-kunark-shared.png
- [ ] The beta notice with the choices and Later - seen in home-beta-notice.png
- [ ] Ask: the three choices with hours and T5-eq, pins, the token card's "any 5 of these 8 places", travel, Use this route - seen in ask-route.png
- [ ] Settings → How you play: "How you level" with the trade under it - seen in settings-how-you-play.png
- [ ] The tour's How you level step, Like I play preselected - seen in tour-how-you-level.png
- [ ] The overlay at D4: levels/h first with its verdict, T5-eq/h beside it, each bar its own colour; "on route"; NEXT on your route - seen in overlay-after.png
- [ ] The overlay at D0: levels/h only - seen in overlay-d0.png
- [ ] History → Relevels: "How it went", no "mostly" word - seen in relevels-after.png
- [ ] Every string passes the plain-words test (Words, above) - seen in every shot
- [ ] Off the beta: today's Home, overlay, Ask and History unchanged - seen in home-before.png
