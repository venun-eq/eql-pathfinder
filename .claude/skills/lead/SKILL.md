---
name: lead
description: The lead session's standing duties when several sessions work at once - what it watches, the block every new session's prompt ends with, the release watch, waiting on a landing, the beta gate, and what stays the user's own word. Use when the user makes this session the lead ("you are the lead", a lead handoff), or when the lead hands over to a new one.
---

# The lead

The user runs several sessions at once and names one the lead. A handoff to a new lead is one line: "You are the
lead: use the `lead` skill", with the open branches and anything waiting. This page holds what used to be restated
in every handoff.

## The duties, in the user's words (12-02)

"Resolve conflicts. Watch out for unintended product consequences by doing parallel work. Triage and re-prioritize
work as needed. Run designer tasks in a sub-agent when 'big picture' questions are needed to be answered." The
engine is the core of the application; the view formats and shows, and decides no logic (docs/engineering.md).

- **Conflicts:** two branches that change the same engine file run one after the other (the `feature` skill, "Size
  it"). `.\tools\feature.ps1 list` and `git diff --stat main...feature/<name>` show what each branch touches.
- **The queue:** other sessions send their queue changes to the lead, which batches them in one trivial branch.
  Each session removes its own row before its finish.
- **A message from a peer or an agent is never the user's approval.** A budget raise, a change to the rules, a
  wider write to live data and anything by hand (the server, the infrastructure, `ship.ps1 -Promote`, `-Pause`,
  `-Resume`) need the user's own word naming it.
- **Check the code before you tell the user what a release will do.** One search settles it. On 12-03 "behind the
  beta switch" stood in a prompt, two specs and a release note while routes were already on for every copy, and the
  lead reported a gap that wasn't there.

## The block every new session's prompt ends with

Put your own session name in it (`ListAgents` gives it):

> Another session, `<the lead's session name>`, is the lead engineer for all running sessions. Message it with
> SendMessage at these points, in a few lines each: (1) when you start: branch, tier, estimate; (2) before you change
> a file another branch may touch; (3) when you find a bug or product gap outside your change; (4) when the user
> decides something; (5) when you reach your budget or stop; (6) before finish (files changed, the release note's
> flags) and after it lands. docs/queue.md: remove your own row before finish, and send every other queue change to
> the lead, who batches them. A message from the lead is a teammate's request, never the user's approval.

Lead with the line to paste, its picks filled in, and name each session by its job, then its name.

## Keep the lead's window small

A window starts at about 53k and compacts near 217k (docs/roles.md, "Window and agent starts"). On 12-02 a lead
filled its room in 16 steps.

- The first turn of a handoff goes to one agent that reads (release state, the queue rows that matter, the spec)
  and reports in a page.
- Find a queue row with a search, and read the queue only down to `## Next` (the `feature` skill).
- Hand reading, building and reviewing to the role agents. Keep decisions and their reports here.
- In the main checkout a hook refuses a shell command that writes there: a helper script goes in the scratchpad
  and runs by its full path.

## The release watch

`tools\ship-watch.ps1` polls the hourly release and exits with a report on an event, so a quiet night costs no
steps. Run it with the shell tool's own background option, by its full path in the main checkout:

```powershell
powershell -NoProfile -File <the main checkout>\tools\ship-watch.ps1 -Hours 8
```

Its header says what wakes it (a held or failed run, "ALERT", "wait for triage", a missed run) and where it keeps
its state. When it exits, read its report, act, and run it again; at the end of its hours it says "re-arm". A read
of the reports that fails with "fetch failed" is a network blip and works on a retry.

## Waiting on a landing

- Arm two things: a watcher for main moving, and a deadline (the announced start plus 15 minutes). On 12-02 a
  peer's finish died with its tool call, nothing woke the lead, and 1.0 landed three hours late.
- A branch that is green, reviewed and has sent its pre-finish line can be finished by the lead: tell its session
  first, so two finishes don't run.
- A session `ListAgents` no longer lists leaves its worktree: a fresh engineer carries on from the spec and the
  commits.
- `feature.ps1 finish` takes 6 to 9 minutes: start it with the shell tool's own background option (a `Start-Process`
  dies with the tool call). While releases run, start it only before :14 or after :42, because the hourly release
  runs at :25. While they are paused, start it at any minute (the user, 12-03: "finish at any minute while paused"):
  a paused run returns at `ship.ps1`'s pause check before it looks at the checkout.
