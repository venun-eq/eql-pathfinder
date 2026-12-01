# Pathfinder knows the game is running from a fresh log

**Why:** A player runs the game in Windows Sandbox (Discord 11-27). Pathfinder looks only for the eqgame process,
which it can't see there, so for them the game is never running: no overlay, "waiting for EverQuest Legends".
**Players:** anyone whose client Pathfinder can't see; everyone else is unchanged. Patch, outside 1.0, gate Everyone.

## What changes for players
No new words or setting. The overlay, the tray's "tracking" and the meter come on when a log in the logs folder was
written in the last 5 minutes, as they do when eqgame is seen.

## Done when
- [x] A log file written within 5 minutes counts as the game running - `AFreshLogCountsAsTheGameRunning`
- [x] A stale log, a missing folder or no log files does not - `AStaleOrMissingLogDoesNotCount`
- [x] Only eqlog_*.txt files count, not other files in the folder - `OtherFilesDoNotCount`
- [x] GameWatcher uses it when eqgame isn't seen; eqgame seen still wins - read in code, `GameWatcher.Check`; the rule it relies on is tested in the engine, so GameWatcher has no test of its own
- [x] A log written before eqgame was last seen doesn't count - `ALogWrittenBeforeEqgameWasLastSeenDoesNotCount`

## Consumers of GameWatcher when "running" comes from the log alone
- Overlay visibility, tray text, fight meter and tracker `GameRunning`, usage minutes: behave as with eqgame.
- "Your log is off" check: a fresh log means the log is on, so no false balloon.
- Memory trim runs when it turns false, as before.
- Updates.cs doesn't read GameWatcher: unchanged.
- The setup window's one-off `IsRunning()` still asks for eqgame only (no logs folder is chosen yet).

## Edge cases
- Game closed, eqgame seen before: the game logs up to its close, after the last 3 s sighting, so GameWatcher counts only a log written more than 30 s after the last sighting; it stops counting at once. Players whose process is never seen (Sandbox): counts for up to 5 minutes after close, accepted.
- Game open but idle for over 5 minutes (no log lines): not seen until the next line. Accepted.
- Nothing yet (no logs folder set, folder gone): not running, no error.
- A locked or vanished file during the check: ignored.
- Started time from the log alone: when Pathfinder first saw it.

## Not doing
- Detecting the sandbox, or reading a login from another place.

## Reviews
- architect: must fix: the log fallback kept every player's game "running" (overlay, meter, usage minutes tagged game) up to 5 min after eqgame closed. Fixed: a log counts only if written after eqgame was last seen (`notBefore`, tested); two should-fixes done (one directory listing; GameWatcher needs no test of its own). The lead then added a 30 s grace past the last sighting, since the game logs up to its close between 3 s ticks.
- designer: not needed, no XAML, page or UI string changed (the architect confirmed from the diff).
