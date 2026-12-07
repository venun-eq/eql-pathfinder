# Crawl matrix: the engine counts crawls (part 1 of routes-count-crawls)

**Why:** Routes count levels today, and a levels-based stop misprices places the player has played (see
[routes-count-crawls.md](routes-count-crawls.md), "The proof": a crawl range held 94% of 110 stretches). Part 1 puts
the one answer in the engine; parts 2 and 3 build the route and the words on it. **Nothing changes on screen, nothing
new is stored or sent.** If the matrix turns out to need a stored fact it lacks, stop: that is the risky tier.
**Tier:** standard. **Size:** 300k first guess, 0.6M to 0.9M by the route-work rule.

Players see no change: no page reads the answer until part 3, so nothing is drawn.

## Done when
- [x] One answer for (place, difficulty, start level, level to reach) gives: runs as a range (low, high), minutes as one guess with its range, the level each run reaches, and the source with what it is made from (run count, level span) - `CrawlMatrixTests`
- [x] Rule C: least and most raw XP of the player's finished crawls there, same difficulty, started within 5 levels; raw XP includes the Reward Chest (measured, else estimated); turned into levels at the player's own bar; the penalty taken off once - tests with made-up crawls
- [x] Rule B (each run read at the level it starts from) is computed beside it as the check, not shown
- [x] Sources in order: own runs there; own runs at the nearest other difficulty (time marked "may be off"); one run of own (any difficulty); players who share (an empty seam until shared-runs-detail); the per-level numbers (a time, no count); none
- [x] At 51 to 55 only runs at 51 and up count; only finished crawls are runs; unfinished ones never count
- [x] The engine's ranges match `tools/crawl-ranges.mjs --window 5` on the same database copy, stretch for stretch (the two commands below)
- [x] The open points below have the architect's line, and the code follows them

## Edge cases (from "Cases that have bitten" in docs/quality.md, and the proof)
- No earlier crawl, no other difficulty, no sharers: the per-level source, count null, never a count made from minutes a level.
- One crawl: low = high, source 2b says "one run".
- Stretch start inside a level (bar partly filled): the ask's `From` is a fractional level. In the app it is where the route already starts; in the match test the start of a past stretch is kills since the trio's last ding plus every sized chest share, even splits included, and a chest still sizing adds nothing (open point 3).
- Levels cap: a range never reaches past the cap; a bar at the cap banks (cap bar is kept).
- A relevel changes the bar: the same stored crawl gives different "levels per run" for each trio and rank; nothing is cached across them.
- Shared data is raw: compare at view time (docs/pace.md); a crawl's stored XP is never edited.
- Open-world zones are not crawls: no matrix cell, time stays the unit (part 2).
- Character names and clock times stay out of tests, output and commits.

## Where
New `Analysis/CrawlMatrix.cs` (pure, no I/O): reads `PlayFacts`' visits and kills, `XpBars` (bar, `Reward`), `Roster.TrioRankAt` for the penalty, `Rates`/`ActiveTime` for minutes. Tests in `tests/EqlPathfinder.Engine.Tests/CrawlMatrixTests.cs`. A line in docs/code-map.md and a short section in docs/pace.md.
Release note: docs/releases/next/crawl-matrix.md says players see no change (every `src/` change has a note).

## Readers (one engine member per number)
| Number | Owner | Read by |
|---|---|---|
| A stop's runs (low, high), minutes (guess and range), per-run levels, source and its counts | `CrawlMatrix.For(CrawlAsk)` returning `CrawlCount` (shape under Decisions) | part 2's `RouteShape` stop, which copies the whole `CrawlCount` as one field; part 3 reads only that copy, never the matrix |
| A crawl's raw XP | `CrawlFacts.Of` (the one builder: kill % × `XpBars` bar × the crawl's own multiplier, plus its chest from `VisitStats.RewardsOf`) | `CrawlMatrix` only |
| Rule B check | `CrawlCount.Check` (`[JsonIgnore]`: tests and the match command only) | nothing in the pages |
| Shared runs | `ICrawlSource.Crawls` seam, empty | filled by shared-runs-detail |

## Match commands (read only, the user's own copy of the database; the output names no characters and no clock times)
- Script: `node tools/crawl-ranges.mjs <copy of pathfinder.db> --window 5 --detail` (add `--character <character>` for a copy that holds several), then the same with `--matrix` (rule B), then with `--fallback` (its summary lines)
- Engine: `$env:EQL_RANGES_DB='<same copy>'; dotnet test tests/EqlPathfinder.Engine.Tests --filter CrawlMatrixMatchesScript` (passes at once when the variable is unset; `EQL_RANGES_CHARACTER=<character>` for a copy that holds several; `EQL_RANGES_OUT=<folder>` writes `detail.txt`, `matrix.txt` and `fallback.txt`, which are compared with the script's last lines, one per stretch)

What is compared (the architect, 12-03; corrected from "the same lines" alone, which would have mixed four
differences into one diff):
- **One character.** The script reads every character's visits, kills and dings in the copy; the engine's facts are one
  character's. When the copy holds more than one, the script gets `--character <name>` (filters all three tables; the
  name is an argument, never printed) and the test reads `EQL_RANGES_CHARACTER`.
