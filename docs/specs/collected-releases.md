# One release to everyone collects every beta since the last

**Why:** Each landing is its own beta, and each beta goes to everyone under its own number as its 24 hours end, one an
hour. Eighteen betas from 12-01 to the morning of 12-02 meant eighteen releases to everyone in about a day: in-between
builds the beta ran for as little as two hours (0.13.1) went out without the later fixes (#46, #49, #50, fixed in
1.0.0); a player clicks "Restart to update" again and again in one evening; the app shows one version's text, so
most are never read, and the website gets a dozen entries for one day. After: the beta still gets each change as it
lands, and a release to everyone is one build, the newest beta that has had its 24 hours and that the gate lets
through, under its own number, with one text made from every beta it passes.
**Players:** everyone on the regular channel, worst for the one who plays every evening. Beta players see no change.

## What the player sees
Written by the designer on 12-02, from the thirteen betas of 12-01 (0.11.0-beta.1 to 0.16.0-beta.1) collected as one
release, 0.16.0: 16 headlines, 51 bullets, about 1,550 words. The mock-ups use the real dialog and page CSS with that
text, built by Decision 2's rules.

**Today.** A regular player clicks "Restart to update" up to a dozen times a day, and each What's new shows one beta's
few lines. The website lists 0.11.0, 0.11.1, 0.11.2 ... as separate entries for one day.

**After, in the app** ([whats-new-app.png](collected-releases/whats-new-app.png); today's styling of the same text:
[whats-new-app-today.png](collected-releases/whats-new-app-today.png)). One update a day at most, one dialog:

```
Updated to 0.16.0                                                      ×
You were on 0.10.61
**Time you spend hunting outside instances now shows up in History → Visits, as a row like any crawl's.**
  • Each stay in the open world is a row, "Plane of Hate (open world)", ...
  • ...
**History → Visits now names how each zone was played, and the Verdict says how it was judged.**
  • A new Way column after Zone: ...
**On a route, the overlay's Next list now matches Home and Ask.**
  ...                       (scrolls: 16 headlines in all)
**T5-eq is now Major-eq: the same number, with every mote and fragment you loot counted as the Major motes it's worth.**
  • Every page, the overlay and the tour use the new name, and "above T5" now reads "above Major".
  • Ask's farm note now says "Above Major counts Greater and up", which is what it always counted.
  • After this update, Pathfinder re-reads your logs once. ...   (hidden while the re-read runs, as today)
[Got it]                                         Every release on eqlpathfinder.com →
```

**After, on the website** ([whats-new-site.png](collected-releases/whats-new-site.png)): one entry, "0.16.0" under
"December 2, 2026", holding the same text; the betas it passed are not listed (they stay `channel: beta`). The entry
before it is the previous release to everyone (0.10.61, November 30).

**The text form: joined as it is, each note's first line shown as its headline.** The raw notes read well enough
joined: every note already opens with one headline sentence and its bullets (release-notes skill), so the join is a
list of self-contained items, and nothing is lost for the website. What fails is the eye: at the dialog's 560 px, one
screen holds two and a half of sixteen items, and a headline looks like the bullets around it
(whats-new-app-today.png). So:
- **The headline styling is its own row** (user, 12-02): this branch touches nothing under `src/` or the site's
  styling and needs no player release note. What follows is that row's design.
- **Headlines stand out, in the view, not the text.** In the app, `.wn-body p` (app.css) is the headline style: weight
  600, `var(--text)`, 14 px above (none on the first), with the bullets in `var(--soft)`. On the website, `.release p`
  (site.css) the same, 16 px above. No new markup and no change to the stored text, so every old release reads the
  same way. A note with no bullets ("Plan → Leveling lists the race first in the trio that levels it.") is a headline
  alone, which is what it is; so is "Small fixes and improvements." and the app's "This version's notes are on the
  website." These are one CSS rule each. app.css is under `src/`, so this branch then needs a release note, a player
  one: "What's new shows each change's first line as its headline."
- **No topic headings, no heading per beta, nothing cut.** Topic headings need a page per note that nobody in the loop
  can set; beta numbers mean nothing to a regular player (Decision 2); a cut would choose without anyone to choose.
