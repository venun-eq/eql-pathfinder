using System.Runtime.CompilerServices;

namespace EqlPathfinder.Engine.Tests;

/// <summary>Plan → Leveling's page (docs/specs/trio-edits-page.md), read from the source: the page posts the messages the window answers, and draws only the engine's numbers.</summary>
public class LevelingPageTests
{
    private static string Web([CallerFilePath] string here = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", "..", "src", "EqlPathfinder.App", "web"));

    private static string Js(string name) => File.ReadAllText(Path.Combine(Web(), "js", name));

    [Fact]
    public void ThePagePostsTheFiveMessagesTheWindowAnswers()
    {
        var js = Js("leveling.js");
        foreach (var kind in new[] { "levelingMove", "levelingBack", "levelingSave", "levelingPreview", "levelingPick" })
            Assert.Contains($"\"{kind}\"", js);
        Assert.Contains("leveling.js", File.ReadAllText(Path.Combine(Web(), "index.html")));
    }

    [Fact]
    public void TheBoardDrawsTheEditsFromTheEnginesFields()
    {
        var camp = Js("campaign.js");
        foreach (var piece in new[] { "lvRowButtons(", "lvHeading(", "lvAfterHeading(", "lvPrice(", "lvMovedNote(", "b.raceName" })
            Assert.Contains(piece, camp);
        var js = Js("leveling.js");
        foreach (var field in new[] { "moveUp", "moveDown", "extraHours", "pathfindersOrder", "movedByRace", "pathfindersFirst", "movedHours", "b.left" })
            Assert.Contains(field, js);
    }

    [Fact]
    public void OnlyTheLatestAnswerIsDrawn()
    {
        Assert.Contains("e.data.n < lvN", Js("leveling.js"));
    }
}
