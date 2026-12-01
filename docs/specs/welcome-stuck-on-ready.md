# Setup never leaves a player stuck on Ready

## Why

A player reported on Discord: setup's last step said "Finishing your history", "Reading <name>'s log… 100%", and
Start tracking stayed greyed out for good. Nothing said what went wrong, there was no way on, and nothing reached us.
After this, when the read fails or stops moving, the step says so in plain words, offers Try again only where the
player can change the outcome, lets them start tracking anyway, and sends us a report they've read first.

Cause (not yet confirmed for this player): a failed read posts its error, but the Ready step never shows it and its
button waits for a "done" that never comes; and when the read finishes but the summary after it fails, only
`error.log` hears of it. A read that hangs looks the same.

## Players

Every new player, at their first minutes with the app; worst for **New, log just turned on** and **New to the app, old
to the game**, who have nothing else open yet and no way to reach Help. The **Change character** setup (Your log,
Reincarnations, Ready) gets the same.

## Picture

Before (today, made-up name) and after, rendered from `welcome.html` with the new parts drawn in (headless Edge at
the window's 1000×640, not the real window: the welcome window has no mock mode):

| Before | After: failed, no fix the player can make |
|---|---|
| ![before](welcome-stuck-on-ready/before.png) | ![failed](welcome-stuck-on-ready/failed.png) |
| **After: failed, the player can fix it** | **After: nothing moved for 2 minutes** |
| ![in use](welcome-stuck-on-ready/in-use.png) | ![stalled](welcome-stuck-on-ready/stalled.png) |
| **After: Send a report open** | **After: report sent** |
| ![report](welcome-stuck-on-ready/report.png) | ![sent](welcome-stuck-on-ready/sent.png) |

## What the player sees

Reused from `welcome.html`: `.card`, `.checks` rows (`!` in amber for History), `.verdict` with `ICON.warn`, `.btn`,
`.btn.quiet`, `.btn.primary`, `.sublbl`, `.next3`, `.small`. New: one card style for the problem (`.card` with an
amber-brown border, a bold amber first line, a muted line of why, and the error's own text small in a monospace grey
line), and the report form inside it (a textarea and one text box, styled like the page's inputs).

**1. The read failed, and the player can fix it.** Only these causes, told apart by the error: the log or the
database in use by another program; the disk full. Eyebrow "Almost there", title "Your history didn't finish reading".
- In use, the log: **"Another program has <name>'s log open, so Pathfinder couldn't finish reading it."** "Often a
  backup, a virus scan or OneDrive. Close it, or wait a minute, then try again."
- In use, the database: **"Another program has Pathfinder's history open, so it couldn't save yours."** "Usually a
  second copy of Pathfinder: close it from the compass by the clock, then try again."
- Disk full: **"The disk is full, so Pathfinder couldn't save your history."** "Free some space, then try again."
- Buttons: **Try again** (`.btn`), **Send a report** (`.btn.quiet`). Try again goes back to "Finishing your history"
  with the bar from 0%, and on success to "You're ready". Failing again shows this card again.

**2. The read failed, cause unknown.** Same title. **"Pathfinder stopped at <n>% of <name>'s log."** (at 100%: "Pathfinder read all of <name>'s log, then stopped.") "It hit an
error it didn't expect, so trying again would stop the same way. A report tells us what went wrong." Then the error's
message on its own line (this PC only). One button: **Send a report** (`.btn`). No Try again.

**3. Nothing moved for 2 minutes** (no new percent and no finish since the last one). The title stays "Finishing your
history" and the bar stays. Under the bar, a `.verdict`: **"Nothing has moved for 2 minutes."** "It may still finish,
or it may be stuck. Start anyway to read it again in the background, or send a report." Button **Send a report**. If
the read then finishes, the step becomes "You're ready" as today.

**In 1, 2 and 3:** the checks show `!` History "not read yet" (3: "still reading"); "What happens next" starts with
"Start anyway, and Pathfinder follows your log from now and reads your history again in the background. Until that
works, History and your usual pace are missing your earlier crawls." and keeps today's lines after it, without "This
tour lives under Help". The footer's button reads **Start tracking anyway**, enabled; it stops this read, finishes
setup, and the app reads the history again as it does after a read that was closed part way.

**4. Read, but its summary failed.** History is there, so this is "All set / You're ready" with **Start tracking**
enabled, as today, except the History row: `!` "read; its summary couldn't be shown here · Send a report" (a `.link`).
The Reincarnated row is left out.

**5. Send a report.** Opens in place of the problem card's text (Ready only; the footer's button turns plain `.btn`
while it's open, so Send is the one gold button). Title **"Send a report"**, then "This is everything it sends, and
you can add to it. Your character's name, folders and clock times are taken out." A textarea, editable, filled with:
```text
Setup stopped on its last step (Ready): <the read failed at 100% | the summary failed | nothing moved for 2 minutes at 100%>.
<each error.log entry this setup wrote, without its [date time], first 8 lines of each>
Log: 14 files, 212.4 MB. Windows 11 (26300), 100% scaling.
```
the character's name replaced by `<character>` and every folder by `<folder>` (`…\<folder>\eqlog_<character>_erudin.txt`).
A box: placeholder "Your Discord name, if you'd like an answer there (optional)". A `.small` line: "Also sent:
Pathfinder's version, and an anonymous id so Help → Your reports can show you our answer." **Cancel** (`.btn.quiet`)
and **Send** (`.btn.primary`; "Sending…" while it goes). Sent: the card closes the form and adds "✓ Report sent. Our
answer will show in Help → Your reports." (✓ in `.good`); the Send a report button goes. Not sent: the form stays,
the text kept, and the server's words in `.warn` beside Send ("It didn't send (no connection?). Your text is still
here; try again." or the daily limit's).

What's sent: `FeedbackClient.SendAsync` unchanged, kind "bug", page and from "welcome", the textarea as `text`, the
box as `contact`, `withErrors` false (the error lines are already in the text, cleaned). Nothing else.

**6. Reincarnations step, when the read already failed** (today: "Couldn't read the log: <message>"): the same bold
line as 1 or 2, then "The last step lets you start anyway or send a report."

**7. After Start tracking anyway**, the tray's balloons tell the truth: "Reading your logs" / "Setup couldn't finish
reading your history, so it's trying again. A few minutes." On success, today's "History updated". On failure,
"Couldn't read your history" / "Pathfinder is following your log live. Help → Send feedback, with the error log
ticked, tells us what went wrong." (today it says "History updated" either way).

## Done when

- [x] A failed read with the log in use shows card 1 with Try again and Send a report, and Start tracking anyway enabled - seen in welcome-ready-in-use.png
- [x] A failed read of unknown cause shows card 2, its percent and the error's message, no Try again - seen in welcome-ready-failed.png
- [x] Two minutes with no progress shows the stalled line under the bar and Start tracking anyway - seen in welcome-ready-stalled.png
- [x] A read whose summary failed shows "You're ready", Start tracking enabled, and the History row's `!` line - seen in welcome-ready-summary.png
- [x] Send a report shows the cleaned text (no name, folder or clock time), the Discord box and the "Also sent" line - seen in welcome-ready-report.png
- [x] A sent report shows "✓ Report sent." and the form is gone - seen in welcome-ready-sent.png
- [x] The Reincarnations step after a failed read names the cause and points to the last step - seen in welcome-reinc-failed.png
- [x] A log another program holds stops the read as in use, with Try again and how far it got - `ALogAnotherProgramHoldsStopsTheReadAsInUseWithTryAgainAndHowFarItGot`
- [x] An error nobody expected stops the read with its message, and no Try again - `AnErrorNobodyExpectedStopsTheReadWithItsMessageAndNoTryAgain`
- [x] Only the log or database in use and a full disk are told apart, by their codes, never their words - `OnlyTheCausesAPlayerCanFixAreToldApart`
- [x] Try again reads from 0% and finishes once the cause is gone - `TryAgainOnceTheLogIsFreeReadsFromZeroAndFinishes`
- [x] A summary that fails after the read still lets the player start - `ASummaryThatFailsAfterTheReadStillLetsThePlayerStart`
- [x] No new whole percent for 2 minutes is stuck, until the read moves or finishes - `AReadWithNoNewPercentForTwoMinutesIsStalledUntilItMovesOrFinishes`
- [x] A read that stopped part way is read again when tracking starts (today the older file's offset stays, so it isn't) - `AReadThatStoppedPartWayIsReadAgainWhenTrackingStarts`
- [x] The report's text holds no character name, folder, clock time or log line, and says how setup stopped - `TheReportHoldsNoCharacterNameFolderClockTimeOrLogLine`, `TheReportSaysWhichWayTheSetupStopped`
- [x] Another character's `eqlog_<x>_` name is taken out too - `AnotherCharactersLogNameIsTakenOutToo`
- [x] An error that isn't Windows' or SQLite's goes with its label, type and frames, and "<message kept on this PC>" for its words - `AKeyQuotedByAnErrorThatIsntWindowsOrSQLitesStaysOnThisPC`
- [x] When cleaning throws or no character is known, only the report's first and last lines go - `WhenCleaningCantBeTrustedOnlyTheFirstAndLastLinesGo`
- [x] After a failed read and a live step, the next start still has no history, so it reads it again - `AFailedReadThenALiveStepSavesNoHistoryForTheNextStart`
- [x] The report fits the server's 4,000 characters with room for the player's words, newest entries kept - `TheReportFitsWhatTheServerTakesWithRoomForThePlayersWords`
- [x] Both silent paths reach the page: with the log held open by another process, the setup self-test ends on card 1 with Start tracking anyway enabled, finishes setup, and the re-read's failure gives the "Couldn't read your history" balloon - the self-test's `selftest.json`
- [x] site/privacy.html says feedback is sent "from Help, Report, or setup when it can't finish", with what it carries - read in the diff of site/privacy.html

No test: the window posts what `SetupRead.RunAsync` returns, in one place, for a fault and a failed summary alike. The
outcome is tested in the engine and the self-test sees a fault end to end; a summary can't be made to fail from outside.

## Edge cases

- **Nothing yet** (log turned on today, a few KB): the read ends in a second, before any stall line could show. An
  empty log reads as 100% and done.
- **A second copy** (a developer copy, a second Pathfinder) holding the database: SQLite busy or locked, card 1's
  database words. Its 30 s busy wait counts toward the stall clock.
- **Starting and stopping:** closing the window mid-read cancels it: no card, no report, nothing in error.log. Back
  and on again after a failure starts a new read (today `StartImport` keeps the faulted one and asks it for a
  summary). Start tracking anyway while stalled cancels the read (`CancelImport`, 5 s) and then finishes.
- **A read that stopped part way** keeps the read files' offsets in memory: tracking must re-read, not follow on from
  half a history (the test above; `App.TryResume` already resumes a set-up copy with no history).
- **Locale:** Windows words errors in the player's language, so only codes decide: HResult 0x80070020/21 in use,
  0x80070070/27 full; SQLite 5/6 in use, 13 full. The report's numbers are invariant (212.4 MB on a German PC too).
- **Something leaving the PC:** only on Send, only the textarea and the box, `withErrors` false. The textarea's start
  is cleaned: the name (any case, alone) and any character's in `eqlog_<x>_` become `<character>`; an error's own
  words go only for `System.IO.*`, `UnauthorizedAccessException` and `SqliteException`, any other's become
  `<message kept on this PC>`; every drive, UNC or
  forward-slash path, spaces and all (`OneDrive - Home`), becomes `<folder>`; every `[date time]` and `h:mm` goes; a
  quoted log line (`[Ddd Mmm dd hh:mm:ss yyyy] ...`) becomes `<log line>`, as it can hold another player or chat.
  What the player types goes as typed.
- **Re-sends and limits:** Send is disabled while sending; once sent, the card offers no second report this setup.
  The server takes 4,000 characters of text: the report's start keeps to 3,000, the newest entries kept.
- **A message that isn't the page data:** welcome.html has its own `feed`; the outcome and `feedbackSent` are kinds it
  handles, and any other kind still changes nothing.
- **Window size and scaling:** a long error line (a path) wraps inside the card at 1000x640 and 150%.
- **Old versions in the field:** the server is unchanged; `page` "welcome" is a new value within its 40 characters.

## Not doing

- Try again for a cause that would fail the same way (2). The user doubted it helps; it's offered only where the
  player can change something first.
- A screenshot in the setup report: the text says more, and the window has no capture.
- More causes with a card (permissions, a corrupt database): they read as unknown, and their reports say which
  deserve one.
- Any change to the server or to `FeedbackClient.SendAsync`.

## Where

- `src/EqlPathfinder.Engine/Live/SetupRead.cs` (new, stubs today): `SetupCause`, `SetupOutcome`, `SetupRead.Classify`,
  `SetupRead.RunAsync`, `ReadStall`, `SetupReport.Text`. Tests: `tests/EqlPathfinder.Engine.Tests/SetupReadTests.cs`.
- `src/EqlPathfinder.Engine/Live/TrackerService.cs`: `ImportCoreAsync`, so a read that throws leaves the history to
  read again.
- `src/EqlPathfinder.App/WelcomeWindow.xaml.cs`: `StartImport` and `SendRosterAsync` post the outcome; a timer on
  `ReadStall`; `StartImport` restarts a faulted read; `Finish` on a failed or stalled read; the report from
  `AppSettings.ErrorLogPath`, sent by `FeedbackClient.SendAsync("bug", text, contact, false, "welcome", "welcome")`;
  the self-test's locked-log run (`App.SelfTests.cs` checks it).
- `src/EqlPathfinder.App/App.xaml.cs`: `RebuildThenStartAsync`'s balloons (section 7).
- `src/EqlPathfinder.App/web/welcome.html`: `feed`, `renderReady`, `renderReinc`'s error card, `#next`, the report form.
- `src/EqlPathfinder.App/DevSnapshots.cs`: the welcome-ready-* and welcome-reinc-failed shots.
- `site/privacy.html`: setup as a third place feedback is sent from.

## Decisions

The architect's, before code (11-25). The two marked **(user)** are settled: the user answered both on 11-25, as
written here.

### The shape

- **`SetupRead`, `ReadStall` and `SetupReport` stay in the engine, as qa stubbed them** (rule 4: the cause, the
  2 minutes and the cleaning are where tests reach). Settled inside that:
  - `SetupOutcome.CanRetry` is worked out (`!Read && Cause != Unknown`), so it can't disagree with `Cause`. The
    outcome also carries the exception (`Fault`, never serialized), and the window writes error.log from it in the one
    place it posts an outcome: "import" for a read, "welcome roster" for a summary.
  - `RunAsync` reports 0, awaits `ImportHistoryAsync`, then the summary. `Percent` is the last whole percent it
    reported, so "stopped at n%" is the bar's own number. A cancel is no outcome: it throws
    `OperationCanceledException`, and the window posts and logs nothing (closing mid-read).
  - The summary has one entry, `SetupRead.SummarizeAsync(svc, summary)`, which `RunAsync` calls and
    `SendRosterAsync` becomes. A failed summary then has one shape whichever path reached it, and it runs only after
    a read that was read (`SaveCounts` too: today it asks a failed read for its roster).
  - `Classify` walks `AggregateException` and inner exceptions and takes the first match, by `HResult` and by
    `SqliteErrorCode` (the primary code, so SQLite's extended busy codes are still 5).
- **Messages to the page:** the outcome stays `imported` with fields added (`read`, `summaryFailed`, `cause`,
  `canRetry`, `percent`, `error`); `stalled` (true or false) and `reportText` are kinds of their own. The page picks a
  card's fixed words by `cause` and draws `canRetry` and `stalled` as sent. It decides nothing, and the window checks
  again on every message that acts (below).

### Where the stall timer runs

- **In the window, on the 2-second `_poll` tick it already has.** One `ReadStall` per read, made with
  `TimeProvider.System`: `Moved` in the same `Progress<double>` callback that posts the bar, `Finished` when
  `RunAsync` returns or is cancelled, and the tick posts `stalled` when `Stalled` changes. It measures what the player
  sees (the bar, on the UI thread) with no second timer or thread, and the rule itself stays in the engine.
- `ReadStall` reads `GetUtcNow`, so a daylight-saving change isn't 2 minutes. A PC that slept shows the line until the
  next percent: accepted, the line says it may still finish.
- `ReadStall.After` gets its reason beside it (rule 7): the user's 2 minutes (11-25), four times the longest honest
  silence, SQLite's 30-second busy wait.

### A read that stopped part way

- **It leaves the service as it was before any read.** In `ImportCoreAsync`, when the read threw or was cancelled:
  a new `Checkpoint`, a new engine, the lists and the unsaved batch cleared. Memory only: the store may be what
  failed, and the next read's `Reset` clears its part rows. `HasHistory` is then false and `StartTracking` reads
  again (qa's test), and the live loop never adds the live log to half an engine.
- **Until a read finishes, no checkpoint is saved.** While `_importFailed`, `SaveCheckpoint` commits its rows with a
  null checkpoint. Otherwise section 7's failure ("following your log live") would save the live log's offset as a
  whole history, and no later start would read the rest. This way every start tries again until one read finishes,
  which is what "until that works" promises. It also settles the debt line on `_importFailed` living in memory only
  (share-without-derived, 11-25): the review strikes it. **Test (qa, written):** `AFailedReadThenALiveStepSavesNoHistoryForTheNextStart`.
- **`TrackerService.ReadFailed`** (`_importFailed`, read-only) is the one flag `RebuildThenStartAsync` reads for
  section 7: true before the re-read picks "Setup couldn't finish reading your history", true after it picks
  "Couldn't read your history". The window passes nothing of its own.
- **One read at a time on a service.** `ImportHistoryAsync` waits for an earlier read on the same service to end,
  however it ends, before it starts. "Start tracking anyway" on a stalled read cancels and waits 5 seconds, and a read
  inside SQLite's 30-second wait can outlast that: the app's re-read then queues behind it and never runs beside it
  on one engine.

### Back and on again, Try again, Start tracking anyway

- **The window keeps one current read:** its service, its `Task<SetupOutcome>`, its cancel source and its
  `ReadStall`. `StartImport` for the same character: still running, leave it; ended and read, post it again with the
  summary refreshed; ended and not read, start a new `RunAsync` on the same service (`ImportCoreAsync` resets at its
  start; qa's Try again test is exactly this). Try again sends the same `import` message, so there is one way to
  restart and no faulted task to reuse.
- **`Finish`** refuses while a read is running and not stalled (it asks `ReadStall`, not the page). Read: as today.
  Not read, or stalled: cancel, wait up to 5 seconds, keep the service and hand it over. `StartTracking` does the
  rest from `HasHistory` and `ReadFailed`. A stalled read that had finished its history (stuck in the summary) starts
  tracking with no re-read and no "trying again" balloon.

### What's sent (a sent report can't be taken back)

- **What newly leaves the PC:** only on Send, only the textarea and the box as the player sees them, with the
  version and the anonymous id every feedback carries. New facts in it: how many log files and their size (Windows'
  version and scaling already go with Report). No `errors`, no `details`, no screenshot. Facts, no worked-out number.
- **The text has one maker.** `SetupReport.Text`, from error.log read when the form opens, posted as `reportText`.
  The page never copies the outcome's `error` (card 2's raw message, this PC only) into the textarea.
- **Cleaning takes too much rather than too little,** in this order:
  1. A quoted log line becomes `<log line>`.
  2. **(user)** An error's message is kept only for the types whose words are Windows' or SQLite's and hold at most
     a path: `System.IO.*`, `UnauthorizedAccessException`, `SqliteException`. Any other type keeps its label, type and
     frames, and its message becomes `<message kept on this PC>`. .NET's own messages quote data ("The given key 'X'
     was not present", "The input string 'X'…", "Key: X"), and X can be another player's name or a piece of chat that
     no pattern knows. `ErrorScrub` already holds this line for usage counts. Settled (the user, 11-25): only
     Windows' and SQLite's own messages leave the PC, not every message cleaned by pattern as first designed.
  3. After an entry's first line only stack frames (`   at …`) are kept: a message's later lines stay here.
  4. A path runs from its root (`X:\`, `X:/`, `\\`) to the quote it opened in, or to the end of the line when it
     opened in none (a folder with spaces has no other end). What stays is `<folder>` and, when the path ends in one,
     an `eqlog_…txt` or `….cs:line n` name.
  5. In any `eqlog_<x>_<server>` name, `<x>` becomes `<character>` whatever it is: the folder holds the player's
     other characters, and the window lists them every 2 seconds. The chosen name is also replaced wherever it
     stands as a word of its own, in any case.
  6. Every `[date time]`, date and `h:mm` goes.
  7. If cleaning throws, or no character is known, the entries are left out and the first and last lines go alone.
  **Tests (qa, written):** `AnotherCharactersLogNameIsTakenOutToo`, `AKeyQuotedByAnErrorThatIsntWindowsOrSQLitesStaysOnThisPC`,
  `WhenCleaningCantBeTrustedOnlyTheFirstAndLastLinesGo`. Under rule 2 the `<log line>` case moved into an IO error's
  message, and the `InvalidOperationException` entry now goes as `<message kept on this PC>`.
- **The window holds the limits, the page only shows them:** one sent report per setup window; nothing sent unless
  a failed, summary-failed or stalled outcome is showing; the textarea has `maxlength="4000"` as Help's has, and the
  window cuts to 4,000 before it sends (longer is a refusal the client words as "no connection?"). The 3,000 keeps
  its reason beside it: the server's 4,000 less room for the player's words.
- **Nothing a check runs sends a report or touches the real install.** The self-test holds its own copy of the log
  in its own data folder and stops at Start tracking anyway. DevSnapshots draws "sent" by feeding the page a
  `feedbackSent` reply.
- **`site/privacy.html` (user, settled 11-25: approved as written, no Home notice):** the date at the top changes; "from **Help** or **Report**" becomes "from **Help**,
  **Report**, or setup when it can't finish"; and after Report's paragraph: "A report from setup, offered only when
  it can't finish reading your history, carries the text you see in the form and nothing else: how setup stopped,
  the errors Pathfinder logged during that setup, how many log files it found and their size, and your Windows
  version and display scaling. Your character's name, folders, clock times and anything quoted from your log are
  taken out before you see it, and an error's own words stay on your PC unless they are Windows' or the database's.
  You can change the text before you send it. No screenshot." The page promises a change to what's sent is
  "announced in the app and in What's new": the release note says it, and the form, which shows every character
  before it goes, is the announcement in the app. No Home notice.
- **Taking it back:** the app's part by a release, the page's sentence by an edit. A report already sent stays in
  the feedback table until it's deleted there, which is why rule 2 is the stricter one.

### Not touched

- **Stored:** no table or column, no re-read (`EngineState.CurrentVersion` stays; the note says `reread: false`,
  `job: false`). **The server, `FeedbackClient.SendAsync`, updates, older apps, the NAS job:** unchanged. **Limits:**
  Send is a click, once per setup, behind the server's per-address and daily limits.

## Reviews

- architect: 2 must fix (a stalled read handed over by Start tracking anyway skipped the re-read, since HasHistory was true mid-read; the self-test hold could lock a real log), 1 should fix (ShareReadTests no longer proved Settled's guard). All fixed in aff807c: HasHistory => !_importFailed && offsets, a test for a read held on its second file, the hold only under the isolated data folder, the test's comment. Lead read the fix; startup with a saved history keeps HasHistory true.
- designer: no must fix; 4 should fix (sent line moved Try again, "stopped at 100%" read as finished, Reincarnations card left Try again out, shots fed another name) and 2 ideas (warning icon on the Ready card, a second Pathfinder in the release note). All done in aff807c.
