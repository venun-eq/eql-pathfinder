# Sessions that cost less: five changes from the 11-19 measurements

**Why:** Players see no change. Since 11-19: 1,024 agents, 3,368M tokens of context processed. 2,161 screenshot reads at
~1911x1137 (~2.9k tokens each, kept for every later step); the context hook first spoke at 205k because it ran only on a
prompt, after a long turn had filled the window; 57 agents were cut at their turn limit with nothing written; one
`session-cost --session` took minutes because it parsed every transcript first. Cheaper sessions buy more features a week.
**Tier:** standard. Nothing under `src/`, so no release note. Transcripts and what they hold never go in the repository.

## Done when
- [x] 1. `tools/shots-to-read.ps1 <folder> [-Width 1000]` writes `<folder>\read\*.png` at most that wide, skips up-to-date
  copies (also when the width changed), prints one line. Run on 11 shots: 22.6 MP before, 6.7 MP after - the sample in
  `check.ps1` ("shots to read"). The app-screenshots skill says to Read from `read\`; full-size stays beside them
- [x] 2. The context hook also speaks mid-turn, from PostToolUse (Bash, PowerShell and Agent calls, lead and agents), once at each of 150k, 200k, 400k, 700k;
  an agent hears "commit, write what is done and left, hand back" - the "mid-turn context hook" and "agent" samples in `check.ps1`
- [x] 3. `tools/ship-watch.ps1`: the lead's release watch, state under `artifacts\ship-watch` (git-ignored), read-only - `-Once` run
- [x] 4. `session-cost.mjs --session` opens only that session's files, `--since` skips files last written before the day; new
  `cut`, `shots` columns and totals, `whole` reads - run on a real session, below
- [x] 5. Cloudflare's double listing looked at: it stays, because one plugin brings both listings and Cloudflare's server (below)

## Edge cases (docs/quality.md)
- Hook: no transcript, an unreadable one, or an agent whose own file isn't there yet: exit 0, silent. A context that shrank
  (compaction) starts over quietly. A prompt arriving at 150k-200k leaves the mid-turn 150k alone so it still speaks once.
  A reply further back than the first 192 KB tail: the tail grows (x4, to 3 MB) until the usage is found.
- An agent's transcript lines are all `isSidechain`; the lead's file skips them, an agent's own file doesn't.
- shots-to-read: a shot already narrower than the width isn't enlarged; an empty folder prints 0 shots.
- session-cost: a session being written now has an mtime of now, so `--since` keeps it; `cut` counts only agents (a lead
  ends when the user stops).

## Readers
- Context size: owner = the last assistant `usage` in a transcript. Readers: `context-size.ps1` (UserPromptSubmit and
  PostToolUse), `session-cost.mjs` (its own sums). Both read `usage`, neither the other.
- "Agent cut off" = no tool named `*handback*` and the last assistant step a tool call: owner `session-cost.mjs`; shown in the
  totals and each agent row; the skill's tables describe it.
- Screenshot size: owner = the PNG header; `session-cost.mjs` reads it, `shots-to-read.ps1` writes the copies.

## Measured
- Chosen width **1000**: read at 1000, the page's small grey text (the "Under each class" line, the trio hints, "Three picked")
  is still legible, and a shot costs about 0.8k tokens against 2.9k (6.7 of 22.6 MP). Wider with `-Width` when text is tiny.
- Hook cost: PostToolUse starts one PowerShell per tool call, in parallel with `main-changes.ps1`. Empty `powershell.exe`:
  ~270 ms median; the hook on top of that: ~250-280 ms (about 0.53 s in all) on a quiet PC. Later runs on a busy one read
  1 to 2 s for old and new alike, so the 192 KB tail (against 3 MB) is not measurable against the process start. Cost per call is
  CPU, mostly parallel with `main-changes.ps1`; the per-call wait is the slower of the two.
- `session-cost --session` on a session of 4 agents: 14.6 s and 19.3 s before, 0.2 s after. (Every transcript was parsed
  first, so the old cost grew with all history; the new one grows with the session.)

## 5. The Cloudflare duplicate: left for the user
`claude plugin list --json` shows one plugin, `cloudflare@cloudflare` 1.0.4 (user scope), which brings both the skills and the
MCP server `cloudflare`; `enabledPlugins` in `~/.claude/settings.json` has it and nothing else Cloudflare. There is no second
plugin id, so `"<id>": false` can't turn one copy off. `plugin_cloudflare_cloudflare:<x>` looks like the MCP server's own listing
of the same skills (the server is named `plugin:cloudflare:cloudflare`), and disabling it from the project file would also drop
the MCP server and the `cloudflare:` skills. Not guessed. For the user: if the 3k tokens matter more than the Cloudflare skills in
this project, set `"cloudflare@cloudflare": false` in `.claude/settings.json` (this repository's Cloudflare work is Terraform and
the Worker, done by hand after "go"); otherwise leave it.

## Not doing
- Changing `DevSnapshots.cs` or the full-size shots (the designer reads them).
- Rewriting the hook in Node (about 54 ms against PowerShell's 241 ms start): a bigger change, and the check harness runs PowerShell.

## Reviews
- architect: (pipeline code only) no must fix. Checked against Claude Code 2.1.335 itself: a subagent's hook input carries `agent_id`, its transcript is `<session>\subagents\agent-<id>.jsonl` beside the lead's, so the path is right; every failure is exit 0; `artifacts\ship-watch` is ignored; `--since`/`--session` only skip files the old rules already dropped. Should fix: (1) the PostToolUse hook waits ~0.5 s on every Read/Grep/Glob: `"async": true` takes it off the call, its JSON still delivered next step (check with `claude --debug` that an agent gets it); (2) a batch of parallel calls crossing a band runs the hook at once and each copy speaks: claim the band under an exclusive open of the state file; (3) no sample covers a prompt at 150k-200k between two mid-turn calls (without that guard the 150k warning repeats every turn) Then (12-03), a43fcf58 (the context hook's matcher `Bash|PowerShell|Agent`): no must fix. The settings parse, the matcher is the same pipe list of exact tool names that PreToolUse already uses, "Agent" is the name Claude Code 2.1.335 writes for a subagent call in its transcripts, check.ps1 finds the hook by command and passes tool_name itself, and the hook still exits 0 on anything unexpected
- designer: not needed: nothing players see
- the user (12-03): "go on the rule changes": the agents' hand-back line, the engineer's own review before review, one branch at a time on an engine file, and picking up reads the queue down to Next. Cloudflare's second listing left on (one plugin brings both); the context hook kept synchronous (the lead's call, 12-03)
