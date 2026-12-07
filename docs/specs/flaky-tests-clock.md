# Flaky tests: a wait or a clock that can't race

**Built 12-02/03.** **Tier:** small (the queue row, Later). Players see no change.

**Why:** five tests failed once under load and passed alone, so a red finish or a red release run didn't always mean
a real fault (docs/debt.md's flaky lines; one held 0.10.52 an hour on 11-29). Each one gets a wait or a clock that
can't race.

## Done when

- [x] Each of the five was made to fail on purpose (many runs, or a forced delay) and passes the same runs with its fix.
- [x] Each one's debt line is gone.
- [x] `tools\check.ps1` is green three times in a row (12-03: 01:22, 02:14 and 02:30, each on a quiet PC).

## The five, the cause found, the fix

1. **`UsageChoiceTests.A_forget_waiting_behind_a_round_resumes_off_the_caller_thread`.** The forget resumes on the
   pool once the round lets go; the test gave that 5 s (`WaitAsync`), and a loaded pool can take longer. Pool threads
   don't keep a stale context (2,000 checks), so the timeout was the only way to fail. Forced: every pool thread held 6 s
   → `TimeoutException`; fixed: the same run passes. The wait has no deadline of its own; `[Fact(Timeout = 120_000)]`
   still catches a real hang.
2. **shipcheck `login-hang`.** taskkill returns while the killed stand-in is still listed (4–13 ms idle, longer under
   load), and ship waits only for its cmd.exe. `Get-StillHung` gives each one up to 15 s to be gone. Forced: a stand-in
   that exits after 2 s (old: still running; new: gone) and one that never exits (new: still running after 15 s).
   Found on the way, not fixed here: under heavy load the hung logins come back as lapsed (docs/debt.md).
3. **`LoadoutStoreTests.ALogEndingInsideACrawlHasNoPaceOnASlotNotMetAndHasOneWithout`** and
5. **`NextRankingServiceTests` (12,0)**: one cause. A `TrackerService` step answers its queued queries *before* its own
   work, so a query asked straight after `Start()` lands before or after the first step (the stored swap taken, the last
   visit closed by `Tick`) by thread timing. 800 runs under load all passed; the two orderings forced fail 20 of 20 each,
   NextRanking with the exact numbers ship saw (`1.003|0.000|49.83|4|`). Both tests now read the first published
   snapshot (`TrackerFirstStep.StartAndFirstSnapshot`), what the overlay draws first. NextRanking's expected numbers
   become the four-crawl ones: all four crawls in its log are finished. 200 serial and 200 parallel runs pass.
   The app does the same early read once (debt line: after a history re-read the main window may draw the pre-step
   state); it gets its own row.
4. [x] **`FightMeterService` and `FightMeterLiveTests`**: the service reads `DateTime.Now`, and the tests build their logs
   from it. The service takes a `TimeProvider` (the system clock by default), and the tests use `FixedClock`, the way
   tests-fixed-clock did the TrackerService tests.

## Readers

No number on screen changes. FightMeterService's clock: the app passes none, so it reads the system clock as before.

## Reviews

- architect: the five fixes match their causes, with each forced failure in this spec; no must fix. NextRanking's numbers
  were worked by hand from docs/specs/next-ranking.md: four closed crawls, 1.02 levels in 61 active minutes = 1.003/h, so
  the overlay is right and the old 0.960 was the open-last-visit state. Should fix 1 (the live meter test's clock jump lets
  the 10 s quiet close the fight): tried; with the clock held still the slain line alone leaves the fight open, which is
  also how main's test closed it (by wall-clock time), so the jump stays, with a comment saying so. Should fix 2 (nothing
  pins the default clock): done, a meter built with no clock reads within 5 s of DateTime.Now. The early-read debt line
  has its fix: no query answered before the first step's work.
