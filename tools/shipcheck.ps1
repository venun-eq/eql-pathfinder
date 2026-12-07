<#
.SYNOPSIS
  ship.ps1 and release.ps1 on a throwaway repository, with one step made to fail: what a failed release leaves behind
  and what it says. tools\check.ps1 runs it. Nothing is built for players, signed, published or sent: the real
  scripts run on a copy of themselves, and the copy of pipeline-common.ps1 swaps the logins, the build steps after
  the tests, the upload and the ntfy alert for stand-ins (Add-StandIns, below). The main checkout is never touched.

.EXAMPLE
  .\tools\shipcheck.ps1                      # every case
  .\tools\shipcheck.ps1 -Only lock,held      # the cases whose names start with these

.DESCRIPTION
  Each case makes a repository in %TEMP% shaped like this one (the app's .csproj with a <Version>, a waiting release
  note, tools\ with ship.ps1, release.ps1 and pipeline-common.ps1 copied from here), runs ship.ps1 the way the hourly
  task does (powershell.exe 5.1, -Scheduled, so its output goes to cmd.exe's redirected log) or from this console,
  and compares the checkout after the run with the checkout before it, file by file, by content.
  The tests' step is a real dotnet test of a one-test project that fails with a reason of its own, so the log can
  be read for that reason. Exits 1 when any case fails.
#>
param([string]$Only)
$names = @($Only -split "," | Where-Object { $_ })
$ErrorActionPreference = "Stop"
$here = $PSScriptRoot
$reason = "the sample's own reason: 7 is not 8"
$proj = "src/EqlPathfinder.App/EqlPathfinder.App.csproj"

# The stand-ins, appended to the throwaway's copy of pipeline-common.ps1 (which ship.ps1 dot-sources, and release.ps1
# runs inside): functions come before programs in PowerShell, so these answer for az, npx, ssh, dotnet, vpk and
# Send-Ntfy. EQLP_SHIPCHECK_FAIL picks the step that fails.
$standIns = @'

# ---- tools\shipcheck.ps1's stand-ins: nothing leaves this PC ----
# A login named in EQLP_SHIPCHECK_HANG never answers, as ssh didn't on 11-30: a real child process that sleeps an
# hour, its pid added to hung.pid so shipcheck can end it. "az-lapsed" makes the Azure login fail at once, "az-missing" makes az not exist (no exit code at all).
function Wait-StandInHang([string]$Name) {
    if (",$env:EQLP_SHIPCHECK_HANG," -notlike "*,$Name,*") { return $false }
    & powershell.exe -NoProfile -Command "Add-Content -LiteralPath '$env:EQLP_SHIPCHECK_BASE\hung.pid' -Value `$PID; Start-Sleep -Seconds 3600"
    $true
}
function az { if (Wait-StandInHang "az") { return }; if ($env:EQLP_SHIPCHECK_FAIL -eq "az-missing") { & eqlp-no-such-tool-az; return }; $global:LASTEXITCODE = $(if ($env:EQLP_SHIPCHECK_FAIL -eq "az-lapsed") { 1 } else { 0 }) }
function npx.cmd { if (Wait-StandInHang "npx") { return }; $global:LASTEXITCODE = 0 }
function ssh.exe { if (Wait-StandInHang "ssh") { return }; Add-Content -LiteralPath "$env:EQLP_SHIPCHECK_BASE\nas.txt" -Value "ssh $args"; $global:LASTEXITCODE = 0 }
# The NAS job's copy: recorded beside ssh's commands in nas.txt, so a case can see the job deployed.
function scp.exe { Add-Content -LiteralPath "$env:EQLP_SHIPCHECK_BASE\nas.txt" -Value "scp $args"; $global:LASTEXITCODE = 0 }
function Send-Ntfy([string]$Topic, [string]$Title, [string]$Message, [string]$Tags = "") {
    [IO.File]::AppendAllText($env:EQLP_SHIPCHECK_ALERTS, "[$Topic] $Title`n$Message`n----`n"); $true
}
# vpk rewrites the json and Setup.exe in releases\ in place and adds the new version's package; a failing pack
# leaves a partial file behind. Get-AuthenticodeSignature answers NotSigned for "sign", Valid otherwise.
# Each channel has its own feed (releases.<channel>.json, listing every version packed into it) and installer, and a
# package carries the code of the build it was packed from (code.txt, which the dotnet publish stand-in copies).
function vpk {
    $out = $args[[array]::IndexOf($args, "--outputDir") + 1]
    $ver = $args[[array]::IndexOf($args, "--packVersion") + 1]
    $i = [array]::IndexOf($args, "--channel"); $ch = if ($i -ge 0) { $args[$i + 1] } else { "win" }
    $i = [array]::IndexOf($args, "--packDir"); $built = if ($i -ge 0) { Join-Path $args[$i + 1] "code.txt" } else { "" }
    $code = if ($built -and (Test-Path -LiteralPath $built)) { [IO.File]::ReadAllText($built).Trim() } else { "" }
    if ($env:EQLP_SHIPCHECK_FAIL -eq "pack") { [IO.File]::WriteAllText((Join-Path $out "EQLPathfinder-$ver-$ch-full.nupkg"), "partial"); $global:LASTEXITCODE = 1; return }
    [IO.File]::WriteAllText((Join-Path $out "EQLPathfinder-$ver-$ch-full.nupkg"), "package $ver code $code")
    $feed = Join-Path $out "releases.$ch.json"
    $assets = @()
    try { $assets = @((Get-Content -LiteralPath $feed -Raw -ErrorAction Stop | ConvertFrom-Json).Assets) } catch { }
    # The release's text, as Velopack puts it in the feed: the app's What's new shows the target's (Updates.cs).
    $i = [array]::IndexOf($args, "--releaseNotes"); $notes = if ($i -ge 0 -and (Test-Path -LiteralPath $args[$i + 1])) { [IO.File]::ReadAllText($args[$i + 1]) } else { "" }
    $assets += [pscustomobject]@{ PackageId = "EQLPathfinder"; Version = $ver; Type = "Full"; FileName = "EQLPathfinder-$ver-$ch-full.nupkg"; NotesMarkdown = $notes }
    [IO.File]::WriteAllText($feed, (ConvertTo-Json @{ Assets = @($assets) } -Depth 4))
    [IO.File]::WriteAllText((Join-Path $out "EQLPathfinder-$ch-Setup.exe"), "installer $ver code $code")
    $global:LASTEXITCODE = 0
}
function npm.cmd { $global:LASTEXITCODE = 0 }
# The live feed and the website are what the throwaway's releases\ and docs\releases hold (publish.ps1's stand-in
# "uploads" by doing nothing): the feed's json, the installer, and What's new's "Latest version" from the newest
# regular note, as the website builds it.
function Invoke-RestMethod([string]$Uri) {
    Get-Content -LiteralPath (Join-Path $env:EQLP_SHIPCHECK_BASE "repo\releases\$($Uri.Split('/')[-1])") -Raw | ConvertFrom-Json
}
function Invoke-WebRequest([string]$Uri, [string]$OutFile, [switch]$UseBasicParsing) {
    $repo = Join-Path $env:EQLP_SHIPCHECK_BASE "repo"
    if ($OutFile) { Copy-Item -LiteralPath (Join-Path $repo "releases\$($Uri.Split('/')[-1])") $OutFile -Force; return }
    $latest = Get-ChildItem (Join-Path $repo "docs\releases") -Filter *.md | Where-Object { [IO.File]::ReadAllText($_.FullName) -match 'channel:\s*stable' } |
        ForEach-Object BaseName | Sort-Object { [version]$_ } | Select-Object -Last 1
    [pscustomobject]@{ Content = "Latest version: $latest." }
}
# The clock the soak is measured by (docs\specs\beta-channel.md): EQLP_SHIPCHECK_NOW when a case sets it.
function Get-ShipTime { if ($env:EQLP_SHIPCHECK_NOW) { [datetime]::Parse($env:EQLP_SHIPCHECK_NOW, [Globalization.CultureInfo]::InvariantCulture) } else { Get-Date } }
# What the promotion's gate reads from production for one beta build: its new bug reports, an error spike (why, or
# empty) and how many beta copies ran it. EQLP_SHIPCHECK_SIGNALS names a json file of version -> those; "unreadable"
# as its whole text stands for production not answering.
function Get-BetaSignals([string]$Version, [switch]$ReportsOnly) {
    $none = [pscustomobject]@{ Reports = @(); ErrorSpike = ""; Copies = 0 }
    $file = $env:EQLP_SHIPCHECK_SIGNALS
    if (-not $file -or -not (Test-Path -LiteralPath $file)) { return $none }
    $text = [IO.File]::ReadAllText($file)
    if ($text.Trim() -eq "unreadable") { throw "The reports couldn't be read (stand-in)." }
    $s = ($text | ConvertFrom-Json).$Version
    if (-not $s) { return $none }
    [pscustomobject]@{ Reports = @($s.Reports | Where-Object { $_ }); ErrorSpike = "$($s.ErrorSpike)"; Copies = [int]$s.Copies }
}
function Get-AuthenticodeSignature([string]$FilePath) {
    if ($env:EQLP_SHIPCHECK_FAIL -eq "signheld") {
        # A scanner or an open handle holds the installer as the signature fails: the copy-back can't replace it.
        $ready = Join-Path $env:EQLP_SHIPCHECK_BASE "busy.ready"
        Start-Process powershell.exe -WindowStyle Hidden -ArgumentList "-NoProfile", "-ExecutionPolicy", "Bypass",
            "-File", "`"$env:EQLP_SHIPCHECK_BASE\busy.ps1`"", "signheld", "`"$FilePath`""
        while (-not (Test-Path $ready)) { Start-Sleep -Milliseconds 50 }
    }
    [pscustomobject]@{ Status = $(if ($env:EQLP_SHIPCHECK_FAIL -in "sign", "signheld") { "NotSigned" } else { "Valid" }); SignerCertificate = [pscustomobject]@{ Subject = "CN=stand-in" } }
}
function dotnet {
    $fail = $env:EQLP_SHIPCHECK_FAIL
    if ($args[0] -eq "test" -and $fail -eq "test") {
        & (Get-Command dotnet -CommandType Application | Select-Object -First 1).Source @args
        return
    }
    if ($args[0] -eq "test" -and $fail -in "lock", "held") {
        # Another process has the main checkout busy as the step fails: a git command holding .git\index.lock for
        # two seconds (a session's or an editor's git status), or a program holding the .csproj open for longer
        # than any restore waits.
        $ready = Join-Path $env:EQLP_SHIPCHECK_BASE "busy.ready"
        Start-Process powershell.exe -WindowStyle Hidden -ArgumentList "-NoProfile", "-ExecutionPolicy", "Bypass",
            "-File", "`"$env:EQLP_SHIPCHECK_BASE\busy.ps1`"", $fail
        while (-not (Test-Path $ready)) { Start-Sleep -Milliseconds 50 }
        Write-Host "Failed!  - Failed:     1, Passed:     0 (stand-in)"
        $global:LASTEXITCODE = 1
        return
    }
    if ($args[0] -eq "publish") {
        # The build carries the code.txt beside the project it was built from: which commit's code a package holds.
        $o = [array]::IndexOf($args, "-o")
        if ($o -ge 0) {
            New-Item -ItemType Directory -Force $args[$o + 1] | Out-Null
            $src = Join-Path (Split-Path $args[1] -Parent) "code.txt"
            if (Test-Path -LiteralPath $src) { Copy-Item -LiteralPath $src (Join-Path $args[$o + 1] "code.txt") -Force }
        }
    }
    $global:LASTEXITCODE = 0
}
'@

# Holds the main checkout busy for the "lock" and "held" cases. Writes its pid, then busy.ready once it holds it.
$busy = @'
param([string]$What, [string]$File)
$base = Split-Path $PSCommandPath -Parent
Set-Content (Join-Path $base "busy.pid") $PID
if ($What -eq "lock") {
    $lock = Join-Path $base "repo\.git\index.lock"
    Set-Content $lock ""
    Set-Content (Join-Path $base "busy.ready") 1
    Start-Sleep -Seconds 2
    Remove-Item $lock
}
elseif ($What -eq "pipelock") {
    # A finish holding the pipeline lock for $File seconds, the way Enter-PipelineLock holds it.
    $fs = [IO.FileStream]::new((Join-Path $base "repo\.git\eqlp-pipeline.lock"), [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::ReadWrite,
        [IO.FileShare]::None, 4096, [IO.FileOptions]::DeleteOnClose)
    Set-Content (Join-Path $base "busy.ready") 1
    Start-Sleep -Seconds ([int]$File)
    $fs.Dispose()
}
elseif ($What -eq "signheld") {
    $fs = [IO.File]::Open($File, "Open", "Read", "Read")
    Set-Content (Join-Path $base "busy.ready") 1
    Start-Sleep -Seconds 120
    $fs.Dispose()
}
else {
    $fs = [IO.File]::Open((Join-Path $base "repo\src\EqlPathfinder.App\EqlPathfinder.App.csproj"), "Open", "Read", "Read")
    Set-Content (Join-Path $base "busy.ready") 1
    Start-Sleep -Seconds 120
    $fs.Dispose()
}
'@

# An ssh.exe that never answers, for the ntfy-hang case: adds its pid to hung.pid, then sleeps an hour.
$fakeSsh = @'
public static class FakeSsh {
    public static void Main() {
        System.IO.File.AppendAllText(System.IO.Path.Combine(System.Environment.GetEnvironmentVariable("EQLP_SHIPCHECK_BASE"), "hung.pid"),
            System.Diagnostics.Process.GetCurrentProcess().Id + "\r\n");
        System.Threading.Thread.Sleep(3600000);
    }
}
'@

# git.exe with its stderr dropped, without Windows PowerShell 5.1 turning a line-ending warning into a terminating error.
function Invoke-Git { $eap = $ErrorActionPreference; $ErrorActionPreference = "Continue"; try { & git.exe @args 2>$null } finally { $ErrorActionPreference = $eap } }

function Write-Text([string]$Path, [string]$Text) {
    New-Item -ItemType Directory -Force (Split-Path $Path -Parent) | Out-Null
    [IO.File]::WriteAllText($Path, $Text)
}

function New-Throwaway([string]$Case) {
    $base = Join-Path ([IO.Path]::GetTempPath()) "eqlp-shipcheck-$Case-$(Get-Random)"
    $repo = Join-Path $base "repo"
    New-Item -ItemType Directory -Force $repo, (Join-Path $base "appdata\EQLPathfinder-dev"), (Join-Path $base "localappdata") | Out-Null
    Set-Content (Join-Path $base "appdata\EQLPathfinder-dev\r2.xml") "stand-in"
    Write-Text (Join-Path $base "busy.ps1") $busy
    Copy-Item (Join-Path $here "..\.gitignore") (Join-Path $repo ".gitignore")
    foreach ($f in "ship.ps1", "release.ps1", "pipeline-common.ps1", "feed.json") { Write-Text (Join-Path $repo "tools\$f") ([IO.File]::ReadAllText((Join-Path $here $f))) }
    # This PC's private settings (docs\specs\private-settings.md): the example's names, each with a stand-in value.
    $example = Join-Path $here "private.example.env"
    if (Test-Path $example) {
        Write-Text (Join-Path $repo "tools\private.example.env") ([IO.File]::ReadAllText($example))
        $n = 0
        $settings = @(Get-Content $example | Where-Object { $_ -match '^[A-Z][A-Z0-9_]*=' } | ForEach-Object { $n++; "$(($_ -split '=')[0])=stand-in-$n" })
        Write-Text (Join-Path $base "appdata\EQLPathfinder-dev\private.env") (($settings -join "`r`n") + "`r`n")
    }
    [IO.File]::AppendAllText((Join-Path $repo "tools\pipeline-common.ps1"), $standIns)
    Write-Text (Join-Path $repo "tools\publish.ps1") "if (`$env:EQLP_SHIPCHECK_FAIL -eq 'upload') { throw 'The upload failed (stand-in).' }`r`nWrite-Host 'Published (stand-in).'`r`n"
    Write-Text (Join-Path $repo "tools\signing.json") "{}`r`n"
    Write-Text (Join-Path $repo "src\EqlPathfinder.App\code.txt") "first`r`n"
    Write-Text (Join-Path $repo "releases\EQLPathfinder-0.1.0-win-full.nupkg") "package 0.1.0 code first"
    Write-Text (Join-Path $repo "releases\releases.win.json") '{ "Assets": [ { "PackageId": "EQLPathfinder", "Version": "0.1.0", "Type": "Full", "FileName": "EQLPathfinder-0.1.0-win-full.nupkg" } ] }'
    Write-Text (Join-Path $repo "releases\EQLPathfinder-win-Setup.exe") "installer 0.1.0"
    Write-Text (Join-Path $repo "site\README.md") "The website.`r`n"
    Write-Text (Join-Path $repo $proj) "<Project Sdk=`"Microsoft.NET.Sdk`">`r`n  <PropertyGroup>`r`n    <Version>0.1.0</Version>`r`n  </PropertyGroup>`r`n</Project>`r`n"
    Write-Text (Join-Path $repo "docs\releases\0.1.0.md") "---`nversion: 0.1.0`ndate: 2026-01-01`nchannel: stable`n---`nThe first release.`n"
    Write-Text (Join-Path $repo "docs\releases\next\sample.md") "---`ntitle: A sample change`nreread: false`njob: false`nbump: patch`n---`nA sample change, for players.`n"
    Write-Text (Join-Path $repo "tests\EqlPathfinder.Engine.Tests\EqlPathfinder.Engine.Tests.csproj") @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net10.0</TargetFramework><IsPackable>false</IsPackable></PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.14.1" />
    <PackageReference Include="xunit" Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.4" />
  </ItemGroup>
</Project>
"@
    Write-Text (Join-Path $repo "tests\EqlPathfinder.Engine.Tests\SampleTests.cs") "public class SampleTests`r`n{`r`n    [Xunit.Fact] public void TheSampleFails() => Xunit.Assert.Fail(`"$reason`");`r`n    [Xunit.Fact] public void TheSamplePasses() { }`r`n}`r`n"
    Invoke-Git -C $repo init -q -b main
    Invoke-Git -C $repo config core.autocrlf true
    Invoke-Git -C $repo config user.name shipcheck
    Invoke-Git -C $repo config user.email shipcheck@localhost
    Invoke-Git -C $repo config commit.gpgsign false
    Invoke-Git -C $repo add -A
    Invoke-Git -C $repo -c user.name=shipcheck -c user.email=shipcheck@localhost commit -q -m "The throwaway's first commit"
    if ($LASTEXITCODE) { throw "Couldn't make the throwaway repository in $repo." }
    [pscustomobject]@{ Base = $base; Repo = $repo; Alerts = (Join-Path $base "alerts.txt") }
}

# Everything ship.ps1's own "uncommitted changes" check looks at, by content rather than by git's file times: HEAD,
# the index, and every file that isn't ignored.
function Get-Checkout([string]$Repo) {
    $files = @(Invoke-Git -C $Repo ls-files -co --exclude-standard) | Sort-Object -Unique
    $state = [ordered]@{ "(HEAD)" = (Invoke-Git -C $Repo rev-parse HEAD); "(index)" = ((Invoke-Git -C $Repo ls-files -s) -join "`n") }
    foreach ($f in $files) {
        $p = Join-Path $Repo $f
        $state[$f] = if (Test-Path -LiteralPath $p) { (Get-FileHash -LiteralPath $p).Hash } else { "(missing)" }
    }
    $state
}
# releases\ is ignored by git, so it's compared on its own: every name and every file's hash.
function Get-Releases([string]$Repo) {
    $state = [ordered]@{}
    $dir = Join-Path $Repo "releases"
    foreach ($f in Get-ChildItem $dir -Recurse -File | Sort-Object FullName) { $state[$f.FullName.Substring($dir.Length)] = (Get-FileHash -LiteralPath $f.FullName).Hash }
    $state
}
function Compare-Checkout($Before, $After) {
    @(@($Before.Keys) + @($After.Keys) | Sort-Object -Unique | Where-Object { $Before[$_] -ne $After[$_] })
}

# $Env adds settings for this run (EQLP_SHIPCHECK_HANG, EQLP_SHIP_LOGIN_SECONDS). A run still going after
# $LimitSeconds is ended with its whole process tree, and TimedOut says so.
function Invoke-Ship($T, [string]$Fail, [switch]$Scheduled, [hashtable]$Env = @{}, [int]$LimitSeconds = 900, [string]$Now = "", [string]$Signals = "", [string[]]$Arguments = @()) {
    $envs = @{ APPDATA = "$($T.Base)\appdata"; LOCALAPPDATA = "$($T.Base)\localappdata"; EQLP_SHIPCHECK_FAIL = $Fail
        EQLP_SHIPCHECK_ALERTS = $T.Alerts; EQLP_SHIPCHECK_BASE = $T.Base; EQLP_SHIP_CHILD = $null
        EQLP_SHIPCHECK_HANG = $null; EQLP_SHIP_LOGIN_SECONDS = $null
        # Decision 1: the window opens at $t0's UTC hour, so hours 24 and 48 open one and the cases keep their hours.
        EQLP_SHIP_WINDOW_HOUR = $(if ($t0) { "$($t0.ToUniversalTime().Hour)" } else { $null }); EQLP_SHIP_WINDOW_HOURS = $null
        EQLP_SHIPCHECK_NOW = $(if ($Now) { $Now } else { $null }); EQLP_SHIPCHECK_SIGNALS = $(if ($Signals) { $Signals } else { $null }) }
    foreach ($k in $Env.Keys) { $envs[$k] = $Env[$k] }
    # The throwaway's private.env is all the ship may know. With no file the environment counts, so a shell that had
    # loaded this PC's real settings (tools\private.ps1) would hand the "private-missing" case a login and let it pass
    # or fail for the wrong reason: every name of the example starts cleared, and comes back afterwards.
    $example = Join-Path $here "private.example.env"
    if (Test-Path $example) {
        foreach ($line in Get-Content $example) {
            $kv = [regex]::Match($line, '^\s*([A-Z][A-Z0-9_]*)\s*=')
            if ($kv.Success) { $envs[$kv.Groups[1].Value] = $null }
        }
    }
    $saved = @{}
    foreach ($k in $envs.Keys) { $saved[$k] = [Environment]::GetEnvironmentVariable($k); [Environment]::SetEnvironmentVariable($k, $envs[$k]) }
    try {
        $a = @("-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "`"$(Join-Path $T.Repo 'tools\ship.ps1')`"")
        if ($Scheduled) { $a += "-Scheduled" }
        $a += $Arguments
        $ship = Start-Process powershell.exe -ArgumentList $a -NoNewWindow -PassThru
        $null = $ship.Handle   # keeps the exit code readable after the process ends
        $timedOut = -not $ship.WaitForExit($LimitSeconds * 1000)
        if ($timedOut) { & taskkill.exe /T /F /PID $ship.Id 2>&1 | Out-Null; $null = $ship.WaitForExit(10000) }
    }
    finally { foreach ($k in $saved.Keys) { [Environment]::SetEnvironmentVariable($k, $saved[$k]) } }
    $log = Get-ChildItem (Join-Path $T.Repo "artifacts\ship-logs") -Filter "ship-*.log" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -Last 1
    [pscustomobject]@{
        TimedOut = $timedOut
        Code = $ship.ExitCode
        Log = $(if ($log) { [IO.File]::ReadAllText($log.FullName) } else { "" })
        Alerts = $(if (Test-Path $T.Alerts) { [IO.File]::ReadAllText($T.Alerts) } else { "" })
    }
}

function Stop-Busy($T) {
    $pidFile = Join-Path $T.Base "busy.pid"
    if (Test-Path $pidFile) { Stop-Process -Id ([int](Get-Content $pidFile)) -ErrorAction SilentlyContinue; Start-Sleep -Milliseconds 300 }
    foreach ($p in Get-HungPids $T) { Stop-Process -Id $p -Force -ErrorAction SilentlyContinue }
    Remove-Item (Join-Path $T.Repo ".git\index.lock") -ErrorAction SilentlyContinue
}

# The stand-ins that never answered (hung.pid), and which of them are still running.
function Get-HungPids($T) {
    $f = Join-Path $T.Base "hung.pid"
    if (Test-Path $f) { @(Get-Content $f | Where-Object { $_ -match '^\d+$' } | ForEach-Object { [int]$_ }) } else { @() }
}
# A stand-in ended by taskkill is still listed for a few milliseconds after taskkill returns, longer under load, and ship
# waits only for the cmd.exe it started: each is given up to 15 s to be gone before it counts as still running. One that
# outlives that was never ended (it sleeps an hour).
function Get-StillHung($T) {
    $until = (Get-Date).AddSeconds(15)
    @(Get-HungPids $T | Where-Object {
        $p = Get-Process -Id $_ -ErrorAction SilentlyContinue
        if (-not $p) { return $false }
        -not $p.WaitForExit([int][Math]::Max(0, ($until - (Get-Date)).TotalMilliseconds))
    })
}

# Another process holds something for a while: busy.ps1 in the given mode, started and held before this returns.
function Start-Busy($T, [string]$What, [string]$Arg) {
    $ready = Join-Path $T.Base "busy.ready"
    Remove-Item $ready -ErrorAction SilentlyContinue
    Start-Process powershell.exe -WindowStyle Hidden -ArgumentList "-NoProfile", "-ExecutionPolicy", "Bypass",
        "-File", "`"$($T.Base)\busy.ps1`"", $What, $Arg
    $until = (Get-Date).AddSeconds(30)
    while (-not (Test-Path $ready)) { if ((Get-Date) -gt $until) { throw "busy.ps1 $What didn't start." }; Start-Sleep -Milliseconds 50 }
}

# A note that has waited since $HoursAgo: what ship.ps1 reads as its arrival on main (finish's fast-forward writes it).
function Set-NoteAge($T, [double]$HoursAgo) {
    (Get-Item (Join-Path $T.Repo "docs\releases\next\sample.md")).LastWriteTime = (Get-Date).AddHours(-$HoursAgo)
}

# The Azure login has failed and its alert already went out this hour: the once-a-day rule keeps this run quiet.
function Set-LoginsAlertedNow($T) {
    Write-Text (Join-Path $T.Repo ".git\eqlp-ship-state.json") (@{ logins = (Get-Date -Format o) } | ConvertTo-Json)
}

# A failed release: the checkout afterwards is the checkout before, file by file.
function Test-LeavesMainAsItWas([string]$Fail, [switch]$Scheduled, [switch]$ReleasesBack, [switch]$ReleasesStay) {
    $t = New-Throwaway $Fail
    try {
        $before = Get-Checkout $t.Repo
        $relBefore = Get-Releases $t.Repo
        $run = Invoke-Ship $t $Fail -Scheduled:$Scheduled
        Stop-Busy $t
        if ($run.Alerts -notmatch "FAILED") { return "the release didn't fail as the case meant it to. Alerts:`n$($run.Alerts)`nLog:`n$($run.Log)" }
        $changed = Compare-Checkout $before (Get-Checkout $t.Repo)
        if ($changed) { return "main isn't as it was; changed: $($changed -join ', ')`n$(Invoke-Git -C $t.Repo status --porcelain)" }
        $relChanged = Compare-Checkout $relBefore (Get-Releases $t.Repo)
        if ($ReleasesBack -and $relChanged) { return "releases\ isn't as it was; changed: $($relChanged -join ', ')`nLog:`n$($run.Log)" }
        if ($ReleasesStay -and -not $relChanged) { return "releases\ was put back, though the upload may have started" }
    }
    finally { Stop-Busy $t; Remove-Item -Recurse -Force $t.Base -ErrorAction SilentlyContinue }
}

