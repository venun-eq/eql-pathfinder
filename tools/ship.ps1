<#
.SYNOPSIS
  Releases main when finished features are waiting (docs\releases\next\*.md): version, notes, build, test, sign,
  publish, website, NAS job, checks, a notification. No Claude session needed: the scheduled task
  "EQL Pathfinder ship" runs it every hour, and you can run it yourself.

.EXAMPLE
  .\tools\ship.ps1             # release now if anything is waiting
  .\tools\ship.ps1 -DryRun     # show the version and notes it would release; change nothing
  .\tools\ship.ps1 -Pause      # stop the hourly releases and promotions (until -Resume)
  .\tools\ship.ps1 -Promote 0.10.61   # send that build's code out again as the next regular version (the rollback)

.DESCRIPTION
  Runs only in the main checkout, on main, with nothing uncommitted (sessions work in worktrees: CLAUDE.md).
  0. This PC's private settings (tools\private.example.env has the names): with one missing it alerts, releases
     nothing and ends with an error.
  1. Logins: Azure (code signing), Cloudflare (website), the R2 key, ssh to the NAS. Each hourly run refreshes them;
     one that has lapsed sends an alert (at most once a day) and nothing is released until it's fixed. Each login has
     a hard time limit, 60 s (environment EQLP_SHIP_LOGIN_SECONDS, 1-600, sets it): one that never answers is ended
     with its child processes and counts as lapsed. The hourly run waits up to 30 minutes for a finish's lock, and
     when it ends without releasing while a note has waited over 2 hours, it sends a "waiting" alert (not while paused).
  2. Version: patch + 1, minor + 1 when a note says bump: minor, or major + 1 for bump: major, as <that>-beta.1: the hourly release goes to the
     beta channel only (releases.beta.json, EQLPathfinder-beta-Setup.exe); regular copies, the website and What's new
     stay as they are. The note is kept with channel: beta, shipped: <this run's start> and job: true when asked.
     A note with hotfix: true goes to the regular channel at once instead, as that version, carrying the texts of
     the betas still waiting (they are not promoted after it).
     Before the beta of a run, at most once a day (the first run in a window from 14:00 UTC, 8 hours), the newest
     beta that has had 24 hours (from the run that shipped it, UTC) and that the gate lets through goes to everyone:
     its own published files (artifacts\publish-<beta>) are packed again as the regular version, signed and published,
     with the texts of every beta it passes and the NAS job when any asked (docs\specs\collected-releases.md). A new
     bug report (status new) from any beta not yet released, an unreadable gate (D1 or the login) or -Pause holds it;
     an error spike holds its beta and every later one; a hold alerts once a day. -Promote <version> does the same by
     hand, skipping the window, the 24 hours and the gate, also while paused.
  3. Notes: the player's notes' texts, the first one's opening sentence leading; a last line only when the update
     re-reads players' logs (Format-ReleaseText).
  4. tools\release.ps1 builds, tests, signs and publishes; the notes go to docs\releases\<version>.md and the waiting
     ones are removed, in one commit "v<version>".
  5. The website (What's new), and the NAS community job when a note says job: true.
  6. Checks the live feed, the installer's signature and What's new, then ntfy homelab-updates (or homelab-alerts on
     a failure, with the log). Logs: artifacts\ship-logs (runs that did nothing leave none).
#>
param([switch]$Scheduled, [switch]$DryRun, [switch]$Pause, [switch]$Resume, [string]$Promote = "")
$ErrorActionPreference = "Stop"
$env:PATH = "C:\Program Files\nodejs;C:\Program Files\Git\cmd;C:\Program Files\Microsoft SDKs\Azure\CLI2\wbin;$env:USERPROFILE\.dotnet\tools;$env:PATH"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
. (Join-Path $PSScriptRoot "pipeline-common.ps1")
$root = [IO.Path]::GetFullPath((Split-Path $PSScriptRoot -Parent))
$common = Get-CommonDir
$logDir = Join-Path $root "artifacts\ship-logs"
# This run's start: a beta's 24 hours count from it (UTC, so a clock change doesn't move them).
$shipped = (Get-ShipTime).ToUniversalTime().ToString("o")

# At most one alert of a kind a day from the hourly runs, so a lapsed login doesn't page every hour.
$pauseFile = Join-Path $common "eqlp-ship-paused"
$stateFile = Join-Path $common "eqlp-ship-state.json"
function Send-Alert([string]$Kind, [string]$Title, [string]$Message) {
    Write-Host "ALERT: $Title`n$Message"
    $state = @{}
    if (Test-Path $stateFile) { (Get-Content $stateFile -Raw | ConvertFrom-Json).PSObject.Properties | ForEach-Object { $state[$_.Name] = $_.Value } }
    if ($Scheduled -and $state[$Kind] -and ((Get-Date) - [datetime]$state[$Kind]).TotalHours -lt 20) { return }
    $state[$Kind] = (Get-Date -Format o)
    $state | ConvertTo-Json | Set-Content $stateFile
    $null = Send-Ntfy "homelab-alerts" $Title ($Message + $(if ($logPath) { "`nLog: $($logPath.FullName)" })) "warning"
}

# The scheduled task runs this without a console: run again with everything (native tools too) going to a log file,
# keep the log only when something happened, and drop logs older than 30 days.
if ($Scheduled -and -not $env:EQLP_SHIP_CHILD) {
    New-Item -ItemType Directory -Force $logDir | Out-Null
    $log = Join-Path $logDir "ship-$(Get-Date -Format yyyyMMdd-HHmmss).log"
    $env:EQLP_SHIP_CHILD = "1"
    cmd.exe /c "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -Scheduled > `"$log`" 2>&1"
    $code = $LASTEXITCODE
    # However the run ended (nothing to ship, a lock timeout, a throw, an exit 1): notes that have waited over 2 hours
    # page the owner, once a day. A paused ship stays quiet. The log is kept with the alert in it.
    try {
        $oldest = @(Get-ChildItem (Join-Path $root "docs\releases\next") -Filter *.md -ErrorAction SilentlyContinue | Where-Object Name -ne "README.md" | Sort-Object LastWriteTime, Name)
        if ($oldest -and -not (Test-Path $pauseFile) -and $oldest[0].LastWriteTime -lt (Get-Date).AddHours(-2)) {
            $null = Import-PrivateSettings
            $logPath = [pscustomobject]@{ FullName = $log }
            $titles = try { @(Get-PendingNotes $root | ForEach-Object Title) } catch { @($oldest | ForEach-Object BaseName) }
            $hours = [math]::Floor(((Get-Date) - $oldest[0].LastWriteTime).TotalHours)
            $msg = "$($oldest.Count) note(s) waiting, the oldest for $hours hours, and the hourly ship didn't release: $($titles -join '; ')"
            Add-Content $log "ALERT: EQL Pathfinder: updates are waiting`n$msg"
            Send-Alert "waiting" "EQL Pathfinder: updates are waiting" $msg
        }
    }
    catch { Add-Content $log "ALERT: the waiting-notes check failed: $_" -ErrorAction SilentlyContinue }
    if ((Get-Content $log -Raw -ErrorAction SilentlyContinue) -cnotmatch 'SHIPPED|ALERT|FAILED|Exception|At .*\.ps1:\d+') { Remove-Item $log -ErrorAction SilentlyContinue }
    Get-ChildItem $logDir -Filter "ship-*.log" | Where-Object LastWriteTime -lt (Get-Date).AddDays(-30) | Remove-Item -ErrorAction SilentlyContinue
    exit $code
}
$logPath = Get-ChildItem $logDir -Filter "ship-*.log" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -Last 1

