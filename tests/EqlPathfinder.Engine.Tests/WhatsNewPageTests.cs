using System.Text.Json.Nodes;

namespace EqlPathfinder.Engine.Tests;

/// <summary>
/// What's new after an update, and Settings → Updates in each state (docs/specs/update-on-click.md). The window sends
/// <c>settings.whatsNew</c> (null when there is none) and <c>settings.updateCheck</c>; the page draws them and tells the
/// window when What's new was closed.
/// </summary>
public sealed class WhatsNewPages : IAsyncLifetime
{
    internal const string ShippedReread = "After this update, Pathfinder re-reads your logs once. It takes a few minutes, and History fills back in when it's done.";
    internal const string Notes = "Updates wait for your click.\n- Pathfinder never installs an update by itself.\n- No re-read.\n";

    internal PageRun Shown { get; private set; } = null!;
    internal PageRun Bare { get; private set; } = null!;
    internal PageRun Reread { get; private set; } = null!;
    internal PageRun RereadShipped { get; private set; } = null!;
    internal PageRun Settings { get; private set; } = null!;

    internal static async Task<JsonObject> Message(string? from = "0.10.46", string? notes = Notes, bool rereading = false)
    {
        var m = await PageMessage.FromFixture();
        m["settings"]!["whatsNew"] = new JsonObject { ["version"] = "0.10.48", ["from"] = from, ["notes"] = notes, ["rereading"] = rereading };
        return m;
    }

    internal static async Task<JsonObject> Updates(string? pending, string? check)
    {
        var m = await PageMessage.FromFixture();
        m["settings"]!["whatsNew"] = null;
        m["settings"]!["updatesEnabled"] = true;
        m["settings"]!["pendingUpdate"] = pending;
        m["settings"]!["updateCheck"] = check;
        return m;
    }

    public async Task InitializeAsync()
    {
        var none = await PageMessage.FromFixture();
        none["settings"]!["whatsNew"] = null;
        var shown = await Message();
        var bare = await Message(from: null, notes: null);
        var reread = await Message(rereading: true);
        var shippedNotes = $"Updates wait for your click.\n\n- Pathfinder never installs an update by itself.\n- {ShippedReread}\n";
        var rereadShipped = await Message(notes: shippedNotes, rereading: true);
        var notReread = await Message(notes: shippedNotes);
        var ready = await Updates("0.10.48", null);
        var latest = await Updates(null, "latest");
        var failed = await Updates(null, "failed");
        var checking = await Updates(null, "checking");
        var opened = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(none), PageStep.Read("none"), PageStep.Send(shown), PageStep.Read("shown")),
            h => h.Run("home", PageStep.Send(bare), PageStep.Read("bare")),
            h => h.Run("home", PageStep.Send(reread), PageStep.Read("reread")),
            h => h.Run("home", PageStep.Send(rereadShipped), PageStep.Read("rereadShipped"), PageStep.Send(notReread), PageStep.Read("notReread")),
            h => h.Run("settings", PageStep.Send(ready), PageStep.Read("ready"), PageStep.Send(latest), PageStep.Read("latest"),
                PageStep.Send(failed), PageStep.Read("failed"), PageStep.Send(checking), PageStep.Read("checking")));
        (Shown, Bare, Reread, RereadShipped, Settings) = (opened.Runs[0], opened.Runs[1], opened.Runs[2], opened.Runs[3], opened.Runs[4]);
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

public class WhatsNewPageTests(WhatsNewPages pages) : IClassFixture<WhatsNewPages>
{
    [Fact]
    public void WhatsNewShowsOnlyWhenTheWindowSendsOne()
    {
        var none = pages.Shown.At("none");
        Assert.Equal("", none.Text("whatsNew"));
        Assert.NotEqual("", none.Text("page-home"));
        Assert.Contains("Updated to 0.10.48", pages.Shown.At("shown").Text("whatsNew"));
    }

    [Fact]
    public void WhatsNewSaysTheVersionWhereYouWereAndTheNotesAsAList()
    {
        var t = pages.Shown.At("shown").Text("whatsNew");
        Assert.Contains("Updated to 0.10.48", t);
        Assert.Contains("You were on 0.10.46", t);
        Assert.Contains("Updates wait for your click.", t);
        Assert.Contains("Pathfinder never installs an update by itself.", t);
        Assert.DoesNotContain("- Pathfinder never", t);   // a "- " line is a list item, not a dash
        Assert.Contains("Got it", t);
        Assert.Contains("Every release on eqlpathfinder.com", t);
    }

