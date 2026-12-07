# Saved answers follow each rank, not the total

**Tier:** small. From the foundation review 12-03 (docs/reviews/foundation-12-03.md, engine-core-1).

## Why
A player corrects their counts in Settings from WAR 2 / CLR 1 to WAR 1 / CLR 2. Today Ask, the pace, the route cells and
the trio's leveling keep the old numbers until a crawl closes or the hour turns: `Facts`, `AskSegments` and `PlayKey`
are keyed on the sum of class ranks, which the edit keeps, and races aren't in the key at all.

What the player sees: before, the edit changes nothing on Ask until later; after, Ask, Home and Plan move as soon as
Settings is saved.

## Done when
- [x] `Roster.RanksKey` holds every class's and race's rank, whether it's sure, and when its count was typed, in a
  fixed order (`TheRanksKeyMovesWithEachRankNotTheTotal`).
- [x] `Facts`, `AskSegments` and `PlayKey` key on it in place of the sum, so a count edit that keeps the total moves
  Ask's segment ranks and rebuilds the facts (`AnswersFollowACountEditThatKeepsTheTotal`: rank 2 before, 1 after;
  it fails on main with 2 after).

## Readers
- Owner: `Roster` (EngineState.cs), each `Incarnation.Rank`, set only by `Roster.SetRank`.
- The keys that read it: `TrackerService.Facts` (and `SentFacts`, under the same key), `AskSegments` (and through
  `_askCache.Key`: `Judged`, `PaceData`, the route cells in Route.cs, class rows, the band), `PlayKey` (`Journeys`,
  `TrioRelevels`). The test reads `AskSegments` and `Facts`; `PlayKey` takes the same string.

## Cases that have bitten (docs/quality.md)
- A cache key that stands in for its input (a sum for the roster): the key now holds the input itself, so no edit
  can keep it the same while a rank moves.
- Clock: the test uses `FixedClock`, so the hour term can't refresh the cache by itself.

## Different from the review's fix
The review suggested a roster revision bumped by `SetRank` and `Apply`. A key read off the ranks themselves can't
miss a writer (a test or a future path that sets `Rank` directly), costs a 32-entry string, and needs no counter in
the stored state. Folding every key into one memo is docs/debt.md's TrackerService row, left to that change.

## Where
`src/EqlPathfinder.Engine/Tracking/EngineState.cs`, `src/EqlPathfinder.Engine/Live/TrackerService.Queries.cs`,
`tests/EqlPathfinder.Engine.Tests/CacheKeysTests.cs`

## Reviews
- architect: (sonnet) no must or should fix. No other key uses a rank sum; every rank-reading cache now moves with RanksKey (directly or through `_askCache.Key`/`PlayKey`); cost is microseconds per snapshot; both tests fail on main's keys. Nit, left: `PlayKey` is untested on its own (`ApplyEnteredCounts` already clears what it keys).
