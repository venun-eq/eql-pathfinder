# A shell command can't change files in the main checkout

**Why:** On 12-01 two shell commands wrote into main (`git apply`/`sed -i` after a `cd`, and the like) and held two
releases. `guard-main.ps1` only knew plain writes with a main path as the first argument, and any `cd` anywhere in
the command (even in a string) turned its relative check off. No text list is complete (python, node, `dotnet`
write files), so there are two layers.
**Players:** everyone waiting for a release.

## What it does
1. **Before the call (text, `guard-main.ps1`):** the command is read statement by statement, tracking `cd`. In a
   statement whose directory is main: `git apply/am/checkout/restore/reset/clean/stash/merge/pull/rebase/cherry-pick/
   revert/commit/add/rm/mv/switch` (also via `git -C <main>`), `patch`, relative writes, and `cd <main>` then any of them
   are refused. `cp`/`copy`/`Copy-Item`/`xcopy`/`robocopy`/`install`/`ln` are refused when the destination is in main
   (reading from main passes); `mv`/`Move-Item`/`Rename-Item`/`del`/`rmdir`/`truncate` when any path is in main.
2. **After the call (state, `main-changes.ps1`):** the before-hook saves main's `git status` with each dirty file's
   size and time; a PostToolUse hook compares. Only paths that changed during the call are named, so a dirty main
   from before isn't blamed, and HEAD is left out because `feature.ps1 finish` and `ship.ps1` move it during a call.
   It tells the agent at once which files, and how to move them to a worktree. Restoring main is the lead's or the
   user's (the guard refuses the agent's own `git restore` in main): the message prints the command.
   It never writes in main (`git --no-optional-locks`), and any error is exit 0.

## Done when
- [x] Each escape is refused: `git apply`, `git -C <main> apply`, `git checkout -- f`, `git restore`, `git stash`, `patch < p`, `cp x <main>\..`, `mv`, `Copy-Item`, `Move-Item`, `cd <main>; sed -i`, a relative write after `cd src` - the "hooks" step of `tools\check.ps1`
- [x] A `cd` inside a string no longer disables the relative check (debt row removed) - same step
- [x] The pipeline passes: `feature.ps1 start/list/ready/finish`, `ship.ps1 -DryRun/-Pause/-Resume/-Promote`, `check.ps1`, `git log/status/diff/show/fetch`, `git stash list`, `cd server; npx cf ...`, anything after `cd <worktree>`, `cp <main>\f <worktree>\f` - same step
- [x] After a call that changed a file in main, the post hook exits 2 and names it; a call that changed nothing, or only a file dirty before it, exits 0; a bad input exits 0 - same step (a scratch repository, never the real main)
- [x] `.claude\settings.json` wires the PostToolUse hook for Bash and PowerShell - same step

## Edge cases
- A script (python, node, dotnet) that writes in main is caught only by the post hook, after the fact.
- Another session touching main during a call is blamed on this call: a false alarm costs a message, a miss costs a release.
- No `tool_use_id`, no git, or a broken snapshot: exit 0.

## Reviews
- architect: (review, 12-01) Found `cd $W; git commit` refused (a cd to a variable kept main as the directory) and the after-call hook blaming `feature.ps1 finish`/`ship.ps1` for moving main's HEAD. Fixed both (a variable cd is an unknown directory; HEAD is left out), with a sample each in tools\check.ps1. Checked: both hooks exit 0 on a bad input; Claude Code 2.1.333 gives `tool_use_id` to PreToolUse and PostToolUse; the snapshot adds about 0.1 s before and 0.5 s after each shell call; the pause file is in .git, so -Pause isn't blamed.
- engineer: (12-01) Both of the architect's should-fixes are done: heredoc and here-string bodies leave the statements guard-main.ps1 reads (samples: such a commit message from main passes, a real `git restore x` after one is still refused), and main-changes.ps1 says to leave files this command can't have written.
