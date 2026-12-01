# Release notes say a re-read only when there is one, and lead with a sentence

**Why:** Every release ends "- No re-read.", and 0.10.50 says it twice because the note's writer typed it too (seven
releases do). With several features, What's new and the update dialog open on their titles strung together with
"; ". After this: a release that re-reads says so in plain words, and says nothing otherwise. A release opens on its
first feature's own sentence. A release that's only internal says "Small fixes and improvements." (The user's
decisions, 11-29.)
**Players:** everyone who reads What's new, the update dialog or the in-app notes. Worst for the new player, who
reads "No re-read." as jargon.

## Done when
- [x] With no note `reread: true`, nothing is added to the text - check.ps1 "release text": `one note, no re-read`
- [x] With one, the text ends "- After this update, Pathfinder re-reads your logs once. It takes a few minutes, and History fills back in when it's done.", in the last list when the text ends with one, else after a blank line - `one note that re-reads, ending with a list`, `... ending with a paragraph`, `several notes, one re-reads`
- [x] Several notes: no titles line; the first player's note's body, then the others' bodies, a blank line apart - `several notes`
- [x] A line "- No re-read." in a note's body is dropped, wherever it sits - `... last line is dropped`, `... inside its list is dropped`, `a note says '- No re-read.' and another re-reads`
- [x] `player: false` notes give no text; a release of only those reads exactly "Small fixes and improvements." - `every note is player: false`, `player: false first, then a player's note`
- [x] A `player: false` note's `reread`, `job` and `bump` still count, and it may have no body - `player: false is read`, `every note is player: false and one re-reads`, `the player: false note re-reads`
- [x] A `bump: minor` player's note leads; otherwise `Get-PendingNotes`' order - `a bump: minor note leads`
- [x] In the app's What's new, a re-read release shows one re-read line: the notes' shipped line is dropped and the
  app's own shows while this copy re-reads - a page test in `WhatsNewPageTests`, and check.ps1's guard that
  `notices.js` holds the exact sentence Format-ReleaseText writes
- [x] ship.ps1 makes its text with `Format-ReleaseText $notes` and writes no wording of its own - the "release text" source guard
- [x] `docs/releases/next/README.md`'s key table has `player`, and `reread`'s row gives the new line and says nothing is added otherwise; `docs/pipeline.md`'s "Versions and notes" says the same - read in the diff

Run: `.\tools\check.ps1 -SamplesOnly` (seconds). Today every case fails on its assertion against a stub
`Format-ReleaseText` that returns "", the two `player: false` reads throw "has no text for players", and the guard
finds ship.ps1's inline code.

## Edge cases
- **One note (PowerShell 5.1):** a single note arrives bare, with no `.Count` in 5.1. The samples pass it bare; the
  function must treat it as a list of one.
- **A body that's only "- No re-read." after its opening line:** the line goes, the opening line stays. A body left
  empty by the drop gives no text, like `player: false`.
- **Only "No re-read." lines go:** match the whole line, `- No re-read.` with spaces either side; a sentence that
  mentions a re-read stays.
