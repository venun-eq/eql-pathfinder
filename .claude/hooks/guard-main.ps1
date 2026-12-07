# PreToolUse hook for Edit, Write, NotebookEdit and the shells' plain writes (.claude\settings.json). It refuses a
# write inside the main checkout, the release lane that tools\ship.ps1 releases from every hour (CLAUDE.md, "Never in
# the main checkout"). Exit 2 refuses the call, and Claude reads what was written to stderr. Exit 0 lets it through.
# A guard that breaks must never stop work, so anything unexpected is exit 0. tools\check.ps1 runs it on samples.
try {
    $in = New-Object IO.MemoryStream
    [Console]::OpenStandardInput().CopyTo($in)
    $call = [Text.Encoding]::UTF8.GetString($in.ToArray()).TrimStart([char]0xFEFF) | ConvertFrom-Json
    $path = $call.tool_input.file_path
    if (-not $path) { $path = $call.tool_input.notebook_path }
    $shell = $call.tool_input.command
    if (-not $path -and -not $shell) { exit 0 }

    # The main checkout holds the repository's .git folder. A worktree has a .git file that points into it, and this
    # script runs from whichever checkout the session started in.
    $here = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot "..\.."))
    $dotGit = Join-Path $here ".git"
    if (Test-Path $dotGit -PathType Container) { $main = $here }
    elseif (Test-Path $dotGit -PathType Leaf) {
        $m = [regex]::Match([IO.File]::ReadAllText($dotGit), 'gitdir:\s*(.+?)[\\/]\.git[\\/]worktrees[\\/]')
        if (-not $m.Success) { exit 0 }
        $main = [IO.Path]::GetFullPath($m.Groups[1].Value)
    }
    else { exit 0 }
    $main = $main.TrimEnd('\')
    $advice = "Work in a worktree: .\tools\feature.ps1 start <name> makes $main-wt\<name>. " +
        ".\tools\feature.ps1 list shows the worktrees in flight."

    if ($shell) {
        # A shell's writes can't all be read from its text: the ones that can are refused here (a redirect or a write
        # naming a main path, then per statement below), and main-changes.ps1 names what a call changed afterwards.
        # Reads from the main checkout, and the worktrees beside it, pass.
        $alt = '/' + $main.Substring(0, 1).ToLower() + $main.Substring(2).Replace('\', '/')
        $forms = @($main, $main.Replace('\', '/'), $alt) | ForEach-Object { [regex]::Escape($_) }
        $inMain = '["'']?(?:' + ($forms -join '|') + ')(?:[\\/]|["'']|\s|$)'
        # A flag may take a value (-Encoding utf8, -ItemType File), so the path can follow either.
        $write = '(?:>>?|\b(?:Set-Content|Add-Content|Out-File|New-Item|Remove-Item|Tee-Object|tee|rm|touch|mkdir|ni|Clear-Content)\b(?:\s+-\S+(?:\s+[^-\s]\S*)?)*|\bsed\s+-i\S*\s+(?:''[^'']*''|"[^"]*"|\S+))\s*'
        # Text that merely mentions a write (a commit message, a heredoc quoting "> <main path>") is refused as well:
        # the agent can use the Write tool for that text instead.
        $refuse = $shell -match ('(?i)' + $write + $inMain)
        # Every agent's shell starts in main. The command is read one statement at a time, with the directory each
        # statement runs in (a cd, chdir, Set-Location or pushd statement changes it; the word "cd" in a string doesn't).
        function Resolve-Target([string]$t, [string]$dir) {
            $t = $t.Trim('"', "'")
            if (-not $t -or $t -match '^[$%~]' -or $t -match '[<>|*?]') { return $null }
            $p = [regex]::Match($t, '^/([a-zA-Z])(?:/(.*))?$')
            if ($p.Success) { $t = "$($p.Groups[1].Value):\$($p.Groups[2].Value)" }
            try {
                if (-not [IO.Path]::IsPathRooted($t)) { if (-not $dir) { return $null }; $t = Join-Path $dir $t }
                return [IO.Path]::GetFullPath($t).TrimEnd('\')
            }
            catch { return $null }
        }
        function Test-InMain([string]$p) {
            [bool]$p -and ($p -ieq $main -or $p.StartsWith($main + '\', [StringComparison]::OrdinalIgnoreCase))
        }
        $dir = Resolve-Target "$($call.cwd)" "$($call.cwd)"
        $copyVerbs = 'cp|copy|copy-item|xcopy|robocopy|install|ln'
        $moveVerbs = 'mv|move|move-item|rename-item|ren|rename|del|erase|rmdir|rd|ri|truncate|clear-content'
        $gitWrites = 'apply|am|checkout|restore|reset|clean|merge|pull|rebase|cherry-pick|revert|commit|add|rm|mv|switch|stash'
        # A heredoc body or a here-string body is text, whatever its lines start with: it leaves the statements.
        $code = [regex]::Replace($shell, '(?s)(?<!<)(<<-?\s*([''"]?)(\w+)\2[^\n]*)\n.*?\n[ \t]*\3[ \t]*\r?(?=\n|$)', '$1')
        $code = [regex]::Replace($code, '(?s)@([''"])[ \t]*\r?\n.*?\r?\n[ \t]*\1@', '""')
        foreach ($stmt in [regex]::Split($code, '\r?\n|;|&&|\|\||\|')) {
            if ($refuse) { break }
            $tok = @([regex]::Matches($stmt.Trim(), '"[^"]*"|''[^'']*''|\S+') | ForEach-Object { $_.Value })
            $i = 0
            while ($i -lt $tok.Count -and $tok[$i] -match '^&$') { $i++ }
            if ($i -ge $tok.Count) { continue }
            $verb = $tok[$i].Trim('"', "'").ToLower()
            $verb = ($verb -split '[\/]')[-1] -replace '\.(exe|ps1)$', ''
            $args1 = @($tok | Select-Object -Skip ($i + 1))
            $pos = @($args1 | Where-Object { $_ -notmatch '^-' -and $_ -notmatch '[<>|&]' })
            if ($verb -match '^(cd|chdir|set-location|sl|push-location|pushd)$') {
                $target = $pos | Select-Object -First 1
                if (-not $target) { $dir = $null }
                else { $dir = Resolve-Target $target $dir }   # a variable ($W) is an unknown directory: the after-call hook covers it
                continue
            }
            if (Test-InMain $dir) {
                # A write whose target is relative lands in the directory the statement runs in.
                $relative = '["'']?(?![/\~$&"'']|[a-z]:|nul\b|-)[^\s<>|;&]'
                if ($stmt -match ('(?i)' + $write + $relative)) { $refuse = $true; break }
                if ($verb -eq 'patch') { $refuse = $true; break }
            }
            if ($verb -match "^($copyVerbs)$" -and $pos.Count -gt 0) {
                $dests = if ($verb -match '^(xcopy|robocopy)$') { @($pos | Select-Object -Skip 1) } else { @($pos[-1]) }
                if (@($dests | Where-Object { Test-InMain (Resolve-Target $_ $dir) }).Count) { $refuse = $true }
            }
            elseif ($verb -match "^($moveVerbs)$") {
                if (@($pos | Where-Object { Test-InMain (Resolve-Target $_ $dir) }).Count) { $refuse = $true }
            }
            elseif ($verb -eq 'git') {
                $gitDir = $dir
                $j = 0
                while ($j -lt $args1.Count -and $args1[$j] -match '^-') {
                    if ($args1[$j] -ceq '-C' -and $j + 1 -lt $args1.Count) { $gitDir = Resolve-Target $args1[$j + 1] $gitDir; $j++ }
                    elseif ($args1[$j] -ceq '-c') { $j++ }
                    $j++
                }
                $sub = if ($j -lt $args1.Count) { $args1[$j] } else { '' }
                $next = if ($j + 1 -lt $args1.Count) { $args1[$j + 1] } else { '' }
                $writes = $sub -match "^($gitWrites)$" -and -not ($sub -eq 'stash' -and $next -match '^(list|show)$')
                if ($writes -and (Test-InMain $gitDir)) { $refuse = $true }
            }
        }
        if (-not $refuse) {
            # What the text can't see is caught after the call: this is main's state before it (main-changes.ps1).
            try { & (Join-Path $PSScriptRoot 'main-changes.ps1') -Mode Save -Id "$($call.tool_use_id)" -Main $main } catch { }
            exit 0
        }
        [Console]::Error.WriteLine("Refused: this command writes inside $main, the release lane, and nothing is edited there (CLAUDE.md). Work in ..\EQLPathfinder-wt\<name>, or cd into it first. $advice")
        exit 2
    }

    # Git Bash's form of a path, /c/Users/..., which the file tools take as well.
    $posix = [regex]::Match($path, '^/([a-zA-Z])/(.*)$')
    if ($posix.Success) { $path = "$($posix.Groups[1].Value):\$($posix.Groups[2].Value)" }
    if (-not [IO.Path]::IsPathRooted($path)) { $path = Join-Path $call.cwd $path }
    $path = [IO.Path]::GetFullPath($path)
    # 8.3 short names (EQLPA~1) name the same folder: the long form of the nearest folder that exists replaces them.
    try {
        $probe = $path
        while ($probe -and -not (Test-Path -LiteralPath $probe)) { $probe = Split-Path $probe -Parent }
        if ($probe) { $path = (Get-Item -LiteralPath $probe -Force).FullName + $path.Substring($probe.Length) }
    }
    catch { }

    if (-not $path.StartsWith($main + '\', [StringComparison]::OrdinalIgnoreCase)) { exit 0 }
    $rel = $path.Substring($main.Length + 1)
    [Console]::Error.WriteLine("Refused: $main is the release lane, and nothing is edited there (CLAUDE.md). $rel is edited in a worktree. $advice")
    exit 2
}
catch { exit 0 }
