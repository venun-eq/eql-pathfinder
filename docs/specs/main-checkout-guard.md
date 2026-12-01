# Agents can't write into the main checkout

**Why:** On 11-25 (01:02) an engineer briefed with its worktree also edited `src/EqlPathfinder.Cli/Program.cs` in the
main checkout. The 01:25 ship run found the uncommitted change and held the release. A hook for Edit, Write and
NotebookEdit (`.claude/hooks/guard-main.ps1`) has existed since 11-17, so the edit got past it some other way:
a shell write, or a path form the hook didn't resolve. This closes both.
**Players:** everyone waiting for a release.

## Done when
- [x] Edit/Write on a path in the main checkout is refused (`..` segments, 8.3 short names, `/c/...` form), a worktree path passes - the "hooks" step of `tools\check.ps1`
- [x] A plain shell write (a redirect, `Set-Content`, `sed -i`, `rm`, `New-Item`...) naming a main-checkout path is refused; reads from main, and writes in a worktree, pass - same step
- [x] The refusal names the worktree route (`feature.ps1 start <name>`), and the hook finds main itself from `.git`, from any checkout, with no path hard-coded

## Edge cases
- A hook that breaks (bad JSON, no `.git`) lets the call through: a broken guard must not stop work.
- `tools\ship.ps1` writes in main as a script, not a tool call, so it isn't affected.

## Not doing
- Shell writes in general. A command's writes can't be read reliably (variables, `cp`/`mv` with main as the source or
  target, scripts that write on their own, `dotnet build` output), so only the plain forms above are caught. The
  CLAUDE.md rule and the brief's worktree path cover the rest.

## Reviews
- architect: (review) Found a relative write from a shell that starts in main got through, and flags with values (`New-Item -ItemType File <main>`) hid the path. Fixed both in the hook with samples in tools\check.ps1; the message now says to work in ..\EQLPathfinder-wt\<name> or cd first, and a comment notes that text merely mentioning a write is refused (use Write).
- user: 11-25, accepted the 0.5 to 2 s the hook adds to every shell call; move the check to node if agents feel slow.

## Checked in the Claude Code docs (11-25)

- Hooks from `.claude/settings.json` fire for subagents' tool calls too, with `agent_id` and `agent_type` in the input (https://code.claude.com/docs/en/hooks).
- The PowerShell tool's matcher name is `PowerShell`, and its command is in `tool_input.command`, as for Bash.
