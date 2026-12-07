# Kunark launch week (12-08 to 12-10): the runbook

What is watched and what is done by hand from 12-08, when Kunark opens and the level cap goes from 50 to 55.
The rehearsal behind it is docs/specs/kunark-rehearsal.md. Fixes that week are the kunark-first-days reserve
(docs/queue.md).

## Before 12-08

- 1.0 is on main by the morning of 12-07, so it reaches everyone on 12-08 after its 24 hours on the beta.
- A changed Kunark answer, rehearsed 12-02 on made-up logs with history-kept on main
  (`KunarkRehearsalTests.AChangedKunarkAnswer*`): answering "not owned" at 50 in Kunark week reads the history once,
  with every log in place or after one is deleted or zipped. Relevels, best and usual stay as before, Home stops
  asking, and the next start reads nothing. With history-kept on main, a release note may say `reread: true` again.
- A Kunark test server: none known on 12-02. If one opens, test-server-sharing goes before anything else in the queue.

## What a player who bought Kunark reads past 50, until a place has numbers

The community job names a place only when 2 players who share have 5 crawls there, with no player over 20% of them.
Until then nothing names a place past 50, and:

- Home's 50 → 55 strip: its gap reads `51–55: no numbers yet`, and on hover `No numbers at 51–55 yet.`
- Home, where the route would be: `No route past 50 yet: Kunark opened levels 51 to 55 on 12-08. A route there needs
  a few crawls at a place, yours or from players who share.` A few of the player's own crawls at a place make a
  route there before anyone shares one; a single crawl doesn't.
- Ask's route: `No route yet` and `Neither your logs nor the players who share have numbers at levels 50–55 yet. A
  route shows here as they arrive.`
- Ask's "Players who share" line, beside it: the counts as today (`24 players · 4,972 crawls` in the rehearsal), then `No numbers at 50–55 yet.`
- The overlay names no place.

Every level in these words comes from the player's own cap and route (the cap is data, design.md rule 16), never a
literal 51 or 55. first-evening-and-past-50 reuses them on the Where to level card the same way. A player who didn't
buy Kunark keeps a cap of 50, so none of these lines is theirs: Home opens on Farming, and the card keeps the
cap-bar line.

## What is watched

- **The community numbers:** the job runs every 30 minutes (:10 and :40, New York time). The `community-pool`
  skill shows when the first place at 51–55 passes the rule, and whether one player is most of a place.
- **Players' reports:** the `app-feedback` skill, at least morning and evening. A wrong place, a wrong level or a
  line the app can't read is a kunark-first-days fix.
- **Releases:** the `release-status` skill, and ntfy (homelab-updates, homelab-alerts for a hold or an error spike on
  the beta).
- **New log lines:** new zones, levels 51 to 55, new line shapes. The `game-data` skill reads a real log line.

## What is done by hand

- **A fix that can't wait 24 hours:** its release note says `hotfix: true`, and it goes to everyone at once
  (CLAUDE.md, "What ships by itself").
- **A bad release:** `.\tools\ship.ps1 -Pause` stops releases and promotions; `.\tools\ship.ps1 -Promote <version>`
  sends a good build out again (CLAUDE.md, "Rolling back").
- **A fix that re-reads logs** (`reread: true`): history-kept keeps a character's
  history when the logs no longer cover it, but a kept history gets no re-read until own-copy-of-lines (after 1.0).
  So a Kunark-week fix with `reread: true` corrects a kept character's play only from the fix on. Say so in its
  release note when it matters to players.
- **12-09:** decide again how many players and crawls a place needs, with real numbers (the owner, 12-01).
