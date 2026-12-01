# The hourly ship never goes quiet

**Why:** On 11-30 nothing reached players from 0.10.59 (14:28) until a release by hand at about 20:55, and nine
notes waited with no alert. Three hourly runs (16:25, 17:25, 18:25) found a `finish` holding the pipeline lock,
gave up at once and kept no log. At 19:25 the ssh login check hung for the task's whole hour; the task's time limit
ended it, which also swallowed the 20:25 run. After this, the hourly run waits for a finish, a login that hangs is
cut off and alerted like a lapsed one, and notes that wait too long always page the owner.
Players see no change, except that their updates stop stalling for hours unnoticed.
**Players:** everyone who gets updates. Worst for whoever reported the bug a waiting note fixes.

## Done when
- [x] The hourly ship waits for a finish's lock (up to 30 minutes, as finish waits for a ship), then releases - shipcheck `lock-wait`
- [x] Each login check (Azure, Cloudflare, ssh to the NAS) has a hard time limit; one that runs over is ended with its child processes, counts as lapsed, and the "needs a login" alert names it and says it "didn't answer" in its limit. Nothing is released - shipcheck `login-hang`
- [x] The limit is 60 s a login by default; `EQLP_SHIP_LOGIN_SECONDS` sets it (shipcheck uses 5) - shipcheck `login-hang`
- [x] Send-Ntfy has a hard time limit too (30 s): an ssh that never answers is ended and Send-Ntfy returns false, so the alert about a hung login can't hang the run in its turn - shipcheck `ntfy-hang`
- [x] An hourly run that ends without releasing, while the oldest waiting note arrived more than 2 hours ago, sends a homelab-alerts alert that names the waiting notes and how long the oldest has waited. It is its own kind ("waiting") under Send-Alert's once-a-day rule - shipcheck `waiting`
- [x] Notes under 2 hours old send no waiting alert - shipcheck `waiting-fresh`
- [x] A paused ship sends no waiting alert - shipcheck `waiting-paused`
- [x] docs/pipeline.md ("Logins", "Notifications") and ship.ps1's header say the three rules above - read in review

No test: the worst case fits inside the task's hour. Lock wait 30 min + three logins at 60 s + a few alerts at 30 s
+ a release (3 to 4 minutes on 11-30: 14:25 to 14:28) is about 40 minutes. The architect checks the sum.

## Edge cases
- **Nothing waiting:** the ship still waits for the lock (a finish may be bringing a note), then ends with no log
  and no alert, as today.
- **Too little:** a note that arrived under 2 hours ago is normal (the next hour ships it): no alert.
- **A second copy:** a hand run already waits for the lock; two finishes back to back may keep the ship waiting
  the full 30 minutes. A scheduled ship that gets the lock after another ship released finds nothing and ends.
- **The lock is held past 30 minutes:** no release, and the run ends as Enter-PipelineLock's timeout makes it end
  today (the log is kept). The waiting alert is what pages once notes pass 2 hours.
- **Starting and stopping:** a run the task ends at its hour runs no catch and sends nothing; the next hour's run
  sends the waiting alert. A hung login's child processes (az.cmd's python, npx's node, ssh) are ended with it,
  so none is left holding a file or a connection.
- **A login that is slow but answers in its limit** counts by its exit code, as today.
- **The alert travels over the NAS login:** when ssh is the login that hangs, Send-Ntfy's own limit ends its try,
  and the kept log is the notice (the same as with private settings missing today).
- **Once a day:** a lapsed login can send two alerts a day ("logins" and "waiting"); each kind at most once.
- **The pipeline itself:** Windows PowerShell 5.1 under the task (`conhost --headless`, no console); the
  scheduled wrapper keeps a log only when it matches SHIPPED|ALERT|FAILED|Exception, so every alert above prints
  "ALERT" to it.
- **Something leaving the PC:** the waiting alert carries note titles and an age in hours, never a login's value,
  a name, or a log path's contents.
