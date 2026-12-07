# Build, test and release pipeline

How features get from a session to players without anyone driving it. The rules every session follows are in
`CLAUDE.md`; this page is the machinery.

```
feature.ps1 start   →  worktree + branch feature/<name>
   (the roles, docs/roles.md: spec and failing tests → build → reviews; add docs/releases/next/<name>.md)
feature.ps1 finish  →  the roles' steps are all there → merge main in → check.ps1 in a clean copy → fast-forward main
ship.ps1 (hourly)   →  the newest soaked beta the gate lets through to everyone, with the texts of the older ones (unless held), then the waiting notes as <next>-beta.1:
                       version + notes → release.ps1 (build, test, sign, publish) → commit → checks → ntfy
```

## The scripts (tools/)

| Script | What it does |
|---|---|
| `feature.ps1` | `start <name>`, `list`, `ready <name>`, `finish <name> [-Keep]`. One feature per worktree in `EQLPathfinder-wt`, beside the main checkout. `finish` refuses: uncommitted work, an app change without a release note, a missing step of the roles (docs/specs/README.md lists what it reads), a conflict with main, a red check, or a dirty main checkout. `ready` shows what `finish` would refuse and which reviews the branch needs, and changes nothing |
| `check.ps1` | The gate. First the pipeline's own parts on samples (the release-note parser, the role gate, the hooks), the agents' and skills' front matter, docs/code-map.md against the code (`mapcheck.mjs`), `modelcheck.mjs` (the model gate, with a slip for each rule) and `webcheck.mjs` against copies of the page scripts with one slip in each (a name core.js uses that nothing declares, for each answer that reaches one and for a new answer; any answer taken for the page data; a script that doesn't parse). Then always the solution build (Release), the engine tests and the page scripts (`webcheck.mjs`). The engine tests include the page tests, which open the app's page in headless Microsoft Edge (docs/quality.md): Edge must be installed, and without it they fail and say where they looked. `tools\release.ps1` runs the same tests in every release, as the user in their own session, so no Edge or a failing page test stops that release and the alert says so. Runs the Worker's typecheck and tests when `server/` changed, and the website's typecheck and build when `site/` or `docs/releases/` changed. `-All` runs everything |
| `ship.ps1` | Releases main to the beta when notes wait in `docs/releases/next`, and promotes soaked betas to everyone (see its header and "Two channels" below). Flags: `-DryRun` (shows the beta, the promotion and each hold), `-Pause`, `-Resume`, `-Promote <version>` |
| `install-ship-task.ps1` | Registers the scheduled task (hourly at :25, as you, only while signed in, no window). `-Remove` takes it away |
| `pipeline-common.ps1` | Shared helpers. One lock for finish and ship, which deletes itself if a process dies. The release-note parser. The role gate's rules: which paths need which review, and how a spec is read. ntfy. The private settings' loader and the guard that keeps them out of tracked files (below) |
| `private.ps1` | Loads this PC's private settings into the PowerShell that ran it, for a deploy or a plan by hand |
| `release.ps1`, `publish.ps1` | The steps `ship.ps1` runs; nothing else should call them |
| `publish-github.ps1` | The public repository: one snapshot commit of main per release, by hand (below) |

**Run `check.ps1` and `feature.ps1 finish` with their output as it comes.** In Windows PowerShell 5.1, `*>&1` or `2>&1` on
either script turns a tool's status line on stderr (Biome's "Checked 55 files… No fixes applied.") into an error: the script
stops before the build, and a green check reads as red, exit 1. To keep only the end of a long run, pipe standard output
alone: `.\tools\check.ps1 | Select-Object -Last 25`. (11-30: ten minutes lost to a red that was the redirect.)

## Two channels: the beta first, everyone a day later

Every hourly release goes to the beta channel first. Copies with Join the beta on read the beta feed
(`releases.beta.json`) and the regular one, and take the newer. Everyone else reads the regular feed only
(`releases.win.json`).

