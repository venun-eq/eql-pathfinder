# The ship knows a major version: `bump: major` makes 1.0.0

**Why:** Pathfinder 1.0 (release-1-0, the queue's row 8) is a release like any other, on the beta first and to
everyone 24 hours later, but `tools/ship.ps1` only counts up the last or the middle number: a waiting note can say
`bump: minor` (0.16.x → 0.17.0) and nothing more. The user chose a `bump: major` note over setting the version by
hand (12-02). Players see no change from this branch: it is what lets 1.0 arrive as "1.0.0" in the update dialog and
What's new, through the same soak and gate as every release.
**Players:** everyone, through the next releases. This script runs every hour on ordinary releases for days before
1.0's note waits, so a slip in patch or minor would reach every player: those two must come out exactly as today.

## Done when
- [x] A note with no bump line is patch + 1, and a `bump: minor` note is minor + 1, each promoted under its own number, as today - shipcheck `version-patch-minor` (passes today; seen failing with patch, then minor, broken by hand in ship.ps1)
- [x] From 0.17.x, a `bump: major` note waiting beside a minor and a patch note ships `1.0.0-beta.1`, and 24 hours later the same build goes to everyone as `1.0.0`, with a stable note for What's new - shipcheck `version-major` (fails: the beta is 0.18.0-beta.1)
- [x] `-Promote 0.17.4` after 1.0.0 is live sends 0.17.4's code out as `1.0.1`, above everything shipped, and the next note is `1.0.2-beta.1` - shipcheck `version-major`, the same run
- [x] A hotfix with `bump: major` goes to everyone at once as `1.0.0`, and two major notes make one major, not 2.0.0 - shipcheck `version-major-hotfix` (fails: 0.1.1)
- [x] The parser reads `bump: major` (any case) as major and only that; minor, patch and no line read as today - check.ps1 "bump: major is read" (fails: Major is never set)
- [x] A bump the ship doesn't know (`bump: mayor`) refuses the note, naming its file and patch, minor and major, so `finish` stops it before main - check.ps1 "bump: mayor" (fails: read without a word, as a patch)
- [x] A major note leads the release text, ahead of minor notes and fixes, so its first sentence is the 1.0 headline - check.ps1 "a bump: major note leads" (fails: it comes last)
- [x] docs/releases/next/README.md, docs/pipeline.md (lines 38, 80, 82), ship.ps1's own help (line 22) and the release-notes skill (line 41) name `bump: major` - read in review

## Edge cases
- **The pipeline itself, PowerShell 5.1:** the ship runs under powershell.exe 5.1; one waiting note arrives bare (no
  `.Count`), so `$notes.Major` must work on one note as on several. The shipcheck cases run in 5.1.
- **A second copy:** two `bump: major` notes in one release make one major (1.0.0), as two minor notes make one minor.
- **A beta in soak when the major note lands:** it is promoted under its own 0.x number at its 24 hours, and the
  major beta after it (the train case's rule, unchanged).
- **-Promote across the major:** a 0.x build sent out again after 1.0.0 is `1.0.1`, since Velopack never moves a copy
  to an older version; the next note is then 1.0.2-beta.1 with no new `bump: major`. A rollback while 1.0.0-beta.1 is
  still in soak is the same `1.0.1`: everyone gets 0.x's code under that number, and 1.0.0-beta.1 never promotes
  (it's older), as the hotfix case shows for 0.1.1-beta.1. `-Promote 1.0.0-beta.1` past a hold is `1.0.0`.
- **Old versions in the field:** copies on 0.x take 1.0.0 as newer (Velopack orders by version); the server's
  `older()` (server/src/util.ts) and the website's `compareVersions` (site/build/site-plugin.ts) compare the numbers
  field by field, so 1.0.0 sorts above 0.17.4 in both. Nothing reads the first number as 0.
- **A typo in the note:** today `bump: mayor` ships as a patch, quietly. It is refused at `finish` (check.ps1 parses
  every waiting note) and, if one reached main, the hourly ship stops on it as on a note with no front matter.

## Not doing
- Setting a version by hand: the user chose the note (12-02).
- release-1-0's note, its What's new text and routes leaving the beta: the release-1-0 branch.
- A new `-Promote` rule: rollbacks across the major follow today's rule (above everything shipped).

## Where
- `tools/pipeline-common.ps1`: `Get-PendingNotes` (line ~144: `Minor = $meta.bump -eq "minor"`; add `Major`, refuse
  an unknown bump), `Format-ReleaseText` (line ~162: the major note leads).
- `tools/ship.ps1`: the hotfix's number (line ~309) and the beta's number (line ~377), both from `$notes.Minor`
  today. `-Promote` (line ~292) and the 24-hour promotion (line ~352) take their number from the .csproj or the beta
  and need no change: `version-major` proves them across the major.
- Tests: `tools/shipcheck.ps1` (the `version-*` cases, `Add-Feature -Bump`, `Set-AppVersion`), `tools/check.ps1`
  (release text samples). Run: `.\tools\shipcheck.ps1 -Only version` (about 30 s), and `.\tools\check.ps1`.

## Decisions
- **One rank, three values (how updates arrive).** `Get-PendingNotes` reads `bump` once into the note's rank: `major`,
  `minor`, or `patch`/empty/no line (patch), compared without case as `-eq` does today; `Minor` stays as it is and
  `Major` is added beside it. The number in ship.ps1 (:309, :377) is `Major + 1 .0.0` when `$notes.Major -contains
  $true`, else today's two lines, untouched, so patch and minor come out byte for byte as now. `-contains $true`,
  never `if ($notes.Major)`: an array of `$false`s is truthy in PowerShell. Velopack, `older()` and `compareVersions`
  order 1.0.0 above 0.17.x and 1.0.0-beta.1 below 1.0.0 (read, 12-02), so copies on 0.x, offline or two behind, move up.
- **An unknown bump throws, as a note with no front matter does.** `bump: patch` is in use in waiting notes (beta-page-slips,
  history-kept, kunark-rehearsal) and stays accepted. The throw stops the whole hourly run, promotions too, so its
  real guard is `finish` (check.ps1 parses every waiting note); a quiet patch would put the 1.0 headline under 0.17.x.
- **Format-ReleaseText sorts by rank** (major, minor, the rest), each group in the notes' own order; `$all = @($Notes)`
  already covers the bare single note in 5.1.
- **Taking it back:** 1.0.0 can't be: Velopack never moves a copy down, which the user accepted in choosing the note
  (12-02). The rollback during 1.0.0-beta.1's soak keeps today's rule (qa's case, put to the user; recommended).
- **A finish while the hourly ship runs: no window rule is needed.** There is a lock (`Enter-PipelineLock`, a
  delete-on-close file in the .git folder): ship holds it from step 2 (:267) to its end, release.ps1, publish.ps1, the
  commit and the deploy included; finish holds it from merging main in to the fast-forward. Each waits up to 30
  minutes for the other. Two gaps, both safe for this branch: finish checks main is clean (feature.ps1:121) before
  it takes the lock, so a finish during a release refuses ("uncommitted changes": the .csproj mid-release) rather
  than waiting; finish again after the ship's notice. And a ship whose child started before the fast-forward runs
  the old ship.ps1 against the new main: harmless here, since no waiting note says `major` until release-1-0, and
  old and new read patch and minor alike.
- **Who else reads it, what's sent, stored, the server, cost:** untouched. No app, Worker or site change, and the
  version string players' copies send already carries the number as it is.

## Reviews
- architect: no must fix. Patch and minor numbers are the old lines untouched (ship.ps1:309, :377), -Promote and the 24-hour promotion are unchanged and proven across 1.0.0 by `version-major`; tests unchanged since d7ea02a2, each would fail with the feature broken; every waiting note on main and the feature branches says patch or minor. Fixed here: the release-notes skill's headline sentence read wrong.
