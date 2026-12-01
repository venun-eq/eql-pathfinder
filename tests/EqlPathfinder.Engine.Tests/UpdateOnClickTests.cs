using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using EqlPathfinder.Engine.Updates;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// What's new shows once per version, decided by the version change alone (docs/specs/update-on-click.md): an update
/// installed by "Restart to update" and one Velopack installed at the next start read the same, so neither needs
/// Velopack's restart hook.
/// </summary>
public class WhatsNewTests
{
    private static WhatsNewState Start(WhatsNewState saved, string? version, bool newInstall = false) => WhatsNew.OnStart(saved, version, newInstall);

    [Fact]
    public void WhatsNewShowsOnceForTheVersionThatChanged()
    {
        var s = Start(new("0.10.46"), "0.10.48");
        Assert.Equal(new WhatsNewNotice("0.10.48", "0.10.46"), WhatsNew.ToShow(s, "0.10.48"));
        s = WhatsNew.Seen(s);
        Assert.Null(WhatsNew.ToShow(s, "0.10.48"));
        s = Start(s, "0.10.48");   // the next start of the same version
        Assert.Null(WhatsNew.ToShow(s, "0.10.48"));
        Assert.Equal("0.10.48", s.LastVersion);
    }

    [Fact]
    public void WhatsNewWaitsAcrossStartsUntilThePlayerHasSeenIt()
    {
        // Back in the tray after the update, and quit before the window was ever opened.
        var s = Start(Start(new("0.10.46"), "0.10.48"), "0.10.48");
        Assert.Equal(new WhatsNewNotice("0.10.48", "0.10.46"), WhatsNew.ToShow(s, "0.10.48"));
    }

    [Fact]
    public void TwoUpdatesBeforeItIsSeenShowTheNewestFromTheOldest()
    {
        var s = Start(Start(new("0.10.46"), "0.10.47"), "0.10.48");
        Assert.Equal(new WhatsNewNotice("0.10.48", "0.10.46"), WhatsNew.ToShow(s, "0.10.48"));
    }

    [Fact]
    public void ANewInstallShowsTheTourNotWhatsNewAndTheNextUpdateShowsIt()
    {
        var s = Start(new(), "0.10.48", newInstall: true);
        Assert.Null(WhatsNew.ToShow(s, "0.10.48"));
        Assert.Equal("0.10.48", s.LastVersion);
        s = Start(s, "0.10.49");
        Assert.Equal(new WhatsNewNotice("0.10.49", "0.10.48"), WhatsNew.ToShow(s, "0.10.49"));
    }

    [Fact]
    public void AnUpdateFromBeforeVersionsWereSavedShowsWithoutYouWereOn()
    {
        // A player with history, updating from a version that saved no LastVersion: they get What's new, and the
        // dialog leaves "You were on" out rather than guess.
        var s = Start(new(), "0.10.49");
        Assert.Equal(new WhatsNewNotice("0.10.49", null), WhatsNew.ToShow(s, "0.10.49"));
    }

    [Fact]
    public void ABuildThatCantUpdateLeavesWhatsNewToTheInstalledCopy()
    {
        // A developer's copy from bin\ has no version, and may share the data folder with the installed one.
        var waiting = Start(new("0.10.46"), "0.10.48");
        var dev = Start(waiting, null);
        Assert.Equal(waiting, dev);
        Assert.Null(WhatsNew.ToShow(dev, null));
        Assert.Equal(new WhatsNewNotice("0.10.48", "0.10.46"), WhatsNew.ToShow(dev, "0.10.48"));
    }

    [Fact]
    public void ABetaBuildAndTheReleaseThatPassesItEachShowOnce()
    {
        var s = Start(new("0.10.47"), "0.10.48-beta.1");
        Assert.Equal(new WhatsNewNotice("0.10.48-beta.1", "0.10.47"), WhatsNew.ToShow(s, "0.10.48-beta.1"));
        s = Start(WhatsNew.Seen(s), "0.10.48");
        Assert.Equal(new WhatsNewNotice("0.10.48", "0.10.48-beta.1"), WhatsNew.ToShow(s, "0.10.48"));
    }

    [Fact]
    public void AnOlderVersionShowsNothingAndVersionsCompareAsNumbers()
    {
        // An older Setup run by hand: no "Updated to" an older version. 0.10.9 is older than 0.10.10.
        var s = Start(new("0.10.10"), "0.10.9");
        Assert.Null(WhatsNew.ToShow(s, "0.10.9"));
        Assert.Equal("0.10.9", s.LastVersion);
        s = Start(s, "0.10.10");
        Assert.Equal(new WhatsNewNotice("0.10.10", "0.10.9"), WhatsNew.ToShow(s, "0.10.10"));
    }
}

/// <summary>
/// The window's own code, read from the source: the test project can't load the app, and what these protect is
/// where the app calls Velopack and the tray, which no engine test reaches (docs/quality.md, the window's own code).
/// Report #34: an update installed by itself and a balloon for each release pulled players out of full-screen games.
/// </summary>
public class UpdateOnClickSourceTests
{
    private static string AppDir([CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "EqlPathfinder.App"));

