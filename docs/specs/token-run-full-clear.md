# A token run is one whole clear

**Why:** The reinc token needs a FINISHED dungeon crawl (user, 12-02, row 73). At level 27 with Ruins of Old Guk still
needed, Ask and Home offered "Guk D0 · 12 min": one level of leveling there, when a finished crawl takes far longer.
**Players:** anyone with a token round open. Builds on [token-runs.md](token-runs.md); its words stay.

## What the player sees
Before: "Guk D0 · 12 min" at 27 (a level's time). After: the token run is your own finished crawl there, e.g. "Guk D0 ◆ ·
One run at 27 · 38 min", and the route's hours include it. Ask, Home and the overlay show the same minutes.
A place you have never finished at that difficulty is not offered as a token place, and its chip says it has no numbers.

## Done when
- [x] A token run's time is your own finished crawl at that place and difficulty, nearest level first, at any distance, else the stand-ins below (`RouteCell.ClearHours`, `PlaceLevels.ClearNear`); never one level's time, never "the cheaper of the two".
- [x] A token place with no finished crawl of yours anywhere near is not placed: no run, no price in the route's hours, its chip reads "no numbers".
- [x] A place the route already levels in counts as the token (no extra) only when its time there covers a whole clear; else the rest of the clear is added as a run on top (time, Major-eq and XP in proportion).
- [x] One answer: `RouteAnswers`' stop, the Route page's legs and chips read the same run minutes; stop-says-why's reason stays on a run (no next best).
- [x] Release note; pins keep their rule (a crawl within one level, else a level).

## Decisions
- **Architect (12-02): the ladder below stands as written,** (a) then (b) then (c) with the median of your crawls within 2 levels, and nothing of yours leaves the place unpriced. Why: every rung is a finished clear of yours, so a token run is always a whole crawl's time, never a level's; the community file has no run lengths to fall back on, and no invented constant is honest. Nothing new is stored or sent, and it is undone by a release.
- **Architect (12-02): the far crawl's XP read as it was is debt, not a must fix.** It moves only the XP a run saves (the run's minutes are a real clear), nearest level first keeps it small in practice; the fix is in docs/debt.md.
- **Architect (12-02): a clear without leveling there is its own cell, `RouteCell.ClearOnly`,** made by `RouteModel.Cells` where you have a finished clear but no leveling cell at that level. It stays out of the leveling solve (`_byLevel`), pin options and `RouteExplore.TryOf`; only the token placer (`RouteModel.ClearOnlyAt`) and `ReincToken.NoNumbers` read it. Why: the clear stays one fact on the one cell list every path reads, and a 0-hour cell can never be played as a level.
- **Stand-ins, in order (lead's rule):** (a) your finished clears at that place and difficulty, nearest level, however far; (b) your finished clears at that place at the nearest other difficulty; (c) your finished clears of other crawls within 2 levels (their median). Unfinished visits never count (only finished crawls carry a run time).
- **Nothing of yours at all: leave the place unpriced and not offered** (its chip reads "no numbers"), never a small number. Why: the community file carries no run lengths until shared-runs-detail (row 66) and no invented constant is honest. For the architect to settle.
- A far crawl's XP is read as it was (levels of the bar at rank 0): a known approximation.

## Edge cases (docs/quality.md)
- A token place left out by the next best way (`RouteAsk.Without`) gets no run either; a run never has a next best.
- Partly levelled place: remainder crawl; fully covered: free. A pin's crawl at the place counts as the clear.
- Several token places and need > places with clears: only those with clears are placed; the rest stay unpriced.
- Kunark cap, start-in-level share, travel: unchanged; the run still sits at a tick.

Readers: the token run's hours: `RouteShape.Shape` (one), read by `RouteAnswers` (stops, `Token` cost), `RoutePage` chips and legs, `NowAnswers` first stops (Home, overlay Next).
Tests: `tests/EqlPathfinder.Engine.Tests/TokenFullClearTests.cs`.

## Reviews
- architect: 12-02, engine sound, no must fix: every rung of the clear ladder, the free-when-covered and rest-of-a-clear cases, Without and one answer (stop and legs) have tests that fail if broken; the flipped test states the new rule, not a weaker one; release note agrees with 0.17.2-beta.1. Should fix: `RouteShape.Shape`'s covered-token branch forces only `on.Level` though it counted all the place's levels: fixed by the lead in 606e0c22 (LockAt). Far-clear XP went to docs/debt.md.
- architect: 12-02, second review (0c548f58..HEAD), no must fix: `ClearOnly` cells reach only the token placer and NoNumbers (every reader of the cells checked; the model, Stretch, Usual and Tour read `_byLevel` or shared-only cells), `Without` holds on the new path, and the new test fails if the clear is dropped or played as a level. The HomeWhereToLevel correction keeps its meaning: the strip is the fixture's own, the "Your route" line is the drawn route's, which now carries priced token stops. LockAt (606e0c22) is sound.
- designer: 12-02, approved, no must fix. Re-checked on the fixed build with the same hand-written log (level 28, token 4 of 5, one finished Guk D1 clear of 38 min at 24): the earlier must fix is gone. Ask's Guk chip reads "Guk (one run at 45 · +23 min)" and Fastest's token line "+23 min · −5 Major-eq for the token"; Home's Next reads "Kedge Keep D0 until 45, then Ruins of Old Guk D1 ◆", with the ◆ on the bar at 45. A run, where and at which difficulty all read as one whole clear. Home's "≈ 5.3 h" is Fastest's 5.0 h plus the 23 min, as route-one-answer.md has it (a card leaves out the token's stops). Should fix: the clear's own 38 min appears nowhere, so "+23 min" (the clear less the XP it saves) can read as a 23-min Guk to a player who timed theirs. Chip phrase: "Guk (one 38-min run at 45 · +23 min)". Not seen: stop-says-why's reason on a token stop. It doesn't block finish, because its words are unchanged and an engine test holds them. "≈ 8 min to 50" with the earlier log: not this change (main has it), it goes to the queue.
