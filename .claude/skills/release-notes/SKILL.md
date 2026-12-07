---
name: release-notes
description: Write or rewrite a release note (docs/releases/next/<name>.md, or a released docs/releases/<version>.md) so a player gets it in five seconds. Use whenever a branch changes src/ and needs its note, when an agent hands back a note to check, or for "the notes are wordy", "rewrite the release notes", "clean up What's new".
---

# Release notes players read

A note is read in the update dialog, inside Pathfinder after an update, and on the website's What's new
(`site/build/site-plugin.ts` builds it from every `docs/releases/*.md`). The reader is a player between crawls who
hasn't seen the spec. The front matter keys are in `docs/releases/next/README.md`; this page is the words.
The design rules behind it are docs/design.md, "Plain words for gamers, as few as do the job" and "A line that only
says all is well is noise".

## The shape

```markdown
---
title: Reincarnations in History
reread: false
job: false
---
History keeps a reincarnation together when you level one class at a time.

- Swap in one new class at a time, and every run still counts toward that reincarnation.
- In History → Visits, each reincarnation's runs sit under one header, like "Relevel 6 · Iksar · SHD/SHM/WIZ".
- Relevels counts the whole rotation as one relevel.
```

1. **The first line is one sentence of 15 words or fewer:** what the player can do now, or what got fixed. It's the
   headline in the update dialog and on What's new.
2. **Then up to 3 bullets, about 20 words each.** One bullet per thing the player will notice. Pick the three that
   matter most; the rest of the detail lives in Help.
3. **Name what's on screen exactly as the screen does:** Home, Ask, Campaign, History → Visits, Settings → Updates,
   the overlay, and button text in quotes ("Restart to update").
4. **A fix starts with "Fixed:"** and says what the player saw go wrong: "Fixed: another player's pet showed up
   under your name on the damage meter." Write "Fixed:" only for a fault a release to everyone had. A release to
   everyone collects every beta since the last, so players read texts of betas they never ran: for a fault only a
   beta had, say what it does now ("Plan → Leveling lists only the trios that still level a class."). Quote button
   text with "double quotes", never backticks: both What's new pages show backticks as they are.
5. **A beta feature says so once,** at the start: "In the beta, …". Check its switch in the code first: routes are on
   for every copy since 1.0.0 (`Released` in `Pages/PageData.cs`), so a note about routes names no beta.
6. **Present tense, what the player can do:** "Ask shows…", not "Ask will now show…" or "Ask now shows…".
7. **The `title` is a label of 2 to 5 words** for the commit and the release list. It never appears in the text.

With several notes in one beta, `ship.ps1` stacks their bodies, each keeping its own first line: a `bump: major`
note's first, then a `bump: minor` one's, then the rest. A release to everyone then collects every beta since the last
one to everyone: it joins their texts whole, nothing cut and no heading per beta, a major's text first and then every
other text oldest first, with the re-read line once at the end. The first text's first line is the headline in the
notice. Write every first line as if it were the headline, and each text so it reads alone beside the others.

## Leave the release script these lines

- **Re-reads:** set `reread: true` and write nothing about it. `ship.ps1` adds the one line players see.
- **A change players can't see** (tests, build checks, refactoring, the pipeline): set `player: false` and leave the
  body empty. A release made only of those reads "Small fixes and improvements."

## Words players use

| Say | In place of |
|---|---|
| your logs, your crawls, your runs | the log parser, rows, records, data |
| numbers from players who share | community file, shared pool, aggregates, the job |
| your usual, your best | baseline, median, the verdict's baseline |
| levels 21–28, D4 | band, bucket, tier |
| Pathfinder | the app, the engine, the client |
| what changed on screen | under the hood, housekeeping, guardrail, pipeline, refactor, single source of truth, now correctly, seamlessly, enhanced, improved experience, robust |

## Check before you commit

1. Read the first line alone. Does a player know what's new without the bullets?
2. Count: first line 15 words or fewer, 3 bullets or fewer, about 20 words each.
3. Every noun is a page, a button, a number on screen or a game word (crawl, relevel, reincarnate, motes, trio, D4).
4. One way to say it: when a bullet needs "and" twice, it's two things, or one belongs in Help.

## Before and after

**A feature** (0.10.50, 110 words → 45): the example at the top of this page. The cut bullets were edge cases
("If you level two classes from different reincarnations together, the run goes under the later reincarnation for
now"), which belong in Help.

**Several features in one release** (0.10.43, three notes). Before, the headline was the titles joined: "Engine
guardrail; Fastest from here stays on the relevel you saved it on; One "even", one way to write a time." After,
each note on its own:

```markdown
Fixed: "Fastest from here" followed you onto another relevel you had parked.
```

```markdown
Home, Ask and History agree on when you're even and on how a time reads.

- "Even" means within 30 seconds either way, everywhere.
- Times read "1.5 h" from an hour up, "14 min" under, and "under 1 min" below half a minute.
```

The "Engine guardrail" note had no player text, so it's `player: false`. When rewriting a released note made of
several, keep each feature's paragraph in the same order.

**Nothing a player sees** (0.10.30). Before: "Routine maintenance under the hood with no changes to how Pathfinder
works or looks. Added automated C#, TypeScript, and JavaScript formatting and static-analysis checks to the build
pipeline." After: `player: false`, no body.

## Rewriting a released note

`docs/releases/<version>.md` may be reworded for clarity. What shipped stays the same: same features, same version,
same date, the same front matter. Keep its facts and apply the shape above. The website changes on the next release;
installed copies of Pathfinder keep the text they shipped with.