- **Order: a major's text first, then every other text oldest first** (a change to Decision 2's middle tier, below).
  On 12-01, minor-first put 0.13.2's Leveling board and 0.13.1's fix to it after 0.14.0's "set the order of your
  trios", seven items from 0.13.0 that introduced Leveling, and put 0.11.1's "rows no longer say (open world)" ten
  items from 0.11.0's "Plane of Hate (open world)". Oldest first keeps each feature's follow-ups beside it, reads as the
  week went, and still leads with 1.0.0's headline when a major is passed. A beta's minor number says it had a new
  feature, not that its text matters more: 0.11.1 and 0.13.2 were patches with the day's biggest changes.

**States.**
- **One beta waiting (nothing to collect):** as today, its own text, its own headline.
- **Many (the mock):** as above. The dialog scrolls inside its frame (`.wn-body`), "Got it" stays in view.
- **A major passed** (1.0.0-beta.1, then 1.0.1-beta.1 goes out as 1.0.1): "Updated to 1.0.1", first headline
  "Pathfinder 1.0: a route for every relevel, ready for Kunark." The website's entry is "1.0.1"; nothing says 1.0.0
  on its own. Accepted: the number players will quote is the one they run.
- **Re-reading:** the re-read bullet is dropped from each text and put once at the end (Decision 2); in the app it is
  hidden while the re-read runs, and the app's own dim line says so (notices.js, unchanged). On the website it is the
  last bullet of the last item, as a hotfix's is today.
- **Only `player: false` betas:** "Small fixes and improvements.", as today.
- **Beta players:** unchanged; their copy shows each beta's own text as it lands.
- **A copy that skips releases** (on 0.10.x, jumping to the collected 0.16.0): "You were on 0.10.61" and 0.16.0's
  text only, as today; the website link covers the rest. For Decision 6's row: each release's text under a small dim
  line "0.16.0 · December 2", newest first, the headline style above unchanged.
- **The window:** the dialog is `min(560px, 100vw − 48px)` wide and scrolls; nothing new to fit.

**The raw notes, read joined.** Two things read oddly to a regular player, and both are the release-notes skill's to
fix as notes are written, with no change to the data rules:
- "Fixed: Plan → Leveling listed trios whose classes were already at 50." (0.13.1) fixes a fault only the beta had.
  Rule for the skill: **"Fixed:" only for a fault a release to everyone had; for one only a beta had, say what it does
  now** ("Plan → Leveling lists only the trios that still level a class."). That reads true whichever way the
  collecting falls.
- 0.14.0 writes buttons in backticks (`` `Change…` ``), which both pages show as backticks. The skill already says
  quotes; its check should catch backticks.
- Notes for beta-only features ("In the routes beta, ...", "(beta)") describe what regular players can't see, as a
  single release's text does today. Not this change: routes leave the beta at 1.0.

**What changed from the brief's picture, and why:** there was no picture; the one choice past Decision 2 is the
headline style, which costs no data and fixes the one thing the join gets wrong (finding things in it).