    [Fact]
    public void WhatsNewWithoutSavedNotesPointsAtTheWebsiteAndLeavesOutYouWereOn()
    {
        var t = pages.Bare.At("bare").Text("whatsNew");
        Assert.Contains("Updated to 0.10.48", t);
        Assert.Contains("This version's notes are on the website.", t);
        Assert.Contains("Every release on eqlpathfinder.com", t);
        Assert.DoesNotContain("You were on", t);
    }

    [Fact]
    public void WhatsNewDuringAReReadSaysTheLogsAreBeingReadOnce()
    {
        Assert.Contains("Re-reading your logs once for this version: a few minutes. Your pages fill in when it's done.",
            pages.Reread.At("reread").Text("whatsNew"));
        Assert.DoesNotContain("Re-reading your logs", pages.Shown.At("shown").Text("whatsNew"));
    }

    [Fact]
    public void AReReadReleaseShowsOneReReadLineTheAppsOwnWhileThisCopyReReads()
    {
        var t = pages.RereadShipped.At("rereadShipped").Text("whatsNew");
        Assert.Contains("Updates wait for your click.", t);
        Assert.Contains("Pathfinder never installs an update by itself.", t);
        Assert.DoesNotContain("After this update, Pathfinder re-reads", t);
        Assert.Contains("Re-reading your logs once for this version", t);
        // A copy that isn't re-reading (it skipped that version's re-read) keeps the notes' line as shipped.
        Assert.Contains("After this update, Pathfinder re-reads your logs once.", pages.RereadShipped.At("notReread").Text("whatsNew"));
    }

    [Fact]
    public void TheReadyRowSaysItInstallsAtTheNextStartNotByItself()
    {
        var t = pages.Settings.At("ready").Text("settingsBody");
        Assert.Contains("Version 0.10.48 is ready", t);
        Assert.Contains("Or it installs the next time you start Pathfinder.", t);
        Assert.Contains("Restart to update", t);
        Assert.DoesNotContain("installs by itself", t);
    }

    [Fact]
    public void ACheckThatFoundNothingSaysYouHaveTheLatest()
    {
        var t = pages.Settings.At("latest").Text("settingsBody");
        Assert.Contains("You have the latest version", t);
        Assert.Contains("Pathfinder checks again by itself every 3 hours.", t);
        Assert.Contains("Check now", t);
    }

    [Fact]
    public void ACheckThatFailedSaysSoAndOffersTryAgain()
    {
        var t = pages.Settings.At("failed").Text("settingsBody");
        Assert.Contains("Couldn't check for updates", t);
        Assert.Contains("The update site didn't answer. Pathfinder tries again by itself in 3 hours.", t);
        Assert.Contains("Try again", t);
    }

    [Fact]
    public void ACheckUnderWaySaysSo()
    {
        var t = pages.Settings.At("checking").Text("settingsBody");
        Assert.Contains("Checking for updates…", t);
        Assert.Contains("A new version downloads while you wait: a few seconds.", t);
    }
}

/// <summary>Closing What's new: the page tells the window, which saves it as seen for this version.</summary>
public class WhatsNewClosePageTests
{
    [Fact]
    public async Task GotItOrTheCrossClosesWhatsNewAndTellsTheWindowItWasSeen()
    {
        var m = await WhatsNewPages.Message();
        var opened = await PageRuns.AtOnce(
            h => h.Run("home", PageStep.Send(m), PageStep.Click("#whatsNew .btn.primary"), PageStep.Read("gotIt")),
            h => h.Run("home", PageStep.Send(m), PageStep.Click("#whatsNew .rp-x"), PageStep.Read("cross")));
        foreach (var (run, name) in new[] { (opened.Runs[0], "gotIt"), (opened.Runs[1], "cross") })
        {
            Assert.Equal("", run.At(name).Text("whatsNew"));
            Assert.NotEqual("", run.At(name).Text("page-home"));
            Assert.Equal("0.10.48", (string?)run.PostedAs("whatsNewSeen").Single()["version"]);
        }
    }
}