- **The beta release:** waiting notes become `<next>-beta.1` (patch + 1, minor + 1, or major + 1, of the highest version shipped on
  either channel; the `.csproj` holds it). It's built, tested, signed and published to the beta feed and
  `EQLPathfinder-beta-Setup.exe`. The regular feed, the installer and What's new stay as they are. Its note is kept in
  `docs/releases/<version>.md` with `channel: beta`, `shipped:` (the run's start, UTC) and `job: true` when a note asked:
  that front matter is the beta's whole record, in git. The website shows regular releases only.
- **The promotion is a collected release.** At most one release to everyone a day: the first hourly run inside the
  window (opens 14:00 UTC, lasts 8 hours; constants in ship.ps1, `EQLP_SHIP_WINDOW_HOUR` and `EQLP_SHIP_WINDOW_HOURS`
  override them) with no release to everyone since it opened, whether hourly, `-Promote` or hotfix. It sends the code of
  the newest beta that has had its 24 hours and that the gate lets through to the regular channel under that beta's
  number (0.1.3-beta.1 becomes 0.1.3). Its text is every older pending beta's text, joined whole: a major's first, then
  oldest first, the re-read line once (`Get-CollectedText`; the hotfix joins with the same `Join-ReleaseTexts`). Its note
  is `channel: stable` with `from: <that beta>`, `passes: <the older betas, oldest first>`, `shipped:` (the run's start)
  and `job: true` when any carried beta asked. The passed betas keep `channel: beta`, never go out on their own, and the
  website lists the release once. homelab-updates says how many beta copies ran the build ("0" when none did) and
  which betas it collects. A hold that clears after the window waits for the next morning. A beta copy moves from
  0.1.3-beta.1 to 0.1.3 and sees the same notes again. The choice of window, candidate and text is in
  `pipeline-common.ps1` (`Test-ShipWindowOpen`, `Get-CollectedRelease`, `Get-CollectedText`), which touch no git, D1 or
  network. `ship.ps1 -DryRun` names the release, the betas it passes and its text.
- **Kept folders:** a promotion doesn't build. It packs `artifacts\publish-<beta version>` again
  (`release.ps1 -FromBuild`), the files the beta copies ran, so nothing may delete those folders. For a note with
  `job: true` the beta release also keeps `artifacts\nas-cli-<beta version>`, and the promotion deploys the one of the
  newest carried beta that asked (a later beta without `job: true` changed nothing the job needs). A folder gone stops
  the promotion with an alert naming it.
- **The NAS job** (`job: true`) runs at the promotion, from the promoted code, because regular copies read the community
  numbers too.
- **The gate** reads production (`Get-BetaSignals`: D1 through `npx cf d1 query`, from `site\`) only in a run that may
  release, so a few queries a day. It's worked out again every run and stores nothing. Each hold alerts on homelab-alerts once a day, naming the build and
  the report's id, never its text:
  - **a new bug report:** any `feedback` row with `kind = 'bug'`, `status = 'new'` and `app` = a beta not yet promoted
    (passed, the candidate or newer) holds the day's release. Once it's triaged (its status is no longer `new`), the
    release goes out at the next run in a window;
  - **an error spike:** an error signature (kind and type) that no regular version reported in the last
    14 days, on at least 2 of the beta's copies and at least a quarter of them, holds that beta and every later one
    (read from the oldest soaked beta up, stopping at the first spike): the release is the newest beta below it;
  - **unreadable:** D1 doesn't answer or the Cloudflare login has lapsed: nothing is promoted, and one alert names the
    soaked builds.

  A report from a regular version holds nothing. The gate sees only beta copies that send reports and usage.
  `read`, `planned`, `done` and `wontdo` all release the hold; a report of another kind (idea, confusing) holds nothing.
  Triage each bug report the day it arrives (the `app-feedback` skill): mark it `planned` once it has a queue row or a
  session, and leave it `new` only for a regression that should keep that beta from everyone. With the hold clear, each
  run in a window releases the newest soaked beta; `ship.ps1 -Promote <version>` sends a named beta to everyone past a
  hold or the window.
- **`hotfix: true`** in a note (docs/releases/next/README.md) sends that release to the regular channel at once, as the
  next regular version, and beta copies take it too. Main holds the waiting betas' code, so their texts go with it
  (joined as a collected release's are), and none of them is promoted after it. It counts as the day's release.
- **`-Promote <version>`** is the rollback and the way past a hold. Velopack never moves a copy to an older version, so a
  rollback sends the old code out again under a new number: `.\tools\ship.ps1 -Promote 0.10.61` packs that build's kept
  files as the next regular version, above everything shipped on either channel. A beta not yet promoted goes out under
  its own number instead. It runs by hand behind the same lock, skips the 24 hours and the gate, and **runs while
  shipping is paused**, since pausing and then rolling back is the likely order. The NAS job is left as it is (by hand:
  `eqlp-prev` on the NAS). Promoting a stable build that has no beta records `from: <that build>`: harmless.
  `-Promote` of a waiting beta is a collected release by hand: the same function, so the texts of the older betas it
  passes, the re-read line once, `passes:` and `job: true` when any asked (the NAS job is deployed as the hourly
  promotion does). Only betas above the highest regular version count as waiting (`Get-PendingBetas`), so the older ones
  are never promoted after it; their notes stay `channel: beta`. `-Promote` of an older build (a rollback) carries its
  own text only and leaves the NAS job as it is. The website's What's new lists regular releases, so each release is
  one entry. The app's What's new shows one release's text: the version that copy updates to (`Updates.cs`, the feed's
  note for the target release); showing every text since a copy's version is another row.
- **Pausing** holds promotions and hotfixes as well as releases. `-Resume` lifts the pause and runs a release in the same call, so a beta is built at once when notes wait. After `-Resume`, the first run in a window sends one
  collected release: every beta that waited, as the newest soaked one with the texts of the rest, not one an hour. A
  lapsed login holds promotions too, but `-Promote` by hand goes ahead.
  Sending every waiting beta to everyone at once, by hand: the `lead` skill, "Sending everything to everyone by hand".
- **Taking it back:** reverting ship.ps1 goes back to straight regular releases; the `.csproj` is already above every beta.

## Versions and notes

- **Version:** patch + 1 by default, minor + 1 if any waiting note says `bump: minor`, or major + 1 (1.0.0) for `bump: major`. A hotfix and a promotion take
  regular numbers (above); the hourly release is `<that>-beta.1`.
- **Text:** `Format-ReleaseText` joins the player's notes' texts (a `bump: major` note first, then `bump: minor`); the first note's opening sentence is the headline. Notes with `player: false` give no text; a release of only those reads "Small fixes and improvements."
- **Re-read:** when any note says `reread: true`, the text ends "- After this update, Pathfinder re-reads your logs once. ..." (in the last list, else after a blank line). Otherwise nothing is added, and a "- No re-read." line in a note is dropped.
- **Afterwards:**
  - `docs/releases/<version>.md` is written (it feeds the website's What's new);
  - the waiting notes are removed;
  - `v<version>` is committed on main.

## Logins it relies on

`ship.ps1` checks every login on each hourly run. Using a login keeps it from lapsing. If one fails, you get a
homelab-alerts notification (at most once a day from the hourly run; a run by hand alerts every time), and nothing ships until it's fixed.
Each login check has a hard time limit, 60 s by default (`EQLP_SHIP_LOGIN_SECONDS`, 1-600, sets it): one that never
answers is ended with its child processes and counts as lapsed, and the alert says it "didn't answer". The hourly
run also waits up to 30 minutes for a finish's lock before it looks for notes.

| For | What | If it lapses |
|---|---|---|
| Code signing | Your Azure CLI login (`az login`) | `az login` |
| Website deploy | Your Cloudflare `cf` login | `npx cf auth login` in `site\` |
| Publishing | The R2 key, encrypted for your Windows account (`%APPDATA%\EQLPathfinder-dev\r2.xml`) | `.\tools\publish.ps1 -ResetKey` |
| NAS job and notifications | ssh key login to the NAS (the private setting `EQLP_NAS_LOGIN`, below) | Add `~/.ssh/id_ed25519.pub` to the NAS's `authorized_keys` |

Hardening for later: a service principal for signing, and a scoped Cloudflare API token, so neither depends on
personal logins.

## Private settings

The repository is public, so it holds no account ID, no login and none of the owner's names. They live in one file
outside it, `%APPDATA%\EQLPathfinder-dev\private.env` (beside `r2.xml`), as `NAME=value` lines: the value is everything
after the first `=`, with no quotes. `tools\private.example.env` is the same eleven names with no values: Cloudflare's
account, zone, two rulesets and two D1 databases, Azure's subscription and two IDs, the NAS's login, and `EQLP_DENY`,
the words no tracked file may hold. IDs, logins and names only: a token or a key never goes in it.

- **The environment is the only way in.** Terraform, Bicep, the Worker's configuration, `publish.ps1` and `ship.ps1`
  read `EQLP_*` from their own process's environment and never open the file. A CI service sets the same names as
  secret variables and needs no file.
- **One loader opens the file:** `Import-PrivateSettings` in `pipeline-common.ps1`. It puts each value into the
  process's environment, so a program started next sees it. The file wins over a variable already set, and the
  environment fills what the file leaves out or blank. It reports each name of the example that has no value either way.
- **The hourly ship loads them itself** before step 1 and needs every name. With one missing it starts no release,
  raises an alert that names the setting (never a value), keeps its log and ends with an error. When the missing one
  is the NAS's login, the alert can't be sent, and the kept log and the task's error are the notice.
- **By hand, one command first:** `.\tools\private.ps1; <the command>`. It loads the settings into the PowerShell that
  ran it and throws, naming them, when one is missing, so nothing after the `;` runs. `infra\cloudflare\tf.ps1` loads
  them itself. Each tool needs only its own: `tf.ps1` its four, a deploy or a migration its database
  (`server/database-ids.ts`), Bicep its two.
- **The gate keeps them out:** `check.ps1`'s "nothing private" step reads every file git tracks and fails, with the file
  and line but never the text, on a home folder, a 192.168 address, a word of `EQLP_DENY` or the value of any other
  setting (`Test-NothingPrivate`). It then puts the environment back, so the build and the tests after it run as a
  stranger's clone would, with no variable set. With no settings at all it passes on the two patterns and says no
  words were denied. With some but not all it fails, naming the missing ones.
- **The NAS has its own file,** `eqlp.env`, with the job's token, account and database (docs/community-job.md).

## The public repository

The source players can read is a snapshot of main's tracked files, one commit per release, made by `tools\publish-github.ps1`
by hand, never by `ship.ps1`. None of this PC's history goes with it (docs/specs/github-launch.md has the reasons).

- **Dry run first:** `.\tools\publish-github.ps1` checks and shows the version, the remote and the commit. `-Push` sends it,
  from your own terminal only (it refuses when `CLAUDECODE` is set). `-Gitleaks <path>` names the scanner; `-Push` needs it.
- **Settings:** `tools\github.json`, read from main's own commit: account, repository, name, email (it refuses while one
  is empty) and `looked`, each unread file (images, fonts: the guard reads text only) with its blob hash, once you have
  looked at it, and `leave_out`, git pathspecs with glob magic (a folder such as `docs/specs/`, or `docs/specs/**/*.png`) left out of the public tree (every check reads what is published). The private settings must all be filled.
- **What it refuses:** a private word in main's tree, a release note waiting, a file not looked at, a gitleaks finding,
  git set to sign, a public ref sharing history with main, a remote whose main isn't the public ref, a tag already
  on another commit, and the same version with a different tree. Every check runs before the commit is made.
- **State:** `refs/public/main` here (no branch, no local tags, no named remote); the remote's `main` and `v<version>`.
  It moves only after a push succeeds. Never forced.

## Watching it

- **Notifications:** ntfy homelab-updates for a beta release, a promotion (with the beta copies that ran it) or a hotfix
  (the version and headline); homelab-alerts for a failure, a lapsed login, a held promotion (above), or a main checkout
  with uncommitted changes. When notes have waited over 2 hours and the hourly run
  released nothing, homelab-alerts names them and how long the oldest has waited (kind "waiting", once a day; never
  while paused). Sending an alert gives up after 30 s, so a hung ssh can't hang the run; the kept log is the notice.
- **Logs:** `artifacts\ship-logs\ship-<time>.log`. Only runs that did something are kept, for 30 days.
- **By hand:** `.\tools\ship.ps1 -DryRun` shows what the next release would be. `.\tools\feature.ps1 list` shows
  what's in flight.
- **Stopping it:** `.\tools\ship.ps1 -Pause` (releases, promotions and hotfixes; `-Promote` still runs), or disable the task in Task Scheduler.

## Not covered

- **The server (`server/`):** migrations, then deploy, both by hand. Migrations have to run before a Worker that
  needs them, and that order is easy to get wrong unattended.
- **The infrastructure:** Terraform in `infra/cloudflare`, Bicep in `infra/azure`.
- **Website pages other than What's new:** deploy them with `npm run deploy` in `site/`. Every release deploys the
  site too, so anything already on main goes out with the next release.
- **When the source goes public:** a GitHub Actions workflow can call these same scripts.
