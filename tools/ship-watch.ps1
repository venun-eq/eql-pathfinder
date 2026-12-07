# Watches the hourly ship runs (tools\ship.ps1, the scheduled task "EQL Pathfinder ship") for the lead session, so a
# quiet night costs no steps. One command that polls every 30 seconds and exits with a report on stdout when:
#   - a run left a log in artifacts\ship-logs (ship.ps1 keeps a log only when the run shipped, alerted or failed). A run
#     in progress is left alone until it has ended and its log has been quiet for 45 s. The report has the log's path,
#     its lines that say SHIPPED, ALERT, held, failed or an exception, and its last lines;
#   - a run was missed (the task last ran over 67 minutes ago), the task is switched off, or it can't be read;
#   - the task's last result isn't 0 and that run kept no log (267009 and 267011 mean running or not yet run);
#   - its own lifetime (-Hours) runs out: it then says "Re-arm it".
# Each event is reported once: what it has reported is kept in artifacts\ship-watch (a state file and a heartbeat
# line), which git ignores. Read-only: it never changes the pipeline's state, the repository or the task.
#
# Run it in the background (run_in_background, or the Monitor tool) and re-arm it after each report:
#   .\tools\ship-watch.ps1 [-Hours 10] [-Once] [-StateDir <folder>]
# -Once makes one pass and says what it saw. The main checkout and the pause file come from pipeline-common.ps1.
param(
    [double]$Hours = 10,
    [switch]$Once,
    [string]$StateDir
)
. (Join-Path $PSScriptRoot 'pipeline-common.ps1')
$ErrorActionPreference = 'SilentlyContinue'
$Repo = Get-MainCheckout
$logDir = Join-Path $Repo 'artifacts\ship-logs'
if (-not $StateDir) { $StateDir = Join-Path $Repo 'artifacts\ship-watch' }
New-Item -ItemType Directory -Force $StateDir | Out-Null
$stateFile = Join-Path $StateDir 'state.json'
$beatFile = Join-Path $StateDir 'heartbeat.txt'
$taskName = 'EQL Pathfinder ship'
$trigger = 'wait for triage|ALERT|Held|held|FAILED|Failed!|^\s*Failed\s+\S|Exception|At .*\.ps1:\d+|SHIPPED'

function Save-State($s) { ($s | ConvertTo-Json) | Set-Content -LiteralPath $stateFile -Encoding utf8 }
function Cut([string]$line) { if ($line.Length -gt 300) { $line.Substring(0, 300) + ' ...' } else { $line } }
function MinutesSince([string]$ticks) { ((Get-Date).Ticks - [int64]$ticks) / [TimeSpan]::TicksPerMinute }

$state = $null
if (Test-Path -LiteralPath $stateFile) { try { $state = Get-Content -LiteralPath $stateFile -Raw | ConvertFrom-Json } catch { } }
if (-not $state -or -not $state.handledTicks) {
    $state = [pscustomobject]@{
        handledTicks      = "$((Get-Date).ToUniversalTime().Ticks)"
        reportedRunTicks  = '0'
        problemTicks      = '0'
    }
    Save-State $state
}
$started = Get-Date
$unreadable = 0

while ($true) {
    $now = Get-Date
    $task = $null; $info = $null
    try {
        $task = Get-ScheduledTask -TaskName $taskName -ErrorAction Stop
        $info = $task | Get-ScheduledTaskInfo -ErrorAction Stop
    }
    catch { }
    $running = $task -and ("$($task.State)" -eq 'Running')

    # 1. A run that left a log. A run in progress is left alone until it has ended and its log is quiet.
    $handled = [int64]$state.handledTicks
    $new = @(Get-ChildItem -LiteralPath $logDir -Filter 'ship-*.log' |
            Where-Object { $_.LastWriteTimeUtc.Ticks -gt $handled } | Sort-Object LastWriteTimeUtc)
    foreach ($f in $new) {
        $quiet = ((Get-Date).ToUniversalTime() - $f.LastWriteTimeUtc).TotalSeconds
        if ($running -or $quiet -lt 45) { continue }
        if (-not (Test-Path -LiteralPath $f.FullName)) { continue }
        $text = @(Get-Content -LiteralPath $f.FullName)
        if (-not $text.Count) { continue }
        "SHIP RUN LEFT A LOG: $($f.FullName)"
        foreach ($h in @($text | Where-Object { $_ -cmatch $trigger } | Select-Object -First 15)) { Cut $h }
        '--- its last lines:'
        foreach ($l in @($text | Select-Object -Last 4)) { Cut $l }
        $state.handledTicks = "$($f.LastWriteTimeUtc.Ticks)"
        if ($info) { $state.reportedRunTicks = "$($info.LastRunTime.Ticks)" }
        Save-State $state
        exit 0
    }

    # 2. The task itself. A problem is reported at most once an hour, a result once for each run.
    if ($info) {
        $unreadable = 0
        $age = ($now - $info.LastRunTime).TotalMinutes
        $problem = $null
        if ("$($task.State)" -eq 'Disabled') { $problem = 'THE SHIP TASK IS SWITCHED OFF (Disabled).' }
        elseif ($age -gt 67) {
            $problem = "MISSED RUN: the ship task last ran $($info.LastRunTime.ToString('MM-dd HH:mm')), $([int]$age) min ago. " +
                "Next run: $($info.NextRunTime). State: $($task.State). Missed runs counted: $($info.NumberOfMissedRuns)."
        }
        if ($problem -and (MinutesSince $state.problemTicks) -gt 60) {
            $problem
            $state.problemTicks = "$($now.Ticks)"; Save-State $state
            exit 0
        }
        $res = [int64]$info.LastTaskResult
        $runTicks = "$($info.LastRunTime.Ticks)"
        if (-not $running -and $new.Count -eq 0 -and $res -ne 0 -and $res -ne 267009 -and $res -ne 267011 -and
            $runTicks -ne "$($state.reportedRunTicks)") {
            "SHIP TASK RESULT $res (not 0) for the run at $($info.LastRunTime.ToString('MM-dd HH:mm')), and that run kept no log."
            $state.reportedRunTicks = $runTicks; Save-State $state
            exit 0
        }
    }
    else {
        $unreadable++
        if ($unreadable -ge 20 -and (MinutesSince $state.problemTicks) -gt 60) {
            'THE SHIP TASK CAN''T BE READ (20 tries in a row).'
            $state.problemTicks = "$($now.Ticks)"; Save-State $state
            exit 0
        }
    }

    # 3. Heartbeat and lifetime.
    $ran = '?'; $result = '?'
    if ($info) { $ran = $info.LastRunTime.ToString('HH:mm'); $result = "$($info.LastTaskResult)" }
    $paused = Test-Path -LiteralPath (Join-Path (Get-CommonDir) 'eqlp-ship-paused')
    "$($now.ToString('yyyy-MM-dd HH:mm:ss')) alive; task last ran $ran, result $result; paused: $paused; new logs waiting: $($new.Count)" |
        Set-Content -LiteralPath $beatFile -Encoding utf8
    if ($Once) { "ONE PASS: nothing to report. Task last ran $ran, result $result; paused: $paused."; exit 0 }
    if (($now - $started).TotalHours -ge $Hours) { "WATCH EXPIRED after $Hours h with nothing to report. Re-arm it."; exit 0 }
    Start-Sleep -Seconds 30
}
