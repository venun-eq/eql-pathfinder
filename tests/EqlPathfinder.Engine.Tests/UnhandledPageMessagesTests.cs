using EqlPathfinder.Engine.Pages;

namespace EqlPathfinder.Engine.Tests;

public class UnhandledPageMessagesTests
{
    [Fact]
    public void ANameIsNotedOncePerRunAndHoldsNoValue()
    {
        var seen = new UnhandledPageMessages();
        var first = seen.Note("setting", "routChoice");
        Assert.NotNull(first);
        Assert.Contains("setting", first);
        Assert.Contains("routChoice", first);
        Assert.Null(seen.Note("setting", "routChoice"));
        Assert.NotNull(seen.Note("message", "routChoice"));
    }

    [Fact]
    public void ANameWithAnythingElseInItIsNotWrittenAtAll()
    {
        var seen = new UnhandledPageMessages();
        var line = seen.Note("setting", "Bob says: hi");
        Assert.NotNull(line);
        Assert.DoesNotContain("Bob", line);
        Assert.True(line!.Length < 100, line);
        // Every odd name is one line: they all read the same.
        Assert.Null(seen.Note("setting", new string('x', 80)));
        Assert.Null(seen.Note("setting", "a/b"));
    }
}