$cases = [ordered]@{
    "tests-fail-scheduled: a release whose tests fail leaves main as it was, run as the hourly task runs it" = {
        Test-LeavesMainAsItWas "test" -Scheduled }
    "tests-fail-console: a release whose tests fail leaves main as it was, run from a console" = {
        Test-LeavesMainAsItWas "test" }
    "pack-fails: a release whose packing fails leaves main as it was" = {
        Test-LeavesMainAsItWas "pack" -Scheduled -ReleasesBack }
    "sign-fails: a release whose installer isn't validly signed leaves main and releases\ as they were" = {
        Test-LeavesMainAsItWas "sign" -Scheduled -ReleasesBack }
    "sign-held: when releases\ can't be put back, the FAILED alert names the file and where the copy is" = {
        $t = New-Throwaway "signheld"
        try {
            $run = Invoke-Ship $t "signheld" -Scheduled
            Stop-Busy $t
            $failed = ($run.Alerts -split "----`n" | Where-Object { $_ -match "FAILED" }) -join ""
            if (-not $failed) { return "no FAILED alert. Alerts:`n$($run.Alerts)`nLog:`n$($run.Log)" }
            if ($failed -notmatch "EQLPathfinder-(win|beta)-Setup\.exe") { return "the FAILED alert doesn't name the installer that wasn't put back:`n$failed" }
            if ($failed -notmatch "releases-before-") { return "the FAILED alert doesn't say where the copy is:`n$failed" }
            if ($run.Log -match "put back as it was") { return "the log says releases\ was put back, and it wasn't:`n$($run.Log)" }
        }
        finally { Stop-Busy $t; Remove-Item -Recurse -Force $t.Base -ErrorAction SilentlyContinue }
    }
    "upload-fails: a release whose upload fails leaves main as it was, its What's new page too" = {
        Test-LeavesMainAsItWas "upload" -Scheduled -ReleasesStay }
    "lock: a release that fails while another git command holds the index for two seconds leaves main as it was" = {
        Test-LeavesMainAsItWas "lock" -Scheduled }
    "held: when a file can't be put back, the FAILED alert names it and a git command that clears it" = {
        $t = New-Throwaway "held"
        try {
            $before = Get-Checkout $t.Repo
            $run = Invoke-Ship $t "held" -Scheduled
            Stop-Busy $t
            $failed = ($run.Alerts -split "----`n" | Where-Object { $_ -match "FAILED" }) -join ""
            if (-not $failed) { return "no FAILED alert. Alerts:`n$($run.Alerts)" }
            $left = Compare-Checkout $before (Get-Checkout $t.Repo)
            if (-not $left) { return "the case meant the .csproj to stay changed, and nothing did" }
            $named = $proj -replace '/', '[\\/]'
            if ($failed -notmatch $named) { return "the FAILED alert doesn't name $proj, which is still changed:`n$failed" }
            $commands = @($failed -split "`n" | Where-Object { $_ -match '^\s*git\s' })
            if (-not $commands) { return "the FAILED alert has no line that is a git command to clear it:`n$failed" }
            foreach ($c in $commands) { $eap = $ErrorActionPreference; $ErrorActionPreference = "Continue"; & cmd.exe /c "$($c.Trim()) 2>nul" | Out-Null; $ErrorActionPreference = $eap }
            $still = Compare-Checkout $before (Get-Checkout $t.Repo)
            if ($still) { return "the alert's commands didn't clear it; still changed: $($still -join ', ')`n$($commands -join "`n")" }
        }
        finally { Stop-Busy $t; Remove-Item -Recurse -Force $t.Base -ErrorAction SilentlyContinue }
    }
    "dirty: a main checkout a release left changed waits with an alert that names each file and a git command that clears it" = {
        $t = New-Throwaway "dirty"
        try {
            $before = Get-Checkout $t.Repo
            $p = Join-Path $t.Repo $proj
            [IO.File]::WriteAllText($p, [IO.File]::ReadAllText($p).Replace("0.1.0", "0.1.1"))
            $run = Invoke-Ship $t "" -Scheduled
            if ($run.Alerts -notmatch "waits") { return "no 'shipping waits' alert. Alerts:`n$($run.Alerts)" }
            if ($run.Alerts -notmatch ($proj -replace '/', '[\\/]')) { return "the alert doesn't name $($proj):`n$($run.Alerts)" }
            $commands = @($run.Alerts -split "`n" | Where-Object { $_ -match '^\s*git\s' })
            if (-not $commands) { return "the alert has no line that is a git command to clear it:`n$($run.Alerts)" }
            foreach ($c in $commands) { $eap = $ErrorActionPreference; $ErrorActionPreference = "Continue"; & cmd.exe /c "$($c.Trim()) 2>nul" | Out-Null; $ErrorActionPreference = $eap }
            $still = Compare-Checkout $before (Get-Checkout $t.Repo)
            if ($still) { return "the alert's commands didn't clear it; still changed: $($still -join ', ')`n$($commands -join "`n")" }
        }
        finally { Remove-Item -Recurse -Force $t.Base -ErrorAction SilentlyContinue }
    }
    "why: the ship log says why each red test failed, not only its name" = {
        $t = New-Throwaway "why"
        try {
            $run = Invoke-Ship $t "test" -Scheduled
            if ($run.Log -notmatch "TheSampleFails") { return "the log doesn't name the red test at all:`n$($run.Log)" }
            if (-not $run.Log.Contains($reason)) { return "the log names TheSampleFails but not why it failed ('$reason')" }
        }
        finally { Remove-Item -Recurse -Force $t.Base -ErrorAction SilentlyContinue }
    }
    "private-missing: with no private settings on this PC, the hourly ship releases nothing and its alert names the file" = {
        Test-StopsWithoutPrivate "private-missing" { param($file) Remove-Item $file -ErrorAction SilentlyContinue; "private.env" }
    }
    "private-blank: with one private setting left blank, the hourly ship releases nothing and its alert names that setting" = {
        Test-StopsWithoutPrivate "private-blank" -NeedsFile {
            param($file)
            $lines = @(Get-Content $file)
            $name = ($lines[0] -split "=")[0]
            Set-Content $file (@("$name=") + @($lines | Select-Object -Skip 1))
            $name
        }
    }
    # docs\specs\ship-never-silent.md: on 11-30 three hourly runs gave up on a finish's lock and one hung on ssh for
    # the task's whole hour, and nine notes waited six hours with no alert.
    "lock-wait: the hourly ship waits for a finish that holds the lock, then releases" = {
        $t = New-Throwaway "lockwait"
        try {
            Start-Busy $t "pipelock" "8"
            $run = Invoke-Ship $t "" -Scheduled
            if ($run.Log -notmatch "Version 0\.1\.0 -> 0\.1\.1") {
                return "the hourly ship didn't release once the finish's 8-second lock came free (it gave up; with no alert, no log is kept). Log:`n$($run.Log)`nAlerts:`n$($run.Alerts)"
            }
        }
        finally { Stop-Busy $t; Remove-Item -Recurse -Force $t.Base -ErrorAction SilentlyContinue }
    }
    "login-hang: logins that never answer are cut off at their time limit, the alert names each, and nothing is released" = {
        $t = New-Throwaway "loginhang"
        try {
            $run = Invoke-Ship $t "" -Scheduled -Env @{ EQLP_SHIPCHECK_HANG = "az,npx,ssh"; EQLP_SHIP_LOGIN_SECONDS = "5" } -LimitSeconds 120
            $still = @(Get-StillHung $t)
            if ($run.TimedOut) { return "ship.ps1 was still running after 120 s with a 5-second limit on each login: a login that never answers holds the run until the task's hour ends it, with no alert. Log:`n$($run.Log)" }
            $alert = ($run.Alerts -split "----`n" | Where-Object { $_ -match "needs a login" }) -join ""
            if (-not $alert) { return "no 'needs a login' alert. Alerts:`n$($run.Alerts)`nLog:`n$($run.Log)" }
            foreach ($w in "Azure", "Cloudflare", "ssh") { if ($alert -notmatch $w) { return "the login alert doesn't name $w, which never answered:`n$alert" } }
            if ($alert -notmatch "didn't answer") { return "the login alert doesn't say the logins didn't answer (a hang is fixed differently from a lapsed login):`n$alert" }
            if ($run.Log -match "Version 0\.1\.0 ->") { return "a release started though the logins never answered. Log:`n$($run.Log)" }
            if ($still) { return "a login that never answered is still running after the ship ended (pid $($still -join ', '))" }
        }
        finally { Stop-Busy $t; Remove-Item -Recurse -Force $t.Base -ErrorAction SilentlyContinue }
    }
    "login-missing: a login tool that can't run (az not on PATH) counts as lapsed, and nothing is released" = {
        $t = New-Throwaway "loginmissing"
        try {
            $run = Invoke-Ship $t "az-missing" -Scheduled
            if ($run.Log -match "Version 0\.1\.0 ->") { return "a release started though az couldn't run: a login tool that is missing read as healthy. Log:`n$($run.Log)" }
            $alert = ($run.Alerts -split "----`n" | Where-Object { $_ -match "needs a login" }) -join ""
            if ($alert -notmatch "Azure") { return "no login alert names Azure though az couldn't run. Alerts:`n$($run.Alerts)`nLog:`n$($run.Log)" }
        }
        finally { Remove-Item -Recurse -Force $t.Base -ErrorAction SilentlyContinue }
    }
    "waiting: notes that have waited over 2 hours on a run that releases nothing get an alert naming them, once a day" = {
        $t = New-Throwaway "waiting"
        try {
            Set-NoteAge $t 3
            Set-LoginsAlertedNow $t
            $run = Invoke-Ship $t "az-lapsed" -Scheduled
            if ($run.Log -match "Version 0\.1\.0 ->") { return "the case meant a lapsed login to stop the release, and it didn't. Log:`n$($run.Log)" }
            if ($run.Alerts -match "needs a login") { return "the case meant the once-a-day rule to hold back the login alert, and it went out:`n$($run.Alerts)" }
            $waiting = @($run.Alerts -split "----`n" | Where-Object { $_ -match "A sample change" })
            if (-not $waiting) { return "the note has waited 3 hours, nothing was released and no alert said so (none names 'A sample change'). Log:`n$($run.Log)" }
            if ($waiting[0] -notmatch '^\[homelab-alerts\]') { return "the waiting alert didn't go to homelab-alerts:`n$($waiting[0])" }
            $again = Invoke-Ship $t "az-lapsed" -Scheduled
            $twice = @($again.Alerts -split "----`n" | Where-Object { $_ -match "A sample change" })
            if ($twice.Count -gt 1) { return "the waiting alert went out again on the next run; it goes at most once a day:`n$($again.Alerts)" }
        }
        finally { Remove-Item -Recurse -Force $t.Base -ErrorAction SilentlyContinue }
    }
    "waiting-fresh: notes under 2 hours old send no waiting alert" = {
        $t = New-Throwaway "waitingfresh"
        try {
            Set-NoteAge $t 0.5
            Set-LoginsAlertedNow $t
            $run = Invoke-Ship $t "az-lapsed" -Scheduled
            if ($run.Alerts) { return "an alert went out though the note has waited 30 minutes and the login alert was already sent today:`n$($run.Alerts)" }
        }
        finally { Remove-Item -Recurse -Force $t.Base -ErrorAction SilentlyContinue }
    }
    "waiting-paused: a paused ship sends no waiting alert, however long notes have waited" = {
        $t = New-Throwaway "waitingpaused"
        try {
            Set-NoteAge $t 30
            Set-Content (Join-Path $t.Repo ".git\eqlp-ship-paused") (Get-Date -Format o)
            $run = Invoke-Ship $t "" -Scheduled
            if ($run.Alerts) { return "an alert went out from a paused ship:`n$($run.Alerts)" }
        }
        finally { Remove-Item -Recurse -Force $t.Base -ErrorAction SilentlyContinue }
    }
    "ntfy-hang: an alert whose ssh never answers gives up within its time limit and says it wasn't delivered" = {
        # The real Send-Ntfy from this checkout, with a stand-in ssh.exe first on PATH that never answers: the alert
        # about a hung login travels over the same ssh, so it must not hang in its turn.
        $t = [pscustomobject]@{ Base = (Join-Path ([IO.Path]::GetTempPath()) "eqlp-shipcheck-ntfy-$(Get-Random)") }
        $bin = Join-Path $t.Base "bin"
        New-Item -ItemType Directory -Force $bin | Out-Null
        $envs = @{ PATH = "$bin;$env:PATH"; EQLP_NAS_LOGIN = "stand-in"; EQLP_SHIPCHECK_BASE = $t.Base }
        $saved = @{}
        try {
            Add-Type -TypeDefinition $fakeSsh -OutputAssembly (Join-Path $bin "ssh.exe") -OutputType ConsoleApplication
            $script = Join-Path $t.Base "ntfy.ps1"
            Write-Text $script ". '$here\pipeline-common.ps1'`r`nif (Send-Ntfy 'homelab-alerts' 'shipcheck' 'A stand-in alert.') { exit 0 } else { exit 3 }`r`n"
            foreach ($k in $envs.Keys) { $saved[$k] = [Environment]::GetEnvironmentVariable($k); [Environment]::SetEnvironmentVariable($k, $envs[$k]) }
            $p = Start-Process powershell.exe -ArgumentList "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "`"$script`"" -WorkingDirectory $t.Base -NoNewWindow -PassThru
            $null = $p.Handle
            foreach ($k in $saved.Keys) { [Environment]::SetEnvironmentVariable($k, $saved[$k]) }; $saved = @{}
            if (-not $p.WaitForExit(120000)) {
                & taskkill.exe /T /F /PID $p.Id 2>&1 | Out-Null
                return "Send-Ntfy was still waiting on an ssh that never answers after 120 s: the alert about a hung login would hang the run in its turn"
            }
            if (-not (Get-HungPids $t)) { return "the stand-in ssh.exe never ran, so this case proves nothing (PATH: $bin first)" }
            if ($p.ExitCode -ne 3) { return "Send-Ntfy said the alert was delivered (exit $($p.ExitCode)), though ssh never answered" }
            $still = @(Get-StillHung $t)
            if ($still) { return "the ssh that never answered is still running after Send-Ntfy gave up (pid $($still -join ', '))" }
        }
        finally {
            foreach ($k in $saved.Keys) { [Environment]::SetEnvironmentVariable($k, $saved[$k]) }
            foreach ($h in Get-HungPids $t) { Stop-Process -Id $h -Force -ErrorAction SilentlyContinue }
            Start-Sleep -Milliseconds 300
            Remove-Item -Recurse -Force $t.Base -ErrorAction SilentlyContinue
        }
    }
}

# This PC's private settings are missing or incomplete (docs\specs\private-settings.md): no release starts, main and
# releases\ are as they were, one alert and the kept log name what's missing, and the task ends with an error.
# $Break changes the throwaway's private.env and returns what the alert must name.
function Test-StopsWithoutPrivate([string]$Case, [scriptblock]$Break, [switch]$NeedsFile) {
    $t = New-Throwaway $Case
    try {
        $file = Join-Path $t.Base "appdata\EQLPathfinder-dev\private.env"
        if ($NeedsFile -and -not (Test-Path $file)) { return "tools\private.example.env isn't there yet, so the throwaway has no private settings to leave one blank in" }
        $named = "$(& $Break $file)"
        $before = Get-Checkout $t.Repo
        $relBefore = Get-Releases $t.Repo
        $run = Invoke-Ship $t "" -Scheduled
        if (-not $run.Alerts.Contains($named)) { return "no alert names $named. Alerts:`n$($run.Alerts)`nLog:`n$($run.Log)" }
        if ($run.Alerts -match "FAILED" -or $run.Log -match "Version 0\.1\.0 ->") { return "a release was started before the settings were checked. Alerts:`n$($run.Alerts)" }
        if (-not $run.Log.Contains($named)) { return "the ship log wasn't kept, or doesn't name $named (the alert travels over the NAS login, which is one of the settings):`n$($run.Log)" }
        if ($run.Code -eq 0) { return "ship.ps1 ended with 0, so the scheduled task's last result reads as a success" }
        $changed = Compare-Checkout $before (Get-Checkout $t.Repo)
        if ($changed) { return "main isn't as it was; changed: $($changed -join ', ')" }
        $relChanged = Compare-Checkout $relBefore (Get-Releases $t.Repo)
        if ($relChanged) { return "releases\ isn't as it was; changed: $($relChanged -join ', ')" }
    }
    finally { Remove-Item -Recurse -Force $t.Base -ErrorAction SilentlyContinue }
}

# ---- The beta channel (docs\specs\beta-channel.md): every release goes to the beta first, and the same code reaches
# the regular channel after 24 hours unless a gate holds it. Each case runs the hourly ship more than once on one
# throwaway, with the clock (EQLP_SHIPCHECK_NOW) moved on between runs and main changed as features finish.
$t0 = [datetime]::new(2026, 12, 1, 12, 0, 0)

# One hourly run, $Hours after $t0. The alerts and notices returned are this run's only.
function Invoke-HourlyShip($T, [double]$Hours, [string]$Signals = "", [string[]]$Arguments = @(), [switch]$ByHand) {
    Remove-Item $T.Alerts -ErrorAction SilentlyContinue
    Invoke-Ship $T "" -Scheduled:(-not $ByHand) -Now ($t0.AddHours($Hours).ToString("o")) -Signals $Signals -Arguments $Arguments
}
# A feature finishing on main: its code, and a release note unless -NoNote. -Bump is the note's bump line ("" leaves
# the line out, as most notes do).
function Add-Feature($T, [string]$Name, [string]$Code, [switch]$Hotfix, [switch]$NoNote, [string]$Bump = "patch", [switch]$Reread, [switch]$Job) {
    [IO.File]::WriteAllText((Join-Path $T.Repo "src\EqlPathfinder.App\code.txt"), "$Code`r`n")
    if (-not $NoNote) {
        Write-Text (Join-Path $T.Repo "docs\releases\next\$Name.md") "---`ntitle: $Name`nreread: $(if ($Reread) { 'true' } else { 'false' })`njob: $(if ($Job) { 'true' } else { 'false' })$(if ($Bump) { "`nbump: $Bump" })$(if ($Hotfix) { "`nhotfix: true" })`n---`n$Name, for players.`n"
    }
    Invoke-Git -C $T.Repo add -A
    Invoke-Git -C $T.Repo commit -q -m "Feature $Name"
}
# The versions a channel's feed lists, and the code a version's package holds.
function Get-FeedVersions($T, [string]$Channel) {
    $f = Join-Path $T.Repo "releases\releases.$Channel.json"
    if (-not (Test-Path -LiteralPath $f)) { return @() }
    try { @((Get-Content -LiteralPath $f -Raw | ConvertFrom-Json).Assets | ForEach-Object Version) } catch { @("(unreadable: $([IO.File]::ReadAllText($f)))") }
}
function Get-PackageCode($T, [string]$Version) {
    $p = @(Get-ChildItem (Join-Path $T.Repo "releases") -Filter "EQLPathfinder-$Version-*-full.nupkg" | Where-Object { $_.Name -match "^EQLPathfinder-$([regex]::Escape($Version))-[a-z]+-full\.nupkg$" })
    if (-not $p) { return "(no package)" }
    ([IO.File]::ReadAllText($p[0].FullName) -replace '^.*code\s*', '').Trim()
}
function Get-NoteChannel($T, [string]$Version) {
    $f = Join-Path $T.Repo "docs\releases\$Version.md"
    if (-not (Test-Path -LiteralPath $f)) { return "(no note)" }
    [regex]::Match([IO.File]::ReadAllText($f), '(?m)^channel:\s*(\S+)').Groups[1].Value
}
# The newest of some versions as Velopack orders them: 0.1.2 is newer than 0.1.2-beta.1, which is newer than 0.1.1.
function Get-Newest([string[]]$Versions) {
    $Versions | Where-Object { $_ } | Sort-Object { [version]($_ -replace '-.*', '') }, { if ($_ -match '-') { 0 } else { 1 } }, { $_ } | Select-Object -Last 1
}
function Get-Topic([string]$Alerts, [string]$Topic) { (($Alerts -split "----`n") | Where-Object { $_.StartsWith("[$Topic]") }) -join "" }
function Write-Signals($T, [string]$Json) { $f = Join-Path $T.Base "signals.json"; [IO.File]::WriteAllText($f, $Json); $f }
function Format-Run($Run) { "Alerts:`n$($Run.Alerts)`nLog:`n$($Run.Log)" }
# A case on its own throwaway, removed afterwards.
function Invoke-BetaCase([string]$Name, [scriptblock]$Body) {
    $t = New-Throwaway $Name
    try { & $Body $t } finally { Remove-Item -Recurse -Force $t.Base -ErrorAction SilentlyContinue }
}

$cases["beta-first: a waiting note ships to the beta channel as 0.1.1-beta.1; the regular feed, installer and What's new stay on 0.1.0"] = {
    Invoke-BetaCase "beta-first" { param($t)
        $run = Invoke-HourlyShip $t 0
        $beta = @(Get-FeedVersions $t "beta"); $win = @(Get-FeedVersions $t "win")
        if ($beta -notcontains "0.1.1-beta.1") { return "the beta feed lists '$($beta -join ', ')', not 0.1.1-beta.1; the regular feed lists '$($win -join ', ')'`n$(Format-Run $run)" }
        if (($win -join ",") -ne "0.1.0") { return "the regular feed lists '$($win -join ', ')': a beta release changed it" }
        if ([IO.File]::ReadAllText((Join-Path $t.Repo "releases\EQLPathfinder-win-Setup.exe")) -notmatch '^installer 0\.1\.0') { return "the regular installer isn't 0.1.0's any more" }
        if ((Get-NoteChannel $t "0.1.1-beta.1") -ne "beta") { return "docs\releases\0.1.1-beta.1.md says channel '$(Get-NoteChannel $t "0.1.1-beta.1")', not beta" }
        if (Test-Path (Join-Path $t.Repo "docs\releases\0.1.1.md")) { return "a regular note 0.1.1.md was written for a beta release, so What's new would show it" }
        if (Test-Path (Join-Path $t.Repo "docs\releases\next\sample.md")) { return "the waiting note is still in docs\releases\next" }
        $subject = "$(Invoke-Git -C $t.Repo log -1 --format=%s)"
        if (-not $subject.StartsWith("v0.1.1-beta.1")) { return "the release commit reads '$subject', not 'v0.1.1-beta.1 ...'" }
        if ((Get-Topic $run.Alerts "homelab-updates") -notmatch '0\.1\.1-beta\.1') { return "no homelab-updates notice names 0.1.1-beta.1`n$(Format-Run $run)" }
        if (Get-Topic $run.Alerts "homelab-alerts") { return "a beta release raised an alert:`n$(Get-Topic $run.Alerts "homelab-alerts")" }
    }
}
$cases["soak: a beta reaches the regular channel 24 hours after it shipped and not before, with its own code though main moved on"] = {
    Invoke-BetaCase "soak" { param($t)
        $null = Invoke-HourlyShip $t 0
        Add-Feature $t "later" "second" -NoNote
        $signals = Write-Signals $t '{ "0.1.1-beta.1": { "Copies": 13 } }'
        $run = Invoke-HourlyShip $t 23 -Signals $signals
        if (@(Get-FeedVersions $t "win") -contains "0.1.1") { return "0.1.1 reached the regular channel after 23 hours" }
        $run = Invoke-HourlyShip $t 24 -Signals $signals
        $win = @(Get-FeedVersions $t "win")
        if ($win -notcontains "0.1.1") { return "after 24 hours the regular feed lists '$($win -join ', ')', not 0.1.1`n$(Format-Run $run)" }
        if ((Get-PackageCode $t "0.1.1") -ne "first") { return "0.1.1 holds the code '$(Get-PackageCode $t "0.1.1")', not the beta's ('first'): it was built from main as it is now" }
        if ([IO.File]::ReadAllText((Join-Path $t.Repo "releases\EQLPathfinder-win-Setup.exe")) -notmatch '^installer 0\.1\.1 code first') { return "the downloadable installer isn't 0.1.1 with the beta's code" }
        if ((Get-NoteChannel $t "0.1.1") -ne "stable") { return "docs\releases\0.1.1.md says channel '$(Get-NoteChannel $t "0.1.1")', not stable, so What's new won't show it" }
        $notice = Get-Topic $run.Alerts "homelab-updates"
        if ($notice -notmatch '0\.1\.1') { return "no homelab-updates notice names 0.1.1`n$(Format-Run $run)" }
        if ($notice -notmatch '\b13\b') { return "the promotion's notice doesn't say how many beta copies ran it (13):`n$notice" }
    }
}
# Corrected for docs\specs\collected-releases.md: the old case sent 0.1.1 at 24 hours and 0.1.2 at 25, one release an
# hour, which is what that spec ends. Each beta still gets its own version; the release that passes them holds the newest code.
$cases["train: each hourly beta gets its own version, and the release to everyone that passes them holds the newest one's code"] = {
    Invoke-BetaCase "train" { param($t)
        $null = Invoke-HourlyShip $t 0
        Add-Feature $t "second" "second"
        $run = Invoke-HourlyShip $t 1
        $beta = @(Get-FeedVersions $t "beta")
        if ($beta -notcontains "0.1.2-beta.1") { return "the second hour's beta isn't 0.1.2-beta.1; the beta feed lists '$($beta -join ', ')'. A 0.1.1-beta.2 would be older than the regular 0.1.1, which lacks its code`n$(Format-Run $run)" }
        $h = Invoke-HoursUntil $t 25 24 { (Get-Regular $t).Count -gt 0 }
        $regular = Get-Regular $t
        if (($regular -join ",") -ne "0.1.2") { return "with both betas past their 24 hours, by hour $h the regular feed added '$($regular -join ', ')': want 0.1.2 alone" }
        if ((Get-PackageCode $t "0.1.2") -ne "second") { return "0.1.2 holds '$(Get-PackageCode $t "0.1.2")', not 'second'" }
        if ((Get-Newest (@(Get-FeedVersions $t "win") + @(Get-FeedVersions $t "beta"))) -ne "0.1.2") { return "a beta copy on 0.1.2-beta.1 would move to $(Get-Newest (@(Get-FeedVersions $t "win") + @(Get-FeedVersions $t "beta"))), not 0.1.2" }
    }
}
$cases["report-holds: a new bug report on a beta holds it and every later beta, with an alert naming the report; once triaged they go out"] = {
    Invoke-BetaCase "report-holds" { param($t)
        $null = Invoke-HourlyShip $t 0
        Add-Feature $t "second" "second"
        $null = Invoke-HourlyShip $t 1
        $signals = Write-Signals $t '{ "0.1.1-beta.1": { "Reports": [ 52 ], "Copies": 3 } }'
        $run = Invoke-HourlyShip $t 25 -Signals $signals
        $win = @(Get-FeedVersions $t "win")
        if ($win -contains "0.1.1" -or $win -contains "0.1.2") { return "with report 52 new on 0.1.1-beta.1 the regular feed lists '$($win -join ', ')'" }
        $alert = Get-Topic $run.Alerts "homelab-alerts"
        if ($alert -notmatch '0\.1\.1' -or $alert -notmatch '\b52\b') { return "no homelab-alerts notice names 0.1.1 and report 52`n$(Format-Run $run)" }
        $null = Invoke-HourlyShip $t 26 -Signals (Write-Signals $t '{ "0.1.1-beta.1": { "Copies": 3 } }')
        $null = Invoke-HourlyShip $t 27 -Signals (Write-Signals $t '{ "0.1.1-beta.1": { "Copies": 3 } }')
        $newest = Get-Newest (Get-FeedVersions $t "win")
        if ($newest -ne "0.1.2") { return "once report 52 was triaged the regular feed's newest is $newest, not 0.1.2" }
    }
}
$cases["error-spike-holds: an error spike on a beta holds it, with an alert that says why"] = {
    Invoke-BetaCase "error-spike" { param($t)
        $null = Invoke-HourlyShip $t 0
        $run = Invoke-HourlyShip $t 25 -Signals (Write-Signals $t '{ "0.1.1-beta.1": { "ErrorSpike": "errors on 3 of 4 beta copies (stand-in)", "Copies": 4 } }')
        if (@(Get-FeedVersions $t "win") -contains "0.1.1") { return "0.1.1 reached the regular channel through an error spike" }
        if ((Get-Topic $run.Alerts "homelab-alerts") -notmatch 'errors on 3 of 4 beta copies') { return "no homelab-alerts notice says why it's held`n$(Format-Run $run)" }
    }
}
$cases["gate-unreadable: when the reports can't be read, the beta waits, with an alert"] = {
    Invoke-BetaCase "gate-unreadable" { param($t)
        $null = Invoke-HourlyShip $t 0
        $run = Invoke-HourlyShip $t 25 -Signals (Write-Signals $t 'unreadable')
        if (@(Get-FeedVersions $t "win") -contains "0.1.1") { return "0.1.1 reached the regular channel with no reports read" }
        if ((Get-Topic $run.Alerts "homelab-alerts") -notmatch '0\.1\.1') { return "no homelab-alerts notice names the held 0.1.1`n$(Format-Run $run)" }
        if ((Get-Topic $run.Alerts "homelab-alerts") -notmatch "couldn't be read") { return "the alert doesn't say the reports couldn't be read`n$(Format-Run $run)" }
    }
}
$cases["pause-holds: a paused ship promotes nothing; after -Resume the soaked beta goes out"] = {
    Invoke-BetaCase "pause-holds" { param($t)
        $null = Invoke-HourlyShip $t 0
        $null = Invoke-HourlyShip $t 1 -Arguments "-Pause" -ByHand
        $null = Invoke-HourlyShip $t 25
        if (@(Get-FeedVersions $t "win") -contains "0.1.1") { return "0.1.1 reached the regular channel while shipping was paused" }
        $null = Invoke-HourlyShip $t 26 -Arguments "-Resume" -ByHand
        $run = Invoke-HourlyShip $t 27
        if (@(Get-FeedVersions $t "win") -notcontains "0.1.1") { return "after -Resume the regular feed lists '$((Get-FeedVersions $t "win") -join ', ')', not 0.1.1`n$(Format-Run $run)" }
    }
}
$cases["hotfix: a note with hotfix: true goes to the regular channel at once, with any beta in soak, and no beta goes out after it"] = {
    Invoke-BetaCase "hotfix" { param($t)
        $null = Invoke-HourlyShip $t 0
        Add-Feature $t "urgent" "hotfix" -Hotfix
        $run = Invoke-HourlyShip $t 1
        $win = @(Get-FeedVersions $t "win")
        if ($win -notcontains "0.1.2") { return "the hotfix isn't 0.1.2 on the regular channel; it lists '$($win -join ', ')', the beta '$((Get-FeedVersions $t "beta") -join ', ')'`n$(Format-Run $run)" }
        if ((Get-PackageCode $t "0.1.2") -ne "hotfix") { return "0.1.2 holds '$(Get-PackageCode $t "0.1.2")', not the hotfix's code" }
        if ((Get-NoteChannel $t "0.1.2") -ne "stable") { return "docs\releases\0.1.2.md says channel '$(Get-NoteChannel $t "0.1.2")', not stable" }
        $newest = Get-Newest (@(Get-FeedVersions $t "win") + @(Get-FeedVersions $t "beta"))
        if ($newest -ne "0.1.2") { return "a beta copy would move to $newest, not the hotfix 0.1.2" }
        if ((Get-Topic $run.Alerts "homelab-updates") -notmatch '0\.1\.2') { return "no homelab-updates notice names 0.1.2`n$(Format-Run $run)" }
        $null = Invoke-HourlyShip $t 25
        $win = @(Get-FeedVersions $t "win")
        if ($win -contains "0.1.1" -or (Get-Newest $win) -ne "0.1.2") { return "after the hotfix the regular feed lists '$($win -join ', ')': 0.1.1-beta.1 went out though 0.1.2 already holds its code" }
    }
}
$cases["promote: ship.ps1 -Promote <version> sends that build's code out again as the next regular version, above every version shipped"] = {
    Invoke-BetaCase "promote" { param($t)
        $null = Invoke-HourlyShip $t 0
        $null = Invoke-HourlyShip $t 24
        if (@(Get-FeedVersions $t "win") -notcontains "0.1.1") { return "the setup's 0.1.1 didn't reach the regular channel at 24 hours (see the soak case)" }
        Add-Feature $t "bad" "bad"
        $null = Invoke-HourlyShip $t 25
        $run = Invoke-HourlyShip $t 26 -Arguments "-Promote", "0.1.1" -ByHand
        $win = @(Get-FeedVersions $t "win")
        if ($win -notcontains "0.1.3") { return "-Promote 0.1.1 didn't release 0.1.3 (above 0.1.2-beta.1); the regular feed lists '$($win -join ', ')'`n$(Format-Run $run)" }
        if ((Get-PackageCode $t "0.1.3") -ne "first") { return "0.1.3 holds '$(Get-PackageCode $t "0.1.3")', not 0.1.1's code ('first')" }
        if ((Get-Newest (@(Get-FeedVersions $t "win") + @(Get-FeedVersions $t "beta"))) -ne "0.1.3") { return "a beta copy on 0.1.2-beta.1 wouldn't move to 0.1.3" }
        Add-Feature $t "next" "next"
        $null = Invoke-HourlyShip $t 27
        if (@(Get-FeedVersions $t "beta") -notcontains "0.1.4-beta.1") { return "the next beta isn't 0.1.4-beta.1, above 0.1.3; the beta feed lists '$((Get-FeedVersions $t "beta") -join ', ')'" }
    }
}

# ---- Collected releases (docs\specs\collected-releases.md): a release to everyone is one build, the newest beta that
# has had its 24 hours and that the gate lets through, with the texts of every beta it passes. The in-between betas
# never go out on their own. When it goes out is the architect's Decision 1 (hourly, or at most once a day), so these
# cases run hour after hour until a release appears, rather than expecting one at a set hour.
# The regular versions shipped since the throwaway's 0.1.0.
function Get-Regular($T) { @(Get-FeedVersions $T "win" | Where-Object { $_ -ne "0.1.0" }) }
# Hourly runs from hour $From, at most $Max of them, until $Until says so. Returns the hour of the last run.
function Invoke-HoursUntil($T, [double]$From, [int]$Max, [scriptblock]$Until, [string]$Signals = "") {
    for ($h = $From; $h -lt $From + $Max; $h++) {
        $null = Invoke-HourlyShip $T $h -Signals $Signals
        if (& $Until) { return $h }
    }
    $h - 1
}
# A release's text in both places players read it: its kept note (the website's What's new) and its feed entry (the app's).
function Get-ReleaseTexts($T, [string]$Version) {
    $f = Join-Path $T.Repo "docs\releases\$Version.md"
    $note = if (Test-Path -LiteralPath $f) { [IO.File]::ReadAllText($f) } else { "(no note)" }
    $feed = Join-Path $T.Repo "releases\releases.win.json"
    $asset = @((Get-Content -LiteralPath $feed -Raw | ConvertFrom-Json).Assets | Where-Object Version -eq $Version) | Select-Object -First 1
    [pscustomobject]@{ Note = $note; Feed = $(if ($asset) { "$($asset.NotesMarkdown)" } else { "(not in the feed)" }) }
}
# What's missing from a release's text, in either place: each of $Want, and anything of $Not that's there.
function Test-ReleaseText($T, [string]$Version, [string[]]$Want, [string[]]$Not = @()) {
    $x = Get-ReleaseTexts $T $Version
    foreach ($where in "Note", "Feed") {
        foreach ($w in $Want) { if (-not $x.$where.Contains($w)) { return "$Version's text ($(if ($where -eq 'Note') { "docs\releases\$Version.md" } else { 'the feed' })) lacks '$w':`n$($x.$where)" } }
        foreach ($n in $Not) { if ($x.$where.Contains($n)) { return "$Version's text ($(if ($where -eq 'Note') { "docs\releases\$Version.md" } else { 'the feed' })) holds '$n', which isn't in it:`n$($x.$where)" } }
    }
}
$rereadLine = "After this update, Pathfinder re-reads your logs once."
function Get-Count([string]$Text, [string]$Part) { ([regex]::Matches($Text, [regex]::Escape($Part))).Count }

$cases["collect: three betas that have had their 24 hours reach everyone as one release, the newest, with all three texts; the next release carries only what came after"] = {
    Invoke-BetaCase "collect" { param($t)
        $null = Invoke-HourlyShip $t 0
        Add-Feature $t "second" "second"; $null = Invoke-HourlyShip $t 1
        Add-Feature $t "third" "third"; $null = Invoke-HourlyShip $t 2
        Add-Feature $t "fourth" "fourth"   # ships to the beta at hour 26, so it hasn't had its 24 hours until 50
        $h = Invoke-HoursUntil $t 26 24 { (Get-Regular $t).Count -gt 0 }
        $regular = Get-Regular $t
        if (($regular -join ",") -ne "0.1.3") { return "by hour $h the regular feed added '$($regular -join ', ')': want 0.1.3 alone, the newest beta that had its 24 hours (0.1.1 and 0.1.2 are in-between builds)" }
        if ((Get-PackageCode $t "0.1.3") -ne "third") { return "0.1.3 holds '$(Get-PackageCode $t "0.1.3")', not the third beta's code" }
        $problem = Test-ReleaseText $t "0.1.3" @("A sample change, for players.", "second, for players.", "third, for players.") @("fourth, for players.")
        if ($problem) { return $problem }
        $stable = @(Get-ChildItem (Join-Path $t.Repo "docs\releases") -Filter *.md | Where-Object { $_.BaseName -ne "0.1.0" -and [IO.File]::ReadAllText($_.FullName) -match '(?m)^channel:\s*stable' } | ForEach-Object BaseName)
        if (($stable -join ",") -ne "0.1.3") { return "the website's What's new would list '$($stable -join ', ')' since 0.1.0, not 0.1.3 once" }
        $h = Invoke-HoursUntil $t ($h + 1) 48 { (Get-Regular $t).Count -gt 1 }
        $regular = Get-Regular $t
        if (($regular -join ",") -ne "0.1.3,0.1.4") { return "after 0.1.3, by hour $h the regular feed lists '$($regular -join ', ')': want 0.1.3 then 0.1.4, and never 0.1.1 or 0.1.2" }
        Test-ReleaseText $t "0.1.4" @("fourth, for players.") @("second, for players.", "third, for players.")
    }
}
# Decision 1 decides how; the request decides that a day of hourly betas isn't a day of releases to everyone.
$cases["a-day-of-betas: betas landing an hour apart reach everyone as one release in the day they have their 24 hours, not one an hour"] = {
    Invoke-BetaCase "a-day-of-betas" { param($t)
        $null = Invoke-HourlyShip $t 0
        Add-Feature $t "second" "second"; $null = Invoke-HourlyShip $t 1
        Add-Feature $t "third" "third"; $null = Invoke-HourlyShip $t 2
        Add-Feature $t "fourth" "fourth"; $null = Invoke-HourlyShip $t 3
        $h = Invoke-HoursUntil $t 24 24 { (Get-Regular $t).Count -gt 1 }
        $regular = Get-Regular $t
        if ($regular.Count -gt 1) { return "from hour 24 to $h, as the four betas' 24 hours ended an hour apart, everyone got $($regular.Count) releases: $($regular -join ', '). Want one" }
        if ($regular.Count -eq 0) { return "none of the four betas reached everyone in the day after their 24 hours (hours 24 to 47)" }
    }
}
$cases["collect-flags: a passed beta's re-read and NAS job carry into the release that passes it, the re-read line once"] = {
    Invoke-BetaCase "collect-flags" { param($t)
        Remove-Item (Join-Path $t.Repo "docs\releases\next\sample.md")
        Add-Feature $t "reads" "reads" -Reread -Job; $null = Invoke-HourlyShip $t 0
        Add-Feature $t "plain" "plain"; $null = Invoke-HourlyShip $t 1
        Remove-Item (Join-Path $t.Base "nas.txt") -ErrorAction SilentlyContinue
        $h = Invoke-HoursUntil $t 25 24 { (Get-Regular $t).Count -gt 0 }
        $regular = Get-Regular $t
        if (($regular -join ",") -ne "0.1.2") { return "by hour $h the regular feed added '$($regular -join ', ')': want 0.1.2 alone, passing 0.1.1-beta.1" }
        $problem = Test-ReleaseText $t "0.1.2" @("reads, for players.", "plain, for players.", $rereadLine)
        if ($problem) { return $problem }
        $n = Get-Count (Get-ReleaseTexts $t "0.1.2").Note $rereadLine
        if ($n -ne 1) { return "0.1.2's text says it re-reads $n times; want once" }
        $nas = if (Test-Path (Join-Path $t.Base "nas.txt")) { [IO.File]::ReadAllText((Join-Path $t.Base "nas.txt")) } else { "" }
        if ($nas -notmatch 'eqlp-community\.sh') { return "0.1.2 passed 0.1.1-beta.1, whose note asked for the NAS job, and the job didn't run. The NAS saw:`n$nas" }
    }
}
$cases["resume-collects: after -Pause and -Resume the betas that waited reach everyone as one release, not one an hour"] = {
    Invoke-BetaCase "resume-collects" { param($t)
        $null = Invoke-HourlyShip $t 0
        Add-Feature $t "second" "second"; $null = Invoke-HourlyShip $t 1
        Add-Feature $t "third" "third"; $null = Invoke-HourlyShip $t 2
        $null = Invoke-HourlyShip $t 3 -Arguments "-Pause" -ByHand
        $null = Invoke-HourlyShip $t 26; $null = Invoke-HourlyShip $t 27
        if ((Get-Regular $t).Count) { return "while paused the regular feed added '$((Get-Regular $t) -join ', ')'" }
        $null = Invoke-HourlyShip $t 28 -Arguments "-Resume" -ByHand
        $h = 28
        if (-not (Get-Regular $t).Count) { $h = Invoke-HoursUntil $t 29 24 { (Get-Regular $t).Count -gt 0 } }
        $null = Invoke-HoursUntil $t ($h + 1) 3 { (Get-Regular $t).Count -gt 1 }
        $regular = Get-Regular $t
        if (($regular -join ",") -ne "0.1.3") { return "after -Resume at hour 28 the regular feed added '$($regular -join ', ')': want 0.1.3 alone, collecting the three betas that waited" }
        Test-ReleaseText $t "0.1.3" @("A sample change, for players.", "second, for players.", "third, for players.")
    }
}
$cases["promote-collects:-Promote of a waiting beta carries the texts and the re-read of the older betas it passes, and they never go out after it"] = {
    Invoke-BetaCase "promote-collects" { param($t)
        Remove-Item (Join-Path $t.Repo "docs\releases\next\sample.md")
        Add-Feature $t "reads" "reads" -Reread -Job; $null = Invoke-HourlyShip $t 0
        Add-Feature $t "second" "second"; $null = Invoke-HourlyShip $t 1
        Remove-Item (Join-Path $t.Base "nas.txt") -ErrorAction SilentlyContinue
        $run = Invoke-HourlyShip $t 2 -Arguments "-Promote", "0.1.2-beta.1" -ByHand
        $nas = if (Test-Path (Join-Path $t.Base "nas.txt")) { [IO.File]::ReadAllText((Join-Path $t.Base "nas.txt")) } else { "" }
        if ($nas -notmatch 'eqlp-community\.sh') { return "-Promote 0.1.2-beta.1 passed 0.1.1-beta.1, whose note asked for the NAS job, and the job didn't run`n$(Format-Run $run)" }
        $regular = Get-Regular $t
        if (($regular -join ",") -ne "0.1.2") { return "-Promote 0.1.2-beta.1 made the regular feed add '$($regular -join ', ')', not 0.1.2`n$(Format-Run $run)" }
        $problem = Test-ReleaseText $t "0.1.2" @("reads, for players.", "second, for players.", $rereadLine)
        if ($problem) { return $problem }
        $null = Invoke-HourlyShip $t 25
        if (($(Get-Regular $t) -join ",") -ne "0.1.2") { return "after -Promote 0.1.2-beta.1 the regular feed lists '$((Get-Regular $t) -join ', ')': 0.1.1-beta.1 went out though 0.1.2 holds its code" }
    }
}
# Decision 4 may say more about what holds; this is the part the request settles: the newest beta the gate lets through.
$cases["collect-gate: an error spike on the newest beta sends the newest one before it, with the texts up to it"] = {
    Invoke-BetaCase "collect-gate" { param($t)
        $null = Invoke-HourlyShip $t 0
        Add-Feature $t "second" "second"; $null = Invoke-HourlyShip $t 1
        Add-Feature $t "third" "third"; $null = Invoke-HourlyShip $t 2
        $signals = Write-Signals $t '{ "0.1.3-beta.1": { "ErrorSpike": "errors on 3 of 4 beta copies (stand-in)", "Copies": 4 } }'
        $h = Invoke-HoursUntil $t 26 24 { (Get-Regular $t).Count -gt 0 } -Signals $signals
        $regular = Get-Regular $t
        if (($regular -join ",") -ne "0.1.2") { return "with a spike on 0.1.3-beta.1, by hour $h the regular feed added '$($regular -join ', ')': want 0.1.2 alone, the newest the gate lets through" }
        if ((Get-PackageCode $t "0.1.2") -ne "second") { return "0.1.2 holds '$(Get-PackageCode $t "0.1.2")', not the second beta's code" }
        $alerts = if (Test-Path -LiteralPath $t.Alerts) { Get-Topic ([IO.File]::ReadAllText($t.Alerts)) "homelab-alerts" } else { "" }
        if ($alerts -notmatch '0\.1\.3-beta\.1' -or $alerts -notmatch 'errors on 3 of 4') { return "0.1.2 went out while a spike held 0.1.3-beta.1, but no homelab-alerts notice says so:`n$alerts" }
        Test-ReleaseText $t "0.1.2" @("A sample change, for players.", "second, for players.") @("third, for players.")
    }
}

$cases["collect-major: 1.0.0-beta.1 then 1.0.1-beta.1 reach everyone as 1.0.1, and its text opens with 1.0.0-beta.1's headline"] = {
    Invoke-BetaCase "collect-major" { param($t)
        Remove-Item (Join-Path $t.Repo "docs\releases\next\sample.md")
        Add-Feature $t "one-oh" "one" -Bump "major"; $null = Invoke-HourlyShip $t 0
        Add-Feature $t "after" "after"; $null = Invoke-HourlyShip $t 1
        $beta = @(Get-FeedVersions $t "beta")
        if ($beta -notcontains "1.0.0-beta.1" -or $beta -notcontains "1.0.1-beta.1") { return "the beta feed lists '$($beta -join ', ')', not 1.0.0-beta.1 and 1.0.1-beta.1" }
        $h = Invoke-HoursUntil $t 25 24 { (Get-Regular $t).Count -gt 0 }
        if (((Get-Regular $t) -join ",") -ne "1.0.1") { return "by hour $h the regular feed added '$((Get-Regular $t) -join ', ')': want 1.0.1 alone" }
        $x = Get-ReleaseTexts $t "1.0.1"
        foreach ($where in "Note", "Feed") {
            $body = $x.$where -replace '(?s)^---\n.*?\n---\n', ''
            $body = $body -replace "`r", ""
            if (-not $body.TrimStart().StartsWith("one-oh, for players.")) { return "1.0.1's text ($where) doesn't open with the major's headline:`n$($x.$where)" }
            if ($body.IndexOf("after, for players.") -lt $body.IndexOf("one-oh, for players.")) { return "1.0.1's text ($where) puts 'after' before the major:`n$($x.$where)" }
        }
    }
}
$cases["collect-order: with no major, every text goes oldest first, a minor's too"] = {
    Invoke-BetaCase "collect-order" { param($t)
        Remove-Item (Join-Path $t.Repo "docs\releases\next\sample.md")
        Add-Feature $t "first" "first" -Bump ""; $null = Invoke-HourlyShip $t 0
        Add-Feature $t "big" "big" -Bump "minor"; $null = Invoke-HourlyShip $t 1
        Add-Feature $t "plain" "plain"; $null = Invoke-HourlyShip $t 2
        $h = Invoke-HoursUntil $t 26 24 { (Get-Regular $t).Count -gt 0 }
        $x = Get-ReleaseTexts $t "0.2.1"
        if ($x.Feed -eq "(not in the feed)") { return "by hour $h the regular feed added '$((Get-Regular $t) -join ', ')', not 0.2.1" }
        foreach ($where in "Note", "Feed") {
            $at = @("first, for players.", "big, for players.", "plain, for players.") | ForEach-Object { $x.$where.IndexOf($_) }
            if ($at[0] -lt 0 -or $at[0] -gt $at[1] -or $at[1] -gt $at[2]) { return "0.2.1's text ($where) isn't oldest first (positions $($at -join ', ')):`n$($x.$where)" }
        }
    }
}
$cases["release-window: a beta that soaks outside the window waits for the next one; a -Promote inside a window closes it"] = {
    Invoke-BetaCase "release-window" { param($t)
        $null = Invoke-HourlyShip $t 9   # soaks at hour 33, after the window of hours 24 to 31
        foreach ($h in 33, 34, 40) { $null = Invoke-HourlyShip $t $h }
        if ((Get-Regular $t).Count) { return "outside the window the regular feed added '$((Get-Regular $t) -join ', ')'" }
        $null = Invoke-HourlyShip $t 48
        if (((Get-Regular $t) -join ",") -ne "0.1.1") { return "in the next window (hour 48) the regular feed added '$((Get-Regular $t) -join ', ')', not 0.1.1" }
    }
    Invoke-BetaCase "release-window-promote" { param($t)
        $null = Invoke-HourlyShip $t 0
        Add-Feature $t "second" "second"; $null = Invoke-HourlyShip $t 1
        $run = Invoke-HourlyShip $t 24 -Arguments "-Promote", "0.1.1-beta.1" -ByHand
        if (((Get-Regular $t) -join ",") -ne "0.1.1") { return "-Promote at hour 24 made the regular feed add '$((Get-Regular $t) -join ', ')'`n$(Format-Run $run)" }
        foreach ($h in 25, 26, 30) { $null = Invoke-HourlyShip $t $h }
        if (((Get-Regular $t) -join ",") -ne "0.1.1") { return "after a -Promote in the window the regular feed added '$((Get-Regular $t) -join ', ')' the same day" }
        $null = Invoke-HourlyShip $t 48
        if (((Get-Regular $t) -join ",") -ne "0.1.1,0.1.2") { return "in the next window the regular feed lists '$((Get-Regular $t) -join ', ')', not 0.1.1, 0.1.2" }
    }
}
$cases["collect-report-newer: a new report on a beta that hasn't soaked yet holds the day's release, the alert naming it"] = {
    Invoke-BetaCase "collect-report-newer" { param($t)
        $null = Invoke-HourlyShip $t 0
        Add-Feature $t "second" "second"; $null = Invoke-HourlyShip $t 1
        Add-Feature $t "third" "third"; $null = Invoke-HourlyShip $t 2
        Add-Feature $t "fourth" "fourth"; $null = Invoke-HourlyShip $t 20   # soaks at 44
        $signals = Write-Signals $t '{ "0.1.4-beta.1": { "Reports": [ 61 ], "Copies": 1 } }'
        $run = Invoke-HourlyShip $t 26 -Signals $signals
        if ((Get-Regular $t).Count) { return "with report 61 new on 0.1.4-beta.1 the regular feed added '$((Get-Regular $t) -join ', ')'" }
        $alert = Get-Topic $run.Alerts "homelab-alerts"
        if ($alert -notmatch '0\.1\.4' -or $alert -notmatch '\b61\b') { return "no homelab-alerts notice names 0.1.4-beta.1 and report 61`n$(Format-Run $run)" }
        $null = Invoke-HourlyShip $t 48
        if (((Get-Regular $t) -join ",") -ne "0.1.4") { return "once the report was triaged the regular feed added '$((Get-Regular $t) -join ', ')', not 0.1.4" }
    }
}
$cases["collect-gate-passed: an error spike on a passed beta holds it and every later one, so the release is the newest below it"] = {
    Invoke-BetaCase "collect-gate-passed" { param($t)
        $null = Invoke-HourlyShip $t 0
        Add-Feature $t "second" "second"; $null = Invoke-HourlyShip $t 1
        Add-Feature $t "third" "third"; $null = Invoke-HourlyShip $t 2
        $signals = Write-Signals $t '{ "0.1.2-beta.1": { "ErrorSpike": "errors on 3 of 4 beta copies (stand-in)", "Copies": 4 } }'
        $null = Invoke-HourlyShip $t 26 -Signals $signals
        if (((Get-Regular $t) -join ",") -ne "0.1.1") { return "with a spike on 0.1.2-beta.1 the regular feed added '$((Get-Regular $t) -join ', ')': want 0.1.1 alone" }
        Test-ReleaseText $t "0.1.1" @("A sample change, for players.") @("second, for players.", "third, for players.")
    }
}

# ---- The version a release gets (docs\specs\ship-major-bump.md): patch + 1 by default, minor + 1 for bump: minor,
# major + 1 for bump: major, on each of ship.ps1's paths (the hourly beta, its promotion, a hotfix, -Promote). The
# hourly ship runs these rules on every ordinary release, so patch and minor are proven as well as major.
# The throwaway's app at another version, as main has it once that version shipped.
function Set-AppVersion($T, [string]$Version) {
    Write-Text (Join-Path $T.Repo $proj) "<Project Sdk=`"Microsoft.NET.Sdk`">`r`n  <PropertyGroup>`r`n    <Version>$Version</Version>`r`n  </PropertyGroup>`r`n</Project>`r`n"
    Invoke-Git -C $T.Repo add -A
    Invoke-Git -C $T.Repo commit -q -m "The app at $Version"
}
$cases["version-patch-minor: a note with no bump line is patch + 1 (0.1.1-beta.1), a bump: minor note is minor + 1 (0.2.0-beta.1), and the minor beta is promoted under its own number"] = {
    Invoke-BetaCase "version-patch-minor" { param($t)
        Remove-Item (Join-Path $t.Repo "docs\releases\next\sample.md")
        Add-Feature $t "plain" "plain" -Bump ""
        $run = Invoke-HourlyShip $t 0
        $beta = @(Get-FeedVersions $t "beta")
        if ($beta -notcontains "0.1.1-beta.1") { return "a note with no bump line, from 0.1.0, made the beta feed list '$($beta -join ', ')', not 0.1.1-beta.1`n$(Format-Run $run)" }
        Add-Feature $t "big" "big" -Bump "minor"
        $run = Invoke-HourlyShip $t 1
        $beta = @(Get-FeedVersions $t "beta")
        if ($beta -notcontains "0.2.0-beta.1") { return "a bump: minor note after 0.1.1-beta.1 made the beta feed list '$($beta -join ', ')', not 0.2.0-beta.1`n$(Format-Run $run)" }
        # Corrected for docs\specs\collected-releases.md: 0.1.1 is an in-between build once 0.2.0-beta.1 has had its
        # 24 hours, so the case no longer asks for both; 0.2.0 goes out under its own number.
        $signals = Write-Signals $t '{ "0.1.1-beta.1": { "Copies": 2 }, "0.2.0-beta.1": { "Copies": 2 } }'
        $h = Invoke-HoursUntil $t 24 48 { @(Get-FeedVersions $t "win") -contains "0.2.0" } -Signals $signals
        $win = @(Get-FeedVersions $t "win")
        if ($win -notcontains "0.2.0") { return "by hour $h the regular feed lists '$($win -join ', ')', not 0.2.0" }
        if ((Get-PackageCode $t "0.2.0") -ne "big") { return "0.2.0 holds '$(Get-PackageCode $t "0.2.0")', not its beta's code ('big')" }
    }
}
$cases["version-major: from 0.17.3, a bump: major note beside a minor and a patch note ships 1.0.0-beta.1, promoted as 1.0.0; -Promote 0.17.4 after it is 1.0.1; the next note is 1.0.2-beta.1"] = {
    Invoke-BetaCase "version-major" { param($t)
        Set-AppVersion $t "0.17.3"
        $null = Invoke-HourlyShip $t 0
        $null = Invoke-HourlyShip $t 24
        if (@(Get-FeedVersions $t "win") -notcontains "0.17.4") { return "the setup's 0.17.4 didn't reach the regular channel; it lists '$((Get-FeedVersions $t "win") -join ', ')' (see the soak case)" }
        Add-Feature $t "fix" "fix"
        Add-Feature $t "big" "big" -Bump "minor"
        Add-Feature $t "one-oh" "one" -Bump "major"
        $run = Invoke-HourlyShip $t 25
        $beta = @(Get-FeedVersions $t "beta")
        if ($beta -notcontains "1.0.0-beta.1") { return "a bump: major note, from 0.17.4, made the beta feed list '$($beta -join ', ')', not 1.0.0-beta.1`n$(Format-Run $run)" }
        if ((Get-NoteChannel $t "1.0.0-beta.1") -ne "beta") { return "docs\releases\1.0.0-beta.1.md says channel '$(Get-NoteChannel $t "1.0.0-beta.1")', not beta" }
        $run = Invoke-HourlyShip $t 49 -Signals (Write-Signals $t '{ "1.0.0-beta.1": { "Copies": 5 } }')
        $win = @(Get-FeedVersions $t "win")
        if ($win -notcontains "1.0.0") { return "after 24 hours on the beta the regular feed lists '$($win -join ', ')', not 1.0.0`n$(Format-Run $run)" }
        if ((Get-PackageCode $t "1.0.0") -ne "one") { return "1.0.0 holds '$(Get-PackageCode $t "1.0.0")', not its beta's code ('one')" }
        if ((Get-NoteChannel $t "1.0.0") -ne "stable") { return "docs\releases\1.0.0.md says channel '$(Get-NoteChannel $t "1.0.0")', not stable, so What's new won't show it" }
        $run = Invoke-HourlyShip $t 50 -Arguments "-Promote", "0.17.4" -ByHand
        $win = @(Get-FeedVersions $t "win")
        if ($win -notcontains "1.0.1") { return "-Promote 0.17.4 after 1.0.0 didn't release 1.0.1 (above everything shipped); the regular feed lists '$($win -join ', ')'`n$(Format-Run $run)" }
        if ((Get-PackageCode $t "1.0.1") -ne "first") { return "1.0.1 holds '$(Get-PackageCode $t "1.0.1")', not 0.17.4's code ('first')" }
        if ((Get-Newest (@(Get-FeedVersions $t "win") + @(Get-FeedVersions $t "beta"))) -ne "1.0.1") { return "a copy on 1.0.0 wouldn't move to the rollback 1.0.1" }
        Add-Feature $t "after" "after"
        $run = Invoke-HourlyShip $t 51
        $beta = @(Get-FeedVersions $t "beta")
        if ($beta -notcontains "1.0.2-beta.1") { return "the next patch note after 1.0.1 made the beta feed list '$($beta -join ', ')', not 1.0.2-beta.1`n$(Format-Run $run)" }
    }
}
$cases["version-major-hotfix: a hotfix note with bump: major, beside a second bump: major note, goes to everyone at once as 1.0.0 (one major, not 2.0.0)"] = {
    Invoke-BetaCase "version-major-hotfix" { param($t)
        Add-Feature $t "also-major" "also" -Bump "major"
        Add-Feature $t "urgent-one-oh" "one" -Hotfix -Bump "major"
        $run = Invoke-HourlyShip $t 0
        $win = @(Get-FeedVersions $t "win")
        if ($win -notcontains "1.0.0") { return "a hotfix with bump: major, from 0.1.0, made the regular feed list '$($win -join ', ')', not 1.0.0; the beta lists '$((Get-FeedVersions $t "beta") -join ', ')'`n$(Format-Run $run)" }
        if ((Get-PackageCode $t "1.0.0") -ne "one") { return "1.0.0 holds '$(Get-PackageCode $t "1.0.0")', not the hotfix's code ('one')" }
    }
}

$failures = 0
foreach ($name in $cases.Keys) {
    if ($names -and -not ($names | Where-Object { $name.StartsWith("$_") })) { continue }
    $problem = & $cases[$name]
    if ($problem) { $failures++; Write-Host "FAIL $name`n     $($problem -replace "`n", "`n     ")" }
    else { Write-Host "ok   $name" }
}
if ($failures) { Write-Host "$failures ship case(s) failed."; exit 1 }
