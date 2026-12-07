# Release notes waiting for the next release

Every finished feature that changes the app (anything under `src/`) leaves one file here, named after the feature:
`docs/releases/next/<name>.md`. `tools/feature.ps1 finish` won't merge without it. `tools/ship.ps1` turns the waiting
files into the next version's notes (`docs/releases/<version>.md`, What's new on the website, the in-app update notes)
and removes them. One file per feature, so two features never edit the same file.

```markdown
---
title: Plan → Campaign
reread: false
player: true
job: false
bump: patch
hotfix: false
---
Plan → Campaign plans every reincarnation you mean to do.

- Pick the passive rank you want for each class and race, and it lays out the loadouts that get there.
- Reincarnations your log sees tick its runs off.
```

| Key | Meaning |
|---|---|
| `title` | A few words, for the commit and the console. The release's headline is the first player's note's opening sentence. Required |
| `player` | `false` for a change players never notice (a refactor, a test, a tool): the note gives no text and may have no body; its `reread`, `job` and `bump` still count. A release of only those reads "Small fixes and improvements." Leave it out for a player's note |
| `reread` | `true` when this version re-reads players' logs once (a raised `EngineState.CurrentVersion`, or the fight meter's version). `ship.ps1` then ends the text "- After this update, Pathfinder re-reads your logs once. It takes a few minutes, and History fills back in when it's done."; otherwise it adds nothing, and a "- No re-read." line in a note is dropped |
| `job` | `true` when the NAS community job needs the new command-line build (a change to what the shared numbers are made from: `Engine/Community`, `AskData`, `ShareUnits`, `CommunityJob`). `ship.ps1` publishes it to the NAS and runs it once |
| `hotfix` | `true` for a fix that can't wait a day: the release goes to everyone at once as a regular version, with the texts of the betas still waiting, which are not promoted after it. Leave it out otherwise: a release goes to the beta first, and to everyone 24 hours later unless a bug report or an error spike holds it |
| `bump` | `minor` for a big feature (0.9.x → 0.10.0); `major` for a new first number (0.17.x → 1.0.0); an unknown value refuses the note; otherwise leave it out |

Each release reaches the beta (`<version>-beta.1`) first. Its kept note in `docs/releases/` has `channel: beta`, and the
promoted note (`channel: stable` with `from:`) carries the same text. A note is written the same way for either.

The text is for players. The `release-notes` skill (`.claude/skills/release-notes/SKILL.md`) has the shape, the
words and a check to run before you commit. In short: one sentence of 15 words or fewer (it's the headline in What's
new and the update dialog), then up to 3 short bullets about what the player will notice.
