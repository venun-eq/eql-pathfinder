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
        # A shell's writes can't be read reliably, so only the plain ones are caught: a redirect, or a command that
        # writes, creates or deletes, whose first argument is a path inside the main checkout (either slash form, or
        # Git Bash's /c/...). Reads from the main checkout, and the worktrees beside it, pass.
        $alt = '/' + $main.Substring(0, 1).ToLower() + $main.Substring(2).Replace('\', '/')
        $forms = @($main, $main.Replace('\', '/'), $alt) | ForEach-Object { [regex]::Escape($_) }
        $inMain = '["'']?(?:' + ($forms -join '|') + ')(?:[\\/]|["'']|\s|$)'
        # A flag may take a value (-Encoding utf8, -ItemType File), so the path can follow either.
        $write = '(?:>>?|\b(?:Set-Content|Add-Content|Out-File|New-Item|Remove-Item|Tee-Object|tee|rm|touch|mkdir)\b(?:\s+-\S+(?:\s+[^-\s]\S*)?)*|\bsed\s+-i\S*\s+(?:''[^'']*''|"[^"]*"|\S+))\s*'
        # Text that merely mentions a write (a commit message, a heredoc quoting "> <main path>") is refused as well:
        # the agent can use the Write tool for that text instead.
        $refuse = $shell -match ('(?i)' + $write + $inMain)
        # Every agent's shell starts in main. With no cd, a relative target (src\x.cs) lands there. Absolute paths,
        # ~, variables, &1 and nul are not relative.
        $cwd = "$($call.cwd)".TrimEnd('\', '/')
        $cwdInMain = $cwd -and ($cwd -ieq $main -or $cwd.StartsWith($main + '\', [StringComparison]::OrdinalIgnoreCase) -or $cwd.StartsWith($main + '/', [StringComparison]::OrdinalIgnoreCase))
        if (-not $refuse -and $cwdInMain -and $shell -notmatch '(?i)\b(?:cd|chdir|Set-Location|Push-Location|pushd|sl)\b') {
            $relative = '["'']?(?![/\\~$&"'']|[a-z]:|nul\b|-)[^\s<>|;&]'
            $refuse = $shell -match ('(?i)' + $write + $relative)
        }
        if (-not $refuse) { exit 0 }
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
