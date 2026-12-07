# A message nobody handles is written to error.log

**Why:** A page button, setting or run state whose name C# doesn't know does nothing, and nothing says so (foundation-12-03: app-shell-1, app-shell-8, engine-analysis-2). "Still to play" is written eleven times.
**Players:** nobody sees a change. The next feature that ships half-wired leaves a line in error.log, and a test fails first.

## Done when
- [x] An unknown message type, setting key, overlay switch or action, and a known key whose guard refuses its value, each write one line to error.log (once per name per run): `UnhandledPageMessagesTests`.
- [x] That line holds the kind and the name only (letters, digits, `.`, `-`, 40 characters at most): never the value. Same test.
- [x] Every message type, setting key and action the pages post has a `case` in C#; the main window, the welcome window, ApplySetting, ApplyOverlaySetting and RunAction each end in the logging `default`: `PageMessagesHandledTests`.
- [x] The tour posts `overlay.crawl.size`, like Settings; the three duplicate `overlay*` cases and their value lists are gone (app-shell-8).
- [x] `CampaignRun.ToPlay` is the one "still to play" rule (next or planned): `CampaignToPlayTests`; no C# file under Analysis writes `"next" or "planned"` apart from it, and campaign.js reads `toPlay`.
- [x] A release note.

## Readers
- Still to play (engine member `CampaignRun.ToPlay`): CampaignView run count (Campaign.cs), CampaignCarries.ToPlay, CampaignCombos.Future, CampaignEdits (2), CapDeadline, CapFill, RelevelNumbers; campaign.js: ready runs' totals (was :123), next-run pick (:934, :939) read `toPlay`.
- Unhandled-name line (engine `UnhandledPageMessages`): MainWindow.OnMessage, WelcomeWindow message handler, App.ApplySetting, ApplyOverlaySetting, RunAction.

## Edge cases (docs/quality.md)
- The tour's old `overlayVisible`/`overlayMode` were never posted: removed, not remapped.
- `routePreview`/`levelingPreview`/`levelingPick` off the beta, `routeChoice` without a character and the notice "later" are refusals: logged once, behaviour unchanged.
- A refused value must not write the value (names, chat and clock times stay on this PC).
- Page data gains `toPlay` on every run: a page test message built by the engine carries it; JS never derives it from `state`.

## Where
Engine: Pages/UnhandledPageMessages.cs, Analysis/CampaignModels.cs and the readers above. App: MainWindow.xaml.cs, WelcomeWindow.xaml.cs, App.Settings.cs, AppSettings.cs, web/welcome.html, web/js/campaign.js.

## Reviews
- architect: one must fix. `PageMessagesHandledTests.Method` ends a method at `"\n    }\n"`, but the source is checked out CRLF (`core.autocrlf`), so it never matches and every "method" runs to the end of the file: ApplySetting's body holds ApplyOverlaySetting's and RunAction's defaults and cases, so removing ApplySetting's or ApplyOverlaySetting's `default` (or a setting key handled only by an action case) leaves the tests green. Normalize `\r\n` to `\n` in `Read`, and scope the tour scan to `WelcomeWindow.OnMessage` with `Method`. Sound: `CampaignRun.ToPlay` is the one rule and is sent as `toPlay` (the next-run pick is the same, as `next` is always the first run to play); the logged line holds only a plain name, which is what reaches a bug report's error.log; `when` refusals fall to the logging default; the test change in ad21ec4b kept its meaning.
  - Fixed by the lead: `Read` normalizes `\r\n` to `\n`, and the tour scan reads only `WelcomeWindow.OnMessage`. Checked by removing ApplySetting's logging `default`: the tests went red (1 of 10), and green again with it back.
- designer: not needed. Nothing drawn changes: the only page edit is the tour posting `overlay.crawl.size` instead of `overlaySize` for the same control, and the release note is `player: false`.