## Done when
- [x] Betas that have all had their 24 hours reach everyone as one release, the newest, with its own code; the ones it passes never go out alone - shipcheck `collect`
- [x] Its text, in the kept note and in the feed, holds every passed beta's text, and the next release only what came after - `collect`
- [x] The website's What's new lists it once: one `channel: stable` note - `collect`
- [x] Betas landing an hour apart reach everyone as one release in the day their 24 hours end, not one an hour - `a-day-of-betas` (Decision 1)
- [x] A passed beta's `reread` and `job` carry: the re-read line once, the NAS job runs - `collect-flags`
- [x] An error spike on the newest beta sends the newest one before it, with the texts up to it - `collect-gate` (Decision 4)
- [x] After `-Pause` and `-Resume`, the betas that waited go out as one release, not one an hour - `resume-collects`
- [x] `-Promote` of a waiting beta carries the texts and re-read of the older betas it passes - `promote-collects`
- [x] `ship.ps1 -DryRun` (from the main checkout only; not run by the engineer) names the release, the betas it passes and its text - its output, in the review (the architect's, on shipcheck's throwaway with this branch's scripts)
- [x] The app's and the website's What's new show the collected text in order (a major first, then oldest first), the
  re-read bullet once at the end, and the website one entry - the text is the feed's and the note's: `collect`,
  `collect-major`, `collect-order`. The headline styling and its screenshots are the CSS row's, not this branch's
- [x] The release-notes skill says "Fixed:" only for a fault a release to everyone had, and flags backticks - its diff

## Edge cases
- **Nothing yet:** no beta waiting, or one: as today, one beta, its own text.
- **Too little:** 29 copies active in three days, 4 on the beta, 1 on its newest build (12-02). A passed beta may have
  run on no copy at all; the gate reads the copies of the build that goes out (Decision 4).
- **A state the app never builds:** the cases run the real ship.ps1 hour after hour on a throwaway, as beta-channel did.
- **Old versions in the field:** 24 of 29 copies are still on 0.10.x, as updates wait for a Restart click. A copy
  that skips releases to everyone reads only its target's text (`Updates.cs`): Decision 6.
- **Re-sends and limits:** `reread` from any passed beta: a regular copy re-reads once. A hold alerts once a day.
- **The pipeline itself:** the release packs `artifacts\publish-<newest>`. With `job: true` only on a passed beta,
  no `artifacts\nas-cli-<newest>` was kept (ship.ps1 keeps it only for a beta that asked): Decision 5's facts.
  A set hour (Decision 1) is UTC, as the 24 hours are, so a clock change doesn't move it.
- **The numbers:** the release takes the newest beta's number, so a passed `bump: major` (1.0.0-beta.1) goes out as
  1.0.1 if 1.0.1-beta.1 came after it: the text must still lead with the major's headline (Decision 2).
- **Pause and hotfix:** after `-Resume`, one release. A hotfix already carries the waiting betas' texts; unchanged.

## Readers
- Which beta goes out, and which it passes: owner a new `pipeline-common.ps1` function over `Get-PendingBetas`;
  readers the hourly promotion, `-Promote`, the hotfix's carried texts, `-DryRun`, the homelab-updates notice.
- The collected text: owner one function shared with the hotfix's joining (ship.ps1 hotfix block); readers
  `docs/releases/<v>.md` (website's What's new, `site/build/site-plugin.ts` `changelog`), the feed's notes (`vpk
  --releaseNotes`, the app's What's new), the notice's headline.
- `reread`/`job` of the release: owner the same function; readers the re-read line and the NAS job deploy.

## Decisions
Taken by the architect on 12-02. Nothing here costs money, sends anything new about players or can't be taken back: it
is one script change, and reverting it brings back one promotion an hour. Fields are only added to the kept notes.

1. **How often: at most one release to everyone a day, in a morning window.** A release to everyone goes at the first
   hourly run in a window that opens at 14:00 UTC and lasts 8 hours (09:00-17:00 in the user's winter time), when no
   release to everyone (hourly, `-Promote` or hotfix) has gone out since that window opened. It takes the newest
   soaked beta the gate lets through (4). Why: (a) still floods (qa's count, 18 on 12-01); (c) "24 h since the last"
   drifts an hour later whenever a run starts a second early, and can land in a player's evening; (d) never ships in a
   busy week. A window rather than one hour because the hourly task runs only while the user is signed in, and GitHub's
   scheduled runs start late (7): one missed run must not skip a day. Morning in the US, so the user sees the notice and
   can roll back before the evening's players. A hold that clears after 22:00 UTC waits for the next morning; a hotfix
   and `-Promote` ignore the window, as today.
   *Build:* the time a release to everyone went out is `shipped: <run start, UTC "o">` on its stable note (release.ps1
   writes it for every channel; a stable note without it counts as before any window). A pure function in
   pipeline-common.ps1 answers "is the window open" from the run start and the newest stable `shipped`; the hour and
   length are ship.ps1 constants, overridable by `EQLP_SHIP_WINDOW_HOUR` / `EQLP_SHIP_WINDOW_HOURS` for the cases. A
   malformed `shipped` throws (the run alerts) rather than opening the window.
   *Cases:* shipcheck sets the window hour to `$t0`'s UTC hour, so hours 24 and 48 open windows and every existing case
   keeps its hours (`soak` 24, `report-holds` 26, `pause-holds` 27, `version-major` 49 all fall inside a window). Add
   `release-window`: a beta that soaks at hour 33 (outside) waits until 48; a `-Promote` inside a window closes it. A
   check.ps1 sample tests the function with the default 14:00 UTC, so the default is proven and not only the override.
2. **The text: every passed beta's text, joined as it is, nothing cut.** Nobody is in the loop, so a cut loses text
   the website must keep. Data rules, for the designer's look: each beta's body once, in Format-ReleaseText's order
   applied to betas: a `bump: major` beta's text first, then every other text oldest first, with no separate tier for
   minors (user, 12-02: the designer's order), so the biggest release's headline leads even when 1.0.1 passes
   1.0.0-beta.1. A beta's major comes from its number (x.0.0), as beta notes keep no `bump:`. The re-read line is taken out of each and put once at the end
   when any had it (the hotfix's rule); "Small fixes and improvements." is dropped when another text is there. No
   heading per beta number: regular players never saw those numbers (the designer may add topic headings). One function
   owns this and the hotfix's joining (the spec's Readers), and returns Text, Reread and Job together.
   *Cases:* `collect`, `collect-flags` as written; add `collect-major`: 1.0.0-beta.1 then 1.0.1-beta.1 go out as 1.0.1,
   whose first line is 1.0.0-beta.1's headline.
3. **The record: the stable note gets `passes:`.** `version: <newest>`, `channel: stable`, `from: <newest beta>` (the
   code's source, as today), `passes: <older betas, comma-separated, oldest first>`, `shipped:`, and `job: true` when
   any carried beta asked. Beta notes stay as they are (`channel: beta`), so the site lists the release once and every
   beta keeps its own record. `passes:` costs a line and lets the notice, a GitHub release (7) and a later audit say what
   a release held without diffing bodies. Who else reads it: site-plugin.ts reads version, date and channel only;
   Get-ReleaseRecords reads keys generically and gains `Passes`. Get-PendingBetas needs no change: every passed beta's
   number is below the release's. *Cases:* `collect` also checks `from:` and `passes:` in 0.1.3's note.
4. **The gate: reports hold everything waiting; a spike holds its beta and every later one.** A new bug report on any
   beta not yet released to everyone (passed, the candidate, or newer) holds the day's release, as today. Why: a report
   says where it was filed, not which build caused it; with 1 copy on the newest beta, a report there is as likely about
   code the candidate already has; and the lead triages to `planned` within the day. Spikes are read for each soaked
   beta from the oldest pending up, stopping at the first spike; the release is the newest soaked beta below it (a
   spike on a passed beta holds too, since its code is in every later build). Signals are read only while the window is
   open and nothing has gone out in it, so it's a few D1 queries a day. The notice gives the candidate's copies and names
   the passed betas. Unreadable: nothing goes (as today). *Cases:* `collect-gate` as written; add `collect-report-newer`
   (a new report on a not-yet-soaked beta holds the release, the alert naming it) and a spike on a passed beta.
5. **`-Promote` of a waiting beta is a collected release by hand,** through the same function: the passed texts, the
   re-read once, `passes:`, and `job` when any carried beta asked. It deploys the NAS job as the hourly promotion does
   (the code goes to everyone either way, and the job should run what they run). `-Promote` of an older build (a
   rollback) is unchanged: its own text, the job left as it is. When only a passed beta asked for the job, the job
   deploys `artifacts\nas-cli-<the newest carried beta with job: true>`: a later beta without `job: true` changed nothing
   the job needs, so that build is the job's current code, and nothing new is built. Missing: held with "its files are
   gone", as today. *Cases:* `promote-collects` adds a `-Job` beta and checks nas.txt; `collect-flags` already does.
   Tonight's hand-collected 1.0.0-beta.1 note goes out through today's `-Promote`; once this lands, a beta's note is
   never collected by hand again, or a `-Promote` of it would repeat the texts.
6. **Every text since a copy's version: a row for the lead.** "What's new shows everything since the version you
   had." On download `Updates.cs` (line 157) writes the target's `NotesMarkdown` only. It would read the regular feed's
   assets (`releases.win.json` has each Full release's `NotesMarkdown`), join those above the running version up to the
   target, newest first, the re-read line once, and past five releases end with a link to the website's What's new.
   Beta copies keep the target's text (the collected stable text repeats what they ran). Only copies that already have
   the change benefit (the 24 on 0.10.x won't, on their next jump). Risky by path (Updates.cs) though only the text
   changes, plus the designer; after this branch, so regular texts are disjoint and a join never repeats one.
7. **GitHub carries the functions and the record, not the script.** The choice (window, candidate, passed betas) and
   the text live in pipeline-common.ps1 functions that take the records, the signals and the run start as inputs and
   touch no git, D1 or network, so phase 3's workflow calls them as they are (keep them pwsh 7 and 5.1 alike). The
   state is the kept notes (`shipped:`, `from:`, `passes:`), not this PC, so a runner reads the same. The window suits
   ci-cd's decision 2 (b), an hourly schedule whose runs start late. A GitHub release per release to everyone takes the
   same text as its body and `passes:` for its list; nothing of it is built now.

## Not doing
- Showing every text since a copy's version in the app (Decision 6: another row).
- Changing the beta release, the 24 hours, the spike's thresholds or the hotfix path.

## Where
- `tools/ship.ps1`: the promotion block (after "Promotion: the oldest beta"), `-Promote`, the hotfix's text joining.
- `tools/pipeline-common.ps1` (`Get-PendingBetas`, new functions beside it); `tools/release.ps1`'s front matter (Decision 3); `docs/pipeline.md`.
- `tools/shipcheck.ps1`: the cases above; `train` and `version-patch-minor` no longer expect one release an hour.

## Reviews
- designer: no must fix. Rendered the branch's own Get-CollectedText over the real notes, through notices.js's notesHtml and site-plugin.ts in today's styling: the pending betas plus a made-up 1.0.1-beta.1 after 1.0.0-beta.1 ([review-app.png](collected-releases/review-app.png), [review-site.png](collected-releases/review-site.png): 1.0's headline first, then 0.13.1 to 1.0.1 oldest first, one entry "1.0.1"), and 12-01's thirteen betas ([review-app-end.png](collected-releases/review-app-end.png): the re-read bullet once, last). Every line of every beta is there, no beta numbers or headings, no "Small fixes", no front matter. Fixed the one slip myself: 0.14.0-beta.1's backticks are double quotes. Should fix, for the notes before the next window: if 1.0 takes routes off the beta, the pending texts' "(beta)", "In the routes beta", "On the routes beta" and "Beta only for now." (0.13.2, 0.15.0, 0.17.0) contradict 1.0's own headline in the same release. The skill's new paragraph is clear and sits where a writer looks (rule 4).
- architect: 12-02, no must fix left. Fixed myself: -Promote worked out the passed betas with its own loop, a second formula beside Get-CollectedRelease's; both now read `Get-PassedBetas` (pipeline-common.ps1); ship.ps1's help still described one promotion an hour. Ran ship.ps1 -DryRun on shipcheck's throwaway with this branch's scripts (betas at hours 0, 1, 2 with re-read and job, 20): at hour 26 "Promotion: 0.1.3-beta.1 -> 0.1.3 ... passes 0.1.1-beta.1, 0.1.2-beta.1; NAS job from ...nas-cli-0.1.3-beta.1" and the three texts with the re-read line once, last; at hour 33 "... wait for the next window"; `-DryRun -Promote 0.1.4-beta.1` "Collects: 0.1.1-beta.1, 0.1.2-beta.1, 0.1.3-beta.1" and four texts; nothing released. Checked: each Done-when case fails on the old one-an-hour code (a-day-of-betas, collect, release-window); train and version-patch-minor keep their meaning (own version, own code); the hotfix dropping "Small fixes" beside real text is right; old stable notes without `shipped:` open the first window; a second run in a window finds the first's `shipped:` and stops; a malformed `shipped:` throws (closed). If this lands before tonight's -Promote 1.0.0-beta.1, that -Promote collects by itself: a hand-collected 1.0.0-beta.1 body would then repeat every text.
- lead: acted on the architect's should-fix in this branch: when a spike holds a newer beta and an older one goes out, ship.ps1 now also sends the hold alert to homelab-alerts the same day; collect-gate asserts it (fails without the fix, passes with it).