    /// <summary>Every .cs file of the app, comments taken out.</summary>
    private static List<(string Name, string Code)> AppCode()
    {
        var sep = Path.DirectorySeparatorChar;
        var files = Directory.GetFiles(AppDir(), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{sep}bin{sep}") && !f.Contains($"{sep}obj{sep}"))
            .Select(f => (Path.GetFileName(f), Regex.Replace(File.ReadAllText(f), @"//[^\n]*", ""))).ToList();
        Assert.Contains(files, f => f.Item1 == "Updates.cs");
        return files;
    }

    [Fact]
    public void NothingInstallsAnUpdateWithoutAClick()
    {
        var code = AppCode();
        // Velopack's install calls are made in Updates.cs only, from Updater.RestartToUpdate.
        var apply = new Regex(@"\b(ApplyUpdatesAndRestart|ApplyUpdatesAndExit|WaitExitThenApplyUpdates|ApplyUpdates)\s*\(");
        foreach (var (name, text) in code.Where(f => f.Name != "Updates.cs"))
            Assert.False(apply.IsMatch(text), $"{name} installs an update itself");
        // In Updates.cs, once, inside RestartToUpdate: a second apply there (on Exit, on a timer) would pass the line above.
        var updates = code.Single(f => f.Name == "Updates.cs").Code;
        var applies = apply.Matches(updates);
        Assert.True(applies.Count == 1, $"Updates.cs calls Velopack's install {applies.Count} times, not once");
        int decl = updates.IndexOf("void RestartToUpdate(", StringComparison.Ordinal);
        Assert.True(decl >= 0, "Updater.RestartToUpdate is gone");
        var nextMember = Regex.Match(updates[(decl + 1)..], @"\n\s*(public|internal|private|protected)\s");
        Assert.True(applies[0].Index > decl && (!nextMember.Success || applies[0].Index < decl + 1 + nextMember.Index),
            "Velopack's install is called outside Updater.RestartToUpdate");
        // And RestartToUpdate is reached from the player's three clicks and nowhere else: the title-bar pill
        // (MainWindow), the tray item (TrayIcon), Settings' button (App.RunAction's "restartUpdate"), plus App's own
        // RestartToUpdate handing the click to the Updater. No timer, no Exit, no message box. Every mention counts, a
        // method group too (`Tick += _app.RestartToUpdate` has no parentheses). Moving a click to another file changes
        // this list, on purpose: the review then sees where the install is reached from.
        var call = new Regex(@"(?<!\bvoid\s+)\bRestartToUpdate\b");
        var calls = code.SelectMany(f => call.Matches(f.Code).Select(_ => f.Name))
            .GroupBy(n => n).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{g.Key} {g.Count()}").ToList();
        Assert.Equal(["App.Settings.cs 1", "App.xaml.cs 1", "MainWindow.xaml.cs 1", "TrayIcon.cs 1"], calls);
    }

    [Fact]
    public void ALaunchWhileACopyIsRunningOnlyShowsItAndInstallsNothing()
    {
        // The desktop shortcut while Pathfinder sits in the tray starts a second process, and Velopack's start-up apply
        // in it would install the pending update under the running copy, which never got to save (decision 3). Program
        // turns that apply off from what it knows of a running copy: a literal true or false would mean it doesn't ask.
        var program = AppCode().Single(f => f.Name == "Program.cs").Code;
        var set = Regex.Match(program, @"\bSetAutoApplyOnStartup\s*\((?<arg>[^)]*)\)");
        Assert.True(set.Success, "Program.cs leaves Velopack's start-up apply on when a copy is already running");
        Assert.DoesNotMatch(@"^\s*(true|false)\s*$", set.Groups["arg"].Value);
        Assert.True(set.Index < program.IndexOf(".Run(", StringComparison.Ordinal), "set after Velopack has already run");
    }

    [Fact]
    public void NoBalloonOrMessageBoxAnnouncesARelease()
    {
        // No "Update X is ready", "Updated to X", "You're up to date" or "Updated to X: updating your history" balloon,
        // and Check for updates answers in Settings, not in a message box. "History updated" after setup's retry stays.
        var notify = new Regex(@"\bNotify\s*\((?<args>[^;]*)\)\s*;");
        var release = new Regex(@"Update\b|Updated to|up to date|Updating your history|is ready");
        var box = new Regex(@"\bMessageBox\.Show\s*\((?<args>[^;]*)\)", RegexOptions.Singleline);
        // The retired words anywhere in the window's code, so a title built in a variable first is caught too. The
        // Settings rows and What's new say theirs in the page scripts; DevSnapshots only feeds the designer's shots.
        var literal = new Regex("\"(?<s>(?:[^\"\\\\\\n]|\\\\.)*)\"");
        var retired = new Regex(@"is ready|Updated to|up to date|updating your history|installs by itself|Couldn't check for updates",
            RegexOptions.IgnoreCase);
        var left = new List<string>();
        foreach (var (name, text) in AppCode())
        {
            left.AddRange(notify.Matches(text).Where(m => release.IsMatch(m.Groups["args"].Value))
                .Select(m => $"{name}: balloon {Short(m.Groups["args"].Value)}"));
            left.AddRange(box.Matches(text).Where(m => Regex.IsMatch(m.Groups["args"].Value, "update", RegexOptions.IgnoreCase))
                .Select(m => $"{name}: message box {Short(m.Groups["args"].Value)}"));
            if (name != "DevSnapshots.cs")
                left.AddRange(literal.Matches(text).Where(m => retired.IsMatch(m.Groups["s"].Value))
                    .Select(m => $"{name}: words {Short(m.Groups["s"].Value)}"));
        }
        Assert.True(left.Count == 0, "Still announced:\n" + string.Join("\n", left));
    }

    private static string Short(string s)
    {
        s = Regex.Replace(s, @"\s+", " ").Trim();
        return s.Length > 90 ? s[..90] + "…" : s;
    }
}