- **Pass 1, the matrix's own math, exact on every stretch.** The test rebuilds the script's stretches (one trio's crawls
  in a row at one place and difficulty; a visit outside them with a kill or 3 minutes of play ends one), starts,
  targets and runs taken, and builds its `CrawlFact`s the script's way: rank from the copy's reincarnate-class lines up
  to the crawl's time, chest as measured else 20% of the visit's kills when any chest is sizing or split, minutes from
  the stored active seconds, grouped over half. Each stretch asks `For` with only the crawls before its first. Every
  `--detail` line must match: earlier count, low-high runs, minute range; `Check` against the `--matrix` lines; the
  "other difficulty" counts against `--fallback`'s summary (28 ranged, 24 inside on 12-02). This proves `For`, and
  the script's way lives only in the test, as its oracle.
- **Pass 2, the app's builder.** The same stretches with `CrawlFacts.Of` (the engine's rank, chest, active time,
  grouped rule): the test prints how many stretches' ranges moved, and the hit rate must stay at 103 of 110 or
  better, else the lead hears which moved and why before part 2.
- The minutes guess (range middle × median crawl) is not on a `--detail` line: made-up crawls prove it.

## Open points (the architect's line on each before code)
1. **Grouped crawls stay out of solo ranges.** Facts: the log has 7 finished grouped crawls below 50, in 2 stretches, none with an earlier grouped crawl to range from; keeping them in changes nothing (103 of 110 either way). A grouped crawl's XP and minutes are another game. *Recommend:* leave them out (the script's default), the cell takes a `Grouped` flag later for sharers.
   Architect: Out, agreed. Grouped is the engine's one rule (`PlayFacts.PartyShare` at half or more, today only in
   `Ask`'s record as `Grouped`): lift it to one member Ask and `CrawlFacts.Of` both read, not a second threshold. The
   script says over half (`> 0.5`), so pass 1 uses that and pass 2 shows any visit at exactly half. `CrawlFact` keeps
   `Grouped`, so sharers need no new field later.
2. **The rank.** The script counts the log's reincarnate-class lines only; `Roster.TrioRankAt` also counts a rank typed in Settings. The penalty is a bigger bar, so a different rank changes levels per run. *Recommend:* the engine's rank is the truth (it is what every page shows); for the match, compare only crawls where the two agree and list the others by count; give the script nothing new.
   Architect: The engine's rank, `PlayFacts.RankByLevel` (`Roster.TrioRankAt`), for each crawl's raw XP at its own
   time and for the asked trio; a count of reincarnate lines in the engine would be a second owner. "Compare only where
   they agree" falls short: each earlier crawl's raw XP carries its own rank, so agreement would have to cover the whole
   pool. Instead the rank enters as a value (`CrawlFact.RawXp`, `CrawlAsk.RankByLevel`), so pass 1 feeds the script's
   count and compares every stretch, and pass 2 shows what the typed rank moves.
3. **Where a stretch starts when a chest was estimated.** Facts: counting only measured shares dropped the proof from 103 to 102 of 110 (the start then sits below where play put it); the run's own XP already falls back to 20% rather than dropping the chest. *Recommend:* keep the estimate in the start, as the engine's own start does, so a run and the start agree.
   Architect: Keep it, as the script already does: its 103 counts the even splits (`Estimated`) in the start, and its
   102 is them left out. A split is right in total for its level, which is all a position needs; a run's own XP needs
   its own chest, hence the 20% there. A chest still sizing (no share) adds nothing to the start, not 20%. This is the
   match test's reconstruction of a past start only: `CrawlMatrix` has no start formula, and the app asks `For` from
   where the route already starts.
4. **Trios of the same roles closer on minutes.** Facts: the log is too thin to say (12 of 165 stretches have an earlier crawl by the same trio, 8 inside). *Recommend:* not in part 1: every trio's crawls together; the cell carries the crawls' trios so a later part can test it.
   Architect: Not in part 1, every trio together. `CrawlCount` carries no trios (it is copied into the stop and the page
   data); each `CrawlFact` keeps its trio, so a later part filters the facts without changing the answer's shape.

