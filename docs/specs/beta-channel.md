# Beta channel: every release spends a day in the beta before everyone gets it

**Why:** Every hourly release goes to every copy at once, so a bug reaches all players within the hour. Join the beta
has had no build since 0.9.0-beta.3, so it gets nothing early. After this, players in the beta get each release
first. Everyone else gets the same build a day later, unless a bug report or an error spike from the beta stops it.
Players see no new screen in this branch: beta copies update as often as every copy does today, and regular copies
update a day later.
**Players:** everyone. The regular player gets each update a day later, with fewer bad ones. A player in the beta
meets each bug first and downloads each build twice (the beta, then the same code as a regular version).

## Done when
- [x] An hourly release goes to the beta channel only, as `<next>-beta.1`. The regular feed, the installer and What's new stay as they are, the note is kept with `channel: beta`, and homelab-updates names the build - shipcheck `beta-first`
- [x] The first hourly run 24 hours after a beta shipped sends that beta's code (not main's) to the regular channel as `<next>`. What's new shows it, and the notice says how many beta copies ran it - `soak`
- [x] Each hourly beta gets its own patch number (0.1.1-beta.1, then 0.1.2-beta.1), so a regular version never holds less code than the beta with the same number. Betas reach the regular channel in order, each with its own code - `train`
- [x] A new bug report from a beta build holds that build and every later one, which carry its code. An alert on homelab-alerts names the build and the report. Once the report is triaged (its status is no longer `new`), the held builds go out at the next run - `report-holds`
- [x] An error spike on a beta holds it, with an alert that says why - `error-spike-holds`
- [x] When the reports can't be read (D1 doesn't answer, the Cloudflare login has lapsed), nothing is promoted and an alert says so - `gate-unreadable`
- [x] `ship.ps1 -Pause` holds promotions as well as releases. After `-Resume`, a beta that has had its 24 hours goes out - `pause-holds`
- [x] A note with `hotfix: true` sends its release to the regular channel at once, as a regular version, and beta copies take it too. The betas still waiting go out with it, because main holds their code, and none of them is promoted after it - `hotfix`
- [x] `ship.ps1 -Promote <version>` sends the code of any shipped build out again as the next regular version, above every version shipped on either channel. That's the rollback, because Velopack never moves a copy to an older version, and the way past a hold. The next beta is numbered above it - `promote`
- [x] `docs/releases/next/README.md` has `hotfix`, and `docs/pipeline.md` describes both channels, the 24 hours, the gate and `-Promote`. CLAUDE.md's "What ships by itself" says the same, with the user's review - read in review