- **Mixed, internal note first:** the headline is the first *player* note's opening sentence, never the internal one's.
- **All internal, one re-reads:** "Small fixes and improvements." then the re-read line after a blank line (see the
  question below: "exactly" was the user's word for the text, and "reread still counts" was too).
- **The pipeline itself:** ship.ps1 runs under powershell.exe 5.1 in the hourly task; check.ps1's samples run the same
  function under whatever runs check, and `shipcheck.ps1` copies pipeline-common.ps1, so the function travels with it.
- **Old versions in the field:** older apps read the text as given; nothing in the format changes, only the words.

## Not doing
- Rewriting `docs/releases/<version>.md` already released: they are history (CLAUDE.md), doubled lines and all.
- The commit message and ship's console line: they keep listing every title, internal ones too.
- The wording of the in-app What's new's own re-read line (`notices.js`, "Re-reading your logs once for this
  version..."): the designer's, another branch. This branch only keeps it from doubling (Decisions).
- The voice section of the README: the release-notes-skill branch rewrites it; this one touches the key table and the
  reread sentence only.

## Where
- `tools/pipeline-common.ps1`: `Get-PendingNotes` reads `player` (`Player = $meta.player -ne "false"`) and allows an
  empty body when it's false; new `Format-ReleaseText($Notes)` replaces the stub and holds the wording.
- `tools/ship.ps1`: the `$titles`/`$text`/`$sep` lines in step 2 become `$text = Format-ReleaseText $notes`; `$titles`
  stays for the console line and the commit.
- `tools/check.ps1`: the "release text" samples (written), after "release-note parser".
- `docs/releases/next/README.md` (table and reread sentence), `docs/pipeline.md` ("Versions and notes").
- `src/EqlPathfinder.App/web/js/notices.js` `renderWhatsNew`, `tests/EqlPathfinder.Engine.Tests/WhatsNewPageTests.cs`,
  and `docs/releases/next/ship-notes-wording.md` (`player: false`).

## Decisions
- **All internal, one re-reads:** "Small fixes and improvements.", a blank line, then the re-read line (the sample
  as written). "Exactly" was about the words; the re-read is the one fact a player must still be told.
- **Order:** a `bump: minor` player's note leads, the rest keep `Get-PendingNotes`' order. Do it in
  `Format-ReleaseText` by splitting with `Where-Object` (keeps order in 5.1; `Sort-Object` isn't promised stable
  there); `Get-PendingNotes`, the titles and the commit keep file order. Reason: the headline (What's new, ntfy) is
  the feature that made it a minor version, not whichever small fix was written first.
- **In-app double line (verified):** `notices.js` `renderWhatsNew` adds its own line when `rereading`
  (`App._rebuilding`), beside `Updater.NotesFor(v)`, which will now carry the shipped line. Keep the app's line, the
  per-copy truth (a player who skipped a re-reading version re-reads with notes that don't say so), and have
  `renderWhatsNew` drop a notes line equal to `- ` + the shipped sentence (whole line, trimmed) before `notesHtml`.
  `notesHtml` and the update dialog are unchanged: before installing, the notes' line is the only one. One line in
  `notices.js` plus a page test, so it stays in this branch with a release note (`player: false`, `reread: false`).
  check.ps1's release-text block checks `notices.js` holds the exact sentence, so the two copies can't drift.
- **Who else reads it:** older apps, the website and the update dialog show the text as given; only words change,
  the format (paragraphs, "- " lists) doesn't. `player` is a new key; a note without it reads as a player's note.
- **How updates arrive:** `Format-ReleaseText` runs in step 2, before anything is built; it must not throw on any
  list `Get-PendingNotes` returns (one bare note, empty internal bodies), since a throw stops every hourly release.
- **Taking it back:** words only; revert the branch. Released `docs/releases/<version>.md` keep what they said.
- Nothing new is stored or sent; no server, cost or privacy question.

## Reviews
- architect: no must fix, no should fix. Each "Done when" sample runs the real `Get-PendingNotes` and `Format-ReleaseText` on note files and fails on its own assertion if the wording, the drop, the order or `player: false` broke; the one bare note goes in bare. The engineer's added cases (minor leads, the notices.js guard) add to fe38b02's and change none. Under powershell.exe 5.1 the function gives the right text for main's waiting note, this branch's (`player: false`, no body), both together and an empty list, and throws on none. ship.ps1 has no "No re-read." and still takes the version, job and titles from every note; its ntfy headline is the text's first line, now the leading note's sentence. `whatsNewNotes` drops only the whole line `- ` + the shipped sentence, and only while this copy re-reads; the page test fails without it and checks the not-re-reading copy keeps it. The gate fails closed (a throw while reading a sample is recorded as a failure). Nothing new stored or sent.
- designer: no must fix, no should fix. The user's words are used as given. Read as a new player, the formatter's text on four sets of notes (a `bump: minor` re-reading feature filed after a fix, plus an internal note; a fix plus an internal note; internal only and re-reading; this branch's own note) reads well: the minor feature's sentence leads, the fix follows a blank line apart, "No re-read." is gone, the re-read line comes once at the end, and an internal-only release reads "Small fixes and improvements." with nothing else. In-app What's new (read from `notices.js` and `AReReadReleaseShowsOneReReadLineTheAppsOwnWhileThisCopyReReads`, not rendered): one re-read line while this copy re-reads, the notes' own line for a copy that doesn't. Idea: when the last note ends in a list, the re-read line joins that note's bullets and can read as that feature's; after a blank line it would read as the release's. Not this change: the app's own line says "Your pages fill in", the notes say "History fills back in" (the notices.js wording branch).
