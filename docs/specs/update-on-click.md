# Updates install when you click

**Why:** report #34 and a Reddit player were pulled out of a full-screen game (Overwatch) and died. Pathfinder
installed an update by itself (game closed 10 minutes, window hidden) through a progress window that came up over
the game, and sent tray balloons for each release. The user (11-29): updates download by themselves and never install
by themselves; the player clicks "Restart to update" in the app; no Windows notification for a release; after the
restart, a pop-up in the app shows What's new, with a link to the website, and closes easily.
**Players:** everyone with an installed copy. Worst for the regular who keeps Pathfinder in the tray while playing
other games: today's install waits for exactly that moment.

## What the player sees

**Today:** a downloaded update installs by itself once the game has been closed 10 minutes and the window is hidden,
with Velopack's progress window. Balloons say "Update 0.10.48 is ready" and "Updated to 0.10.48". Check for updates
answers in a Windows message box or a "You're up to date" balloon.

**After:** nothing pops up and nothing installs until the player clicks. The cue lives where the player already looks
when Pathfinder is in front of them: the title bar, Settings → Updates and the tray menu.

![An update is ready: title bar, Settings → Updates in each state, tray menu](update-on-click/ready.png)

### 1. An update is ready (downloaded by itself)

- **Title bar:** the gold pill that is there today, right of the status, with new words:
  **"Restart to update to 0.10.48"**. Tooltip: "0.10.48 is downloaded. Pathfinder closes, installs it and opens again
  in a few seconds. Tracking picks up where it left off." (Reuses `UpdatePill` in MainWindow.xaml; only `UpdateText`
  and a `ToolTip` change.)
