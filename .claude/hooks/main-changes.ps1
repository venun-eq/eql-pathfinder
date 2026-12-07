# The second layer of the main-checkout guard (guard-main.ps1 reads a shell command's text; a script can write
# without the text showing it). -Mode Save runs from the PreToolUse guard: it keeps main's state in a temp file named
# for the tool call. -Mode Compare is the PostToolUse hook: it reads the same call from stdin and, when a path in main
# changed during the call, says which (exit 2: Claude Code shows stderr to the agent). Never writes in main
# (--no-optional-locks), and anything unexpected is exit 0. tools\check.ps1 runs it on a scratch repository.
param([string]$Mode, [string]$Id, [string]$Main)
try {
    if (-not $Main) {
        $common = & git -C $PSScriptRoot rev-parse --path-format=absolute --git-common-dir 2>$null | Select-Object -First 1
        if (-not $common) { exit 0 }
        $Main = Split-Path ([IO.Path]::GetFullPath($common)) -Parent
    }
    $Main = $Main.TrimEnd('\', '/')
    $dir = Join-Path ([IO.Path]::GetTempPath()) "eqlp-main-state"

    function Get-State {
        $state = [ordered]@{}
        foreach ($line in @(& git -C $Main --no-optional-locks status --porcelain --untracked-files=all 2>$null)) {
            if ($line.Length -lt 4) { continue }
            $path = $line.Substring(3).Trim('"')
            $file = Get-Item -LiteralPath (Join-Path $Main $path) -Force -ErrorAction SilentlyContinue
            $stamp = if ($file -and -not $file.PSIsContainer) { "$($file.Length)/$($file.LastWriteTimeUtc.Ticks)" } else { 'gone' }
            $state[$path] = "$($line.Substring(0, 2))|$stamp"
        }
        $state
    }

    if ($Mode -eq 'Save') {
        if (-not $Id -or $Id -notmatch '^[\w-]+$') { exit 0 }
        New-Item -ItemType Directory -Force $dir | Out-Null
        Get-ChildItem $dir -ErrorAction SilentlyContinue | Where-Object { $_.LastWriteTime -lt (Get-Date).AddDays(-1) } | Remove-Item -ErrorAction SilentlyContinue
        $state = Get-State
        [IO.File]::WriteAllLines((Join-Path $dir $Id), @($state.Keys | ForEach-Object { "$_`t$($state[$_])" }))
        exit 0
    }

    if ($Mode -ne 'Compare') { exit 0 }
    $in = New-Object IO.MemoryStream
    [Console]::OpenStandardInput().CopyTo($in)
    $call = [Text.Encoding]::UTF8.GetString($in.ToArray()).TrimStart([char]0xFEFF) | ConvertFrom-Json
    $id = "$($call.tool_use_id)"
    if (-not $id -or $id -notmatch '^[\w-]+$') { exit 0 }
    $saved = Join-Path $dir $id
    if (-not (Test-Path -LiteralPath $saved)) { exit 0 }
    $before = @{}
    foreach ($line in [IO.File]::ReadAllLines($saved)) { $k, $v = $line -split "`t", 2; $before[$k] = $v }
    Remove-Item -LiteralPath $saved -ErrorAction SilentlyContinue
    $after = Get-State

    $changed = @(@($before.Keys) + @($after.Keys) | Sort-Object -Unique | Where-Object { $before[$_] -ne $after[$_] })
    # HEAD is left out: feature.ps1 finish and ship.ps1 move main's HEAD during a call, and that's the pipeline's.
    if (-not $changed.Count) { exit 0 }

    $tracked = @($changed | Where-Object { -not "$($after[$_])".StartsWith('??') -and $before[$_] -notmatch '^\?\?' })
    $new = @($changed | Where-Object { "$($after[$_])".StartsWith('??') })
    $msg = "That command changed the main checkout ($Main), the release lane: nothing is edited there, and the hourly release holds while it's dirty (CLAUDE.md)."
    $msg += " Files: $($changed -join ', ')."
    $msg += " If this command can't have written them, another session or ship.ps1 did, so leave them as they are."
    $msg += " Do not run git restore, checkout or clean in main yourself (the guard refuses it). Copy your change into a worktree (.\tools\feature.ps1 start <name> makes $Main-wt\<name>), then tell the lead to restore main"
    $cmds = @()
    if ($tracked.Count) { $cmds += "git -C $Main restore -- $($tracked -join ' ')" }
    if ($new.Count) { $cmds += "delete $($new -join ', ')" }
    if ($cmds.Count) { $msg += ": " + ($cmds -join '; ') }
    [Console]::Error.WriteLine($msg)
    exit 2
}
catch { exit 0 }
