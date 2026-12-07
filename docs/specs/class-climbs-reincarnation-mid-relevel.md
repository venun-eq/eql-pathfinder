# Home opens when a reincarnation falls inside a relevel

**Why:** report #59 (1.1.2, 12-06): "the update before the current broke it for me. The attached screenshot is all I
see." Home never got past "Reading your history…". The error log repeats every 15 seconds:
`KeyNotFoundException: The given key 'Id { Member = NEC, At = 11/10/2026 5:23:56 PM }'` in `ClassClimbs.Of`'s `Find`.
The player went back to an older version to use the app.
**Players:** anyone whose roster puts a class's reincarnation between two of that class's levelings in one relevel.
On 1.1.2 that's everyone with the affected history. The page build throws, so every page fails, not only History.

## The cause

`ClassClimbs.Of` keys each part's climbers by the reincarnation at that leveling's start (`IdOf(m, l.Start)`). It
keyed each class's stretch in a relevel by the reincarnation at the class's *first* leveling there. When the roster
has a reincarnation time between the two, the later leveling's id has no stretch, and the union-find's `parent[x]` throws.

The game reincarnates a class only at 50 (the user, 12-06), so this is never a class reincarnating partway through its
own climb. Two ways the app can still see it, not yet told apart (no player log): the relevels allow 30 s of slack
around the reincarnation burst (`Journeys.LastAt`) and `IdOf` allows none, so a leveling that starts seconds before the
burst lands on the other side; or a class at 50 earning its cap bar is a member of a leveling, then reincarnates, then
levels from 1 within what `TrioRelevels` keeps as one relevel. The fix holds for both. The test fakes the shape with a
roster time, so it proves the crash is gone, not which way the player hit. Player-facing words say "the way a few
players' logs lined up around a reincarnation".

## Before and after (nothing new drawn)

Before: Home stuck on "Reading your history…", every page empty. After: the app opens as it did before 1.1.2. Where
the roster says a class reincarnated partway through a relevel, History's class rows show the climb before it and the
one after as two climbs, the same as any other reincarnation. Nothing new is drawn.

## Done when

- [x] Each stretch is keyed by the same id its leveling's part uses. A class whose levelings in one relevel fall on
  either side of a reincarnation gets one stretch for each, with its own levels and hours -
  `AReincarnationBetweenTwoLevelingsOfOneRelevelStillGivesRows` (threw the player's `KeyNotFoundException` before the fix)
- [x] A class with one climb in a relevel keeps the relevel's climber span for its levels, as before - the existing
  `ClassClimbsTests`

## Readers

- Owner: `ClassClimbs.Of` (`ClassHistory`). Readers: `TrackerService.ClassHistory` → `ReincarnationData` →
  `PageData.Build` (every page), History's class rows. The test reads the owner. The readers take its rows unchanged.

## Cases that have bitten

- A dictionary built from one key rule and read with another: the test drives the two keys apart with a real roster.

## Reviews
- architect: (sonnet, 12-06) no must or should fix. Every part id now has a stretch (races and null reincarnations too), the span split and the test are right, and no other path in Of or Row throws on this shape. Noted: when a class's old and new climbs join one row through a class that didn't split, the row's strip shows lanes and no together block. That's cosmetic and as for any reincarnation, so no change.
- designer: not needed, nothing drawn changes (the same rows and strips, and Home opens where it threw).