A fifth question, for the architect and the lead: can part 3 (the pages' words) start beside part 2 on `CrawlCount`? *Recommend:* yes once `CrawlCount`'s shape is fixed by this part's tests, since part 3 reads only the stop's copy (`Runs`, `Hours`, `Source` words), not the matrix; part 2 only fills them.
Architect: Yes, on four conditions. (1) Part 1 is on main with `CrawlCount`'s shape (below) held by its tests.
(2) The stop copies the whole `CrawlCount` as one field (`Count`, null on an open-world stop), not loose `Runs`/`Hours`,
and its `Hours` is `Count.Minutes / 60` whenever there are minutes, never worked out again in `RouteShape`. (3) Part 2's
spec writes the stop's page-data names and when each is null before part 3 starts; part 3 builds on `PageMessage`
fixtures of that shape, part 2 touches no page script and part 3 not `RouteShape`/`RouteAnswer`. (4) The source line's
words ("counted from your 9 runs here at levels 9–15", "the time may be off") are an engine member reading only
`CrawlCount`, made in part 3, never page script (rule 4). The stop on now's runs left are part 2's (`NowAnswers`, a
second `For` from where the player stands).

## Decisions

- **What's stored, sent, who else reads, the server, updates:** nothing. Pure engine, no column, no field in anything
  shared or downloaded, no re-read. Taking it back is a revert.
- **The answer's shape (rule 15).** `CrawlFacts.Of(...)` makes one `CrawlFact` per visit: place, difficulty, level start
  and end, finished, grouped, raw XP, active minutes, trio. `CrawlMatrix.Of(facts)` is pure; `For(CrawlAsk)` takes
  `CrawlAsk(Place, Difficulty, From (fractional level), To, Cap, RankByLevel (the asked trio's count at each level from
  `From` to `To`))`, plain values with a key, so the roster, the store and the clock stay outside. `To` is held at
  `Cap` from `Expansions.CapOn` (rule 13); at 51 to 55 only crawls started at 51 and up count.
- **`CrawlCount`:** `Source` (Here, OtherDifficulty, OneRun, Shared, PerLevel; null from `For` is none); `Low`, `High`
  (null on PerLevel); `Minutes`, `MinutesLow`, `MinutesHigh` (null on PerLevel: the stop keeps today's level time from
  its own owner, so the matrix doesn't own a second one); `ReachesFewest`, `ReachesMost` (the level after each run at
  the pool's most and least XP; part 2 picks which a next stop starts from); `Crawls`, `FromLevel`, `ToLevel` (what was
  counted and the levels those crawls started at); `Difficulty` (the one counted); `TimeMayBeOff`; `Check` (rule B,
  `[JsonIgnore]`). No words and no trios.
- **One owner each:** the chest is `VisitStats.RewardsOf`/`XpBars.Reward`, the bar `XpBars`, minutes the visit's active
  time as `Rates` reads it, grouped the one member of open point 1. No `0.2`, bar table or threshold inside
  `CrawlMatrix`. The nearest other difficulty breaks a tie toward the lower, as the script does.
- **Limits and cost:** a route asks `For` once per stop per solve. Build the matrix once per facts version (cached by
  `TrackerService` beside the facts) and keep `For` a scan of one place's crawls, no cache across trios or ranks
  (edge case: a relevel changes the bar).

## Grouped moved to one member: what holds Ask's numbers
`PlayFacts.GroupedFrom` / `IsGrouped` is now the one threshold (half or more). `LevelingSegment.Grouped` (Ask's, History's kinds) and `RelevelPaces`
read it, so their values stay as they were. Held by `AskTests` (30 of 40 kills in a party is grouped), `RelevelPacesTests` and the new
`CrawlMatrixTests.AskCallsAVisitGroupedByTheSameRule` (exactly half is grouped, one kill fewer is not). All three ran green after the move.

## Match (12-03, a copy of the player's database, one character, 168 stretches: the log has grown since the spec's 110)
- **Pass 1, `For` against the script (window 5): 168 of 168 `--detail` lines identical** (earlier count, low-high runs, minute range, MISS marks);
  168 of 168 identical with `--matrix` (rule B, `Check`). Fallback: other difficulty 29 ranged, 25 inside (the script's 29 and 25); one run here 4
  ranged, 3 inside (the script's `5, other, one` 33 and 28 are these added to the other-difficulty ones). The engine also finds one run at another
  difficulty for 8 more (6 inside), which the script has no rule for. Own range: 112 of 168, 105 inside (the script's 112 and 105).
- **Pass 2, `CrawlFacts.Of` (the engine's rank, chest, active time, grouped rule; read-only copy, 12-03 after the second review): 112 ranged, 106 inside** (the script's 112 and 105; pass 1 unchanged: 112 ranged, 105 inside);
  7 stretches' ranges moved, none lost (6 before the fix); the engine's rank differs from the log's reincarnate-class count on 0 stretches. A chest read at the cap, or an unsized one, is now `XpBars.FifthRaw` at the kills' own bars (their penalty), as the script has it; `XpBars.Fifth` (pages) is unchanged and pinned by `XpBarsFifthTests`.
  The moved stretches (printed by the test):
  - 112, 126, 134, 155 (New Sebilis D4): the engine keeps crawls whose trio the log filled from the next /who and the script leaves out. Engine right (decided).
  - 7 (Plane of Fear D1, 46->49): a chest that dinged the cap keeps only its measured part in the script. Engine right by the app's own chest rule.
  - 153 (Plane of Fear D0, 46->48) and 167 (Plane of Hate D0, 48->50): earlier crawls start at 49 and end at 50; the script prices a crawl's kills at its starting rank (`crawlXp` takes one `mult(trio, start)`), the engine at each level's rank (`RankByLevel`), so kills at 50 go at the cap's rank 0. Engine right (decided: the XP penalty is by level, docs/pace.md, 11-24: three reincarnations made at 50 are +30% to bars 1-49 and nothing past). 167 also holds chests that dinged the cap (as stretch 7).
- `--character` also gives identical lines on the copy, and a name that isn't there gives no stretches.

## Reviews
- architect: third review (fe6255d8..1f513e1e), one must fix. (1) `VisitStats.RewardsRaw`, a chest that dinged the cap: the rest of the fifth subtracts the measured part as `r.Share/100 x bar(lv)`, but the lines above priced it as fill at `bar(lv)` plus its spill at `bar(lv+1)` (the cap's, rank 0), so on a ding that spills the rest is off by the spill's bar difference (rank 3 at 49, 0 at 50); no test covers this branch. Fix: keep the part just priced in a local and subtract that; a test of a cap-ding chest with a spill after rank-2 kills (raw = the kills plus their penalised fifth, whatever the spill). Ruled: 153 and 167, engine right: the penalty is by level (docs/pace.md, 11-24, "never one for the whole visit"), so kills at 50 go at the cap's rank 0; the script's one multiplier from the start's rank is the by-design difference, now in the Match section and the script's header. Sound: `Fifth` is the same sum through `FifthRaw` (pinned by `XpBarsFifthTests`); `RewardsRaw` and `FifthRaw(bar)` are read only by `CrawlFacts.Of`, so no page number moves; the two new chest tests fail on the old code. Fixed by the lead: the measured part (fill and spill, each at its own bar) is kept in a local and subtracted from the fifth; test `AChestThatDingsTheCapWithASpillBringsTheWholeFifthOfThePenalisedKills` fails on the old code and passes.
- architect, earlier: second review (20479a84..61b4c7ce), one must fix. (1) A chest priced off a penalty-blind fifth: `XpBars.Fifth` converts kill percents at `XpBars.Bar` (no multiplier), so when the trio's rank differs between the kills' levels and the chest's (stretch 153: rank 3 at 46-49, 0 at the cap), `CrawlFacts.Of` takes a fifth of unpenalised kills; the decided rules ("The XP penalty is a bigger bar. XP at the cap is banked in the cap's bar", routes-count-crawls.md; a chest is a fifth of the kills' XP, `XpBars.Fifth`'s own summary) make it a fifth of the XP the kills gave, so the script is right on 153. Fix: one raw member in `XpBars` (`FifthRaw(killPercentByLevel, Func<int,double> bar)` = 0.2 x sum p/100 x bar(l), `Fifth` rewritten on it), used by `VisitStats.RewardsRaw` for a reward read at the cap (all of it) and one that dinged the cap (the estimate less the measured part at `bar(lv)`), and by `CrawlFacts.Of`'s unmeasured branch; a test of a chest read at the cap after rank-3 kills; then the Match section's 153 says script right, fixed, and tools/crawl-ranges.mjs's header names the by-design differences still owed from the first review (grouped at exactly half; visits whose trio the log filled from the next /who; a chest that dinged the cap keeps only its measured part). Ruled: stretch 7, engine right (the rest of the fifth past the cap's ding is XP banked in the cap's bar; the fix above also prices it at the kills' penalty). Sound: the three new tests fail on the old code (a ding's spill at bar(11), rank 2 dropped, no count at 50 with a cap of 55); `RewardsOf` is unchanged through `Shown` (same condition, same `XpBars.Reward` call, same fallback), so no page number moves; pass 2 opens the copy `Mode=ReadOnly` with the store's JSON options and party-kills query; `Counts` at the first cap counts only once the cap has risen.
- designer: not needed, no page, script or wording changes; nothing is drawn
