# Context-size hook (.claude\settings.json). It says once, as a conversation's context passes a band, what that costs:
# every step re-reads the whole context, so a long conversation makes every step dear. On 11-17, 83% of all tokens went
# to steps that already had over 200k behind them (docs\roles.md, "Why sessions stay small").
#  - UserPromptSubmit: at 200k, 400k and 700k, before the model starts on a prompt.
#  - PostToolUse (every tool call, in the lead and in agents): at 150k, 200k, 400k and 700k, in the middle of a turn. A long
#    turn filled the window to 205k before the first warning could speak, and 57 agents were cut at their turn limit
#    with nothing written. An agent's own transcript is read (its calls carry agent_id), and the text tells it to hand back.
# What it has told is kept per conversation and agent in the temp folder, so each band speaks once; a context that
# shrank (it was compacted) starts over quietly. It never blocks anything: anything unexpected is exit 0 with no output.
# tools\check.ps1 runs it on samples.
try {
    $in = New-Object IO.MemoryStream
    [Console]::OpenStandardInput().CopyTo($in)
    $ev = [Text.Encoding]::UTF8.GetString($in.ToArray()).TrimStart([char]0xFEFF) | ConvertFrom-Json
    $mid = "$($ev.hook_event_name)" -eq "PostToolUse"
    $agent = "$($ev.agent_id)" -replace '[^\w-]', ''
    $transcript = $ev.transcript_path
    if ($agent) {
        # An agent's calls report the lead's transcript; the agent's own is <session>\subagents\agent-<id>.jsonl beside it.
        if (-not $transcript) { exit 0 }
        $transcript = Join-Path (Join-Path (Split-Path $transcript -Parent) ("$($ev.session_id)" -replace '[^\w-]', '')) "subagents\agent-$agent.jsonl"
    }
    if (-not $transcript -or -not (Test-Path -LiteralPath $transcript)) { exit 0 }

    # The last reply's usage is the context now. Only the transcript's tail is read, a little at a time: the file can be
    # tens of MB, and this runs after every tool call.
    $fs = [IO.File]::Open($transcript, [IO.FileMode]::Open, [IO.FileAccess]::Read, ([IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete))
    $tokens = 0
    try {
        $take = 0
        while (-not $tokens -and $take -lt $fs.Length -and $take -lt 3MB) {
            $take = [int][Math]::Min([Math]::Min($fs.Length, 3MB), [Math]::Max(192KB, $take * 4))
            $null = $fs.Seek(-$take, [IO.SeekOrigin]::End)
            $buf = New-Object byte[] $take
            $got = 0
            while ($got -lt $take) {
                $n = $fs.Read($buf, $got, $take - $got)
                if ($n -le 0) { break }
                $got += $n
            }
            $lines = [Text.Encoding]::UTF8.GetString($buf, 0, $got) -split "`n"
            for ($i = $lines.Count - 1; $i -ge 0 -and -not $tokens; $i--) {
                $l = $lines[$i]
                # The lead's own transcript holds no agent's lines, and an agent's holds only its own.
                if ($l -notmatch '"type":\s*"assistant"' -or (-not $agent -and $l -match '"isSidechain":\s*true')) { continue }
                # The reply's own usage comes after its content. Text inside the content is escaped, so it can't match.
                $at = $l.LastIndexOf('"usage":')
                if ($at -lt 0) { continue }
                $usage = $l.Substring($at, [Math]::Min(700, $l.Length - $at))
                foreach ($key in 'input_tokens', 'cache_read_input_tokens', 'cache_creation_input_tokens') {
                    $m = [regex]::Match($usage, '"' + $key + '":\s*(\d+)')
                    if ($m.Success) { $tokens += [long]$m.Groups[1].Value }
                }
            }
        }
    }
    finally { $fs.Dispose() }

    $bands = if ($mid) { 150000, 200000, 400000, 700000 } else { 200000, 400000, 700000 }
    $band = 0
    foreach ($b in $bands) { if ($tokens -ge $b) { $band = $b } }
    $state = Join-Path ([IO.Path]::GetTempPath()) "eqlp-context-$("$($ev.session_id)$agent" -replace '[^\w-]', '').txt"
    # Parallel tool calls cross a band together: the state file is held exclusively for the read-compare-write, so one
    # copy speaks. A copy that can't get it in a few tries (~200 ms) stays silent.
    $sf = $null
    for ($try = 0; $try -lt 5 -and -not $sf; $try++) {
        try { $sf = New-Object IO.FileStream($state, [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None) }
        catch { Start-Sleep -Milliseconds 40 }
    }
    if (-not $sf) { exit 0 }
    try {
        $told = 0
        $sr = New-Object IO.StreamReader($sf, [Text.Encoding]::UTF8, $true, 64, $true)
        $null = [int]::TryParse(($sr.ReadLine()), [ref]$told)
        $sr.Dispose()
        if ($band -eq $told) { exit 0 }
        # A prompt in the 150k band leaves what the middle of a turn told alone, so a turn that starts at 160k still hears it.
        if (-not $mid -and $told -eq 150000 -and $band -eq 0) { exit 0 }
        $null = $sf.Seek(0, [IO.SeekOrigin]::Begin)
        $sf.SetLength(0)
        $bytes = [Text.Encoding]::ASCII.GetBytes("$band")
        $sf.Write($bytes, 0, $bytes.Length)
        $sf.Flush()
    }
    finally { $sf.Dispose() }
    if ($band -lt $told) { exit 0 }   # the context shrank (it was compacted): start over, quietly

    $k = [Math]::Round($tokens / 1000)
    if ($mid) {
        if ($agent) {
            $text = "This agent's context is ${k}k tokens, and every step re-reads all of it. Past this point an agent gets cut at its turn limit with nothing written: commit what works now, write what is done and what is left in the spec, and hand back with that report."
            $out = @{ hookSpecificOutput = @{ hookEventName = "PostToolUse"; additionalContext = $text } }
        }
        else {
            $out = @{
                systemMessage      = "This conversation is at ${k}k tokens, and every step re-reads all of it."
                hookSpecificOutput = @{
                    hookEventName     = "PostToolUse"
                    additionalContext = "This conversation's context is ${k}k tokens, so every step is costly. Finish the step in hand, write the state down (the spec, a commit), and hand further reading, building and reviewing to the role agents (qa, designer, engineer, architect); keep only decisions and their reports here. For something new, /clear first."
                }
            }
        }
    }
    else {
        $out = @{
            systemMessage      = "This conversation is at ${k}k tokens, and every step re-reads all of it. For something new, /clear first: the worktree, the spec and the commits carry a feature, so the conversation doesn't have to."
            hookSpecificOutput = @{
                hookEventName     = "UserPromptSubmit"
                additionalContext = "This conversation's context is ${k}k tokens, so every step here is costly. Hand reading, building and reviewing to the role agents (qa, designer, engineer, architect), and keep only decisions and their reports in this conversation."
            }
        }
    }
    [Console]::Out.Write(($out | ConvertTo-Json -Compress -Depth 4))
    exit 0
}
catch { exit 0 }