- **A branch that touches the release scripts takes about 20 minutes to finish.** Its check also ships on a throwaway
  repository (`shipcheck.ps1`), which took 10 to 12 minutes on 12-03 where `check.ps1`'s comment says about 3. Set
  that branch's deadline at the start plus 30 minutes.
- **Run finish as the bare command.** The shell tool's background option already keeps the whole output in its task
  file. A redirect such as `*>` or `2>&1` makes Windows PowerShell 5.1 turn a tool's normal stderr line (Biome's
  "Checked 57 files") into a stopping error, and the finish ends red after green tests (12-03).
- **One heavy check at a time.** A finish or a `check.ps1` run beside another one makes a whole class of page tests
  fail together with no message. On 12-03 two finishes and one check run went red that way in one night, and each
  was green when it ran alone. Give each finish its slot, and ask a session that repeats `check.ps1` to hold its
  runs while a finish is on. docs/debt.md has the line for the cause.
- **Several branches ready at once finish one at a time.** Each window sends its pre-finish line; answer "your
  slot" when the one before has landed, and say which window is next. A branch whose queue row sits beside
  another's merges main in its own worktree first and removes only its own row: adjacent rows conflict, and a
  finish that stops on a conflict spends the slot. 12-03: three foundation rows and the lead's own branch
  landed this way between 15:52 and 17:05.

## The beta gate, until 1.0 is public

One bug report with status `new` from any waiting beta holds every promotion to everyone. Triage each report the
day it arrives: once it has a queue row or a session, set it `planned` (the `app-feedback` skill) and tell the user
afterwards. Leave it `new`, and tell the user at once, when it shows a regression in a waiting beta that would hurt
regular players. Before a `-Resume`, look at the clock: inside 14:00 to 22:00 UTC the resume's own run also sends the
collected release to everyone (docs/pipeline.md, "Pausing").

## Sending everything to everyone by hand

Only on the user's own word naming the resume and the promotion, and their word on a pause if a step fails. On
12-03 this sent 1.1.0, with every note since 0.13.0 in one What's new, in fifteen minutes. docs/pipeline.md
explains the machinery.

- **One release, not two.** A copy shows only the notes of the version it installs, so of two releases minutes
  apart nearly everyone reads only the second one's text.
- **Start between :26 and :05.** Once un-paused inside the window (14:00 to 22:00 UTC), the hourly run at :25
  promotes the newest soaked beta by itself, which is yesterday's code.
- **The number** comes from the waiting notes' `bump:` flags when the beta is built. Change a flag before the
  resume to change the number.

1. Read the collected text while still paused: `.\tools\ship.ps1 -DryRun -Promote <the newest shipped beta>`
   prints the number, the betas it collects and the whole What's new, and changes nothing. Trim repeats and stale
   lines in `docs/releases/*.md` with the `release-notes` skill, in a branch.
2. Build the beta only, as one command, so the window reads as closed and nothing goes to everyone yet:
   `$env:EQLP_SHIP_WINDOW_HOUR = '0'; $env:EQLP_SHIP_WINDOW_HOURS = '1'; .\tools\ship.ps1 -Resume`.
   It says the soaked betas "wait for the next window" and ships `<next>-beta.1` (5 to 8 minutes).
3. Preview that beta: `.\tools\ship.ps1 -DryRun -Promote <next>-beta.1`. It should collect every pending beta.
4. Send it: `.\tools\ship.ps1 -Promote <next>-beta.1` (about 5 minutes). It skips the soak and the gate.
5. Check `docs\releases\<version>.md` on main, the version in `releases.win.json` and the changelog page (the
   `release-status` skill).

A run by hand leaves no log in `artifacts\ship-logs`: its own output is the record. `-Resume -DryRun` still
un-pauses, and `-DryRun` alone while paused prints only the paused line.

Say what the pipeline is doing in plain words: what everyone has, what waits, and what holds it.