- **Paused:** no alert of any kind, however long notes wait (`-Pause` is the owner's choice).
- **Arrival time:** a note's arrival is its file's write time in the main checkout (finish's fast-forward writes
  it; Get-PendingNotes already sorts by it). A checkout that rewrites the files makes the alert late, never early.

## Not doing
- Time limits on what runs after SHIPPED (the NAS job's ssh and scp, `npm run deploy`, the live checks). A hang
  there loses the "released" message and the checks, not the release; it goes to docs/debt.md.
- Changing the task's 1-hour limit or its IgnoreNew rule: the run fits inside them.
- Changing how long finish waits for a ship.

## Where
- `tools/ship.ps1`: step 1, the logins (`az account get-access-token`, `npx cf auth whoami`, `ssh.exe ... true`);
  step 2, `Enter-PipelineLock "ship" -NoWait:$Scheduled`; `Send-Alert`; the waiting check, on every way out of
  a run that didn't release.
- `tools/pipeline-common.ps1`: `Send-Ntfy` (`cmd.exe /c "ssh.exe ..."`), and any shared runner with a time limit.
- `tools/shipcheck.ps1`: the cases above, the stand-ins `Wait-StandInHang`, `az-lapsed`, busy.ps1's `pipelock`.
- `docs/pipeline.md`: "Logins" (line 43) and "Notifications" (line 102).

## Decisions
- **One runner with a hard limit, in pipeline-common.ps1** (`Invoke-WithLimit <seconds> <exe> <args>`, any name):
  `[Diagnostics.Process]` with `UseShellExecute = $false`, `CreateNoWindow = $true` (no window on a hand run while the
  owner plays), output to a temp file that is printed to the log afterwards (no pipes to deadlock), `WaitForExit(ms)`;
  on a timeout `taskkill.exe /T /F /PID` (as shipcheck's `Invoke-Ship` does) and it returns "timed out", not a code.
  A child that won't start counts as lapsed too: the logins fail closed.
- **The logins go through a child powershell.exe** that dot-sources the same `pipeline-common.ps1` ship loaded
  (`Join-Path $PSScriptRoot`) and then runs `& az ...` / `& npx.cmd ...` / `& ssh.exe ...` and `exit $LASTEXITCODE`,
  passed with `-EncodedCommand` (no quoting through two shells). Functions come first in that child as in ship, so
  shipcheck's stand-ins answer there, and `Wait-StandInHang`'s sleeper is a descendant that `/T` ends. In real runs
  the tree is powershell → cmd (az.cmd, npx.cmd) → python/node, each parent alive while its child runs, so `/T`
  reaches them all. Why not jobs or runspaces: `Stop-Job` leaves native grandchildren running; a Win32 job object
  is the fallback only if a review finds orphans. The three run one after another (simpler; the sum fits).
- **Send-Ntfy keeps its cmd line** (`cmd.exe /c "ssh.exe ... < tmp > nul 2>&1"`) and runs it through the same runner
  with 30 s; on a timeout it warns and returns false. Its signature and return stay as they are for every caller.
  The alert about a hung ssh travels over that ssh: accepted, the kept log is the notice (as with a missing NAS
  login today). A second way to page (ntfy reachable from outside the NAS) is out of this change.
- **`EQLP_SHIP_LOGIN_SECONDS` is accepted:** a whole number 1-600, anything else is 60. It passes through the
  scheduled wrapper to the child as the environment does, which a `-LoginSeconds` parameter wouldn't without more
  code. Set too low on this PC it fails closed and loud (every login "didn't answer", nothing released). It is not a
  private setting: it goes in ship.ps1's header, not private.example.env.
- **The waiting check goes in the scheduled wrapper**, after the child ends and before the keep-the-log test: the
  only place that sees every way out (a return, `exit 1`, a throw, Enter-PipelineLock's 30-minute timeout). It needs
  no reason, only state: not paused, notes still in `docs\releases\next`, the oldest written over 2 hours ago. Titles
  come from Get-PendingNotes in a try; on a throw (a bad note) the file names stand in, so the alert still goes. To
  do that, `Send-Alert` and `$stateFile` move above the wrapper, the wrapper runs `Import-PrivateSettings` (Send-Ntfy
  needs the NAS login), `$logPath` is the current `$log`, and the wrapper appends the "ALERT: ..." lines to `$log`
  itself (its Write-Host reaches no file) so the log is kept and named. Hand runs get no waiting alert: the owner is
  there. Errors in the check are caught; the task's exit code stays the child's.
- **Arrival is the note's LastWriteTime in main**, as decided by qa: a fast-forward writes the file then, and every
  mistake (a note edited by a later merge, a fresh checkout) makes the alert late, never early. A commit date would
  page early: a fast-forward keeps the branch's dates, which can be days old.
- **The sum, checked:** private settings + three logins at 60 s (3 min) + the login alert (30 s) + the lock wait
  (30 min, plus up to one 20 s poll) + the release (3-4 min on 11-30) + after SHIPPED (website, NAS job, checks: no
  limit, about 2 min normally) + at most two more alerts (1 min) + the waiting alert (30 s) ≈ 41 minutes. 19 minutes
  are left under the task's hour; IgnoreNew then swallows no run. What has no limit (after SHIPPED, release.ps1
  itself) stays as it is: docs/debt.md.
- **Stored, sent, taken back:** a new key "waiting" in eqlp-ship-state.json, which an older ship ignores. The alert
  goes to the owner's own ntfy on the NAS with note titles and hours, nothing about players: no privacy.html change.
  Undone by reverting the commit. pipeline-common.ps1 is loaded by finish and every hourly ship: the runner is new
  and Send-Ntfy's contract is unchanged, so worktrees in flight and their finishes are unaffected.

## Reviews
- architect: one must fix (11-30): a login tool that couldn't run (not on PATH) left `$LASTEXITCODE` null, so the timed child exited 0 and the login read healthy (failed open). Fixed with `$global:LASTEXITCODE = 1` at the child's start and the `login-missing` case, which the lead saw fail with the line removed and pass with it. Two should fix, both fixed: `Invoke-WithLimit` keeps `TimedOut` when the output can't be read after a kill, and its temp file is made inside the `try`; the wrapper's log write can't throw before `exit`. Full shipcheck green on c01e8100 (lead).