- **Settings → Updates:** row title "Version 0.10.48 is ready", dim line "Restarting takes a few seconds, and
  tracking picks up where it left off. Or it installs the next time you start Pathfinder.", button
  `.btn.primary` "Restart to update". (Replaces today's "It installs by itself once the game is closed…".)
- **Tray menu:** as today, bold "Restart to update to 0.10.48" at the top.
- **Not** on the rail and not in Help: the title bar is in view whenever the window is, and a second badge says the
  same thing twice.
- **No balloon.** "Update X is ready" is gone.

### 2. The click

From the pill, the Settings button or the tray item: Pathfinder saves its place, closes (overlays too), Velopack's
progress window shows for a few seconds, and Pathfinder opens again **the way it was**: window open on the same page
if it was open, in the tray if it was in the tray. The progress window is fine here: the player asked for it, at
Pathfinder. Whether the game is running doesn't matter; the click is the player's. Tracking resumes from where the
log was read, so nothing is lost.

### 3. If they never click

The pill and the Settings row stay until they do. Velopack installs it **the next time the player starts
Pathfinder**, and that is what players get: Pathfinder doesn't start with Windows, so a start is always the player's
own, at Pathfinder. The Settings line says so. Nothing installs on a timer, on Exit or while the window is hidden.

### 4. What's new, after an update

![What's new after an update, over Help](update-on-click/whats-new.png)

A dialog over the page, the same frame as Report a problem (`dialog.report`, `.rp-head`, `.rp-x`, `.rp-foot`),
560 px wide:

- **Head:** "Updated to 0.10.48" (`.h`), and under it, dim, "You were on 0.10.46" when Pathfinder knows the version it
  ran before (left out when it doesn't). ✕ at the right.
- **Body:** the release's notes as saved at download (`Updater.NotesFor`): the first line as a paragraph, `- ` lines
  as a list, so "No re-read." or the re-read sentence shows as the notes say it. Long notes scroll inside the body;
  head and foot stay put.
- **Foot:** `.btn.primary` "Got it", and at the right a `.link` "Every release on eqlpathfinder.com →", which opens
  `https://eqlpathfinder.com/changelog` in the browser (`WebViewSecurity.OpenExternal`).
- **No notes saved** (the file is missing or for another version): the body is the one line "This version's notes
  are on the website." and the same foot.
- **Closes** with Got it, ✕, Esc or a click on the dimmed page. It shows once per version.
- **When it shows:** the first time the main window is on screen (shown, not minimized) after a start that followed an
  update, by the click or by a launch that installed it. If Pathfinder came back in the tray or minimized, it waits
  until the player opens the window. It never opens or raises the window itself. If a second update lands before the
  window is opened, it shows the newest, with "You were on" the oldest. If the tour or Report a problem is open, it
  waits until that closes. A new install shows the tour, not this.
- **Re-read after an update:** the balloons "Updated to 0.10.48: updating your history" and "History updated" don't
  show after an update; the notes already say the first start re-reads. While the read runs, the dialog adds one dim
  line above the foot: "Re-reading your logs once for this version: a few minutes. Your pages fill in when it's
  done." Re-read balloons that don't follow an update (setup's retry) and "Couldn't read your history" stay as they are.
- **No balloon.** "Updated to X" is gone.

### 5. Check for updates, in the app

No message box and no balloon. The tray's "Check for updates (you have 0.10.47)" opens the window on Settings, scrolled
to Updates, and checks there; Settings' "Check now" checks in place. The Updates row then reads:

| State | Row title | Dim line | Button |
|---|---|---|---|
| Checking (and downloading) | Checking for updates… | A new version downloads while you wait: a few seconds. | Check now, disabled |
| Up to date | You have the latest version | Pathfinder checks again by itself every 3 hours. | Check now |
| Found one | Version 0.10.48 is ready (state 1) | (state 1) | Restart to update |
| Couldn't check | Couldn't check for updates (`.warn`: the player asked and it didn't happen) | The update site didn't answer. Pathfinder tries again by itself in 3 hours. | Try again |
| Copy can't update | as today: "This copy can't update itself" | as today | none |

A background check that fails shows nothing (rule 3: warn only when certain); the next one tries again.

### The window

Narrow window: the pill's 27 characters fit beside the status at the app's minimum width; if a test shows they don't,
cut the status text, never the pill. The dialog is `min(560px, 100vw − 48px)` and its body scrolls.

## Done when

- [x] Title bar pill reads "Restart to update to 0.10.48", with the tooltip - seen in titlebar.png (with a pending update)
- [x] Settings → Updates shows the ready row with "Restart to update" - seen in main-settings-update-ready.png
- [x] Settings → Updates shows Checking, latest, and couldn't-check rows - seen in main-settings-update-*.png
- [x] What's new dialog with version, "You were on", the notes as a list, Got it and the website link - seen in main-whats-new.png
- [x] What's new with no saved notes shows the one website line - seen in main-whats-new-no-notes.png
- [x] What's new during a re-read shows the re-read line - seen in main-whats-new-reread.png
- [x] Nothing installs without a click: Velopack's apply only in `Updater.RestartToUpdate`, reached only from the pill, the tray item and Settings' button - `NothingInstallsAnUpdateWithoutAClick`
- [x] A second launch while a copy runs installs nothing: Velopack's start-up apply is off then - `ALaunchWhileACopyIsRunningOnlyShowsItAndInstallsNothing`
- [x] No balloon or message box for a release, a check or the re-read after an update - `NoBalloonOrMessageBoxAnnouncesARelease`
- [x] What's new is decided by the version change against the version saved last, so a click and a launch that installed read the same; once per version - `WhatsNewShowsOnceForTheVersionThatChanged`, `WhatsNewWaitsAcrossStartsUntilThePlayerHasSeenIt`
- [x] Two updates before it's seen show the newest, "You were on" the oldest - `TwoUpdatesBeforeItIsSeenShowTheNewestFromTheOldest`
- [x] A new install gets the tour, and its first update What's new - `ANewInstallShowsTheTourNotWhatsNewAndTheNextUpdateShowsIt`
- [x] An update from a version that saved none shows without "You were on" - `AnUpdateFromBeforeVersionsWereSavedShowsWithoutYouWereOn`
- [x] A build that can't update saves nothing and shows nothing - `ABuildThatCantUpdateLeavesWhatsNewToTheInstalledCopy`
- [x] A beta, then the release that passes it, each show once; an older version shows nothing; 0.10.9 < 0.10.10 - `ABetaBuildAndTheReleaseThatPassesItEachShowOnce`, `AnOlderVersionShowsNothingAndVersionsCompareAsNumbers`
- [x] The page draws What's new only when the window sends one, with the version, "You were on", the notes as a list and the link - `WhatsNewShowsOnlyWhenTheWindowSendsOne`, `WhatsNewSaysTheVersionWhereYouWereAndTheNotesAsAList`
- [x] No notes: the website line, no "You were on" when unknown - `WhatsNewWithoutSavedNotesPointsAtTheWebsiteAndLeavesOutYouWereOn`
- [x] During a re-read, the dialog's re-read line - `WhatsNewDuringAReReadSaysTheLogsAreBeingReadOnce`
- [x] Got it or ✕ closes it and the page posts `whatsNewSeen` with the version - `GotItOrTheCrossClosesWhatsNewAndTellsTheWindowItWasSeen`
- [x] Settings → Updates: ready, latest, couldn't check, checking, in the designer's words - `TheReadyRowSaysItInstallsAtTheNextStartNotByItself`, `ACheckThatFoundNothingSaysYouHaveTheLatest`, `ACheckThatFailedSaysSoAndOffersTryAgain`, `ACheckUnderWaySaysSo`

No test: the restart itself (Velopack applying, and Pathfinder coming back open on the same page or in the tray) needs
an installed copy and a feed; the user checks it by hand on the first release after this one. Nor "History updated"
held back after an update: one condition in `RebuildThenStartAsync` that the source test can't tell from setup's retry.

## Edge cases

- **Installed at the next start, not by a click:** `VelopackApp.Run()` applies it before the app starts. The start
  sees its version differ from `LastVersion` and What's new waits, as after a click. Velopack's `OnRestarted` isn't needed.
- **Beta:** versions compare as Velopack's do: `0.10.48-beta.1` < `0.10.48`, `0.10.9` < `0.10.10`. Leaving the beta
  never steps back (the Updater's rule), so an older version means a Setup run by hand: nothing shows.
- **A build that can't update** (bin\, no feed): no version, so nothing is saved or shown, and the installed copy's
  waiting What's new is left for it (a second copy on one data folder). No pill; Settings says "This copy can't update itself".
- **Window opened hours later from the tray:** What's new waits in settings and shows the first time the page is
  drawn in a shown, unminimized window. It's seen only when the player closes it; closing the window over it shows it
  again at the next open.
- **No saved notes:** `update-notes.md` is missing or for another version (two downloads, or one installed at a
  start after a newer download): the website line.
- **Two updates in a row:** before the window opened, the newest with the oldest "You were on". A newer release found
  while one is pending replaces it in the pill and the notes file.
- **Re-read after an update:** no "Updated to X: updating your history" and no "History updated"; the dialog's line
  while it runs, gone at the next page data after it ends. Setup's retry and "Couldn't read your history" keep theirs.
- **A check that fails:** in the background, nothing shows and the next one tries in 3 hours. Asked for: the
  couldn't-check row, in fixed words: `LastError` goes to the error log only (a folder feed's path holds a home folder).
- **Nothing yet:** a first start saves `LastVersion` and shows the tour, never What's new.
- **Starting and stopping:** a click during a re-read, an upload or arranging overlays restarts anyway (the player
  asked); the re-read starts again after, as after Exit. Velopack kills the app after 60 s, so `CloseDown` must finish first.
- **Old versions in the field:** players on 0.10.47 and before install this release the old way, by themselves, once.
  Their settings have no `LastVersion`, so their first What's new has no "You were on".
- **Something leaving the PC:** nothing new. The usage count `autoupdate` goes (`site/privacy.html` doesn't name it).
- **Window size:** the pill at minimum width, in `titlebar.png`.

## Not doing

- Installing on Exit or quietly at quit (`WaitExitThenApplyUpdates(silent)`): the user wants nothing installed without a click.
- Checking `SHQueryUserNotificationState` before a balloon: no release balloon is left to check.
- A What's new for a new install: the tour is theirs.

## Where

- `src/EqlPathfinder.App/App.xaml.cs`: `StartUpdater` (balloon, `_autoUpdate`), `MaybeInstallUpdate` and
  `QuietBeforeUpdate` (go), `CheckForUpdates` (rows, not boxes; the tray's opens Settings), `RestartToUpdate` (how it
  comes back), `RebuildThenStartAsync` (balloons), `UpdatedTo`, `StartOverride`
- `src/EqlPathfinder.App/Program.cs`: `OnRestarted`, `StartAfterUpdateArg`
- `src/EqlPathfinder.App/Updates.cs`: `Updater.RestartToUpdate`, `NotesFor`, `Headline`, the class summary
- `src/EqlPathfinder.App/App.Settings.cs`: `RunAction`, `SettingsForPage`; `AppSettings.cs`: the saved state
- `src/EqlPathfinder.App/MainWindow.xaml(.cs)`: `UpdateChrome` (pill, tooltip), `OnMessage` (`whatsNewSeen`)
- `src/EqlPathfinder.App/TrayIcon.cs`: Check for updates
- `src/EqlPathfinder.Engine/Updates/WhatsNew.cs` (stub now); `Pages/PageData.cs`: `PageSettings.WhatsNew`,
  `UpdateCheck` (and `PageDataTests`)
- `src/EqlPathfinder.App/web/index.html` (`#whatsNew`, stub now), `js/settings.js` (the Updates rows), the dialog's script
- `src/EqlPathfinder.App/DevSnapshots.cs`: the designer's shots
- Tests: `tests/EqlPathfinder.Engine.Tests/UpdateOnClickTests.cs`, `WhatsNewPageTests.cs`

## Decisions needed

1. **What's saved:** `WhatsNewState` (last version started, waiting, from) in settings.json, written at start before
   any window; or its own file. Seed "You were on" from usage.json's `LastVersion` for the first update? (qa: no.)
2. **The call on click:** `ApplyUpdatesAndRestart(asset, args)`, whose progress window the player asked for; or
   `ApplyUpdatesAndExit` and a restart of our own, silent.
3. **Auto-apply at startup:** keep `VelopackApp.Run()` installing a pending update at launch (qa: keep; the designer's
   state 3 rests on it). Does that path show a window, and does it matter at a launch?
4. **Coming back the way it was:** the restart's args (`--start-after-update` with Open, Minimized or Tray, and the
   page), and which page names the new start accepts.
5. **The page's messages:** `settings.whatsNew` {version, from, notes, rereading} and `settings.updateCheck`
   (checking, latest, failed, null), posted `whatsNewSeen` {version}; or the existing `notice` path.
6. **A click mid-work** (re-read, upload, overlays): restart anyway, or hold the button until it's done.
7. **Usage counts:** drop `autoupdate`; count the click (`restartUpdate`) or not.

## Decisions

1. **What's saved:** `WhatsNewState` as one property of `AppSettings` in settings.json, not a file of its own: it
   is a preference-sized fact, saved with everything else, and a dev copy can't harm it (`OnStart(saved, null)` returns
   it unchanged). `App` runs `WhatsNew.OnStart` in `StartUpdater` with `current = _updater.CurrentVersion` (Velopack's,
   null on a bin\ copy) and `newInstall = setUp`, then saves at once; `whatsNewSeen` saves at once too, so a crash
   neither loses nor repeats it. No seeding from usage.json (qa's no): with usage off its `LastVersion` is stale, and a
   wrong "You were on" is worse than none, for one release. Versions compare in the engine by SemVer 2 precedence
   (numbers, then a pre-release before its release), without a Velopack reference; the two version tests hold it.
2. **The call on click:** `ApplyUpdatesAndRestart(asset, args)`, as today. Only Velopack can start the new version
   after it has swapped the files (we've exited by then), and its progress window is the player's feedback that the
   click worked: a silent gap invites a second launch mid-install.
3. **Auto-apply at startup:** kept, and it is the safety net: if a release breaks the click path, every copy still
   moves on at its next start, so no one is stranded. It shows the same progress window, at a launch the player just
   made at Pathfinder. **Except when a copy is already running:** the shortcut while Pathfinder sits in the tray starts
   a second process whose `VelopackApp.Run()` would install under the running copy (Velopack's apply stops what runs
   from the install folder), with no `CloseDown`. `Program.Main` checks the single-instance mutex
   (`Mutex.TryOpenExisting`) before `VelopackApp.Build()` and passes `SetAutoApplyOnStartup(!running)`; the second
   process then only signals Show. `OnRestarted` and `App.UpdatedTo` go: What's new reads the version change.
4. **Coming back the way it was:** `[--start-after-update, Open|Minimized|Tray, page]`, built in `App.RestartToUpdate`
   from the window's state at the click (`_main` visible and not minimized: Open; minimized: Minimized; none: Tray)
   and the page it shows. `Program` accepts the two-word form 0.10.47 sends (`Tray`, `Minimized`), since that is how
   this release arrives, plus `Open`; a page is used only if `MainWindow.Go` knows it, else the usual first page.
   Anything else is ignored and Settings' start window applies: the old version always writes args for the new one.
5. **The page's messages:** in the page data, as qa's tests send them: `settings.whatsNew` {version, from, notes,
   rereading} or null, and `settings.updateCheck` "checking" | "latest" | "failed" | null beside the existing
   `pendingUpdate` and `updatesEnabled`; the page posts `whatsNewSeen` {version}. Not `notice`: What's new must outlast
   a hidden window and a restart, and page data is redrawn whenever the window opens. The window sends `whatsNew`
   whenever `WhatsNew.ToShow` has one and no tour is open (the tour's close refreshes), so "shown, not minimized" needs
   no logic: a hidden window has no page, and a minimized one shows it on restore. Seen only from `whatsNewSeen`, and
   only if its version is the one waiting. A pending update wins over `updateCheck` in the row; only an asked-for check
   sets `updateCheck`, and `notes` are the raw saved text (release words, not the player's data; the page lists `- ` lines).
6. **A click mid-work:** restart anyway, as the designer says: the player asked. A re-read starts again at the next
   start (`NeedsRebuild` stays), an upload retries as after Exit. `CloseDown` must finish well inside Velopack's 60 s:
   if anything in it can block on an import, it stops it rather than waits.
7. **Usage counts:** drop `autoupdate`; count nothing new, so nothing new leaves the PC and privacy.html stands. The
   daily `UpdatedFrom` already says a copy moved on; telling a click from a launch install would be a new count, the
   user's to ask for.
- **How updates arrive:** offline or a failed background check shows nothing and retries in 3 h; two versions behind
  downloads the newest full release, as today; a failed apply is Velopack's to recover, and whatever is left
  pending applies at the next start, which decision 3 keeps. Taking it back: a later release can restore any part of this, and old
  copies already install the old way, so nothing here is one-way.

## Reviews

- architect: (11-29) approved, no must fix. The install path holds the decisions: Velopack's apply only in `Updater.RestartToUpdate`, start-up apply off when the single-instance mutex exists (same name as the one created), restart args accept 0.10.47's two words plus Open and a known page; What's new is engine logic with real unit tests, saved at start and at `whatsNewSeen`; `CloseDown` runs before `ApplyUpdatesAndRestart`, so Velopack's 60 s starts after it. The only test edit (PageDataTests fixture) adds the two null keys and keeps its meaning. Should fix, for the next engineer: (1) `App.CheckForUpdates`: a "failed" or "latest" row outlives a later background check; clear `_updateCheck` when the Updater's next check ends. (2) `RebuildThenStartAsync`: a re-read not after an update (Exit mid re-read, after What's new was seen) now ends with "History updated" and no balloon at its start; drop that end balloon when `svc.HasHistory` too, or restore a start one in words the balloon test allows. (3) `MainWindow`: the "Opens a page…" summary now sits above `Pages`; move it back onto `Go`. All of it was fixed in 1131425 (check.ps1 green); the narrow render, titlebar-update-narrow.png, shows the pill whole with a short status beside it.

- designer: (11-29) approved, one should fix. Rendered with `--snapshot` on a copy of the database (`main-js-errors.txt` `[]`); the shots are in `update-on-click/`: `titlebar.png`, `main-settings-update-{ready,checking,latest,failed}.png`, `main-whats-new{,-no-notes,-reread}.png`. Every word on screen is the design's: the pill and its tooltip; the four Updates rows, with couldn't-check in `.warn` and Check now disabled while checking; the dialog's head and "You were on", the notes as a paragraph and a list, Got it, and the link, which opens in the browser through `NewWindowRequested` and `OpenExternal`; the website line when there are no notes; and the re-read line, in the same dim grey as "You were on". Nothing touches. The dialog is 560 px over Help, with the page dimmed behind it. No number lacks a source, no zero reads as a fact and no state blanks. Read as a player, the release note says what changed and when an update installs. Should fix: nothing shows the narrow window. `titlebar.png` is 1280 px wide and shows "0.4.1", but the spec's window case is the pill at the minimum width (980 px) with a version as long as 0.10.48. In `DevSnapshots.cs`, add `titlebar-update-narrow.png`: the same bar rendered at 980 px with `UpdateText` "Restart to update to 0.10.48". If the status and the pill touch there, shorten the status text and keep the pill whole. Idea, taken as built: the mock-up had hairlines under the head and above the foot, and the build uses Report a problem's frame, which has none. That keeps one dialog style across the app. All of it was fixed in 1131425 (check.ps1 green); the narrow render, titlebar-update-narrow.png, shows the pill whole with a short status beside it.