if ($root -ne (Get-MainCheckout)) { throw "Run ship.ps1 from the main checkout ($(Get-MainCheckout)), not a worktree." }
if ($Pause) { Set-Content $pauseFile (Get-Date -Format o); Write-Host "Shipping paused. .\tools\ship.ps1 -Resume starts it again."; return }
if ($Resume) { Remove-Item $pauseFile -ErrorAction SilentlyContinue; Write-Host "Shipping resumed." }
Write-Host "== ship $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')$(if ($DryRun) { ' (dry run)' })"
if ((Test-Path $pauseFile) -and -not $Promote) { Write-Host "Paused since $(Get-Content $pauseFile): .\tools\ship.ps1 -Resume"; return }

# One entry per changed file: the file, and a git command that clears it. $Z is `git status --porcelain=v1 -z` output.
function Format-FileCommands([string]$Root, [string]$Z) {
    $parts = @($Z -split "`0" | Where-Object { $_ })
    for ($i = 0; $i -lt $parts.Count; $i++) {
        $xy = $parts[$i].Substring(0, 2); $path = $parts[$i].Substring(3)
        if ($xy[0] -in "R", "C") { $i++ }
        $cmd = if ($xy -eq "??") { "git -C `"$Root`" clean -f -- `"$path`"" }
               elseif ($xy[0] -eq "A") { "git -C `"$Root`" rm -f -- `"$path`"" }
               else { "git -C `"$Root`" checkout HEAD -- `"$path`"" }
        "$path ($($xy.Trim()))`n  $cmd"
    }
}

# The main checkout's changes. Ok is false when git couldn't say: reads git's exit code and its messages.
function Get-MainChanges([string]$Root) {
    $eap = $ErrorActionPreference; $ErrorActionPreference = "Continue"
    try { $out = @(& git.exe -C $Root status --porcelain=v1 -z --untracked-files=all 2>&1); $code = $LASTEXITCODE } finally { $ErrorActionPreference = $eap }
    $text = ($out | Where-Object { $_ -isnot [Management.Automation.ErrorRecord] }) -join ""
    $err = ($out | Where-Object { $_ -is [Management.Automation.ErrorRecord] } | ForEach-Object { "$_" }) -join "; "
    [pscustomobject]@{ Ok = ($code -eq 0); Z = $text; Error = $err }
}

# Puts back what release.ps1 may have written, with .NET file calls: no git, so no index lock to wait for.
# $Kept maps a path to its bytes, or $null when the file wasn't there. Returns what the alert says.
function Restore-Release([string]$Root, $Kept) {
    foreach ($path in @($Kept.Keys)) {
        $seen = @{}
        $deadline = (Get-Date).AddSeconds(30)
        while ($true) {
            try {
                if ($null -eq $Kept[$path]) { [IO.File]::Delete($path) } else { [IO.File]::WriteAllBytes($path, $Kept[$path]) }
                break
            }
            catch [IO.IOException] {
                if (-not $seen[$_.Exception.Message]) { $seen[$_.Exception.Message] = 1; Write-Host "Restore of $path failed, retrying: $($_.Exception.Message)" }
                if ((Get-Date) -gt $deadline) { Write-Host "Gave up on $path after 30 s."; break }
                Start-Sleep -Seconds 1
            }
            catch { Write-Host "Restore of $path failed: $($_.Exception.Message)"; break }
        }
    }
    $back = $true
    foreach ($path in @($Kept.Keys)) {
        $now = if (Test-Path -LiteralPath $path) { [IO.File]::ReadAllBytes($path) } else { $null }
        if ($null -eq $Kept[$path]) { if ($null -ne $now) { $back = $false } }
        elseif ($null -eq $now -or -not [Linq.Enumerable]::SequenceEqual([byte[]]$now, [byte[]]$Kept[$path])) { $back = $false }
    }
    $st = Get-MainChanges $Root
    if (-not $st.Ok) { return "The main checkout couldn't be checked ($($st.Error)): run 'git status' in $Root." }
    if ($back -and -not $st.Z) { return "The main checkout is as it was." }
    $lines = @(Format-FileCommands $Root $st.Z)
    if (-not $lines) { return "A file couldn't be put back: run 'git status' in $Root." }
    "These files are still changed. Each command discards the change:`n" + ($lines -join "`n")
}

# This PC's private settings (docs\specs\private-settings.md), before anything else uses one: step 1 already needs the
# NAS login. With any missing nothing is released, the alert names them (names, never values), and the task ends
# with an error. The alert itself travels over the NAS login: when that's the one missing, the kept log and the
# task's last result are the notice.
$privateSettings = Import-PrivateSettings
if ($privateSettings.Missing) {
    Send-Alert "private" "EQL Pathfinder: shipping needs its private settings" (Format-PrivateMissing $privateSettings)
    exit 1
}

# 1. Logins (refreshed by using them). Each runs in a child powershell with a hard time limit (60 s, or
# EQLP_SHIP_LOGIN_SECONDS, 1-600): one that never answers is ended with its child processes and counts as lapsed.
$loginSeconds = if ("$env:EQLP_SHIP_LOGIN_SECONDS" -match '^\d{1,3}$' -and [int]$env:EQLP_SHIP_LOGIN_SECONDS -in 1..600) { [int]$env:EQLP_SHIP_LOGIN_SECONDS } else { 60 }
function Test-Login([string]$Label, [string]$Fix, [string]$Body) {
    # LASTEXITCODE starts at 1: a tool that can't run (not on PATH) never sets it, and the child must not read as healthy.
    # The child loads the same functions as this run, then runs the login; -EncodedCommand spares the quoting.
    $script = "`$global:LASTEXITCODE = 1`n. '$(Join-Path $PSScriptRoot "pipeline-common.ps1")'`n$Body`nexit `$LASTEXITCODE"
    $enc = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($script))
    $r = Invoke-WithLimit $loginSeconds "powershell.exe -NoProfile -ExecutionPolicy Bypass -EncodedCommand $enc"
    if ($r.Output) { Write-Host $r.Output }
    if ($r.TimedOut) { return "$Label didn't answer in $loginSeconds s: $Fix" }
    if ($r.Code) { return "${Label}: $Fix" }
}
$lapsed = @()
$lapsed += Test-Login "Azure (code signing)" "run 'az login'." "& az account get-access-token --resource https://codesigning.azure.net --query expiresOn -o tsv > `$null"
$lapsed += Test-Login "Cloudflare (website)" "run 'npx cf auth login' in site\." "Set-Location '$(Join-Path $root "site")'; & npx.cmd cf auth whoami > `$null"
if (-not (Test-Path (Join-Path $env:APPDATA "EQLPathfinder-dev\r2.xml"))) { $lapsed += "R2 upload key: run '.\tools\publish.ps1 -ResetKey' once." }
$lapsed += Test-Login "ssh to the NAS (EQLP_NAS_LOGIN)" "check the key-based login without a password." "& ssh.exe -o BatchMode=yes -o ConnectTimeout=10 `$env:EQLP_NAS_LOGIN true"
$lapsed = @($lapsed | Where-Object { $_ })
if ($lapsed) { Send-Alert "logins" "EQL Pathfinder: shipping needs a login" ($lapsed -join "`n") }

# One release's steps, for every kind: build, test, sign, publish (release.ps1), the commit, the website and NAS job,
# the checks on what players get, and the notice. A beta goes to the beta channel only: it leaves the regular feed, the
# regular installer and What's new alone, and its NAS job is kept built (artifacts\nas-cli-<version>) for the promotion.
# A promotion ($From: the beta whose published files are packed again under the regular $Version, with its text) leaves
# the .csproj alone, builds nothing and deploys the NAS job the beta kept. $Extra goes into the notice.
function Invoke-ShipRelease([string]$Version, [bool]$Beta, $Notes, [string]$Text, [string]$Titles, [string]$Shipped, [bool]$Job = $false, [string]$From = "", [string]$Extra = "", [bool]$WriteVersion = $false, [string]$Passes = "", [string]$JobFrom = "") {
    $proj = Join-Path $root "src\EqlPathfinder.App\EqlPathfinder.App.csproj"
    $job = $Job
    $noteFile = Join-Path $root "docs\releases\$Version.md"
    $kept = [ordered]@{}
    foreach ($f in $proj, $noteFile) { $kept[$f] = $(if (Test-Path -LiteralPath $f) { [IO.File]::ReadAllBytes($f) } else { $null }) }
    try {
        # A promotion above every version shipped moves the .csproj up with it; one under its beta's own number leaves it.
        if ($WriteVersion) { [IO.File]::WriteAllText($proj, [regex]::Replace([IO.File]::ReadAllText($proj), "<Version>[^<]*</Version>", "<Version>$Version</Version>")) }
        if ($Beta) { & (Join-Path $PSScriptRoot "release.ps1") $Version -Notes $Text -Beta -Shipped $Shipped -Job:$job }
        elseif ($From) { & (Join-Path $PSScriptRoot "release.ps1") $Version -Notes $Text -FromBuild (Join-Path $root "artifacts\publish-$From") -From $From -Passes $Passes -Shipped $Shipped -Job:$job }
        else { & (Join-Path $PSScriptRoot "release.ps1") $Version -Notes $Text -Shipped $Shipped -Job:$job }
    }
    catch {
        $failure = $_
        $outcome = try { Restore-Release $root $kept } catch { "The main checkout couldn't be put back or checked ($($_.Exception.Message)): run 'git status' in $root." }
        Send-Alert "release" "EQL Pathfinder $Version FAILED" "Nothing was published. $($failure.Exception.Message)`n$outcome"
        throw $failure
    }
    if ($Notes) { git -C $root rm -q -- @($Notes | ForEach-Object { $_.File }) }
    git -C $root add -- $proj "docs/releases/$Version.md"
    git -C $root commit -q -m "v$Version ($Titles)" -m "Released by tools\ship.ps1."
    if ($LASTEXITCODE) { Send-Alert "commit" "EQL Pathfinder ${Version}: released, not committed" "Published, but the release commit failed: commit the version and notes by hand." }
    Write-Host "SHIPPED $Version"

    # Website (What's new: regular releases only) and, when asked, the NAS community job.
    $problems = @()
    if (-not $Beta) {
        Push-Location (Join-Path $root "site")
        try {
            if (-not (Test-Path node_modules)) { & npm.cmd ci --no-audit --no-fund --loglevel=error }
            & npm.cmd run deploy
            if ($LASTEXITCODE) { $problems += "The website didn't deploy: run 'npm run deploy' in site\." }
        }
        finally { Pop-Location }
    }
    if ($job) {
        $nas = $env:EQLP_NAS_LOGIN; $dir = "/share/CACHEDEV1_DATA/AppData/scheduler"
        $out = if ($Beta) { Join-Path $root "artifacts\nas-cli-$Version" } elseif ($From) { Join-Path $root "artifacts\nas-cli-$(if ($JobFrom) { $JobFrom } else { $From })" } else { Join-Path $root "out\nas-cli" }
        if ($From) { $global:LASTEXITCODE = $(if (Test-Path -LiteralPath $out) { 0 } else { 1 }) }
        else {
            & dotnet publish (Join-Path $root "src\EqlPathfinder.Cli") -c Release -r linux-musl-x64 --self-contained -p:PublishSingleFile=true `
                -p:InvariantGlobalization=true -p:DebugType=none -o $out --nologo -v q
        }
        if ($LASTEXITCODE) { $problems += "The NAS community job's program $(if ($From) { "($out) isn't there" } else { "didn't build" })." }
        elseif (-not $Beta) {
            & ssh.exe -o BatchMode=yes $nas "rm -rf $dir/eqlp-prev && cp -a $dir/eqlp $dir/eqlp-prev"
            if (-not $LASTEXITCODE) { & scp.exe -o BatchMode=yes -q (Get-ChildItem $out -File | ForEach-Object FullName) "${nas}:$dir/eqlp/" }
            if (-not $LASTEXITCODE) { & ssh.exe -o BatchMode=yes $nas "/share/CACHEDEV1_DATA/.qpkg/container-station/bin/docker exec scheduler sh /scripts/eqlp-community.sh" }
            if ($LASTEXITCODE) { $problems += "The NAS community job wasn't updated (the previous build is in $dir/eqlp-prev)." }
        }
    }

    # Check what players get: the channel's feed and installer (and What's new, after a regular release).
    $channel = if ($Beta) { "beta" } else { "win" }
    $feed = Invoke-RestMethod "https://updates.eqlpathfinder.com/releases.$channel.json"
    $live = ($feed.Assets | Where-Object Type -eq "Full" | Sort-Object { [version]($_.Version -replace '-.*', '') }, { if ($_.Version -match '-') { 0 } else { 1 } }, { $_.Version } | Select-Object -Last 1).Version
    if ($live -ne $Version) { $problems += "The $channel update feed offers $live, not $Version." }
    $setup = Join-Path ([IO.Path]::GetTempPath()) "eqlp-ship-setup-$Version.exe"
    $setupName = "EQLPathfinder-$channel-Setup.exe"
    try {
        Invoke-WebRequest "https://updates.eqlpathfinder.com/$setupName" -OutFile $setup -UseBasicParsing
        if ((Get-AuthenticodeSignature $setup).Status -ne "Valid") { $problems += "The downloadable installer ($setupName) isn't validly signed." }
        if ((Get-FileHash $setup).Hash -ne (Get-FileHash (Join-Path $root "releases\$setupName")).Hash) { $problems += "The downloadable installer ($setupName) isn't this build." }
    }
    finally { Remove-Item $setup -ErrorAction SilentlyContinue }
    if (-not $Beta -and (Invoke-WebRequest "https://eqlpathfinder.com/changelog" -UseBasicParsing).Content -notmatch "Latest version: $([regex]::Escape($Version))\.") { $problems += "What's new doesn't show $Version yet." }

    $headline = ($Text -split "`n")[0]
    if ($problems) { Send-Alert "after-$Version" "EQL Pathfinder $Version released, with problems" ($headline + "`n`n" + ($problems -join "`n")) }
    elseif ($Beta) { $null = Send-Ntfy "homelab-updates" "EQL Pathfinder $Version released to the beta" "$headline`nBeta copies install it on their own. Everyone else gets the same code 24 hours from now, unless a bug report, an error spike or a pause holds it." "rocket" }
    else { $null = Send-Ntfy "homelab-updates" "EQL Pathfinder $Version released" "$headline`nPlayers' copies install it on their own; What's new is updated.$Extra" "rocket" }
    Write-Host "Done: $Version$(if ($problems) { " with problems:`n" + ($problems -join "`n") })"
}

# 2. Anything to ship?
# Waits up to 30 minutes for a finish (a throw after that keeps the log).
$lock = Enter-PipelineLock "ship"
try {
    if ((git -C $root branch --show-current) -ne "main") { Send-Alert "branch" "EQL Pathfinder: shipping waits" "The main checkout isn't on main."; return }
    $st = Get-MainChanges $root
    if (-not $st.Ok) {
        Send-Alert "dirty" "EQL Pathfinder: shipping waits" "Couldn't check the main checkout ($($st.Error)): run 'git status' in $root."
        return
    }
    if ($st.Z) {
        Send-Alert "dirty" "EQL Pathfinder: shipping waits" ("The main checkout has uncommitted changes (someone edited there instead of a worktree, or a release stopped half way). Each command discards the change:`n" + ((Format-FileCommands $root $st.Z) -join "`n"))
        return
    }
    if ($Promote) {
        # The rollback (the beta-channel spec): by hand, skips the soak and the gate, runs while paused. A pending beta
        # goes out under its own number; any other build's files go out as the next number above everything shipped.
        $rec = @(Get-ReleaseRecords $root | Where-Object { $_.Version -eq $Promote })
        if (-not $rec) { throw "-Promote ${Promote}: no shipped version has that number (docs\releases\$Promote.md)." }
        $rec = $rec[0]
        $source = if ($rec.From) { $rec.From } else { $rec.Version }
        $dir = Join-Path $root "artifacts\publish-$source"
        if (-not (Test-Path -LiteralPath $dir)) { throw "-Promote ${Promote}: $dir isn't there, so its code can't be packed again." }
        $isPending = @(Get-PendingBetas $root | Where-Object { $_.Version -eq $Promote }).Count -gt 0
        if ($isPending) { $number = $Promote -replace '-.*', ''; $from = $Promote }
        else {
            $cur = [version]([regex]::Match([IO.File]::ReadAllText((Join-Path $root "src\EqlPathfinder.App\EqlPathfinder.App.csproj")), "<Version>([^<]*)</Version>").Groups[1].Value -replace '-.*', '')
            $number = "$($cur.Major).$($cur.Minor).$($cur.Build + 1)"; $from = $source
        }
        Write-Host "Promote: $Promote -> $number to the regular channel, from $dir"
        $passed = @(); $ct = $null
        if ($isPending) {
            $pend = @(Get-PendingBetas $root)
            $passed = @(Get-PassedBetas $pend $Promote)
            $ct = Get-CollectedText (@($passed) + @($pend | Where-Object { $_.Version -eq $Promote }))
            Write-Host "Collects: $(if ($passed) { ($passed.Version -join ', ') } else { 'nothing older' })`n---- notes ----`n$($ct.Text)`n---------------"
            if ($ct.Job -and -not (Test-Path -LiteralPath (Join-Path $root "artifacts\nas-cli-$($ct.JobFrom)"))) { throw "-Promote ${Promote}: the NAS job's program artifacts\nas-cli-$($ct.JobFrom) isn't there." }
        }
        if ($DryRun) { Write-Host "Dry run: nothing changed."; return }
        $extra = if ($isPending) { "`nSent out by hand past a hold: $Promote went to everyone as $number$(if ($passed) { ", with the texts of $($passed.Version -join ', ')" })." } else { "`nRolled back by hand: the same code as $Promote. The NAS community job was left as it is (to roll it back: eqlp-prev on the NAS)." }
        if ($isPending) { Invoke-ShipRelease $number $false $null $ct.Text "promoted from $Promote" $shipped $ct.Job $from $extra $false ($passed.Version -join ",") $ct.JobFrom }
        else { Invoke-ShipRelease $number $false $null $rec.Body "promoted from $Promote" $shipped $false $from $extra $true }
        return
    }
    $notes = @(Get-PendingNotes $root)
    $pending = @(Get-PendingBetas $root)
    if (-not $notes -and -not $pending) { Write-Host "Nothing waiting in docs\releases\next."; return }
    if ($lapsed -and -not $DryRun) { Write-Host "Not shipping until the logins above are fixed."; return }

    # A hotfix ships main as it is, at once, to the regular feed only (beta copies read both and take the newer). The
    # betas still waiting are in main already: their texts go with it, oldest first, and none is promoted after it.
    if ($notes.Hotfix -contains $true) {
        $cur = [version]([regex]::Match([IO.File]::ReadAllText((Join-Path $root "src\EqlPathfinder.App\EqlPathfinder.App.csproj")), "<Version>([^<]*)</Version>").Groups[1].Value -replace '-.*', '')
        $number = if ($notes.Major -contains $true) { "$($cur.Major + 1).0.0" } elseif ($notes.Minor -contains $true) { "$($cur.Major).$($cur.Minor + 1).0" } else { "$($cur.Major).$($cur.Minor).$($cur.Build + 1)" }
        $text = (Join-ReleaseTexts (@(Format-ReleaseText $notes) + @($pending | ForEach-Object Body))).Text
        $titles = ($notes | ForEach-Object Title) -join "; "
        $carried = @($pending | ForEach-Object Version)
        $extra = "`nA hotfix: it went to everyone at once$(if ($carried) { ", with the betas still waiting ($($carried -join ', ')), which are not promoted after it" })."
        Write-Host "Hotfix: version $number to the regular channel at once$(if ($carried) { ", carrying $($carried -join ', ')" })"
        Write-Host "---- notes ----`n$text`n---------------"
        if ($DryRun) { Write-Host "Dry run: nothing changed."; return }
        Invoke-ShipRelease $number $false $notes $text $titles $shipped (($notes.Job -contains $true) -or ($pending.Job -contains $true)) "" $extra
        return
    }

    # Promotion (docs\specs\collected-releases.md): at most one release to everyone a day, at the first run in the window
    # (Decision 1). It is the newest beta that has had its 24 hours and that the gate lets through, with its own files
    # and code, and the texts of every beta it passes. The gate reads production only then: a new bug report from any beta
    # not released yet holds the day's release; an error spike holds that beta and every later one, so the newest below it
    # goes; with production unreadable nothing goes (Decisions 3 and 4). A hold alerts once a day, and says why, never the text.
    $runStart = [datetime]::Parse($shipped, [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::RoundtripKind)
    $windowHour = if ("$env:EQLP_SHIP_WINDOW_HOUR" -match '^\d{1,2}$' -and [int]$env:EQLP_SHIP_WINDOW_HOUR -lt 24) { [int]$env:EQLP_SHIP_WINDOW_HOUR } else { 14 }
    $windowHours = if ("$env:EQLP_SHIP_WINDOW_HOURS" -match '^\d{1,2}$' -and [int]$env:EQLP_SHIP_WINDOW_HOURS -in 1..24) { [int]$env:EQLP_SHIP_WINDOW_HOURS } else { 8 }
    $soaked = @(Get-SoakedBetas $pending $runStart)
    $holdAlert = { param([string]$Kind, [string]$Title, [string]$Message) if ($DryRun) { Write-Host "Held: $Title - $Message" } else { Send-Alert $Kind $Title $Message } }
    $toPromote = $null; $copies = 0; $passed = @(); $collected = $null
    if ($soaked) {
        $head = $soaked[0]
        $stableShipped = @(Get-ReleaseRecords $root | Where-Object { $_.Channel -eq "stable" } | ForEach-Object Shipped)
        if (-not (Test-ShipWindowOpen $runStart $stableShipped $windowHour $windowHours)) {
            Write-Host "$($soaked.Version -join ', ') wait for the next window ($windowHour`:00 UTC, $windowHours hours, one release to everyone a day)."
        }
        else {
            $signals = @{}; $reports = @()
            try {
                foreach ($b in $pending) {
                    $ids = @((Get-BetaSignals $b.Version -ReportsOnly).Reports | Where-Object { $_ })
                    if ($ids) { $reports += "report $($ids -join ', ') on $($b.Version)" }
                }
                if (-not $reports) {
                    foreach ($b in $soaked) {
                        $signals[$b.Version] = Get-BetaSignals $b.Version
                        if ($signals[$b.Version].ErrorSpike) { break }
                    }
                }
            }
            catch {
                & $holdAlert "gate-unreadable" "EQL Pathfinder: promotions wait, the reports couldn't be read" "Held for that reason: $($soaked.Version -join ', '). They go out once the reports can be read again. $($_.Exception.Message)"
                $reports = $null
            }
            if ($null -eq $reports) { }
            elseif ($reports) { & $holdAlert "hold-$($head.Version)" "EQL Pathfinder $($head.Version) held: a new bug report" "$($pending.Version -join ', ') wait for triage: $($reports -join '; '). They go out at the next run after each report's status is no longer new." }
            else {
                $collected = Get-CollectedRelease $pending $runStart $signals
                if (-not $collected.Candidate) { & $holdAlert "hold-$($collected.Blocked.Version)" "EQL Pathfinder $($collected.Blocked.Version) held: an error spike" "$($collected.Spike) in $($collected.Blocked.Version). It and every later beta wait." }
                else {
                    $toPromote = $collected.Candidate; $passed = @($collected.Passes); $copies = $collected.Copies
                    if ($collected.Blocked) { & $holdAlert "hold-$($collected.Blocked.Version)" "EQL Pathfinder $($collected.Blocked.Version) held: an error spike" "$($collected.Spike) in $($collected.Blocked.Version). It and every later beta wait; $($toPromote.Version) goes out today without them." }
                }
            }
        }
    }
    $promoteFailed = $null
    if ($toPromote) {
        $number = $toPromote.Version -replace '-.*', ''
        $ct = Get-CollectedText (@($passed) + @($toPromote))
        $dir = Join-Path $root "artifacts\publish-$($toPromote.Version)"
        $nasDir = if ($ct.Job) { Join-Path $root "artifacts\nas-cli-$($ct.JobFrom)" } else { "" }
        $extra = "`nThe same code as $($toPromote.Version), which $copies beta cop$(if ($copies -eq 1) { 'y' } else { 'ies' }) ran for 24 hours."
        if ($passed) { $extra += "`nIt collects $($passed.Version -join ', '): their texts are in What's new." }
        if ($collected.Blocked) { $extra += "`n$($collected.Blocked.Version) and later wait: $($collected.Spike)." }
        Write-Host "Promotion: $($toPromote.Version) -> $number to the regular channel ($copies beta cop$(if ($copies -eq 1) { 'y' } else { 'ies' }) ran it); passes $(if ($passed) { $passed.Version -join ', ' } else { 'no other beta' })$(if ($ct.Job) { '; NAS job from ' + $nasDir })"
        Write-Host "---- notes ----`n$($ct.Text)`n---------------"
        if (-not (Test-Path -LiteralPath $dir) -or ($ct.Job -and -not (Test-Path -LiteralPath $nasDir))) {
            $gone = if (-not (Test-Path -LiteralPath $dir)) { $dir } else { $nasDir }
            & $holdAlert "hold-$($toPromote.Version)" "EQL Pathfinder $($toPromote.Version) can't go to everyone: its files are gone" "$gone isn't there, so $number can't be packed from the beta's own build. Nothing was changed."
        }
        elseif (-not $DryRun) {
            try { Invoke-ShipRelease $number $false $null $ct.Text "promoted from $($toPromote.Version)" $shipped $ct.Job $toPromote.Version $extra $false ($passed.Version -join ",") $ct.JobFrom }
            catch { $promoteFailed = $_ }
        }
    }
    if ($promoteFailed -and -not $notes) { throw $promoteFailed }
    if (-not $notes) { if (-not $toPromote) { Write-Host "No note is waiting, and no beta is ready for everyone." }; return }

    # The .csproj holds the highest version shipped on either channel (a beta's too): the next number is its
    # number + 1, and the hourly release goes to the beta channel as <next>-beta.1 (docs\specs\beta-channel.md).
    $proj = Join-Path $root "src\EqlPathfinder.App\EqlPathfinder.App.csproj"
    $current = [regex]::Match([IO.File]::ReadAllText($proj), "<Version>([^<]*)</Version>").Groups[1].Value
    $v = [version]($current -replace '-.*', '')
    $number = if ($notes.Major -contains $true) { "$($v.Major + 1).0.0" } elseif ($notes.Minor -contains $true) { "$($v.Major).$($v.Minor + 1).0" } else { "$($v.Major).$($v.Minor).$($v.Build + 1)" }
    $version = "$number-beta.1"

    $titles = ($notes | ForEach-Object Title) -join "; "
    $text = Format-ReleaseText $notes
    Write-Host "Beta: version $current -> $version, to the beta channel only ($($notes.Count) note(s): $titles)$(if ($notes.Job -contains $true) { '; NAS job at the promotion' })"
    Write-Host "---- notes ----`n$text`n---------------"
    if ($DryRun) { Write-Host "Dry run: nothing changed."; return }

    Invoke-ShipRelease $version $true $notes $text $titles $shipped ($notes.Job -contains $true)
    if ($promoteFailed) { throw $promoteFailed }
}
finally { Exit-PipelineLock $lock }