## Edge cases
- **Too little:** the gate sees only beta copies that send reports and usage. A build that no beta copy ran is still promoted on time, and the notice says "0", so the user knows what the 24 hours were worth. A spike holds only above a minimum number of copies (Decisions).
- **A state the app never builds** (feedback #41): the cases run the real ship.ps1 hour after hour on one throwaway, and never write a "soaked beta" state by hand. Whatever records a beta, the record the cases read is the one ship wrote.
- **The pipeline itself:** the scheduled task runs ship in PowerShell 5.1, and the cases run it the same way. A beta's 24 hours start from the clock at the start of the run that shipped it, so the next day's run at :25, a few seconds later, counts.
- **Old versions in the field:** copies since 0.9.0 read the beta feed when Join the beta is on, and take the newer of the two feeds, never an older one. A beta copy moves from 0.1.2-beta.1 to 0.1.2, the same code, and sees the same notes again (branch B). A copy that leaves the beta keeps its beta build until the regular one passes it.
- **Re-sends and limits:** with `reread: true`, a beta copy re-reads its logs at the beta and not again at the promotion: a re-read follows the engine's version, not the app's. A regular copy re-reads once, at the promotion. A held build alerts once a day, not every hour (`Send-Alert`).
- **A second copy:** the hourly task and a `-Promote` by hand run one at a time behind the pipeline lock, as today.
- **Same name, different thing:** a report from 0.1.2-beta.1 is not a report on the regular 0.1.2. A report from a regular version holds nothing.
- A promotion that fails (pack, sign, upload) leaves main and releases\ as they were, the same way a failed release does today, and the next run tries again. A lapsed login stops promotions too.
- `bump: minor` gives 0.11.0-beta.1, then 0.11.0. A promoted package carries its beta's notes, which the app shows after updating.
- **Something leaving the PC:** nothing new is sent. The gate reads only reports and usage that the app already sends.

## Open for the architect's Decisions
1. How a promoted build is made: re-pack the beta's own published files under the regular version (the same binaries), or build the beta's commit again. And where those files or that commit are kept until then.
2. Where a beta's record lives (when it shipped, held or promoted): the notes' front matter in `docs/releases/<v>.md` (git: survives this PC, and the website already reads it), or the ship state in the common folder.
3. What an "error spike" is, from what's measured today: `app_usage` has each copy's day with its version, channel and error lines. For example: the share of beta copies on the build that have new error lines, against the regular build's share, and the minimum number of copies before it can hold.
4. Which reports hold: `kind = 'bug'` with `app` = this beta, or from any beta not promoted yet (see the user's question 2).
5. `job: true`: run the NAS job at the beta or at the promotion. Regular copies read the community numbers too, so I recommend the promotion, from the promoted code.
6. Whether a hotfix also goes in the beta feed (beta copies already read the regular one).
7. What the cases stand in for: `Get-ShipTime` (the clock) and `Get-BetaSignals <version>` (Reports, ErrorSpike, Copies; it throws when production can't be read), in `pipeline-common.ps1`. Rename both sides freely.

## Not doing
- Branch B: what players see of the beta in the app (a beta badge, Join the beta's wording, beta notes, reports tagged by channel).
- Branch C: a gradual rollout of regular releases (parked).
- What's new on the website for betas: it shows regular releases only, as it does today (`site/build/site-plugin.ts`).
- A hotfix made from the last regular build: a hotfix ships main as it is.

## Where
- `tools/ship.ps1`: the hourly flow (a beta release, then promotions), `-Promote`, and the checks after each kind of release
- `tools/release.ps1`: `-Beta` exists already. The promotion's pack
- `tools/pipeline-common.ps1`: `Get-PendingNotes` (`hotfix`), `Get-ShipTime`, `Get-BetaSignals`
- `tools/shipcheck.ps1`: the cases, and stand-ins for the feed, the website, the clock and the gate
- `docs/pipeline.md`, `docs/releases/next/README.md`, CLAUDE.md

## Decisions
The user's answers (11-30) are settled: a hotfix ships main as it is and carries the waiting betas, and its notice
names them. Any `new` bug report from a beta not yet promoted holds every promotion. A beta no copy ran goes out on
time with "0 copies ran it". The soak is 24 h, promotion is automatic behind the gate, ntfy is sent either way, and the
rollback is `-Promote`.

1. **A promotion re-packs the beta's own published files** (`artifacts\publish-<beta version>`, which release.ps1
   already writes and nothing deletes) with `vpk pack --channel win --packVersion <regular>`. It skips the build and
   the tests, and it's signed and published as any release is. These are the bytes the beta copies ran. The app reads
   its version from Velopack's package (`Updater.CurrentVersion`, which usage, reports, What's new and sharing all
   use), so the re-packed copy says 0.1.1 and never 0.1.1-beta.1. A rebuild of the beta's commit would need a second
   checkout and a build every hour, and it gives bytes nobody ran. release.ps1 gets `-FromBuild <dir>`, which packs
   that folder and leaves the `.csproj` alone. With the folder gone, the promotion stops with an alert naming it
   (fails closed). `-Promote` of a version shipped before this change uses its own `publish-<version>`.
2. **A beta's record is its note's front matter in `docs/releases/`, written by the commit that ships it:**
   `channel: beta`, `shipped: <the run's start, Get-ShipTime, UTC "o">`, and `job: true` when a note asked. A
   promoted note is `channel: stable` with `from: <beta version>` and the beta's text, unchanged. Nothing else is
   stored. Pending means a beta version above the newest stable note, as Velopack orders them; promoted means a stable
   note has `from:` it; superseded means a stable version above it (after a hotfix or a `-Promote`). "Held" is worked
   out again each run from the gate, never stored. The record is in git, so it survives this PC, it's one writer
   (ship) and one commit with the release, and the site already ignores beta notes. The old 0.9.0-beta.* notes have
   no `shipped:` and sit below every stable note, so they are never pending.
3. **An error spike** (from `app_usage`; `app` is the Velopack version, so `app = '<beta>'` is that build's copies):
   an error signature (`kind` + `type` from `body.errors`) that no row of any regular version (no "-" in the version) reported in the
   last 14 days, found on **at least 2** of the beta's copies **and at least a quarter** of them. That's the minimum.
   Comparing shares with the regular build would hold every beta on a chronic error, and a new signature is the
   change's own. The reason in the alert: "a new error (<kind> <type>) on 2 of 5 beta copies". `at` stays out of
   the alert. `Copies` = `COUNT(DISTINCT id) WHERE app = '<beta>'`.
4. **Reports that hold:** `feedback` rows with `kind = 'bug'`, `status = 'new'` and `app` = any pending beta. One
   holds every promotion. A superseded or promoted beta's code already went out, so its reports go through the usual
   triage. The alert names the build and the report's id, never its text. A spike holds that beta and every later
   one. `Get-BetaSignals` throwing (D1 or the login) holds all, with one "couldn't be read" alert naming the soaked
   builds. It runs `npx.cmd cf d1 query $env:EQLP_D1_PRODUCTION` from `site\`, which has `cf` and is already
   logged in, behind the login time limit main has (ship-never-silent). A non-zero exit or output it can't parse
   throws.
5. **`job: true` runs at the promotion, from the promoted code.** At the beta release ship publishes the CLI into
   `artifacts\nas-cli-<beta version>` too (only when a note says `job: true`). The promotion deploys that folder.
   A hotfix builds it from main when it or a beta it carries says so. `-Promote` leaves the NAS job as it is, and its
   notice says so (rolling back the job is by hand, from `eqlp-prev`).
6. **A hotfix goes in the regular feed only.** Copies in the beta read both and take the newer, and 0.1.2 is above
   every pending beta. Its text is its own notes, then each carried beta's text, oldest first, with one re-read line
   at most. Regular players then get What's new for the features the hotfix carried.
7. **The stand-ins stay as the cases have them:** `Get-ShipTime` (Get-Date) and `Get-BetaSignals <version>` →
   `Reports`, `ErrorSpike` (the reason or ""), `Copies`, throwing when production can't be read, both in
   `pipeline-common.ps1`.

**The rules the cases pin, and the ones they leave open:**
- **Numbering.** The `.csproj` `<Version>` on main is the highest version shipped on either channel, and the next is
  its number + 1 (patch, or minor). A promotion under its own number leaves the `.csproj` alone. A hotfix and an
  above-all `-Promote` write theirs.
- **One promotion a run, the oldest soaked and unheld pending beta first,** before the run's beta release. It had
  waited a day, and a beta that fails its tests doesn't stop it. Each promoted note is then its beta's text, and
  never a merge. After a long hold the backlog goes out one an hour.
- **Soaked** means the run's start minus `shipped` is at least 24 h, in UTC, so a run at :25 counts and a clock change
  doesn't.
- **Pause** holds promotions and hotfixes. A lapsed login holds promotions too. Today's `$lapsed` return covers only
  waiting notes.
- **`-Promote <v>`** runs by hand, takes the lock and waits for it, and skips the soak and the gate (doing it by hand
  is the decision). It runs while shipping is paused, because pausing and then rolling back is the likely order. A
  pending beta is promoted under its own number, the way past a hold, so beta copies on later betas don't go back.
  Anything else (a stable version, a superseded beta) goes out as the next number above everything, from its kept
  files (a stable note's `from:`, or its own folder), with its text.
- **One function does a release's steps** (pack, commit, website, NAS, checks, notice) for all four kinds, with the
  restore on a failure as today. After a beta it checks the beta feed and `EQLPathfinder-beta-Setup.exe`, and not
  What's new. `-DryRun` names the beta, the promotion and each hold.
- **Taking it back:** reverting ship.ps1 goes back to straight regular releases. The `.csproj` is already above every
  beta, so the next regular passes them all, and beta copies move onto it. Nothing in the app changes.

**Parts, in build order. Each is one engineer, who commits and hands over:**
- **A. Beta release (~300k).** Merge main first: ship-never-silent rewrote parts of ship.ps1. Then the release
  function, the numbering, `-Beta` from the hourly run, `shipped:` and `job:` in the note, the kept CLI, the checks
  and notice after a beta, and `-DryRun`. Green: `beta-first`.
- **B. Promotion and gate (~450k).** The pending list from `docs/releases`, the soak, the real `Get-BetaSignals`
  (the three queries), release.ps1 `-FromBuild`, the holds and alerts (`hold-<version>` and `gate-unreadable`, once
  a day each, through `Send-Alert`), pause and lapsed logins, and the NAS job at the promotion. Green: `soak`,
  `train`, `report-holds`, `error-spike-holds`, `gate-unreadable`, `pause-holds`.
- **C. Hotfix and `-Promote` (~250k).** `hotfix` in `Get-PendingNotes`, the carried betas' texts and the notice, and
  `-Promote` by the rule above. Green: `hotfix`, `promote`, and the whole `tools\check.ps1`.
- **D. Docs (~100k).** `docs/pipeline.md` (both channels, the 24 h, the gate, `-Promote`, the kept folders),
  `docs/releases/next/README.md` (`hotfix`), ship.ps1's header, `docs/code-map.md`. Also the CLAUDE.md draft for the
  user's review: "What ships by itself" says each release reaches the beta at once and everyone 24 h later unless a
  bug report, an error spike or a pause holds it; `hotfix: true` goes to everyone at once; the NAS job runs at the
  promotion; `-Promote <version>` is the rollback. "Pausing" holds promotions too. "Finish" says main reaches the
  beta within the hour and everyone a day later.

## Reviews
- decisions (architect, 11-30): the Decisions above; the user settled hotfix-from-main, any report from any pending beta holds, promote on time with 0 copies; -Promote runs while paused, spike thresholds 2 copies / 25% / 14 days, the user watches the first real promotion.
- architect: (review, 11-30) two must fix (the spike compared with the newest regular build only, so chronic errors looked new; a control byte in -Promote's error path), three should fix (cf's stderr could break the parse; -Promote past a hold said "Rolled back"; two CLAUDE.md gaps). All fixed in efedf26e and the CLAUDE.md commit. The lead then ran the real gate read-only against production: the stderr fix had `2>$null` inside a double-quoted string, so the child script got a bare `2>` and every query failed (the gate held everything as unreadable). Escaped; Get-BetaSignals on 0.10.40-0.10.60 returns copies, no reports, no spike. No case runs the real query: docs/debt.md.
- user: reviewed and approved the CLAUDE.md change (11-30).
