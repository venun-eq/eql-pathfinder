# Page tests pass when two full checks run at once

**Why:** With two full `check.ps1` runs at once, a whole class of page tests (all 11 of KunarkCapPageTests at 00:35 on 12-03, all 10 of HomeReleaseCardPageTests at 01:11, a third at 02:04) went red together with no message in the log, and each was green alone.
**Players:** none; it costs a `finish` a rerun.

## Done when
- [x] A fixture whose runs fail names each failed run and its message - `AFixtureWhoseRunsFailNamesEachFailedRunAndItsMessage`
- [x] The engine-tests step of the check prints a failed test's message, and a failing test still ends the check red - a throwaway failing test in a filtered run of the step's command
- [x] The lead's two-full-checks run (12-03, plain: all green, 2283 passed; with a throwaway failing fixture: red, both runs' messages printed): check.ps1 still passes when green and fails when a test fails (the cause is not a done-when: it is not found)

## Edge cases
- Several runs of one fixture fail: all are named, in run order, not only the first.
- The check's pass or fail is unchanged: only what it prints.

## The cause (not found, 12-03)
Ruled out: the slot wait (10 minutes). The classes failed 42 s (KunarkCap) and 83 s (HomeReleaseCard) into their test runs by xUnit's timestamps, long before a 10-minute wait could run out. Three filtered page-test runs at once (371 tests each) all passed. What is done: a red class now prints every failed run's message, so the next one says why.

## Where
- `tests/EqlPathfinder.Engine.Tests/PageRuns.cs`, `EdgeSlots.cs`, `tools/check.ps1` (engine-tests step), docs/page-tests.md

## Held (12-03, the user): until parts 2 and 3 of routes are on main

No finish yet. The worktree stays. The proof gave one surprise:
- Plain full check.ps1 in this worktree: all green, 2283 passed, 1 skipped, total 2284. The new logger printed no passed tests.
- Full check.ps1 with a throwaway class whose fixture's two page runs throw (`PageRuns.AtOnce(_ => throw new PageFailed("THROWAWAY ..."), ...)`, file since removed): red, with the message printed in full ("2 of 2 page runs failed ... run 1 of 2: ..., run 2 of 2: ..."). But 27 s after that failure: "The active test run was aborted. Reason: Test host process crashed", total 1555 of 2284. There was no crash detail in the output.
- The engineer's earlier filtered run with a throwaway failing test ended red and did not crash.

**The first step when this is picked up:** the same throwaway class on main's code (main's PageRuns.cs) in a full engine-test run, with a slot from the lead. If main crashes too, the crash is not from this change, and it may be the cause of the red classes (docs/debt.md, "under load"). If only this branch crashes, look at `PageRuns.AtOnce`'s new failure path first. Add `--blame-crash` to that run for a dump.

**Picked up (12-03, after routes parts 2 and 3 landed), the control.** Main merged in, then two full engine-test runs one after the other with the same throwaway class and `--blame-crash`. On main's PageRuns.cs: red, total 2354, no crash; only the first run's message was printed, and this branch's PageRunsTests failed there, as it should. On this branch's PageRuns.cs: red, total 2354, no crash; both runs named. The earlier crash did not come back on either, so nothing ties it to this change. It stays a one-off beside the open cause in docs/debt.md.

## Reviews
- architect: review (12-03), one must fix and one should fix, both fixed by the lead. Must fix: PageRunsTests.cs lacked the class's closing brace (CS1513), so the project did not build; added, and PageRunsTests then fails on main's PageRuns.cs and passes on this one (filtered runs). Should fix: a doubled line in docs/page-tests.md; removed. Sound: the check.ps1 logger changes no exit code and nothing parses that step's output (release.ps1 already uses it); the debt line is honest about what is ruled out.
- designer: not needed, tests, their helpers and check.ps1 only: nothing players see.
