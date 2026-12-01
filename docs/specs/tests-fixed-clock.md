# Every test that builds a TrackerService gives it a fixed clock

**Why:** With the tracker's default clock moved to 12-09, 19 of 1,592 engine tests failed: Kunark (cap 55, 12-08) makes
`CapOn(Now)` change, so a fixture's level-50 character stops being at the cap. `NextRankingServiceTests` (12, 0) also
failed the 11-29 22:25 ship. Nothing players see; tests only (no change under `src/`, so no release note).
**Players:** nobody; the gate and the hourly ship stay green on and after 12-08.

## Done when
- [x] Every `new TrackerService(` in the tests passes a clock: the one shared `FixedClock` (tests/EqlPathfinder.Engine.Tests/FixedClock.cs, replacing 16 private copies), at a day that fits the fixture's log (`FixedClock.Day` = 11-24, or just after the log's last day).
- [x] Logs built from `DateTime.Now` (TrackerServiceTests, OneUsualTests) are built from `FixedClock.Day`.
- [x] Guard: `TheTestsFixedClockGuardTests` scans the test project's sources for a `new TrackerService(` with no clock and fails with the file:line.
- [x] Proof, below: the engine suite is green with the default clock moved +9 and +40 days (one unrelated flake, below).
- [x] NextRanking (12, 0) flake: looked, no cause provable (below).

## Proof (temporary `_time = time ?? new ShiftedClock(days)` in TrackerService.cs:71, reverted; `git status src` clean)
- `dotnet test tests/EqlPathfinder.Engine.Tests`, normal: 1592 passed (one run had 1 red, see UsageChoice below; rerun green).
- +9 days: 1591 passed, 1 failed: `UsageChoiceTests.A_forget_waiting_behind_a_round_resumes_off_the_caller_thread` (811 ms, a thread-timing test; it also failed once in an unshifted run, so it does not read the clock). Before: 19 red.
- +40 days: 1592 passed, 0 failed.

## Edge cases
- `KunarkOwnedTests` run at `Day + 1` (12-11): after Kunark, as their logs are.
- `FightMeterLiveTests` stamp lines from `DateTime.Now` but build no TrackerService; `FightMeterService` reads the real clock itself (needs a `src/` change), so it stays in docs/debt.md.
- NextRanking (12, 0): the service's clock was already fixed there. The two values differ in the count of crawls (3 vs 4), which looks like `svc.Start()`'s loop racing `Query` for the last visit, not a clock. Left in debt.

## Reviews
- architect: no must fix; no assertion changed, every fixed day is at or after its log except SetupReadTests. Should fix: (1) `UsageChoiceTests.A_forget_waiting_behind_a_round_resumes_off_the_caller_thread` races `Task.Delay(50)`: if the posted forget runs after the round releases `_gate`, `WaitAsync` completes inline and the delete runs on the UI-like context; signal from inside the posted lambda after `ForgetAsync` returns and await that instead of the delay (in purpose here: the ship staying green). (2) `TheTestsFixedClockGuardTests` passes vacuously if it finds no call: assert it saw more than ~20. (3) `SetupReadTests` `FixedClock(Start)` is the logs' first second, before lines up to Start+400 s; use `Start.AddHours(1)` (harmless today: nothing those tests prove reads Now). KunarkOwnedTests at 12-11 keep their meaning: `NeedsRebuild` reads only `ReadWith` and the version, no clock. Each test owns its `FixedClock`; `Day` is readonly.
